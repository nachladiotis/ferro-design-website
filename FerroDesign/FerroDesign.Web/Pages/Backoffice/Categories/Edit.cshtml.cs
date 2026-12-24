using FerroDesign.Web.Backoffice;
using FerroDesign.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FerroDesign.Web.Pages.Backoffice.Categories;

public class EditModel(SiteDbContext db, CatalogPublisher publisher, PhotoStore photos) : BackofficePageModel
{
    /// <summary>Null for a new category.</summary>
    [BindProperty(SupportsGet = true)]
    public int? Id { get; set; }

    [BindProperty]
    public TextInput Name { get; set; } = new();

    [BindProperty]
    public TextInput Intro { get; set; } = new();

    [BindProperty]
    public bool IsVisible { get; set; }

    [BindProperty]
    public List<TypeInput> Types { get; set; } = [];

    [BindProperty]
    public IFormFile? Upload { get; set; }

    [BindProperty]
    public bool RemovePhoto { get; set; }

    /// <summary>The saved photo, for display.</summary>
    public string? PhotoPath { get; private set; }

    /// <summary>The fixed address, once there is one.</summary>
    public string? Slug { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await FindAsync(cancellationToken) is not { } category)
        {
            return NotFound();
        }

        Show(category);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (await FindAsync(cancellationToken) is not { } category)
        {
            return NotFound();
        }

        PhotoPath = category.PhotoPath;
        Slug = category.Slug;
        category.Name = Name.ToText();
        category.Intro = Intro.ToText();
        category.IsVisible = IsVisible;
        if (!Accept(Check(category)))
        {
            return Page();
        }

        var removed = category.Types.Where(t => !Types.Exists(input => input.Id == t.Id)).ToList();
        if (await FindUseAsync(removed, cancellationToken) is { } use)
        {
            // Back in the form, so the rest can be saved without starting over.
            Types.Add(TypeInput.From(use.Type));
            Accept([new("", $"Ο τύπος «{use.Type.Name.El}» δεν αφαιρείται, γιατί τον έχει το προϊόν {use.Product}. Αλλάξτε πρώτα τον τύπο του.")]);
            return Page();
        }

        ApplyTypes(category, removed);
        if (category.Id == 0)
        {
            category.Position = await db.Categories.MaxAsync(c => (int?)c.Position, cancellationToken) + 1 ?? 0;
            db.Categories.Add(category);
        }

        if (category.IsVisible && category.Slug is null)
        {
            var taken = await db.Categories.Where(c => c.Slug != null).Select(c => c.Slug!).ToHashSetAsync(cancellationToken);
            category.Slug = Addresses.Create(category.Name.En, "category", taken);
        }

        // Last, so that a photo is only kept when everything else is right.
        if (Upload is not null)
        {
            await using var content = Upload.OpenReadStream();
            var result = await photos.SaveAsync(content, cancellationToken);
            if (result.Photo is null)
            {
                Accept([new(nameof(Upload), result.Error!)]);
                return Page();
            }

            category.PhotoPath = result.Photo.Path;
        }
        else if (RemovePhoto)
        {
            category.PhotoPath = null;
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch when (Upload is not null)
        {
            photos.Delete(category.PhotoPath!);
            throw;
        }

        if (PhotoPath is not null && PhotoPath != category.PhotoPath)
        {
            photos.Delete(PhotoPath);
        }

        await publisher.RefreshAsync(CancellationToken.None);
        return Done("Index", "Αποθηκεύτηκε.");
    }

    public async Task<IActionResult> OnPostDeleteAsync(CancellationToken cancellationToken)
    {
        if (Id is null || await FindAsync(cancellationToken) is not { } category)
        {
            return NotFound();
        }

        var products = await db.Products.CountAsync(p => p.CategoryId == category.Id, cancellationToken);
        if (products > 0)
        {
            Accept([new("", $"Η κατηγορία δεν διαγράφεται, γιατί έχει {GreekText.Products(products)}. Μετακινήστε τα ή διαγράψτε τα πρώτα, ή απλώς κρύψτε την κατηγορία.")]);
            Show(category);
            return Page();
        }

        db.Categories.Remove(category);
        await db.SaveChangesAsync(cancellationToken);
        if (category.PhotoPath is not null)
        {
            photos.Delete(category.PhotoPath);
        }

        await publisher.RefreshAsync(CancellationToken.None);
        return Done("Index", "Η κατηγορία διαγράφηκε.");
    }

