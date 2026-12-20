# SupportTicketMgmtSystem

A full-stack support ticket application built with **ASP.NET Core 8 Web API**, **Entity Framework Core (SQLite)**, and **React (Vite)**. Regular users can register, raise support tickets, and edit their `Open` tickets, while administrators can view all tickets and update ticket statuses.

---

## 1. Prerequisites

* **.NET 8.0 SDK** (`dotnet --version` -> `8.0.x`)
* **Node.js (v18+)** and **npm** (`node -v` and `npm -v`)

---

## 2. Project Structure

```text
SupportTicketMgmtSystem/
├── SupportTicketMgmtSystem/             # ASP.NET Core 8 Web API
│   ├── Controllers/                     # AuthController, TicketController
│   ├── Data/                            # AppDbContext
│   ├── DTOs/                            # AuthDtos, TicketDtos
│   ├── Middleware/                      # ExceptionHandlingMiddleware, RequestLoggingMiddleware
│   ├── Migrations/                      # EF Core SQLite migrations
│   ├── Models/                          # User (UserRole), Ticket (TicketStatus)
│   ├── Services/                        # AuthService, TicketService
│   ├── appsettings.json
│   └── Program.cs
├── SupportTicketMgmtSystem.Tests/       # xUnit integration tests (in-memory SQLite)
│   └── UnitTest1.cs
├── client/                              # React + Vite frontend
│   └── src/
│       ├── components/
│       │   └── TicketDashBoard.jsx
│       ├── App.css
│       └── App.jsx
├── SupportTicketMgmtSystem.sln
└── README.md
```

---

## 3. Setup, Run, and Test Commands

### A. Backend (ASP.NET Core 8 Web API)

```bash
cd SupportTicketMgmtSystem
dotnet restore
```


Configure the development-only signing key and optional seeded Admin credentials (neither is stored in `appsettings.json`):

```bash
dotnet user-secrets init
dotnet user-secrets set "JwtKey" "MySuperSecretKeyForSupportTickets12345!"
dotnet user-secrets set "SeedAdmin:Email" "admin@support.com"
dotnet user-secrets set "SeedAdmin:Password" "Admin@123"
```

Apply migrations and start the API:

```bash
dotnet ef database update
dotnet run
```

* Runs locally on `https://localhost:7032` (check the console output if your profile assigns a different port).
* **Swagger / OpenAPI UI** (Development mode): `https://localhost:7032/swagger`
* `Program.cs` also runs `db.Database.Migrate()` and seeds the default Admin account automatically on startup, so deleting `tickets.db` and running `dotnet run` recreates a clean database repeatably.

### B. Frontend (React + Vite)

In a second terminal from the repository root:

```bash
cd client
npm install
npm run dev
```

* Open the Vite URL printed in the terminal (by default `http://localhost:5173`).
* If your backend runs on a different port than `7032`, update `AUTH_API` in `client/src/App.jsx` and `TICKET_API` in `client/src/components/TicketDashBoard.jsx`.

### C. Automated Backend Tests

From the repository root (or inside `SupportTicketMgmtSystem.Tests`):

```bash
dotnet test
```

Runs 6 xUnit integration tests via `WebApplicationFactory<Program>` against an isolated `DataSource=:memory:` SQLite database (leaving `tickets.db` untouched):

1. Unauthenticated requests to `/api/Ticket` return `401 Unauthorized`.
2. A `User` cannot read another `User`'s ticket (`404 Not Found`).
3. A `User` cannot edit another `User`'s ticket (`404 Not Found`).
4. A `User` cannot update ticket status (`403 Forbidden`).
5. An `Admin` can update ticket status (`204 No Content`).
6. A `User` cannot edit a ticket once its status is no longer `Open` (`400 Bad Request`).

---

## 4. Seeded Admin Account & Demo Login

On startup, `Program.cs` checks `db.Users.Any(u => u.Role == UserRole.Admin)` and inserts the default administrator account if none exists:

* **Email:** `admin@support.com`
* **Password:** `Admin@123`
* **Role:** `Admin`

