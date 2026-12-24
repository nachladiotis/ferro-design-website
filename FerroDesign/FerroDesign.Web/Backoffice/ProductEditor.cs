using FerroDesign.Web.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FerroDesign.Web.Backoffice;

/// <param name="Problems">What to correct. Nothing was saved unless this is empty.</param>
public sealed record SaveResult(int Id, IReadOnlyList<Problem> Problems);

/// <summary>Saves and deletes products, and shows the result on the site.</summary>
public sealed class ProductEditor(SiteDbContext db, CatalogPublisher publisher, PhotoStore photos)
{
    private const string CodeTaken = "Υπάρχει ήδη προϊόν με αυτόν τον κωδικό.";

    /// <summary>With everything the form shows, in order. Null when there is no such product.</summary>
    public Task<ProductEntity?> FindAsync(int id, CancellationToken cancellationToken) => db.Products
        .AsSplitQuery()
        .Include(p => p.Photos.OrderBy(photo => photo.Position))
        .Include(p => p.Specifications.OrderBy(s => s.Position))
        .Include(p => p.Sizes.OrderBy(s => s.Position))
        .Include(p => p.Materials).ThenInclude(m => m.Material)
        .SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

    /// <param name="id">Null for a new product.</param>
    /// <returns>Null when the product does not exist any more.</returns>
    public async Task<SaveResult?> SaveAsync(int? id, ProductInput input, CancellationToken cancellationToken)
    {
        var product = id is null
            ? new ProductEntity { Code = "", Name = new("", ""), Summary = new("", ""), Description = new("", "") }
            : await FindAsync(id.Value, cancellationToken);
        if (product is null)
        {
            return null;
        }

        input.DropEmptyRows();
        var problems = new List<Problem>();
        await ApplyPlaceAsync(product, input, problems, cancellationToken);
        await ApplyMaterialsAsync(product, input, cancellationToken);
        ApplyTexts(product, input);
        ApplyPrices(product, input, problems);
        product.Status = input.Status;

        await CheckAsync(product, problems, cancellationToken);
        if (problems.Count > 0)
        {
            return new SaveResult(product.Id, problems);
        }

        if (product.Status != ProductStatus.Hidden)
        {
            product.AddedOn ??= DateOnly.FromDateTime(DateTime.UtcNow);
            product.Slug ??= Addresses.Create(product.Name.En, product.Code,
                await db.Products.Where(p => p.Slug != null).Select(p => p.Slug!).ToHashSetAsync(cancellationToken));
        }

        if (id is null)
        {
            db.Products.Add(product);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_Products_Code",
        })
        {
            return new SaveResult(id ?? 0, [new("Code", CodeTaken)]);
        }

