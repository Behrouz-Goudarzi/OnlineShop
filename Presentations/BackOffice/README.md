# BackOffice

Persian RTL Blazor WebAssembly admin template built on `Shared/Storefront`.
Glass surfaces, neon accents, responsive sidebar, light/dark/system appearance,
borderless controls and the framework's slow motion/reduced-motion behavior.

```powershell
dotnet run --project Presentations/BackOffice/BackOffice.csproj --launch-profile http
dotnet publish Presentations/BackOffice/BackOffice.csproj -c Release
dotnet test Tests/Storefront.Tests/Storefront.Tests.csproj -c Release
node --test Tests/Storefront.Tests/admin-worker.test.mjs
```

Development address: `http://localhost:5091`.

| Route | Use |
| --- | --- |
| `/` | Dashboard: metrics, period selection, revenue, inventory composition and recent orders |
| `/products` | Search/filter, create/edit validated demonstration products |
| `/orders` | Search/filter, detail drawer and demonstration status updates |
| `/customers` | Customer table and demonstration profiles |
| `/inventory` | Low-stock filter and validated stock adjustments |
| `/reports` | Date range, derived metrics, charts and order table |
| `/settings` | Store identity, stock threshold and alert visibility |
| `/components` | Reusable admin component examples |

Pages, navigation composition, business-specific CSS and `Data/BackOfficeDemoStore.cs`
are host-owned. Shared components live in `Shared/Storefront/Components/Admin`;
see [ADMIN-COMPONENTS.md](../../Shared/Storefront/ADMIN-COMPONENTS.md).
The host references only Storefront and does not require its grocery API registration.

All data is fictional and held in memory. Edits reset on reload. Authentication,
authorization and a real administration API are not implemented; this is a UI template.
Only appearance preference is persisted in browser storage.
The published PWA caches manifest assets and known UI routes under its own cache prefix;
API, authenticated and mutation requests bypass the worker. Development worker is a no-op.

Validation: server-side component rendering and behavior tests, JavaScript theme/UI/worker
tests, and Release publish. Real browser visual verification is still pending because
the Chrome bridge was disconnected during implementation.
