---
title: Cancellation Financial Analysis
id: OS-166
date: 2026-12-09
status: Awaiting product-owner decisions
---

# Cancellation Financial Analysis

This document records the OS-166 repository and source-conversation analysis. It summarizes current evidence and open product questions; it does not choose a financial policy.

## Findings

- The documented paid, pre-shipment cancellation flow says the refund is a separate operator step through `POST /api/payments/refunds`. Its scenario is marked `Partial`, while the customer message says the amount returned to the wallet. The documentation does not establish whether that wording means a completed credit or a pending refund (`docs/business/shared/challenges/orders-and-fulfilment.md:15,18`).
- Shipped goods are excluded from direct cancellation and must use the Returns flow (`docs/business/shared/challenges/orders-and-fulfilment.md:16-17`). The Returns scenarios define proportional refunds and a points clawback case, including treatment of already-spent points (`docs/business/shared/challenges/returns-and-refunds.md:5-9,23`).
- Cancellation code handles cancellation and restock; the reviewed handlers do not call Payments or Loyalty (`Services/Orders/Orders/Features/Orders/Fulfilment/CancelOrderLinesEndpoint.cs:35-61`; `Services/Orders/Orders/Features/Orders/Commands/CancelOrderLines/CancelOrderLinesCommandHandler.cs:32-37,97-110`; `Services/Orders/Orders/Features/Orders/Commands/CancelOrderLines/DeliverOrderCancellationRestockHandler.cs:20-24,46-48,71-87`).
- Points are awarded after payment settlement. The available clawback contract and implementation are tied to a return ID (`Services/Loyalty/Loyalty/Features/LoyaltyClub/LoyaltyService.cs:20-42,45-63`; `Shared/Shared/Contracts/ILoyaltyService.cs:12-16`).
- The durable cancellation endpoint exists behind a configuration gate that defaults off; the restock worker has a separate gate (`docs/business/orders/orders/operations.md:9-15,19-28`). The repository does not establish effective deployment overrides (`docs/business/orders/orders/operations.md:11-15,52-53`).

## Product-owner questions

All five questions remain open in the OS-166 analysis. The following are questions, not recommendations:

1. Should a paid, pre-shipment cancellation leave refund initiation as a separate operator action or initiate it automatically? The current scenario describes the operator step (`docs/business/shared/challenges/orders-and-fulfilment.md:15,18`).
2. Should Loyalty points attributable to canceled and refunded lines be clawed back? Cancellation documentation does not define this; the existing clawback API is return-linked (`docs/business/shared/challenges/orders-and-fulfilment.md:15`; `Shared/Shared/Contracts/ILoyaltyService.cs:15-16`).
3. If clawback applies, how should points already spent be handled? The existing Returns scenario specifies proportional restoration for spent points, but the cancellation scenario does not (`docs/business/shared/challenges/returns-and-refunds.md:23`; `docs/business/shared/challenges/orders-and-fulfilment.md:15`).
4. Which destination should apply to a cancellation refund: wallet or original payment gateway? The cancellation scenario names the wallet in its message, while the generic refund endpoint accepts a destination and no reviewed cancellation rule selects one (`docs/business/shared/challenges/orders-and-fulfilment.md:15`; `Services/Payments/Payments/Features/Refunds/RefundEndpoints.cs:31-52`).
5. Should the customer message state that wallet credit completed or that refund processing is pending? The current message says the amount returned while the scenario remains `Partial` and assigns refund through an operator step (`docs/business/shared/challenges/orders-and-fulfilment.md:15`).

## Evidence limits

These findings are based on repository documents and source review. They do not establish live configuration, financial outcomes, or a product decision. The current decision packet records the same open questions and supporting evidence (`docs/business/orders/orders/decision-packet-cancellation-financials.md:34-38,65-103`).
