using FerroDesign.Web.Backoffice;
using FerroDesign.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FerroDesign.Web.Pages.Backoffice.Materials;

public class IndexModel(SiteDbContext db, CatalogPublisher publisher) : BackofficePageModel
{
    public IReadOnlyList<OptionGroupEntity> Groups { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Groups = await db.OptionGroups.AsNoTracking()
            .Include(g => g.Materials.OrderBy(m => m.Position))
            .OrderBy(g => g.Position).ThenBy(g => g.Id)
            .ToListAsync(cancellationToken);

    public async Task<IActionResult> OnPostReorderAsync(int[] ids, CancellationToken cancellationToken)
    {
        var groups = await db.OptionGroups.OrderBy(g => g.Position).ThenBy(g => g.Id).ToListAsync(cancellationToken);
        Ordering.Apply(groups, ids, g => g.Id, (g, position) => g.Position = position);
        await db.SaveChangesAsync(cancellationToken);
        await publisher.RefreshAsync(CancellationToken.None);
        return new NoContentResult();
    }
}
