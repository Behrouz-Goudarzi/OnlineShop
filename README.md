# OnlineShop
## Storefront

Customer storefront: [Presentations/WebApp.React](Presentations/WebApp.React/README.md) — React + TypeScript, installable PWA,
prerendered HTML per route, sitemap, structured data and a service worker.
Admin panel: [Presentations/backoffice.react](Presentations/backoffice.react/README.md) — React + TypeScript SPA over the same API.

## Hosts

`Presentations/WebApp.React` owns the customer storefront: routes, API clients, PWA, SEO/GEO/AEO output.
`Presentations/backoffice.react` owns the admin panel: catalog, orders, inventory, accounting, content, advertising, shipping, reports and settings.
`Presentations/Api` hosts the modular monolith API that both front ends call.

- [Admin panel](Presentations/backoffice.react/README.md)
- [Admin feature checklist](Presentations/backoffice.react/FEATURE-CHECKLIST.md)
