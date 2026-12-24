using FerroDesign.Web.Backoffice;
using FerroDesign.Web.Catalog;
using FerroDesign.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FerroDesign.Web.Pages.Backoffice.Categories;

public class IndexModel(SiteDbContext db, CatalogPublisher publisher) : BackofficePageModel
{
    public IReadOnlyList<Row> Categories { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var categories = await db.Categories.AsNoTracking()
            .OrderBy(c => c.Position).ThenBy(c => c.Id)
            .Select(c => new
            {
                c.Id,
                Name = c.Name.El,
                c.IsVisible,
                c.PhotoPath,
                Products = c.Products.Count,
                Shown = c.Products.Count(p => p.Status != ProductStatus.Hidden),
                FirstCover = c.Products.Where(p => p.Status != ProductStatus.Hidden).OrderBy(p => p.Position)
                    .SelectMany(p => p.Photos.OrderBy(photo => photo.Position).Take(1)).Select(photo => photo.Path).FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);
        Categories = categories
            .Select(c => new Row(c.Id, c.Name, c.IsVisible, c.Products, c.Shown, (c.PhotoPath ?? c.FirstCover) is { } path ? new Photo(path) : null))
            .ToList();
    }

    public async Task<IActionResult> OnPostReorderAsync(int[] ids, CancellationToken cancellationToken)
    {
        var categories = await db.Categories.OrderBy(c => c.Position).ThenBy(c => c.Id).ToListAsync(cancellationToken);
        Ordering.Apply(categories, ids, c => c.Id, (c, position) => c.Position = position);
        await db.SaveChangesAsync(cancellationToken);
        await publisher.RefreshAsync(CancellationToken.None);
        return new NoContentResult();
    }

    public sealed record Row(int Id, string Name, bool IsVisible, int Products, int ShownProducts, Photo? Cover);
}
