# OnlineShop
## Storefront

Customer storefront: [Presentations/WebApp.React](Presentations/WebApp.React/README.md) — React + TypeScript, installable PWA,
prerendered HTML per route, sitemap, structured data and a service worker.
Reusable Blazor grocery UI framework (used by the BackOffice): [Shared/Storefront](Shared/Storefront/README.md).

## Hosts and reusable components

`Presentations/WebApp.React` owns the customer storefront: routes, API clients, PWA, SEO/GEO/AEO output.
`Shared/Storefront` owns reusable Blazor UI/Store/Admin components, contracts, state and assets.
`Presentations/BackOffice` owns admin routes and demonstration data; shared admin
components remain in the library's `Components/Admin` folder.

- [Admin template](Presentations/BackOffice/README.md)
- [Reusable admin components](Shared/Storefront/ADMIN-COMPONENTS.md)
