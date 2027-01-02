using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VemedERP.Api.Data;
using VemedERP.Api.Models;
using VemedERP.Api.Security;

namespace VemedERP.Api.Controllers;

[ApiController]
[Route("api/self-service/documents")]
[Authorize]
[AutoValidateAntiforgeryToken]
public sealed class EmployeeDocumentsController(VemedDbContext db, IWebHostEnvironment environment) : ControllerBase
{
    private const long MaxBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> Types = new(StringComparer.Ordinal) { "Identity", "Address", "Education", "BankProof", "Other" };

    private async Task<int?> CurrentEmployeeId(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return await db.Employees.Where(x => x.UserId == userId && x.IsActive)
            .Select(x => (int?)x.Id).SingleOrDefaultAsync(ct);
    }

    [HttpGet]
    [Authorize(Roles = VemedRoles.Employee)]
    public async Task<IActionResult> Mine(CancellationToken ct)
    {
        var employeeId = await CurrentEmployeeId(ct);
        if (!employeeId.HasValue) return NotFound();
        var items = await db.EmployeeDocuments.AsNoTracking().Where(x => x.EmployeeId == employeeId)
            .OrderByDescending(x => x.UploadedUtc)
            .Select(x => new { x.Id, x.DocumentType, x.OriginalFileName, x.ContentType, x.SizeBytes, x.ScanStatus, x.UploadedUtc })
            .ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost]
    [Authorize(Roles = VemedRoles.Employee)]
    [RequestSizeLimit(MaxBytes + 128 * 1024)]
    public async Task<IActionResult> Upload([FromForm] IFormFile? file, [FromForm] string? documentType, CancellationToken ct)
    {
        // File uploads stay disabled until durable private object storage and malware scanning are configured.
        return StatusCode(StatusCodes.Status503ServiceUnavailable,
            new { message = "Employee document uploads are temporarily disabled while secure storage and malware scanning are configured." });

        var employeeId = await CurrentEmployeeId(ct);
        if (!employeeId.HasValue) return NotFound();
        if (file is null || file.Length is <= 0 or > MaxBytes)
            return BadRequest(new { message = "Choose a file between 1 byte and 5 MB." });
        var type = documentType?.Trim();
        if (string.IsNullOrWhiteSpace(type) || !Types.Contains(type))
            return BadRequest(new { message = "Document type must be Identity, Address, Education, BankProof or Other." });

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var expected = extension switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => null
        };
        if (expected is null) return BadRequest(new { message = "Only PDF, PNG and JPG files are accepted." });

        var signature = new byte[8];
        await using (var input = file.OpenReadStream())
        {
            var read = await input.ReadAsync(signature.AsMemory(0, signature.Length), ct);
            if (!HasValidSignature(extension, signature, read))
                return BadRequest(new { message = "File content does not match the permitted file type." });
        }

