## ۸. CMS و محتوا (FR-CMS)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-CMS-001 | Existing | ایجاد صفحه محتوایی | `ContentPage`, `CreatePageHandler` | Slug، Body، SEO، Placement | Implemented | — | — |
| FR-CMS-002 | Existing | انتشار/بایگانی | `ContentPage.Publish`, `ChangePageStatus` | Draft/Published/Archived | Implemented | — | — |
| FR-CMS-003 | Existing | خواندن عمومی | `GetPageEndpoint` (AllowAnonymous) | فقط Published نمایش داده شود | Implemented | — | — |
| DEC-CMS-001 | Proposed | Renderer Markdown/HTML امن | — | Sanitization Body | Missing | DEC-CMS-001 | XSS |

---
