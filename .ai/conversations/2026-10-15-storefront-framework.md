# Storefront framework — 2026-10-15

Workspace: `C:/Projects/personal/OnlineShop`. Project continuity instructions were supplied by the user and read from `AGENTS.md`; existing `.ai/PROJECT_CONTEXT.md` was read before implementation. Unrelated, pre-existing backend/Shared changes were preserved.

## Visible conversation (in order)

**User**

یک لایبری در @Shared درست کن که یک فریم ورک برای پروژه @Presentations/WebApp/WebApp.csproj قابل استفاده باشه @C:/Users/Behrouz/.gapcode/attachments/d73322b9-bcfb-4966-a358-4cdd5195b3e8/pasted-text.txt

**Assistant**

متن پیوست و ساختار `Shared` و `WebApp` را بررسی می‌کنم تا کتابخانه را مطابق الگوهای پروژه بسازم.

**Attachment/tool inspection summary**

The attachment requests a functional .NET 10 grocery Blazor PWA, reusable independent data-loading components, typed API clients, explicit cart/wishlist/preferences/delivery state, glassmorphism, responsive/accessibility/RTL support, all storefront routes, PWA worker/manifest/offline behavior, tests and documentation. It explicitly requires labeled development mocks if real API specifications are absent, forbids fake order success, and requires backend-authoritative pricing and checkout. Existing host is standalone Blazor WebAssembly on .NET 10; existing Catalog API maps product commands, not the supplied illustrative storefront endpoints. Full source requirements are preserved below.

**Assistant**

`WebApp` فعلی یک Blazor WebAssembly روی .NET 10 است و API موجود هنوز endpointهای خرید موردنیاز پیوست را ندارد. کتابخانه را با نام `Shared/Storefront` می‌سازم و به همین میزبان متصل می‌کنم؛ کامپوننت‌ها، کلاینت‌ها و state داخل کتابخانه خواهند بود. داده‌های نمایشی برچسب مشخص خواهند داشت و ثبت سفارش در حالت نمایشی غیرفعال می‌ماند.

**Assistant**

زیرساخت کلاینت‌های API و state سبد و علاقه‌مندی‌ها آماده شده است. سبد فقط پس از پاسخ موفق سرویس تغییر می‌کند تا در خطای شبکه، وضعیت قبلی حفظ شود. حالا کامپوننت‌های مستقل، مسیرهای فروشگاه و فایل‌های PWA را اضافه می‌کنم.

**Assistant**

مسیرهای فروشگاه و اتصال کتابخانه به `WebApp` اضافه شده‌اند. در حال رفع خطاهای کامپایل و اضافه‌کردن تست‌های state و کلاینت‌ها هستم؛ برای بررسی رابط در مرورگر هم از مهارت `chrome:control-chrome` استفاده می‌کنم.

**Assistant**

Build کتابخانه و `WebApp` موفق شد. تست‌های سبد، کش درخواست‌ها، خطاهای API و حالت‌های نمایش کامپوننت‌ها در حال اجرا هستند. اتصال Chrome برقرار نشد؛ بررسی بصری مرورگر فعلاً تأیید نشده و اعتبارسنجی خودکار را ادامه می‌دهم.

**Assistant**

۲۳ تست ‎.NET و ۶ تست service worker پاس شدند؛ build کل solution هم بدون خطا و هشدار انجام شد. سبد هنگام ثبت سفارش قفل می‌شود و خطای تازه‌سازی سبد، تأیید موفق سفارش را پنهان نمی‌کند. مستندات تنظیمات و endpointهای موردنیاز آماده است؛ خروجی نهایی Release را بررسی می‌کنم.

## Implementation and verification

