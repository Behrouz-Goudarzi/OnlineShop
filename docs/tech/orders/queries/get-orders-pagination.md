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

## Response field consumers

The handler projects every `OrderListItem` field into the response. This map records current consumers found in the Storefront and BackOffice React source; “not found” means no consumer was found in those scoped client paths, not that the field is safe to remove from the API contract.

| Response field | BackOffice use | Storefront use |
| --- | --- | --- |
| `id` | Orders page row key, search, selection, and status/invoice actions; overview order link and row key. | Orders page row key, display, payment and invoice actions. |
| `customerName` | Orders page search and customer display; overview table. | Not present in the Storefront `OrderListItem` type; no consumer found in the Storefront order list. |
| `createdAt` | Orders page and overview date display; reports daily aggregation. | Orders page date display. |
| `status` | Orders page filter/status display and detail; overview status; reports status aggregation. | Orders page status display and pending-payment action condition. |
| `total` | Orders page and overview amount display; reports revenue aggregation. | Orders page amount display. |
| `lineCount` | Orders page item count. | Orders page item count. |
| `paymentChannelId` | No consumer found in scoped BackOffice order-list UI or reports. | Not present in the Storefront `OrderListItem` type; no consumer found. |
| `shippingMethodId` | Reports group orders by shipping method. | Not present in the Storefront `OrderListItem` type; no consumer found. |
| `shippingZoneId` | No consumer found in scoped BackOffice order-list UI or reports. | Not present in the Storefront `OrderListItem` type; no consumer found. |
| `deliverySlotId` | No consumer found in scoped BackOffice order-list UI or reports. | Not present in the Storefront `OrderListItem` type; no consumer found. |
| `shippingFee` | Orders detail display and reports shipping-method totals. | Not present in the Storefront `OrderListItem` type; no consumer found. |
| `currency` | Orders page and overview amount formatting; reports amount formatting. | Orders page amount formatting. |
| `OrderPage.items` | Orders, overview, and reports consume list rows. | Orders page consumes list rows. |
| `OrderPage.page` | No direct consumer found in scoped BackOffice list call sites. | Pagination component is driven by the current page state and `totalCount`; no direct read of response `page` found. |
| `OrderPage.pageSize` | No direct consumer found in scoped BackOffice list call sites. | No direct consumer found in the Storefront list call site. |
| `OrderPage.totalCount` | Reports labels its loaded order window against the total. | Pagination component uses total count. |

The client paths checked were `Presentations/backoffice.react/src/features/orders/OrdersPage.tsx`, `features/home/OverviewPage.tsx`, `features/reports/ReportsPage.tsx`, `features/reports/orderAnalytics.ts`, and `Presentations/WebApp.React/src/pages/OrdersPage.tsx`, together with each app's `OrderListItem`/`OrderPage` type and `listOrders` action. Fields marked with no consumer remain part of the server response contract unless a separate API change is approved and compatibility is assessed.
The pagination section above records existing behavior and does not change the endpoint, authorization, pagination, or persistence behavior.

## Cancellation token path

The current request token reaches both database-executing operations in the order-list query:

1. ASP.NET Core supplies `ct` to the `GET /api/orders` minimal API delegate in `GetOrdersEndpoint.cs`; the delegate passes it as the final argument to `GetOrdersHandler.HandleAsync`.
2. `GetOrdersHandler.HandleAsync` receives that value as `cancellationToken`.
3. Query construction (`db.Query<Order>()`, customer filtering, `OrderBy`/`ThenBy`, `Skip`/`Take`, and `SelectSummary`) composes an `IQueryable`; it does not execute database I/O.
4. `query.CountAsync(cancellationToken)` passes the token to the count query.
5. `SelectSummary()` in `Services/Orders/Orders/Features/Orders/OrderSummaryQuery.cs` builds a projection expression and does not execute I/O. The following `ToListAsync(cancellationToken)` materializes the page and passes the same token to the final query.
6. Mapping materialized rows to `OrderListItem` is synchronous in-memory work after the database calls finish. It has no separate I/O token; the page size is bounded to 100 by the handler.

If a non-BackOffice/Admin principal has no parseable customer ID, the handler returns an empty page before issuing either database query. This early return has no database operation to cancel.

`Tests/Integration.Tests/IdorAndMassAssignmentTests.cs` contains `A_customer_cannot_read_another_customers_order`, which exercises the customer's order list and ownership filtering. `Tests/Integration.Tests/AuthorizationMatrixTests.cs` contains `Every_endpoint_enforces_its_policy`, which covers the route's authorization policy. Neither test cancels an in-flight order-list request, and no dedicated cancellation test for `GetOrders` was found. The static token path is complete; cancellation behavior during the provider's active SQL command was not directly tested in this mission.
