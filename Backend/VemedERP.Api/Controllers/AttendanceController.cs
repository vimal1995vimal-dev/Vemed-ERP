using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VemedERP.Api.Data;
using VemedERP.Api.Models;
using VemedERP.Api.Security;

namespace VemedERP.Api.Controllers;

[ApiController]
[Route("api/attendance")]
[Authorize]
[AutoValidateAntiforgeryToken]
public sealed class AttendanceController(VemedDbContext db) : ControllerBase
{
    private static readonly string[] AllowedStatuses = ["Present", "Absent", "HalfDay", "Leave", "Holiday", "WeeklyOff"];

    [HttpGet("mine")]
    [Authorize(Roles = VemedRoles.Employee)]
    public async Task<IActionResult> Mine(DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var employee = await db.Employees.AsNoTracking()
            .SingleOrDefaultAsync(x => x.UserId == userId && x.IsActive, ct);
        if (employee is null)
            return NotFound(new { message = "No active Employee Master record is linked to this account." });
        var start = from ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-30));
        var end = to ?? DateOnly.FromDateTime(DateTime.UtcNow);
        if (end < start || end.DayNumber - start.DayNumber > 366)
            return BadRequest(new { message = "Date range must be valid and no longer than 367 calendar days." });

        var records = await db.AttendanceRecords.AsNoTracking()
            .Where(x => x.EmployeeId == employee.Id && x.AttendanceDate >= start && x.AttendanceDate <= end)
            .OrderByDescending(x => x.AttendanceDate)
            .Select(x => new AttendanceItemResponse(x.Id, employee.Id, employee.EmployeeCode, employee.FullName,
                x.AttendanceDate, x.InTime, x.OutTime, x.Status, x.Source, x.Note))
            .ToListAsync(ct);
        return Ok(records);
    }

    [HttpGet]
    [Authorize(Roles = VemedRoles.HrManagementAdmin)]
    public async Task<IActionResult> List(DateOnly? date, int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        if (page < 1 || pageSize is < 1 or > 200)
            return BadRequest(new { message = "Page must be positive and pageSize must be 1–200." });
        var day = date ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var query = db.AttendanceRecords.AsNoTracking().Where(x => x.AttendanceDate == day);
        var total = await query.CountAsync(ct);
        var items = await query.Join(db.Employees.AsNoTracking(), a => a.EmployeeId, e => e.Id,
                (a, e) => new AttendanceItemResponse(a.Id, e.Id, e.EmployeeCode, e.FullName,
                    a.AttendanceDate, a.InTime, a.OutTime, a.Status, a.Source, a.Note))
            .OrderBy(x => x.EmployeeCode).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return Ok(new { date = day, page, pageSize, total, items });
    }

    [HttpPut("{employeeId:int}/{date}")]
    [Authorize(Roles = VemedRoles.HrAdmin)]
    public async Task<IActionResult> Upsert(int employeeId, DateOnly date, AttendanceUpsertRequest request, CancellationToken ct)
    {
        var status = request.Status?.Trim();
        if (string.IsNullOrWhiteSpace(status) || !AllowedStatuses.Contains(status, StringComparer.Ordinal))
            return BadRequest(new { message = "Invalid attendance status." });
        if (date > DateOnly.FromDateTime(DateTime.UtcNow))
            return BadRequest(new { message = "Future attendance cannot be recorded." });
        if (request.Note is { Length: > 500 })
            return BadRequest(new { message = "Note must be 500 characters or fewer." });
        if (status is "Absent" or "Leave" or "Holiday" or "WeeklyOff")
        {
            if (request.InTime.HasValue || request.OutTime.HasValue)
                return BadRequest(new { message = "In/Out times are not allowed for this attendance status." });
        }

        var employee = await db.Employees.SingleOrDefaultAsync(x => x.Id == employeeId, ct);
        if (employee is null) return NotFound(new { message = "Employee not found." });
        if (request.InTime.HasValue && request.OutTime.HasValue && request.OutTime <= request.InTime)
        {
            var overnightShiftAssigned = await db.EmployeeShiftAssignments
                .Join(db.WorkShifts, assignment => assignment.WorkShiftId, shift => shift.Id,
                    (assignment, shift) => new { assignment, shift })
                .AnyAsync(x => x.assignment.EmployeeId == employeeId &&
                    x.assignment.EffectiveFrom <= date &&
                    (!x.assignment.EffectiveTo.HasValue || x.assignment.EffectiveTo.Value >= date) &&
                    x.shift.EndTime <= x.shift.StartTime, ct);
            if (!overnightShiftAssigned)
                return BadRequest(new { message = "Out time must be later than in time unless the employee has an overnight shift assigned." });
        }
        var record = await db.AttendanceRecords.SingleOrDefaultAsync(x =>
            x.EmployeeId == employeeId && x.AttendanceDate == date, ct);
        var now = DateTime.UtcNow;
        if (record is null)
        {
            record = new AttendanceRecord
            {
                EmployeeId = employeeId, AttendanceDate = date,
                CreatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier), CreatedUtc = now
            };
            db.AttendanceRecords.Add(record);
        }
        record.Status = status;
        record.InTime = request.InTime;
        record.OutTime = request.OutTime;
        record.Source = "Manual";
        record.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        record.UpdatedUtc = now;
        await db.SaveChangesAsync(ct);
        return Ok(new AttendanceItemResponse(record.Id, employee.Id, employee.EmployeeCode, employee.FullName,
            record.AttendanceDate, record.InTime, record.OutTime, record.Status, record.Source, record.Note));
    }
}

public sealed record AttendanceUpsertRequest(string Status, TimeOnly? InTime, TimeOnly? OutTime, string? Note);
public sealed record AttendanceItemResponse(int Id, int EmployeeId, string EmployeeCode, string EmployeeName,
    DateOnly AttendanceDate, TimeOnly? InTime, TimeOnly? OutTime, string Status, string Source, string? Note);
