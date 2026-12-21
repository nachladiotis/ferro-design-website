# Graph Report - .  (2026-12-21)

## Corpus Check
- Corpus is ~12,678 words - fits in a single context window. You may not need a graph.

## Summary
- 294 nodes · 445 edges · 14 communities
- Extraction: 97% EXTRACTED · 3% INFERRED · 0% AMBIGUOUS · INFERRED: 13 edges (avg confidence: 0.91)
- Token cost: 0 input · 0 output

## Community Hubs (Navigation)
- [[_COMMUNITY_Catalog and Product Pages|Catalog and Product Pages]]
- [[_COMMUNITY_Projects and Packages|Projects and Packages]]
- [[_COMMUNITY_Razor Views and Brand Assets|Razor Views and Brand Assets]]
- [[_COMMUNITY_Email, Settings and Startup|Email, Settings and Startup]]
- [[_COMMUNITY_GreekEnglish Routing|Greek/English Routing]]
- [[_COMMUNITY_About and Utility Pages|About and Utility Pages]]
- [[_COMMUNITY_AppHost Tests|AppHost Tests]]
- [[_COMMUNITY_AppHost Launch Settings|AppHost Launch Settings]]
- [[_COMMUNITY_Site Launch Settings|Site Launch Settings]]
- [[_COMMUNITY_Page Tests|Page Tests]]
- [[_COMMUNITY_Email Tests|Email Tests]]
- [[_COMMUNITY_Service Defaults and Telemetry|Service Defaults and Telemetry]]
- [[_COMMUNITY_Health Tests|Health Tests]]
- [[_COMMUNITY_jQuery Validation Libraries|jQuery Validation Libraries]]

## God Nodes (most connected - your core abstractions)
1. `Product` - 20 edges
2. `ICatalog` - 16 edges
3. `InMemoryCatalog` - 15 edges
4. `Lang` - 13 edges
5. `EmailTests` - 10 edges
6. `CategoryModel` - 10 edges
7. `AppHostFixture` - 9 edges
8. `PageTests` - 9 edges
9. `Text` - 9 edges
10. `SmtpEmailSender` - 8 edges

## Surprising Connections (you probably didn't know these)
- `CLAUDE.md (project guide)` --references--> `ICatalog`  [EXTRACTED]
  CLAUDE.md → FerroDesign/FerroDesign.Web/Catalog/ICatalog.cs
- `CLAUDE.md (project guide)` --references--> `Lang`  [EXTRACTED]
  CLAUDE.md → FerroDesign/FerroDesign.Web/Localization/Lang.cs
- `Production settings come from environment variables` --rationale_for--> `EmailOptions`  [EXTRACTED]
  CLAUDE.md → FerroDesign/FerroDesign.Web/Email/EmailOptions.cs
- `CLAUDE.md (project guide)` --references--> `IEmailSender`  [EXTRACTED]
  CLAUDE.md → FerroDesign/FerroDesign.Web/Email/IEmailSender.cs
- `Production settings come from environment variables` --rationale_for--> `PostgreSQL database ferrodb (with pgAdmin)`  [EXTRACTED]
  CLAUDE.md → FerroDesign/FerroDesign.AppHost/AppHost.cs

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Greek/English routing** — localization_lang_lang, localization_culturerouteconvention_culturerouteconvention, localization_cultureanchortaghelper_cultureanchortaghelper, shared_languageswitch [EXTRACTED 1.00]
- **Steel F brand assets** — wwwroot_favicon, logo_apple_touch_icon, logo_ferro_logo, logo_ferro_logo_svg, logo_ferro_mark, logo_icon_192 [INFERRED 0.95]

## Communities (14 total, 0 thin omitted)

### Community 0 - "Catalog and Product Pages"
Cohesion: 0.07
Nodes (26): ICatalog, ProductSort, InMemoryCatalog, Category, Money, OptionChoice, OptionGroup, Product (+18 more)

### Community 1 - "Projects and Packages"
Cohesion: 0.07
Nodes (26): net11.0, Microsoft.NET.Sdk, net11.0, Microsoft.NET.Sdk, net11.0, Microsoft.NET.Sdk, net11.0, Aspire.Hosting.AppHost (17.0.2) (+18 more)

