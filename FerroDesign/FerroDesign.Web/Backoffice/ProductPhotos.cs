using FerroDesign.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace FerroDesign.Web.Backoffice;

/// <param name="Photo">The added photo, or null when it was refused.</param>
/// <param name="Error">In Greek, for the administrator.</param>
public sealed record AddPhotoResult(ProductPhotoEntity? Photo, string? Error);

/// <summary>Changes the photos of a saved product. Every change takes effect at once, without the Save button.</summary>
public sealed class ProductPhotos(SiteDbContext db, CatalogPublisher publisher, PhotoStore store)
{
    /// <returns>Null when there is no such product.</returns>
    public async Task<AddPhotoResult?> AddAsync(int productId, Stream content, CancellationToken cancellationToken)
    {
        if (!await db.Products.AnyAsync(p => p.Id == productId, cancellationToken))
        {
            return null;
        }

        var result = await store.SaveAsync(content, cancellationToken);
        if (result.Photo is null)
        {
            return new AddPhotoResult(null, result.Error);
        }

        var photo = new ProductPhotoEntity { ProductId = productId, Path = result.Photo.Path };
        try
        {
            photo.Position = await db.Set<ProductPhotoEntity>().Where(p => p.ProductId == productId)
                .MaxAsync(p => (int?)p.Position, cancellationToken) + 1 ?? 0;
            db.Add(photo);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            store.Delete(photo.Path);
            throw;
        }

        await publisher.RefreshAsync(CancellationToken.None);
        return new AddPhotoResult(photo, null);
    }

    /// <returns>Null when the product has no such photo, an empty text when it was removed, otherwise why it was not.</returns>
    public async Task<string?> RemoveAsync(int productId, int photoId, CancellationToken cancellationToken)
    {
        var product = await db.Products.Include(p => p.Photos).SingleOrDefaultAsync(p => p.Id == productId, cancellationToken);
        if (product?.Photos.Find(p => p.Id == photoId) is not { } photo)
        {
            return null;
        }

        if (product.Photos.Count == 1 && product.Status != ProductStatus.Hidden)
        {
            return "Είναι η μόνη φωτογραφία. Προσθέστε πρώτα άλλη ή κάντε το προϊόν κρυφό και αποθηκεύστε.";
        }

        product.Photos.Remove(photo);
        await db.SaveChangesAsync(cancellationToken);
        store.Delete(photo.Path);
        await publisher.RefreshAsync(CancellationToken.None);
        return "";
    }

    public async Task ReorderAsync(int productId, int[] ids, CancellationToken cancellationToken)
    {
        var photos = await db.Set<ProductPhotoEntity>().Where(p => p.ProductId == productId)
            .OrderBy(p => p.Position).ThenBy(p => p.Id).ToListAsync(cancellationToken);
        Ordering.Apply(photos, ids, p => p.Id, (p, position) => p.Position = position);
        await db.SaveChangesAsync(cancellationToken);
        await publisher.RefreshAsync(CancellationToken.None);
    }
}
