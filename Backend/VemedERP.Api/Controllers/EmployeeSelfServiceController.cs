using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VemedERP.Api.Data;

namespace VemedERP.Api.Controllers;

[ApiController]
[Route("api/self-service")]
[Authorize(Roles = "Employee")]
[AutoValidateAntiforgeryToken]
public sealed class EmployeeSelfServiceController(VemedDbContext db) : ControllerBase
{
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

        var profile = await db.Employees.AsNoTracking()
            .Where(x => x.UserId == userId && x.IsActive)
            .Select(x => new EmployeeProfileResponse(
                x.EmployeeCode, x.FullName, x.Department, x.Designation,
                x.EmploymentType, x.Email, x.Phone, x.JoiningDate))
            .SingleOrDefaultAsync(ct);

        return profile is null
            ? NotFound(new { message = "No active Employee Master record is linked to this account. Contact HR." })
            : Ok(profile);
    }

    [HttpPut("profile/contact")]
    public async Task<IActionResult> UpdateContact(UpdateEmployeeContactRequest request, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

        var employee = await db.Employees
            .SingleOrDefaultAsync(x => x.UserId == userId && x.IsActive, ct);
        if (employee is null)
            return NotFound(new { message = "No active Employee Master record is linked to this account. Contact HR." });

        var phone = request.Phone?.Trim();
        if (phone is { Length: > 30 })
            return BadRequest(new { message = "Phone number must be 30 characters or fewer." });

        employee.Phone = string.IsNullOrWhiteSpace(phone) ? null : phone;
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "Contact details updated.", phone = employee.Phone });
    }
}

public sealed record EmployeeProfileResponse(
    string EmployeeCode,
    string FullName,
    string? Department,
    string? Designation,
    string? EmploymentType,
    string? Email,
    string? Phone,
    DateOnly? JoiningDate);

public sealed record UpdateEmployeeContactRequest(string? Phone);
