# Run ledger — index

Newest first, one row per run. Cap: 60 lines including this block.
Schema, caps and write triggers: `.opencode/pipeline/ledger.md`.
Entry files live in `.opencode/context/LEDGER/entries/` and are never rewritten.

| Date | Task class | Request | Paths | Outcome |
| --- | --- | --- | --- | --- |
| 2026-11-13 | refactor | settings module to vertical slices over one aggregate, orphaned page-content route and its About fields retired | `Services/SiteSettings/`, `Presentations/Api/`, `Presentations/WebApp/`, `Tests/Domain.Tests/`, `Tests/Storefront.Tests/` | executed |
| 2026-11-13 | large-code | dynamic landing page from published content rows with designed fallback, placement/order in the back-office editor | `Presentations/WebApp/Pages/`, `Shared/Storefront/`, `Presentations/BackOffice/`, `Tests/Storefront.Tests/` | executed |
| 2026-11-13 | config | pre-approved GapGpt model pairs at every gate, translator free then cheap | `.opencode/agents/`, `.opencode/pipeline/`, `.opencode/skills/pipeline-conventions/`, `.opencode/README-fa-IR.md` | executed |
| 2026-11-13 | config | portable LEDGER, archivist stage, selectable analyst tier | `.opencode/agents/`, `.opencode/pipeline/`, `.opencode/context/LEDGER/`, `.opencode/skills/pipeline-conventions/` | executed |
