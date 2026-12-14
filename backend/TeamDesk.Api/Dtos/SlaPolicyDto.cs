using System.ComponentModel.DataAnnotations;

namespace TeamDesk.Dtos;

public record SlaPolicyDto(string Priority, int FirstResponseMinutes, int ResolutionMinutes);

// 43200 minutes = 30 days
public record UpdateSlaPolicyRequest(
    [Range(1, 43200)] int FirstResponseMinutes,
    [Range(1, 43200)] int ResolutionMinutes);
