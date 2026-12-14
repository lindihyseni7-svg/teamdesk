namespace TeamDesk.Dtos;

public record SlaPolicyDto(string Priority, int FirstResponseMinutes, int ResolutionMinutes);

public record UpdateSlaPolicyRequest(int FirstResponseMinutes, int ResolutionMinutes);
