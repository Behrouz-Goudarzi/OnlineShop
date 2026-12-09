# OS-183 — Shared module contract health

Date: 2026-12-09
Scope: `Shared/Shared/Contracts/` and contract providers/consumers, with focused review of Orders, Payments, Inventory, and Loyalty. This is a read-only code audit; no business behavior was changed.

## Findings

The shared folder contains 26 public interfaces. Each has members, a provider implementation, and a matching DI registration in the owning module or API composition root. The public contract types are snapshots, request/result records, enums, or service interfaces; the contract folder has no references to EF `DbContext`, persistence types, or domain aggregates. The solution test run compiled the providers and consumers and passed both test projects.

| Provider | Shared contracts |
| --- | --- |
| Catalog | `IProductSnapshotReader` |
| Content | `IContentPageSnapshotReader` |
| Identity | `ICustomerAddressReader` |
| Inventory | `ICancellationRestockService`, `IInventoryReservationService`, `IRestockService`, `IStockAvailabilityReader` |
| Loyalty | `IGiftCardReader`, `ILoyaltyService`, `IPaymentRefundCreditEvidenceReader`, `IPaymentRefundWallet`, `IWalletService` |
| Orders | `IOrderPaymentReader`, `IOrderPaymentSettler`, `IOrderReturnReader` |
| Payments | `ICashOnDeliveryPolicy`, `IPaymentChannelSnapshotReader`, `IPendingPaymentReader`, `IReturnRefundEvidenceReader`, `IReturnRefundRequester` |
| Promotions | `ICouponService` |
| Shipping | `IShippingOptionsReader`, `IShippingQuoteReader`, `IShippingSlotReserver` |
| Accounting | `ISalesInvoiceService` |
| API composition root | `INotificationSink` |

The reviewed cross-module paths use shared contracts and API composition-root registration. Orders consumes catalog, shipping, inventory, coupon, payment-channel, invoice, and loyalty contracts. Payments uses Orders payment reader/settler contracts and Loyalty refund-credit evidence. Inventory uses the notification sink. Loyalty exposes order awards/referrals and refund-credit contracts.

Two consumer gaps remain visible and should be treated as follow-up candidates, not resolved by this audit:

- `ILoyaltyService.ClawbackOnReturnAsync` is implemented by Loyalty but has no production caller in the Returns finalization path. This is the already-recorded OS-182 product decision gap; this audit does not choose the clawback policy.
- `IWalletService.CreditRefundAsync` is implemented but has no caller under `Services/`; the references found are in tests. Its ongoing production role is unverified, so the contract is retained pending an explicit owner decision.

## Verification

| Check | Result |
| --- | --- |
| Contract inventory and declaration review | 26 non-empty interfaces |
| Provider and DI registration lookup | 26/26 mapped |
| Contract boundary scan for EF/persistence/aggregate types | No matches |
| `dotnet test OnlineShop.slnx --no-restore` | PASS — Domain.Tests 303/303; Integration.Tests 386/386; total 689 passed, 0 failed, 0 skipped |

The audit does not claim runtime behavior against external payment, notification, or shipping providers; those provider integrations are outside this local test run.
