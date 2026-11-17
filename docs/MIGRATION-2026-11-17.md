# Documentation migration — 2026-11-17

Business documents moved to `docs/business/<module>/<feature>/` and technical documents to
`docs/tech/<module>/<feature>/`. Each target began as a slice of one source: its first line is the
source section heading, and Persian text, tables, code fences, identifiers and existing wording were
copied unchanged, including corrupted words. Nothing was summarised, translated, deduplicated or
typo-fixed. Every non-empty source line is attributed to a target; the only repetition is a table
header, a section heading, or a row that names several features, copied so that each target table stays
valid.

Counts were produced by counting the non-empty lines of each source and the non-empty lines written
from it; the two numbers are equal for every row, so every source could be deleted.

| Source | Non-empty lines | Target | Non-empty lines attributed |
| --- | --- | --- | --- |
| `docs/business/requirements/SRS-fa-IR.md` | 1205 | split per C8 across the business tree: shared documents, per-module requirements, rules, processes, contracts and UI contracts | 1205 |
| `docs/business/requirements/REQUIREMENTS-TRACEABILITY-fa-IR.md` | 190 | split per C8 across the module traceability documents, `shared/traceability/traceability.md` and `shared/open-questions/decisions.md` | 190 |
| `docs/business/requirements/OPEN-QUESTIONS-fa-IR.md` | 130 | `docs/business/shared/open-questions/open-questions.md` | 130 |
| `docs/business/requirements/GAP-ANALYSIS-fa-IR.md` | 218 | `docs/business/shared/gaps/gaps.md` | 218 |
| `docs/business/requirements/DOMAIN-GLOSSARY-fa-IR.md` | 131 | `docs/business/shared/glossary/glossary.md` | 131 |
| `docs/business/requirements/ANALYSIS-COVERAGE-fa-IR.md` | 115 | `docs/business/shared/overview/analysis-coverage.md` | 115 |
| `docs/business/diagrams/context.mmd` | 88 | `docs/business/shared/diagrams/context.mmd` | 88 |
| `docs/business/diagrams/product-domain.mmd` | 126 | `docs/business/catalog/products/product-domain.mmd` | 126 |
| `docs/business/diagrams/order-state.mmd` | 14 | `docs/business/orders/orders/order-state.mmd` | 14 |
| `docs/business/diagrams/order-flow.mmd` | 31 | `docs/business/orders/orders/order-flow.mmd` | 31 |
| `docs/business/diagrams/inventory-ledger.mmd` | 28 | `docs/business/inventory/stock/inventory-ledger.mmd` | 28 |
| `docs/business/diagrams/accounting-double-entry.mmd` | 68 | `docs/business/accounting/journals/accounting-double-entry.mmd` | 68 |
| `docs/tech/CONTEXT-MAP.md` | 110 | `docs/tech/shared/context-map/context-map.md` | 110 |
| `docs/tech/architecture/ARCHITECTURE-DECISIONS.md` | 354 | split per C8 across `docs/tech/shared/architecture-decisions/` | 354 |
| `docs/tech/architecture/MODULAR-MONOLITH-VSA-ROADMAP-fa-IR.md` | 573 | split per C8 across `docs/tech/shared/roadmap/` | 573 |
| `docs/tech/DEPLOYMENT.md` | 122 | `docs/tech/shared/deployment/deployment.md` | 122 |
| `docs/tech/SECURITY-SETUP-fa-IR.md` | 23 | `docs/tech/shared/security/security-setup.md` | 23 |
| `docs/tech/PRODUCTION-READINESS-fa-IR.md` | 31 | `docs/tech/shared/production-readiness/production-readiness.md` | 31 |

## Lines that a C8 row did not name

These lines were kept and attributed to the closest target, because no row of the mapping named them:

- The `قابلیت‌های موجود` container heading of §4.4 and §4.8–§4.10 (observed integrations, existing
  infrastructure, unverified points) went to `docs/business/shared/overview/overview.md`, which already
  holds the As-Is context of §1–§2.
- The container headings and intros of §6, §7 and §10 went to the first feature document of each
  section: `docs/business/catalog/products/requirements.md` and
  `docs/business/presentations/webapp/ui-contracts.md`.
- §6.18 (complaint registration and handling) went to
  `docs/business/engagement/comments/requirements.md`; complaints are customer-feedback handling and
  no other target names them.
- The §18 heading, its intro row and the traceability "how to read" block went to
  `docs/business/shared/traceability/traceability.md`.
- §7.6 FR-SHP-004 (shipment and tracking) went to
  `docs/business/shipping/methods/requirements.md`.
- Rows that cover two features stayed verbatim in every feature document they name: the shipping CRUD
  row of §4.4.6, FR-SHP-002 of §7.6, the inventory model paragraph of §4.4.2 and the accounting model
  paragraph of §4.4.7. The two purchase-receipt rules BR-INV-002 and BR-INV-003 also appear in
  `docs/business/inventory/purchasing/business-rules.md`, because that feature folder owns the rule but
  §8 attributes the `BR-INV` block to `docs/business/inventory/stock/business-rules.md`.

## Replaced index files

| File | Previous content | Now |
| --- | --- | --- |
| `docs/business/README.md` | Persian index of the six requirement documents | regenerated root index with one row per module |
| `docs/tech/README.md` | Persian index of the technical documents | regenerated root index with one row per module |
| `docs/README.md` | Persian index with two rows | tree index with the business, technical and migration rows |

## Deleted sources

Deleted after every row above balanced and the identifier set matched before and after the deletion:

- `docs/business/requirements/SRS-fa-IR.md`
- `docs/business/requirements/REQUIREMENTS-TRACEABILITY-fa-IR.md`
- `docs/business/requirements/OPEN-QUESTIONS-fa-IR.md`
- `docs/business/requirements/GAP-ANALYSIS-fa-IR.md`
- `docs/business/requirements/DOMAIN-GLOSSARY-fa-IR.md`
- `docs/business/requirements/ANALYSIS-COVERAGE-fa-IR.md`
- `docs/business/diagrams/context.mmd`
- `docs/business/diagrams/product-domain.mmd`
- `docs/business/diagrams/order-state.mmd`
- `docs/business/diagrams/order-flow.mmd`
- `docs/business/diagrams/inventory-ledger.mmd`
- `docs/business/diagrams/accounting-double-entry.mmd`
- `docs/tech/CONTEXT-MAP.md`
- `docs/tech/DEPLOYMENT.md`
- `docs/tech/SECURITY-SETUP-fa-IR.md`
- `docs/tech/PRODUCTION-READINESS-fa-IR.md`
- `docs/tech/architecture/ARCHITECTURE-DECISIONS.md`
- `docs/tech/architecture/MODULAR-MONOLITH-VSA-ROADMAP-fa-IR.md`

The now-empty directories `docs/business/requirements/`, `docs/business/diagrams/` and
`docs/tech/architecture/` were removed with their last file. No other file was deleted.
