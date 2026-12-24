using FerroDesign.Web.Catalog;

namespace FerroDesign.Web.Data;

// The catalog as stored in the database. Pages never see these: CatalogLoader turns them into the
// records in Catalog/Models.cs. Every Position starts at 0 and decides the display order.

/// <summary>Where a product appears. The numbers are stored in the database.</summary>
public enum ProductStatus
{
    Hidden = 0,
    Visible = 1,
    SoldOut = 2,
}

public sealed class CategoryEntity
{
    public int Id { get; set; }

    /// <summary>Web address. Set when the category is first shown and never changed, so renaming it never breaks a link.</summary>
    public string? Slug { get; set; }

    /// <summary>Off hides the category and all its products.</summary>
    public bool IsVisible { get; set; }

    public required Text Name { get; set; }
    public required Text Intro { get; set; }

    /// <summary>See <see cref="Photo.Path"/>. Without one, the first product's cover is shown.</summary>
    public string? PhotoPath { get; set; }

    public int Position { get; set; }

    public List<CategoryTypeEntity> Types { get; } = [];
    public List<ProductEntity> Products { get; } = [];
}

/// <summary>A type within a category, such as "Dining" in "Tables". Called a subcategory on the public site.</summary>
public sealed class CategoryTypeEntity
{
    public int Id { get; set; }
    public int CategoryId { get; set; }

    /// <summary>Value used in filter links. Fixed, so renaming the type never breaks a link.</summary>
    public required string Key { get; set; }

    public required Text Name { get; set; }
    public int Position { get; set; }
}

public sealed class ProductEntity
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public int? CategoryTypeId { get; set; }
    public CategoryTypeEntity? Type { get; set; }
    public ProductStatus Status { get; set; }

    /// <summary>Web address. Set when the product is first shown and never changed, so renaming it never breaks a link.</summary>
    public string? Slug { get; set; }

    public required string Code { get; set; }
    public required Text Name { get; set; }
    public required Text Summary { get; set; }

    /// <summary>Both texts empty when there is no description.</summary>
    public required Text Description { get; set; }

    /// <summary>Whole euros, like <see cref="PriceMax"/>.</summary>
    public decimal? Price { get; set; }

    public decimal? PriceMax { get; set; }

    /// <summary>Position within the category.</summary>
    public int Position { get; set; }

    /// <summary>The day the product was first shown.</summary>
    public DateOnly? AddedOn { get; set; }

    public List<ProductPhotoEntity> Photos { get; } = [];
    public List<SpecificationEntity> Specifications { get; } = [];
    public List<ProductMaterialEntity> Materials { get; } = [];
    public List<ProductSizeEntity> Sizes { get; } = [];
}

public sealed class ProductPhotoEntity
{
    public int Id { get; set; }
    public int ProductId { get; set; }

    /// <summary>See <see cref="Photo.Path"/>.</summary>
    public required string Path { get; set; }

    public int Position { get; set; }
}

public sealed class SpecificationEntity
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public required Text Label { get; set; }
    public required Text Value { get; set; }
    public int Position { get; set; }
}

/// <summary>A choice shared by many products, such as "Top" or "Base finish".</summary>
public sealed class OptionGroupEntity
{
    public int Id { get; set; }
    public required Text Name { get; set; }
    public int Position { get; set; }

    public List<MaterialEntity> Materials { get; } = [];
}

public sealed class MaterialEntity
{
    public int Id { get; set; }
    public int OptionGroupId { get; set; }
    public OptionGroupEntity Group { get; set; } = null!;
    public required Text Name { get; set; }

    /// <summary>CSS colour of the swatch.</summary>
    public required string Colour { get; set; }

    public int Position { get; set; }
}

/// <summary>A material that a product is offered in.</summary>
public sealed class ProductMaterialEntity
{
    public int ProductId { get; set; }
    public int MaterialId { get; set; }
    public MaterialEntity Material { get; set; } = null!;

    /// <summary>Preselected on the product page; one per option group.</summary>
    public bool IsSelected { get; set; }
}

/// <summary>A size that a product is offered in. Written the same in both languages, e.g. "180 × 90 cm".</summary>
public sealed class ProductSizeEntity
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public required string Label { get; set; }
    public int Position { get; set; }

    /// <summary>Preselected on the product page.</summary>
    public bool IsSelected { get; set; }
}

/// <summary>Remembers that starting data was copied in, so deleting it later does not bring it back.</summary>
public sealed class SeedRecord
{
    public required string Name { get; set; }
    public DateTimeOffset AppliedAt { get; set; }
}
