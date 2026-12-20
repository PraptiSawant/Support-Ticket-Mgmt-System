using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SupportTicketMgmtSystem.Data;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace SupportTicketMgmtSystem.Tests;

public class CustomWebAppFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection;

    public CustomWebAppFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("JwtKey", "test-only-signing-key-at-least-32-characters-long";
        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (descriptor != null)
                services.Remove(descriptor);

            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _connection.Dispose();
    }
}

public class UnitTest1 : IClassFixture<CustomWebAppFactory>
{
    private readonly HttpClient _client;

    public UnitTest1(CustomWebAppFactory factory)
    {
        _client = factory.CreateClient();
    }

    private record AuthDto(string Token, string Name, string Role);
    private record TicketDto(int Id, string Title, string Description, string Status);

    private async Task<string> RegisterAndGetTokenAsync(string name, string email)
    {
        var res = await _client.PostAsJsonAsync("/api/Auth/register", new
        {
            name,
            email,
            password = "Password@123"
        });
        res.EnsureSuccessStatusCode();
        var auth = await res.Content.ReadFromJsonAsync<AuthDto>();
        return auth!.Token;
    }

    private async Task<string> LoginAdminAndGetTokenAsync()
    {
        var res = await _client.PostAsJsonAsync("/api/Auth/login", new
        {
            email = "admin@support.com",
            password = "Admin@123"
        });
        res.EnsureSuccessStatusCode();
        var auth = await res.Content.ReadFromJsonAsync<AuthDto>();
        return auth!.Token;
    }

    private void SetAuthToken(string? token)
    {
        _client.DefaultRequestHeaders.Authorization =
            token == null ? null : new AuthenticationHeaderValue("Bearer", token);
    }

    // 1. Unauthenticated request is rejected (401 Unauthorized)
    [Fact]
    public async Task UnauthenticatedRequest_Returns401Unauthorized()
    {
        SetAuthToken(null);
        var response = await _client.GetAsync("/api/Ticket");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // 2. A User cannot read another User's ticket (returns 404 Not Found)
    [Fact]
    public async Task User_CannotRead_AnotherUsersTicket()
    {
        var userAToken = await RegisterAndGetTokenAsync("User A", "usera_read@test.com");
        SetAuthToken(userAToken);

        var createRes = await _client.PostAsJsonAsync("/api/Ticket", new
        {
            title = "User A Secret Ticket",
            description = "Private issue"
        });
        var createdTicket = await createRes.Content.ReadFromJsonAsync<TicketDto>();

        var userBToken = await RegisterAndGetTokenAsync("User B", "userb_read@test.com");
        SetAuthToken(userBToken);

        var getRes = await _client.GetAsync($"/api/Ticket/{createdTicket!.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getRes.StatusCode);
    }

    // 3. A User cannot edit another User's ticket (returns 404 Not Found)
    [Fact]
    public async Task User_CannotEdit_AnotherUsersTicket()
    {
        var userAToken = await RegisterAndGetTokenAsync("User A", "usera_edit@test.com");
        SetAuthToken(userAToken);

        var createRes = await _client.PostAsJsonAsync("/api/Ticket", new
        {
            title = "User A Ticket",
            description = "Original text"
        });
        var createdTicket = await createRes.Content.ReadFromJsonAsync<TicketDto>();

        var userBToken = await RegisterAndGetTokenAsync("User B", "userb_edit@test.com");
        SetAuthToken(userBToken);

        var putRes = await _client.PutAsJsonAsync($"/api/Ticket/{createdTicket!.Id}", new
        {
            title = "Hacked Title",
            description = "Hacked Description"
        });
        Assert.Equal(HttpStatusCode.NotFound, putRes.StatusCode);
    }

    // 4. A User cannot update ticket status (returns 403 Forbidden)
    [Fact]
    public async Task User_CannotChangeTicketStatus_Returns403Forbidden()
    {
        var userToken = await RegisterAndGetTokenAsync("Normal User", "user_status@test.com");
        SetAuthToken(userToken);

        var createRes = await _client.PostAsJsonAsync("/api/Ticket", new
        {
            title = "Status Test",
            description = "Testing status lock"
        });
        var createdTicket = await createRes.Content.ReadFromJsonAsync<TicketDto>();

        var patchRes = await _client.PatchAsJsonAsync($"/api/Ticket/{createdTicket!.Id}/status", new
        {
            status = "Closed"
        });
        Assert.Equal(HttpStatusCode.Forbidden, patchRes.StatusCode);
    }

    // 5. An Admin can update ticket status (returns 204 NoContent)
    [Fact]
    public async Task Admin_CanChangeTicketStatus()
    {
        var userToken = await RegisterAndGetTokenAsync("Ticket Creator", "creator_admin@test.com");
        SetAuthToken(userToken);

        var createRes = await _client.PostAsJsonAsync("/api/Ticket", new
        {
            title = "Admin Review Ticket",
            description = "Needs admin attention"
        });
        var createdTicket = await createRes.Content.ReadFromJsonAsync<TicketDto>();

        var adminToken = await LoginAdminAndGetTokenAsync();
        SetAuthToken(adminToken);

        var patchRes = await _client.PatchAsJsonAsync($"/api/Ticket/{createdTicket!.Id}/status", new
        {
            status = "InProgress"
        });
        Assert.Equal(HttpStatusCode.NoContent, patchRes.StatusCode);
    }

    // 6. A User cannot edit a ticket that is no longer Open (returns 400 Bad Request)
    [Fact]
    public async Task User_CannotEditTicket_WhenStatusIsNotOpen()
    {
        var userToken = await RegisterAndGetTokenAsync("Owner User", "owner_closed@test.com");
        SetAuthToken(userToken);

        var createRes = await _client.PostAsJsonAsync("/api/Ticket", new
        {
            title = "Will Be Closed",
            description = "Initial description"
        });
        var createdTicket = await createRes.Content.ReadFromJsonAsync<TicketDto>();

        var adminToken = await LoginAdminAndGetTokenAsync();
        SetAuthToken(adminToken);
        await _client.PatchAsJsonAsync($"/api/Ticket/{createdTicket!.Id}/status", new
        {
            status = "Closed"
        });

        SetAuthToken(userToken);
        var putRes = await _client.PutAsJsonAsync($"/api/Ticket/{createdTicket!.Id}", new
        {
            title = "Attempted Edit",
            description = "Should fail"
        });
        Assert.Equal(HttpStatusCode.BadRequest, putRes.StatusCode);
    }
}
