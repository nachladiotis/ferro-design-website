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

Database changes: edit `Data/Entities.cs` or `Data/SiteDbContext.cs`, then add a migration and read it before committing. Never edit a migration that has been applied. Run `dotnet tool restore` once first.

```powershell
dotnet ef migrations add <Name> --project FerroDesign/FerroDesign.Web --startup-project FerroDesign/FerroDesign.Web --context SiteDbContext --output-dir Data/Migrations
```

If the site is running and locks its files, add `--configuration Release`.

## Local environment (Aspire)

`FerroDesign.AppHost/AppHost.cs` starts the site, PostgreSQL (database `ferrodb`) with pgAdmin, and Mailpit, and passes their addresses to the site as settings. Open pgAdmin and the Mailpit inbox from the Aspire dashboard. `FerroDesign.ServiceDefaults` adds health checks (`/health`, `/alive`, Development only), logs and tracing.

- Aspire 17 uses `AddDotnetProject(name, csprojPath)`; examples with `AddProject<Projects.X>` or an AppHost SDK are for older versions.
- Database data is kept in the `ferro-postgres-data` volume. Tests start the AppHost with `UseVolumes=false` so they never touch it.
- Sign in at `/backoffice` as `admin@ferrodesign.test`. Aspire makes up the password once; it is on the dashboard under Parameters (`backoffice-password`) and in the AppHost's user secrets.
- `DatabaseStartup` runs before the site accepts requests: it applies migrations, creates the backoffice user if there is none, copies in the starting catalog once, and loads the catalog into memory. Because of this **the site must run as a single container**.
- What happens without a database:

| | No connection string | Database unreachable | Any other database error |
|---|---|---|---|
| Development | Sample catalog | Sample catalog, `/health` fails | Startup fails |
| Production | Startup fails | Retries for `Database__StartupTimeoutSeconds`, then startup fails | Startup fails |

- If the database goes down later, pages keep working from memory.
- Database tests use `TestDatabase`, which gives each test its own database on the AppHost's server.
- Tests use `WebApplicationFactory<SharedResource>`, because `Program` exists in both the site and the AppHost.

## Email

`IEmailSender` (`Email/`) sends through MailKit using the `Email` settings. Locally that is Mailpit. It refuses to log in without STARTTLS.

## Production settings

The site will run in a Linux container, so **every setting must work as an environment variable**; don't add settings that need a file edit. Never commit real values. `__` separates nested keys:

| Variable | Value |
|---|---|
| `ConnectionStrings__ferrodb` | `Host=...;Username=...;Password=...;Database=ferrodb` |
| `Database__StartupTimeoutSeconds` | how long to wait for the database at startup; optional, 60 by default |
| `Email__Host` | `smtp.gmail.com` (`Email__Port` and `Email__UseStartTls` already default to 587 and true) |
| `Email__UserName`, `Email__Password` | Gmail account and its Google app password |
| `Email__From` | sender address |
| `Backoffice__Email`, `Backoffice__Password` | the backoffice user, created at the first start. Later changes here do nothing: the password is changed in the backoffice, or reset by email |
| `Media__Path` | folder for uploaded photos, e.g. `/media`; without it photos cannot be uploaded |
| `AllowedHosts` | the site's domains, separated by `;`, so that password reset links always point to the real site; if it is missing, the site logs an error at startup |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` behind an HTTPS reverse proxy, otherwise language links come out as `http://` |

- The container listens on port 8080. Checked with the `aspnet:11.0` image; images without ICU (Alpine, chiseled) need checking first, as Greek formatting depends on it.
- Form protection keys are stored in `~/.aspnet/DataProtection-Keys`. Mount a volume there, or forms open during an update fail when submitted.
- `Media__Path` must be a volume too, or uploaded photos are lost at every update. The container's user needs permission to write in it.
- The reverse proxy must accept uploads of 25 MB (nginx allows 1 MB unless `client_max_body_size` is set).
- The database user must be allowed to create and change tables, because the site applies migrations when it starts.
- There is no Dockerfile yet, and `/health` is off in production.

## Knowledge graph

`graphify-out/` holds a graph of this repository (`graph.html`, `graph.json`, `GRAPH_REPORT.md`) and is committed. Its cache and path files are machine-specific and ignored.

## Backoffice

Razor Pages under `Pages/Backoffice`, in Greek only and without an `/en` address, for one administrator (ASP.NET Core Identity, no roles). The whole folder needs sign-in except login and the two password reset pages. Rules and saving live in `Backoffice/`; page models stay thin.

