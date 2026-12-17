using System.ComponentModel.DataAnnotations;

namespace SupportTicketMgmtSystem.Models;

public enum TicketStatus
{
    Open,
    InProgress,
    Closed
}

public class Ticket
{
    public int Id { get; protected set; }

    [Required, MaxLength(150)]
    public string Title { get; protected set; }

    [Required, MaxLength(2000)]
    public string Description { get; protected set; }

    public TicketStatus Status { get; protected set; } = TicketStatus.Open;

    public int CreatedById { get; protected set; }
    public User? CreatedBy { get; protected set; }

    public DateTime CreatedAt { get; protected set; }
    public DateTime UpdatedAt { get; protected set; }

    protected Ticket() { }

    public Ticket(string title, string description, int createdById)
    {
        Title = title.Trim();
        Description = description.Trim();
        Status = TicketStatus.Open;
        CreatedById = createdById;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateDetails(string title, string description)
    {
        Title = title.Trim();
        Description = description.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void ChangeStatus(TicketStatus newStatus)
    {
        Status = newStatus;
        UpdatedAt = DateTime.UtcNow;
    }
}
