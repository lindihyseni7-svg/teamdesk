namespace TeamDesk.Application.Attachments;

public record AttachmentDto(
    Guid Id,
    Guid? CommentId,
    string FileName,
    string ContentType,
    long SizeBytes,
    Guid UploadedById,
    string UploadedByName,
    DateTime CreatedAt);

/// <summary>The uploaded file, without any ASP.NET type, so this layer stays independent of HTTP.</summary>
public record UploadFile(Stream Content, string FileName, string ContentType, long Length);

public record FileDownload(Stream Content, string FileName, string ContentType);
