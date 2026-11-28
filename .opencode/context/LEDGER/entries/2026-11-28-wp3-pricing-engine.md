# 2026-11-28 — WP3 pricing engine and cart quote

1. **date** — 2026-11-28
2. **request** — Round 2 §3 slice 2: one server-side pricing service for cart and order totals (D-01..D-04, D-11) plus `POST /api/cart/quote`.
3. **TASK_CLASS** — `large-code`
4. **business-delta** — D-01/D-02/D-04/D-11 are now implemented in code and configurable -> `docs/business/shared/decisions.md`; `docs/business/shared/traceability/scenario-test-map.md` rows for T-PRC-* and T-CRT-* updated.
5. **tech-delta** — new pure-domain module `Services/Pricing/Pricing` (PricingOptions, PricingCalculator, PricedLine, CartQuoteResult) and `POST /api/cart/quote`; `OrderLine` rounds to whole Rial half-up so an order total equals the confirmed quote; `CreateOrderHandler` prices through the calculator instead of its own tier loop.
6. **tiers** — T3 equivalent (`opencode/deepseek-v4.1-flash`).
7. **files** — `Services/Pricing/Pricing/**`, `Services/Orders/Orders/{Orders.csproj,Domain/Orders/Entities/OrderLine.cs,Features/Orders/Commands/CreateOrder/CreateOrderHandler.cs}`, `Presentations/Api/{Registration.cs,Api.csproj,appsettings.json}`, `OnlineShop.slnx`, `Tests/Domain.Tests/{PricingCalculatorTests.cs,Domain.Tests.csproj}`, `Presentations/WebApp.React/src/api/{types.ts,resources/cart/actions/quoteCart.ts}`, `Presentations/WebApp.React/src/pages/CheckoutPage.tsx`, `Presentations/WebApp.React/src/styles/components.css`.
8. **verification** — `dotnet build OnlineShop.slnx -c Release` 0 warnings/0 errors; `dotnet test Tests/Domain.Tests -c Release` 82/82 passed (19 new); storefront `npm run typecheck` and `npm run build` passed.
9. **decisions** — tax rate, free-shipping threshold, per-order cap, line floor and reprice flag are read from the `Pricing` config section so the owner can change them without code; tax is extracted from tax-inclusive prices; order-level discount allocation gives the rounding remainder to the last line with room.
10. **risks** — the order aggregate still has no order-level discount field, so coupons (slice 9) will need a migration; the quote endpoint does not yet check stock, only catalog availability.
11. **unknown** — the real VAT rate for the shop; `Pricing:DefaultTaxRate` ships at 0.09 as a placeholder.
12. **outcome** — `executed`
