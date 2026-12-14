namespace TeamDesk.Domain.Entities;

public class Comment
{
    public Guid Id { get; set; }

    public Guid TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;

    public Guid AuthorId { get; set; }
    public User Author { get; set; } = null!;

    public string Body { get; set; } = string.Empty;

    /// <summary>Internal notes are written by staff and never shown to the customer.</summary>
    public bool IsInternal { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? EditedAt { get; set; }

    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();

    public static readonly TimeSpan EditWindow = TimeSpan.FromMinutes(15);

    public bool CanBeEditedBy(Guid userId, DateTime nowUtc) =>
        AuthorId == userId && nowUtc - CreatedAt <= EditWindow;
}
