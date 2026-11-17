> Source: `.opencode/knowledge/session-orders.md`, moved 2026-11-12 because architecture
> decisions are business knowledge. Content unchanged.

# Session Architectural State — DDD / Rich Domain

- **Date:** 2026-11-11
- **Scope:** Catalog, Orders, Cart, Engagement, Payments, Accounting, Inventory, API composition, Storefront/BackOffice contracts
- **Status:** Final approved decisions, reflected in the implementation
- **Supersedes:** client-supplied order pricing, anemic Engagement entities, string-based Catalog discriminators, grouped Cart/Inventory endpoint files, component-only `ValueObject` equality

---

## 1. Governing decisions

| ID | Decision | Consequence |
|---|---|---|
| D1 | `ValueObject` equality is type-aware | Two different value-object types with identical components are never equal |
| D2 | Aggregates own domain events; `EfDbContext` dispatches them after a successful save | Events are dispatched only after a successful local save; no outbox/event bus was introduced |
| D3 | Commerce prices are server-authoritative | Orders and Cart resolve product name, price, discount tiers, and quantity policy from Catalog snapshots; client price/name are not accepted |
| D4 | Catalog is the reference Rich Domain implementation | Other bounded contexts follow its aggregate-first structure, feature slices, and persistence conventions |
| D5 | One bounded context per service project | Each service owns its domain, features, `DbContext`, EF configurations, and migrations |
| D6 | One vertical slice per operation | Command/query, handler, request/response, validator, and endpoint live together |
| D7 | Strongly typed IDs at aggregate boundaries | Orders, Cart, Payments, Accounting, Engagement, Inventory, and Catalog use record-struct IDs instead of raw `Guid` in domain APIs |
| D8 | Domain `Enumeration` instances are the only valid discriminator values | Static instances are used for comparison; string input is resolved once at the boundary via `Enumeration.FromName` |
| D9 | No MediatR, generic repository, or custom mediator | Minimal API endpoints call static application handlers directly |
| D10 | Cross-module integration uses public contracts or ID-only references | No service references another service's domain or persistence project |
| D11 | UI hosts are anti-corruption boundaries | Storefront/BackOffice clients map HTTP DTOs; no host or backend domain type leaks into the other side |
| D12 | Validation is layered, not duplicated as business logic | Request shape is validated by FluentValidation; invariants remain in aggregates/value objects |

---
