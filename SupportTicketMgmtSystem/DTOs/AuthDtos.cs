using SupportTicketMgmtSystem.Models;
using System.ComponentModel.DataAnnotations;

namespace SupportTicketMgmtSystem.DTOs;

public record RegisterDto(
    [Required] string Name,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password
);

public record LoginDto(
    [Required, EmailAddress] string Email,
    [Required] string Password
);

public record AuthResponseDto(
    string Token,
    string Name,
    string role
    );
