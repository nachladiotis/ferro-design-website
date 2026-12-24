using System.Globalization;
using FerroDesign.Web.Localization;

namespace FerroDesign.Web.Catalog;

/// <summary>Catalog text in both languages. Renders in the language of the current request.</summary>
public sealed record Text(string El, string En)
{
    public string Value => Lang.IsEnglish ? En : El;

    /// <summary>Key for form values, taken from the English text. Changes when that text does.</summary>
    public string Key => InMemoryCatalog.Slugify(En);

    public override string ToString() => Value;
}

/// <param name="Cover">The category's own photo or its first product's; null only in the sample catalog.</param>
public sealed record Category(
    string Slug,
    Text Name,
    Text Intro,
    IReadOnlyList<CategoryType> Types,
    Photo? Cover = null);

/// <summary>A type within a category, such as "Dining" in "Tables".</summary>
/// <param name="Key">Value used in filter links. Stays the same when the type is renamed.</param>
public sealed record CategoryType(string Key, Text Name);

/// <param name="Selected">Key of the choice selected by default.</param>
public sealed record OptionGroup(Text Name, IReadOnlyList<OptionChoice> Choices, string Selected)
{
    /// <summary>Name of the group that holds a product's sizes.</summary>
    public static readonly Text SizeName = new("Μέγεθος", "Size");

    public OptionChoice SelectedChoice => Choices.FirstOrDefault(c => c.Name.Key == Selected) ?? Choices[0];
}

/// <param name="Swatch">CSS colour for material swatches; null for text options such as sizes.</param>
public sealed record OptionChoice(Text Name, string? Swatch = null);

public sealed record Specification(Text Label, Text Value);

public sealed record Product
{
    public required string Slug { get; init; }
    public required string Code { get; init; }
    public required Text Name { get; init; }
    public required string CategorySlug { get; init; }

    /// <summary>Key of the type, see <see cref="CategoryType.Key"/>.</summary>
    public required string Subcategory { get; init; }

    /// <summary>Still listed, but visitors can only ask about it.</summary>
    public bool IsSoldOut { get; init; }

    /// <summary>Short size and finish line shown on product cards.</summary>
    public required Text Summary { get; init; }

    public required decimal Price { get; init; }

    /// <summary>Highest price for configurable products; shown as a range on the product page.</summary>
    public decimal? PriceMax { get; init; }

    /// <summary>Configurable products show "from €x" on cards.</summary>
    public bool IsConfigurable => PriceMax is not null;

    public Text? Description { get; init; }
    public IReadOnlyList<Specification> Specifications { get; init; } = [];
    public IReadOnlyList<OptionGroup> Options { get; init; } = [];

    /// <summary>Photos in display order; empty shows text placeholders.</summary>
    public IReadOnlyList<Photo> Photos { get; init; } = [];

    /// <summary>Position in the default ("Popular") order.</summary>
    public int Popularity { get; init; }

    public DateOnly AddedOn { get; init; }

    public string CardPrice => IsConfigurable
        ? (Lang.IsEnglish ? "from " : "από ") + Money.Format(Price)
        : Money.Format(Price);

    public string PagePrice => PriceMax is { } max ? $"{Money.Format(Price)} – {Money.Format(max)}" : Money.Format(Price);
}

/// <summary>A product photo stored as 3:4 portrait JPEG in two sizes, named by the long side: <c>{Path}-600.jpg</c> (450 × 600) and <c>{Path}-1200.jpg</c> (900 × 1200).</summary>
/// <param name="Path">App-relative path without the size suffix, e.g. <c>~/images/products/fd-s051/1</c>.</param>
public sealed record Photo(string Path)
{
    public string Small => Path + "-600.jpg";
    public string Large => Path + "-1200.jpg";
}

public static class Money
{
    /// <summary>"€1,290" in English, "1.290 €" in Greek.</summary>
    public static string Format(decimal amount)
    {
        var number = amount.ToString("N0", CultureInfo.CurrentCulture);
        return Lang.IsEnglish ? "€" + number : number + "\u00A0€";
    }
}
