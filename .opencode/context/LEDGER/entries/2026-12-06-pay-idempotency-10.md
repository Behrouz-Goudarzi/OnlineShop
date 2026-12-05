# PAY-IDEMPOTENCY-10 — idempotent checkout payment starts

1. **date** — 2026-12-06
2. **request** — Persist and replay keyed payment-start outcomes, preserve legacy keyless behavior, correlate callback cleanup, and complete a known verification result after request cancellation.
3. **TASK_CLASS** — large-code
4. **business-delta** — PAY-IDEMPOTENCY-10: approved payment-start idempotency decisions -> docs/business/payments/channels/business-rules.md (BR-PAY-002…005).
5. **tech-delta** — Payments start-attempt model/index/migration and endpoint replay; callback response carries PaymentId; verifier finishes one known result; Storefront persists session intent and sends the same header.
6. **tiers** — unknown (continued session; model tier not exposed).
7. **files** — Payments domain, configuration, migration/snapshot, start/callback/verification endpoints; Integration.Tests; WebApp.React payment action/types/pages/tests; payment business rules; this entry and ledger index.
8. **verification** — focused start/callback/cancellation Integration tests 7/7; dotnet test Tests/Integration.Tests/Integration.Tests.csproj 259/259; dotnet test Tests/Domain.Tests/Domain.Tests.csproj 295/295; dotnet build OnlineShop.slnx -c Release --no-restore 0 warnings / 0 errors; Storefront npm run typecheck, npm run test (85 Vitest + 57 prerender), and npm run build passed.
9. **api-delta** — POST /api/payments/checkout accepts optional Idempotency-Key; start responses include status and nullable redirectUrl; callback responses include paymentId.
10. **migrations** — 20261205225447_AddPaymentStartIdempotencyKey: nullable binary-collated key and filtered unique (OrderId, IdempotencyKey) index; no backfill.
11. **pending test IDs** — none; keyed active conflict, intent mismatch, rejection replay, lost-response replay, completed replay, invalid key, and verifier cancellation are covered.
12. **decisions** — keyed K2 does not alias an active K1; keyless calls retain compatible active-attempt replay; conflict clears only the matching browser intent, under-review preserves it, and a fresh key is generated on the next user action; SEP/Sadad duplicate-code mapping remains out of scope.
13. **risks** — migration has only run in disposable integration databases; production migration/deployment was not performed.
14. **unknown** — whether real provider adapters expose structured duplicate-payment evidence; no provider-code-to-Paid inference was added.
15. **outcome** — executed
