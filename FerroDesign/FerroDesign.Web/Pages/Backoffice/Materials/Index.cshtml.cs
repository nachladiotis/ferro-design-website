using FerroDesign.Web.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace FerroDesign.Web.Pages.Backoffice.Materials;

public class IndexModel(SiteDbContext db) : PageModel
{
    public IReadOnlyList<OptionGroupEntity> Groups { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Groups = await db.OptionGroups.AsNoTracking()
            .Include(g => g.Materials.OrderBy(m => m.Position))
            .OrderBy(g => g.Position).ThenBy(g => g.Id)
            .ToListAsync(cancellationToken);
}