- Added independent browser-compatible `Shared/Storefront` Razor library and reference host integration, without referencing backend Shared/EF/Catalog.
- Implemented example DTOs and JSON source-generation metadata, configurable typed clients, public-only deduplicated memory caching, explicit demo provider, serialized server-reconciled cart/checkout and wishlist state.
- Added all required routes, reusable UI components, responsive token CSS, local fixture SVGs, primary Persian/Azerbaijani UI resources and RTL. Remaining editorial/product translations require completion by the consumer/backend.
- Host owns manifest, branded 192/512px icons, published versioned shell worker, secure-context registration, install/update/offline UI and offline fallback. Development worker stays network-only.
- Demo enabled only by Development appsettings; production requires explicit live configuration. Demo service rejects orders. Real auth, renewal, payment and address editing are not claimed implemented. Endpoint/schema assumptions and setup are documented in `Shared/Storefront/README.md`.
- Full solution build: succeeded with zero errors/warnings. Unit/API/component rendering suite: 23 passed. Node worker suite: 6 passed. HTTP smoke: host, RCL stylesheet and fixture image all 200. Release publish succeeded; wasm-tools optimization workload is not installed (optional SDK recommendation).
- Browser-client could not connect. Read-only plugin diagnostics reported missing extension/native-host registration. No browser/profile/security installation or repair was performed; actual visual/device/install/offline-browser QA remains unverified. Worker behavior is covered by isolated automated tests, not by a browser installation claim.
- No branch, commit, push or deployment was created.
- Final published asset check: all 70 manifest assets exist and match their SHA-256 integrity hashes, including RCL CSS/JS/fixture art and the offline fallback.

## Final assistant response

کتابخانهٔ `Shared/Storefront` ساخته و به `WebApp` متصل شد؛ شامل کامپوننت‌های reusable، کلاینت‌های API، state سبد و علاقه‌مندی‌ها، صفحات فروشگاه، RTL و زیرساخت PWA.

Build و خروجی Release موفق‌اند؛ **۲۹ تست** پاس شد.

راهنمای اجرا و تنظیمات: `Shared/Storefront/README.md`.

اتصال واقعی خرید نیازمند قرارداد backend است؛ فعلاً demo مشخص و سفارش غیرفعال است. بررسی بصری مرورگر به‌دلیل قطع ارتباط Chrome انجام نشد.

## Original supplied requirements

Project: Modern Grocery E-Commerce PWA — .NET 10 Blazor
1. Role and Objective

Act as a senior .NET architect, Blazor developer, UI/UX designer, and PWA specialist.

Build a production-oriented, reusable, component-based grocery and daily essentials e-commerce Progressive Web App (PWA) using .NET 10, Blazor, C#, HTML, CSS, and JavaScript only where necessary.

The application must be mobile-first, fully responsive, accessible, fast, maintainable, and designed around a minimalist glassmorphism visual system.

The result must be a real, functional application, not just a static mockup.

2. Technology Requirements
Framework: .NET 10 and Blazor Web App.
Language: C#.
UI: Razor components, semantic HTML, modern CSS, and minimal JavaScript.
API communication: HttpClient and typed API clients.
Backend: An existing external REST API.
Serialization: System.Text.Json.
PWA: Web app manifest, service worker, installability, and appropriate offline behavior.
Styling: CSS variables, reusable CSS classes, CSS Grid, Flexbox, and responsive media queries.
Architecture: Component-based, reusable, maintainable, and feature-oriented.
Localization: Support internationalization and right-to-left layouts, especially Persian and Azerbaijani, where required.

Target .NET 10 and use supported APIs and conventions. Do not introduce React, Angular, Vue, or another frontend framework.

3. Architecture and Component Independence

Build the application using reusable Razor components with clear responsibilities.

Each data-driven component must be capable of loading its own data from the backend API through an injected, typed service or API client.

Examples:

ProductGrid.razor
ProductCard.razor
CategoryList.razor
CategoryCard.razor
ProductSearch.razor
ProductFilters.razor
FeaturedProducts.razor
PromotionalBanner.razor
ShoppingCartSummary.razor
CartDrawer.razor
CartItem.razor
QuantitySelector.razor
DeliveryLocationSelector.razor
DeliverySlotSelector.razor
WishlistButton.razor
PriceDisplay.razor
LoadingSkeleton.razor
EmptyState.razor
ErrorState.razor
BottomNavigation.razor
GlassHeader.razor
GlassSearchBar.razor

These are examples, not an exhaustive list. Create additional components when they improve separation of concerns or reuse.

Component API responsibility

Data-driven components should own their data-fetching lifecycle.

For example, FeaturedProducts.razor should inject IProductApiClient and request featured products when initialized.

CategoryList.razor should independently retrieve category data through ICategoryApiClient.

