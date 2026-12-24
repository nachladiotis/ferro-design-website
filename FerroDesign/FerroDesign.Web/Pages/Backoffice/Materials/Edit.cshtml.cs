using FerroDesign.Web.Backoffice;
using FerroDesign.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FerroDesign.Web.Pages.Backoffice.Materials;

/// <summary>One option group, such as "Top", with the materials that products can be offered in.</summary>
public class EditModel(SiteDbContext db, CatalogPublisher publisher) : BackofficePageModel
{
    /// <summary>Null for a new group.</summary>
    [BindProperty(SupportsGet = true)]
    public int? Id { get; set; }

    [BindProperty]
    public TextInput Name { get; set; } = new();

    [BindProperty]
    public List<MaterialInput> Materials { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await FindAsync(cancellationToken) is not { } group)
        {
            return NotFound();
        }

        Show(group);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (await FindAsync(cancellationToken) is not { } group)
        {
            return NotFound();
        }

        if (!Accept(Check()))
        {
            return Page();
        }

        var removed = group.Materials.Where(m => !Materials.Exists(input => input.Id == m.Id)).ToList();
        if (await FindUseAsync(removed, cancellationToken) is { } use)
        {
            // Back in the form, so the rest can be saved without starting over.
            Materials.Add(MaterialInput.From(use.Material));
            Accept([new("", $"Το υλικό «{use.Material.Name.El}» δεν διαγράφεται, γιατί το έχει το προϊόν {use.Product}. Αφαιρέστε το πρώτα από εκεί.")]);
            return Page();
        }

        group.Name = Name.ToText();
        db.Materials.RemoveRange(removed);
        for (var i = 0; i < Materials.Count; i++)
        {
            var input = Materials[i];
            var material = group.Materials.Find(m => input.Id != 0 && m.Id == input.Id);
            if (material is null)
            {
                material = new MaterialEntity { Name = input.Name.ToText(), Colour = input.Colour! };
                group.Materials.Add(material);
            }

            material.Name = input.Name.ToText();
            material.Colour = input.Colour!;
            material.Position = i;
        }

        if (group.Id == 0)
        {
            group.Position = await db.OptionGroups.MaxAsync(g => (int?)g.Position, cancellationToken) + 1 ?? 0;
            db.OptionGroups.Add(group);
        }

        await db.SaveChangesAsync(cancellationToken);
        await publisher.RefreshAsync(CancellationToken.None);
        return Done("Index", "Αποθηκεύτηκε.");
    }

    public async Task<IActionResult> OnPostDeleteAsync(CancellationToken cancellationToken)
    {
        if (Id is null || await FindAsync(cancellationToken) is not { } group)
        {
            return NotFound();
        }

        if (await FindUseAsync(group.Materials, cancellationToken) is { } use)
        {
            Accept([new("", $"Η ομάδα δεν διαγράφεται, γιατί το υλικό «{use.Material.Name.El}» το έχει το προϊόν {use.Product}. Αφαιρέστε το πρώτα από εκεί.")]);
            Show(group);
            return Page();
        }

        db.OptionGroups.Remove(group);
        await db.SaveChangesAsync(cancellationToken);
        await publisher.RefreshAsync(CancellationToken.None);
        return Done("Index", "Η ομάδα διαγράφηκε.");
    }

    /// <summary>A new, unsaved group when the address has no id; null when the id does not exist.</summary>
    private async Task<OptionGroupEntity?> FindAsync(CancellationToken cancellationToken) => Id is null
        ? new OptionGroupEntity { Name = new("", "") }
        : await db.OptionGroups.Include(g => g.Materials.OrderBy(m => m.Position)).SingleOrDefaultAsync(g => g.Id == Id, cancellationToken);

    private void Show(OptionGroupEntity group)
    {
        Name = TextInput.From(group.Name);
        Materials = group.Materials.Select(MaterialInput.From).ToList();
    }

    private List<Problem> Check()
    {
        var problems = new List<Problem>();
        PublishingRules.CheckBoth(problems, nameof(Name), Name.ToText());
        FormRules.CheckLength(problems, nameof(Name), Name.ToText(), FormRules.NameLength);
        for (var i = 0; i < Materials.Count; i++)
        {
            var field = $"{nameof(Materials)}[{i}]";
            PublishingRules.CheckBoth(problems, field + ".Name", Materials[i].Name.ToText());
            FormRules.CheckLength(problems, field + ".Name", Materials[i].Name.ToText(), FormRules.NameLength);
            if (!FormRules.IsColour(Materials[i].Colour))
            {
                problems.Add(new(field + ".Colour", "Διαλέξτε χρώμα."));
            }
        }

        return problems;
    }

    /// <summary>The first of these materials that a product offers, with that product.</summary>
    private async Task<(MaterialEntity Material, string Product)?> FindUseAsync(IReadOnlyCollection<MaterialEntity> materials, CancellationToken cancellationToken)
    {
        var ids = materials.Select(m => m.Id).ToList();
        var use = await db.Products
            .SelectMany(p => p.Materials, (product, link) => new { link.MaterialId, product.Code, Name = product.Name.El })
            .Where(u => ids.Contains(u.MaterialId))
            .OrderBy(u => u.Code)
            .FirstOrDefaultAsync(cancellationToken);
        return use is null ? null : (materials.Single(m => m.Id == use.MaterialId), $"«{use.Name}» ({use.Code})");
    }

    public sealed class MaterialInput
    {
        /// <summary>0 for a material that is not saved yet.</summary>
        public int Id { get; set; }

        public TextInput Name { get; set; } = new();
        public string? Colour { get; set; }

        public static MaterialInput From(MaterialEntity material) =>
            new() { Id = material.Id, Name = TextInput.From(material.Name), Colour = material.Colour };
    }
}
