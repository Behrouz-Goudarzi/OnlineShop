# D-53: Keep the POS sale transaction inside the POS database

## Status
Accepted

## Decision
Recording a POS sale, assigning its terminal receipt number, storing payment allocations, and updating the cashier shift's expected cash happen in one POS database transaction. The POS module does not write directly to Orders, Inventory, Payments, or Accounting persistence.

## Context
The API configures POS, Orders, Inventory, Payments, and Accounting with separate database connections. A sale therefore cannot share a local SQL transaction with those modules. Direct cross-module persistence would bypass ownership boundaries, while an untracked multi-database sequence could leave stock, accounting, and receipts inconsistent after a partial failure.

## Consequences
The POS sale is durably recorded and safely retryable with its idempotency key, but it is not yet reflected as an Orders aggregate, inventory movement, gateway settlement, or accounting journal entry. Completing those integrations requires an explicit coordination contract and recovery behavior across the databases.
