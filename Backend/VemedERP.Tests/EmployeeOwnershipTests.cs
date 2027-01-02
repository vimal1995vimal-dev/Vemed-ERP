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



    private static void SignInAsHrForEmployeeTests(ControllerBase controller)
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
    public async Task ReportingManagerAssignmentRejectsSelfReference()
    {
        await using var db = CreateDb();
        var employee = new Employee { EmployeeCode = "E200", FullName = "Employee" };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        var controller = new EmployeesController(db);
        SignInAsHrForEmployeeTests(controller);

        var result = await controller.AssignReportingManager(employee.Id,
            new ReportingManagerRequest(employee.Id), CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Null((await db.Employees.SingleAsync()).ReportingManagerEmployeeId);
    }

    [Fact]
    public async Task ReportingManagerAssignmentRejectsHierarchyCycle()
    {
        await using var db = CreateDb();
        var first = new Employee { EmployeeCode = "E201", FullName = "First" };
        var second = new Employee { EmployeeCode = "E202", FullName = "Second" };
        db.Employees.AddRange(first, second);
        await db.SaveChangesAsync();
        var controller = new EmployeesController(db);
        SignInAsHrForEmployeeTests(controller);

        var initial = await controller.AssignReportingManager(first.Id,
            new ReportingManagerRequest(second.Id), CancellationToken.None);
        Assert.IsType<OkObjectResult>(initial);

        var cycle = await controller.AssignReportingManager(second.Id,
            new ReportingManagerRequest(first.Id), CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(cycle);
        Assert.Null((await db.Employees.SingleAsync(x => x.Id == second.Id)).ReportingManagerEmployeeId);
    }

    [Fact]
    public async Task ReportingManagerCanBeCleared()
    {
        await using var db = CreateDb();
        var manager = new Employee { EmployeeCode = "E203", FullName = "Manager" };
        var employee = new Employee { EmployeeCode = "E204", FullName = "Employee" };
        db.Employees.AddRange(manager, employee);
        await db.SaveChangesAsync();
        employee.ReportingManagerEmployeeId = manager.Id;
        await db.SaveChangesAsync();
        var controller = new EmployeesController(db);
        SignInAsHrForEmployeeTests(controller);

        var result = await controller.AssignReportingManager(employee.Id,
            new ReportingManagerRequest(null), CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
        Assert.Null((await db.Employees.SingleAsync(x => x.Id == employee.Id)).ReportingManagerEmployeeId);
    }


    [Fact]
    public async Task MonthlySummaryReportsUnrecordedCalendarDaysSeparatelyFromAbsence()
    {
        await using var db = CreateDb();
        var employee = new Employee { EmployeeCode = "E300", FullName = "Summary Employee" };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        db.AttendanceRecords.Add(new AttendanceRecord
        {
            EmployeeId = employee.Id, AttendanceDate = new DateOnly(2026, 12, 1), Status = "Present"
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
        Assert.Equal(1, itemType.GetProperty("RecordedDays")!.GetValue(item));
        Assert.Equal(0, itemType.GetProperty("Absent")!.GetValue(item));
        Assert.Equal(2, itemType.GetProperty("UnrecordedCalendarDays")!.GetValue(item));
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


    [Fact]
    public async Task ShiftAssignmentRejectsOverlappingEffectiveDateRanges()
    {
        await using var db = CreateDb();
        var employee = new Employee { EmployeeCode = "E400", FullName = "Shift Employee" };
        var firstShift = new WorkShift
        {
            Name = "Morning", StartTime = new TimeOnly(7, 0), EndTime = new TimeOnly(15, 15),
            BreakMinutes = 30, GraceMinutes = 5
        };
        var secondShift = new WorkShift
        {
            Name = "Evening", StartTime = new TimeOnly(15, 0), EndTime = new TimeOnly(23, 15),
            BreakMinutes = 30, GraceMinutes = 5
        };
        db.Employees.Add(employee);
        db.WorkShifts.AddRange(firstShift, secondShift);
        await db.SaveChangesAsync();
        var controller = new ShiftsController(db);
        SignInAsHrForEmployeeTests(controller);

        var first = await controller.Assign(
            new AssignShiftRequest(employee.Id, firstShift.Id, new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 10)),
            CancellationToken.None);
        Assert.IsType<CreatedResult>(first);

        var overlapping = await controller.Assign(
            new AssignShiftRequest(employee.Id, secondShift.Id, new DateOnly(2027, 1, 10), new DateOnly(2027, 1, 20)),
            CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(overlapping);
        Assert.Single(await db.EmployeeShiftAssignments.ToListAsync());
    }

    [Fact]
    public async Task ShiftAssignmentAllowsAdjacentNonOverlappingDateRanges()
    {
        await using var db = CreateDb();
        var employee = new Employee { EmployeeCode = "E401", FullName = "Shift Employee Two" };
        var firstShift = new WorkShift
        {
            Name = "Day", StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(17, 30),
            BreakMinutes = 30, GraceMinutes = 5
        };
        var secondShift = new WorkShift
        {
            Name = "Night", StartTime = new TimeOnly(23, 0), EndTime = new TimeOnly(7, 15),
            BreakMinutes = 30, GraceMinutes = 5
        };
        db.Employees.Add(employee);
        db.WorkShifts.AddRange(firstShift, secondShift);
        await db.SaveChangesAsync();
        var controller = new ShiftsController(db);
        SignInAsHrForEmployeeTests(controller);

        var first = await controller.Assign(
            new AssignShiftRequest(employee.Id, firstShift.Id, new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 10)),
            CancellationToken.None);
        var adjacent = await controller.Assign(
            new AssignShiftRequest(employee.Id, secondShift.Id, new DateOnly(2027, 1, 11), null),
            CancellationToken.None);

        Assert.IsType<CreatedResult>(first);
        Assert.IsType<CreatedResult>(adjacent);
        Assert.Equal(2, await db.EmployeeShiftAssignments.CountAsync());
    }


    [Fact]
    public async Task PayrollGenerationRequiresAttendanceReviewBeforeCreatingDrafts()
    {
        await using var db = CreateDb();
        var employee = new Employee { EmployeeCode = "P500", FullName = "Payroll Guard Employee" };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        var controller = new PayrollController(db);
        SignInAsHr(controller);

        var result = await controller.Generate(2026, 12,
            new GeneratePayrollRequest(
                [new PayrollEmployeeInput(employee.Id, 31, 0, 0, 0, 0)],
                AttendanceReviewed: false),
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(await db.PayrollEntries.ToListAsync());
    }

    [Fact]
    public async Task PayrollAttendanceSummarySeparatesApprovedLeaveAndUnrecordedDays()
    {
        await using var db = CreateDb();
        var employee = new Employee { EmployeeCode = "P501", FullName = "Payroll Summary Employee" };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        db.AttendanceRecords.Add(new AttendanceRecord
        {
            EmployeeId = employee.Id, AttendanceDate = new DateOnly(2026, 12, 1), Status = "Present"
        });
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
        var controller = new PayrollController(db);
        SignInAsHr(controller);

        var result = await controller.AttendanceSummary(2026, 12, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var items = (System.Collections.IEnumerable)ok.Value!.GetType().GetProperty("items")!.GetValue(ok.Value)!;
        var item = Assert.Single(items.Cast<object>());
        var itemType = item.GetType();
        Assert.Equal(2, itemType.GetProperty("ApprovedPLDays")!.GetValue(item));
        Assert.Equal(0, itemType.GetProperty("ApprovedCLDays")!.GetValue(item));
        Assert.Equal(1, itemType.GetProperty("RecordedDays")!.GetValue(item));
        Assert.Equal(30, itemType.GetProperty("MissingDays")!.GetValue(item));
    }


    [Fact]
    public async Task SalaryStructureRejectsInclusiveOverlapAndAllowsAdjacentDates()
    {
        await using var db = CreateDb();
        var employee = new Employee { EmployeeCode = "S500", FullName = "Salary Structure Employee" };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        var controller = new PayrollController(db);
        SignInAsHr(controller);

        var first = await controller.SetSalaryStructure(
            new SalaryStructureRequest(employee.Id, new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 15),
                20000, 10000, 5000, 0), CancellationToken.None);
        var overlapping = await controller.SetSalaryStructure(
            new SalaryStructureRequest(employee.Id, new DateOnly(2027, 1, 15), new DateOnly(2027, 1, 31),
                22000, 11000, 5000, 0), CancellationToken.None);
        var adjacent = await controller.SetSalaryStructure(
            new SalaryStructureRequest(employee.Id, new DateOnly(2027, 1, 16), new DateOnly(2027, 1, 31),
                22000, 11000, 5000, 0), CancellationToken.None);

        Assert.IsType<CreatedResult>(first);
        Assert.IsType<ConflictObjectResult>(overlapping);
        Assert.IsType<CreatedResult>(adjacent);
        Assert.Equal(2, await db.SalaryStructures.CountAsync());
    }

    [Fact]
    public async Task SalaryStructureRejectsFixedDeductionsAboveFixedEarnings()
    {
        await using var db = CreateDb();
        var employee = new Employee { EmployeeCode = "S501", FullName = "Salary Validation Employee" };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        var controller = new PayrollController(db);
        SignInAsHr(controller);

        var result = await controller.SetSalaryStructure(
            new SalaryStructureRequest(employee.Id, new DateOnly(2027, 1, 1), null,
                10000, 2000, 1000, 13001), CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(await db.SalaryStructures.ToListAsync());
    }



    [Fact]
    public async Task PayrollGenerationRejectsPayableDaysBeforeEmployeeJoiningDate()
    {
        await using var db = CreateDb();
        var employee = new Employee
        {
            EmployeeCode = "P600", FullName = "Mid Month Joiner",
            JoiningDate = new DateOnly(2027, 1, 15)
        };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        var controller = new PayrollController(db);
        SignInAsHr(controller);
        var structure = await controller.SetSalaryStructure(
            new SalaryStructureRequest(employee.Id, new DateOnly(2027, 1, 1), null,
                20000, 10000, 5000, 0), CancellationToken.None);
        Assert.IsType<CreatedResult>(structure);

        var result = await controller.Generate(2027, 1,
            new GeneratePayrollRequest(
                [new PayrollEmployeeInput(employee.Id, 18, 0, 0, 0, 0)],
                AttendanceReviewed: true),
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(await db.PayrollEntries.ToListAsync());
    }

    [Fact]
    public async Task PayrollGenerationAllowsPayableDaysWithinEmploymentPeriodAfterJoining()
    {
        await using var db = CreateDb();
        var employee = new Employee
        {
            EmployeeCode = "P601", FullName = "Mid Month Joiner Valid",
            JoiningDate = new DateOnly(2027, 1, 15)
        };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        var controller = new PayrollController(db);
        SignInAsHr(controller);
        var structure = await controller.SetSalaryStructure(
            new SalaryStructureRequest(employee.Id, new DateOnly(2027, 1, 1), null,
                20000, 10000, 5000, 0), CancellationToken.None);
        Assert.IsType<CreatedResult>(structure);

        var result = await controller.Generate(2027, 1,
            new GeneratePayrollRequest(
                [new PayrollEmployeeInput(employee.Id, 17, 0, 0, 0, 0)],
                AttendanceReviewed: true),
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
        var entry = await db.PayrollEntries.SingleAsync();
        Assert.Equal(17, entry.PayableDays);
    }


    [Fact]
    public async Task PayrollGenerationAcceptsSalaryStructureStartingOnMidMonthJoiningDate()
    {
        await using var db = CreateDb();
        var employee = new Employee
        {
            EmployeeCode = "P602", FullName = "Mid Month Structure Joiner",
            JoiningDate = new DateOnly(2027, 1, 15)
        };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        var controller = new PayrollController(db);
        SignInAsHr(controller);
        var structure = await controller.SetSalaryStructure(
            new SalaryStructureRequest(employee.Id, new DateOnly(2027, 1, 15), null,
                20000, 10000, 5000, 0), CancellationToken.None);
        Assert.IsType<CreatedResult>(structure);

        var result = await controller.Generate(2027, 1,
            new GeneratePayrollRequest(
                [new PayrollEmployeeInput(employee.Id, 17, 0, 0, 0, 0)],
                AttendanceReviewed: true),
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
        var entry = await db.PayrollEntries.SingleAsync();
        Assert.Equal(17, entry.PayableDays);
    }

    [Fact]
    public async Task PayrollGenerationRejectsSalaryStructureStartingAfterEmploymentPeriodBegins()
    {
        await using var db = CreateDb();
        var employee = new Employee
        {
            EmployeeCode = "P603", FullName = "Late Salary Structure Joiner",
            JoiningDate = new DateOnly(2027, 1, 15)
        };
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        var controller = new PayrollController(db);
        SignInAsHr(controller);
        var structure = await controller.SetSalaryStructure(
            new SalaryStructureRequest(employee.Id, new DateOnly(2027, 1, 16), null,
                20000, 10000, 5000, 0), CancellationToken.None);
        Assert.IsType<CreatedResult>(structure);

        var result = await controller.Generate(2027, 1,
            new GeneratePayrollRequest(
                [new PayrollEmployeeInput(employee.Id, 16, 0, 0, 0, 0)],
                AttendanceReviewed: true),
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(await db.PayrollEntries.ToListAsync());
    }

    [Fact]
    public async Task AttendanceUpsertRejectsEqualInAndOutTimesForOvernightShift()
    {
        await using var db = CreateDb();
        var employee = new Employee { EmployeeCode = "E102", FullName = "Night Shift Employee Equal Times" };
        var shift = new WorkShift
        {
            Name = "Night E", StartTime = new TimeOnly(19, 0), EndTime = new TimeOnly(7, 0),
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
            new AttendanceUpsertRequest("Present", new TimeOnly(19, 0), new TimeOnly(19, 0), null),
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(await db.AttendanceRecords.ToListAsync());
    }

}
