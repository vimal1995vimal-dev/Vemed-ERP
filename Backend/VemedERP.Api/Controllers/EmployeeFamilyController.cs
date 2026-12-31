using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VemedERP.Api.Data;
using VemedERP.Api.Models;

namespace VemedERP.Api.Controllers;

[ApiController]
[Route("api/self-service/family")]
[Authorize(Roles = "Employee")]
[AutoValidateAntiforgeryToken]
public sealed class EmployeeFamilyController(VemedDbContext db) : ControllerBase
{
    private async Task<int?> CurrentEmployeeId(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return await db.Employees.Where(x => x.UserId == userId && x.IsActive)
            .Select(x => (int?)x.Id).SingleOrDefaultAsync(ct);
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var employeeId = await CurrentEmployeeId(ct);
        if (!employeeId.HasValue) return NotFound(new { message = "No active employee link found." });
        var items = await db.EmployeeDependents.AsNoTracking().Where(x => x.EmployeeId == employeeId)
            .OrderBy(x => x.FullName).Select(x => new DependentResponse(
                x.Id, x.FullName, x.Relationship, x.DateOfBirth, x.Phone, x.IsEmergencyContact))
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost]
    public async Task<IActionResult> Create(DependentRequest request, CancellationToken ct)
    {
        var employeeId = await CurrentEmployeeId(ct);
        if (!employeeId.HasValue) return NotFound(new { message = "No active employee link found." });
        var validation = Validate(request);
        if (validation is not null) return BadRequest(new { message = validation });
        var item = new EmployeeDependent
        {
            EmployeeId = employeeId.Value, FullName = request.FullName.Trim(),
            Relationship = request.Relationship.Trim(), DateOfBirth = request.DateOfBirth,
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            IsEmergencyContact = request.IsEmergencyContact
        };
        db.EmployeeDependents.Add(item);
        await db.SaveChangesAsync(ct);
        return Created("/api/self-service/family", new { item.Id });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, DependentRequest request, CancellationToken ct)
    {
        var employeeId = await CurrentEmployeeId(ct);
        if (!employeeId.HasValue) return NotFound(new { message = "No active employee link found." });
        var validation = Validate(request);
        if (validation is not null) return BadRequest(new { message = validation });
        var item = await db.EmployeeDependents.SingleOrDefaultAsync(x => x.Id == id && x.EmployeeId == employeeId, ct);
        if (item is null) return NotFound();
        item.FullName = request.FullName.Trim();
        item.Relationship = request.Relationship.Trim();
        item.DateOfBirth = request.DateOfBirth;
        item.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        item.IsEmergencyContact = request.IsEmergencyContact;
        await db.SaveChangesAsync(ct);
        return Ok(new { item.Id });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var employeeId = await CurrentEmployeeId(ct);
        if (!employeeId.HasValue) return NotFound(new { message = "No active employee link found." });
        var item = await db.EmployeeDependents.SingleOrDefaultAsync(x => x.Id == id && x.EmployeeId == employeeId, ct);
        if (item is null) return NotFound();
        db.EmployeeDependents.Remove(item);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static string? Validate(DependentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 160)
            return "Dependent name is required and must be 160 characters or fewer.";
        if (string.IsNullOrWhiteSpace(request.Relationship) || request.Relationship.Trim().Length > 40)
            return "Relationship is required and must be 40 characters or fewer.";
        if (request.Phone is { Length: > 30 }) return "Phone must be 30 characters or fewer.";
        if (request.DateOfBirth.HasValue && request.DateOfBirth.Value > DateOnly.FromDateTime(DateTime.UtcNow))
            return "Date of birth cannot be in the future.";
        return null;
    }
}

public sealed record DependentRequest(string FullName, string Relationship, DateOnly? DateOfBirth,
    string? Phone, bool IsEmergencyContact);
public sealed record DependentResponse(int Id, string FullName, string Relationship,
    DateOnly? DateOfBirth, string? Phone, bool IsEmergencyContact);