### Community 2 - "Razor Views and Brand Assets"
Cohesion: 0.12
Nodes (15): string, string, HttpContext, apple-touch-icon.png (steel F), ferro-logo (steel F with wordmark, PNG), ferro-logo-original.webp (steel beam with wood block), ferro-logo.svg (steel F with wordmark), ferro-mark.svg (steel F) (+7 more)

### Community 3 - "Email, Settings and Startup"
Cohesion: 0.10
Nodes (17): CLAUDE.md (project guide), EmailOptions, IEmailSender, SmtpEmailSender, Production settings come from environment variables, Fact, Task, CancellationToken (+9 more)

### Community 4 - "Greek/English Routing"
Cohesion: 0.09
Nodes (16): AnchorTagHelper, string, SharedResource, FerroDesign.Web.Catalog, FerroDesign.Web.Localization, IPageRouteModelConvention, IStringLocalizer<SharedResource>, CultureAnchorTagHelper (+8 more)

### Community 5 - "About and Utility Pages"
Cohesion: 0.10
Nodes (11): IActionResult, SharedResource, PageModel, AboutModel, ContactForm, ErrorModel, FerroDesign.Web.Pages, FerroDesign.Web.Pages (+3 more)

### Community 6 - "AppHost Tests"
Cohesion: 0.13
Nodes (12): DistributedApplication, Task, Fact, InlineData, Task, Theory, AppHostFixture, AppHostTests (+4 more)

### Community 7 - "AppHost Launch Settings"
Cohesion: 0.13
Nodes (18): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+10 more)

### Community 8 - "Site Launch Settings"
Cohesion: 0.13
Nodes (15): ASPNETCORE_ENVIRONMENT, applicationUrl, commandName, dotnetRunMessages, environmentVariables, launchBrowser, applicationUrl, commandName (+7 more)

### Community 9 - "Page Tests"
Cohesion: 0.21
Nodes (10): Body, Fact, HttpStatusCode, InlineData, Task, Theory, WebApplicationFactory, PageTests (+2 more)

### Community 10 - "Email Tests"
Cohesion: 0.24
Nodes (7): Fact, InlineData, Task, Theory, EmailTests, InvalidOperationException, Trait

### Community 11 - "Service Defaults and Telemetry"
Cohesion: 0.33
Nodes (4): string, Extensions, TBuilder, WebApplication

### Community 12 - "Health Tests"
Cohesion: 0.36
Nodes (5): Fact, HttpStatusCode, Task, WebApplicationFactory, HealthTests

### Community 13 - "jQuery Validation Libraries"
Cohesion: 0.67
Nodes (3): jQuery (MIT), jQuery Validation (MIT), jQuery Validation Unobtrusive (MIT)

## Knowledge Gaps
- **103 isolated node(s):** `net11.0`, `Aspire.Hosting.AppHost (17.0.2)`, `Aspire.Hosting.Dotnet (17.0.2)`, `Aspire.Hosting.PostgreSQL (17.0.2)`, `CommunityToolkit.Aspire.Hosting.MailPit (17.0.0)` (+98 more)
  These have ≤1 connection - possible missing edges or undocumented components.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `ICatalog` connect `Catalog and Product Pages` to `Razor Views and Brand Assets`, `Email, Settings and Startup`?**
  _High betweenness centrality (0.150) - this node is a cross-community bridge._
- **Why does `Lang` connect `Greek/English Routing` to `Catalog and Product Pages`, `Razor Views and Brand Assets`, `Email, Settings and Startup`, `About and Utility Pages`?**
  _High betweenness centrality (0.098) - this node is a cross-community bridge._
- **Why does `SmtpEmailSender` connect `Email, Settings and Startup` to `Email Tests`?**
  _High betweenness centrality (0.093) - this node is a cross-community bridge._
- **What connects `net11.0`, `Aspire.Hosting.AppHost (17.0.2)`, `Aspire.Hosting.Dotnet (17.0.2)` to the rest of the system?**
  _103 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Catalog and Product Pages` be split into smaller, more focused modules?**
  _Cohesion score 0.06868686868686869 - nodes in this community are weakly interconnected._
- **Should `Projects and Packages` be split into smaller, more focused modules?**
  _Cohesion score 0.07096774193548387 - nodes in this community are weakly interconnected._
- **Should `Razor Views and Brand Assets` be split into smaller, more focused modules?**
  _Cohesion score 0.11822660098522167 - nodes in this community are weakly interconnected._

> Token cost: semantic extraction ran inside the main Claude session, so its usage was not metered. The 0 shown means "not measured", not "free".
