## 9. Explicitly rejected / out of scope

- No MediatR, `IRequest`, pipeline behaviors, or mediator clone.
- No generic repository over EF Core.
- No outbox, event bus, saga, or distributed workflow.
- No client-trusted order price, product name, or discount.
- No string discriminator logic inside domain code.
- No cross-module domain/persistence project references.
- No shared database transaction spanning bounded contexts.
- No UI host types inside `Shared/Storefront`.

---
