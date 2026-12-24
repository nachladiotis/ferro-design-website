using FerroDesign.Web.Backoffice;
using FerroDesign.Web.Catalog;
using FerroDesign.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FerroDesign.Web.Pages.Backoffice.Products;

public class EditModel(SiteDbContext db, ProductEditor editor, ProductPhotos photos) : BackofficePageModel
{
    /// <summary>Null for a new product.</summary>
    [BindProperty(SupportsGet = true)]
    public int? Id { get; set; }

    [BindProperty]
    public ProductInput Input { get; set; } = new();

    /// <summary>The product as saved, for what the form does not change: its photos and address. Null when new.</summary>
    public ProductEntity? Saved { get; private set; }

    public IReadOnlyList<CategoryEntity> Categories { get; private set; } = [];

    public IReadOnlyList<OptionGroupEntity> Groups { get; private set; } = [];

    /// <param name="category">The category that was being looked at, for a new product.</param>
    public async Task<IActionResult> OnGetAsync(int? category, CancellationToken cancellationToken)
    {
        if (!await LoadAsync(cancellationToken))
        {
            return NotFound();
        }

        Input = Saved is not null
            ? ProductInput.From(Saved)
            : new ProductInput { CategoryId = (Categories.FirstOrDefault(c => c.Id == category) ?? Categories.FirstOrDefault())?.Id };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        // Values of the wrong kind, which only a changed form can send.
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }

        var result = await editor.SaveAsync(Id, Input, cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        if (Accept(result.Problems))
        {
            return Done("Edit", Id is null ? "Αποθηκεύτηκε ως κρυφό. Προσθέστε τώρα φωτογραφίες." : "Αποθηκεύτηκε.", new { id = result.Id });
        }

        // What was typed is in Input; what was tried on the entity must not be shown as saved.
        db.ChangeTracker.Clear();
        return await LoadAsync(cancellationToken) ? Page() : NotFound();
    }

    public async Task<IActionResult> OnPostDeleteAsync(CancellationToken cancellationToken) =>
        Id is { } id && await editor.DeleteAsync(id, cancellationToken) ? Done("Index", "Το προϊόν διαγράφηκε.") : NotFound();

    // The handlers below answer backoffice.js, which leaves the rest of the form as it is.

    public async Task<IActionResult> OnPostAddPhotoAsync(IFormFile? photo, CancellationToken cancellationToken)
    {
        if (Id is not { } id)
        {
            return NotFound();
        }

        if (photo is null)
        {
            return Refused("Δεν στάλθηκε αρχείο.");
        }

        await using var content = photo.OpenReadStream();
        return await photos.AddAsync(id, content, cancellationToken) switch
        {
            null => NotFound(),
            { Photo: { } added } => new JsonResult(new { id = added.Id, src = Url.Content(new Photo(added.Path).Small) }),
            { Error: var error } => Refused(error!),
        };
    }

    public async Task<IActionResult> OnPostRemovePhotoAsync(int photoId, CancellationToken cancellationToken) =>
        (Id is { } id ? await photos.RemoveAsync(id, photoId, cancellationToken) : null) switch
        {
            null => NotFound(),
            "" => new NoContentResult(),
            var error => Refused(error),
        };

    public async Task<IActionResult> OnPostReorderPhotosAsync(int[] ids, CancellationToken cancellationToken)
    {
        if (Id is not { } id)
        {
            return NotFound();
        }

        await photos.ReorderAsync(id, ids, cancellationToken);
        return new NoContentResult();
    }

    private static JsonResult Refused(string error) => new(new { error }) { StatusCode = StatusCodes.Status400BadRequest };

    /// <returns>False when there is no product with this id.</returns>
    private async Task<bool> LoadAsync(CancellationToken cancellationToken)
    {
        Categories = await db.Categories.AsNoTracking().Include(c => c.Types.OrderBy(t => t.Position))
            .OrderBy(c => c.Position).ThenBy(c => c.Id).ToListAsync(cancellationToken);
        Groups = await db.OptionGroups.AsNoTracking().Include(g => g.Materials.OrderBy(m => m.Position))
            .OrderBy(g => g.Position).ThenBy(g => g.Id).ToListAsync(cancellationToken);
        Saved = Id is { } id ? await editor.FindAsync(id, cancellationToken) : null;
        return Id is null || Saved is not null;
    }
}
