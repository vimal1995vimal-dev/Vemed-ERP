using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using VemedERP.Api.Security;
using VemedERP.Api.Controllers;
using VemedERP.Api.Data;
using VemedERP.Api.Models;
using Xunit;

namespace VemedERP.Tests;

public sealed class EmployeeOwnershipTests
{
    private static VemedDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<VemedDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static void SignIn(ControllerBase controller, string userId)
    {
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, userId), new Claim(ClaimTypes.Role, "Employee")],
            "Test");
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
    }

    [Fact]
    public async Task EmployeeProfileReturnsOnlyLinkedEmployee()
    {
        await using var db = CreateDb();
        db.Employees.AddRange(
            new Employee { EmployeeCode = "E001", FullName = "Employee One", UserId = "user-1" },
            new Employee { EmployeeCode = "E002", FullName = "Employee Two", UserId = "user-2" });
        await db.SaveChangesAsync();

        var controller = new EmployeeSelfServiceController(db);
        SignIn(controller, "user-1");

        var result = await controller.GetProfile(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var profile = Assert.IsType<EmployeeProfileResponse>(ok.Value);
        Assert.Equal("E001", profile.EmployeeCode);
        Assert.Equal("Employee One", profile.FullName);
    }

    [Fact]
    public async Task EmployeeAttendanceDoesNotReturnOtherEmployeesRecords()
    {
        await using var db = CreateDb();
        var first = new Employee { EmployeeCode = "E001", FullName = "Employee One", UserId = "user-1" };
        var second = new Employee { EmployeeCode = "E002", FullName = "Employee Two", UserId = "user-2" };
        db.Employees.AddRange(first, second);
        await db.SaveChangesAsync();
        var day = new DateOnly(2026, 12, 31);
        db.AttendanceRecords.AddRange(
            new AttendanceRecord { EmployeeId = first.Id, AttendanceDate = day, Status = "Present" },
            new AttendanceRecord { EmployeeId = second.Id, AttendanceDate = day, Status = "Absent" });
        await db.SaveChangesAsync();

        var controller = new AttendanceController(db);
        SignIn(controller, "user-1");

        var result = await controller.Mine(day, day, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var records = Assert.IsAssignableFrom<IEnumerable<AttendanceItemResponse>>(ok.Value);
        var record = Assert.Single(records);
        Assert.Equal("E001", record.EmployeeCode);
        Assert.Equal("Present", record.Status);
    }

    [Fact]
    public void BankDataEncryptionRoundTripsAndDetectsTampering()
    {
        var key = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["BankData:EncryptionKey"] = key })
            .Build();
        var protector = new BankDataProtector(configuration);
        const string plain = "123456789012|ABCD0123456";
        var encrypted = protector.Protect(plain);
        Assert.NotEqual(plain, encrypted.CipherText);
        Assert.Equal(plain, protector.Unprotect(encrypted.CipherText, encrypted.Nonce, encrypted.AuthTag));
        var tampered = Convert.FromBase64String(encrypted.CipherText);
        tampered[0] ^= 0x01;
        Assert.Throws<System.Security.Cryptography.AuthenticationTagMismatchException>(() =>
            protector.Unprotect(Convert.ToBase64String(tampered), encrypted.Nonce, encrypted.AuthTag));
    }

    private static void SignInAsHr(ControllerBase controller)
    {
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "hr-user"), new Claim(ClaimTypes.Role, "HR")],
            "Test");
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
        };
    }

    [Fact]
    public async Task AttendanceUpsertAllowsNextDayOutTimeForAssignedOvernightShift()
    {
        await using var db = CreateDb();
        var employee = new Employee { EmployeeCode = "E100", FullName = "Night Shift Employee" };
        var shift = new WorkShift
        {
            Name = "Night C", StartTime = new TimeOnly(23, 0), EndTime = new TimeOnly(7, 15),
            BreakMinutes = 30, GraceMinutes = 5
        };
        db.Employees.Add(employee);
        db.WorkShifts.Add(shift);
        await db.SaveChangesAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        db.EmployeeShiftAssignments.Add(new EmployeeShiftAssignment
        {
            EmployeeId = employee.Id, WorkShiftId = shift.Id, EffectiveFrom = today
        });
        await db.SaveChangesAsync();

        var controller = new AttendanceController(db);
        SignInAsHr(controller);
        var result = await controller.Upsert(employee.Id, today,
            new AttendanceUpsertRequest("Present", new TimeOnly(23, 0), new TimeOnly(7, 15), null),
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
        var saved = await db.AttendanceRecords.SingleAsync();
        Assert.Equal(new TimeOnly(23, 0), saved.InTime);
        Assert.Equal(new TimeOnly(7, 15), saved.OutTime);
    }

    [Fact]
    public async Task AttendanceUpsertRejectsNextDayOutTimeWithoutOvernightShift()
    {
        await using var db = CreateDb();
        var employee = new Employee { EmployeeCode = "E101", FullName = "Day Shift Employee" };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();

        var controller = new AttendanceController(db);
        SignInAsHr(controller);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var result = await controller.Upsert(employee.Id, today,
            new AttendanceUpsertRequest("Present", new TimeOnly(9, 0), new TimeOnly(7, 0), null),
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(await db.AttendanceRecords.ToListAsync());
    }


    [Fact]
    public async Task MonthlySummaryIncludesOnlyApprovedLeaveCalendarDaysClippedToPeriod()
    {
        await using var db = CreateDb();
        var employee = new Employee { EmployeeCode = "E301", FullName = "Leave Summary Employee" };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        db.LeaveRequests.AddRange(
            new LeaveRequest
            {
                EmployeeId = employee.Id, LeaveType = "PL", StartDate = new DateOnly(2026, 11, 30),
                EndDate = new DateOnly(2026, 12, 2), Reason = "Approved leave", Status = "Approved"
            },
            new LeaveRequest
            {
                EmployeeId = employee.Id, LeaveType = "CL", StartDate = new DateOnly(2026, 12, 3),
                EndDate = new DateOnly(2026, 12, 3), Reason = "Pending leave", Status = "PendingHR"
            });
        await db.SaveChangesAsync();

        var controller = new AttendanceController(db);
        SignInAsHr(controller);
        var result = await controller.MonthlySummary(
            new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 3), null, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var items = (System.Collections.IEnumerable)ok.Value!.GetType().GetProperty("items")!.GetValue(ok.Value)!;
        var item = Assert.Single(items.Cast<object>());
        var itemType = item.GetType();
        Assert.Equal(2, itemType.GetProperty("ApprovedPLCalendarDays")!.GetValue(item));
        Assert.Equal(0, itemType.GetProperty("ApprovedCLCalendarDays")!.GetValue(item));
    }

}
