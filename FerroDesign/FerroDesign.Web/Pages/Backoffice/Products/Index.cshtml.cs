using FerroDesign.Web.Backoffice;
using FerroDesign.Web.Catalog;
using FerroDesign.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FerroDesign.Web.Pages.Backoffice.Products;

public class IndexModel(SiteDbContext db, CatalogPublisher publisher) : BackofficePageModel
{
    [BindProperty(SupportsGet = true, Name = "category")]
    public int? CategoryId { get; set; }

    [BindProperty(SupportsGet = true, Name = "status")]
    public ProductStatus? Status { get; set; }

    public IReadOnlyList<CategoryChoice> Categories { get; private set; } = [];

    public IReadOnlyList<Row> Products { get; private set; } = [];

    public bool IsFiltered => CategoryId is not null || Status is not null;

    /// <summary>The order belongs to a category, and part of a list cannot be put in order.</summary>
    public bool CanReorder => CategoryId is not null && Status is null;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Categories = await db.Categories.OrderBy(c => c.Position).ThenBy(c => c.Id)
            .Select(c => new CategoryChoice(c.Id, c.Name.El, c.IsVisible)).ToListAsync(cancellationToken);
        var products = await (
                from category in db.Categories
                from product in category.Products
                where (CategoryId == null || category.Id == CategoryId) && (Status == null || product.Status == Status)
                orderby category.Position, category.Id, product.Position, product.Id
                select new
                {
                    product.Id,
                    product.Code,
                    Name = product.Name.El,
                    product.Price,
                    product.Status,
                    Category = category.Name.El,
                    category.IsVisible,
                    Cover = product.Photos.OrderBy(p => p.Position).Select(p => p.Path).FirstOrDefault(),
                })
            .ToListAsync(cancellationToken);
        Products = products
            .Select(p => new Row(p.Id, p.Code, p.Name, p.Price, p.Status, p.Category, !p.IsVisible, p.Cover is null ? null : new Photo(p.Cover)))
            .ToList();
    }

    public async Task<IActionResult> OnPostReorderAsync(int[] ids, CancellationToken cancellationToken)
    {
        var products = await db.Products.Where(p => p.CategoryId == CategoryId)
            .OrderBy(p => p.Position).ThenBy(p => p.Id).ToListAsync(cancellationToken);
        Ordering.Apply(products, ids, p => p.Id, (p, position) => p.Position = position);
        await db.SaveChangesAsync(cancellationToken);
        await publisher.RefreshAsync(CancellationToken.None);
        return new NoContentResult();
    }

    public sealed record CategoryChoice(int Id, string Name, bool IsVisible);

    public sealed record Row(int Id, string Code, string Name, decimal? Price, ProductStatus Status, string Category, bool InHiddenCategory, Photo? Cover);
}