ShoppingCartSummary.razor should obtain cart state from a shared cart service and update reactively when the cart changes.

Use parameters for configuration and composition rather than requiring every parent component to fetch data and pass it down manually.

However, avoid unnecessary duplicate API requests. Implement request deduplication, caching, or shared state where appropriate.

Use this general pattern:

Inject the required API client or application service.
Load data asynchronously during the component lifecycle.
Display a loading skeleton while the request is in progress.
Render the component when data is available.
Display a useful empty state when no data exists.
Handle API failures with a reusable error state and retry option.
Support cancellation using CancellationToken where appropriate.
Dispose of subscriptions and other component-owned resources correctly.

Do not place raw HTTP calls directly in Razor markup or mix presentation code with API implementation details.

Reusable component design

Each component must:

Have a clearly defined responsibility.
Support configurable parameters.
Use EventCallback<T> for relevant user interactions.
Expose only the state and methods required by its consumers.
Use typed models instead of unstructured dictionaries.
Support loading, error, empty, and success states where applicable.
Be reusable on multiple pages.
Avoid direct dependencies on specific parent pages.
Avoid hardcoded API URLs, product data, prices, and business rules.
Include appropriate accessibility attributes and keyboard interactions.

Use shared services for cross-component state, including the shopping cart, authentication state, selected delivery address, and localization.

Do not make the application depend on cascading parameters for every API operation. Use dependency injection for API clients and application services.

4. Backend API Integration

Assume that the backend already exposes REST endpoints.

Create a centralized configuration for the API base URL, for example:

BackendApi:BaseUrl

Never hardcode production API URLs inside individual components.

Create typed API clients such as:

IProductApiClient
ICategoryApiClient
ICartApiClient
IOrderApiClient
IAccountApiClient
IAddressApiClient
IDeliveryApiClient
IPromotionApiClient
IWishlistApiClient

Implement the corresponding classes under an Infrastructure/Api directory.

Define typed request and response DTOs under an appropriate contracts or models directory.

Illustrative endpoint mapping:

GET /api/products
GET /api/products/{id}
GET /api/products/featured
GET /api/categories
GET /api/categories/{id}/products
GET /api/cart
POST /api/cart/items
PUT /api/cart/items/{id}
DELETE /api/cart/items/{id}
GET /api/promotions
GET /api/delivery/slots
POST /api/orders

These paths are examples only. Keep the actual endpoint paths configurable or centralized and adapt them to the real backend contract.

Do not assume these endpoints exist without checking the supplied API documentation.

API integration rules
Register typed clients through dependency injection.
Use asynchronous methods throughout.
Support cancellation tokens.
Handle HTTP errors and deserialization failures.
Apply sensible timeouts and retry policies only where appropriate.
Never automatically retry non-idempotent checkout or payment operations without a safe idempotency strategy.
Handle authentication and token renewal through a dedicated, secure mechanism where required.
Do not expose secrets, API keys, or privileged credentials in client-side code.
Never trust client-submitted prices, discounts, inventory counts, or order totals.
Let the backend validate stock, pricing, promotions, delivery fees, and checkout totals.
Use pagination and server-side filtering for large product collections.
Avoid N+1 requests and unnecessary refetching.
Use appropriate caching and invalidation rules.

If the backend API documentation is not provided, create clearly labeled example contracts and a configurable mock API implementation for development. Do not silently pretend that example endpoints are real.

5. State Management

Use a lightweight, explicit state-management strategy based on dependency injection and events.

Implement services such as:

CartStateService
WishlistStateService
UserPreferencesService
DeliveryAddressStateService

The cart state must be shared across product cards, product detail pages, the cart drawer, and the header cart badge.

When an item is added or its quantity changes:

Update the interface promptly where safe.
Synchronize the change with the backend.
Reconcile the displayed state with the server response.
Handle failures without silently losing the user's changes.
Prevent duplicate submissions and conflicting updates.

Use optimistic UI updates only when rollback and error handling are implemented correctly.

Do not store authentication tokens, sensitive personal information, or payment information in browser local storage.

6. Visual Design: Minimal Glassmorphism

Create a premium, minimalist grocery-shopping interface with subtle glass effects.

The UI should feel modern, calm, lightweight, and intuitive rather than flashy or overloaded.

