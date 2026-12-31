namespace VemedERP.Api.Models;

public sealed class EmployeeBankDetails
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public required string CipherText { get; set; }
    public required string Nonce { get; set; }
    public required string AuthTag { get; set; }
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
}
