using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VemedERP.Api.Security;

namespace VemedERP.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AutoValidateAntiforgeryToken]
public sealed class AuthController(
    UserManager<IdentityUser> users,
    SignInManager<IdentityUser> signIn,
    RoleManager<IdentityRole> roles,
    IAntiforgery antiforgery,
    IConfiguration configuration) : ControllerBase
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
