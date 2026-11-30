# D-57: Inventory stocktake records and ledger corrections

## Decision

A stocktake is submitted as one counted quantity per product for one stock location. The service captures the current ledger balance, stores both the system and physical quantities, and appends the difference as an inventory adjustment in the same transaction. The stocktake record remains the audit trail for that correction.

The operation serializes counts for the same product and location with a transaction-owned SQL Server application lock. Negative counts, duplicate products, an empty reference, and unknown locations are rejected. A count cannot drive stock below zero.

## Reason

Replacing or editing ledger balances would erase the movement history. A stocktake must preserve the prior balance, the observed count, and the resulting movement. A serializable SQL transaction protects the balance read and its correction from overlapping ledger writes; the application lock also orders concurrent stocktakes for each product and location.

## Scope

This adds stocktake recording and history to the existing Inventory module and uses its `StockLedgerEntries` for balance changes. It does not add lots/expiry, purchase orders separate from the existing purchase receipt flow, average-cost accounting, or financial statements beyond the existing journal and trial-balance features. Those remain separate work.
