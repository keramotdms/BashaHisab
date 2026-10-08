using BashaHishab.Infrastructure.Identity;
using BashaHishab.Infrastructure.Persistence.Configurations;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

public sealed class BashaHishabDbContext : IdentityUserContext<ApplicationUser>
{
    public BashaHishabDbContext(DbContextOptions<BashaHishabDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BashaHishabDbContext).Assembly);
        DatabaseSchemaConfiguration.Configure(modelBuilder);
    }
}
