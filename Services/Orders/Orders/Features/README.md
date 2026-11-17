# Orders features

Orders follows the `dotnet-vertical-slice` convention:

```text
Features/
  OrdersEndpointRegistration.cs
  Orders/
    Commands/CreateOrder/
    Commands/ChangeOrderStatus/
    Queries/GetOrders/
```

Each slice contains its request, validator, handler, response, and endpoint. Domain behavior remains in the `Order` aggregate.

`OrdersEndpointRegistration` groups the command and query endpoint mappings; `Registration.MapOrdersCommands`, `MapOrdersQueries` and `MapOrdersEndpoints` expose them to the host. Persistence follows the same per-aggregate layout: `Persistence/Configurations/Orders/OrderConfiguration.cs` and `Persistence/Configurations/OrderLines/OrderLineConfiguration.cs`.
