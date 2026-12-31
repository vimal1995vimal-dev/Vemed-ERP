using System.Globalization;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VemedERP.Api.Data;
using VemedERP.Api.Models;
using VemedERP.Api.Security;

namespace VemedERP.Api.Controllers;

[ApiController]
[Route("api/employees/import")]
[AutoValidateAntiforgeryToken]
[Authorize(Roles = VemedRoles.HrAdmin)]
public sealed class EmployeeImportController(VemedDbContext db) : ControllerBase
{
    [HttpPost("xlsx")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> ImportXlsx([FromForm] IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "Please select a non-empty Excel file." });
        if (!Path.GetExtension(file.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "Only .xlsx files are accepted." });
        if (file.Length > 5 * 1024 * 1024)
            return BadRequest(new { message = "Maximum file size is 5 MB." });

        using var stream = file.OpenReadStream();
        XLWorkbook workbook;
        try { workbook = new XLWorkbook(stream); }
        catch { return BadRequest(new { message = "The uploaded file is not a valid .xlsx workbook." }); }

        using (workbook)
        {
            var sheet = workbook.Worksheets.FirstOrDefault();
            if (sheet is null) return BadRequest(new { message = "The workbook has no worksheet." });
            var headerRow = sheet.FirstRowUsed();
            if (headerRow is null) return BadRequest(new { message = "The worksheet is empty." });

            var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var cell in headerRow.CellsUsed())
            {
                var key = Normalize(cell.GetString());
                if (!string.IsNullOrEmpty(key)) columns[key] = cell.Address.ColumnNumber;
            }

            if (!columns.TryGetValue("ecode", out var codeColumn) ||
                !columns.TryGetValue("name", out var nameColumn))
                return BadRequest(new { message = "Required columns E.CODE and NAME were not found." });

            columns.TryGetValue("department", out var departmentColumn);
            columns.TryGetValue("designation", out var designationColumn);
            columns.TryGetValue("employmenttype", out var employmentTypeColumn);
            columns.TryGetValue("phone", out var phoneColumn);
            columns.TryGetValue("email", out var emailColumn);
            columns.TryGetValue("status", out var statusColumn);
            var joiningColumn = columns.GetValueOrDefault("dateofjoinig");
            if (joiningColumn == 0) joiningColumn = columns.GetValueOrDefault("dateofjoining");

            var created = 0;
            var updated = 0;
            var skipped = 0;
            var errors = new List<string>();
            var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? headerRow.RowNumber();

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            for (var rowNumber = headerRow.RowNumber() + 1; rowNumber <= lastRow; rowNumber++)
            {
                var row = sheet.Row(rowNumber);
                var code = row.Cell(codeColumn).GetFormattedString().Trim();
                var name = row.Cell(nameColumn).GetFormattedString().Trim();
                if (string.IsNullOrWhiteSpace(code) && string.IsNullOrWhiteSpace(name))
                {
                    skipped++;
                    continue;
                }
                if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
                {
                    errors.Add($"Row {rowNumber}: Employee code and name are both required.");
                    continue;
                }
                if (!seenCodes.Add(code))
                {
                    errors.Add($"Row {rowNumber}: Duplicate employee code '{code}' in this workbook.");
                    continue;
                }

                DateOnly? joiningDate = null;
                if (joiningColumn > 0 && !row.Cell(joiningColumn).IsEmpty())
                {
                    var dateCell = row.Cell(joiningColumn);
                    DateTime parsedDate;
                    var validDate = dateCell.DataType == XLDataType.DateTime
                        ? TryGetDate(dateCell, out parsedDate)
                        : DateTime.TryParse(dateCell.GetFormattedString(), CultureInfo.InvariantCulture,
                            DateTimeStyles.None, out parsedDate);
                    if (!validDate)
                    {
                        errors.Add($"Row {rowNumber}: Joining date is not a valid date.");
                        continue;
                    }
                    joiningDate = DateOnly.FromDateTime(parsedDate);
                }

                var department = departmentColumn > 0 ? EmptyToNull(row.Cell(departmentColumn).GetFormattedString()) : null;
                var designation = designationColumn > 0 ? EmptyToNull(row.Cell(designationColumn).GetFormattedString()) : null;
                var employmentType = employmentTypeColumn > 0 ? EmptyToNull(row.Cell(employmentTypeColumn).GetFormattedString()) : null;
                var phone = phoneColumn > 0 ? EmptyToNull(row.Cell(phoneColumn).GetFormattedString()) : null;
                var email = emailColumn > 0 ? EmptyToNull(row.Cell(emailColumn).GetFormattedString()) : null;
                var status = statusColumn > 0 ? EmptyToNull(row.Cell(statusColumn).GetFormattedString()) : null;
                if (employmentType is not null && !new[] { "office", "factory" }.Contains(employmentType, StringComparer.OrdinalIgnoreCase))
                { errors.Add($"Row {rowNumber}: Employment Type must be Office or Factory."); continue; }
                if (status is not null && !new[] { "active", "inactive" }.Contains(status, StringComparer.OrdinalIgnoreCase))
                { errors.Add($"Row {rowNumber}: Status must be Active or Inactive."); continue; }
                var employee = await db.Employees.FirstOrDefaultAsync(x => x.EmployeeCode == code, cancellationToken);
                if (employee is null)
                {
                    db.Employees.Add(new Employee
                    {
                        EmployeeCode = code,
                        FullName = name,
                        Department = department,
                        Designation = designation,
                        EmploymentType = employmentType,
                        Phone = phone,
                        Email = email,
                        JoiningDate = joiningDate,
                        IsActive = !string.Equals(status, "inactive", StringComparison.OrdinalIgnoreCase),
                        CreatedUtc = DateTime.UtcNow
                    });
                    created++;
                }
                else
                {
                    employee.FullName = name;
                    if (department is not null) employee.Department = department;
                    if (designation is not null) employee.Designation = designation;
                    if (employmentType is not null) employee.EmploymentType = employmentType;
                    if (phone is not null) employee.Phone = phone;
                    if (email is not null) employee.Email = email;
                    if (status is not null) employee.IsActive = !string.Equals(status, "inactive", StringComparison.OrdinalIgnoreCase);
                    if (joiningDate.HasValue) employee.JoiningDate = joiningDate;
                    updated++;
                }
            }

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { totalRows = Math.Max(0, lastRow - headerRow.RowNumber()), created, updated, skipped, errors });
        }
    }

    private static string Normalize(string value) =>
        new string(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    private static string? EmptyToNull(string value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool TryGetDate(IXLCell cell, out DateTime value)
    {
        try { value = cell.GetDateTime(); return true; }
        catch { value = default; return false; }
    }
}
