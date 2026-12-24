using FerroDesign.Web.Backoffice;
using FerroDesign.Web.Catalog;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FerroDesign.Web.Data;

/// <summary>
/// Prepares the database and loads the catalog before the site accepts requests. Migrating here is safe
/// only while the site runs as a single container.
/// <para>
/// In development the sample catalog stands in for a missing or unreachable database. Everywhere else the
/// site refuses to start instead, so visitors never see sample products.
/// </para>
/// </summary>
public sealed class DatabaseStartup(
    IServiceScopeFactory scopes,
    CatalogStore catalog,
    DatabaseState database,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<DatabaseStartup> logger) : IHostedService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("ferrodb")))
        {
            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException("No database is configured. Set ConnectionStrings__ferrodb.");
            }

            logger.LogInformation("No database is configured, so the site shows the sample catalog.");
            catalog.Replace(InMemoryCatalog.CreateSample());
            return;
        }

        var limit = environment.IsDevelopment()
            ? TimeSpan.Zero
            : TimeSpan.FromSeconds(configuration.GetValue("Database:StartupTimeoutSeconds", 60));
        try
        {
            await StartupRetry.RunAsync(PrepareAsync, limit, RetryDelay, cancellationToken);
        }
        catch (Exception error) when (StartupRetry.IsDatabaseUnavailable(error))
        {
            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException(
                    $"The database could not be reached within {limit.TotalSeconds:0} seconds. Check that it is running and that ConnectionStrings__ferrodb is correct.", error);
            }

            logger.LogWarning(error, "The database could not be reached, so the site shows the sample catalog. Restart the site once the database is running.");
            catalog.Replace(InMemoryCatalog.CreateSample());
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task PrepareAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SiteDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
        await StartingData.AddCatalogAsync(db, InMemoryCatalog.CreateSample(), cancellationToken);
        await BackofficeUser.EnsureCreatedAsync(
            scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>(),
            scope.ServiceProvider.GetRequiredService<IOptions<BackofficeOptions>>().Value,
            logger);
        catalog.Replace(await CatalogLoader.LoadAsync(db, cancellationToken));
        database.IsReady = true;
    }
}
