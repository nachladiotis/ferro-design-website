# Backoffice: design

Status: approved 2026-12-24. Branch: `feature/backoffice`.

Points marked **(our call)** were not discussed with the owner; change them freely while reviewing.

## Intent

Products, categories, the hero, contact details and social links are typed into the code, so every
change needs a developer. The backoffice lets the workshop's one administrator make those changes
from a computer or a phone. The administrator writes both the Greek and the English texts.

## Goals

- Sign in at `/backoffice` with one account.
- Create, edit, reorder, hide and delete products and categories, including photos.
- Mark a product Visible, Sold out or Hidden.
- Keep one shared list of materials and finishes that products pick from.
- Change the hero, the featured products, contact details, hours and social links.
- See changes on the site straight after saving.

## Non-goals

- A CMS: layout, menus, the About, policy and care texts, and interface wording stay in code.
- More users, roles or public registration.
- Cart, online orders, stock quantities, or prices that change with the chosen options.
- Sending the contact form. It still shows "Message sent" without sending anything; that is separate work.
- Site search, and the Dockerfile.

## Anti-goals

- A visitor ever sees an unfinished product, a missing translation or sample data in production.
- Renaming something breaks a link that customers already have.
- Updating the container loses photos or data.

## Constraints

- .NET 11 Razor Pages, plain CSS and JavaScript, no build step for either.
- One Linux container in production; every setting works as an environment variable.
- No passwords in code or git.
- Greek at `/`, English under `/en`; only the URL decides the language.

## Approaches

| Approach | Trade-off |
|---|---|
| **A. Razor Pages inside the site (chosen)** | Same styles, preview and container; upload and reordering need some plain JavaScript |
| B. Blazor inside the site | Richer forms, but a second way of building screens, and forms depend on a live connection |
| C. Separate admin app | Isolated, but two apps to deploy and secure over one database and photo folder |

The owner picked A, at `/backoffice` rather than `/admin`, with its own login page, the standard
ASP.NET Core Identity user, migrations at startup, and the user seeded from environment variables.

## Sign-in

- ASP.NET Core Identity with the standard `IdentityUser`, stored in PostgreSQL. No roles.
- Our own pages: `/backoffice/login`, sign out, forgotten password, reset password, change password.
  The packaged Identity UI is not used, because it brings a registration page.
