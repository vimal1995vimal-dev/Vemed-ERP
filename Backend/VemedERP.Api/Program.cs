using Microsoft.EntityFrameworkCore;
using VemedERP.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddDbContext<VemedDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("VemedDb");
    if (!string.IsNullOrWhiteSpace(connectionString))
        options.UseSqlServer(connectionString);
});

builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
    policy.WithOrigins(builder.Configuration["Frontend:Origin"] ?? "http://localhost:5173")
          .AllowAnyHeader()
          .AllowAnyMethod()));

var app = builder.Build();
app.UseCors("Frontend");
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/", () => Results.Ok(new
{
    application = "Vemed ERP API",
    version = "0.1.0",
    status = "running"
}));
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
app.MapGet("/api/system/modules", () => Results.Ok(new[]
{
    new { code = "AUTH", name = "Identity and access", status = "foundation" },
    new { code = "EMP", name = "Employee master and self service", status = "integration pending" },
    new { code = "ATT", name = "Attendance and eSSL", status = "integration pending" },
    new { code = "LEAVE", name = "Leave management", status = "integration pending" },
    new { code = "PAY", name = "Payroll and approvals", status = "integration pending" },
    new { code = "REPORT", name = "Dashboards and reports", status = "integration pending" }
}));

app.Run();