        await publisher.RefreshAsync(CancellationToken.None);
        return new SaveResult(product.Id, []);
    }

    /// <summary>Also deletes the product's uploaded photos.</summary>
    /// <returns>False when the product does not exist any more.</returns>
    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var product = await db.Products.Include(p => p.Photos).SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
        {
            return false;
        }

        var paths = product.Photos.Select(p => p.Path).ToList();
        db.Products.Remove(product);
        await db.SaveChangesAsync(cancellationToken);
        paths.ForEach(photos.Delete);
        await publisher.RefreshAsync(CancellationToken.None);
        return true;
    }

    /// <summary>Category, type and position. A product that changes category goes last in the new one.</summary>
    private async Task ApplyPlaceAsync(ProductEntity product, ProductInput input, List<Problem> problems, CancellationToken cancellationToken)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == input.CategoryId, cancellationToken))
        {
            problems.Add(new("CategoryId", "Διαλέξτε κατηγορία."));
            return;
        }

        if (input.CategoryTypeId is not null
            && !await db.CategoryTypes.AnyAsync(t => t.Id == input.CategoryTypeId && t.CategoryId == input.CategoryId, cancellationToken))
        {
            problems.Add(new("CategoryTypeId", "Διαλέξτε έναν τύπο αυτής της κατηγορίας."));
        }

        if (product.CategoryId != input.CategoryId)
        {
            product.CategoryId = input.CategoryId!.Value;
            product.Position = await db.Products.Where(p => p.CategoryId == input.CategoryId).MaxAsync(p => (int?)p.Position, cancellationToken) + 1 ?? 0;
        }

        product.CategoryTypeId = input.CategoryTypeId;
    }

    private async Task ApplyMaterialsAsync(ProductEntity product, ProductInput input, CancellationToken cancellationToken)
    {
        var offered = await db.Materials.Where(m => input.MaterialIds.Contains(m.Id))
            .OrderBy(m => m.Position).ThenBy(m => m.Id).ToListAsync(cancellationToken);
        product.Materials.RemoveAll(link => !offered.Exists(m => m.Id == link.MaterialId));
        foreach (var group in offered.GroupBy(m => m.OptionGroupId))
        {
            var chosen = input.SelectedMaterialIds.GetValueOrDefault(group.Key);
            var selected = group.FirstOrDefault(m => m.Id == chosen) ?? group.First();
            foreach (var material in group)
            {
                var link = product.Materials.Find(l => l.MaterialId == material.Id);
                if (link is null)
                {
                    link = new ProductMaterialEntity { MaterialId = material.Id };
                    product.Materials.Add(link);
                }

                link.IsSelected = material == selected;
            }
        }
    }

    private static void ApplyTexts(ProductEntity product, ProductInput input)
    {
        // Always in capitals, so that "fd-s051" and "FD-S051" are the same code for the database too.
        product.Code = FormRules.Clean(input.Code).ToUpperInvariant();
        product.Name = input.Name.ToText();
        product.Summary = input.Summary.ToText();
        product.Description = input.Description.ToText();

        product.Specifications.Clear();
        product.Specifications.AddRange(input.Specifications
            .Select((s, i) => new SpecificationEntity { Label = s.Label.ToText(), Value = s.Value.ToText(), Position = i }));

        var selected = Math.Max(input.Sizes.FindIndex(s => s.Key == input.SelectedSize), 0);
        product.Sizes.Clear();
        product.Sizes.AddRange(input.Sizes
            .Select((s, i) => new ProductSizeEntity { Label = FormRules.Clean(s.Label), Position = i, IsSelected = i == selected }));
    }

    private static void ApplyPrices(ProductEntity product, ProductInput input, List<Problem> problems)
    {
        const string NotAPrice = "Γράψτε την τιμή σε ακέραια ευρώ, για παράδειγμα 1250.";
        if (!FormRules.TryReadPrice(input.Price, out var price)) problems.Add(new("Price", NotAPrice));
        if (!FormRules.TryReadPrice(input.PriceMax, out var priceMax)) problems.Add(new("PriceMax", NotAPrice));
        product.Price = price;
        product.PriceMax = priceMax;
    }

    private async Task CheckAsync(ProductEntity product, List<Problem> problems, CancellationToken cancellationToken)
    {
        if (product.Code == "")
        {
            problems.Add(new("Code", "Συμπληρώστε τον κωδικό."));
        }
        else if (await db.Products.AnyAsync(p => p.Code == product.Code && p.Id != product.Id, cancellationToken))
        {
            problems.Add(new("Code", CodeTaken));
        }

        if (product.Status != ProductStatus.Hidden)
        {
            problems.AddRange(PublishingRules.Check(product));
        }
        else if (product.Name.El == "")
        {
            problems.Add(new("Name.El", PublishingRules.Greek));
        }

        FormRules.CheckLength(problems, "Code", product.Code, FormRules.CodeLength);
        FormRules.CheckLength(problems, "Name", product.Name, FormRules.NameLength);
        FormRules.CheckLength(problems, "Summary", product.Summary, FormRules.SummaryLength);
        FormRules.CheckLength(problems, "Description", product.Description, FormRules.LongTextLength);
        for (var i = 0; i < product.Specifications.Count; i++)
        {
            FormRules.CheckLength(problems, $"Specifications[{i}].Label", product.Specifications[i].Label, FormRules.SpecificationLength);
            FormRules.CheckLength(problems, $"Specifications[{i}].Value", product.Specifications[i].Value, FormRules.SpecificationLength);
        }

        for (var i = 0; i < product.Sizes.Count; i++)
        {
            FormRules.CheckLength(problems, $"Sizes[{i}].Label", product.Sizes[i].Label, FormRules.NameLength);
        }
    }
}
