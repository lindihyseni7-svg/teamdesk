namespace TeamDesk.Domain.Entities;

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public int? DefaultTeamId { get; set; }
    public Team? DefaultTeam { get; set; }
}
