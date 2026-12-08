# `GET /api/orders` pagination behavior

This note records the behavior implemented by `GetOrdersEndpoint`, `GetOrdersHandler`, and `OrderPage`. It describes the current contract; it does not introduce a new limit or validation rule.

## Request defaults and normalization

The endpoint binds optional integer query parameters `page` and `pageSize`, with defaults of `1` and `20`. Before building the database query, the handler normalizes them as follows:

| Input | Effective value |
| --- | --- |
| `page` omitted | `1` |
| `page` less than `1` | `1` |
| `page` at least `1` | unchanged; there is no configured upper bound |
| `pageSize` omitted | `20` |
| `pageSize` less than `1` | `1` |
| `pageSize` from `1` through `100` | unchanged |
| `pageSize` greater than `100` | `100` |

These are clamps in the handler, not FluentValidation failures. For successfully bound integer inputs, the endpoint returns its normal `200 OK` response and the `OrderPage` body reports the effective `Page` and `PageSize` values. For example, `?page=0&pageSize=500` is processed as page 1 with page size 100; `?page=3&pageSize=0` is processed as page 3 with page size 1.

The database query applies `Skip((page - 1) * pageSize).Take(pageSize)`. `page` has no upper clamp in the current implementation. This note does not assert behavior for non-integer query values or extreme page numbers; those inputs are not covered by a dedicated test here.

## Authorization and ordering context

The endpoint requires `CustomerOrBackOffice`. BackOffice/Admin requests query all orders; other authorized customers are filtered to their own `CustomerId` before counting and paging. Rows are ordered by `CreatedAt` descending and then unique order `Id` descending before `Skip`/`Take`, so equal timestamps have a deterministic tie-breaker for a stable result set.

## Evidence

- `Services/Orders/Orders/Features/Orders/Queries/GetOrders/GetOrdersEndpoint.cs` defines the defaults and binds the query parameters.
- `Services/Orders/Orders/Features/Orders/Queries/GetOrders/GetOrdersHandler.cs` clamps the values, applies authorization-scoped filtering, counts, orders, and pages the database query.
- `Services/Orders/Orders/Features/Orders/Queries/GetOrders/GetOrdersResponse.cs` defines `OrderPage` with the effective `Page` and `PageSize` fields.

No endpoint, authorization, pagination, or persistence behavior was changed for this documentation entry.
