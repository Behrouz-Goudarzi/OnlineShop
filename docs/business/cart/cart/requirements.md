#### ۴.۴.4 سبد خرید (Cart)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| AddCartItem | `...Features/Cart/Commands/AddCartItem/...` | POST `/api/cart/items` (AllowAnonymous، نیاز به هدر X-Cart-Id) |
| SetCartItemQuantity | `...Commands/SetCartItemQuantity/...` | PUT مقدار |
| RemoveCartItem | `...Commands/RemoveCartItem/...` | DELETE سطر |
| GetCart | `...Queries/GetCart/...` | GET `/api/cart` |

**مدل سبد**: `Cart` با `Currency = "USD"` (hardcoded). `CartLine` (ProductId, ProductName, UnitPrice, Quantity:int, ByWeight, Min/Max/Increment, DiscountPercent). `CartLine.Total = UnitPrice * Quantity * (1 - Discount/100)`. Concurrency با `409 Conflict`.

**نکته مهم**: `Quantity` از نوع `int` است → **وزن کسرانی (مثلاً 250.5 گرم) در سبد پشتیبانی نمی‌شود**.

### ۶.۴ ثبت و ویرایش سبد خرید
- **بازیگر**: مشتری (Authenticated یا Anonymous با X-Cart-Id)
- **پیش‌شرط**: محصول منتشرشده باشد.
- **جریان اصلی**:
  1. مشتری محصول و مقدار را انتخاب می‌کند.
  2. API `POST /api/cart/items` با هدر X-Cart-Id صدا زده می‌شود.
  3. `CatalogProductSnapshot` از Catalog خوانده می‌شود (قیمت، Min/Max/Increment, ByWeight).
  4. سبد در دیتابیس Cart بارگذاری/ایجاد شده و خط اضافه/به‌روزرسانی می‌شود.
  5. `SaveChangesAsync` و پاسخ CartSnapshot (مجموع، تخفیف، هزینه ارسال=0).
- **اعتبار سنجی**: Quantity باید بین Min و Max باشد و با Increment هم‌خوانی داشته باشد.
- **خطا**: محصول پیدا نشد → 404؛ مقدار نامعتبر → 400؛ هم‌زمانی (Concurrency) → 409.
- **تغییر داده**: سطر CartLine ایجاد/به‌روزرسانی می‌شود.
- **آثار مالی**: هیچ (سبد فقط預存 است، فاکتور ایجاد نمی‌شود).

### ۷.2 سبد خرید (FR-CRT)

**FR-CRT-001 | افزودن به سبد**
- **بیان**: سیستم باید اجازه دهد مشتری محصول و مقدار را به سبد اضافه کند، با اعتبار سنji Min/Max/Increment.
- **وضعیت**: Implemented.
- **منبع**: `AddCartItemEndpoint`, `Cart.Add`, `CartLine.Set`.
- **محدودیت**: Quantity از نوع `int` است → grams کسرانی پشتیبانی نمی‌شود.
- **اولویت**: Must Have.

**FR-CRT-002 | به‌روزرسانی مقدار سبد**
- **بیان**: سیستم باید تغییر مقدار سطر سبد با اعتبار سنji قوانین محصول را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `SetCartItemQuantityEndpoint`, `Cart.Set`.

**FR-CRT-003 | حذف از سبد**
- **بیان**: سیستم باید حذف سطر از سبد را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `RemoveCartItemEndpoint`, `Cart.Remove`.

**FR-CRT-004 |خواندن سبد**
- **بیان**: سیستم باید محتوای سبد با tổng، تخفیف و هزینه ارسال را برگرداند.
- **وضعیت**: Implemented.
- **منبع**: `GetCartEndpoint`, `CartMapper.Map`.
- **نکته**: `DeliveryFee` در CartMapper همیشه ۰ است.

**FR-CRT-005 | هم‌زمانی سبد (Concurrency)**
- **بیان**: سیستم باید در صورت تغییر هم‌زمان سبد، 409 Conflict برگرداند.
- **وضعیت**: Implemented.
- **منبع**: `CartEndpointSupport.SaveAsync` (DbUpdateConcurrencyException → 409).

**DEC-CRT-001 (تصمیم باز)**: آیا Quantity سبد باید decimal باشد تا grams کسرانی پشتیبانی شود؟ (فعلاً int است)
