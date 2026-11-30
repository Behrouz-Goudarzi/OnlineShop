# D-51: Offline POS sales may create negative stock

## Status
Accepted

## Decision
An offline POS sale is accepted after its idempotent replay check even when the current server stock is insufficient. Synchronization records the sale and a corresponding negative-stock adjustment for review. Online sales continue to enforce available stock.

## Context
The physical shop must be able to finish a sale during a network outage. Rejecting queued sales at synchronization would lose completed counter transactions. The inventory variance therefore remains visible and auditable instead of silently preventing the sale.

## Consequences
The POS sale synchronization handler must be idempotent, and the adjustment must identify the sale and cashier. This decision does not authorize negative stock in online checkout or general inventory adjustments.
