using SupportTicketMgmtSystem.Data;
using SupportTicketMgmtSystem.DTOs;

namespace SupportTicketMgmtSystem.Services;

public interface ITicketService
{
    Task<TicketResponseDto> CreateAsync(CreateTicketDto dto, int userId);
}
public class TicketService : ITicketService
{
    private readonly AppDbContext _db;

    public TicketService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<TicketResponseDto> CreateAsync(CreateTicketDto dto, int userId)
    {
        var ticket = new Models.Ticket(dto.Title, dto.Description, userId);
        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync();
        return new TicketResponseDto(
            ticket.Id,
            ticket.Title,
            ticket.Description,
            ticket.Status.ToString(),
            (await _db.Users.FindAsync(userId))!.Name,
            ticket.CreatedAt,
            ticket.UpdatedAt
        );
    }
}
