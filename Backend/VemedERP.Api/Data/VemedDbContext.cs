using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VemedERP.Api.Models;

namespace VemedERP.Api.Data;

public sealed class VemedDbContext(DbContextOptions<VemedDbContext> options)
    : IdentityDbContext<IdentityUser, IdentityRole, string>(options), IDataProtectionKeyContext
{
    // ASP.NET Core Data Protection keys are stored in PostgreSQL to survive Render restarts.
    public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } = null!;
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<WorkShift> WorkShifts => Set<WorkShift>();
    public DbSet<EmployeeShiftAssignment> EmployeeShiftAssignments => Set<EmployeeShiftAssignment>();
    public DbSet<SalaryStructure> SalaryStructures => Set<SalaryStructure>();
    public DbSet<PayrollEntry> PayrollEntries => Set<PayrollEntry>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<UserNotification> UserNotifications => Set<UserNotification>();
    public DbSet<EmployeeDependent> EmployeeDependents => Set<EmployeeDependent>();
    public DbSet<EmployeeDocument> EmployeeDocuments => Set<EmployeeDocument>();
    public DbSet<EmployeeBankDetails> EmployeeBankDetails => Set<EmployeeBankDetails>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("hr");
        modelBuilder.Entity<Employee>(entity =>
        {
            entity.ToTable("Employees");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.EmployeeCode).IsUnique();
            entity.HasIndex(x => x.UserId).IsUnique().HasFilter("\"UserId\" IS NOT NULL");
            // Employee login identity is optional but must reference an existing Identity user.
            entity.Property(x => x.UserId).HasMaxLength(450);
            entity.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.ReportingManagerEmployeeId);
            entity.HasOne<Employee>().WithMany().HasForeignKey(x => x.ReportingManagerEmployeeId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(x => x.EmployeeCode).HasMaxLength(30).IsRequired();
            entity.Property(x => x.FullName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Department).HasMaxLength(100);
            entity.Property(x => x.Designation).HasMaxLength(100);
            entity.Property(x => x.EmploymentType).HasMaxLength(30);
            entity.Property(x => x.Email).HasMaxLength(254);
            entity.Property(x => x.Phone).HasMaxLength(30);
        });
        modelBuilder.Entity<EmployeeBankDetails>(entity =>
        {
            entity.ToTable("EmployeeBankDetails");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.EmployeeId).IsUnique();
            entity.Property(x => x.CipherText).HasMaxLength(2048).IsRequired();
            entity.Property(x => x.Nonce).HasMaxLength(64).IsRequired();
            entity.Property(x => x.AuthTag).HasMaxLength(64).IsRequired();
            entity.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<EmployeeDocument>(entity =>
        {
            entity.ToTable("EmployeeDocuments");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.EmployeeId, x.UploadedUtc });
            entity.Property(x => x.DocumentType).HasMaxLength(40).IsRequired();
            entity.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
            entity.Property(x => x.StorageKey).HasMaxLength(80).IsRequired();
            entity.HasIndex(x => x.StorageKey).IsUnique();
            entity.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
            entity.Property(x => x.ScanStatus).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ReviewedByUserId).HasMaxLength(450);
            entity.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.ReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<EmployeeDependent>(entity =>
        {
            entity.ToTable("EmployeeDependents");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.EmployeeId);
            entity.Property(x => x.FullName).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Relationship).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(30);
            entity.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<UserNotification>(entity =>
        {
            entity.ToTable("UserNotifications");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.UserId, x.CreatedUtc });
            entity.Property(x => x.UserId).HasMaxLength(450).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Message).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.Link).HasMaxLength(300);
            entity.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<AuditEvent>(entity =>
        {
            entity.ToTable("AuditEvents");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.OccurredUtc);
            entity.HasIndex(x => x.UserId);
            entity.Property(x => x.UserId).HasMaxLength(450);
            entity.Property(x => x.Action).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Path).HasMaxLength(500).IsRequired();
            entity.Property(x => x.HttpMethod).HasMaxLength(10).IsRequired();
        });
        modelBuilder.Entity<SalaryStructure>(entity =>
        {
            entity.ToTable("SalaryStructures");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.EmployeeId, x.EffectiveFrom });
            entity.Property(x => x.BasicMonthly).HasPrecision(18, 2);
            entity.Property(x => x.HraMonthly).HasPrecision(18, 2);
            entity.Property(x => x.OtherAllowancesMonthly).HasPrecision(18, 2);
            entity.Property(x => x.OtherDeductionsMonthly).HasPrecision(18, 2);
            entity.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<PayrollEntry>(entity =>
        {
            entity.ToTable("PayrollEntries");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.EmployeeId, x.PayrollYear, x.PayrollMonth }).IsUnique();
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ReviewedByUserId).HasMaxLength(450);
            entity.Property(x => x.ManagementApprovedByUserId).HasMaxLength(450);
            foreach (var property in new[] { nameof(PayrollEntry.PayableDays), nameof(PayrollEntry.BasicPay), nameof(PayrollEntry.HraPay), nameof(PayrollEntry.OtherAllowances), nameof(PayrollEntry.OtherDeductions), nameof(PayrollEntry.PfDeduction), nameof(PayrollEntry.EsiDeduction), nameof(PayrollEntry.ProfessionalTax), nameof(PayrollEntry.TdsDeduction), nameof(PayrollEntry.GrossPay), nameof(PayrollEntry.TotalDeductions), nameof(PayrollEntry.NetPay) })
                entity.Property(property).HasPrecision(18, 2);
            entity.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.ReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.ManagementApprovedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<WorkShift>(entity =>
        {
            entity.ToTable("WorkShifts");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Name).IsUnique();
            entity.Property(x => x.Name).HasMaxLength(80).IsRequired();
        });
        modelBuilder.Entity<EmployeeShiftAssignment>(entity =>
        {
            entity.ToTable("EmployeeShiftAssignments");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.EmployeeId, x.EffectiveFrom });
            entity.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<WorkShift>().WithMany().HasForeignKey(x => x.WorkShiftId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<AttendanceRecord>(entity =>
        {
            entity.ToTable("AttendanceRecords");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.EmployeeId, x.AttendanceDate }).IsUnique();
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Source).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Note).HasMaxLength(500);
            entity.Property(x => x.CreatedByUserId).HasMaxLength(450);
            entity.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<LeaveRequest>(entity =>
        {
            entity.ToTable("LeaveRequests");
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.EmployeeId, x.StartDate, x.EndDate });
            entity.Property(x => x.LeaveType).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ReviewerComment).HasMaxLength(1000);
            entity.Property(x => x.ReviewedByUserId).HasMaxLength(450);
            entity.Property(x => x.ManagerReviewerComment).HasMaxLength(1000);
            entity.Property(x => x.ManagerReviewedByUserId).HasMaxLength(450);
            entity.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.ManagerReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Employee>().WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.ReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