    /// <summary>A new, unsaved category when the address has no id; null when the id does not exist.</summary>
    private async Task<CategoryEntity?> FindAsync(CancellationToken cancellationToken) => Id is null
        ? new CategoryEntity { Name = new("", ""), Intro = new("", ""), IsVisible = true }
        : await db.Categories.Include(c => c.Types.OrderBy(t => t.Position)).SingleOrDefaultAsync(c => c.Id == Id, cancellationToken);

    private void Show(CategoryEntity category)
    {
        Name = TextInput.From(category.Name);
        Intro = TextInput.From(category.Intro);
        IsVisible = category.IsVisible;
        Types = category.Types.Select(TypeInput.From).ToList();
        PhotoPath = category.PhotoPath;
        Slug = category.Slug;
    }

    /// <summary>A hidden category may have gaps; one that is shown may not. Types are always complete.</summary>
    private List<Problem> Check(CategoryEntity category)
    {
        var problems = new List<Problem>();
        if (category.IsVisible)
        {
            problems.AddRange(PublishingRules.Check(category));
        }
        else if (category.Name.El == "")
        {
            problems.Add(new("Name.El", PublishingRules.Greek));
        }

        FormRules.CheckLength(problems, nameof(Name), category.Name, FormRules.NameLength);
        FormRules.CheckLength(problems, nameof(Intro), category.Intro, FormRules.LongTextLength);
        for (var i = 0; i < Types.Count; i++)
        {
            var field = $"{nameof(Types)}[{i}].Name";
            PublishingRules.CheckBoth(problems, field, Types[i].Name.ToText());
            FormRules.CheckLength(problems, field, Types[i].Name.ToText(), FormRules.NameLength);
        }

        return problems;
    }

    private void ApplyTypes(CategoryEntity category, List<CategoryTypeEntity> removed)
    {
        // Keys of the removed types count as taken too, so an old link never leads to a different type.
        var keys = category.Types.Select(t => t.Key).ToHashSet();
        db.CategoryTypes.RemoveRange(removed);
        for (var i = 0; i < Types.Count; i++)
        {
            var name = Types[i].Name.ToText();
            var type = category.Types.Find(t => Types[i].Id != 0 && t.Id == Types[i].Id);
            if (type is null)
            {
                type = new CategoryTypeEntity { Name = name, Key = Addresses.Create(name.En, "type", keys) };
                keys.Add(type.Key);
                category.Types.Add(type);
            }

            type.Name = name;
            type.Position = i;
        }
    }

    /// <summary>The first of these types that a product has, with that product.</summary>
    private async Task<(CategoryTypeEntity Type, string Product)?> FindUseAsync(IReadOnlyCollection<CategoryTypeEntity> types, CancellationToken cancellationToken)
    {
        var ids = types.Select(t => t.Id).ToList();
        var use = await db.Products
            .Where(p => p.CategoryTypeId != null && ids.Contains(p.CategoryTypeId.Value))
            .OrderBy(p => p.Code)
            .Select(p => new { p.CategoryTypeId, p.Code, Name = p.Name.El })
            .FirstOrDefaultAsync(cancellationToken);
        return use is null ? null : (types.Single(t => t.Id == use.CategoryTypeId), $"«{use.Name}» ({use.Code})");
    }

    public sealed class TypeInput
    {
        /// <summary>0 for a type that is not saved yet.</summary>
        public int Id { get; set; }

        public TextInput Name { get; set; } = new();

        public static TypeInput From(CategoryTypeEntity type) => new() { Id = type.Id, Name = TextInput.From(type.Name) };
    }
}