Color palette

Use CSS custom properties for all design tokens.

Background: #F7F8F5
Surface: rgba(255, 255, 255, 0.72)
Primary sage green: #52764C
Soft green: #DCE9D8
Primary text: #222922
Secondary text: #737C70
Border: rgba(70, 90, 65, 0.12)
Error: an accessible red tone
Success: an accessible green tone
Glass styling

Use a restrained glassmorphism treatment:

Semi-transparent surfaces.
Subtle backdrop-filter: blur(...).
Thin translucent borders.
Soft, natural shadows.
Rounded corners.
Clear contrast between text and surfaces.
Gentle transitions and subtle hover feedback.

Apply glass effects primarily to:

Header and location selector.
Search bar.
Floating filter controls.
Cart drawer and modal dialogs.
Bottom navigation.
Select floating panels and overlays.

Product cards should remain clean, bright, and highly readable. Avoid excessive blur behind small text, heavy neon effects, large gradients, and unnecessary animations.

Provide a solid-background fallback when backdrop-filter is unsupported.

Respect prefers-reduced-motion.

Use visible focus indicators and maintain accessible color contrast.

7. Responsive and Mobile-First UX

Design for small screens first, then progressively enhance the tablet and desktop experience.

Support:

Small phones starting around 320 CSS pixels.
Modern mobile phones.
Tablets.
Desktop screens.
Portrait and landscape orientations.

The homepage must include:

A compact header with brand, delivery location, and cart.
A prominent search bar.
A simple promotional hero section.
Horizontally scrollable product categories.
Featured products.
Best-selling products.
Special offers.
Recently purchased or recommended essentials when supported by the backend.
A fixed bottom navigation bar on mobile.
Mobile interaction rules
Use touch-friendly targets, preferably around 44 × 44 CSS pixels or larger.
Prevent horizontal overflow.
Keep important actions reachable with one hand.
Use a two-column product grid on suitable phone widths.
Use responsive product grids on larger screens.
Keep product names and prices readable.
Make add-to-cart actions easy to discover.
Ensure sticky navigation does not cover content or checkout buttons.
Respect safe areas on devices with rounded corners and home indicators.
Use skeleton placeholders to reduce perceived loading time.
Provide clear success, error, and offline feedback.

The shopping experience should require minimal effort and avoid unnecessary screens or dialogs.

8. Required Pages

Implement the following routes with reusable shared components:

/ — Home.
/categories — All categories.
/category/{id} — Category products.
/products/{id} — Product details.
/search — Search results.
/offers — Promotions.
/wishlist — Saved products.
/cart — Shopping cart.
/checkout — Checkout.
/orders — Order history.
/account — Customer account.

Add authentication and address-management pages if required by the backend.

Use proper routing, route parameters, loading states, error states, and page titles.

Do not implement fake checkout success. An order must only be confirmed after the backend confirms it.

9. Product and Cart UX
Product card

Each reusable product card should support:

Product image with a stable aspect ratio.
Product name.
Unit, weight, or package size.
Price and optional discounted price.
Availability information.
Optional promotion badge.
Add-to-cart button.
Quantity selector after adding the item.
Optional favorite toggle.

All prices, stock information, and promotion values must originate from the backend or be clearly identified as development fixtures.

Shopping cart

Implement:

Shared cart state.
Quantity increase and decrease.
Item removal.
Subtotal display.
Delivery fee and discount display when supplied by the backend.
Minimum-order or free-delivery progress when configured.
Clear empty-cart state.
Checkout navigation.
Loading and error handling.

The backend remains authoritative for cart totals and checkout validation.

10. PWA Requirements

Make the application installable as a Progressive Web App.

Implement:

A valid manifest.webmanifest.
Application name and short name.
Appropriate icons, including required install icon sizes.
Theme and background colors.
A service worker.
A custom offline fallback page.
Secure-context requirements for service worker registration.
Installability support where the browser permits it.
Appropriate update handling for new application versions.
Caching for versioned static assets.
Sensible caching for public, non-sensitive data where appropriate.
Clear online/offline indicators.
Offline and caching rules

Use a cache-first strategy for suitable versioned static assets.

