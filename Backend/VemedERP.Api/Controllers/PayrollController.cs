using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using VemedERP.Api.Data;
using VemedERP.Api.Models;
using VemedERP.Api.Security;

namespace VemedERP.Api.Controllers;

[ApiController]
[Route("api/payroll")]
[Authorize]
[AutoValidateAntiforgeryToken]
public sealed class PayrollController(VemedDbContext db) : ControllerBase
{
    [HttpPost("salary-structures")]
    [Authorize(Roles = VemedRoles.HrAdmin)]
    public async Task<IActionResult> SetSalaryStructure(SalaryStructureRequest request, CancellationToken ct)
    {
        if (request.EffectiveTo.HasValue && request.EffectiveTo.Value < request.EffectiveFrom)
            return BadRequest(new { message = "Effective To cannot be earlier than Effective From." });
        var amounts = new[] { request.BasicMonthly, request.HraMonthly, request.OtherAllowancesMonthly, request.OtherDeductionsMonthly };
        if (amounts.Any(x => x < 0 || x > 100000000m))
            return BadRequest(new { message = "Salary amounts must be between zero and 100,000,000." });
        if (request.BasicMonthly + request.HraMonthly + request.OtherAllowancesMonthly < request.OtherDeductionsMonthly)
            return BadRequest(new { message = "Fixed deductions cannot exceed fixed earnings." });
        if (!await db.Employees.AnyAsync(x => x.Id == request.EmployeeId && x.IsActive, ct))
            return NotFound(new { message = "Active employee not found." });

        var end = request.EffectiveTo ?? DateOnly.MaxValue;
        var overlap = await db.SalaryStructures.AnyAsync(x => x.EmployeeId == request.EmployeeId &&
            x.EffectiveFrom <= end && (x.EffectiveTo ?? DateOnly.MaxValue) >= request.EffectiveFrom, ct);
        if (overlap)
            return Conflict(new { message = "Salary effective dates overlap an existing structure. Close the old structure first." });

        var structure = new SalaryStructure
        {
            EmployeeId = request.EmployeeId, EffectiveFrom = request.EffectiveFrom, EffectiveTo = request.EffectiveTo,
            BasicMonthly = request.BasicMonthly, HraMonthly = request.HraMonthly,
            OtherAllowancesMonthly = request.OtherAllowancesMonthly, OtherDeductionsMonthly = request.OtherDeductionsMonthly
        };
        db.SalaryStructures.Add(structure);
        await db.SaveChangesAsync(ct);
        return Created("/api/payroll/salary-structures", new { structure.Id });
    }

    [HttpPost("{year:int}/{month:int}/generate")]
    [Authorize(Roles = VemedRoles.HrAdmin)]
    public async Task<IActionResult> Generate(int year, int month, GeneratePayrollRequest request, CancellationToken ct)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
            return BadRequest(new { message = "Invalid payroll year or month." });
        var calendarDays = DateTime.DaysInMonth(year, month);
        if (request.Items is null || request.Items.Count == 0 || request.Items.Count > 500)
            return BadRequest(new { message = "Provide between 1 and 500 employee payroll inputs." });
        if (!request.AttendanceReviewed)
            return BadRequest(new { message = "Confirm that attendance, missing days and approved leave have been reviewed before generating payroll." });
        if (request.Items.Select(x => x.EmployeeId).Distinct().Count() != request.Items.Count)
            return BadRequest(new { message = "Duplicate employee IDs are not allowed." });

        var employeeIds = request.Items.Select(x => x.EmployeeId).ToArray();
        var employees = await db.Employees.Where(x => employeeIds.Contains(x.Id) && x.IsActive).ToListAsync(ct);
        if (employees.Count != employeeIds.Length)
            return BadRequest(new { message = "One or more employees are missing or inactive." });

        var periodStart = new DateOnly(year, month, 1);
        var periodEnd = new DateOnly(year, month, calendarDays);
        var existing = await db.PayrollEntries.AnyAsync(x => x.PayrollYear == year && x.PayrollMonth == month &&
            employeeIds.Contains(x.EmployeeId), ct);
        if (existing)
            return Conflict(new { message = "Payroll already exists for one or more employees in this period." });

