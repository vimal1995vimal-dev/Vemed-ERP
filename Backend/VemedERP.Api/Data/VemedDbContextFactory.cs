using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace VemedERP.Api.Data;

public sealed class VemedDbContextFactory : IDesignTimeDbContextFactory<VemedDbContext>
{
    public VemedDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<VemedDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=VemedERP_DesignTime;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        return new VemedDbContext(options);
    }
}
