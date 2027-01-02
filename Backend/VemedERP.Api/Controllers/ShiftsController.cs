using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VemedERP.Api.Data;
using VemedERP.Api.Models;
using VemedERP.Api.Security;

namespace VemedERP.Api.Controllers;

[ApiController]
[Route("api/shifts")]
[Authorize]
[AutoValidateAntiforgeryToken]
public sealed class ShiftsController(VemedDbContext db) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = VemedRoles.HrManagementAdmin)]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var shifts = await db.WorkShifts.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);
        return Ok(shifts);
    }

    [HttpPost]
    [Authorize(Roles = VemedRoles.HrAdmin)]
    public async Task<IActionResult> Create(CreateShiftRequest request, CancellationToken ct)
    {
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 80)
            return BadRequest(new { message = "Shift name is required (maximum 80 characters)." });
        if (request.StartTime == request.EndTime)
            return BadRequest(new { message = "Shift start and end times cannot be equal." });
        if (request.BreakMinutes is < 0 or > 240 || request.GraceMinutes is < 0 or > 120)
            return BadRequest(new { message = "Break must be 0–240 minutes and grace must be 0–120 minutes." });
        if (await db.WorkShifts.AnyAsync(x => x.Name == name, ct))
            return Conflict(new { message = "A shift with this name already exists." });
        var shift = new WorkShift { Name = name, StartTime = request.StartTime, EndTime = request.EndTime,
            BreakMinutes = request.BreakMinutes, GraceMinutes = request.GraceMinutes };
        db.WorkShifts.Add(shift);
        await db.SaveChangesAsync(ct);
        return Created($"/api/shifts/{shift.Id}", shift);
    }

    [HttpPost("assignments")]
    [Authorize(Roles = VemedRoles.HrAdmin)]
    public async Task<IActionResult> Assign(AssignShiftRequest request, CancellationToken ct)
    {
        if (request.EffectiveTo.HasValue && request.EffectiveTo.Value < request.EffectiveFrom)
            return BadRequest(new { message = "Effective To cannot be earlier than Effective From." });
        var employee = await db.Employees.SingleOrDefaultAsync(x => x.Id == request.EmployeeId && x.IsActive, ct);
        if (employee is null) return NotFound(new { message = "Active employee not found." });
        var shift = await db.WorkShifts.SingleOrDefaultAsync(x => x.Id == request.WorkShiftId && x.IsActive, ct);
        if (shift is null) return NotFound(new { message = "Active shift not found." });
        var end = request.EffectiveTo ?? DateOnly.MaxValue;
        var overlaps = await db.EmployeeShiftAssignments.AnyAsync(x =>
            x.EmployeeId == request.EmployeeId &&
            x.EffectiveFrom <= end &&
            (x.EffectiveTo ?? DateOnly.MaxValue) >= request.EffectiveFrom, ct);
        if (overlaps)
            return Conflict(new { message = "This assignment overlaps an existing shift assignment." });

        var assignment = new EmployeeShiftAssignment { EmployeeId = request.EmployeeId,
            WorkShiftId = request.WorkShiftId, EffectiveFrom = request.EffectiveFrom,
            EffectiveTo = request.EffectiveTo };
        db.EmployeeShiftAssignments.Add(assignment);
        await db.SaveChangesAsync(ct);
        return Created("/api/shifts/assignments", new { assignment.Id, assignment.EmployeeId,
            assignment.WorkShiftId, assignment.EffectiveFrom, assignment.EffectiveTo });
    }

    [HttpGet("assignments")]
    [Authorize(Roles = VemedRoles.HrManagementAdmin)]
    public async Task<IActionResult> ListAssignments(int? employeeId, DateOnly? date, CancellationToken ct)
    {
        if (employeeId.HasValue && employeeId.Value <= 0)
            return BadRequest(new { message = "Employee ID must be positive." });

        var query = db.EmployeeShiftAssignments.AsNoTracking()
            .Where(x => !employeeId.HasValue || x.EmployeeId == employeeId.Value);

        if (date.HasValue)
            query = query.Where(x => x.EffectiveFrom <= date.Value &&
                (!x.EffectiveTo.HasValue || x.EffectiveTo.Value >= date.Value));

        var items = await query
            .Join(db.Employees.AsNoTracking(), assignment => assignment.EmployeeId, employee => employee.Id,
                (assignment, employee) => new { assignment, employee })
            .Join(db.WorkShifts.AsNoTracking(), item => item.assignment.WorkShiftId, shift => shift.Id,
                (item, shift) => new
                {
                    item.assignment.Id,
                    item.assignment.EmployeeId,
                    item.employee.EmployeeCode,
                    EmployeeName = item.employee.FullName,
                    item.assignment.WorkShiftId,
                    ShiftName = shift.Name,
                    shift.StartTime,
                    shift.EndTime,
                    shift.BreakMinutes,
                    shift.GraceMinutes,
                    item.assignment.EffectiveFrom,
                    item.assignment.EffectiveTo
                })
            .OrderBy(x => x.EmployeeCode)
            .ThenByDescending(x => x.EffectiveFrom)
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("mine")]
    [Authorize(Roles = VemedRoles.Employee)]
    public async Task<IActionResult> Mine(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var employeeId = await db.Employees.Where(x => x.UserId == userId && x.IsActive)
            .Select(x => (int?)x.Id).SingleOrDefaultAsync(ct);
        if (!employeeId.HasValue) return NotFound(new { message = "No active employee link found." });
        // Employee shift dates follow the company's India Standard Time business calendar.
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5).AddMinutes(30));
        var items = await db.EmployeeShiftAssignments.AsNoTracking()
            .Where(x => x.EmployeeId == employeeId && x.EffectiveFrom <= today &&
                (!x.EffectiveTo.HasValue || x.EffectiveTo.Value >= today))
            .Join(db.WorkShifts.AsNoTracking(), a => a.WorkShiftId, s => s.Id,
                (a, s) => new { s.Name, s.StartTime, s.EndTime, s.BreakMinutes, s.GraceMinutes, a.EffectiveFrom, a.EffectiveTo })
            .ToListAsync(ct);
        return Ok(items);
    }
}

public sealed record CreateShiftRequest(string Name, TimeOnly StartTime, TimeOnly EndTime, int BreakMinutes, int GraceMinutes);
public sealed record AssignShiftRequest(int EmployeeId, int WorkShiftId, DateOnly EffectiveFrom, DateOnly? EffectiveTo);
