using System.ComponentModel.DataAnnotations;

namespace TeamDesk.Dtos;

public record CategoryDto(int Id, string Name, bool IsActive, int? DefaultTeamId, string? DefaultTeamName);

public record SaveCategoryRequest([Required, MaxLength(100)] string Name, int? DefaultTeamId, bool IsActive = true);
