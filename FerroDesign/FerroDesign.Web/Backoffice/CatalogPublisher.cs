using FerroDesign.Web.Catalog;
using FerroDesign.Web.Data;

namespace FerroDesign.Web.Backoffice;

/// <summary>Shows saved changes on the site. Call it after every change to the catalog in the database.</summary>
public sealed class CatalogPublisher(IServiceScopeFactory scopes, CatalogStore catalog)
{
    private readonly SemaphoreSlim _oneAtATime = new(1, 1);

    /// <summary>One refresh at a time, so a slow older one never replaces a newer one.</summary>
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        await _oneAtATime.WaitAsync(cancellationToken);
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<SiteDbContext>();
            catalog.Replace(await CatalogLoader.LoadAsync(db, cancellationToken));
        }
        finally
        {
            _oneAtATime.Release();
        }
    }
}
