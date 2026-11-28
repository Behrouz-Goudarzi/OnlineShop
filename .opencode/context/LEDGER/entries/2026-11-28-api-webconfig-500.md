# 2026-11-28 — Api web.config 500.19 after the security pass

1. **date** — 2026-11-28
2. **request** — the owner reported HTTP 500 from the deployed Api and suspected the security hardening in its `web.config`; investigate and fix.
3. **TASK_CLASS** — `small-code`
4. **business-delta** — none.
5. **tech-delta** — `Presentations/Api/web.config`: every `requestFiltering/fileExtensions` entry now has a `<remove>` before its `<add>` (IIS already ships `.config`, `.cs`, `.csproj`; the duplicate key invalidated the section and IIS answered 500.19 for every request). `hiddenSegments` removed (locked at server level). `.xml` no longer denied (it blocked `GET /api/seo/sitemap.xml` with 404.7). Uploads `maxAllowedContentLength` kept. `Tests/Integration.Tests/WebConfigTests.cs` guards all four rules. `docs/tech/shared/deployment/deployment.md` gained an Api-specific 500 table.
6. **tiers** — T3 equivalent (`opencode/deepseek-v4.1-flash`).
7. **files** — `Presentations/Api/web.config`, `Tests/Integration.Tests/WebConfigTests.cs`, `docs/tech/shared/deployment/deployment.md`.
8. **verification** — reproduced first: the Api runs clean in `Production` against LocalDB (`/api/site-settings` 200, `/api/catalog/categories` 200, `/api/catalog/products` 200, `/api/seo/sitemap.xml` 200), so the 500 was the IIS layer, not the app. `dotnet build OnlineShop.slnx -c Release` 0 warnings / 0 errors. `dotnet test Tests/Integration.Tests` **122/122**. Mutation check: deleting one `<remove>` makes `WebConfigTests` fail with the exact message, restoring it passes. `dotnet publish` keeps the fixed file and only rewrites `processPath`/`arguments`.
9. **api-delta** — none.
10. **migrations** — none.
11. **pending test IDs** — none; `WebConfigTests` is the regression guard.
12. **decisions** — none.
13. **risks** — the fix cannot be verified against the real IIS host from here; the deployment guide now names the three error strings so the owner can tell a config error from a startup error. An unknown route under `/api` answers 401 rather than 404 (the fallback policy runs before routing finds nothing), which is a small information-disclosure nit, not a blocker.
14. **unknown** — whether the host's Plesk profile also locks `requestFiltering/requestLimits`; if it does, the uploads location must move to the Plesk panel.
15. **outcome** — `executed`
