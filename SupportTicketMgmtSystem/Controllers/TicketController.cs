using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupportTicketMgmtSystem.DTOs;
using SupportTicketMgmtSystem.Services;
using System.Security.Claims;

namespace SupportTicketMgmtSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TicketController : ControllerBase
{
    private readonly ITicketService _ticketService;
    public TicketController(ITicketService ticketService)
    {
        _ticketService = ticketService;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string CurrentUserRole => User.FindFirstValue(ClaimTypes.Role)!;

    [HttpPost]
    public async Task<IActionResult> Create(CreateTicketDto dto)
    {
        var created = await _ticketService.CreateAsync(dto, CurrentUserId);
        return Ok(created);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 5)
    {
        if (page < 1)
            page = 1;
        if (pageSize < 1 || pageSize > 50) pageSize = 5;

        var result = await _ticketService.GetAllAsync(CurrentUserId, CurrentUserRole, status, page, pageSize);

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var ticket = await _ticketService.GetByIdAsync(id, CurrentUserId, CurrentUserRole);
        if (ticket == null)
            return NotFound(new { message = "Ticket not found." });

        return Ok(ticket);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, UpdateTicketDto dto)
    {
        var (found, error) = await _ticketService.UpdateAsync(id, dto, CurrentUserId, CurrentUserRole);
        if (!found)
            return NotFound(new { message = "Ticket not found." });

        if (error != null)
            return BadRequest(new { message = error });

        return NoContent();
    }

    [HttpPatch("{id}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ChangeStatus(int id, ChangeStatusDto dto)
    {
        var (found, error) = await _ticketService.ChangeStatusAsync(id, dto);
        if (!found)
            return NotFound(new { message = "Ticket not found." });

        if (error != null)
            return BadRequest(new { message = error });

        return NoContent();
    }
}
