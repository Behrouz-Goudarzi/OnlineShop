---
title: Cancellation Financial Test Coverage
id: OS-174
date: 2026-12-09
status: Read-only coverage review
---

# Cancellation Financial Test Coverage

This document records the OS-174 read-only review of existing refund, wallet, Loyalty, adapter, and cancellation tests. “Gap” means that the reviewed test scope did not contain the stated assertion; it does not claim a test failure.

## Coverage identified in the OS-174 review

- **Generic refund without a return link:** the OS-174 review reported coverage showing a healthy order accepts a new BackOffice refund, and the return-evidence test distinguishes a manual refund with no `ReturnRequestId` from return-linked evidence (`Tests/Integration.Tests/ParallelPaymentTests.cs:1750-1764,1840-1932`).
- **Refund replay and concurrency:** sequential same-key replay, conflicting request reuse, a 24-hour replay, and concurrent same-key refund requests are covered (`Tests/Integration.Tests/ParallelPaymentTests.cs:2988-3163`).
- **Return refund behavior:** tests cover concurrent return requests, changed approved facts, and recovery after the Payments commit without a second financial call (`Tests/Integration.Tests/ParallelPaymentTests.cs:1939-2078`).
- **Wallet refund-credit idempotency:** concurrent same-ID credit and conflicting owner/amount reuse are covered (`Tests/Integration.Tests/ParallelPaymentTests.cs:2741-2779`).
- **Cancellation state behavior:** command tests cover atomicity and idempotent replay; HTTP tests cover retry of the same request intent and separate restock reporting (`Tests/Integration.Tests/OrderCancellationCommandTests.cs:23-122`; `Tests/Integration.Tests/OrderCancellationIdempotentHttpTests.cs:94-145`).

## Gaps identified in the review

1. **Cancellation financial boundary:** the reviewed cancellation tests do not assert that cancellation makes zero Payments, refund, or Loyalty calls, and do not link an `OrderCancellationOperation` to a Refund (`Tests/Integration.Tests/OrderCancellationCommandTests.cs:23-122,294-307`; `Tests/Integration.Tests/OrderCancellationIdempotentHttpTests.cs:38-145`).
2. **Loyalty clawback:** no direct successful clawback, idempotency, or invalid-return-ID test was identified. Existing selected return tests include snapshots for unchanged Loyalty state in no-evidence or failure cases (`Tests/Integration.Tests/ParallelPaymentTests.cs:1795-1837,2074-2078,4037-4044`).
3. **Return adapter mismatches:** no explicit test was identified for an invalid `ReturnRequestId` or order, customer, or currency mismatch through the adapter. The adapter's validation is visible in `Services/Payments/Payments/Features/Refunds/ReturnRefundsService.cs:16-39`; the reviewed linked-return tests cover valid linkage and changed approved facts (`Tests/Integration.Tests/ParallelPaymentTests.cs:1840-1932,1980-2016`).

## Scope note

This is a source and test coverage inventory, not a new test run. The coverage summary above records the OS-174 review; no tests were run for this documentation task. The presence of generic refund and Returns tests does not establish cancellation-specific financial behavior (`Tests/Integration.Tests/ParallelPaymentTests.cs:1750-1764,1840-2078`; cancellation test ranges above). No production API or financial operation was called during the OS-174 review.
