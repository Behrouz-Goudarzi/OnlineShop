# Inventory lifecycle and mismatch audit — 2026-12-09

## Scope and method

This is a source and test-coverage audit of inventory reservations, payment settlement, order expiry,
cancellation restocking, and Returns intake/inspection. Relevant evidence is in the Inventory,
Orders, Returns, and Payments modules and their integration tests. No production API, database,
financial action, or data repair was used. No product or code behavior was changed in this audit.

## Stock model in the current implementation

On-hand quantity is derived from the immutable stock ledger. Active, unexpired reservations reduce
the sellable amount without changing that ledger:

```text
onHand   = sum(inbound ledger quantities) - sum(outbound ledger quantities)
reserved = sum(Active reservation quantities where ExpiresAt > now)
available = onHand - reserved
```

```mermaid
flowchart TD
    Receipt[Purchase receipt received] -->|positive ledger entry| OnHand[On-hand ledger balance]
    OnHand --> Available[Sellable = on-hand - active unexpired holds]
    Available -->|checkout: transaction + sorted product lock| Hold[Active reservation]
    Hold -->|payment wins order lock| Consumed[Consumed reservation]
    Consumed -->|negative RetailSale ledger entry| OnHand
    Hold -->|cancel or expiry wins order lock| Released[Released reservation]
    Released -->|no ledger movement| Available
    CancelIntent[Durable cancellation intent] -->|Inventory receipt + operation lock| Restock[Positive ReturnRestock ledger entry]
    Restock --> OnHand
    ReturnReq[Return requested] --> ReturnApproved[Approved]
    ReturnApproved --> Inspected[Inspected; refund amount fixed]
    Inspected --> Refunded[Refund evidence confirmed]
    Refunded -. no Returns-to-Inventory call .-> NoStock[No stock or condition transition]
```

The diagram describes the current code paths. “Available” is a derived quantity; the code has no
stock status named `Available` or `Damaged`.

## Scenario matrix

| Scenario | Expected state | Current path and evidence | Risk |
| --- | --- | --- | --- |
| Concurrent checkouts for the last unit | At most one active hold per available unit; on-hand remains ledger-derived. | `InventoryReservationService.ReserveAsync` uses a serializable transaction and ordered, product-scoped application locks before reading balances. `ParallelInventoryTests.The_last_unit_is_sold_to_exactly_one_buyer` passed in the focused run. | **Low for the tested checkout path.** The product lock is not shared by every stock writer; see stocktake/adjustment rows below. |
| Order expiry races a successful payment settlement | Exactly one Orders transition wins; the losing writer must not consume or release the same hold. | `OrderExpiryWorker` and `OrderPaymentSettler` use the same transaction-scoped `orders.payment-settle.{orderId}` lock and recheck `PendingPayment`. If expiry wins, it commits `Expired` and releases the hold. A subsequently confirmed gateway payment receives `NotPayable`; the callback records `rejected:order-not-payable` and returns 409. The verification worker rolls back a `NotPayable` result, leaving that payment attempt pending for another verification pass. | **High for the late-capture outcome, not for the stock transition.** The order cannot become paid after expiry, but the inspected path does not create a durable late-payment/refund intent. Do not infer automatic compensation; this requires a product/financial decision. |
| Canceled order races a return request | A return request should only be created for an eligible delivered order. A canceled or expired order has no valid delivered timestamp in the allowed state machine. | The order state machine does not allow `Delivered -> Canceled`; `ReturnRequest.EnsureEligible` requires `DeliveredAt`. `CreateReturnEndpoint` reads an `OrderReturnSnapshot` and saves a Returns row separately, but it does not inspect the snapshot's `Status` field. No cancel-versus-return integration race test was found. | **Low under current legal transitions; residual cross-module TOCTOU.** The state rules make the two normal flows incompatible, but the explicit status check is absent and the read/insert are not atomic across modules. Add a boundary test before changing transitions or status rules. |
| Damaged item is received, inspected, then refunded | A physically received damaged unit must not become sellable stock; a saleable unit should be put back only after its condition is accepted. | Returns stores `ReturnReason.Damaged`, photo evidence, inspection note, and refund amount. The Returns request/inspection/refund handlers do not call `IRestockService` or another Inventory contract. `ReturnRequestFinancialIntegrationTests` explicitly confirms that creating a return leaves inventory unchanged. The generic Inventory `RestockService` always writes a positive `ReturnRestock` entry and has no condition parameter or damaged/quarantine balance. | **High completeness gap.** Current Returns records financial/request state but has no physical receipt or condition transition. If a caller uses generic restock for a damaged item, it is counted as on-hand without a damaged bucket. No current Returns caller does so. Product must define the receiving and condition decision before an implementation is safe. |
| Inventory fails after an order cancellation is committed | The order intent should remain retryable until inventory confirms the compensating movement. | The V2 partial-cancellation flow persists an Orders operation, delivers it through `CancellationRestockService`, and records Inventory receipt plus ledger movement in one Inventory transaction under an operation lock. Retries with the same operation ID are idempotent; worker/response-loss tests cover this. The legacy `ChangeOrderStatusHandler` and `/api/orders/{id}/cancel-lines` instead save the order first and call `ReleaseAsync`/`RestockAsync` directly. The generic `RestockService` does a read-before-insert idempotency check without a transaction, operation receipt, unique reference constraint, or lock. | **High on legacy paths.** A downstream exception can leave a committed cancellation without its ledger compensation and no durable retry intent. Concurrent calls can both pass the check and append duplicate positive ledger rows. The idempotent V2 route defaults off in code and is not set in the checked host appsettings; effective deployment overrides were not inspected. |
| Two concurrent manual negative adjustments | Ledger on-hand must not fall below zero. | `AdjustStock` reads current on-hand, checks `current + delta >= 0`, and saves a ledger entry without a surrounding transaction or the product lock used by checkout. The existing concurrent-adjustment test sends positive `+1` entries only; it does not test two negative adjustments racing against the same starting balance. | **Medium, source-level race not dynamically reproduced.** Two negative requests can both pass against the same old balance and append a combined reduction larger than stock. Add a shared product lock/transaction and a barrier-based negative-adjustment test. |
| Stocktake reduces a product below active holds | Physical count remains authoritative, while affected reservations are visible and protected from a silent availability mismatch. | `RecordStocktake` uses a serializable transaction and a stocktake-specific lock, then writes the count difference. Its lock key differs from `inventory.reservation.{productId}` and it does not query or report active reservations. `AdjustStock` does report affected holds when on-hand drops below reserved; the stocktake test has no active reservations. | **Medium.** A stocktake can leave active reservations greater than on-hand without the warning exposed by manual adjustment. The next checkout is refused by the balance check, but already-held orders are at risk. Share product serialization and surface affected orders after the count. |
| Manual status update races payment settlement | One order transition and one stock consumption should win; a hold must not be released and consumed by competing writers. | Normal payment settlement takes an Orders application lock, but `ChangeOrderStatusHandler` reads and saves status without that lock or a transaction, then calls inventory. Its `PendingPayment -> Paid` route calls `ConsumeAsync`; the payment settler can call the same service after its own `MarkPaidAsync`. `InventoryReservationService.ConsumeAsync` has no order/product lock or explicit transaction around reading active holds and appending `RetailSale` entries. No test races manual status change with a gateway callback. | **High, source-level race not dynamically reproduced.** The competing paths can commit conflicting order snapshots and/or duplicate or miss the outbound inventory movement. Serialize the manual order transition with the existing order lock and re-read eligibility; test payment-versus-cancel and payment-versus-manual-paid. |

