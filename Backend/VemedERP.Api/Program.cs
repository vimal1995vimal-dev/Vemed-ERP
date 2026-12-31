using Microsoft.EntityFrameworkCore;
using VemedERP.Api.Data;
using VemedERP.Api.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddDbContext<VemedDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("VemedDb");
    if (!string.IsNullOrWhiteSpace(connectionString)) options.UseSqlServer(connectionString);
});
builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
    policy.WithOrigins(builder.Configuration["Frontend:Origin"] ?? "http://localhost:5173").AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
app.UseCors("Frontend");
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }

app.MapGet("/", () => Results.Ok(new { application = "Vemed ERP API", version = "0.1.0", status = "running" }));
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
app.MapGet("/api/employees", async (VemedDbContext db, CancellationToken ct) =>
    Results.Ok(await db.Employees.AsNoTracking().OrderBy(x => x.EmployeeCode).ToListAsync(ct)));
app.MapGet("/api/employees/{id:int}", async (int id, VemedDbContext db, CancellationToken ct) =>
{
    var employee = await db.Employees.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
    return employee is null ? Results.NotFound() : Results.Ok(employee);
});
app.MapPost("/api/employees", async (EmployeeCreateRequest request, VemedDbContext db, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.EmployeeCode) || string.IsNullOrWhiteSpace(request.FullName))
        return Results.ValidationProblem(new Dictionary<string, string[]> {
            ["EmployeeCode"] = string.IsNullOrWhiteSpace(request.EmployeeCode) ? ["Employee code is required."] : [],
            ["FullName"] = string.IsNullOrWhiteSpace(request.FullName) ? ["Full name is required."] : []
        });
    var code = request.EmployeeCode.Trim();
    if (await db.Employees.AnyAsync(x => x.EmployeeCode == code, ct))
        return Results.Conflict(new { message = "Employee code already exists." });
    var employee = new Employee {
        EmployeeCode = code, FullName = request.FullName.Trim(),
        Department = request.Department?.Trim(), Designation = request.Designation?.Trim(),
        Email = request.Email?.Trim(), Phone = request.Phone?.Trim(),
        JoiningDate = request.JoiningDate, IsActive = true, CreatedUtc = DateTime.UtcNow
    };
    db.Employees.Add(employee);
    await db.SaveChangesAsync(ct);
    return Results.Created($"/api/employees/{employee.Id}", employee);
});
app.MapPut("/api/employees/{id:int}", async (int id, EmployeeUpdateRequest request, VemedDbContext db, CancellationToken ct) =>
{
    var employee = await db.Employees.FirstOrDefaultAsync(x => x.Id == id, ct);
    if (employee is null) return Results.NotFound();
    if (string.IsNullOrWhiteSpace(request.FullName))
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["FullName"] = ["Full name is required."] });
    employee.FullName = request.FullName.Trim();
    employee.Department = request.Department?.Trim(); employee.Designation = request.Designation?.Trim();
    employee.Email = request.Email?.Trim(); employee.Phone = request.Phone?.Trim();
    employee.IsActive = request.IsActive;
    await db.SaveChangesAsync(ct);
    return Results.Ok(employee);
});
app.Run();

public sealed record EmployeeCreateRequest(string EmployeeCode, string FullName, string? Department, string? Designation, string? Email, string? Phone, DateOnly? JoiningDate);
public sealed record EmployeeUpdateRequest(string FullName, string? Department, string? Designation, string? Email, string? Phone, bool IsActive);
