namespace VemedERP.Api.Models;

public sealed class EmployeeDocument
{
    public long Id { get; set; }
    public int EmployeeId { get; set; }
    public required string DocumentType { get; set; }
    public required string OriginalFileName { get; set; }
    public required string StorageKey { get; set; }
    public required string ContentType { get; set; }
    public long SizeBytes { get; set; }
    public string ScanStatus { get; set; } = "PendingScan";
    public string? ReviewedByUserId { get; set; }
    public DateTime UploadedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedUtc { get; set; }
}
