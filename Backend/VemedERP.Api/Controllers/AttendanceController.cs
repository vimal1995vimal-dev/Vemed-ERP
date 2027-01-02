using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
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

    [HttpGet("daily-detail")]
    [Authorize(Roles = VemedRoles.HrManagementAdmin)]
    public async Task<IActionResult> DailyDetail(DateOnly from, DateOnly to, int? employeeId, string? department, CancellationToken ct)
    {
        if (to < from || to.DayNumber - from.DayNumber > 30)
            return BadRequest(new { message = "Select a valid date range of up to 31 calendar days." });

        var employeesQuery = db.Employees.AsNoTracking().AsQueryable();
        if (employeeId.HasValue) employeesQuery = employeesQuery.Where(x => x.Id == employeeId.Value);
        if (!string.IsNullOrWhiteSpace(department)) employeesQuery = employeesQuery.Where(x => x.Department == department.Trim());
        var employees = await employeesQuery
            .Select(x => new { x.Id, x.EmployeeCode, EmployeeName = x.FullName, Department = x.Department })
            .OrderBy(x => x.EmployeeCode).ToListAsync(ct);
        var records = await db.AttendanceRecords.AsNoTracking()
            .Where(x => x.AttendanceDate >= from && x.AttendanceDate <= to &&
                (!employeeId.HasValue || x.EmployeeId == employeeId.Value))
            .Select(x => new { x.Id, x.EmployeeId, x.AttendanceDate, x.Status, x.InTime, x.OutTime, x.Source, x.Note })
            .ToListAsync(ct);
        var assignments = await db.EmployeeShiftAssignments.AsNoTracking()
            .Where(x => x.EffectiveFrom <= to && (!x.EffectiveTo.HasValue || x.EffectiveTo.Value >= from) &&
                (!employeeId.HasValue || x.EmployeeId == employeeId.Value))
            .Join(db.WorkShifts.AsNoTracking(), a => a.WorkShiftId, s => s.Id,
                (a, s) => new { a.EmployeeId, a.EffectiveFrom, a.EffectiveTo, s.Name, s.StartTime, s.EndTime, s.BreakMinutes, s.GraceMinutes })
            .ToListAsync(ct);

        var items = employees.Select(employee => new
        {
            employee.Id, employee.EmployeeCode, employee.EmployeeName,
            Days = records.Where(x => x.EmployeeId == employee.Id).OrderBy(x => x.AttendanceDate).Select(record =>
            {
                var shift = assignments.FirstOrDefault(x => x.EmployeeId == employee.Id &&
                    x.EffectiveFrom <= record.AttendanceDate &&
                    (!x.EffectiveTo.HasValue || x.EffectiveTo.Value >= record.AttendanceDate));
                var actualIn = record.InTime.HasValue ? (int?)record.InTime.Value.ToTimeSpan().TotalMinutes : null;
                var actualOut = record.OutTime.HasValue ? (int?)record.OutTime.Value.ToTimeSpan().TotalMinutes : null;
                var expectedIn = shift is null ? (int?)null : (int)shift.StartTime.ToTimeSpan().TotalMinutes;
                var expectedOut = shift is null ? (int?)null : (int)shift.EndTime.ToTimeSpan().TotalMinutes;
                var overnight = shift is not null && expectedOut <= expectedIn;
                if (actualOut.HasValue && actualIn.HasValue && actualOut < actualIn) actualOut += 1440;
                var scheduledOut = expectedOut.HasValue ? expectedOut + (overnight ? 1440 : 0) : null;
                var worked = actualIn.HasValue && actualOut.HasValue
                    ? Math.Max(0, actualOut.Value - actualIn.Value - (shift?.BreakMinutes ?? 0)) : (int?)null;
                return new
                {
                    record.Id, record.AttendanceDate, record.Status, record.InTime, record.OutTime, record.Source, record.Note,
                    ShiftName = shift?.Name,
                    LateComing = actualIn.HasValue && expectedIn.HasValue && actualIn > expectedIn + shift!.GraceMinutes,
                    EarlyLeaving = actualOut.HasValue && scheduledOut.HasValue && actualOut < scheduledOut,
                    NetWorkingMinutes = worked
                };
            }).ToList()
        }).ToList();

        return Ok(new { from, to, items });
    }

    [HttpGet("monthly-summary")]
    [Authorize(Roles = VemedRoles.HrManagementAdmin)]
    public async Task<IActionResult> MonthlySummary(DateOnly? from, DateOnly? to, string? department, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var start = from ?? new DateOnly(today.Year, today.Month, 1);
        var end = to ?? new DateOnly(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));
        if (end < start || end.DayNumber - start.DayNumber > 30)
            return BadRequest(new { message = "Select a valid date range of up to 31 calendar days." });

        var employees = await db.Employees.AsNoTracking()
            .Where(x => x.IsActive && (string.IsNullOrWhiteSpace(department) || x.Department == department.Trim()))
            .Select(x => new { x.Id, x.EmployeeCode, EmployeeName = x.FullName, Department = x.Department })
            .OrderBy(x => x.EmployeeCode)
            .ToListAsync(ct);
        var records = await db.AttendanceRecords.AsNoTracking()
            .Where(x => x.AttendanceDate >= start && x.AttendanceDate <= end)
            .Select(x => new { x.EmployeeId, x.AttendanceDate, x.Status, x.InTime, x.OutTime })
            .ToListAsync(ct);
        var assignments = await db.EmployeeShiftAssignments.AsNoTracking()
            .Where(x => x.EffectiveFrom <= end && (!x.EffectiveTo.HasValue || x.EffectiveTo.Value >= start))
            .Join(db.WorkShifts.AsNoTracking(), a => a.WorkShiftId, s => s.Id,
                (a, s) => new { a.EmployeeId, a.EffectiveFrom, a.EffectiveTo, s.StartTime, s.EndTime, s.BreakMinutes, s.GraceMinutes })
            .ToListAsync(ct);
        var approvedLeaves = await db.LeaveRequests.AsNoTracking()
            .Where(x => x.Status == "Approved" && x.StartDate <= end && x.EndDate >= start)
            .Select(x => new { x.EmployeeId, x.LeaveType, x.StartDate, x.EndDate })
            .ToListAsync(ct);

        var result = employees.Select(employee =>
        {
            var employeeRecords = records.Where(x => x.EmployeeId == employee.Id).ToList();
            var present = employeeRecords.Count(x => x.Status == "Present");
            var halfDay = employeeRecords.Count(x => x.Status == "HalfDay");
            var late = 0;
            var early = 0;
            var workedMinutes = 0;
            foreach (var record in employeeRecords)
            {
                if (!record.InTime.HasValue) continue;
                var shift = assignments.FirstOrDefault(x => x.EmployeeId == employee.Id &&
                    x.EffectiveFrom <= record.AttendanceDate &&
                    (!x.EffectiveTo.HasValue || x.EffectiveTo.Value >= record.AttendanceDate));
                if (shift is null) continue;
                var actualIn = (int)record.InTime.Value.ToTimeSpan().TotalMinutes;
                var expectedIn = (int)shift.StartTime.ToTimeSpan().TotalMinutes;
                var expectedOut = (int)shift.EndTime.ToTimeSpan().TotalMinutes;
                var overnight = expectedOut <= expectedIn;
                if (actualIn > expectedIn + shift.GraceMinutes) late++;
                if (!record.OutTime.HasValue) continue;
                var actualOut = (int)record.OutTime.Value.ToTimeSpan().TotalMinutes;
                if (actualOut < actualIn) actualOut += 1440;
                var scheduledOut = expectedOut + (overnight ? 1440 : 0);
                if (actualOut < scheduledOut) early++;
                workedMinutes += Math.Max(0, actualOut - actualIn - shift.BreakMinutes);
            }
            var employeeLeaves = approvedLeaves.Where(x => x.EmployeeId == employee.Id).ToList();
            int ApprovedLeaveDays(string type) => employeeLeaves
                .Where(x => x.LeaveType == type)
                .Sum(x => Math.Max(0, Math.Min(end.DayNumber, x.EndDate.DayNumber) -
                    Math.Max(start.DayNumber, x.StartDate.DayNumber) + 1));
            var calendarDays = end.DayNumber - start.DayNumber + 1;
            return new
            {
                employee.Id, employee.EmployeeCode, employee.EmployeeName,
                ApprovedPLCalendarDays = ApprovedLeaveDays("PL"),
                ApprovedCLCalendarDays = ApprovedLeaveDays("CL"),
                ApprovedSLCalendarDays = ApprovedLeaveDays("SL"),
                ApprovedCOffCalendarDays = ApprovedLeaveDays("C-off"),
                ApprovedLWPCalendarDays = ApprovedLeaveDays("LWP"),
                Present = present, HalfDay = halfDay,
                Absent = employeeRecords.Count(x => x.Status == "Absent"),
                MissingRecords = Math.Max(0, calendarDays - employeeRecords.Count),
                Leave = employeeRecords.Count(x => x.Status == "Leave"),
                Holiday = employeeRecords.Count(x => x.Status == "Holiday"),
                WeeklyOff = employeeRecords.Count(x => x.Status == "WeeklyOff"),
                LateComing = late, EarlyLeaving = early, NetWorkingMinutes = workedMinutes,
                RecordedDays = employeeRecords.Count
            };
        }).ToList();

        return Ok(new { from = start, to = end, calendarDays = end.DayNumber - start.DayNumber + 1, items = result });
    }

    [HttpGet("monthly-summary/export")]
    [Authorize(Roles = VemedRoles.HrManagementAdmin)]
    public async Task<IActionResult> ExportMonthlySummary(DateOnly? from, DateOnly? to, string? department, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var start = from ?? new DateOnly(today.Year, today.Month, 1);
        var end = to ?? new DateOnly(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month));
        if (end < start || end.DayNumber - start.DayNumber > 30)
            return BadRequest(new { message = "Select a valid date range of up to 31 calendar days." });

        var employees = await db.Employees.AsNoTracking().Where(x => x.IsActive && (string.IsNullOrWhiteSpace(department) || x.Department == department.Trim()))
            .Select(x => new { x.Id, x.EmployeeCode, EmployeeName = x.FullName, Department = x.Department })
            .OrderBy(x => x.EmployeeCode).ToListAsync(ct);
        var records = await db.AttendanceRecords.AsNoTracking()
            .Where(x => x.AttendanceDate >= start && x.AttendanceDate <= end)
            .Select(x => new { x.EmployeeId, x.AttendanceDate, x.Status, x.InTime, x.OutTime })
            .ToListAsync(ct);
        var assignments = await db.EmployeeShiftAssignments.AsNoTracking()
            .Where(x => x.EffectiveFrom <= end && (!x.EffectiveTo.HasValue || x.EffectiveTo.Value >= start))
            .Join(db.WorkShifts.AsNoTracking(), a => a.WorkShiftId, s => s.Id,
                (a, s) => new { a.EmployeeId, a.EffectiveFrom, a.EffectiveTo, s.StartTime, s.EndTime, s.BreakMinutes, s.GraceMinutes })
            .ToListAsync(ct);
        var approvedLeaves = await db.LeaveRequests.AsNoTracking()
            .Where(x => x.Status == "Approved" && x.StartDate <= end && x.EndDate >= start)
            .Select(x => new { x.EmployeeId, x.LeaveType, x.StartDate, x.EndDate })
            .ToListAsync(ct);

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Monthly Attendance");
        var headers = new[] { "Employee Code", "Employee Name", "Department", "Present", "Half Day", "Absent", "Leave", "Holiday", "Weekly Off", "Late Coming", "Early Leaving", "Net Working Hours", "Recorded Days", "Missing Records" };
        for (var i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
        var row = 2;
        foreach (var employee in employees)
        {
            var employeeRecords = records.Where(x => x.EmployeeId == employee.Id).ToList();
            var late = 0; var early = 0; var workedMinutes = 0;
            foreach (var record in employeeRecords)
            {
                if (!record.InTime.HasValue) continue;
                var shift = assignments.FirstOrDefault(x => x.EmployeeId == employee.Id &&
                    x.EffectiveFrom <= record.AttendanceDate && (!x.EffectiveTo.HasValue || x.EffectiveTo.Value >= record.AttendanceDate));
                if (shift is null) continue;
                var actualIn = (int)record.InTime.Value.ToTimeSpan().TotalMinutes;
                var expectedIn = (int)shift.StartTime.ToTimeSpan().TotalMinutes;
                var expectedOut = (int)shift.EndTime.ToTimeSpan().TotalMinutes;
                var overnight = expectedOut <= expectedIn;
                if (actualIn > expectedIn + shift.GraceMinutes) late++;
                if (!record.OutTime.HasValue) continue;
                var actualOut = (int)record.OutTime.Value.ToTimeSpan().TotalMinutes;
                if (actualOut < actualIn) actualOut += 1440;
                if (actualOut < expectedOut + (overnight ? 1440 : 0)) early++;
                workedMinutes += Math.Max(0, actualOut - actualIn - shift.BreakMinutes);
            }
            var values = new object?[] { employee.EmployeeCode, employee.EmployeeName, employee.Department ?? "",
                employeeRecords.Count(x => x.Status == "Present"), employeeRecords.Count(x => x.Status == "HalfDay"),
                employeeRecords.Count(x => x.Status == "Absent"), employeeRecords.Count(x => x.Status == "Leave"),
                employeeRecords.Count(x => x.Status == "Holiday"), employeeRecords.Count(x => x.Status == "WeeklyOff"),
                late, early, Math.Round(workedMinutes / 60m, 2), employeeRecords.Count,
                Math.Max(0, end.DayNumber - start.DayNumber + 1 - employeeRecords.Count) };
            for (var i = 0; i < values.Length; i++) sheet.Cell(row, i + 1).Value = XLCellValue.FromObject(values[i]);
            row++;
        }
        sheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var fileName = $"Vemed_Attendance_{start:yyyyMMdd}_{end:yyyyMMdd}.xlsx";
        return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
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
