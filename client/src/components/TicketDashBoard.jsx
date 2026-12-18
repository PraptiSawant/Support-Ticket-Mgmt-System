import { useState, useEffect } from "react";

const TICKET_API = "https://localhost:7032/api/Ticket";

export default function TicketDashboard({ user, onLogout }) {
  const [tickets, setTickets] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [statusFilter, setStatusFilter] = useState("");
  const [page, setPage] = useState(1);
  const pageSize = 5;
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");

  // Create form
  const [newTitle, setNewTitle] = useState("");
  const [newDesc, setNewDesc] = useState("");

  // Details & Edit
  const [selectedTicket, setSelectedTicket] = useState(null);
  const [editTitle, setEditTitle] = useState("");
  const [editDesc, setEditDesc] = useState("");

  useEffect(() => {
    fetchTickets();
  }, [statusFilter, page]);

  async function fetchTickets() {
    setLoading(true);
    setError("");

    const params = new URLSearchParams({ page, pageSize });
    if (statusFilter) params.append("status", statusFilter);

    try {
      const res = await fetch(`${TICKET_API}?${params}`, {
        headers: { Authorization: `Bearer ${user.token}` },
      });

      if (res.status === 401) {
        onLogout();
        return;
      }

      const data = await res.json();
      setTickets(data.items || []);
      setTotalCount(data.totalCount || 0);
    } catch (err) {
      setError("Failed to load tickets.");
    } finally {
      setLoading(false);
    }
  }

  async function handleCreateTicket(e) {
    e.preventDefault();
    setError("");

    try {
      const res = await fetch(TICKET_API, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          Authorization: `Bearer ${user.token}`,
        },
        body: JSON.stringify({ title: newTitle, description: newDesc }),
      });

      if (!res.ok) {
        const data = await res.json();
        setError(data.message || "Could not create ticket.");
        return;
      }

      setNewTitle("");
      setNewDesc("");
      setPage(1);
      fetchTickets();
    } catch (err) {
      setError("Error creating ticket.");
    }
  }

  async function openDetails(id) {
    setError("");
    try {
      const res = await fetch(`${TICKET_API}/${id}`, {
        headers: { Authorization: `Bearer ${user.token}` },
      });
      if (!res.ok) {
        setError("Ticket not found or inaccessible.");
        return;
      }
      const data = await res.json();
      setSelectedTicket(data);
      setEditTitle(data.title);
      setEditDesc(data.description);
    } catch (err) {
      setError("Error loading ticket details.");
    }
  }

  async function handleSaveEdit(e) {
    e.preventDefault();
    setError("");

    try {
      const res = await fetch(`${TICKET_API}/${selectedTicket.id}`, {
        method: "PUT",
        headers: {
          "Content-Type": "application/json",
          Authorization: `Bearer ${user.token}`,
        },
        body: JSON.stringify({ title: editTitle, description: editDesc }),
      });

      if (!res.ok) {
        const data = await res.json();
        setError(data.message || "Could not update ticket.");
        return;
      }

      setSelectedTicket(null);
      fetchTickets();
    } catch (err) {
      setError("Error updating ticket.");
    }
  }

  async function handleChangeStatus(newStatus) {
    setError("");
    try {
      const res = await fetch(`${TICKET_API}/${selectedTicket.id}/status`, {
        method: "PATCH",
        headers: {
          "Content-Type": "application/json",
          Authorization: `Bearer ${user.token}`,
        },
        body: JSON.stringify({ status: newStatus }),
      });

      if (!res.ok) {
        setError("Failed to update status.");
        return;
      }

      openDetails(selectedTicket.id);
      fetchTickets();
    } catch (err) {
      setError("Error changing status.");
    }
  }

  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));

  return (
    <div style={{ maxWidth: 750, margin: "30px auto", fontFamily: "sans-serif" }}>
      {/* Navbar */}
      <div style={{ display: "flex", justifyContent: "space-between", borderBottom: "1px solid #ccc", paddingBottom: 10 }}>
        <span>Logged in as: <b>{user.name}</b> ({user.role})</span>
        <button onClick={onLogout}>Logout</button>
      </div>

      {error && <p style={{ color: "red" }}>{error}</p>}

      {/* DETAIL / EDIT VIEW */}
      {selectedTicket ? (
        <div style={{ marginTop: 20 }}>
          <button onClick={() => setSelectedTicket(null)}>← Back to Ticket List</button>
          <h2>Ticket #{selectedTicket.id}</h2>
          <p><b>Status:</b> {selectedTicket.status}</p>
          <p><b>Created By:</b> {selectedTicket.createdByName}</p>
          <p><b>Created At (UTC):</b> {new Date(selectedTicket.createdAt).toLocaleString()}</p>
          <p><b>Updated At (UTC):</b> {new Date(selectedTicket.updatedAt).toLocaleString()}</p>

          {/* Admin Status Control */}
          {user.role === "Admin" && (
            <div style={{ margin: "15px 0", padding: 10, border: "1px solid #ccc" }}>
              <label><b>Admin — Change Status: </b></label>
              <select
                value={selectedTicket.status}
                onChange={(e) => handleChangeStatus(e.target.value)}
              >
                <option value="Open">Open</option>
                <option value="InProgress">InProgress</option>
                <option value="Closed">Closed</option>
              </select>
            </div>
          )}

          {/* User Edit Form (Only while Open) */}
          {user.role === "User" && selectedTicket.status === "Open" ? (
            <form onSubmit={handleSaveEdit} style={{ marginTop: 15 }}>
              <h3>Edit Ticket</h3>
              <div style={{ marginBottom: 10 }}>
                <label>Title (max 150 chars):</label><br />
                <input
                  value={editTitle}
                  onChange={(e) => setEditTitle(e.target.value)}
                  maxLength={150}
                  required
                  style={{ width: "100%", padding: 6 }}
                />
              </div>
              <div style={{ marginBottom: 10 }}>
                <label>Description (max 2000 chars):</label><br />
                <textarea
                  value={editDesc}
                  onChange={(e) => setEditDesc(e.target.value)}
                  maxLength={2000}
                  rows={4}
                  required
                  style={{ width: "100%", padding: 6 }}
                />
              </div>
              <button type="submit">Save Changes</button>
            </form>
          ) : (
            <div style={{ marginTop: 15 }}>
              <h3>{selectedTicket.title}</h3>
              <p>{selectedTicket.description}</p>
            </div>
          )}
        </div>
      ) : (
        /* LIST & CREATE VIEW */
        <div>
          {user.role === "User" && (
            <form onSubmit={handleCreateTicket} style={{ margin: "20px 0", padding: 15, border: "1px solid #ddd" }}>
              <h3>Raise a Support Ticket</h3>
              <div style={{ marginBottom: 10 }}>
                <input
                  placeholder="Title (required, max 150 chars)"
                  value={newTitle}
                  onChange={(e) => setNewTitle(e.target.value)}
                  maxLength={150}
                  required
                  style={{ width: "100%", padding: 6 }}
                />
              </div>
              <div style={{ marginBottom: 10 }}>
                <textarea
                  placeholder="Description (required, max 2000 chars)"
                  value={newDesc}
                  onChange={(e) => setNewDesc(e.target.value)}
                  maxLength={2000}
                  rows={3}
                  required
                  style={{ width: "100%", padding: 6 }}
                />
              </div>
              <button type="submit">Create Ticket</button>
            </form>
          )}

          {/* Header & Filter */}
          <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginTop: 20 }}>
            <h2>{user.role === "Admin" ? "All Support Tickets" : "My Support Tickets"}</h2>
            <div>
              <label>Filter by Status: </label>
              <select
                value={statusFilter}
                onChange={(e) => {
                  setStatusFilter(e.target.value);
                  setPage(1);
                }}
              >
                <option value="">All</option>
                <option value="Open">Open</option>
                <option value="InProgress">InProgress</option>
                <option value="Closed">Closed</option>
              </select>
            </div>
          </div>

          {/* Ticket Table */}
          {loading ? (
            <p>Loading tickets...</p>
          ) : tickets.length === 0 ? (
            <p>No tickets found.</p>
          ) : (
            <table border="1" cellPadding="8" style={{ width: "100%", borderCollapse: "collapse", marginTop: 10 }}>
              <thead>
                <tr>
                  <th>ID</th>
                  <th>Title</th>
                  <th>Status</th>
                  <th>Created By</th>
                  <th>Created At</th>
                  <th>Action</th>
                </tr>
              </thead>
              <tbody>
                {tickets.map((t) => (
                  <tr key={t.id}>
                    <td>{t.id}</td>
                    <td>{t.title}</td>
                    <td>{t.status}</td>
                    <td>{t.createdByName}</td>
                    <td>{new Date(t.createdAt).toLocaleDateString()}</td>
                    <td>
                      <button onClick={() => openDetails(t.id)}>View / Edit</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}

          {/* Pagination */}
          <div style={{ marginTop: 15, display: "flex", gap: 10, alignItems: "center" }}>
            <button disabled={page <= 1} onClick={() => setPage(page - 1)}>
              Previous
            </button>
            <span>Page {page} of {totalPages}</span>
            <button disabled={page >= totalPages} onClick={() => setPage(page + 1)}>
              Next
            </button>
          </div>
        </div>
      )}
    </div>
  );
}