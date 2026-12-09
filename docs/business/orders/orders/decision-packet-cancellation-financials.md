---
title: Cancellation Financials Decision Packet v2
id: OS-175
date: 2026-12-09
status: Awaiting product-owner decisions
---

# Cancellation Financials Decision Packet v2

This packet consolidates the existing cancellation, Payments, Loyalty, test, and operational evidence for product-owner review. It records options and consequences without selecting a business policy.

## 1. Executive summary

- The documented post-payment, pre-shipping cancellation flow assigns the refund request to an operator and marks the scenario `Partial`; its customer message says the money returned to the wallet. The documents do not establish whether that message describes a completed credit or a pending obligation (OS-166 Phase 2-b source conversation; `docs/business/shared/challenges/orders-and-fulfilment.md:15,18`).
- The existing cancellation handlers perform cancellation and restock work but do not call Payments or Loyalty (OS-166 Phase 1 source conversation; `Services/Orders/Orders/Features/Orders/Fulfilment/CancelOrderLinesEndpoint.cs:35-61`, `Services/Orders/Orders/Features/Orders/Commands/CancelOrderLines/CancelOrderLinesCommandHandler.cs:32-37,97-110`, `Services/Orders/Orders/Features/Orders/Commands/CancelOrderLines/DeliverOrderCancellationRestockHandler.cs:20-24,46-48,71-87`).
- A generic refund path exists without a `ReturnRequestId`, and the OS-174 audit found generic refund, replay, and concurrency coverage. The cancellation-to-refund connection, cancellation-specific financial assertions, and direct cancellation clawback remain untested (OS-173 and OS-174 source conversations; test references in Sections 2 and 4).
- The durable cancellation endpoint is conditional and defaults off in code. The checked API appsettings enable the restock worker, but deployment overrides and effective runtime values were not inspected (`docs/business/orders/orders/operations.md:9-15,19-28`).

## 2. Current state (as-is)

### Operational gates

| Gate | Configuration key | Code default | Checked repository configuration | Scope limit |
| --- | --- | --- | --- | --- |
| Durable cancellation endpoint | `Orders:EnableIdempotentPartialCancellationEndpoint` | `false` | Not set in the checked API appsettings; therefore off unless an external provider overrides it | Effective deployment configuration was not inspected. |
| Cancellation restock worker | `Orders:CancellationRestockWorker:Enabled` | `false` | `true` in `Presentations/Api/appsettings.json` and `Presentations/Api/appsettings.Development.json` | Runtime overrides were not inspected. |

The endpoint and worker are independently gated. When the endpoint is off, its v2 route is not mapped; the worker may still process already-persisted eligible operations. When the endpoint is on, the request performs synchronous delivery; autonomous retry depends on the worker gate (`docs/business/orders/orders/operations.md:19-28,34-48`). These repository values do not establish the effective settings of a running deployment (`operations.md:11-15,52-57`).

### Financial contracts

| Contract/path | Current identity and behavior | Cancellation relevance and limit |
| --- | --- | --- |
| Generic Payments refund | `POST /api/payments/refunds` calls `RefundService.RefundAsync` without a `ReturnRequestId`; the persisted Refund has an optional return link. Same-key replay checks the registered request identity (OS-173 source conversation; `Services/Payments/Payments/Features/Refunds/RefundEndpoints.cs:23-28,31-52`, `Services/Payments/Payments/Features/Refunds/RefundService.cs:45-64,381-399`, `Services/Payments/Payments/Domain/Refunds/Refund.cs:14-25,39-56`). | A generic path exists, but the cancellation handlers do not register or consume its evidence (OS-166 Phase 1 source conversation; cancellation handler references above). |
| Returns-to-Payments adapter | `ReturnRefundsService` registers a refund with both the return identity and idempotency key; validation ties the return, order, customer, payment, currency, and amount together (OS-173 source conversation; `Services/Payments/Payments/Features/Refunds/ReturnRefundsService.cs:13-45`). | It is return-specific. The OS-174 audit found no explicit adapter test for invalid return identity or order/customer/currency mismatch. |
| `IPaymentRefundWallet` | `CreditAsync` and `FindAsync` use a Payments Refund ID as the identity (OS-166 Phase 1 and OS-173 source conversations; `Shared/Shared/Contracts/IPaymentRefundWallet.cs:7-24`). | It represents wallet credit/evidence for a registered refund, not a cancellation refund-registration contract. |
| `ILoyaltyService` | `ClawbackOnReturnAsync` uses `ReturnId`; the implementation derives `return:{returnId}` as its idempotency key (OS-166 Phase 1 and OS-173 source conversations; `Shared/Shared/Contracts/ILoyaltyService.cs:6-18`, `Services/Loyalty/Loyalty/Features/LoyaltyClub/LoyaltyService.cs:45-63`). | No cancellation-specific clawback identity or method was found in the reviewed contract. |

