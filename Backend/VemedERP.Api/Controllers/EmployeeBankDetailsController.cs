using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VemedERP.Api.Data;
using VemedERP.Api.Models;
using VemedERP.Api.Security;

namespace VemedERP.Api.Controllers;

[ApiController]
[Route("api/self-service/bank-details")]
[Authorize]
[AutoValidateAntiforgeryToken]
public sealed class EmployeeBankDetailsController(VemedDbContext db, BankDataProtector protector) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = VemedRoles.Employee)]
    public async Task<IActionResult> Mine(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var employeeId = await db.Employees.Where(x => x.UserId == userId && x.IsActive)
            .Select(x => (int?)x.Id).SingleOrDefaultAsync(ct);
        if (!employeeId.HasValue) return NotFound();
        var item = await db.EmployeeBankDetails.AsNoTracking().SingleOrDefaultAsync(x => x.EmployeeId == employeeId, ct);
        if (item is null) return NotFound(new { message = "Bank details have not been submitted." });
        if (!protector.IsConfigured) return StatusCode(503, new { message = "Bank data encryption key is not configured." });
        var details = JsonSerializer.Deserialize<BankDetailsPayload>(
            protector.Unprotect(item.CipherText, item.Nonce, item.AuthTag));
        if (details is null) return StatusCode(500, new { message = "Stored bank details could not be read." });
        var masked = details.AccountNumber.Length <= 4 ? "****" : new string('*', details.AccountNumber.Length - 4) + details.AccountNumber[^4..];
        return Ok(new { details.AccountHolderName, AccountNumber = masked, details.IfscCode, item.UpdatedUtc });
    }

    [HttpPut]
    [Authorize(Roles = VemedRoles.Employee)]
    public async Task<IActionResult> Save(BankDetailsRequest request, CancellationToken ct)
    {
        if (!protector.IsConfigured)
            return StatusCode(503, new { message = "Bank data encryption key is not configured. Contact system administrator." });
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var employeeId = await db.Employees.Where(x => x.UserId == userId && x.IsActive)
            .Select(x => (int?)x.Id).SingleOrDefaultAsync(ct);
        if (!employeeId.HasValue) return NotFound();
        var holder = request.AccountHolderName?.Trim();
        var account = request.AccountNumber?.Trim();
        var ifsc = request.IfscCode?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(holder) || holder.Length > 160)
            return BadRequest(new { message = "Account holder name is required (maximum 160 characters)." });
        if (account is null || !Regex.IsMatch(account, @"^[0-9]{6,20}$"))
            return BadRequest(new { message = "Account number must contain 6–20 digits." });
        if (ifsc is null || !Regex.IsMatch(ifsc, @"^[A-Z]{4}0[A-Z0-9]{6}$"))
            return BadRequest(new { message = "Enter a valid 11-character IFSC code." });

        var payload = JsonSerializer.Serialize(new BankDetailsPayload(holder, account, ifsc));
        var encrypted = protector.Protect(payload);
        var item = await db.EmployeeBankDetails.SingleOrDefaultAsync(x => x.EmployeeId == employeeId, ct);
        if (item is null)
        {
            item = new EmployeeBankDetails { EmployeeId = employeeId.Value,
                CipherText = encrypted.CipherText, Nonce = encrypted.Nonce, AuthTag = encrypted.AuthTag };
            db.EmployeeBankDetails.Add(item);
        }
        else
        {
            item.CipherText = encrypted.CipherText;
            item.Nonce = encrypted.Nonce;
            item.AuthTag = encrypted.AuthTag;
            item.UpdatedUtc = DateTime.UtcNow;
        }
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "Bank details encrypted and saved." });
    }

    [HttpGet("/api/hr/employees/{employeeId:int}/bank-details")]
    [Authorize(Roles = VemedRoles.HrAdmin)]
    public async Task<IActionResult> ForHr(int employeeId, CancellationToken ct)
    {
        if (!protector.IsConfigured)
            return StatusCode(503, new { message = "Bank data encryption key is not configured." });
        var item = await db.EmployeeBankDetails.AsNoTracking().SingleOrDefaultAsync(x => x.EmployeeId == employeeId, ct);
        if (item is null) return NotFound();
        var details = JsonSerializer.Deserialize<BankDetailsPayload>(
            protector.Unprotect(item.CipherText, item.Nonce, item.AuthTag));
        return details is null ? StatusCode(500) : Ok(new { details.AccountHolderName, details.AccountNumber, details.IfscCode, item.UpdatedUtc });
    }
}

public sealed record BankDetailsRequest(string AccountHolderName, string AccountNumber, string IfscCode);
public sealed record BankDetailsPayload(string AccountHolderName, string AccountNumber, string IfscCode);