- **After every change to the catalog call `CatalogPublisher.RefreshAsync()`**, without the request's cancellation token. Nothing else updates the public pages.
- `PublishingRules` says what a product or category needs before it may be shown. `Problem.Field` is the name of the form field, so the message appears next to it.
- Statuses: `Visible`, `SoldOut` (listed, but asks instead of orders) and `Hidden` (404). A hidden category hides its products, and a category without shown products is left out. `CatalogLoader` applies this, so pages never see hidden items.
- `Slug` and type `Key` are set once, by `Addresses`, and never change. Never recalculate them from a name.
- Photos go through `PhotoStore`, which checks, crops and resizes them into `Media__Path` (locally `App_Data/media`), served under `/media`. Delete files only after the database change is saved; it leaves the photos in `wwwroot` alone.
- The product form's photo changes are saved at once (`ProductPhotos`); everything else waits for Save (`ProductEditor`).
- The preview (`/backoffice/products/{id}/preview`) draws the public `_ProductPage`. It is the only page that takes `?lang=en`.
- Shared form pieces: `_TextPair`, `_TextField`, `_FieldError`, `_RowControls`, `_OrderControls`. `wwwroot/js/backoffice.js` works through `data-rows`, `data-reorder`, `data-photos`, `data-confirm`, `data-unsaved`. Razor writes `data-*` attributes even when their value is null, so do not make them conditional that way.
- Tests use `BackofficeSite`, which starts the site with its own database, user and photo folder.

## Bilingual routing

Greek is the default at `/`; English lives under `/en`. **Only the URL decides the language**: browser headers and cookies are deliberately ignored. Several pieces work together:

- `Lang` (`Localization/Lang.cs`) is the single source for the current language, the request culture provider, and converting a path between languages. On the 404 page it returns the originally requested address, so the language switch still works there.
- `CultureRouteConvention` adds an `/en/...` route to every page, so an `@page` directive only needs the Greek (unprefixed) route.
- `CultureAnchorTagHelper` replaces the built-in anchor tag helper (swapped in `_ViewImports.cshtml`) and keeps `asp-page` links in the current language. Use `asp-page` for internal links; a hardcoded `href` always leads to Greek. The helper does not cover C# redirects, which must pass the `culture` route value themselves (see `AboutModel.OnPost`).
- In `Program.cs`, `UseRequestLocalization` must stay before `UseStatusCodePagesWithReExecute` so the 404 page keeps the language.

## Two kinds of translated text

- **UI text**: `@L["English text"]` in views. The English text is the key, and the Greek goes in `Resources/SharedResource.el.resx`. Changing the English wording means changing the resx key too; a missing key silently shows English on Greek pages. Data annotation error messages use the same resource.
- **Catalog text**: `Text(El, En)` records holding both languages, which render in the request's language. Addresses do not follow later changes of the English name (see `Slug` and `Key` under Backoffice). `Text.Key`, a slug of the English text, is only used by the sample catalog.

## Catalog

Pages, the layout menu and the 404 page read data only through `ICatalog`, which is synchronous because it always answers from memory. `CatalogStore` implements it and holds a `CatalogSnapshot`, an immutable copy of the whole catalog. After changing the database, call `CatalogPublisher.RefreshAsync()`, which loads a new snapshot and swaps it in.

`InMemoryCatalog` is the sample catalog. It stands in for the database in development, and `StartingData` copies it into a new database once. **Editing it does not change a database that already has data.** `Featured()` picks products by hardcoded codes and skips missing ones.

Product photos live in `wwwroot/images/products/<code>/<n>-600.jpg` and `-1200.jpg` (3:4 portrait, 450 and 900 px wide, metadata stripped); `Add(..., photos: n)` in the seed sets how many. Products without photos fall back to text placeholders.

A product with `PriceMax` set is "configurable" and shows "from €x" on cards and a price range on its page. Format prices with `Money.Format`, which handles both languages.

## Front end

- `wwwroot/css/site.css` is one hand-written, mobile-first stylesheet. Its custom properties are tokens from the Figma design system ("Ferro Design – Website"); use them rather than raw values. Bootstrap was removed on purpose.
- `wwwroot/js/site.js` is plain JavaScript that attaches to `data-*` attributes in the views (`data-menu-open`, `data-tabs`, `data-gallery`, `data-order-email`, `data-autosubmit`).
- Icons are inline SVGs in `Pages/Shared/_Icon.cshtml`, chosen by name: `<partial name="_Icon" model="@("search")" />`.

## Not wired up yet

- The home page hero, featured products, contact details, hours and social links are still fixed in code. Editing them in the backoffice is step 3 of `docs/superpowers/specs/2026-12-24-backoffice-design.md`.
- The contact form validates and redirects but does not call `IEmailSender`.
- There is no cart: orders are taken by phone or email. The product page has a call button and an "Order by email" link that fills in the product and chosen options. Phone and email live in `Contact.cs` (placeholders).
- Search and social links are `#` placeholders. Only the seven workshop products (codes FD-S050/S051, FD-C100/C110, FD-LZ/LCB/LS) have real photos and their prices are placeholders; the home hero is a stock photo from Unsplash (credited in `Index.cshtml`); the other products and page photos are text placeholders. A category without its own photo shows its first product's.
- jQuery validation files exist, but no page includes `_ValidationScriptsPartial`, so validation is server-side only.
