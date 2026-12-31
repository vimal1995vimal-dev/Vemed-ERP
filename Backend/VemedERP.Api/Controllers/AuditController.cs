using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VemedERP.Api.Data;
using VemedERP.Api.Security;

namespace VemedERP.Api.Controllers;

[ApiController]
[Route("api/admin/audit")]
[Authorize(Roles = VemedRoles.AdminAccess)]
public sealed class AuditController(VemedDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(int page = 1, int pageSize = 100, CancellationToken ct = default)
    {
        if (page < 1 || pageSize is < 1 or > 200)
            return BadRequest(new { message = "Page must be positive and pageSize must be 1–200." });
        var query = db.AuditEvents.AsNoTracking().OrderByDescending(x => x.OccurredUtc);
        var total = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new { x.Id, x.UserId, x.Action, x.Path, x.HttpMethod, x.StatusCode, x.OccurredUtc })
            .ToListAsync(ct);
        return Ok(new { page, pageSize, total, items });
    }
}
