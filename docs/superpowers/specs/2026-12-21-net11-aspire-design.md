# .NET 11, Aspire and local containers: design

Status: approved 2026-12-21. Branch: `feature/net11-aspire`.

## Intent

Prepare the site to replace its sample data with a real database and to send contact emails.
One command should start the site and everything it depends on, locally.

## Goals

- `FerroDesign.Web` runs on `net11.0`; every page still works in Greek and English.
- `FerroDesign.AppHost` (Aspire 17.0.2) starts the site, PostgreSQL with pgAdmin, and Mailpit.
- `FerroDesign.ServiceDefaults` adds health checks, logs and tracing to the site.
- The site has a working PostgreSQL connection (database `ferrodb`), proven by a health check. Data is kept in a volume.
- A small MailKit 5.1.1 sender reads its server from settings: Mailpit locally, Gmail SMTP in production.
- `CLAUDE.md` describes the new commands and is committed on this branch.

## Non-goals

Product tables, saving or sending contact messages, file uploads, an admin area, and the production
Docker setup. The site keeps `InMemoryCatalog`. Database tables and the contact form come next.

## Constraints

- Production will be Docker on a Linux server: PostgreSQL, an external SMTP provider (Gmail), and
  uploaded files in a folder mounted as a Docker volume.
- No credentials in code or git. Gmail needs an app password, supplied by the server's environment.
- Mailpit is for local development only.

## Approaches

| Approach | Trade-off |
|---|---|
| **Aspire AppHost (chosen)** | Connections wired automatically, dashboard included; adds two projects |
| Docker Compose for development | Same containers, but manual connection wiring and no dashboard |

Chosen because the owner asked for Aspire. The datastore was chosen earlier: PostgreSQL over Firestore,
as it suits filtering, sorting and future orders, and runs on the same server.

## Left to the builder

- Names, file layout and settings shape for the email sender.
- Mailpit integration: `CommunityToolkit.Aspire.Hosting.MailPit` (17.0.0 is the latest stable).
- Which tests to add; the repository has none today.