### Test coverage

| Capability | Existing coverage | Evidence |
| --- | --- | --- |
| Generic refund without a return link | Yes: a healthy order accepts a new backoffice refund; an unrelated manual refund is persisted with `ReturnRequestId == null`. | OS-174 source conversation; `Tests/Integration.Tests/ParallelPaymentTests.cs:1750-1764,1840-1932`. |
| Generic refund replay and concurrency | Yes: sequential replay, conflicting key reuse, replay after 24 hours, and concurrent same-key requests are covered. | OS-174 source conversation; `Tests/Integration.Tests/ParallelPaymentTests.cs:2988-3163`. The tested period does not prove indefinite retention. |
| Returns-to-Payments | Yes: linked evidence, concurrent requests, changed approved facts, and recovery after Payments commit are covered. | OS-174 source conversation; `Tests/Integration.Tests/ParallelPaymentTests.cs:1840-2078`. |
| Wallet refund credit | Yes: concurrent same-key credit and conflicting owner/amount reuse are covered. | OS-174 source conversation; `Tests/Integration.Tests/ParallelPaymentTests.cs:2741-2779`. Empty or invalid refund ID coverage was not found. |
| Loyalty clawback | No direct successful clawback, idempotency, or invalid `ReturnId` test was found. Snapshot assertions cover unchanged state in selected failed or no-evidence return cases. | OS-174 source conversation; `Tests/Integration.Tests/ParallelPaymentTests.cs:1795-1837,2074-2078,4037-4044`. |
| Cancellation financial boundary | No explicit assertion that cancellation makes zero Payments/Refund/Loyalty calls, and no test connecting `OrderCancellationOperation` to a Refund was found. | OS-174 source conversation; `Tests/Integration.Tests/OrderCancellationCommandTests.cs:23-122,294-307`, `Tests/Integration.Tests/OrderCancellationIdempotentHttpTests.cs:38-145`. |

## 3. Product-owner questions and known options

No option below is preferred by this packet. Where the prior analysis did not establish options, this packet marks that evidence gap instead of inventing business policy.

### 1. Should a post-payment cancellation refund remain operator-triggered or become automatic?

- **Option A — Keep the separate operator-triggered request.** This preserves the documented operator step; the separate action can be delayed or omitted. The generic refund endpoint is tested, but cancellation-to-refund linkage is not (OS-166 Phase 2-b and OS-174 source conversations; `orders-and-fulfilment.md:15`; `Tests/Integration.Tests/ParallelPaymentTests.cs:1750-1764,3136-3163`).
- **Option B — Initiate/register the refund automatically after an eligible cancellation.** This removes dependence on the separate operator step; the exact amount, destination, and duplicate/recovery behavior would need a product decision. D-08’s automatic refund rule covers the distinct late-payment/no-stock case and does not decide cancellation automation (OS-166 Phase 2-b source conversation; `docs/business/shared/decisions.md:16`).
- **Gate/test effect:** the v2 route defaults off and the restock worker has a separate gate (`operations.md:9-15,19-28`). Existing refund tests do not verify the cancellation connection (OS-174 source conversation; `Tests/Integration.Tests/ParallelPaymentTests.cs:3136-3163`).

### 2. Should Loyalty points attributable to cancelled and refunded lines be clawed back?

