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
}
