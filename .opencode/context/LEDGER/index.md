# Run ledger — index

Newest first, one row per run. Cap: 60 lines including this block.
Schema, caps and write triggers: `.opencode/pipeline/ledger.md`.
Entry files live in `.opencode/context/LEDGER/entries/` and are never rewritten.

| Date | Task class | Request | Paths | Outcome |
| --- | --- | --- | --- | --- |
| 2026-11-25 | large-code | Shipping module review and refactor: zone-to-method matrix, slot scope, slot-aware quote, free pickup, admin matrix editor and per-zone checkout methods | `Services/Shipping/`, `Presentations/BackOffice/`, `Presentations/WebApp/Pages/Checkout.razor`, `Shared/Storefront/` | executed |
| 2026-11-24 | large-code | Persian-only storefront and admin copy for a grocery/nuts/spices shop, refresh token persisted and rotated, session survives a page reload, logout revokes | `Shared/Storefront/`, `Presentations/WebApp/`, `Presentations/BackOffice/`, `Services/Identity/` | executed |
| 2026-11-24 | config | Local development startup and Visual Studio stop hang: Serilog level overrides, bounded dev shutdown, quieter launch profiles | `Presentations/Api/`, `Presentations/WebApp/Properties/`, `Presentations/BackOffice/Properties/` | executed |
| 2026-11-24 | large-code | Catalog module review: business gaps reported, storefront and back-office defects fixed (price verb, product links, category images, active-only categories, product category change, integrity checks) | `Services/Catalog/`, `Presentations/BackOffice/`, `Shared/Storefront/`, `docs/business/catalog/` | executed |
| 2026-11-18 | large-code | Easy admin image upload into the API wwwroot/Uploads with a component uploader, guidance hints, lazy storefront images and product image SEO | `Presentations/Api/`, `Presentations/BackOffice/`, `Shared/Storefront/Components/UI/`, `Presentations/WebApp/Pages/ProductDetails.razor`, `Tests/` | executed |
| 2026-11-18 | small-code | Legumes icon package plus a reusable icon select for the admin category icon field, with the chosen icon shown in the field | `Shared/Storefront/Components/UI/`, `Shared/Storefront/Models/Contracts.cs`, `Presentations/BackOffice/Pages/Categories.razor`, `Tests/Storefront.Tests/` | executed |
| 2026-11-17 | config | implementation guidance split into eight scoped skills with a structure/seedwork/kernel gate and bounded scan | `.opencode/skills/`, `.opencode/context/PROJECT.md`, `.opencode/README-fa-IR.md` | executed |
| 2026-11-17 | refactor | Orders module rebuilt on the vertical-slice layout and storefront/back-office order clients aligned with the paged, idempotent API | `Services/Orders/`, `Shared/Storefront/`, `Presentations/BackOffice/Data/`, `Presentations/WebApp/Pages/Checkout.razor`, `Tests/` | executed |
| 2026-11-17 | config | single-model pipeline mode with no subagent or model switch, one docs index chain for every agent | `.opencode/agents/`, `.opencode/commands/`, `.opencode/pipeline/executor-contract.md`, `.opencode/skills/dotnet-vertical-slice/`, `.opencode/README-fa-IR.md` | executed |
| 2026-11-17 | docs | business/tech documentation split into module/feature trees with a README index per folder, index-first reads and in-run index updates made mandatory | `docs/business/`, `docs/tech/`, `docs/MIGRATION-2026-11-17.md`, `.opencode/skills/`, `.opencode/context/PROJECT.md` | executed |
| 2026-11-13 | refactor | settings module to vertical slices over one aggregate, orphaned page-content route and its About fields retired | `Services/SiteSettings/`, `Presentations/Api/`, `Presentations/WebApp/`, `Tests/Domain.Tests/`, `Tests/Storefront.Tests/` | executed |
| 2026-11-13 | large-code | dynamic landing page from published content rows with designed fallback, placement/order in the back-office editor | `Presentations/WebApp/Pages/`, `Shared/Storefront/`, `Presentations/BackOffice/`, `Tests/Storefront.Tests/` | executed |
| 2026-11-13 | config | pre-approved GapGpt model pairs at every gate, translator free then cheap | `.opencode/agents/`, `.opencode/pipeline/`, `.opencode/skills/pipeline-conventions/`, `.opencode/README-fa-IR.md` | executed |
| 2026-11-13 | config | portable LEDGER, archivist stage, selectable analyst tier | `.opencode/agents/`, `.opencode/pipeline/`, `.opencode/context/LEDGER/`, `.opencode/skills/pipeline-conventions/` | executed |
