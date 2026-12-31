using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace VemedERP.Api.Data;

// EF design-time tooling always targets the PostgreSQL provider.
public sealed class VemedDbContextFactory : IDesignTimeDbContextFactory<VemedDbContext>
{
    public VemedDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__VemedDb")
            ?? "Host=localhost;Port=5432;Database=vemed_erp_design;Username=postgres;Password=design_time_only";
        var options = new DbContextOptionsBuilder<VemedDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new VemedDbContext(options);
    }
}