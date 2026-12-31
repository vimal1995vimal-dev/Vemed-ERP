using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VemedERP.Api.Data;
using VemedERP.Api.Models;
using VemedERP.Api.Security;

namespace VemedERP.Api.Controllers;

[ApiController]
[Route("api/leave")]
[Authorize]
[AutoValidateAntiforgeryToken]
public sealed class LeaveController(VemedDbContext db, UserManager<IdentityUser> users) : ControllerBase
{
    private static readonly string[] AllowedLeaveTypes = ["Annual", "Sick", "Unpaid", "Other"];

    [HttpGet("mine")]
    [Authorize(Roles = VemedRoles.Employee)]
    public async Task<IActionResult> Mine(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var employee = await db.Employees.AsNoTracking()
            .SingleOrDefaultAsync(x => x.UserId == userId && x.IsActive, ct);
        if (employee is null)
            return NotFound(new { message = "No active Employee Master record is linked to this account." });

        var requests = await db.LeaveRequests.AsNoTracking()
            .Where(x => x.EmployeeId == employee.Id)
            .OrderByDescending(x => x.RequestedUtc)
            .Select(x => new LeaveItemResponse(x.Id, employee.EmployeeCode, employee.FullName,
                x.LeaveType, x.StartDate, x.EndDate, x.Reason, x.Status,
                x.RequestedUtc, x.ReviewerComment))
            .ToListAsync(ct);
        return Ok(requests);
    }

    [HttpPost]
    [Authorize(Roles = VemedRoles.Employee)]
    public async Task<IActionResult> Apply(ApplyLeaveRequest request, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var employee = await db.Employees.SingleOrDefaultAsync(x => x.UserId == userId && x.IsActive, ct);
        if (employee is null)
            return NotFound(new { message = "No active Employee Master record is linked to this account." });

        var leaveType = request.LeaveType?.Trim();
        var reason = request.Reason?.Trim();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (string.IsNullOrWhiteSpace(leaveType) || !AllowedLeaveTypes.Contains(leaveType, StringComparer.Ordinal))
            return BadRequest(new { message = "Leave type must be Annual, Sick, Unpaid or Other." });
        if (request.StartDate < today || request.EndDate < request.StartDate)
            return BadRequest(new { message = "Leave dates must be valid and cannot start in the past." });
        if (request.EndDate.DayNumber - request.StartDate.DayNumber > 89)
            return BadRequest(new { message = "A single leave request cannot exceed 90 calendar days." });
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 1000)
            return BadRequest(new { message = "Reason is required and must be 1000 characters or fewer." });

        var overlaps = await db.LeaveRequests.AnyAsync(x =>
            x.EmployeeId == employee.Id &&
            (x.Status == "Pending" || x.Status == "Approved") &&
            x.StartDate <= request.EndDate && x.EndDate >= request.StartDate, ct);
        if (overlaps)
            return Conflict(new { message = "This request overlaps an existing pending or approved leave request." });

        var leave = new LeaveRequest
        {
            EmployeeId = employee.Id,
            LeaveType = leaveType,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Reason = reason,
            Status = "Pending",
            RequestedUtc = DateTime.UtcNow
        };
        db.LeaveRequests.Add(leave);
        var reviewerIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var role in new[] { VemedRoles.HR, VemedRoles.Management, VemedRoles.Admin, VemedRoles.SuperAdmin })
            foreach (var reviewer in await users.GetUsersInRoleAsync(role))
                reviewerIds.Add(reviewer.Id);
        foreach (var reviewerId in reviewerIds)
            db.UserNotifications.Add(new UserNotification
            {
                UserId = reviewerId, Title = "Leave request submitted",
                Message = employee.FullName + " (" + employee.EmployeeCode + ") submitted a " + leaveType + " leave request.",
                Link = "/leave", CreatedUtc = DateTime.UtcNow
            });
        await db.SaveChangesAsync(ct);
        return Created($"/api/leave/mine", new { leave.Id, leave.Status, leave.StartDate, leave.EndDate });
    }

    [HttpGet]
    [Authorize(Roles = VemedRoles.HrManagementAdmin)]
    public async Task<IActionResult> ListAll(CancellationToken ct)
    {
        var items = await db.LeaveRequests.AsNoTracking()
            .Join(db.Employees.AsNoTracking(), leave => leave.EmployeeId, employee => employee.Id,
                (leave, employee) => new LeaveItemResponse(leave.Id, employee.EmployeeCode,
                    employee.FullName, leave.LeaveType, leave.StartDate, leave.EndDate,
                    leave.Reason, leave.Status, leave.RequestedUtc, leave.ReviewerComment))
            .OrderByDescending(x => x.RequestedUtc)
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPut("{id:int}/decision")]
    [Authorize(Roles = VemedRoles.HrManagementAdmin)]
    public async Task<IActionResult> Decide(int id, LeaveDecisionRequest request, CancellationToken ct)
    {
        var decision = request.Decision?.Trim();
        if (decision is not ("Approved" or "Rejected"))
            return BadRequest(new { message = "Decision must be Approved or Rejected." });
        if (request.Comment is { Length: > 1000 })
            return BadRequest(new { message = "Comment must be 1000 characters or fewer." });

        var leave = await db.LeaveRequests.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (leave is null) return NotFound();
        if (leave.Status != "Pending")
            return Conflict(new { message = "Only pending leave requests can be reviewed." });

        if (decision == "Approved")
        {
            var overlaps = await db.LeaveRequests.AnyAsync(x =>
                x.Id != leave.Id && x.EmployeeId == leave.EmployeeId &&
                x.Status == "Approved" && x.StartDate <= leave.EndDate && x.EndDate >= leave.StartDate, ct);
            if (overlaps)
                return Conflict(new { message = "An approved leave request now overlaps these dates." });
        }

        leave.Status = decision;
        leave.ReviewedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        leave.ReviewedUtc = DateTime.UtcNow;
        leave.ReviewerComment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();
        var employeeUserId = await db.Employees.Where(x => x.Id == leave.EmployeeId)
            .Select(x => x.UserId).SingleOrDefaultAsync(ct);
        if (!string.IsNullOrWhiteSpace(employeeUserId))
            db.UserNotifications.Add(new UserNotification
            {
                UserId = employeeUserId, Title = "Leave request " + decision.ToLowerInvariant(),
                Message = "Your " + leave.LeaveType + " leave request for " + leave.StartDate.ToString("yyyy-MM-dd") +
                    " to " + leave.EndDate.ToString("yyyy-MM-dd") + " was " + decision.ToLowerInvariant() + ".",
                Link = "/leave", CreatedUtc = DateTime.UtcNow
            });
        await db.SaveChangesAsync(ct);
        return Ok(new { leave.Id, leave.Status, leave.ReviewedUtc });
    }
}

public sealed record ApplyLeaveRequest(string LeaveType, DateOnly StartDate, DateOnly EndDate, string Reason);
public sealed record LeaveDecisionRequest(string Decision, string? Comment);
public sealed record LeaveItemResponse(int Id, string EmployeeCode, string EmployeeName,
    string LeaveType, DateOnly StartDate, DateOnly EndDate, string Reason,
    string Status, DateTime RequestedUtc, string? ReviewerComment);
