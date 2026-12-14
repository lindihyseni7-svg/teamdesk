namespace TeamDesk.Domain.Entities;

/// <summary>Only the file's details live in the database. The file itself is stored on disk.</summary>
public class Attachment
{
    public Guid Id { get; set; }

    public Guid TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;

    public Guid? CommentId { get; set; }
    public Comment? Comment { get; set; }

    public Guid UploadedById { get; set; }
    public User UploadedBy { get; set; } = null!;

    /// <summary>The original name, shown to users, e.g. "screenshot.png".</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>The generated name on disk, e.g. "2026/12/3f2a...png". Never taken from the user.</summary>
    public string StoragePath { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime CreatedAt { get; set; }
}
