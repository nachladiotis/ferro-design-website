using FerroDesign.Web.Data;

namespace FerroDesign.Web.Backoffice;

/// <summary>
/// Answers backoffice requests with a clear page when there is no database, either since the site started
/// or because it went down while the administrator was working. Public pages do not need it.
/// Also corrects an address typed with capital letters: browsers send the sign-in cookie only to
/// "/backoffice" exactly, so "/Backoffice" would ask for sign-in for ever.
/// </summary>
public sealed class BackofficeAvailability(RequestDelegate next, DatabaseState database, ILogger<BackofficeAvailability> logger)
{
    private const string Page = """
        <!DOCTYPE html>
        <html lang="el">
        <head>
            <meta charset="utf-8" />
            <meta name="viewport" content="width=device-width, initial-scale=1.0" />
            <meta name="robots" content="noindex" />
            <title>Μη διαθέσιμο – Ferro Design</title>
            <link rel="stylesheet" href="/css/site.css" />
            <link rel="stylesheet" href="/css/backoffice.css" />
        </head>
        <body class="bo">
            <main class="bo-narrow">
                <h1>Η βάση δεδομένων δεν είναι διαθέσιμη</h1>
                <p>Περιμένετε λίγο και δοκιμάστε ξανά. Αν μόλις πατήσατε «Αποθήκευση», ελέγξτε αν η αλλαγή έγινε.</p>
                <p><a class="text-link" href="/backoffice">Δοκιμή ξανά</a></p>
            </main>
        </body>
        </html>
        """;

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/backoffice", out var rest))
        {
            await next(context);
            return;
        }

        if (HttpMethods.IsGet(context.Request.Method) &&
            !context.Request.Path.StartsWithSegments("/backoffice", StringComparison.Ordinal))
        {
            context.Response.Redirect(context.Request.PathBase + "/backoffice" + rest.ToUriComponent() + context.Request.QueryString);
            return;
        }

        if (!database.IsReady)
        {
            await WritePageAsync(context);
            return;
        }

        try
        {
            await next(context);
        }
        catch (Exception error) when (StartupRetry.IsDatabaseUnavailable(error) && !context.Response.HasStarted)
        {
            logger.LogError(error, "A backoffice request failed because the database could not be reached.");
            context.Response.Clear();
            await WritePageAsync(context);
        }
    }

    private static Task WritePageAsync(HttpContext context)
    {
        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.Headers.CacheControl = "no-store";
        return context.Response.WriteAsync(Page, context.RequestAborted);
    }
}