        var storageKey = Guid.NewGuid().ToString("N");
        var root = Path.Combine(environment.ContentRootPath, "App_Data", "PrivateDocuments", "Pending");
        Directory.CreateDirectory(root);
        var path = Path.Combine(root, storageKey + extension);
        try
        {
            await using (var output = System.IO.File.Create(path))
                await file.CopyToAsync(output, ct);

            var originalName = Path.GetFileName(file.FileName);
            if (originalName.Length > 255) originalName = originalName[^255..];
            var item = new EmployeeDocument
            {
                EmployeeId = employeeId.Value, DocumentType = type,
                OriginalFileName = originalName, StorageKey = storageKey + extension,
                ContentType = expected, SizeBytes = file.Length, ScanStatus = "PendingScan"
            };
            db.EmployeeDocuments.Add(item);
            await db.SaveChangesAsync(ct);
            return Created("/api/self-service/documents", new { item.Id, item.ScanStatus, message = "Uploaded to private quarantine. HR review and malware scanning are required before download." });
        }
        catch
        {
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            throw;
        }
    }

    [HttpGet("{id:long}/download")]
    [Authorize(Roles = VemedRoles.Employee + "," + VemedRoles.HR + "," + VemedRoles.AdminAccess)]
    public async Task<IActionResult> Download(long id, CancellationToken ct)
    {
        var item = await db.EmployeeDocuments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isOwner = await db.Employees.AnyAsync(x => x.Id == item.EmployeeId && x.UserId == userId, ct);
        if (!isOwner && !User.IsInRole(VemedRoles.HR) && !User.IsInRole(VemedRoles.Admin) && !User.IsInRole(VemedRoles.SuperAdmin)) return Forbid();
        if (item.ScanStatus != "Clean") return Conflict(new { message = "Document is not cleared for download." });
        var path = FindStoredPath(item.StorageKey);
        if (path is null || !System.IO.File.Exists(path)) return NotFound();
        return PhysicalFile(path, item.ContentType, item.OriginalFileName);
    }


    [HttpGet("{id:long}/quarantine")]
    [Authorize(Roles = VemedRoles.HrAdmin)]
    public async Task<IActionResult> Quarantine(long id, CancellationToken ct)
    {
        var item = await db.EmployeeDocuments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (item.ScanStatus != "PendingScan") return Conflict(new { message = "Only pending documents are available for quarantine scanning." });
        var path = FindStoredPath(item.StorageKey);
        if (path is null || !System.IO.File.Exists(path)) return NotFound();
        return PhysicalFile(path, item.ContentType, item.OriginalFileName);
    }

    [HttpGet("review-queue")]
    [Authorize(Roles = VemedRoles.HrAdmin)]
    public async Task<IActionResult> ReviewQueue(CancellationToken ct)
    {
        var items = await db.EmployeeDocuments.AsNoTracking().Where(x => x.ScanStatus == "PendingScan")
            .Join(db.Employees.AsNoTracking(), d => d.EmployeeId, e => e.Id,
                (d, e) => new { d.Id, e.EmployeeCode, e.FullName, d.DocumentType, d.OriginalFileName, d.SizeBytes, d.UploadedUtc })
            .OrderBy(x => x.UploadedUtc).ToListAsync(ct);
        return Ok(items);
    }

    [HttpPut("{id:long}/review")]
    [Authorize(Roles = VemedRoles.HrAdmin)]
    public async Task<IActionResult> Review(long id, DocumentReviewRequest request, CancellationToken ct)
    {
        if (request.Status is not ("Clean" or "Rejected"))
            return BadRequest(new { message = "Status must be Clean or Rejected after an authorized malware scan." });
        var item = await db.EmployeeDocuments.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (item.ScanStatus != "PendingScan")
            return Conflict(new { message = "Only pending documents can be reviewed." });
        item.ScanStatus = request.Status;
        item.ReviewedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        item.ReviewedUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { item.Id, item.ScanStatus });
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = VemedRoles.Employee)]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        var employeeId = await CurrentEmployeeId(ct);
        if (!employeeId.HasValue) return NotFound();
        var item = await db.EmployeeDocuments.SingleOrDefaultAsync(x => x.Id == id && x.EmployeeId == employeeId, ct);
        if (item is null) return NotFound();
        if (item.ScanStatus == "Clean") return Conflict(new { message = "Reviewed documents cannot be deleted by the employee. Contact HR." });
        var path = FindStoredPath(item.StorageKey);
        if (path is not null && System.IO.File.Exists(path)) System.IO.File.Delete(path);
        db.EmployeeDocuments.Remove(item);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private string? FindStoredPath(string storageKey)
    {
        var root = Path.Combine(environment.ContentRootPath, "App_Data", "PrivateDocuments");
        var pending = Path.Combine(root, "Pending", storageKey);
        var clean = Path.Combine(root, "Clean", storageKey);
        if (System.IO.File.Exists(clean)) return clean;
        if (System.IO.File.Exists(pending)) return pending;
        return null;
    }

    private static bool HasValidSignature(string extension, byte[] bytes, int read) => extension switch
    {
        ".pdf" => read >= 5 && bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46 && bytes[4] == 0x2D,
        ".png" => read >= 8 && bytes.SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
        ".jpg" or ".jpeg" => read >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
        _ => false
    };
}

public sealed record DocumentReviewRequest(string Status);
