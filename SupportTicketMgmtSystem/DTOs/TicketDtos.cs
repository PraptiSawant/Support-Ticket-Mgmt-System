using System.ComponentModel.DataAnnotations;

namespace SupportTicketMgmtSystem.DTOs;

public record CreateTicketDto(
    [Required, MaxLength(150)] string Title,
    [Required, MaxLength(2000)] string Description
);

public record UpdateTicketDto(
    [Required, MaxLength(150)] string Title,
    [Required, MaxLength(2000)] string Description
);

public record ChangeStatusDto(
    [Required] string Status
);

public record TicketResponseDto(
    int Id,
    string Title,
    string Description,
    string Status,
    string CreatedByName,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record PagedTicketsDto(
    List<TicketResponseDto> Items,
    int TotalCount,
    int Page,
    int PageSize
);