- Every page under `/backoffice` requires sign-in, except login, forgotten password and reset password.
- Five wrong passwords lock the account for five minutes (Identity's defaults).
- The forgotten-password page gives the same answer whether or not the email exists.
- The sign-in cookie is HTTPS-only in production. "Remember me" keeps it for 14 days. **(our call)**
- The public site has no link to the backoffice, and its pages are marked `noindex`.

### The seeded user

| Variable | Purpose |
|---|---|
| `Backoffice__Email` | Sign-in name, and where password resets go |
| `Backoffice__Password` | First password only |

- Created at startup only when no user exists. Later changes to the variables do nothing, so a
  restart never undoes a password changed in the backoffice.
- If the variables are missing, or the password is too weak, the public site still starts and the
  log says clearly why nobody can sign in. The password is never logged.
- Locally the AppHost passes both as parameters. The password is a secret parameter kept in user
  secrets, not in git; tests supply their own.
- Password resets need the `Email__*` settings. Production must also set `AllowedHosts` to the real
  domain, so a forged address cannot end up in a reset link.

## Startup

1. Apply EF Core migrations.
2. Copy in the starting data, once.
3. Create the user if there is none.
4. Load the catalog and site settings into memory.

Migrating at startup suits a single container; EF Core also locks the database while it runs. If the
site ever runs as several copies, migrations must move to a deployment step, and the in-memory catalog
must be refreshed in every copy.

**When the database is unavailable:**

| Situation | Behaviour |
|---|---|
| Goes down while the site runs | Public pages keep working from memory; the backoffice shows a clear error |
| Production, down or not configured at startup | Retry for about a minute, then stop with a clear log message so the container restarts. Sample data is never shown |
| Development and tests, down or not configured | Pages use the sample catalog, the backoffice is unavailable, `/health` fails if configured |

This narrows the current rule that the site always works without a database: in production it now
needs the database to start. **(our call)**

## Data

All texts marked "both" have a Greek and an English value.

- **Category:** name, intro (both), fixed web address, optional photo, visible or hidden, position.
- **Type** (e.g. Dining): belongs to a category; name (both), fixed key, position.
- **Product:** code (unique), name, summary, description (both; description optional), category, type,
  price, optional highest price, status, position in its category, fixed web address, date first shown.
- **Product photo:** file, position. The first is the cover.
- **Specification:** label and value (both), position, per product.
- **Option group** (e.g. Top, Base finish): name (both), position. Shared.
- **Material:** belongs to an option group; name (both), colour, position. Shared.
- **Product's materials:** which materials a product offers, and the preselected one in each group.
- **Product sizes:** short texts such as `180 × 90 cm`, one preselected. One text for both languages.
- **Site settings** (one row): hero photo, its description, title and sentence (both); up to four
  featured products in order; phone, email, address and hours (address and hours both); Instagram
  and Facebook links.

Prices are whole euros, as the site shows them. The highest price must be above the price.

### Web addresses

- An address comes from the English name, is set when a product or category first becomes visible,
  and never changes afterwards. If it is taken, a number is added.
- The key of a type is set when the type is created, and also never changes.

### Starting data

- Step 1 copies in the current catalog as it is, with its addresses, codes, order and options.
  Step 3 copies in the current hero, featured products, contact details and hours.
- The 7 products with photos are Visible. The 45 without become Hidden in step 2, when statuses exist.
- Existing photos stay where they are, in `wwwroot`; only new uploads go to the photo folder.
- Each copy runs once and is remembered, so deleting everything does not bring it back.

## Rules for the public site

| Status | On the site |
|---|---|
| Visible | As today |
| Sold out | Still listed, with a "Sold out" label. "Ask about this piece" opens an email about the product, in place of the two order buttons |
| Hidden | Not listed or counted, and its address gives the 404 page |

- Visible and Sold out need: both languages for name and summary, a category and type, a price, and at
  least one photo. If a description, specification or size was started, it must be complete.
  Hidden products can be saved with gaps, needing only a code and a Greek name.
- A product on the site cannot be saved without these, and its last photo cannot be removed, unless
  it is hidden first.
- A category appears when it is set to visible, has both languages, and holds at least one product that
  is Visible or Sold out. Products of a hidden category are not shown anywhere.
- A category without its own photo uses the cover of its first product, so no grey boxes remain on
  the home page or in the menu.
- Featured products that are hidden are skipped. If none remain, the section is not shown.
- "Newest" sorts by the date first shown; "Popular" follows the administrator's order.
- A social icon without a link is not shown.
- The menu and home page must cope with having no categories.

## Backoffice screens

In Greek only, in the site's own visual style, usable on a phone. Content fields show Greek and
English side by side, stacked on small screens.

```
Προϊόντα   Κατηγορίες   Υλικά   Αρχική σελίδα   Επικοινωνία          Αποσύνδεση

Products   [+ New product]     Category: All ▾   Status: All ▾
 ↑↓ [photo] Z Side Table         FD-S051   210 €    Visible
 ↑↓ [photo] Wrap Coffee Table    FD-C110   390 €    Sold out
 ↑↓ [  –  ] Loop Side Table      FD-S045   260 €    Hidden
```

- **Products:** list with filters for category and status. Reordering works inside one category, by
  dragging or with up/down buttons, which also cover phones and keyboards.
- **Product:** all fields above, Preview, Save, Delete. A new product is saved once, as Hidden, before
  photos can be added. **(our call)**
- **Categories:** list with order and visibility; the form also manages its types.
- **Materials:** the option groups and their materials.
- **Home page:** hero and featured products.
- **Contact and social:** phone, email, address, hours, links. Links must be `https://`.

**Preview** shows the saved product on the real product page, in either language, for the signed-in
administrator only, whatever its status. Missing texts and photos show as gaps.

**Deleting** always asks for confirmation. A category that has products, a type in use, or a material in
use cannot be deleted; the message says what uses it. Deleting a product also deletes its uploaded photos.

**Errors** appear next to the field, in Greek, and keep what was typed. Leaving with unsaved changes
asks first. If the same item is open in two tabs, the last save wins. **(our call)**

## Photos

- Accepts JPEG, PNG and WebP up to 20 MB, uploaded one at a time with progress shown.
- The server checks the real file content, not the name; limits the pixel size; applies the phone's
  rotation; removes metadata such as location; and saves JPEGs under a random name.

| Photo | Shape | Saved sizes | Smallest accepted after cropping |
|---|---|---|---|
| Product, category | 3:4 portrait | 450 × 600, 900 × 1200 | 900 × 1200 |
| Hero | 16:9 | 1200 × 675, 2400 × 1350 | 1600 × 900, never enlarged |

- Cropping is centred and the result is shown straight away. There is no manual crop. **(our call)**
- Files go to the folder in `Media__Path`, served under `/media/`. In production it is a mounted volume.
- Files are deleted only after the database change succeeds.
- Resizing uses Magick.NET (Apache 2.0). ImageSharp was passed over because its licence can require payment.

## How it fits the code

- `ICatalog` stays the only way public pages read the catalog, and stays synchronous: it reads an
  in-memory copy that is replaced in one step after each save. `InMemoryCatalog` remains as the
  sample data for development and as the source of the starting data.
- Contact details and the hero are read the same way, replacing the constants in `Contact.cs` and the
  fixed texts in the home page, layout, product and About pages.
- `/backoffice` pages are left out of `CultureRouteConvention`, so `/en/backoffice` does not exist.
- `Aspire.Npgsql` is replaced by `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL`; Identity uses
  `Microsoft.AspNetCore.Identity.EntityFrameworkCore`. All have stable .NET 11 versions.

## Delivery

1. **Catalog in the database.** Migrations, starting data, in-memory copy. The site looks the same.
2. **Backoffice.** Sign-in, seeded user, products, categories, materials, photos, statuses.
3. **Site settings.** Home page, contact details, hours and social links.

Each step ends with its tests passing and `CLAUDE.md` updated, including the new variables, volumes
and the changed database rule.

## Testing

- Without Docker: status and category visibility rules, addresses that stay fixed after a rename,
  what is required before publishing, photo handling, and the existing page tests on sample data.
- With Docker, through the existing AppHost fixture: migrations and starting data run once; the user is
  seeded once and a changed password survives a restart; pages redirect to login when signed out;
  a saved change appears on the public page; a hidden product gives 404.

## Production checklist

- Set `Backoffice__Email`, `Backoffice__Password`, `Media__Path` and `AllowedHosts`.
- Mount volumes for photos and for the existing form protection keys, which now also protect sign-in.
- Back up the database and the photo folder together.
- Change the password after the first sign-in, then remove `Backoffice__Password`.

## Left to the builder

File layout, class and table names, form markup, JPEG quality, the pixel limit, and exact Greek wording.
