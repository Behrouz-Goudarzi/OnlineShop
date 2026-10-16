# Content bounded context

`Content` owns public pages and editorial content. `ContentPage` is the aggregate root; its domain methods enforce title, slug, body, publication and lifecycle invariants. A page can be a static page, blog post, news item or magazine article through `ContentKind`—there is deliberately no service or table per page type.

## Public API

- `GET /api/content/pages/{slug}` — one published page
- `GET /api/content/articles?kind=Blog&page=1&pageSize=12` — published editorial content

## Back-office API

- `GET /api/admin/content/pages`
- `POST /api/admin/content/pages`
- `PUT /api/admin/content/pages/{id}`
- `POST /api/admin/content/pages/{id}/publish`
- `POST /api/admin/content/pages/{id}/unpublish`
- `POST /api/admin/content/pages/{id}/archive`

All management endpoints require the `BackOffice` policy. Body is stored as editorial HTML/Markdown supplied by the trusted back office; a UI/API sanitization policy should be applied before accepting untrusted HTML.
