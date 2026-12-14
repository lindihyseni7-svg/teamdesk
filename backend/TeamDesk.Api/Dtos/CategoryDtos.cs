namespace TeamDesk.Dtos;

public record CategoryDto(int Id, string Name, bool IsActive, int? DefaultTeamId, string? DefaultTeamName);

public record SaveCategoryRequest(string Name, int? DefaultTeamId, bool IsActive = true);
