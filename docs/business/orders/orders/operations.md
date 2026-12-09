# Order cancellation gates operations runbook

Scope: current configuration and runtime behavior of the idempotent cancellation endpoint and its restock worker. This document records the existing implementation; it does not authorize changing either setting.

Last updated: 2026-12-09

## 1. Current configuration

| Gate | Configuration key | Code default | `Presentations/Api/appsettings.json` | `Presentations/Api/appsettings.Development.json` | Repository configuration result |
| --- | --- | --- | --- | --- | --- |
| V2 endpoint | `Orders:EnableIdempotentPartialCancellationEndpoint` | `false` (`OrdersOptions.cs:19-20`) | Not set | Not set | Off unless an external configuration provider overrides it; deployment overrides were not inspected. |
| Restock worker | `Orders:CancellationRestockWorker:Enabled` | `false` (`OrdersOptions.cs:28-35`) | `true` (`appsettings.json:2-5`) | `true` (`appsettings.Development.json:42-48`) | On in both checked host settings files; runtime overrides were not inspected. |

The `Services/Orders/Orders` module contains no `appsettings*.json` files. No `appsettings.Production.json` exists under `Presentations/Api`; the repository has the shared `appsettings.json` and the development override. These are file values, not confirmation of the effective settings in a running deployment (`Tests/Integration.Tests/OrderCancellationRestockDeliveryTests.cs:345-353`).

## 2. Behavior for each gate combination

The matrix describes the V2 durable route at `POST /api/v2/orders/{orderId}/cancel-lines`. The legacy `POST /api/orders/{orderId}/cancel-lines` route is registered separately and is not controlled by these two settings (`Features/OrdersEndpointRegistration.cs:21-32`; `Fulfilment/CancelOrderLinesEndpoint.cs:27-32`).

| V2 endpoint | Worker | V2 route | Synchronous delivery | Autonomous retry | Result seen by a V2 caller |
| --- | --- | --- | --- | --- | --- |
| Off | Off | Not mapped | No V2 request can run; the legacy route remains available | No durable worker retry | No V2 response. Legacy-route responses follow its separate handler. |
| Off | On | Not mapped | No V2 request can run; the legacy route remains available | Yes, for eligible durable operations already persisted | No V2 response. The worker processes persisted operations without a new V2 request. |
| On | Off | Mapped | Yes; the endpoint invokes the delivery handler before responding | No autonomous worker retry | `200` when confirmed/already confirmed; `409` when blocked; `202 restock_pending` for retryable or thrown delivery failures, with same-key/body retry instructions. |
| On | On | Mapped | Yes; the endpoint invokes the delivery handler before responding | Yes, for eligible pending operations after the configured age/backoff | The first synchronous result is still returned (`200`, `409`, or `202`); the worker retries eligible pending work separately. |

Evidence: endpoint mapping is conditional on the V2 option (`Services/Orders/Orders/Features/OrdersEndpointRegistration.cs:30-32`). The V2 endpoint calls `deliveryHandler.HandleAsync` inline (`Services/Orders/Orders/Features/Orders/Commands/CancelOrderLines/IdempotentCancelOrderLinesEndpoint.cs:63-68`), returns `200` for confirmed, `409` for blocked, and otherwise `202 restock_pending` with retry instructions (`Services/Orders/Orders/Features/Orders/Commands/CancelOrderLines/IdempotentCancelOrderLinesEndpoint.cs:78-100`). The worker exits without dispatch when disabled (`Services/Orders/Orders/Features/Orders/OrderCancellationRestockWorker.cs:38-43`) and selects eligible pending operation IDs when enabled (`Services/Orders/Orders/Features/Orders/OrderCancellationRestockWorker.cs:69-90`).

## 3. Enabling the V2 endpoint

The endpoint setting is read from the `Orders` section by Orders registration (`Services/Orders/Orders/Registration.cs:34-49`). Add `EnableIdempotentPartialCancellationEndpoint: true` to the host configuration under `Orders`; the route is mapped only when the bound option is true (`Services/Orders/Orders/OrdersOptions.cs:8, 19-20`; `Services/Orders/Orders/Features/OrdersEndpointRegistration.cs:30-32`). The checked host files are `Presentations/Api/appsettings.json` and `Presentations/Api/appsettings.Development.json`.

Route registration happens when endpoint mappings are built, and the worker captures its settings when constructed (`Services/Orders/Orders/Features/OrdersEndpointRegistration.cs:19-32`; `Services/Orders/Orders/Features/Orders/OrderCancellationRestockWorker.cs:19-27`). Apply appsettings changes with an application restart so the new configuration is bound and routes are mapped again. No runtime feature-flag client or live route toggle appears in the inspected code. The host-level configuration provider that may override appsettings in a deployment was not verified.

## 4. Risks and operational notes

- Enabling the endpoint while the worker is disabled still permits the synchronous restock attempt. Retryable failures return `202 restock_pending`; without the worker there is no autonomous retry, so the same request must be retried with the same idempotency key and body (`Services/Orders/Orders/Features/Orders/Commands/CancelOrderLines/IdempotentCancelOrderLinesEndpoint.cs:63-76, 91-100`; `Services/Orders/Orders/Features/Orders/OrderCancellationRestockWorker.cs:38-43`).
- Disabling the worker stops autonomous dispatch. Pending operations remain unconfirmed until another delivery attempt occurs; when disabled, `ExecuteAsync` returns before starting its periodic sweep (`Services/Orders/Orders/Features/Orders/OrderCancellationRestockWorker.cs:27-29, 38-43`).
- There is no runtime feature flag in the inspected implementation. Changing the endpoint gate requires host configuration reload through restart to remap the route; this is not an instant rollback control (`Services/Orders/Orders/Registration.cs:34-49`; `Services/Orders/Orders/Features/OrdersEndpointRegistration.cs:30-32`).
- The two gates are independent. With the endpoint off and worker on, the worker can process previously persisted pending operations, while no new V2 request is accepted. The reviewed code shows different reachability and retry behavior; it does not establish data corruption from either combination (`Services/Orders/Orders/Features/OrdersEndpointRegistration.cs:30-32`; `Services/Orders/Orders/Features/Orders/OrderCancellationRestockWorker.cs:69-102`).

## 5. References

- `Services/Orders/Orders/OrdersOptions.cs:8, 19-35` — setting names and defaults.
- `Services/Orders/Orders/Registration.cs:34-57` — configuration binding and hosted worker registration.
- `Services/Orders/Orders/Features/OrdersEndpointRegistration.cs:19-34` — conditional V2 route mapping.
- `Services/Orders/Orders/Features/Orders/Commands/CancelOrderLines/IdempotentCancelOrderLinesEndpoint.cs:19-32, 63-100` — route, synchronous delivery and caller responses.
- `Services/Orders/Orders/Features/Orders/OrderCancellationRestockWorker.cs:19-29, 38-43, 69-102` — worker gate and pending-operation dispatch.
- `Services/Orders/Orders/Features/Orders/Fulfilment/CancelOrderLinesEndpoint.cs:27-61` — separately registered legacy cancellation path.
- `Presentations/Api/appsettings.json:2-5` and `Presentations/Api/appsettings.Development.json:42-48` — checked host settings.
- `Tests/Integration.Tests/OrderCancellationIdempotentHttpTests.cs:720-728` and `Tests/Integration.Tests/OrderCancellationRestockDeliveryTests.cs:329-371` — test configuration and settings assertions.

No effective deployment override or live runtime state was inspected; those facts cannot be confirmed from repository files alone.
