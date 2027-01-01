using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net.Mail;
using VemedERP.Api.Data;
using VemedERP.Api.Models;
using VemedERP.Api.Security;

namespace VemedERP.Api.Controllers;

[ApiController]
[Route("api/employees")]
[AutoValidateAntiforgeryToken]
public sealed class EmployeesController(VemedDbContext db) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = VemedRoles.HrManagementAdmin)]
    public async Task<IActionResult> List(string? search, int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        if (page < 1 || pageSize is < 1 or > 200)
            return BadRequest(new { message = "Page must be positive and pageSize must be 1–200." });
        var query = db.Employees.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.EmployeeCode.Contains(term) || x.FullName.Contains(term) ||
                (x.Department != null && x.Department.Contains(term)) ||
                (x.Designation != null && x.Designation.Contains(term)));
        }
        var total = await query.CountAsync(ct);
        var employees = await query.OrderBy(x => x.EmployeeCode).Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);
        var items = employees.Select(ToResponse).ToList();
        return Ok(new { page, pageSize, total, items });
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = VemedRoles.HrManagementAdmin)]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var employee = await db.Employees.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return employee is null ? NotFound() : Ok(ToResponse(employee));
    }

    [HttpPost]
    [Authorize(Roles = VemedRoles.HrAdmin)]
    public async Task<IActionResult> Create(EmployeeCreateRequest request, CancellationToken ct)
    {
        var error = Validate(request.EmployeeCode, request.FullName, request.Department, request.Designation,
            request.Email, request.Phone, request.EmploymentType);
        if (error is not null) return BadRequest(new { message = error });
        var code = request.EmployeeCode.Trim();
        if (await db.Employees.AnyAsync(x => x.EmployeeCode == code, ct))
            return Conflict(new { message = "Employee code already exists." });
        if (request.ReportingManagerEmployeeId.HasValue &&
            !await db.Employees.AnyAsync(x => x.Id == request.ReportingManagerEmployeeId.Value && x.IsActive, ct))
            return BadRequest(new { message = "Select an active reporting manager." });
        var employee = new Employee
        {
            EmployeeCode = code, FullName = request.FullName.Trim(),
            Department = Clean(request.Department), Designation = Clean(request.Designation),
            EmploymentType = Clean(request.EmploymentType), Email = Clean(request.Email),
            Phone = Clean(request.Phone), JoiningDate = request.JoiningDate,
            ReportingManagerEmployeeId = request.ReportingManagerEmployeeId,
            IsActive = true, CreatedUtc = DateTime.UtcNow
        };
        db.Employees.Add(employee);
        await db.SaveChangesAsync(ct);
        return Created($"/api/employees/{employee.Id}", ToResponse(employee));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = VemedRoles.HrAdmin)]
    public async Task<IActionResult> Update(int id, EmployeeUpdateRequest request, CancellationToken ct)
    {
        var error = Validate("valid", request.FullName, request.Department, request.Designation,
            request.Email, request.Phone, request.EmploymentType);
        if (error is not null) return BadRequest(new { message = error });
        var employee = await db.Employees.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (employee is null) return NotFound();
        employee.FullName = request.FullName.Trim();
        employee.Department = Clean(request.Department);
        employee.Designation = Clean(request.Designation);
        employee.EmploymentType = Clean(request.EmploymentType);
        employee.Email = Clean(request.Email);
        employee.Phone = Clean(request.Phone);
        if (request.ReportingManagerEmployeeId == id)
            return BadRequest(new { message = "An employee cannot report to themselves." });
        if (request.ReportingManagerEmployeeId.HasValue)
        {
            var manager = await db.Employees.SingleOrDefaultAsync(x => x.Id == request.ReportingManagerEmployeeId.Value && x.IsActive, ct);
            if (manager is null) return BadRequest(new { message = "Select an active reporting manager." });
            var visited = new HashSet<int> { id };
            var current = manager;
            while (current.ReportingManagerEmployeeId.HasValue)
            {
                if (!visited.Add(current.Id))
                    return Conflict(new { message = "Reporting manager hierarchy would create a cycle." });
                current = await db.Employees.SingleOrDefaultAsync(x => x.Id == current.ReportingManagerEmployeeId.Value, ct);
                if (current is null) break;
            }
            if (current is not null && !visited.Add(current.Id))
                return Conflict(new { message = "Reporting manager hierarchy would create a cycle." });
        }
        if (request.ReportingManagerEmployeeId.HasValue)
            employee.ReportingManagerEmployeeId = request.ReportingManagerEmployeeId;
        employee.JoiningDate = request.JoiningDate;
        employee.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);
        return Ok(ToResponse(employee));
    }

    [HttpPut("{id:int}/reporting-manager")]
    [Authorize(Roles = VemedRoles.HrAdmin)]
    public async Task<IActionResult> AssignReportingManager(int id, ReportingManagerRequest request, CancellationToken ct)
    {
        var employee = await db.Employees.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (employee is null) return NotFound();
        if (request.ReportingManagerEmployeeId == id)
            return BadRequest(new { message = "An employee cannot report to themselves." });

        if (request.ReportingManagerEmployeeId.HasValue)
        {
            var managerId = request.ReportingManagerEmployeeId.Value;
            var manager = await db.Employees.SingleOrDefaultAsync(x => x.Id == managerId && x.IsActive, ct);
            if (manager is null)
                return BadRequest(new { message = "Select an active reporting manager." });

            var visited = new HashSet<int> { id };
            var current = manager;
            while (true)
            {
                if (!visited.Add(current.Id))
                    return Conflict(new { message = "Reporting manager hierarchy would create a cycle." });
                if (!current.ReportingManagerEmployeeId.HasValue) break;
                current = await db.Employees.SingleOrDefaultAsync(
                    x => x.Id == current.ReportingManagerEmployeeId.Value, ct);
                if (current is null) break;
            }
        }

        employee.ReportingManagerEmployeeId = request.ReportingManagerEmployeeId;
        await db.SaveChangesAsync(ct);
        return Ok(new { employee.Id, employee.ReportingManagerEmployeeId });
    }

    private static string? Validate(string? code, string? name, string? department, string? designation,
        string? email, string? phone, string? employmentType)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length > 30) return "Employee Code is required (maximum 30 characters).";
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 160) return "Employee name is required (maximum 160 characters).";
        if (department?.Length > 100) return "Department must be 100 characters or fewer.";
        if (designation?.Length > 100) return "Designation must be 100 characters or fewer.";
        if (email?.Length > 254) return "Email must be 254 characters or fewer.";
        if (!string.IsNullOrWhiteSpace(email))
        {
            try { _ = new MailAddress(email.Trim()); }
            catch { return "Email address is invalid."; }
        }
        if (phone?.Length > 30) return "Phone must be 30 characters or fewer.";
        if (!string.IsNullOrWhiteSpace(employmentType) &&
            !new[] { "Office", "Factory" }.Contains(employmentType.Trim(), StringComparer.OrdinalIgnoreCase))
            return "Employment Type must be Office or Factory.";
        return null;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static EmployeeResponse ToResponse(Employee x) => new(x.Id, x.EmployeeCode, x.FullName,
        x.Department, x.Designation, x.EmploymentType, x.Email, x.Phone, x.JoiningDate, x.IsActive, x.ReportingManagerEmployeeId);
}

public sealed record EmployeeCreateRequest(string EmployeeCode, string FullName, string? Department,
    string? Designation, string? EmploymentType, string? Email, string? Phone, DateOnly? JoiningDate, int? ReportingManagerEmployeeId = null);
public sealed record EmployeeUpdateRequest(string FullName, string? Department, string? Designation,
    string? EmploymentType, string? Email, string? Phone, DateOnly? JoiningDate, bool IsActive, int? ReportingManagerEmployeeId = null);
public sealed record ReportingManagerRequest(int? ReportingManagerEmployeeId);
public sealed record EmployeeResponse(int Id, string EmployeeCode, string FullName, string? Department,
    string? Designation, string? EmploymentType, string? Email, string? Phone, DateOnly? JoiningDate, bool IsActive, int? ReportingManagerEmployeeId);
