using System.Globalization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Localization;

namespace FerroDesign.Web.Localization;

/// <summary>The site's two languages: Greek (default, no URL prefix) and English (under /en).</summary>
public static class Lang
{
    public const string Greek = "el";
    public const string English = "en";

    /// <summary>The route value and URL prefix used for English pages.</summary>
    public const string EnglishPrefix = "/en";

    public static bool IsEnglish => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == English;

    public static string Current => IsEnglish ? English : Greek;

    public static RequestLocalizationOptions CreateOptions()
    {
        var options = new RequestLocalizationOptions()
            .SetDefaultCulture(Greek)
            .AddSupportedCultures(Greek, English)
            .AddSupportedUICultures(Greek, English);

        // Only the URL decides the language, so the site always opens in Greek at "/",
        // whatever language the browser asks for.
        options.RequestCultureProviders.Clear();
        options.RequestCultureProviders.Add(new CustomRequestCultureProvider(context =>
        {
            var culture = context.Request.Path.StartsWithSegments(EnglishPrefix) || IsEnglishPreview(context.Request) ? English : Greek;
            return Task.FromResult<ProviderCultureResult?>(new ProviderCultureResult(culture));
        }));
        return options;
    }

    /// <summary>The backoffice has no address under "/en", so its product preview is the one page that takes "?lang=en".</summary>
    private static bool IsEnglishPreview(HttpRequest request) =>
        request.Path.StartsWithSegments("/backoffice/products", out var rest)
        && rest.Value!.EndsWith("/preview", StringComparison.OrdinalIgnoreCase)
        && request.Query["lang"] == English;

    /// <summary>
    /// Path and query the visitor asked for. On the 404 page this is the original address,
    /// not "/not-found", so the language switch keeps it.
    /// </summary>
    public static (PathString Path, string Query) RequestedAddress(HttpContext context)
    {
        if (context.Features.Get<IStatusCodeReExecuteFeature>() is { } reExecute)
        {
            return (reExecute.OriginalPathBase + reExecute.OriginalPath, reExecute.OriginalQueryString ?? "");
        }

        return (context.Request.Path, context.Request.QueryString.Value ?? "");
    }

    /// <summary>Path of the same page in Greek: removes the "/en" prefix if present.</summary>
    public static string GreekPath(PathString path)
    {
        if (path.StartsWithSegments(EnglishPrefix, out var rest))
        {
            return rest.HasValue && rest.Value != "/" ? rest.Value! : "/";
        }

        return path.HasValue ? path.Value! : "/";
    }

    /// <summary>Path of the same page in English.</summary>
    public static string EnglishPath(PathString path)
    {
        var greek = GreekPath(path);
        return greek == "/" ? EnglishPrefix : EnglishPrefix + greek;
    }
}
