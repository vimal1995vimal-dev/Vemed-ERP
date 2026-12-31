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
}
