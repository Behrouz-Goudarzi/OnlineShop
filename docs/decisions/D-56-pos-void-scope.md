# D-56: Limit POS voids to cash-only sales in the active shift

## Status
Accepted

## Decision
Only a Supervisor or Admin may void a POS sale. The endpoint requires a reason and permits a full cash refund only for an all-cash sale in the same open shift. It reduces the shift's expected cash and records the action through the existing `IAuditWriter` contract.

## Context
The POS database has no payment-provider transaction reference for card-terminal or welfare tenders, and the payment refund contract is tied to online orders. The Audit module has a public writer contract that logs failures without failing the business request (D-19). The app also keeps POS shifts and sales in a database separate from payment, accounting, inventory, and audit databases.

## Consequences
Card, welfare, and mixed-tender voids remain unavailable until POS payment references and refund contracts exist. Voids are limited to the open shift so the cash drawer can be reconciled immediately. Audit recording follows the existing best-effort behavior and is not part of the POS SQL transaction.
