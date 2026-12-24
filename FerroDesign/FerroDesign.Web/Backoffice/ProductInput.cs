using System.Globalization;
using FerroDesign.Web.Data;

namespace FerroDesign.Web.Backoffice;

/// <summary>The product form as typed. Prices stay text until they are checked, so a typing mistake is shown back.</summary>
public sealed class ProductInput
{
    public string? Code { get; set; }
    public ProductStatus Status { get; set; }
    public int? CategoryId { get; set; }
    public int? CategoryTypeId { get; set; }
    public TextInput Name { get; set; } = new();
    public TextInput Summary { get; set; } = new();
    public TextInput Description { get; set; } = new();
    public string? Price { get; set; }
    public string? PriceMax { get; set; }

    public List<SpecificationInput> Specifications { get; set; } = [];

    /// <summary>The ticked materials.</summary>
    public List<int> MaterialIds { get; set; } = [];

    /// <summary>The preselected material of each option group, by the group's id.</summary>
    public Dictionary<int, int> SelectedMaterialIds { get; set; } = [];

    public List<SizeInput> Sizes { get; set; } = [];

    /// <summary><see cref="SizeInput.Key"/> of the preselected size.</summary>
    public string? SelectedSize { get; set; }

    /// <param name="product">With its specifications, materials and sizes, each in order.</param>
    public static ProductInput From(ProductEntity product) => new()
    {
        Code = product.Code,
        Status = product.Status,
        CategoryId = product.CategoryId,
        CategoryTypeId = product.CategoryTypeId,
        Name = TextInput.From(product.Name),
        Summary = TextInput.From(product.Summary),
        Description = TextInput.From(product.Description),
        Price = product.Price?.ToString("0", CultureInfo.InvariantCulture),
        PriceMax = product.PriceMax?.ToString("0", CultureInfo.InvariantCulture),
        Specifications = product.Specifications
            .Select(s => new SpecificationInput { Label = TextInput.From(s.Label), Value = TextInput.From(s.Value) }).ToList(),
        MaterialIds = product.Materials.Select(m => m.MaterialId).ToList(),
        SelectedMaterialIds = product.Materials.Where(m => m.IsSelected)
            .GroupBy(m => m.Material.OptionGroupId).ToDictionary(g => g.Key, g => g.First().MaterialId),
        Sizes = product.Sizes.Select((s, i) => new SizeInput { Key = $"{i}", Label = s.Label }).ToList(),
        SelectedSize = product.Sizes.FindIndex(s => s.IsSelected) is >= 0 and var selected ? $"{selected}" : null,
    };

    /// <summary>Rows that were added but left empty are not mistakes, so they are dropped.</summary>
    public void DropEmptyRows()
    {
        Specifications.RemoveAll(s => PublishingRules.IsBlank(s.Label.ToText()) && PublishingRules.IsBlank(s.Value.ToText()));
        Sizes.RemoveAll(s => string.IsNullOrWhiteSpace(s.Label));
    }

    public sealed class SpecificationInput
    {
        public TextInput Label { get; set; } = new();
        public TextInput Value { get; set; } = new();
    }

    public sealed class SizeInput
    {
        /// <summary>Tells the rows apart, so the preselected one can be named before it is saved.</summary>
        public string? Key { get; set; }

        public string? Label { get; set; }
    }
}
