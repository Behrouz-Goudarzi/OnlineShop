# 2026-11-28 — WP5 security follow-up, dependency audit and round-2 report

1. **date** — 2026-11-28
2. **request** — Round 2 §5 security follow-up and §6 gates: audit both front ends, verify the hardening items, and write the round-2 report.
3. **TASK_CLASS** — `review`
4. **business-delta** — none.
5. **tech-delta** — `vitest` 3.2.7 → 4.1.12 in `Presentations/backoffice.react` to drop `tinypool@1.1.1` (two critical advisories); `GetOrdersHandler` list total now uses whole-Rial rounding like `OrderLine`.
6. **tiers** — T3 equivalent (`opencode/deepseek-v4.1-flash`).
7. **files** — `Presentations/backoffice.react/{package.json,package-lock.json}`, `Services/Orders/Orders/Features/Orders/Queries/GetOrders/GetOrdersHandler.cs`, `docs/analysis/final-round2-2026-11-28.md`.
8. **verification** — `npm audit --audit-level=high` 0 vulnerabilities in both apps; `npm test` (backoffice) 56/56; `npm run build` (backoffice) passed; `npm run typecheck`/`build` (storefront) passed; `dotnet build -c Release` 0/0; `dotnet test` 95/95; `dotnet list package --vulnerable --include-transitive` clean across 17 projects.
9. **decisions** — the dev-only vitest major upgrade was accepted because the alternative was shipping two critical advisories in the toolchain; the 56 existing tests still pass on vitest 4.
10. **risks** — no integration/authorization/parallel-request tests exist; the §6 gate “every scenario has a passing test” is not met (78 open).
11. **unknown** — runtime behaviour of the quote endpoint and the audit trail against a live database; nothing was exercised over HTTP this round.
12. **outcome** — `executed`
