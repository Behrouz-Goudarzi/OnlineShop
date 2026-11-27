## 5. Module composition rules

### 5.1 Project layout

Each bounded context follows this shape:

```text
Services/<Module>/<Module>/
  Domain/
    <Aggregate>/
      <Aggregate>.cs
      Entities/
      Enumerations/
      ValueObjects/
      StronglyTypeds/
      Events/
  Features/
    <Area>/
      Commands/<Operation>/
      Queries/<Operation>/
  Persistence/
    <Module>DbContext.cs
    I<Module>DbContext.cs
    Configurations/
    Migrations/
  Registration.cs
```

### 5.2 Project references

- Every service project references `Shared/Shared` only.
- Service projects do **not** reference other service projects.
- Cross-module contracts live in `Shared/Shared/Contracts` and are implemented by the producing module.
- `Presentations/Api` references all services and is the composition root.
- `Shared/Storefront` does not reference Shared backend, EF, or any host; the storefront (`WebApp.React`) and BackOffice do not reference each other.
- `Tests/Storefront.Tests` verifies this boundary.

### 5.3 Registration pattern

Every module exposes the same three-part composition surface:

```csharp
services.Add<Module>Persistence(options => options.UseSqlServer(connectionString));
services.Add<Module>Features();      // when the module has validators or readers
endpoints.Map<Module>Endpoints();    // mapped from the API composition root
```

- Persistence registration adds the module `DbContext` and its context contract.
- Feature registration adds FluentValidation validators and any module-owned public contract readers.
- Endpoint registration groups all module routes behind the correct authorization policy.
- The API composition root owns connection-string lookup and registration order; no module registers global exception handling, Serilog, CORS, or authentication itself.

### 5.4 Endpoint and handler rules

- Minimal APIs with static handlers; no controllers, no MediatR.
- Each operation has its own endpoint class and route mapping.
- Commands mutate through aggregates and call `SaveChangesAsync`.
- Queries use `IReadDbContext.Query<T>()` and project directly to DTOs; they do not hydrate aggregates for display.
- `ValidationEndpointFilter<TRequest>` performs request-shape validation with FluentValidation.
- Authorization is applied at the endpoint/group level:
  - customer commerce: `Customer` or `CustomerOrBackOffice`
  - administration: `BackOffice`
  - public reads: anonymous
- Handlers receive `CancellationToken` and pass it to EF/HTTP calls.

### 5.5 Transaction and consistency rules

- One module operation uses one module `DbContext` and one local unit of work.
- Cross-module reads go through contracts; cross-module writes are not performed in the same transaction.
- No distributed transaction, outbox, event bus, or saga was approved for this scope.
- Idempotency and unique indexes are used where duplicate requests are a real concern (Orders).

### 5.6 UI composition rules

- Generic UI primitives live in `Shared/Storefront/Components/UI` (`SfButton`, `SfLink`, `SfSelect`, `SfTextField`, `SfImage`, `SfDrawer`, `SfBadge`, `SfSkeleton`, `SfAlert`, `SfIcons`, and related controls).
- Store components live in `Shared/Storefront/Components/Store` and must consume those primitives. `Components/Store/_Imports.razor` imports `OnlineShop.Storefront.Components.UI`; do not duplicate raw controls when a primitive exists.
- Examples in the approved implementation: `ProductCard` uses `SfLink`/`SfImage`/`SfBadge`/`SfButton`/`SfIcons`; `ProductFilters` uses `SfButton`/`SfDrawer`/`SfSelect`; `CartItem` uses `SfImage`/`SfButton`; `AdBanner` and `AdvertisingSlider` use `SfImage` for media.
- Store-specific state and behavior remain in Store services/components; UI primitives stay stateless and host-agnostic.
- Storefront state services are the only place that coordinate cart/order calls.
- Cart and checkout mutations are serialized through a `SemaphoreSlim` gate.
- Server responses are authoritative for totals.
- A `409` on cart mutation triggers one server re-read and retry.
- Demo clients remain host-owned; Storefront contains no host routes or demo provider.
- Personal data and tokens are not persisted in browser storage.

---
