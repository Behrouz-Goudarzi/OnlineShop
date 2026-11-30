# D-55: Scope held baskets to an open cashier shift

## Status
Accepted

## Decision
A held basket belongs to the cashier and shift that created it. It can be resumed once, only while that shift remains open. A shift cannot close while it still has unresolved held baskets.

## Context
The roadmap asks for hold/resume but does not define whether baskets survive shift closure or move between cashiers. A shift-scoped lifecycle avoids transferring a partially priced basket to another cashier and keeps shift reporting understandable.

## Consequences
If a cashier no longer wants a held basket, they resume it and remove its lines before closing the shift. Resumed product prices are re-quoted by the server before sale; persisted display prices are informational only.