        var structures = await db.SalaryStructures.Where(x => employeeIds.Contains(x.EmployeeId) &&
            x.EffectiveFrom <= periodEnd && (!x.EffectiveTo.HasValue || x.EffectiveTo.Value >= periodStart))
            .ToListAsync(ct);
        var entries = new List<PayrollEntry>();
        foreach (var input in request.Items)
        {
            if (input.PayableDays < 0 || input.PayableDays > calendarDays ||
                new[] { input.PfDeduction, input.EsiDeduction, input.ProfessionalTax, input.TdsDeduction }.Any(x => x < 0))
                return BadRequest(new { message = "Payable days or deductions are outside valid limits." });
            var employee = employees.Single(x => x.Id == input.EmployeeId);
            var firstEligibleDay = employee.JoiningDate.HasValue && employee.JoiningDate.Value > periodStart
                ? employee.JoiningDate.Value : periodStart;
            if (firstEligibleDay > periodEnd)
                return BadRequest(new { message = $"Employee ID {input.EmployeeId} joins after this payroll period." });
            var maximumEmploymentDays = periodEnd.DayNumber - firstEligibleDay.DayNumber + 1;
            if (input.PayableDays > maximumEmploymentDays)
                return BadRequest(new { message = $"Payable days exceed the employee's calendar days of employment in this period (maximum {maximumEmploymentDays}) for employee ID {input.EmployeeId}." });
            var eligibleStructures = structures.Where(x => x.EmployeeId == input.EmployeeId &&
                x.EffectiveFrom <= firstEligibleDay &&
                (!x.EffectiveTo.HasValue || x.EffectiveTo.Value >= periodEnd)).ToList();
            if (eligibleStructures.Count != 1)
                return BadRequest(new { message = $"Exactly one salary structure must cover the employee's employment period through payroll period end for employee ID {input.EmployeeId}." });
            var structure = eligibleStructures[0];
            var ratio = input.PayableDays / calendarDays;
            decimal Round(decimal value) => decimal.Round(value * ratio, 2, MidpointRounding.AwayFromZero);
            var basic = Round(structure.BasicMonthly);
            var hra = Round(structure.HraMonthly);
            var allowances = Round(structure.OtherAllowancesMonthly);
            var otherDeductions = Round(structure.OtherDeductionsMonthly);
            var gross = basic + hra + allowances;
            var totalDeductions = otherDeductions + input.PfDeduction + input.EsiDeduction + input.ProfessionalTax + input.TdsDeduction;
            if (totalDeductions > gross)
                return BadRequest(new { message = $"Deductions exceed gross pay for employee ID {input.EmployeeId}." });
            entries.Add(new PayrollEntry
            {
                EmployeeId = input.EmployeeId, PayrollYear = year, PayrollMonth = month,
                CalendarDays = calendarDays, PayableDays = input.PayableDays,
                BasicPay = basic, HraPay = hra, OtherAllowances = allowances, OtherDeductions = otherDeductions,
                PfDeduction = input.PfDeduction, EsiDeduction = input.EsiDeduction,
                ProfessionalTax = input.ProfessionalTax, TdsDeduction = input.TdsDeduction,
                GrossPay = gross, TotalDeductions = totalDeductions, NetPay = gross - totalDeductions,
                Status = "Draft"
            });
        }
        db.PayrollEntries.AddRange(entries);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException postgres &&
            postgres.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            // The unique employee/year/month index is the final guard against two
            // concurrent payroll-generation requests for the same employee period.
            return Conflict(new { message = "Payroll was created concurrently for one or more employees in this period. Refresh the payroll list before retrying." });
        }
        return Ok(new { year, month, created = entries.Count, status = "Draft" });
    }

    // Attendance summary is advisory only: payroll policy must decide how leave, holidays,
    // weekly offs and missing punches affect payable days before HR generates payroll.
    [HttpGet("{year:int}/{month:int}/attendance-summary")]
    [Authorize(Roles = VemedRoles.HrManagementAdmin)]
    public async Task<IActionResult> AttendanceSummary(int year, int month, CancellationToken ct)
    {
        if (year is < 2000 or > 2100 || month is < 1 or > 12)
            return BadRequest(new { message = "Invalid payroll year or month." });

        var start = new DateOnly(year, month, 1);
        var end = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
        var employees = await db.Employees.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.EmployeeCode)
            .Select(x => new { x.Id, x.EmployeeCode, x.FullName })
            .ToListAsync(ct);
        var employeeIds = employees.Select(x => x.Id).ToArray();
        var records = await db.AttendanceRecords.AsNoTracking()
            .Where(x => employeeIds.Contains(x.EmployeeId) && x.AttendanceDate >= start && x.AttendanceDate <= end)
            .Select(x => new { x.EmployeeId, x.Status })
            .ToListAsync(ct);

        var approvedLeaves = await db.LeaveRequests.AsNoTracking()
            .Where(x => employeeIds.Contains(x.EmployeeId) && x.Status == "Approved" &&
                x.StartDate <= end && x.EndDate >= start)
            .Select(x => new { x.EmployeeId, x.LeaveType, x.StartDate, x.EndDate })
            .ToListAsync(ct);

        var leaveSummaries = approvedLeaves.GroupBy(x => x.EmployeeId).ToDictionary(group => group.Key, group =>
        {
            int DaysFor(string leaveType) => group.Where(x => x.LeaveType == leaveType)
                .Sum(x => Math.Max(0, Math.Min(x.EndDate.DayNumber, end.DayNumber) -
                    Math.Max(x.StartDate.DayNumber, start.DayNumber) + 1));
            return new
            {
                PL = DaysFor("PL"),
                CL = DaysFor("CL"),
                SL = DaysFor("SL"),
                COff = DaysFor("C-off"),
                LWP = DaysFor("LWP")
            };
        });

        var summaries = records.GroupBy(x => x.EmployeeId).ToDictionary(group => group.Key, group => new
        {
            Present = group.Count(x => x.Status == "Present"),
            HalfDay = group.Count(x => x.Status == "HalfDay"),
            Absent = group.Count(x => x.Status == "Absent"),
            Leave = group.Count(x => x.Status == "Leave"),
            Holiday = group.Count(x => x.Status == "Holiday"),
            WeeklyOff = group.Count(x => x.Status == "WeeklyOff"),
            RecordedDays = group.Count(),
            WorkedDayEquivalent = group.Count(x => x.Status == "Present") +
                group.Count(x => x.Status == "HalfDay") * 0.5m
        });

        var items = employees.Select(employee =>
        {
            var summary = summaries.GetValueOrDefault(employee.Id);
            var leave = leaveSummaries.GetValueOrDefault(employee.Id);
            var recorded = summary?.RecordedDays ?? 0;
            return new
            {
                employee.Id, employee.EmployeeCode, employee.FullName,
                CalendarDays = end.Day,
                Present = summary?.Present ?? 0,
                HalfDay = summary?.HalfDay ?? 0,
                Absent = summary?.Absent ?? 0,
                Leave = summary?.Leave ?? 0,
                Holiday = summary?.Holiday ?? 0,
                WeeklyOff = summary?.WeeklyOff ?? 0,
                ApprovedPLDays = leave?.PL ?? 0,
                ApprovedCLDays = leave?.CL ?? 0,
                ApprovedSLDays = leave?.SL ?? 0,
                ApprovedCOffDays = leave?.COff ?? 0,
                ApprovedLWPDays = leave?.LWP ?? 0,
                ApprovedLeaveDays = (leave?.PL ?? 0) + (leave?.CL ?? 0) +
                    (leave?.SL ?? 0) + (leave?.COff ?? 0) + (leave?.LWP ?? 0),
                RecordedDays = recorded,
                MissingDays = end.Day - recorded,
                WorkedDayEquivalent = summary?.WorkedDayEquivalent ?? 0m
            };
        }).ToList();
        return Ok(new { year, month, items });
    }

    [HttpGet("{year:int}/{month:int}")]
    [Authorize(Roles = VemedRoles.HrManagementAdmin)]
    public async Task<IActionResult> List(int year, int month, CancellationToken ct)
    {
        var items = await db.PayrollEntries.AsNoTracking()
            .Where(x => x.PayrollYear == year && x.PayrollMonth == month)
            .Join(db.Employees.AsNoTracking(), p => p.EmployeeId, e => e.Id,
                (p, e) => new { p.Id, p.EmployeeId, e.EmployeeCode, e.FullName, p.PayrollYear, p.PayrollMonth,
                    p.CalendarDays, p.PayableDays, p.BasicPay, p.HraPay, p.OtherAllowances, p.GrossPay,
                    p.OtherDeductions, p.PfDeduction, p.EsiDeduction, p.ProfessionalTax, p.TdsDeduction,
                    p.TotalDeductions, p.NetPay, p.Status, p.ReviewedUtc, p.ManagementApprovedUtc, p.FinalizedByUserId, p.FinalizedUtc })
            .OrderBy(x => x.EmployeeCode).ToListAsync(ct);
        return Ok(items);
    }

    [HttpPut("{id:int}/hr-review")]
    [Authorize(Roles = VemedRoles.HrAdmin)]
    public async Task<IActionResult> HrReview(int id, CancellationToken ct)
    {
        var entry = await db.PayrollEntries.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (entry is null) return NotFound();
        if (entry.Status != "Draft") return Conflict(new { message = "Only Draft payroll can be reviewed by HR." });
        entry.Status = "HRReviewed";
        entry.ReviewedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        entry.ReviewedUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { entry.Id, entry.Status });
    }

    [HttpPut("{id:int}/approve")]
    [Authorize(Roles = VemedRoles.Management + "," + VemedRoles.SuperAdmin)]
    public async Task<IActionResult> Approve(int id, CancellationToken ct)
    {
        var entry = await db.PayrollEntries.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (entry is null) return NotFound();
        if (entry.Status != "HRReviewed") return Conflict(new { message = "Payroll must be reviewed by HR before Management approval." });
        entry.Status = "Approved";
        entry.ManagementApprovedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        entry.ManagementApprovedUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { entry.Id, entry.Status });
    }

    [HttpPut("{id:int}/finalize")]
    [Authorize(Roles = VemedRoles.AdminAccess)]
    public async Task<IActionResult> Finalize(int id, CancellationToken ct)
    {
        var entry = await db.PayrollEntries.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (entry is null) return NotFound();
        if (entry.Status != "Approved") return Conflict(new { message = "Only Approved payroll can be finalized." });
        entry.Status = "Finalized";
        entry.FinalizedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        entry.FinalizedUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { entry.Id, entry.Status });
    }

    [HttpGet("mine")]
    [Authorize(Roles = VemedRoles.Employee)]
    public async Task<IActionResult> Mine(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var employeeId = await db.Employees.Where(x => x.UserId == userId && x.IsActive)
            .Select(x => (int?)x.Id).SingleOrDefaultAsync(ct);
        if (!employeeId.HasValue) return NotFound(new { message = "No active employee link found." });
        var payslips = await db.PayrollEntries.AsNoTracking()
            .Where(x => x.EmployeeId == employeeId && x.Status == "Finalized")
            .OrderByDescending(x => x.PayrollYear).ThenByDescending(x => x.PayrollMonth)
            .Select(x => new { x.PayrollYear, x.PayrollMonth, x.CalendarDays, x.PayableDays,
                x.BasicPay, x.HraPay, x.OtherAllowances, x.GrossPay, x.OtherDeductions,
                x.PfDeduction, x.EsiDeduction, x.ProfessionalTax, x.TdsDeduction,
                x.TotalDeductions, x.NetPay, x.Status })
            .ToListAsync(ct);
        return Ok(payslips);
    }
}

public sealed record SalaryStructureRequest(int EmployeeId, DateOnly EffectiveFrom, DateOnly? EffectiveTo,
    decimal BasicMonthly, decimal HraMonthly, decimal OtherAllowancesMonthly, decimal OtherDeductionsMonthly);
public sealed record GeneratePayrollRequest(List<PayrollEmployeeInput> Items, bool AttendanceReviewed = false);
public sealed record PayrollEmployeeInput(int EmployeeId, decimal PayableDays,
    decimal PfDeduction, decimal EsiDeduction, decimal ProfessionalTax, decimal TdsDeduction);
