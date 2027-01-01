using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VemedERP.Api.Data;
using VemedERP.Api.Security;
using VemedERP.Api.Models;

namespace VemedERP.Api.Controllers;

[ApiController]
[Route("api/admin/users")]
[Authorize(Roles = VemedRoles.AdminAccess)]
[AutoValidateAntiforgeryToken]
public sealed class AdminUsersController(
    UserManager<IdentityUser> users,
    RoleManager<IdentityRole> roles,
    VemedDbContext db) : ControllerBase
{
    private static readonly string[] AllowedRoles =
        [VemedRoles.Employee, VemedRoles.HR, VemedRoles.Management, VemedRoles.Admin, VemedRoles.SuperAdmin];

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var accounts = await users.Users.OrderBy(x => x.Email).ToListAsync(ct);
        var result = new List<object>();
        foreach (var user in accounts)
        {
            var employee = await db.Employees.AsNoTracking()
                .Where(x => x.UserId == user.Id)
                .Select(x => new { x.Id, x.EmployeeCode, x.FullName })
                .FirstOrDefaultAsync(ct);
            result.Add(new
            {
                user.Id, user.Email, user.UserName,
                IsLocked = user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTimeOffset.UtcNow,
                Roles = await users.GetRolesAsync(user),
                Employee = employee
            });
        }
        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateUserRequest request, CancellationToken ct)
    {
        var email = request.Email?.Trim();
        var loginId = string.IsNullOrWhiteSpace(request.LoginId) ? email : request.LoginId.Trim();
        var role = request.Role?.Trim();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "Email and temporary password are required." });
        if (string.IsNullOrWhiteSpace(role) || !AllowedRoles.Contains(role, StringComparer.Ordinal))
            return BadRequest(new { message = "Select a valid role: Employee, HR, Management, Admin or SuperAdmin." });
        if (role == VemedRoles.SuperAdmin && !User.IsInRole(VemedRoles.SuperAdmin))
            return Forbid();
        if (await users.FindByEmailAsync(email) is not null)
            return Conflict(new { message = "An account with this email already exists." });
        if (string.IsNullOrWhiteSpace(loginId) || loginId.Length > 64 || loginId.Any(char.IsControl))
            return BadRequest(new { message = "Login ID is required and must not contain control characters (max 64 characters)." });
        if (await users.FindByNameAsync(loginId) is not null)
            return Conflict(new { message = "This Login ID is already in use." });

        Employee? employee = null;
        if (role == VemedRoles.Employee)
        {
            if (string.IsNullOrWhiteSpace(request.EmployeeCode))
                return BadRequest(new { message = "Employee Code is required for an Employee account." });
            employee = await db.Employees.SingleOrDefaultAsync(x => x.EmployeeCode == request.EmployeeCode.Trim(), ct);
            if (employee is null) return NotFound(new { message = "Employee Code was not found in Employee Master." });
            if (!employee.IsActive) return Conflict(new { message = "Inactive employees cannot receive a login account." });
            if (!string.IsNullOrEmpty(employee.UserId))
                return Conflict(new { message = "This employee is already linked to a login account." });
        }

        var user = new IdentityUser { UserName = loginId, Email = email, EmailConfirmed = false, LockoutEnabled = true };
        var created = await users.CreateAsync(user, request.Password);
        if (!created.Succeeded)
            return BadRequest(new { errors = created.Errors.Select(x => x.Description) });

        if (!await roles.RoleExistsAsync(role))
        {
            var roleCreated = await roles.CreateAsync(new IdentityRole(role));
            if (!roleCreated.Succeeded)
            {
                await users.DeleteAsync(user);
                return StatusCode(500, new { message = "Could not initialize the requested role." });
            }
        }

        var assigned = await users.AddToRoleAsync(user, role);
        if (!assigned.Succeeded)
        {
            await users.DeleteAsync(user);
            return BadRequest(new { errors = assigned.Errors.Select(x => x.Description) });
        }

        if (employee is not null)
        {
            employee.UserId = user.Id;
            employee.Email ??= email;
            await db.SaveChangesAsync(ct);
        }

        return Created($"/api/admin/users/{user.Id}", new
        {
            user.Id, user.Email, user.UserName, Role = role,
            EmployeeCode = employee?.EmployeeCode,
            message = "Account created. Share the temporary password securely and arrange a password change."
        });
    }

    [HttpPut("{id}/role")]
    public async Task<IActionResult> ChangeRole(string id, ChangeRoleRequest request)
    {
        var newRole = request.Role?.Trim();
        if (string.IsNullOrWhiteSpace(newRole) || !AllowedRoles.Contains(newRole, StringComparer.Ordinal))
            return BadRequest(new { message = "Select a valid role." });

        var user = await users.FindByIdAsync(id);
        if (user is null) return NotFound();
        var currentRoles = await users.GetRolesAsync(user);
        if ((newRole == VemedRoles.SuperAdmin || currentRoles.Contains(VemedRoles.SuperAdmin)) &&
            !User.IsInRole(VemedRoles.SuperAdmin))
            return Forbid();

        if (currentRoles.Contains(VemedRoles.SuperAdmin) && newRole != VemedRoles.SuperAdmin &&
            await users.GetUsersInRoleAsync(VemedRoles.SuperAdmin) is { Count: <= 1 })
            return Conflict(new { message = "The last Super Admin account cannot be demoted." });

        if (newRole == VemedRoles.Employee)
        {
            var linked = await db.Employees.AnyAsync(x => x.UserId == id && x.IsActive);
            if (!linked) return Conflict(new { message = "Link this account to an active Employee Master record before assigning Employee role." });
        }

        if (currentRoles.Contains(newRole)) return Ok(new { user.Id, Role = newRole, message = "Role is already assigned." });
        if (currentRoles.Count > 0)
        {
            var removed = await users.RemoveFromRolesAsync(user, currentRoles);
            if (!removed.Succeeded) return BadRequest(new { errors = removed.Errors.Select(x => x.Description) });
        }
        var added = await users.AddToRoleAsync(user, newRole);
        if (!added.Succeeded) return BadRequest(new { errors = added.Errors.Select(x => x.Description) });
        return Ok(new { user.Id, Role = newRole });
    }

    [HttpPut("{id}/status")]
    public async Task<IActionResult> SetStatus(string id, UserStatusRequest request)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value == id && !request.IsActive)
            return Conflict(new { message = "You cannot deactivate your own Admin account." });

        var targetRoles = await users.GetRolesAsync(user);
        if (targetRoles.Contains(VemedRoles.SuperAdmin) && !User.IsInRole(VemedRoles.SuperAdmin))
            return Forbid();

        if (!request.IsActive && targetRoles.Contains(VemedRoles.SuperAdmin))
        {
            var admins = await users.GetUsersInRoleAsync(VemedRoles.SuperAdmin);
            var activeAdmins = admins.Count(x => !x.LockoutEnd.HasValue || x.LockoutEnd.Value <= DateTimeOffset.UtcNow);
            if (activeAdmins <= 1) return Conflict(new { message = "The last active Super Admin account cannot be deactivated." });
        }

        user.LockoutEnabled = true;
        user.LockoutEnd = request.IsActive ? null : DateTimeOffset.MaxValue;
        var updated = await users.UpdateAsync(user);
        if (!updated.Succeeded) return BadRequest(new { errors = updated.Errors.Select(x => x.Description) });
        return Ok(new { user.Id, IsActive = request.IsActive });
    }
}

public sealed record CreateUserRequest(string Email, string Password, string Role, string? EmployeeCode, string? LoginId = null);
public sealed record ChangeRoleRequest(string Role);
public sealed record UserStatusRequest(bool IsActive);
