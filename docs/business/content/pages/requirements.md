#### ۴.۴.9 محتوای (Content)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| Create/Update Page | `...Features/Pages/Commands/CreatePage/...` | صفحه با ContentKind (Page/Blog/News/Magazine)، Slug، SEO، Placement |
| ChangePageStatus | `...Commands/ChangePageStatus/...` | Draft/Published/Archived |
| GetPage/GetPlacement | `...Queries/...` | خواندن صفحه بر اساس slug یا placement |

**مدل محتوا**: `ContentPage` با `Title, Slug, Body, Summary, CoverImageUrl, SeoTitle, SeoDescription, Placement, ProductId, IsFeatured, SortOrder, Status, PublishedAt, CreatedAt, UpdatedAt`. حداکثر Body 1,000,000 کاراکتر.

### ۶.۱۹ ویرایش محتوای CMS و انتشار
- **جریان فعلی**:
  1. BackOffice صفحه محتوای Create/Update می‌کند.
  2. وضعیت Draft به DEFAULT.
  3. Publish → Status.Published و PublishedAt ثبت می‌شود.
  4. Query عمومی `/api/content/pages` فقط Published را برمی‌گرداند.

### ۷.۸ CMS و محتوا (FR-CMS)

**FR-CMS-001 | ایجاد صفحه محتوایی**
- **بیان**: سیستم باید صفحه با slug، عنوان، بدنه، خلاصه، تصویر، SEO Title/Description و placement را ایجاد کند.
- **وضعیت**: Implemented.
- **منبع**: `ContentPage`, `CreatePageHandler`.

**FR-CMS-002 | انتشار/بایگانی صفحه**
- **بیان**: سیستم باید وضعیت صفحه (Draft/Published/Archived) را مدیریت کند.
- **وضعیت**: Implemented.
- **منبع**: `ContentPage.Publish`, `ChangePageStatus`.

**FR-CMS-003 | خواندن صفحه عمومی**
- **بیان**: سیستم باید فقط صفحات Published را به کاربران عمومی نمایش دهد.
- **وضعیت**: Implemented.
- **منبع**: `GetPageEndpoint` (AllowAnonymous).

**DEC-CMS-001 (تصمیم باز)**: آیا Renderer Markdown/HTML امن برای Body نیاز است؟ (فعلاً sanitization تعریف نشده است)
