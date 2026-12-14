using TeamDesk.Domain.Enums;

namespace TeamDesk.Domain.Entities;

/// <summary>
/// The "outbox": emails are first saved here, then a background job sends them.
/// If the mail server is down, nothing breaks; the job simply tries again later.
/// </summary>
public class EmailMessage
{
    public Guid Id { get; set; }
    public string ToEmail { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;

    public EmailStatus Status { get; set; } = EmailStatus.Pending;
    public int Attempts { get; set; }
    public string? LastError { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? SentAt { get; set; }

    public const int MaxAttempts = 5;
}
