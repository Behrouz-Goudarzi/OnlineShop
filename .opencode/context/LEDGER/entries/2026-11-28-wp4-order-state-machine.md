# 2026-11-28 — WP4 single order state machine

1. **date** — 2026-11-28
2. **request** — Round 2 §3 slice 5 (state-machine part): one guard for order status transitions that rejects illegal jumps with a stable code.
3. **TASK_CLASS** — `refactor`
4. **business-delta** — T-ORD-003 and T-ORD-008 move to Covered -> `docs/business/shared/challenges/orders-and-fulfilment.md`; `docs/business/shared/traceability/scenario-test-map.md` updated.
5. **tech-delta** — new `OrderStatusMachine` holds the only transition table and throws `DomainException(order.invalid_transition, 409)`; `Order.ChangeStatus/BeginPayment/MarkPaid/Expire/Cancel/Refund` all delegate to it; legacy `Cancelled` (6) is normalized to `Canceled` (9) so one status has one stored value; back-office `lib/orderStatus.ts` mirrors the table.
6. **tiers** — T3 equivalent (`opencode/deepseek-v4.1-flash`).
7. **files** — `Services/Orders/Orders/Domain/Orders/{OrderStatusMachine.cs,Order.cs}`, `Tests/Domain.Tests/{OrderStatusMachineTests.cs,AggregateInvariantTests.cs}`, `Presentations/backoffice.react/src/{lib/orderStatus.ts,features/orders/OrdersPage.tsx,features/orders/OrdersPage.test.tsx}`, `docs/business/shared/challenges/orders-and-fulfilment.md`, `docs/business/shared/traceability/scenario-test-map.md`.
8. **verification** — `dotnet build OnlineShop.slnx -c Release` 0 warnings/0 errors; `dotnet test` 95/95 passed (13 new order-status tests); backoffice `npm run typecheck` and `npm test` 56/56 passed.
9. **decisions** — `Delivered` may move only to `Refunded`; `Paid` may not jump to `Shipped` (it must pass through `Processing`); a draft order may be canceled.
10. **risks** — partial shipment, partial cancel, order notes and a persisted timeline are still open; they need new columns and a migration.
11. **unknown** — whether the owner wants `Paid → Shipped` as a single admin click; today the UI offers `Processing` first.
12. **outcome** — `executed`
