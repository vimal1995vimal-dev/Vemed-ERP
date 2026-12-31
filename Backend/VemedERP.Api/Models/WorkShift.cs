namespace VemedERP.Api.Models;

public sealed class WorkShift
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public int BreakMinutes { get; set; }
    public int GraceMinutes { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class EmployeeShiftAssignment
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public int WorkShiftId { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