## Compensating-transaction assessment

- **Durable V2 partial cancellation:** Orders records the cancellation operation and restock lines first. Inventory locks by operation ID, writes a receipt, positive ledger entries, and its outbox effects in one local transaction. If the Inventory response is lost after commit, replay finds the existing matching receipt; the Orders worker can then confirm the operation. Existing tests cover response loss, same-operation retry, blocked conflicts, disabled-worker behavior, backoff, and two workers racing one pending operation.
- **Legacy cancellation and full-order status changes:** the Orders status/line save and Inventory side effect are separate commits. The generic `RestockService` does not provide the same durable receipt/worker contract. A later retry may be rejected by the already-changed order state, and a concurrent restock check can miss an uncommitted sibling write. No rollback in Inventory can undo an Orders commit, and no durable retry is present on these paths.
- **Expiry release:** the reservation expiry timestamp is set from the order's `PaymentExpiresAt`. Even if `ReleaseAsync` fails after the order is expired, the row stops reducing `available` once its expiry time passes and the worker's `ReleaseExpiredAsync` sweep can mark it released later. This is eventual cleanup, not a cross-module atomic commit.
- **Customer Returns:** return/refund state and Inventory stock do not share a compensating workflow. Current code leaves stock unchanged through return request creation, inspection, and refund confirmation.

## Recommendations for product and technical follow-up

1. Define the return receiving event and condition vocabulary first: received/pending inspection, accepted for sale, quarantine, or damaged. Keep damaged quantities out of the sellable balance; do not infer physical receipt from refund approval.
2. Require every cancellation route that can restock paid goods to use a durable intent/receipt/retry path. Review the V2 endpoint gate and worker configuration through the approved operational process before changing deployment settings.
3. Serialize all order writers that can affect holds—payment, expiry, and manual status changes—with a common order lock and re-read. Test the manual status endpoint against the payment and expiry workers.
4. Use a common product-level serialization mechanism for negative adjustments, stocktakes, and reservations. Preserve the existing stocktake/adjustment ability to record physical truth, but report any active reservations displaced by the count.
5. Add database-enforced idempotency for the generic `RestockService` or retire that direct path in favor of the durable cancellation receipt. Add a test for two simultaneous identical operations and a failure after the Orders commit but before the Inventory commit.
6. Define and test the late-payment-after-expiry disposition before implementing financial compensation. This audit did not call payment APIs, register refunds, or modify customer balances.

## Verification and limits

Focused integration command:

```text
dotnet test Tests/Integration.Tests/Integration.Tests.csproj --no-restore --filter "FullyQualifiedName~ParallelInventoryTests|FullyQualifiedName~OrderExpiryIntegrationTests|FullyQualifiedName~OrderCancellationRestockDeliveryTests|FullyQualifiedName~OrderCancellationRestockWorkerConcurrencyTests|FullyQualifiedName~ReturnRequestFinancialIntegrationTests" --logger "console;verbosity=minimal"
```

Result: passed 20/20. The full solution suite was not rerun for this documentation-only audit. Source-level concurrency risks marked “not dynamically reproduced” are based on the observed read/write boundaries and test gaps; they are not presented as runtime reproductions. Effective production configuration and business decisions about return condition, late payment, and session/device scope were not inspected.
