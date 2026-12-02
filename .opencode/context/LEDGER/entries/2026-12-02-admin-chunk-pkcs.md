# 2026-12-02 — Back-office route chunks and PKCS dependency audit

1. **date** — 2026-12-02
2. **request** — Continue the prior implementation by resolving the remaining BackOffice bundle-size and .NET vulnerable-package findings.
3. **TASK_CLASS** — `small-code`
4. **business-delta** — none.
5. **tech-delta** — `Presentations/backoffice.react/src/app/App.tsx`: lazily load route-level feature screens behind the existing loading state. `Services/Pos/Pos/Pos.csproj`, `Tests/Domain.Tests/Domain.Tests.csproj`: resolve transitive PKCS to 10.0.14.
6. **tiers** — unknown (continued session; model tier not exposed).
7. **files** — the three source/project files above; this ledger entry and index.
8. **verification** — `dotnet restore OnlineShop.slnx` succeeded; `dotnet build OnlineShop.slnx -c Release --no-restore` 0 warnings / 0 errors; `dotnet test Tests/Domain.Tests/Domain.Tests.csproj -c Release --no-build` 261/261; `dotnet list OnlineShop.slnx package --vulnerable --include-transitive` reported no vulnerable packages for all 21 projects; BackOffice `npm run typecheck` passed, `npm run build` passed (entry JS reduced from 574.8 KB to 273.3 KB), and `npm test -- --testTimeout=15000` passed 103/103; `git diff --check` passed.
9. **api-delta** — none.
10. **migrations** — none.
11. **pending test IDs** — none; existing BackOffice tests all pass with the explicit 15-second timeout. The default 5-second run timed out once in the longer POS workflow; isolated and full reruns passed.
12. **decisions** — none; retained the patched 10.0.14 version already used by other solution projects.
13. **risks** — no production host or deployed bundle was exercised.
14. **unknown** — whether the deployment pipeline will publish this updated BackOffice bundle.
15. **outcome** — `executed`
