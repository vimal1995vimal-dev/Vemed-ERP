using Microsoft.EntityFrameworkCore;

namespace VemedERP.Api.Data;

public sealed class VemedDbContext(DbContextOptions<VemedDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("hr");
    }
}
