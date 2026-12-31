using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VemedERP.Api.Data;
using VemedERP.Api.Models;

namespace VemedERP.Api.Security;

public sealed class AuditMiddleware(RequestDelegate next, ILogger<AuditMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, VemedDbContext db)
    {
        var method = context.Request.Method;
        var path = context.Request.Path.Value ?? "/";
        var shouldAudit = path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase) &&
            method is "POST" or "PUT" or "PATCH" or "DELETE" &&
            !path.StartsWith("/api/auth/login", StringComparison.OrdinalIgnoreCase) &&
            !path.StartsWith("/api/auth/bootstrap-admin", StringComparison.OrdinalIgnoreCase) &&
            !path.StartsWith("/api/auth/csrf-token", StringComparison.OrdinalIgnoreCase);

        try
        {
            await next(context);
        }
        catch
        {
            if (shouldAudit) context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            throw;
        }
        finally
        {
            if (shouldAudit)
            {
                try
                {
                    db.AuditEvents.Add(new AuditEvent
                    {
                        UserId = context.User.FindFirstValue(ClaimTypes.NameIdentifier),
                        Action = method,
                        Path = path.Length <= 500 ? path : path[..500],
                        HttpMethod = method,
                        StatusCode = context.Response.StatusCode,
                        OccurredUtc = DateTime.UtcNow
                    });
                    await db.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Could not persist audit event for {Method} {Path}", method, path);
                }
            }
        }
    }
}
