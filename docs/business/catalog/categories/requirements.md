#### ۴.۴.1 کتالــگ (Catalog)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| Category CRUD | `...Features/Categories/...` | دسته‌بندی شجره‌ای (ParentId)، slug، icon، image |

**FR-CAT-009 | دسته‌بندی شجره‌ای**
- **بیان**: سیستم باید دسته‌بندی با والد (ParentId)، slug، آیکون، تصویر و ترتیب نمایش را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `Category`, `CategoryConfiguration`.

**BR-CAT-009 | دسته‌بندی | دسته‌بندی غیرفعال در فروشگاه نمایش داده نمی‌شود.**
- **بیان**: فهرست عمومی دسته‌ها فقط دسته‌های فعال را برمی‌گرداند؛ ادمین همهٔ دسته‌ها را می‌بیند تا بتواند آن‌ها را ویرایش کند.
- **وضعیت**: Implemented.
- **منبع**: `GetCategoriesHandler.HandlePublicAsync`، `GET /api/admin/catalog/categories`.

**BR-CAT-010 | دسته‌بندی | والد باید وجود داشته باشد و جابه‌جایی دسته زیر یکی از زیرشاخه‌های خودش مجاز نیست.**
- **بیان**: ایجاد یا ویرایش دسته با والد ناموجود رد می‌شود و حلقهٔ A→B→A در درخت دسته‌ها ساخته نمی‌شود.
- **وضعیت**: Implemented.
- **منبع**: `CreateCategoryHandler`، `UpdateCategoryHandler.EnsureParentIsValidAsync`.
