namespace VemedERP.Api.Models;

public sealed class Employee
{
    public int Id { get; set; }
    public required string EmployeeCode { get; set; }
    public required string FullName { get; set; }
    public string? UserId { get; set; }
    public int? ReportingManagerEmployeeId { get; set; }
    public string? Department { get; set; }
    public string? Designation { get; set; }
    public string? EmploymentType { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public DateOnly? JoiningDate { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
