namespace VemedERP.Api.Models;

public sealed class SalaryStructure
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public decimal BasicMonthly { get; set; }
    public decimal HraMonthly { get; set; }
    public decimal OtherAllowancesMonthly { get; set; }
    public decimal OtherDeductionsMonthly { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

public sealed class PayrollEntry
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public int PayrollYear { get; set; }
    public int PayrollMonth { get; set; }
    public int CalendarDays { get; set; }
    public decimal PayableDays { get; set; }
    public decimal BasicPay { get; set; }
    public decimal HraPay { get; set; }
    public decimal OtherAllowances { get; set; }
    public decimal OtherDeductions { get; set; }
    public decimal PfDeduction { get; set; }
    public decimal EsiDeduction { get; set; }
    public decimal ProfessionalTax { get; set; }
    public decimal TdsDeduction { get; set; }
    public decimal GrossPay { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal NetPay { get; set; }
    public string Status { get; set; } = "Draft";
    public string? ReviewedByUserId { get; set; }
    public DateTime? ReviewedUtc { get; set; }
    public string? ManagementApprovedByUserId { get; set; }
    public DateTime? ManagementApprovedUtc { get; set; }
    public string? FinalizedByUserId { get; set; }
    public DateTime? FinalizedUtc { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