- **Option A — Keep points already earned after cancellation.** This preserves current behavior; points may remain attributable to value that was refunded.
- **Option B — Claw back points attributable to cancelled/refunded lines.** This aligns points with the refunded amount; handling points already spent and duplicate clawback remains unresolved.
- The existing Loyalty API is return-linked, not cancellation-linked, and direct successful/idempotent clawback tests were not found (OS-166 Phase 2-b, OS-173, and OS-174 source conversations; `Shared/Shared/Contracts/ILoyaltyService.cs:15-16`, `Services/Loyalty/Loyalty/Features/LoyaltyClub/LoyaltyService.cs:45-63`; test evidence in Section 2).
- **Dependent open detail:** OS-166 separately asked what happens to points already spent if clawback is selected. The existing return rule describes proportional restoration for returned lines, but no cancellation rule or options were established (`docs/business/shared/decisions.md:15,57`, as cited in the OS-166 Phase 2-b source conversation).
- **Gate/test effect:** the cancellation endpoint and worker gates do not define a Loyalty policy (`operations.md:19-28`). The current tests do not establish cancellation clawback behavior (OS-174 source conversation; `Tests/Integration.Tests/ParallelPaymentTests.cs:1795-1837,4037-4044`).

### 3. What refund destination should apply to cancellation?

- **Option A — Wallet.** The cancellation scenario’s customer message names the wallet, while the documented operator refund action does not establish that a credit has completed (OS-166 Phase 2-b source conversation; `orders-and-fulfilment.md:15`).
- **Option B — Original gateway.** The generic refund path accepts a destination, but no inspected cancellation rule selects the original gateway (OS-173 source conversation; `Services/Payments/Payments/Features/Refunds/RefundEndpoints.cs:11,31-52`).
- D-06 sets a destination rule for inspected Returns only; it does not decide cancellation destination (`docs/business/shared/decisions.md:14`, as cited in the OS-166 Phase 2-b source conversation). Generic wallet/gateway requests are tested, but cancellation destination is not (OS-174 source conversation; `Tests/Integration.Tests/ParallelPaymentTests.cs:1750-1764,2741-2779`).

### 4. What reporting behavior should apply to cancellation refunds?

OS-173 marks reporting as unresolved. The available OS-166/173/174 evidence does not define reporting fields, audience, or presentation options. Those options are **not established** here; no reporting policy is inferred. The cancellation tests reviewed in OS-174 do not assert a reporting outcome (source conversation; `Tests/Integration.Tests/OrderCancellationCommandTests.cs:23-122,294-307`).

### 5. Should the customer-facing message claim wallet credit has completed or say refund processing is pending?

- **Option A — Keep the completed-credit wording.** It matches the current message but conflicts with the same scenario’s `Partial` status and separate operator refund step.
- **Option B — Use pending-processing wording.** It describes the documented separate operator step, while leaving the eventual refund destination unresolved.
- The source evidence is the message and status in `orders-and-fulfilment.md:15` (OS-166 Phase 2-b source conversation). No test for this customer-message/status consistency was identified in OS-174.

## 4. Documented gaps

| Gap | Evidence | What remains unspecified |
| --- | --- | --- |
| Refund after paid cancellation | The scenario says money is to be refunded and assigns a separate operator step (`orders-and-fulfilment.md:15,18`; OS-166 Phase 2-b source conversation). | Whether initiation is manual or automatic, plus cancellation-specific amount/destination/recovery policy. |
| Cancellation Loyalty clawback | Points are earned after payment settlement, while the available clawback method is tied to `ReturnId` (`Services/Loyalty/Loyalty/Features/LoyaltyClub/LoyaltyService.cs:20-42,45-63`; OS-166 Phase 1 source conversation). | Whether cancellation clawback applies and how spent points are handled. |
| Cancellation-specific financial identity | Generic Payments Refund identity is idempotency key plus order, with optional `ReturnRequestId`; no cancellation-operation link was identified (OS-173 source conversation; `Refund.cs:14-25,39-56`). | Whether a cancellation operation is financially linked and how replay/reconciliation is represented. |
| Test assertions at the cancellation boundary | No zero-financial-call assertion, operation-to-refund linkage, direct successful clawback, or clawback idempotency test was found (OS-174 source conversation; Section 2). | Those behaviors are not protected by the reviewed cancellation tests. |
| Customer reporting | The wallet-completed message conflicts with the operator step and `Partial` status (`orders-and-fulfilment.md:15`; OS-166 Phase 2-b source conversation). | Whether the message describes a completed credit or pending processing, and what reporting is required. |
| Refund-key retention | OS-173/174 did not establish a retention or cleanup policy; replay after 24 hours only proves that tested case (OS-173 and OS-174 source conversations; `Tests/Integration.Tests/ParallelPaymentTests.cs:3084-3134`). | Retention duration and cleanup behavior. |

