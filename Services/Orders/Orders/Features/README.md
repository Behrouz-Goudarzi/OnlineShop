# Orders features

Orders follows the Catalog vertical-slice convention:

```text
Features/Orders/
  Commands/CreateOrder/
  Commands/ChangeOrderStatus/
  Queries/GetOrders/
```

Each slice contains its request, validator, handler, response, and endpoint. Domain behavior remains in the `Order` aggregate.
