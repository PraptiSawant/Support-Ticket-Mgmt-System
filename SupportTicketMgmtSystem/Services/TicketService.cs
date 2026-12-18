using Microsoft.EntityFrameworkCore;
using SupportTicketMgmtSystem.Data;
using SupportTicketMgmtSystem.DTOs;
using SupportTicketMgmtSystem.Models;

namespace SupportTicketMgmtSystem.Services;

public interface ITicketService
{
    Task<TicketResponseDto> CreateAsync(CreateTicketDto dto, int userId);
    Task<PagedTicketsDto> GetAllAsync(int userId, string role, string? status, int page, int pageSize);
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

    private static TicketResponseDto ToDto(Ticket t, string creatorName) =>
      new(t.Id, t.Title, t.Description, t.Status.ToString(), creatorName, t.CreatedAt, t.UpdatedAt);
}
