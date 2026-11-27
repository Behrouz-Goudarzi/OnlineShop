# 2026-11-28 — WP2 foundation: stable error codes and audit trail

1. **date** — 2026-11-28
2. **request** — Round 2 §3 slice 1: stable ProblemDetails error codes and an AuditLog written automatically for admin writes.
3. **TASK_CLASS** — `large-code`
4. **business-delta** — FR-AUD-001/002 move from Missing to Partial -> `docs/business/shared/rbac/README.md`; traceability rows updated.
5. **tech-delta** — `Shared/Shared/Seedwork/Errors/{ErrorCodes,DomainException}.cs`: dotted stable codes plus a domain exception carrying status; `ApiExceptionHandler` emits `code` in ProblemDetails; `ValidationEndpointFilter` emits `request.invalid`; new module `Services/Audit/Audit` (AuditEntry, AuditDbContext, `GET /api/admin/audit` under `AdminOnly`); `AuditTrailMiddleware` records successful back-office mutations.
6. **tiers** — T3 equivalent (`opencode/deepseek-v4.1-flash`).
7. **files** — `Shared/Shared/Seedwork/Errors/*`, `Shared/Shared/Seedwork/Web/ValidationEndpointFilter.cs`, `Presentations/Api/Infrastructure/Exceptions/ApiExceptionHandler.cs`, `Presentations/Api/Infrastructure/Audit/AuditTrailMiddleware.cs`, `Presentations/Api/{Program.cs,Registration.cs,Api.csproj}`, `Services/Audit/Audit/**`, `Tests/Domain.Tests/{AuditEntryTests.cs,Domain.Tests.csproj}`, `Presentations/backoffice.react/src/api/{config.ts,resources/audit/**}`, `Presentations/backoffice.react/src/features/audit/AuditPage.tsx`, `Presentations/backoffice.react/src/app/{App.tsx,layout/AdminLayout.tsx}`, `docs/business/shared/rbac/README.md`, `docs/business/shared/traceability/additions-2026-11-28.md`.
8. **verification** — `dotnet build -c Release` 0 warnings/0 errors; `dotnet test` 63/63; `dotnet list package --vulnerable` no findings; backoffice `typecheck`, `build`, `npm test` 56/56.
9. **decisions** — the audit database reuses `ConnectionStrings:SiteSettings` when `ConnectionStrings:Audit` is absent, so no new secret is required; the trail records access (who/what/when/where) and leaves before/after null until a slice supplies them.
10. **risks** — the trail is coarse: field-level diffs need per-slice `IAuditWriter` calls. `AuditDbContext` shares the settings database until a dedicated one is configured.
11. **unknown** — whether the owner wants a dedicated audit database; the config key is already read.
12. **outcome** — `executed`
