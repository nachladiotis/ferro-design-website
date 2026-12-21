using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace FerroDesign.Web.Localization;

/// <summary>
/// Replaces the built-in anchor tag helper so that links made with asp-page stay in English
/// on English pages, without adding asp-route-culture to every link.
/// </summary>
[HtmlTargetElement("a", Attributes = "asp-page")]
public sealed class CultureAnchorTagHelper(IHtmlGenerator generator) : AnchorTagHelper(generator)
{
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (Lang.IsEnglish && !RouteValues.ContainsKey("culture"))
        {
            RouteValues["culture"] = Lang.English;
        }

        base.Process(context, output);
    }
}
