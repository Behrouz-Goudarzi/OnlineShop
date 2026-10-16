# OnlineShop.Storefront

Reusable .NET 10 Razor class library for grocery storefronts. The existing
`Presentations/WebApp` Blazor WebAssembly PWA is the reference host. The library
does not reference the server-side `Shared/Shared` project, EF Core, or Catalog.
Its contracts deliberately stay independent from domain entities.

## Run and verify

From the repository root, with the .NET 10 SDK and Node.js for worker tests:

```powershell
dotnet run --project Presentations/WebApp/WebApp.csproj --launch-profile http
dotnet build OnlineShop.slnx
dotnet test Tests/Storefront.Tests/Storefront.Tests.csproj
node --test Tests/Storefront.Tests/service-worker.test.mjs
node --test Tests/Storefront.Tests/theme.test.mjs
node --test Tests/Storefront.Tests/ui.test.mjs
dotnet publish Presentations/WebApp/WebApp.csproj -c Release
```

The development host is at `http://localhost:50001`. Development configuration
explicitly enables the in-memory demo. Its products, USD prices, categories,
promotions, delivery choices and profile are **fixtures**, with a visible demo
notice. Cart and wishlist interactions work, but reset on reload. Demo orders
are rejected at the service level as well as disabled in the UI.

Production configuration has `UseDemoApi: false` and an empty API URL on purpose.
Provide a verified backend URL before deployment; missing configuration fails
at startup rather than silently shipping a demo. To preview a published demo,
explicitly set `BackendApi:UseDemoApi` in the published public appsettings file
to `true`; this is for a demonstration deployment only.

## Consume from another Blazor host

1. Reference `Shared/Storefront/Storefront.csproj`.
2. Register `builder.Services.AddStorefront(builder.Configuration)`.
3. Create routes in your host. The reference pages and gallery are in
   `Presentations/WebApp/Pages`; the framework assembly contains no routes.
4. Compose `StorefrontShell` around your layout's `@Body`.
5. Include `_content/OnlineShop.Storefront/css/storefront.css` in the document.
6. For WASM hosts supporting the supplied language switcher, set
   `BlazorWebAssemblyLoadAllGlobalizationData` to `true`.

The host owns pages, sample data/images, demo API selection, the manifest,
installation icons, service worker, index document,
and deployment base path. Copy/adapt those files from the reference host when
using a different host. Do not add server-only framework references to a WASM
application. For a server-interactive host, scoped state is per circuit, but
the WASM offline-shell worker must be redesigned for that hosting model.

## Components and state

- `ProductGrid`, `FeaturedProducts`, `CategoryList`, `PromotionalBanner`, delivery
  selectors and detail pages retrieve their own data through injected interfaces.
  `AsyncDataComponent<T>` handles cancellation, loading, errors and retry.
- `ProductCard`, `CategoryCard`, `PriceDisplay`, `QuantitySelector`,
  `WishlistButton`, loading, empty and error components are composable controls.
- `ProductQuery` controls server-side search, category, collection, sort and
  pagination. `ProductGrid.PageChanged` and `QuantitySelector.ValueChanged` use
  typed callbacks. Public catalog reads are deduplicated and cached for 30 seconds.
  Cancellation of one component does not cancel another subscriber's request.
- `CartStateService` serializes changes, deduplicates initial reads, and commits
  the server's complete cart snapshot. A failed mutation preserves the prior
  snapshot and exposes an error. No optimistic price or stock calculations occur
  in live mode. The demo computes example totals only in its mock backend.
- `WishlistStateService`, `DeliveryAddressStateService` and
  `UserPreferencesService` share state through DI and events. Subscriptions are
  disposed. Account data comes from `IAccountApiClient`; authentication itself
  belongs to the consuming host and its identity provider.
- `StorefrontText` supplies Persian and Azerbaijani translations for primary
  navigation, basket and shared controls, with English fallback. Add translations
  there for remaining editorial/error copy. The locale switch remounts the UI
  under the correct `lang` and `dir`; amounts use the selected culture. Backend
  product and category translations remain the backend's responsibility.

Reference WebApp routes: `/`, `/categories`, `/category/{id}`, `/products/{id}`,
`/search?q=...`, `/offers`, `/wishlist`, `/cart`, `/checkout`, `/orders`, `/account`,
`/components`. They are composed from the framework's components in the host.

