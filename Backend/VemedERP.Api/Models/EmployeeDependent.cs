namespace VemedERP.Api.Models;

public sealed class EmployeeDependent
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public required string FullName { get; set; }
    public required string Relationship { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? Phone { get; set; }
    public bool IsEmergencyContact { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
