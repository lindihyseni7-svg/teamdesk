using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeamDesk.Application.Attachments;

namespace TeamDesk.Api.Controllers;

[ApiController]
[Authorize]
public class AttachmentsController(IAttachmentService attachments) : ControllerBase
{
    [HttpGet("api/tickets/{ticketId:guid}/attachments")]
    [ProducesResponseType<IReadOnlyList<AttachmentDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetForTicket(Guid ticketId, CancellationToken cancellationToken) =>
        Ok(await attachments.GetForTicketAsync(ticketId, cancellationToken));

    /// <summary>Upload as multipart/form-data with a "file" field and an optional "commentId".</summary>
    [HttpPost("api/tickets/{ticketId:guid}/attachments")]
    [RequestSizeLimit(AttachmentService.MaxFileSizeBytes + 1024 * 1024)]
    [ProducesResponseType<AttachmentDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Upload(Guid ticketId, IFormFile file, [FromForm] Guid? commentId, CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        var upload = new UploadFile(stream, file.FileName, file.ContentType, file.Length);

        var attachment = await attachments.UploadAsync(ticketId, commentId, upload, cancellationToken);
        return Created($"/api/attachments/{attachment.Id}", attachment);
    }

    [HttpGet("api/attachments/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var download = await attachments.DownloadAsync(id, cancellationToken);
        return File(download.Content, download.ContentType, download.FileName);
    }

    [HttpDelete("api/attachments/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await attachments.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