**Regular `User` accounts:**
* Register through `POST /api/Auth/register` or the **Register** toggle on the React login screen. Public registration always assigns `UserRole.User` server-side and ignores any client-supplied role.

---

## 5. API Endpoint Summary

| Method | Endpoint | Auth / Role | Behavior |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/Auth/register` | Public | Creates a `User` account with BCrypt-hashed password and returns a JWT. |
| `POST` | `/api/Auth/login` | Public | Validates email and password and returns `{ token, name, role }`. |
| `POST` | `/api/Ticket` | Authenticated | Creates a ticket (`Status = Open`) owned by the JWT user (`201 Created`). |
| `GET` | `/api/Ticket?status=&page=1&pageSize=5` | Authenticated | Lists own tickets (`User`) or all tickets (`Admin`) with SQLite-side filtering and pagination. |
| `GET` | `/api/Ticket/{id}` | Authenticated | Returns ticket details, or `404 Not Found` if missing or owned by another user. |
| `PUT` | `/api/Ticket/{id}` | Authenticated | Updates `Title` and `Description` (`404` if missing/inaccessible; `400` if status is not `Open`). |
| `PATCH` | `/api/Ticket/{id}/status` | `Admin` only | Updates status (`Open`, `InProgress`, `Closed`); returns `403 Forbidden` for `User`. |

---

## 6. Architectural Decisions

* **Dependency Injection Service Lifetimes:**
  * `AddScoped` (`AppDbContext`, `IAuthService`, `ITicketService`): Created once per HTTP request and disposed at the end of the request. Because EF Core's `DbContext` is not thread-safe and tracks changes per unit of work, `Scoped` lets services share one context per request without cross-request state leaks or concurrency errors.
  * Custom middleware (`ExceptionHandlingMiddleware`, `RequestLoggingMiddleware`): Instantiated once when building the request pipeline, with `InvokeAsync(HttpContext)` running per request. Neither stores request-specific fields, and `ILogger<T>` is safe to inject into the constructor.
* **Authentication, Authorization & Ownership:** User IDs and roles are read solely from verified JWT claims (`ClaimTypes.NameIdentifier` and `ClaimTypes.Role`). Passwords are hashed with `BCrypt.Net-Next`. Returning `404 Not Found` (rather than `403 Forbidden`) when a `User` requests or edits another user's ticket avoids leaking whether a ticket ID exists.
* **Domain Modeling & EF Core:** `User` and `Ticket` encapsulate mutation with `protected set` properties and methods (`Init`, `UpdateDetails`, `ChangeStatus`). `UserRole` and `TicketStatus` enums are mapped with `.HasConversion<string>()` for readable database values. Filtering (`.Where`) and pagination (`.Skip().Take()`) execute directly on `IQueryable<Ticket>`.
* **SQLite Choice:** Chosen so reviewers can run the API and in-memory relational integration tests immediately without installing or configuring SQL Server. Because data access goes through EF Core, moving to SQL Server or PostgreSQL for heavier concurrent write loads only requires swapping the EF Core provider and regenerating migrations.
* **Custom Middleware:** `ExceptionHandlingMiddleware` wraps the pipeline first to catch unhandled exceptions and return consistent JSON (`{ "message": "An unexpected server error occurred." }`) with status `500` and no stack traces. `RequestLoggingMiddleware` logs only HTTP method, path, status code, and elapsed milliseconds—never passwords, tokens, headers, or request bodies.

---

## 7. Approximate Time Spent & Known Limitations

* **Approximate Time Spent:** 2 days across backend setup, EF Core migrations, JWT auth/authorization, middleware, React UI, and xUnit integration tests.
* **Known Limitations:**
  * **Stateless JWTs in `localStorage`:** Tokens expire after 8 hours and logout clears `localStorage`; refresh tokens and server-side token revocation are out of scope for this task. In production, storing tokens in `HttpOnly; Secure; SameSite=Strict` cookies with shorter lifetimes reduces XSS token-theft risk.

