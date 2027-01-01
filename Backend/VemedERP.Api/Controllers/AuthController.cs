using System.Security.Cryptography;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VemedERP.Api.Security;
using VemedERP.Api.Data;

namespace VemedERP.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AutoValidateAntiforgeryToken]
public sealed class AuthController(
    UserManager<IdentityUser> users,
    SignInManager<IdentityUser> signIn,
    RoleManager<IdentityRole> roles,
    IAntiforgery antiforgery,
    IConfiguration configuration,
    VemedDbContext db) : ControllerBase
{
    [HttpGet("csrf-token")]
    [IgnoreAntiforgeryToken]
    [AllowAnonymous]
    public IActionResult GetCsrfToken()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new { requestToken = tokens.RequestToken, headerName = tokens.HeaderName });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "Email and password are required." });

        var loginId = request.Email.Trim();
        var user = await users.FindByEmailAsync(loginId) ?? await users.FindByNameAsync(loginId);
        if (user is null) return Unauthorized(new { message = "Invalid email or password." });

        var result = await signIn.PasswordSignInAsync(user, request.Password, request.RememberMe, lockoutOnFailure: true);
        if (!result.Succeeded)
            return Unauthorized(new { message = result.IsLockedOut ? "Account temporarily locked. Try again later." : "Invalid email or password." });

        return Ok(new { user = new { user.Id, user.Email, user.UserName }, roles = await users.GetRolesAsync(user) });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return Ok(new { message = "Signed out." });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        return Ok(new { user = new { user.Id, user.Email, user.UserName }, roles = await users.GetRolesAsync(user) });
    }


    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CurrentPassword) || string.IsNullOrWhiteSpace(request.NewPassword))
            return BadRequest(new { message = "Current and new passwords are required." });
        if (request.NewPassword.Length < 12)
            return BadRequest(new { message = "New password must be at least 12 characters." });
        var user = await users.GetUserAsync(User);
        if (user is null) return Unauthorized();
        var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
            return BadRequest(new { errors = result.Errors.Select(x => x.Description) });
        await signIn.RefreshSignInAsync(user);
        return Ok(new { message = "Password changed successfully." });
    }


    // Emergency recovery is restricted to one pre-existing account and can succeed only once.
    // Configure SuperAdminRecovery__Token as a high-entropy Railway secret before enabling it.
    [HttpPost("super-admin-recovery")]
    [IgnoreAntiforgeryToken]
    [AllowAnonymous]
    public async Task<IActionResult> RecoverSuperAdmin([FromHeader(Name = "X-SuperAdmin-Recovery-Token")] string? suppliedToken, SuperAdminRecoveryRequest request)
    {
        const string targetEmail = "production@vemedpharmaceuticals.com";
        const string markerType = "VemedERP.SuperAdminRecoveryCompleted";
        var configuredToken = configuration["SuperAdminRecovery:Token"];
        if (string.IsNullOrWhiteSpace(configuredToken) || Encoding.UTF8.GetByteCount(configuredToken) < 32 ||
            string.IsNullOrWhiteSpace(suppliedToken) ||
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(configuredToken), Encoding.UTF8.GetBytes(suppliedToken)))
            return Unauthorized(new { message = "Recovery is not enabled or the recovery token is invalid." });

        if (!string.Equals(request.Email?.Trim(), targetEmail, StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 12)
            return BadRequest(new { message = "Provide the designated account email and a new password of at least 12 characters." });

        var user = await users.FindByEmailAsync(targetEmail);
        if (user is null) return NotFound(new { message = "The designated account was not found." });

        await using var transaction = await db.Database.BeginTransactionAsync();
        if ((await users.GetClaimsAsync(user)).Any(c => c.Type == markerType && c.Value == "true"))
            return Conflict(new { message = "Super Admin recovery has already been completed." });

        if (!await roles.RoleExistsAsync(VemedRoles.SuperAdmin))
        {
            var roleCreated = await roles.CreateAsync(new IdentityRole(VemedRoles.SuperAdmin));
            if (!roleCreated.Succeeded)
                return StatusCode(StatusCodes.Status500InternalServerError, new { errors = roleCreated.Errors.Select(x => x.Description) });
        }

        var resetToken = await users.GeneratePasswordResetTokenAsync(user);
        var passwordResult = await users.ResetPasswordAsync(user, resetToken, request.NewPassword);
        if (!passwordResult.Succeeded)
            return BadRequest(new { errors = passwordResult.Errors.Select(x => x.Description) });

        if (!await users.IsInRoleAsync(user, VemedRoles.SuperAdmin))
        {
            var roleResult = await users.AddToRoleAsync(user, VemedRoles.SuperAdmin);
            if (!roleResult.Succeeded)
                return StatusCode(StatusCodes.Status500InternalServerError, new { errors = roleResult.Errors.Select(x => x.Description) });
        }

        await users.SetLockoutEndDateAsync(user, null);
        await users.ResetAccessFailedCountAsync(user);
        var markerResult = await users.AddClaimAsync(user, new Claim(markerType, "true"));
        if (!markerResult.Succeeded)
            return StatusCode(StatusCodes.Status500InternalServerError, new { errors = markerResult.Errors.Select(x => x.Description) });

        await transaction.CommitAsync();
        return Ok(new { message = "Super Admin recovery completed. Sign in with the designated email and the new password. Remove SuperAdminRecovery:Token from Railway immediately." });
    }

    [HttpPost("bootstrap-admin")]
    [AllowAnonymous]
    public async Task<IActionResult> BootstrapAdmin(BootstrapAdminRequest request)
    {
        var configuredToken = configuration["Bootstrap:Token"];
        if (string.IsNullOrWhiteSpace(configuredToken) || string.IsNullOrWhiteSpace(request.Token) ||
            !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(configuredToken), Encoding.UTF8.GetBytes(request.Token)))
            return Unauthorized(new { message = "Admin bootstrap is not enabled or token is invalid." });

        if (await users.Users.AnyAsync())
            return Conflict(new { message = "Bootstrap is closed because an account already exists." });

        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "Email and password are required." });

        var user = new IdentityUser { UserName = request.Email.Trim(), Email = request.Email.Trim(), EmailConfirmed = true };
        var created = await users.CreateAsync(user, request.Password);
        if (!created.Succeeded)
            return BadRequest(new { errors = created.Errors.Select(x => x.Description) });

        foreach (var roleName in new[] { VemedRoles.SuperAdmin, VemedRoles.Admin, VemedRoles.HR, VemedRoles.Management, VemedRoles.Employee })
        {
            if (!await roles.RoleExistsAsync(roleName))
            {
                var roleResult = await roles.CreateAsync(new IdentityRole(roleName));
                if (!roleResult.Succeeded)
                    return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Admin created, but role initialization failed.", errors = roleResult.Errors.Select(x => x.Description) });
            }
        }

        var assigned = await users.AddToRoleAsync(user, VemedRoles.SuperAdmin);
        if (!assigned.Succeeded)
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Admin created, but Admin role assignment failed.", errors = assigned.Errors.Select(x => x.Description) });

        return Created("/api/auth/me", new { message = "Initial Super Admin account created. Remove Bootstrap:Token from server configuration immediately." });
    }
}

public sealed record LoginRequest(string Email, string Password, bool RememberMe = false);
public sealed record BootstrapAdminRequest(string Token, string Email, string Password);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record SuperAdminRecoveryRequest(string Email, string NewPassword);
