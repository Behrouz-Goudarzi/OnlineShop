---
title: Cancellation Refund and Loyalty Contract Analysis
id: OS-173
date: 2026-12-09
status: Analysis recorded; cancellation policy open
---

# Cancellation Refund and Loyalty Contract Analysis

This document records the OS-173 contract review. It describes the current module boundaries and the cancellation-specific contract gap without prescribing a new contract or business policy.

## Generic Payments refund path

The BackOffice `POST /api/payments/refunds` endpoint calls `RefundService.RefundAsync` with order, amount, destination, reason, currency, and idempotency key (`Services/Payments/Payments/Features/Refunds/RefundEndpoints.cs:23-28,31-52`). The direct refund path registers the refund with a null return ID (`Services/Payments/Payments/Features/Refunds/RefundService.cs:45-55`). A persisted refund's `ReturnRequestId` is optional (`Services/Payments/Payments/Domain/Refunds/Refund.cs:14-25,39-56`). This makes a generic refund path technically available; the reviewed cancellation handlers do not invoke or link to it (`Services/Orders/Orders/Features/Orders/Fulfilment/CancelOrderLinesEndpoint.cs:35-61`; `Services/Orders/Orders/Features/Orders/Commands/CancelOrderLines/CancelOrderLinesCommandHandler.cs:32-37,97-110`).

## Return-specific adapter

`ReturnRefundsService` requires a return ID and idempotency key, checks the order/customer and settled payment, validates destination, currency, and amount, then registers the refund with the return ID (`Services/Payments/Payments/Features/Refunds/ReturnRefundsService.cs:13-45`). This adapter expresses a Returns-owned flow; its contract is not a cancellation-operation contract.

## Wallet identity

`IPaymentRefundWallet.CreditAsync` and its evidence reader `FindAsync` use the Payments refund ID as the identity (`Shared/Shared/Contracts/IPaymentRefundWallet.cs:7-24`). The interface therefore describes credit/evidence for an already identified Payments refund, not registration of a cancellation refund.

## Loyalty contract gap

`ILoyaltyService` exposes `ClawbackOnReturnAsync` with a return ID and has no cancellation-specific clawback method (`Shared/Shared/Contracts/ILoyaltyService.cs:6-18`). The implementation derives its idempotency key from `return:{returnId}` (`Services/Loyalty/Loyalty/Features/LoyaltyClub/LoyaltyService.cs:45-63`). The reviewed contract therefore has no cancellation identity for a clawback. Whether cancellation should cause a clawback remains a product decision (`docs/business/orders/orders/decision-packet-cancellation-financials.md:87-91`).

## Unresolved contract evidence

The OS-173 review did not establish a retention or cleanup policy for refund idempotency records. A replay test covering 24 hours is evidence for that tested period only (`Tests/Integration.Tests/ParallelPaymentTests.cs:3084-3134`). No new retention behavior or contract is inferred here.
