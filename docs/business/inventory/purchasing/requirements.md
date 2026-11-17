#### ۴.۴.2 انبار (Inventory)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| CreatePurchaseReceipt | `...Features/Purchasing/Commands/CreatePurchaseReceipt/...` | رسید خرید (Draft/Received/Cancelled) |
| AddPurchaseReceiptLine | `...Commands/AddPurchaseReceiptLine/...` | سطر رسید (محصول، quantity، unitCost، currency ISO4217) |
| ReceivePurchaseReceipt | `...Commands/ReceivePurchaseReceipt/...` | تأیید رسید و ایجاد رویداد PurchaseReceiptReceived |
