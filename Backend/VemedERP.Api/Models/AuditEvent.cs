namespace VemedERP.Api.Models;

public sealed class AuditEvent
{
    public long Id { get; set; }
    public string? UserId { get; set; }
    public required string Action { get; set; }
    public required string Path { get; set; }
    public required string HttpMethod { get; set; }
    public int StatusCode { get; set; }
    public DateTime OccurredUtc { get; set; } = DateTime.UtcNow;
}