`AddStorefront(configuration)` installs the live API clients and requires BaseUrl.
For another backend implementation, pass `configureApiClients` to register the
API interfaces in the host. `WebApp.Registration.AddWebApp` uses this hook to
install its `Infrastructure/Demo/DemoStoreApiClient` when its host-only
`BackendApi:UseDemoApi` switch is enabled. No demo provider or demo switch lives
in the framework. Library `StorefrontOptions` keeps only reusable configuration.

General-purpose UI controls and an interactive Persian gallery at `/components`
are documented in [UI-COMPONENTS.md](UI-COMPONENTS.md). Import
`OnlineShop.Storefront.Components.UI` to use them independently of grocery state
and backend registration. They include form controls, navigation, modal layers,
data grids, SVG charts and browser utilities.

Styles use seven token-based CSS layers, mobile-first grids, logical properties
for RTL, safe-area-aware mobile navigation, 44px controls, native modal-dialog
focus handling, reduced motion, focus indicators and solid glass fallbacks.
Illustrations in `Presentations/WebApp/wwwroot/images` are host-owned SVG fixtures. Live image
URLs come from the backend and must be trusted, HTTPS and appropriately sized.

### Glass appearance and themes

The visual system combines frosted glass with soft neumorphic depth, inspired by
Neumorphism.io. Glass panels retain their transparency and blur; product/category
cards and checkout panels use opposing highlight/shadow pairs. Image wells,
search/filter fields and selected controls use inset shadows. Buttons have convex
surfaces and inset pressed states. Both themes provide their own material and
shadow colors. Focus rings and selected-state colors remain explicit.

`ui.css` is the last layer: surfaces and selected controls have no borders, while
keyboard focus stays visible. Motion defaults to 620–850ms with reduced-motion
support. Glass remains dominant over the softened neumorphic depth.

`neumorphism.css` also exposes `neu-raised`, `neu-inset`, `neu-convex` and
`neu-concave` utilities for new components. Adjust `--neu-distance`, `--neu-blur`,
`--neu-control-distance` and `--neu-control-blur` in `tokens.css` to tune depth.

Cards, categories, hero/promotional panels, header, search, navigation and checkout
surfaces share a frosted glass treatment over an ambient background. Light and dark
tokens cover surfaces, text, borders, images, actions and errors. Browsers without
backdrop-filter receive opaque, readable surfaces.

The header appearance control offers **Light**, **Dark**, and **System**. System
mode follows live OS changes. Only the non-sensitive `storefront-theme` preference
is saved in localStorage; storage restrictions fall back to in-memory switching.
The reference host restores this preference before loading CSS, avoiding a flash
of the wrong theme. Copy that small head bootstrap when using a different host.
Theme changes preserve the current shopping state and language. The appearance
control is keyboard accessible; Escape closes it and returns focus.

## Backend integration: example contract, not an existing API

The repository's Catalog registration maps product commands and read-only product
queries. The current WebApp configuration points its product client to
`api/catalog/products`; cart, category, order and account endpoints still require
their corresponding API implementations before those live screens can be enabled.

Configure public `Presentations/WebApp/wwwroot/appsettings.json`:

```json
{
  "BackendApi": {
    "UseDemoApi": false,
    "BaseUrl": "https://your-backend.example/",
    "TimeoutSeconds": 20,
    "BrandName": "Your store",
    "Endpoints": {
      "Products": "api/products",
      "Categories": "api/categories",
      "Cart": "api/cart",
      "Promotions": "api/promotions",
      "Addresses": "api/addresses",
      "DeliverySlots": "api/delivery/slots",
      "Orders": "api/orders",
      "Account": "api/account",
      "Wishlist": "api/wishlist"
    }
  }
}
```

| Method and path relative to BaseUrl | Request / response |
| --- | --- |
| GET Products | `search`, `categoryId`, `collection` (`all`, `featured`, `bestsellers`, `offers`), `sort` (`name`, `price-asc`, `price-desc`), `page`, `pageSize`; returns `ProductPage` |
| GET Products/{id} | `Product` |
| GET Categories | `Category[]` |
| GET Cart | `CartSnapshot` |
| POST Cart/items | `CartItemRequest`; returns complete `CartSnapshot` |
| PUT Cart/items/{lineId} | `QuantityRequest`; returns complete `CartSnapshot` |
| DELETE Cart/items/{lineId} | Complete `CartSnapshot`, not 204 |
| GET Promotions | `Promotion[]` |
| GET Addresses | `Address[]` |
| GET DeliverySlots?addressId=... | `DeliverySlot[]` |
| GET Orders | `OrderReceipt[]` for the authenticated customer |
| POST Orders | `OrderRequest` with address and slot IDs; returns confirmed `OrderReceipt` |
| GET Account | `AccountSummary` for the authenticated customer |
| GET Wishlist | `Product[]` |
| POST Wishlist | `WishlistRequest`; returns full `Product[]` |
| DELETE Wishlist/{productId} | Full `Product[]`, not 204 |

