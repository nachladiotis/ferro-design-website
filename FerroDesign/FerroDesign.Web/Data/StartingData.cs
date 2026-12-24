using FerroDesign.Web.Catalog;
using Microsoft.EntityFrameworkCore;

namespace FerroDesign.Web.Data;

/// <summary>
/// Fills a new database with the catalog the site had before it used one. Products without photos start
/// hidden, because visitors never see unfinished products.
/// </summary>
public static class StartingData
{
    private const string CatalogRecord = "catalog";

    /// <summary>
    /// Copies <paramref name="source"/> into the database the first time it is called, and does nothing
    /// after that, even if products were deleted since. Saved in one transaction: all of it or nothing.
    /// </summary>
    public static async Task AddCatalogAsync(SiteDbContext db, CatalogSnapshot source, CancellationToken cancellationToken)
    {
        if (await db.SeedRecords.AnyAsync(r => r.Name == CatalogRecord, cancellationToken))
        {
            return;
        }

        var groups = SharedOptions(source);
        db.OptionGroups.AddRange(groups);
        db.Categories.AddRange(source.Categories.Select((category, position) => ToEntity(category, position, source, groups)));
        db.SeedRecords.Add(new SeedRecord { Name = CatalogRecord, AppliedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Choices with a swatch are materials, shared by all products; the rest are a product's own sizes.</summary>
    private static bool IsShared(OptionGroup group) => group.Choices.Any(c => c.Swatch is not null);

    private static List<OptionGroupEntity> SharedOptions(CatalogSnapshot source) =>
        source.Products
            .SelectMany(p => p.Options)
            .Where(IsShared)
            .GroupBy(g => g.Name)
            .Select((same, position) =>
            {
                var group = new OptionGroupEntity { Name = same.Key, Position = position };
                group.Materials.AddRange(same
                    .SelectMany(g => g.Choices)
                    .DistinctBy(c => c.Name)
                    .Select((choice, index) => new MaterialEntity { Name = choice.Name, Colour = choice.Swatch ?? "", Position = index }));
                return group;
            })
            .ToList();

    private static CategoryEntity ToEntity(Category category, int position, CatalogSnapshot source, List<OptionGroupEntity> groups)
    {
        var entity = new CategoryEntity
        {
            Slug = category.Slug,
            Name = category.Name,
            Intro = category.Intro,
            IsVisible = true,
            Position = position,
        };
        entity.Types.AddRange(category.Types
            .Select((type, index) => new CategoryTypeEntity { Key = type.Key, Name = type.Name, Position = index }));
        entity.Products.AddRange(source.ProductsIn(category.Slug, subcategory: null, ProductSort.Popular)
            .Select((product, index) => ToEntity(product, index, entity.Types, groups)));
        return entity;
    }

    private static ProductEntity ToEntity(Product product, int position, List<CategoryTypeEntity> types, List<OptionGroupEntity> groups)
    {
        var entity = new ProductEntity
        {
            Slug = product.Slug,
            Code = product.Code,
            Name = product.Name,
            Summary = product.Summary,
            Description = product.Description ?? new Text("", ""),
            Price = product.Price,
            PriceMax = product.PriceMax,
            Type = types.Single(t => t.Key == product.Subcategory),
            Position = position,
            Status = product.Photos.Count > 0 ? ProductStatus.Visible : ProductStatus.Hidden,
            AddedOn = product.Photos.Count > 0 ? product.AddedOn : null,
        };
        entity.Photos.AddRange(product.Photos
            .Select((photo, index) => new ProductPhotoEntity { Path = photo.Path, Position = index }));
        entity.Specifications.AddRange(product.Specifications
            .Select((spec, index) => new SpecificationEntity { Label = spec.Label, Value = spec.Value, Position = index }));
        foreach (var option in product.Options)
        {
            if (IsShared(option))
            {
                var materials = groups.Single(g => g.Name == option.Name).Materials;
                entity.Materials.AddRange(option.Choices.Select(choice => new ProductMaterialEntity
                {
                    Material = materials.Single(m => m.Name == choice.Name),
                    IsSelected = choice == option.SelectedChoice,
                }));
            }
            else
            {
                entity.Sizes.AddRange(option.Choices.Select((choice, index) => new ProductSizeEntity
                {
                    Label = choice.Name.El,
                    Position = index,
                    IsSelected = choice == option.SelectedChoice,
                }));
            }
        }

        return entity;
    }
}
