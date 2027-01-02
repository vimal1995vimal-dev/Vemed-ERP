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
    private static readonly string[] AllowedLeaveTypes = ["PL", "CL", "SL", "C-off", "LWP"];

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
                x.RequestedUtc, x.ReviewerComment, x.ManagerReviewerComment))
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
        // Leave dates follow the company's India Standard Time business calendar (UTC+05:30).
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(5).AddMinutes(30));
        if (string.IsNullOrWhiteSpace(leaveType) || !AllowedLeaveTypes.Contains(leaveType, StringComparer.Ordinal))
            return BadRequest(new { message = "Leave type must be PL, CL, SL, C-off or LWP." });
        if (request.StartDate < today || request.EndDate < request.StartDate)
            return BadRequest(new { message = "Leave dates must be valid and cannot start in the past." });
        if (request.EndDate.DayNumber - request.StartDate.DayNumber > 89)
            return BadRequest(new { message = "A single leave request cannot exceed 90 calendar days." });
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 1000)
            return BadRequest(new { message = "Reason is required and must be 1000 characters or fewer." });

        var overlaps = await db.LeaveRequests.AnyAsync(x =>
            x.EmployeeId == employee.Id &&
            (x.Status == "PendingManager" || x.Status == "PendingHR" || x.Status == "Pending" || x.Status == "Approved") &&
            x.StartDate <= request.EndDate && x.EndDate >= request.StartDate, ct);
        if (overlaps)
            return Conflict(new { message = "This request overlaps an existing pending or approved leave request." });

        var managerUserId = employee.ReportingManagerEmployeeId.HasValue
            ? await db.Employees.Where(x => x.Id == employee.ReportingManagerEmployeeId.Value && x.IsActive)
                .Select(x => x.UserId).SingleOrDefaultAsync(ct)
            : null;
        var leave = new LeaveRequest
        {
            EmployeeId = employee.Id,
            LeaveType = leaveType,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Reason = reason,
            Status = managerUserId is null ? "PendingHR" : "PendingManager",
            RequestedUtc = DateTime.UtcNow
        };
        db.LeaveRequests.Add(leave);

        if (managerUserId is not null)
        {
            db.UserNotifications.Add(new UserNotification
            {
                UserId = managerUserId, Title = "Leave request requires your review",
                Message = employee.FullName + " (" + employee.EmployeeCode + ") submitted a " + leaveType + " leave request.",
                Link = "/leave", CreatedUtc = DateTime.UtcNow
            });
        }
        else
        {
            await NotifyHr("Leave request submitted", employee.FullName + " (" + employee.EmployeeCode +
                ") submitted a " + leaveType + " leave request for HR review.", ct);
        }

        await db.SaveChangesAsync(ct);
        return Created("/api/leave/mine", new { leave.Id, leave.Status, leave.StartDate, leave.EndDate });
    }

    [HttpGet]
    public async Task<IActionResult> ListAll(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isHr = User.IsInRole(VemedRoles.HR) || User.IsInRole(VemedRoles.SuperAdmin);
        var managerEmployeeId = await db.Employees.AsNoTracking()
            .Where(x => x.UserId == userId && x.IsActive)
            .Select(x => (int?)x.Id).SingleOrDefaultAsync(ct);

        var query = db.LeaveRequests.AsNoTracking();
        if (isHr)
            query = query.Where(x => x.Status != "PendingManager");
        else if (managerEmployeeId.HasValue)
            query = query.Where(x => x.Status == "PendingManager" &&
                db.Employees.Any(e => e.Id == x.EmployeeId && e.ReportingManagerEmployeeId == managerEmployeeId.Value));
        else
            return Forbid();

        var items = await query.Join(db.Employees.AsNoTracking(), leave => leave.EmployeeId, employee => employee.Id,
                (leave, employee) => new LeaveItemResponse(leave.Id, employee.EmployeeCode,
                    employee.FullName, leave.LeaveType, leave.StartDate, leave.EndDate,
                    leave.Reason, leave.Status, leave.RequestedUtc, leave.ReviewerComment, leave.ManagerReviewerComment))
            .OrderByDescending(x => x.RequestedUtc).ToListAsync(ct);
        return Ok(items);
    }

    [HttpPut("{id:int}/decision")]
    public async Task<IActionResult> Decide(int id, LeaveDecisionRequest request, CancellationToken ct)
    {
        var decision = request.Decision?.Trim();
        if (decision is not ("Approved" or "Rejected"))
            return BadRequest(new { message = "Decision must be Approved or Rejected." });
        if (request.Comment is { Length: > 1000 })
            return BadRequest(new { message = "Comment must be 1000 characters or fewer." });

        var leave = await db.LeaveRequests.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (leave is null) return NotFound();
        var employee = await db.Employees.SingleOrDefaultAsync(x => x.Id == leave.EmployeeId, ct);
        if (employee is null) return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isSuperAdmin = User.IsInRole(VemedRoles.SuperAdmin);
        var isHr = User.IsInRole(VemedRoles.HR);
        var managerEmployeeId = await db.Employees.Where(x => x.UserId == userId && x.IsActive)
            .Select(x => (int?)x.Id).SingleOrDefaultAsync(ct);
        var comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim();

        if (leave.Status == "PendingManager")
        {
            if (!isSuperAdmin && (!managerEmployeeId.HasValue ||
                employee.ReportingManagerEmployeeId != managerEmployeeId.Value))
                return Forbid();

            leave.ManagerReviewedByUserId = userId;
            leave.ManagerReviewedUtc = DateTime.UtcNow;
            leave.ManagerReviewerComment = comment;
            if (decision == "Rejected")
            {
                leave.Status = "Rejected";
                leave.ReviewedByUserId = userId;
                leave.ReviewedUtc = DateTime.UtcNow;
                leave.ReviewerComment = comment;
                NotifyEmployee(employee.UserId, leave, "rejected");
            }
            else
            {
                leave.Status = "PendingHR";
                await NotifyHr("Leave request requires HR approval", employee.FullName + " (" +
                    employee.EmployeeCode + ") has a manager-approved " + leave.LeaveType + " leave request.", ct);
            }
        }
        else if (leave.Status == "PendingHR" || leave.Status == "Pending")
        {
            if (!isHr && !isSuperAdmin) return Forbid();
            if (decision == "Approved")
            {
                var overlaps = await db.LeaveRequests.AnyAsync(x =>
                    x.Id != leave.Id && x.EmployeeId == leave.EmployeeId && x.Status == "Approved" &&
                    x.StartDate <= leave.EndDate && x.EndDate >= leave.StartDate, ct);
                if (overlaps)
                    return Conflict(new { message = "An approved leave request now overlaps these dates." });
            }
            leave.Status = decision;
            leave.ReviewedByUserId = userId;
            leave.ReviewedUtc = DateTime.UtcNow;
            leave.ReviewerComment = comment;
            NotifyEmployee(employee.UserId, leave, decision.ToLowerInvariant());
        }
        else
        {
            return Conflict(new { message = "Only requests awaiting your review can be decided." });
        }

        await db.SaveChangesAsync(ct);
        return Ok(new { leave.Id, leave.Status, leave.ManagerReviewedUtc, leave.ReviewedUtc });
    }

    private async Task NotifyHr(string title, string message, CancellationToken ct)
    {
        // SuperAdmins can review/finalize leave requests as system-wide administrators,
        // so include them in HR-stage notifications even when they do not hold the HR role.
        var reviewers = (await users.GetUsersInRoleAsync(VemedRoles.HR))
            .Concat(await users.GetUsersInRoleAsync(VemedRoles.SuperAdmin))
            .DistinctBy(x => x.Id);

        foreach (var reviewer in reviewers)
            db.UserNotifications.Add(new UserNotification
            {
                UserId = reviewer.Id, Title = title, Message = message, Link = "/leave", CreatedUtc = DateTime.UtcNow
            });
    }

    private void NotifyEmployee(string? employeeUserId, LeaveRequest leave, string decision)
    {
        if (string.IsNullOrWhiteSpace(employeeUserId)) return;
        db.UserNotifications.Add(new UserNotification
        {
            UserId = employeeUserId, Title = "Leave request " + decision,
            Message = "Your " + leave.LeaveType + " leave request for " + leave.StartDate.ToString("yyyy-MM-dd") +
                " to " + leave.EndDate.ToString("yyyy-MM-dd") + " was " + decision + ".",
            Link = "/leave", CreatedUtc = DateTime.UtcNow
        });
    }
}

public sealed record ApplyLeaveRequest(string LeaveType, DateOnly StartDate, DateOnly EndDate, string Reason);
public sealed record LeaveDecisionRequest(string Decision, string? Comment);
public sealed record LeaveItemResponse(int Id, string EmployeeCode, string EmployeeName,
    string LeaveType, DateOnly StartDate, DateOnly EndDate, string Reason,
    string Status, DateTime RequestedUtc, string? ReviewerComment, string? ManagerReviewerComment);
