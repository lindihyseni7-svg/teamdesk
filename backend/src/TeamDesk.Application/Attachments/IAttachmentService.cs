namespace TeamDesk.Application.Attachments;

public interface IAttachmentService
{
    Task<IReadOnlyList<AttachmentDto>> GetForTicketAsync(Guid ticketId, CancellationToken cancellationToken);
    Task<AttachmentDto> UploadAsync(Guid ticketId, Guid? commentId, UploadFile file, CancellationToken cancellationToken);
    Task<FileDownload> DownloadAsync(Guid attachmentId, CancellationToken cancellationToken);
    Task DeleteAsync(Guid attachmentId, CancellationToken cancellationToken);
}
