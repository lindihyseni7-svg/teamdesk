using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeamDesk.Application.Comments;

namespace TeamDesk.Api.Controllers;

[ApiController]
[Authorize]
public class CommentsController(ICommentService comments) : ControllerBase
{
    [HttpGet("api/tickets/{ticketId:guid}/comments")]
    [ProducesResponseType<IReadOnlyList<CommentDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetForTicket(Guid ticketId, CancellationToken cancellationToken) =>
        Ok(await comments.GetForTicketAsync(ticketId, cancellationToken));

    [HttpPost("api/tickets/{ticketId:guid}/comments")]
    [ProducesResponseType<CommentDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Add(Guid ticketId, AddCommentRequest request, CancellationToken cancellationToken)
    {
        var comment = await comments.AddAsync(ticketId, request, cancellationToken);
        return Created($"/api/tickets/{ticketId}/comments", comment);
    }

    [HttpPut("api/comments/{id:guid}")]
    [ProducesResponseType<CommentDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Edit(Guid id, EditCommentRequest request, CancellationToken cancellationToken) =>
        Ok(await comments.EditAsync(id, request, cancellationToken));

    [HttpDelete("api/comments/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await comments.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