Use network-first or another appropriate strategy for dynamic product data, depending on freshness requirements.

Never cache authenticated responses, payment data, personal account information, or sensitive API responses indiscriminately.

Do not assume that adding a manifest alone makes the app a complete offline-capable PWA.

Ensure that service-worker updates do not leave the user with incompatible cached HTML and JavaScript assets.

If using server-side interactivity or a Blazor Web App render mode, verify that PWA behavior is compatible with the selected hosting and rendering architecture.

11. Performance and Accessibility

Optimize for real mobile devices and unreliable networks.

Minimize unnecessary JavaScript.
Lazy-load product images below the fold.
Specify image dimensions or aspect ratios to avoid layout shifts.
Use appropriately sized, optimized images.
Avoid unnecessary component rerenders.
Use virtualization when product lists are sufficiently large.
Avoid duplicate API calls.
Use semantic HTML.
Support keyboard navigation.
Associate form fields with labels.
Announce important asynchronous updates accessibly.
Support screen readers and reduced motion.
Avoid loading large third-party libraries without a clear need.

Use server-side rendering or prerendering where appropriate, and select a Blazor render mode based on actual interactivity and hosting requirements.

12. Suggested Project Structure

Organize the solution into clear, maintainable directories.

Example:

Components/

Layout/
Common/
Products/
Categories/
Cart/
Checkout/
Navigation/

Pages/

Application/

Interfaces/
Services/
State/

Infrastructure/

Api/
Authentication/
Caching/

Models/

Products/
Categories/
Cart/
Orders/
Common/

wwwroot/

css/
js/
images/
icons/
manifest.webmanifest
service-worker.js

wwwroot/css/

tokens.css
base.css
glass.css
components.css
responsive.css

Adapt this structure to the actual .NET 10 Blazor project template. Do not create unnecessary projects or abstractions simply to match this example.

13. Code Quality and Testing
Enable nullable reference types.
Use dependency injection consistently.
Use strongly typed models.
Avoid giant Razor components.
Avoid duplicated markup and styles.
Keep API access separate from presentation.
Follow standard C# naming conventions.
Handle exceptions intentionally.
Do not suppress compiler warnings without justification.
Avoid placeholder methods in features presented as complete.
Add unit tests for cart calculations, state transitions, and validation.
Add component tests for loading, error, empty, and success states where practical.
Add integration tests for API clients where practical.
Test responsive layouts and PWA installation behavior.
14. Implementation Workflow

Follow these steps in order:

Inspect the existing repository and determine the current project structure.
Confirm the target .NET version and the available backend API documentation.
Define the application architecture and component boundaries.
Define the design tokens and global responsive styles.
Implement shared layout, header, search, navigation, and reusable UI states.
Implement typed API clients and DTOs.
Implement independent data-loading components.
Implement product browsing, categories, filtering, and search.
Implement shared cart state and cart interactions.
Implement product details, wishlist, and promotions.
Implement checkout against the actual backend contract.
Add PWA manifest, service worker, icons, and offline behavior.
Add localization and RTL support.
Build the application and resolve compilation errors.
Run tests and fix integration problems.
Review responsive behavior, accessibility, and performance.

At each stage, keep the application buildable.

15. Final Deliverables

Provide:

A complete .NET 10 Blazor application.
Reusable Razor components.
Typed backend API clients.
DTOs and API configuration.
Shared state services where needed.
Responsive CSS and design tokens.
A working PWA manifest and service worker.
Proper loading, empty, error, and offline states.
Localization-ready and RTL-compatible UI.
Unit and component tests where practical.
A README containing setup, configuration, build, run, testing, and deployment instructions.
A clear list of backend endpoints that must exist.
A clear list of assumptions and any features that still require backend support.

Do not stop after generating a homepage mockup. Implement the actual application structure and working interactions.

If the real backend API specification is unavailable, clearly separate working frontend functionality from mocked development data. Never claim that real API integration, authentication, payment processing, or order submission works unless it has been implemented and verified.

Primary acceptance criteria: The result must be a clean, minimalist, mobile-first grocery shopping PWA with subtle glassmorphism, reusable independent data-driven Blazor components, centralized typed API infrastructure, maintainable .NET 10 architecture, responsive behavior, and production-conscious PWA functionality.
