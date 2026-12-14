using System.ComponentModel.DataAnnotations;

namespace TeamDesk.Dtos;

public record CommentDto(
    Guid Id,
    Guid AuthorId,
    string AuthorName,
    string AuthorRole,
    string Body,
    bool IsInternal,
    DateTime CreatedAt,
    DateTime? EditedAt,
    IReadOnlyList<AttachmentDto> Attachments);

public record AddCommentRequest([Required, MaxLength(5000)] string Body, bool IsInternal = false);

public record EditCommentRequest([Required, MaxLength(5000)] string Body);
