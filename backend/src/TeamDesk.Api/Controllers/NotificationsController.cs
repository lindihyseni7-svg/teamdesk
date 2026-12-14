using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeamDesk.Application.Common.Models;
using TeamDesk.Application.Notifications;

namespace TeamDesk.Api.Controllers;

/// <summary>The signed-in user's own notifications (the bell icon).</summary>
[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController(INotificationService notifications) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<NotificationDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine([FromQuery] NotificationQuery query, CancellationToken cancellationToken) =>
        Ok(await notifications.GetMineAsync(query, cancellationToken));

    [HttpGet("unread-count")]
    [ProducesResponseType<UnreadCountDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken) =>
        Ok(await notifications.GetUnreadCountAsync(cancellationToken));

    [HttpPatch("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken)
    {
        await notifications.MarkAsReadAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPatch("read-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        await notifications.MarkAllAsReadAsync(cancellationToken);
        return NoContent();
    }
}