Exact example DTOs are in `Models/Contracts.cs`. JSON uses web defaults and
camelCase. For example, product collections return `{ "items": [], "totalCount": 0 }`;
cart snapshots include `items`, `subtotal`, `deliveryFee`, `discount`, `total` and
`currency`. Each cart line contains its own `id`, `product`, `quantity` and
server-calculated `lineTotal`. Adapt DTOs and clients to the actual schema before
switching to live mode. Do not point these clients at the existing Catalog
command routes and assume compatibility.

Live mode uses typed HttpClient registrations with cancellation and timeouts.
HTTP and malformed JSON failures become safe UI errors. There are no automatic
write/order retries. A lost checkout response is treated as uncertain and asks
the customer to check order history before another submission. Checkout refreshes
the cart and displays success only from a successful backend receipt. Backend
must validate stock, currency, prices, discounts, address ownership, slot validity
and final totals; never accept the browser as the authority for these values.

Before a live launch, provide:

- Compatible endpoints and CORS for the frontend origin, HTTPS and a dedicated
  authentication/token-renewal handler configured by the host. No login, token
  renewal, address editing or payment provider has been invented in this library.
  The account page intentionally reports authorization failures from the API.
- Authorized account/cart/wishlist/order endpoints with `Cache-Control: no-store`;
  session-bound server carts and server concurrency checks across devices/tabs.
- An explicit idempotency protocol if checkout retries or payment are added.
  The existing POST order call submits only address and slot IDs, never prices.
- An actual order receipt and history contract; payment processing, recommendations,
  minimum order/free delivery thresholds and customer address management require
  backend support and are not presented as implemented features.

Never put secrets or privileged API keys in public WASM appsettings. No tokens,
payment data, addresses or customer details are written to local/session storage.

## PWA and deployment

Publish output is `Presentations/WebApp/bin/Release/net10.0/publish/wwwroot`.
Serve through HTTPS (localhost is allowed for development). Configure SPA fallback
to `index.html` for store routes; keep API URLs outside that fallback. Serve
`.wasm` with the correct MIME type. Do not cache `service-worker.js` or deployment
configuration indefinitely at a CDN.

The development worker intentionally does not cache. The published worker uses
the SDK's hashed asset manifest to install a complete versioned WASM shell,
including RCL assets and globalization data. It caches only those static build
assets. API calls, writes, cross-origin and Authorization-bearing requests bypass
the worker; private runtime responses never enter its cache. Public catalog
caching is memory-only. The app can reopen its cached shell offline; it does not
promise offline ordering or persist a cart offline. `offline.html` is the custom
fallback when the cached shell is unavailable.

Updates wait until old app tabs close, avoiding a mixture of old HTML and new
assemblies. The UI reports offline status, waiting updates and an install action
when the browser exposes it. A manifest alone does not prove installation works.
Before release, verify the **published** site on target browsers/devices:

1. Load online; check worker installation and all asset integrity checks.
2. Reopen `/products/{id}` offline; confirm shell availability and offline notice.
3. Verify no personal/API responses appear in Cache Storage.
4. Install on supported devices; confirm icons, display mode and launch scope.
5. Deploy another version with a tab open; close all tabs and verify the update.
6. Check 320px/mobile/tablet/desktop layouts, keyboard navigation, dialog Escape
   and focus return, RTL, reduced motion, and actual authenticated checkout.

Automated tests cover state reconciliation/failures/serialization, cache
deduplication/cancellation, HTTP errors and invalid JSON, component loading/empty/
error/success rendering, and worker cache isolation/update cleanup/subpath fallback.
They do not replace browser/device installation and visual QA.

## Admin template

`Components/Admin` contains the reusable glass/neon administration components, with an
opt-in `css/admin.css` theme. [Admin component API](ADMIN-COMPONENTS.md).
[BackOffice](../../Presentations/BackOffice/README.md) owns the demonstration pages/data.
Neither host is referenced by this library.
