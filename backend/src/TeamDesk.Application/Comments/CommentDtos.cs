using TeamDesk.Application.Attachments;

namespace TeamDesk.Application.Comments;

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

public record AddCommentRequest(string Body, bool IsInternal = false);

public record EditCommentRequest(string Body);
