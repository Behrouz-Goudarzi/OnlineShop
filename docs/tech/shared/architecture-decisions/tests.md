## 8. Tests and guardrails

Focused domain tests live in `Tests/Domain.Tests` and reference the service projects through `InternalsVisibleTo("OnlineShop.Domain.Tests")`.

Current verification: **28 passed, 0 failed** (run on 2026-11-11).

Covered invariants include:

- type-aware `ValueObject` equality;
- bundle must have at least one component;
- duplicate order product rejection and illegal status transitions;
- order payment lifecycle: pending payment, expiry guards, paid/refund transitions;
- cart weight-based minimum/increment/maximum, server pricing, and discount totals;
- journal entry must balance before posting;
- payment channel requires a valid name/account contract;
- comment rejects empty text;
- domain event dispatcher invokes registered handlers;
- weight quantity policy and currency behavior.

**Guardrail:** build the smallest relevant project/test first. The full solution build is not required for documentation-only changes.

---
