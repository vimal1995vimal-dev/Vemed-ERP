using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VemedERP.Api.Data;

namespace VemedERP.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
[AutoValidateAntiforgeryToken]
public sealed class NotificationsController(VemedDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Mine(bool unreadOnly = false, int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest(new { message = "Page must be positive and pageSize must be 1–100." });
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var query = db.UserNotifications.AsNoTracking().Where(x => x.UserId == userId);
        if (unreadOnly) query = query.Where(x => x.ReadUtc == null);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedUtc).Skip((page - 1) * pageSize)
            .Take(pageSize).Select(x => new { x.Id, x.Title, x.Message, x.Link, x.CreatedUtc, x.ReadUtc })
            .ToListAsync(ct);
        return Ok(new { page, pageSize, total, items });
    }

    [HttpPut("{id:long}/read")]
    public async Task<IActionResult> MarkRead(long id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var item = await db.UserNotifications.SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);
        if (item is null) return NotFound();
        item.ReadUtc ??= DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { item.Id, item.ReadUtc });
    }
}
