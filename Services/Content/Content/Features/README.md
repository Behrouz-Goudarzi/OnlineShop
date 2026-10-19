# Content bounded context

`Content` owns public pages and editorial content. `ContentPage` is the aggregate root; its domain methods enforce title, slug, body, placement, publication and lifecycle invariants. A page can be a static page, blog post, news item or magazine article through `ContentKind`—there is deliberately no service or table per page type.

Featureها به‌صورت vertical slice و مشابه Catalog سازمان‌دهی شده‌اند:

```text
Features/Pages/Commands/{CreatePage,UpdatePage,ChangePageStatus}
Features/Pages/Queries/{GetPage,GetArticles,GetPlacement,ListPages}
```

برای تنظیمات محتوایی صفحهٔ اصلی از `PagePlacement.Home` و برای محتوای اختصاصی
محصول از `PagePlacement.Product` به‌همراه `ProductId` استفاده می‌شود. صفحات دربارهٔ
ما، تماس، پرسش‌های متداول، قوانین و حمل‌ونقل placement مستقل دارند.

## Public API

- `GET /api/content/pages/{slug}` — one published page
- `GET /api/content/articles?kind=Blog&page=1&pageSize=12` — published editorial content
- `GET /api/content/placements/{placement}?productId=...` — published home/product/page content

## Back-office API

- `GET /api/admin/content/pages`
- `POST /api/admin/content/pages`
- `PUT /api/admin/content/pages/{id}`
- `POST /api/admin/content/pages/{id}/publish`
- `POST /api/admin/content/pages/{id}/unpublish`
- `POST /api/admin/content/pages/{id}/archive`

All management endpoints require the `BackOffice` policy. Body is stored as editorial HTML/Markdown supplied by the trusted back office; a UI/API sanitization policy should be applied before accepting untrusted HTML.
