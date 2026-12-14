namespace TeamDesk.Application.Comments;

public interface ICommentService
{
    Task<IReadOnlyList<CommentDto>> GetForTicketAsync(Guid ticketId, CancellationToken cancellationToken);
    Task<CommentDto> AddAsync(Guid ticketId, AddCommentRequest request, CancellationToken cancellationToken);
    Task<CommentDto> EditAsync(Guid commentId, EditCommentRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(Guid commentId, CancellationToken cancellationToken);
}
