namespace TeamDesk.Application.SlaPolicies;

public record SlaPolicyDto(string Priority, int FirstResponseMinutes, int ResolutionMinutes);

public record UpdateSlaPolicyRequest(int FirstResponseMinutes, int ResolutionMinutes);
