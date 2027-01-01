namespace VemedERP.Api.Models;

public sealed class LeaveRequest
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public required string LeaveType { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public required string Reason { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime RequestedUtc { get; set; } = DateTime.UtcNow;
    public string? ReviewedByUserId { get; set; }
    public DateTime? ReviewedUtc { get; set; }
    public string? ReviewerComment { get; set; }
    public string? ManagerReviewedByUserId { get; set; }
    public DateTime? ManagerReviewedUtc { get; set; }
    public string? ManagerReviewerComment { get; set; }
}
