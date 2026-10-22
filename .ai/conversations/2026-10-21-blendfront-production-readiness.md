# BlendFront production readiness

## User

Requested a Gate 1 repository audit followed by controlled production-readiness implementation for the Persian specialty-food storefront.

## Assistant

Completed the read-only Gate 1 audit. The audit identified Catalog DTO alignment, Toman/weight-basis pricing, debounced autocomplete, faceted filtering, bundle presentation, cart contract verification, localization, and visual performance as priority areas.

## User

Requested implementation: «انجام بده» and then «ادامه».

## Assistant

Implemented the first controlled slice: Catalog query category/sort/sales-unit parameters, Toman response currency, storefront product pricing metadata, 100g basis-price display, debounced product suggestions, and public product bundle metadata. WebApp and API builds passed. Existing unrelated migration documentation modifications were preserved.

## Verification

- WebApp and API builds pass with zero compiler errors.
- Domain tests pass: 8/8.
- Storefront tests: 54 passed, 5 failed in existing component/back-office/localization assumptions; no test was weakened or rewritten.
- Bundle breakdown and sales-unit filter UI were added after the initial implementation slice.

## Gate 2 completion

- Added mobile filter drawer behavior, category-page sales-unit filtering, dynamic quantity total feedback, bundle component-name resolution in one Catalog query, explicit async empty/error markup, and test-service fixtures.
- Verification now passes: Storefront 59/59, Domain 8/8, and complete solution build with zero compiler errors.
- Node-based browser tests could not run because `node` is not installed in the execution environment.

## Runtime verification (2026-10-22)

- Started API, WebApp, and BackOffice together on HTTPS ports 7126, 7049, and 7081.
- Fixed Swagger 500 caused by duplicate nested DTO schema IDs in `Presentations/Api/Program.cs`.
- Fixed Advertising 500 caused by empty nullable GUID query parameters in `Shared/Storefront/Infrastructure/Api/StoreApiClients.cs`.
- Removed the unsupported Promotions request from `Presentations/WebApp/Pages/Home.razor`.
- Runtime browser checks show Swagger 200, Catalog/Cart/Advertising/SiteSettings 200, and no browser console errors on all three hosts.
- Standardized displayed prices to Persian Toman without decimal fractions; solution, Storefront, and Domain tests pass.
- Playwright-style browser/network verification found and fixed two interactive defects: `ProductSearch.razor` had a literal `Value="term"` binding, producing `search=term...`, and Catalog product details returned 409 when resolving bundle component names through an untranslated strongly-typed-ID `Contains`. The search binding now uses `Value="@term"`; bundle names are resolved after a translatable projection query.
- Re-tested product detail: Catalog request returned 200 with no browser console errors. Correct autocomplete request returned 200 with matching products.

## WebApp Persian localization (2026-10-22)

- Expanded `StorefrontText` with Persian UI/editorial copy for home, browse, categories, cart, account, orders, wishlist, compare, checkout, loading/offline/PWA notices, advertising, and navigation.
- Connected the main WebApp pages and Store components to the localization catalog; product/category names and descriptions remain backend-owned content.
- WebApp build passed with zero errors after localization changes.
