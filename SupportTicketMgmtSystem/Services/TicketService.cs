using Microsoft.EntityFrameworkCore;
using SupportTicketMgmtSystem.Data;
using SupportTicketMgmtSystem.DTOs;
using SupportTicketMgmtSystem.Models;

namespace SupportTicketMgmtSystem.Services;

public interface ITicketService
{
    Task<TicketResponseDto> CreateAsync(CreateTicketDto dto, int userId);
    Task<PagedTicketsDto> GetAllAsync(int userId, string role, string? status, int page, int pageSize);
    Task<TicketResponseDto?> GetByIdAsync(int id, int userId, string role);
    Task<(bool Found, string? Error)> UpdateAsync(int id, UpdateTicketDto dto, int userId, string role);

    Task<(bool Found, string? Error)> ChangeStatusAsync(int id, ChangeStatusDto dto);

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
        var ticket = new Ticket(dto.Title, dto.Description, userId);
        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync();

        var user = await _db.Users.FindAsync(userId);
        return ToDto(ticket, user?.Name ?? "Unknown");
    }

    public async Task<PagedTicketsDto> GetAllAsync(int userId,string role, string? status, int page, int pageSize)
    {
        var query = _db.Tickets.Include(t => t.CreatedBy).AsQueryable();

        if (role != UserRole.Admin.ToString())
            query = query.Where(t => t.CreatedById == userId);

        if (!string.IsNullOrEmpty(status) && Enum.TryParse<TicketStatus>(status, true, out var parsedStatus))
            query = query.Where(t => t.Status == parsedStatus);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => ToDto(t, t.CreatedBy != null ? t.CreatedBy.Name : "Unknown"))
            .ToListAsync();

        return new PagedTicketsDto(items, totalCount, page, pageSize);
    }

    public async Task<TicketResponseDto?> GetByIdAsync(int id, int userId, string role)
    {
        var ticket = await _db.Tickets.Include(t => t.CreatedBy).FirstOrDefaultAsync(i => i.Id == id);

        if (ticket == null || (role != "Admin" && ticket.CreatedById != userId))
            return null;

        return ToDto(ticket, ticket.CreatedBy?.Name ?? "Unknown");
    }

    public async Task<(bool Found, string? Error)> UpdateAsync(int id, UpdateTicketDto dto, int userId, string role)
    {
        var ticket = await _db.Tickets.FirstOrDefaultAsync(t => t.Id == id);

        if (ticket == null || (role != "Admin" && ticket.CreatedById != userId))
            return (false, null);

        if (ticket.Status != TicketStatus.Open)
            return (true, "Only Open tickets can be edited.");

        ticket.UpdateDetails(dto.Title, dto.Description);
        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Found, string? Error)> ChangeStatusAsync(int id, ChangeStatusDto dto)
    {
        var ticket = await _db.Tickets.FirstOrDefaultAsync(t => t.Id == id);
        if (ticket == null)
            return (false, null);

        if (!Enum.TryParse<TicketStatus>(dto.Status, true, out var newStatus))
            return (true, "Invalid status. Use Open, InProgress, or Closed.");

        ticket.ChangeStatus(newStatus);
        await _db.SaveChangesAsync();
        return (true, null);
    }

    private static TicketResponseDto ToDto(Ticket t, string creatorName) =>
      new(t.Id, t.Title, t.Description, t.Status.ToString(), creatorName, t.CreatedAt, t.UpdatedAt);
}
