# Final release verification — 2026-12-09

## WHAT_CHANGED

This is a verification report only. No product code or tests were changed. The report covers the .NET solution, both React applications, and the available browser-level storefront checks.

## VERIFICATION

| Area | Command | Result |
| --- | --- | --- |
| .NET solution | `dotnet test OnlineShop.slnx` | PASS — Domain.Tests 303/303; Integration.Tests 390/390; 693 total, 0 failed, 0 skipped. |
| Storefront unit/component tests and prerender tests | `npm.cmd test` in `Presentations/WebApp.React` | PASS on the serial rerun — Vitest 184/184 across 46 files; prerender node tests 57/57. |
| Storefront typecheck | `npm.cmd run typecheck` in `Presentations/WebApp.React` | PASS. |
| Storefront build | `npm.cmd run build` in `Presentations/WebApp.React` | PASS — Vite build, service-worker revision, and offline static prerender completed; 10 routes emitted. |
| Storefront browser tests | `npm.cmd run test:e2e` with `PLAYWRIGHT_CHROMIUM_EXECUTABLE_PATH` set to the already-installed system Chrome | PASS — 25/25, covering mobile overflow at 360×740, 412×915, 768×1024, and 1280×800, plus keyboard image-gallery interaction. |
| Storefront release-output checks | `node --check public/sw.js`; `npm.cmd run verify:prerender` | PASS — service worker syntax valid; 10 prerendered routes passed metadata, canonical, JSON-LD, sitemap, and crawler checks. |
| BackOffice UI tests | `npm.cmd test` in `Presentations/backoffice.react` | PASS — 386/386 across 53 files. |
| BackOffice typecheck | `npm.cmd run typecheck` in `Presentations/backoffice.react` | PASS. |
| BackOffice build | `npm.cmd run build` in `Presentations/backoffice.react` | PASS — Vite and service-worker builds completed. |

The first simultaneous Storefront/BackOffice test run had one Storefront failure in `BrowsePage page query > retries only failed categories while keeping product results usable`: `listProductsMock` was called twice where the assertion expected once. The focused test and complete `BrowsePage.test.tsx` file passed independently, and the complete Storefront test command passed when run alone. No source or assertion was changed; record this as a non-reproduced concurrency-sensitive test observation.

## RISKS

- Storefront has a Playwright suite and mobile viewport coverage. BackOffice has broad component and page tests, but no separate browser-level E2E test target is configured in its package scripts or CI job.
- Storefront prerender verification ran against the built offline/static output. The release-only catalog-backed prerender mode was not run because it requires its configured API data. No live API or production environment was used.
- CI status for the final documentation commit is verified separately against that commit's full SHA. No deployment workflow was run.

## SUMMARY

The .NET solution and both React applications passed their unit/component, typecheck, and build checks. Storefront browser and prerender checks also passed. No production behavior changed; browser-level BackOffice coverage and catalog-backed release prerender remain outside this local verification.
