import { useState } from "react";

const API_URL = "https://localhost:7032/api";

export default function App() {
  // Check if user is already saved in browser storage
  const [user, setUser] = useState(() => {
    const saved = localStorage.getItem("user");
    return saved ? JSON.parse(saved) : null;
  });

  // Switch between "login" and "register"
  const [screen, setScreen] = useState("login");

  // Form inputs
  const [name, setName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(false);

  // Handle Login or Register button click
  async function handleSubmit(e) {
    e.preventDefault();
    setError("");
    setLoading(true);

    const endpoint = screen === "login" ? "/Auth/login" : "/Auth/register";
    const body = screen === "login" ? { email, password } : { name, email, password };

    try {
      const response = await fetch(API_URL + endpoint, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
      });

      const data = await response.json();

      if (!response.ok) {
        setError(data.message || "Something went wrong.");
        setLoading(false);
        return;
      }

      localStorage.setItem("user", JSON.stringify(data));
      setUser(data);
    } catch (err) {
      setError("Cannot reach backend. Check if Visual Studio is running and port matches.");
    } finally {
      setLoading(false);
    }
  }

  // Handle Logout
  function handleLogout() {
    localStorage.removeItem("user");
    setUser(null);
    setName("");
    setEmail("");
    setPassword("");
  }

  // 1. LOGGED-IN VIEW
  if (user) {
    return (
      <div style={{ maxWidth: 600, margin: "40px auto", fontFamily: "sans-serif" }}>
        <div style={{ display: "flex", justifyContent: "space-between", borderBottom: "1px solid #ccc", paddingBottom: 10 }}>
          <span>Logged in as: <b>{user.name}</b> ({user.role})</span>
          <button onClick={handleLogout}>Logout</button>
        </div>

        <h2>Support Tickets Dashboard</h2>
        <p></p>
      </div>
    );
  }

  return (
    <div style={{ maxWidth: 350, margin: "60px auto", fontFamily: "sans-serif" }}>
      <h2>{screen === "login" ? "Login" : "Register"}</h2>

      {error && <p style={{ color: "red" }}>{error}</p>}

      <form onSubmit={handleSubmit}>
        {screen === "register" && (
          <div style={{ marginBottom: 12 }}>
            <label>Name:</label><br />
            <input
              type="text"
              value={name}
              onChange={(e) => setName(e.target.value)}
              required
              style={{ width: "100%", padding: 6 }}
            />
          </div>
        )}

        <div style={{ marginBottom: 12 }}>
          <label>Email:</label><br />
          <input
            type="email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            required
            style={{ width: "100%", padding: 6 }}
          />
        </div>

        <div style={{ marginBottom: 12 }}>
          <label>Password (min 6 chars):</label><br />
          <input
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            minLength={6}
            required
            style={{ width: "100%", padding: 6 }}
          />
        </div>

        <button type="submit" disabled={loading} style={{ padding: "8px 16px" }}>
          {loading ? "Please wait..." : screen === "login" ? "Login" : "Create Account"}
        </button>
      </form>

      <p style={{ marginTop: 15 }}>
        {screen === "login" ? (
          <>No account? <button type="button" onClick={() => { setScreen("register"); setError(""); }}>Register</button></>
        ) : (
          <>Already have an account? <button type="button" onClick={() => { setScreen("login"); setError(""); }}>Login</button></>
        )}
      </p>
    </div>
  );
}
