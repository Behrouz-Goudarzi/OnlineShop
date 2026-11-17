## 6. Endpoint slice map

| Module | Method | Route | Slice |
|---|---|---|---|
| Catalog | GET | `/api/catalog/products` | `GetProducts` public query |
| Catalog | GET | `/api/catalog/products/{productId:guid}` | `GetProduct` public query |
| Catalog | GET | `/api/catalog/categories` | `GetCategories` public query |
| Catalog | POST/PUT/PATCH/DELETE | `/api/catalog/products...` | Product command slices (create, details, price, policy, image, discount, publish/archive, bundle, tags, related) |
| Orders | POST | `/api/orders` | `CreateOrder` |
| Orders | GET | `/api/orders` | `GetOrders` |
| Orders | PUT | `/api/orders/{orderId:guid}/status` | `ChangeOrderStatus` |
| Cart | GET | `/api/cart` | `GetCart` |
| Cart | POST | `/api/cart/items` | `AddCartItem` |
| Cart | PUT | `/api/cart/items/{productId:guid}` | `SetCartItemQuantity` |
| Cart | DELETE | `/api/cart/items/{productId:guid}` | `RemoveCartItem` |
| Engagement | GET/POST/DELETE | `/api/wishlist` and `/api/favorites` | Favorite slices |
| Engagement | GET/POST | `/api/products/{productId:guid}/comments` | Public/comment slices |
| Engagement | GET/PUT | `/api/admin/comments` | Admin list/moderation slices |
| Payments | GET/POST | `/api/payments/channels` | `GetPaymentChannels`, `CreatePaymentChannel` |
| Accounting | GET/POST | `/api/accounting/accounts` | `GetAccounts`, `CreateAccount` |
| Accounting | POST | `/api/accounting/journal-entries` | `CreateJournalEntry` |
| Accounting | GET | `/api/accounting/trial-balance` | `GetTrialBalance` |
| Inventory | POST/GET | `/api/inventory/locations` | Location slices |
| Inventory | POST/GET | `/api/inventory/suppliers` | Supplier slices |
| Inventory | POST | `/api/inventory/purchase-receipts` | `CreatePurchaseReceipt` |
| Inventory | POST | `/api/inventory/purchase-receipts/{receiptId:guid}/lines` | `AddPurchaseReceiptLine` |
| Inventory | POST | `/api/inventory/purchase-receipts/{receiptId:guid}/receive` | `ReceivePurchaseReceiptHandler` |
| Inventory | GET | `/api/inventory/balances` | `GetStockBalances` |
| Inventory | GET | `/api/inventory/ledger` | `GetStockLedger` |

---