## 5. Activation risks

- **Test risk:** the generic refund path has meaningful coverage, but the cancellation-to-refund boundary has no direct test evidence; cancellation financial non-invocation and operation/refund linkage are not asserted (OS-174 source conversation; `Tests/Integration.Tests/OrderCancellationCommandTests.cs:23-122,294-307`).
- **Loyalty risk:** direct cancellation clawback has neither an identified contract nor direct successful/idempotency test coverage (OS-173 and OS-174 source conversations; `Shared/Shared/Contracts/ILoyaltyService.cs:15-16`, `Services/Loyalty/Loyalty/Features/LoyaltyClub/LoyaltyService.cs:45-63`).
- **Operational risk:** the repository settings show a worker enabled and the v2 endpoint absent from appsettings with a false code default. Runtime overrides were not checked; the repository cannot establish live state (`operations.md:9-15,52-57`).
- **Reporting risk:** the customer message can be read as completed wallet credit while the scenario leaves the refund as an operator action and `Partial` (`orders-and-fulfilment.md:15`; OS-166 Phase 2-b source conversation).
- **Evidence limit:** these audits are repository/source reviews. They do not establish deployment configuration, live behavior, or financial outcomes.

## 6. Open decisions and evidence limits

The five questions in Section 3 remain with the product owner. The already-spent-points question from OS-166 remains a dependent detail under Question 2. OS-173 and OS-174 also leave refund-key retention unspecified; that is recorded as a separate unresolved policy question, not answered by the 24-hour replay test. OS-173/174 were delivered in the Astra source conversation and are not listed in the current `docs/business/orders/README.md` module index; that pre-existing stale-index debt is outside OS-175. OS-166 source references to the challenge documents are preserved as source-conversation citations because the current shared module index does not list the challenges feature.

## 7. References

- **OS-166 Phase 1 and Phase 2-b — source conversation, not indexed as repository reports.** The captured source references include `docs/business/shared/challenges/orders-and-fulfilment.md:15-18`, `docs/business/shared/challenges/returns-and-refunds.md:5-9,15-25`, `docs/business/shared/decisions.md:14-16,57`, cancellation and Loyalty code paths listed above, and the five product-owner questions.
- **OS-172 — repository runbook:** `docs/business/orders/orders/operations.md` (indexed by `docs/business/orders/orders/README.md`).
- **OS-173 — contract analysis, source conversation, not yet indexed in the module index.** Captured code references: `Services/Payments/Payments/Features/Refunds/RefundEndpoints.cs:23-28,31-52`; `Services/Payments/Payments/Features/Refunds/RefundService.cs:45-64,381-399`; `Services/Payments/Payments/Domain/Refunds/Refund.cs:14-25,39-56`; `Services/Payments/Payments/Features/Refunds/ReturnRefundsService.cs:13-45`; `Shared/Shared/Contracts/IPaymentRefundWallet.cs:7-24`; `Shared/Shared/Contracts/ILoyaltyService.cs:6-18`; `Services/Loyalty/Loyalty/Features/LoyaltyClub/LoyaltyService.cs:45-63`.
- **OS-174 — test coverage analysis, source conversation, not yet indexed in the module index.** Captured test references are listed in Sections 2-5. No CI, test, or build result is claimed by this packet.
- **Index chain reviewed:** `docs/README.md` → `docs/business/README.md` → `docs/business/orders/README.md` → `docs/business/orders/orders/README.md`. The current module index does not list OS-166/172/173/174 audit reports. Only the new OS-175 packet is indexed by this change.
