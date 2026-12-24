using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace FerroDesign.Web.Localization;

/// <summary>
/// Gives every page a second route under "/en", e.g. "/category/{slug}" and "/en/category/{slug}".
/// The Greek route has no prefix. The backoffice is in Greek only, so its pages are left out.
/// </summary>
public sealed class CultureRouteConvention : IPageRouteModelConvention
{
    public void Apply(PageRouteModel model)
    {
        if (model.ViewEnginePath.StartsWith("/Backoffice/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        foreach (var selector in model.Selectors.ToList())
        {
            var template = selector.AttributeRouteModel?.Template?.TrimStart('~', '/') ?? "";
            model.Selectors.Add(new SelectorModel
            {
                AttributeRouteModel = new AttributeRouteModel
                {
                    Template = AttributeRouteModel.CombineTemplates("{culture:regex(^en$)}", template),
                    // Tried first when building links: used when culture=en is given, skipped otherwise.
                    // Without this, links on English pages come out as "/category/x?culture=en".
                    Order = (selector.AttributeRouteModel?.Order ?? 0) - 1,
                    SuppressLinkGeneration = selector.AttributeRouteModel?.SuppressLinkGeneration ?? false,
                },
            });
        }
    }
}
