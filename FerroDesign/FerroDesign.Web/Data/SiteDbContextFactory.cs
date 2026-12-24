using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FerroDesign.Web.Data;

/// <summary>Used only by <c>dotnet ef</c>, so migrations can be created without a running database.</summary>
public sealed class SiteDbContextFactory : IDesignTimeDbContextFactory<SiteDbContext>
{
    public SiteDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<SiteDbContext>().UseNpgsql("Host=localhost;Database=ferrodb").Options);
}
