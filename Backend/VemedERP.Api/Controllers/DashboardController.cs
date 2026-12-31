using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VemedERP.Api.Data;
using VemedERP.Api.Security;

namespace VemedERP.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = VemedRoles.HrManagementAdmin)]
public sealed class DashboardController(VemedDbContext db) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var year = today.Year;
        var month = today.Month;
        var result = new
        {
            ActiveEmployees = await db.Employees.CountAsync(x => x.IsActive, ct),
            InactiveEmployees = await db.Employees.CountAsync(x => !x.IsActive, ct),
            AttendanceRecordedToday = await db.AttendanceRecords.CountAsync(x => x.AttendanceDate == today, ct),
            PresentToday = await db.AttendanceRecords.CountAsync(x => x.AttendanceDate == today && x.Status == "Present", ct),
            AbsentToday = await db.AttendanceRecords.CountAsync(x => x.AttendanceDate == today && x.Status == "Absent", ct),
            PendingLeaveRequests = await db.LeaveRequests.CountAsync(x => x.Status == "Pending", ct),
            CurrentMonthDraftPayroll = await db.PayrollEntries.CountAsync(x => x.PayrollYear == year && x.PayrollMonth == month && x.Status == "Draft", ct),
            CurrentMonthApprovedPayroll = await db.PayrollEntries.CountAsync(x => x.PayrollYear == year && x.PayrollMonth == month && x.Status == "Approved", ct),
            CurrentMonthFinalizedPayroll = await db.PayrollEntries.CountAsync(x => x.PayrollYear == year && x.PayrollMonth == month && x.Status == "Finalized", ct),
            AsOfUtc = DateTime.UtcNow
        };
        return Ok(result);
    }
}
