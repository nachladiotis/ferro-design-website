# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Website for Ferro Design, a workshop making metal and wood furniture. ASP.NET Core Razor Pages on .NET 11, started locally by Aspire 17. No JS/CSS build step.

## Commands

Run from the repository root:

```powershell
dotnet build FerroDesign/FerroDesign.slnx
dotnet run --project FerroDesign/FerroDesign.AppHost  # everything; needs Docker
dotnet run --project FerroDesign/FerroDesign.Web      # site only, http://localhost:5171

dotnet test FerroDesign/FerroDesign.slnx              # needs Docker
dotnet test FerroDesign/FerroDesign.slnx --filter "Category!=Docker"
dotnet test FerroDesign/FerroDesign.slnx --filter "FullyQualifiedName~PageTests"
```

There is no lint configuration.

## Local environment (Aspire)

`FerroDesign.AppHost/AppHost.cs` starts the site, PostgreSQL (database `ferrodb`) with pgAdmin, and Mailpit, and passes their addresses to the site as settings. Open pgAdmin and the Mailpit inbox from the Aspire dashboard. `FerroDesign.ServiceDefaults` adds health checks (`/health`, `/alive`, Development only), logs and tracing.

- Aspire 17 uses `AddDotnetProject(name, csprojPath)`; examples with `AddProject<Projects.X>` or an AppHost SDK are for older versions.
- Database data is kept in the `ferro-postgres-data` volume. Tests start the AppHost with `UseVolumes=false` so they never touch it.
- The site must keep working without a database: pages load, only `/health` fails.
- Tests use `WebApplicationFactory<SharedResource>`, because `Program` exists in both the site and the AppHost.

## Email

`IEmailSender` (`Email/`) sends through MailKit using the `Email` settings. Locally that is Mailpit. It refuses to log in without STARTTLS.

## Production settings

The site will run in a Linux container, so **every setting must work as an environment variable**; don't add settings that need a file edit. Never commit real values. `__` separates nested keys:

| Variable | Value |
|---|---|
| `ConnectionStrings__ferrodb` | `Host=...;Username=...;Password=...;Database=ferrodb` |
| `Email__Host` | `smtp.gmail.com` (`Email__Port` and `Email__UseStartTls` already default to 587 and true) |
| `Email__UserName`, `Email__Password` | Gmail account and its Google app password |
| `Email__From` | sender address |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` behind an HTTPS reverse proxy, otherwise language links come out as `http://` |

- The container listens on port 8080. Checked with the `aspnet:11.0` image; images without ICU (Alpine, chiseled) need checking first, as Greek formatting depends on it.
- Form protection keys are stored in `~/.aspnet/DataProtection-Keys`. Mount a volume there, or forms open during an update fail when submitted.
- There is no Dockerfile yet, and `/health` is off in production.

## Knowledge graph

`graphify-out/` holds a graph of this repository (`graph.html`, `graph.json`, `GRAPH_REPORT.md`) and is committed. Its cache and path files are machine-specific and ignored.

## Bilingual routing

Greek is the default at `/`; English lives under `/en`. **Only the URL decides the language**: browser headers and cookies are deliberately ignored. Several pieces work together:

- `Lang` (`Localization/Lang.cs`) is the single source for the current language, the request culture provider, and converting a path between languages. On the 404 page it returns the originally requested address, so the language switch still works there.
- `CultureRouteConvention` adds an `/en/...` route to every page, so an `@page` directive only needs the Greek (unprefixed) route.
- `CultureAnchorTagHelper` replaces the built-in anchor tag helper (swapped in `_ViewImports.cshtml`) and keeps `asp-page` links in the current language. Use `asp-page` for internal links; a hardcoded `href` always leads to Greek. The helper does not cover C# redirects, which must pass the `culture` route value themselves (see `AboutModel.OnPost`).
- In `Program.cs`, `UseRequestLocalization` must stay before `UseStatusCodePagesWithReExecute` so the 404 page keeps the language.

## Two kinds of translated text

- **UI text**: `@L["English text"]` in views. The English text is the key, and the Greek goes in `Resources/SharedResource.el.resx`. Changing the English wording means changing the resx key too; a missing key silently shows English on Greek pages. Data annotation error messages use the same resource.
- **Catalog text**: `Text(El, En)` records holding both languages, which render in the request's language. `Text.Key` is a slug of the *English* text and is used in URLs and form values, so editing English catalog names changes URLs. Product slugs come from the English name in the same way.

## Catalog

Pages, the layout menu and the 404 page read data only through `ICatalog`. `InMemoryCatalog` is sample data, registered as a singleton, to be replaced by a PostgreSQL implementation. The interface is synchronous, so moving to async database calls will need small page changes. `Featured()` picks products by hardcoded codes.

Product photos live in `wwwroot/images/products/<code>/<n>-600.jpg` and `-1200.jpg` (3:4 portrait, 450 and 900 px wide, metadata stripped); `Add(..., photos: n)` in the seed sets how many. Products without photos fall back to text placeholders.

A product with `PriceMax` set is "configurable" and shows "from €x" on cards and a price range on its page. Format prices with `Money.Format`, which handles both languages.

## Front end

- `wwwroot/css/site.css` is one hand-written, mobile-first stylesheet. Its custom properties are tokens from the Figma design system ("Ferro Design – Website"); use them rather than raw values. Bootstrap was removed on purpose.
- `wwwroot/js/site.js` is plain JavaScript that attaches to `data-*` attributes in the views (`data-menu-open`, `data-tabs`, `data-gallery`, `data-order-email`, `data-autosubmit`).
- Icons are inline SVGs in `Pages/Shared/_Icon.cshtml`, chosen by name: `<partial name="_Icon" model="@("search")" />`.

## Not wired up yet

- The PostgreSQL connection is registered, but nothing uses it except the health check.
- The contact form validates and redirects but does not call `IEmailSender`.
- There is no cart: orders are taken by phone or email. The product page has a call button and an "Order by email" link that fills in the product and chosen options. Phone and email live in `Contact.cs` (placeholders).
- Search and social links are `#` placeholders. Only the seven workshop products (codes FD-S050/S051, FD-C100/C110, FD-LZ/LCB/LS) have real photos and their prices are placeholders; the home hero is a stock photo from Unsplash (credited in `Index.cshtml`); every other product, category and page photo is a text placeholder.
- jQuery validation files exist, but no page includes `_ValidationScriptsPartial`, so validation is server-side only.
