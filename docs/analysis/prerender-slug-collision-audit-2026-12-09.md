# Prerender slug collision audit — 2026-12-09

## WHAT_CHANGED

This is a source and test audit of slug-derived storefront output paths at the current repository HEAD. No application code or tests were changed.

## Findings

| Input/source | Output path behavior | Collision result |
| --- | --- | --- |
| Product | Prerender writes `/products/{encoded product id}`. Product SEO slugs do not determine the static HTML filename. Duplicate product IDs are rejected while catalogue pages are collected. | Two products with the same SEO slug do not overwrite one another's prerendered HTML. The product SEO endpoint checks current and retired slugs before saving, but the product slug index is not unique; a concurrent check/write race could leave duplicate SEO slugs. That is a slug-resolution risk, not a static-file collision. |
| Category | Prerender writes `/categories/{encoded category id}` and validates duplicate category IDs before building routes. | Same category IDs abort before route files are written. Category slugs are not used for these static output filenames. |
| Story, exact duplicate | `ContentSlug.Create` trims boundary slashes, lowercases, and permits letters, digits, `-`, `_`, and `/`; the Stories table has a unique slug index. The prerender also rejects exact duplicate slug values before it constructs or writes routes. | Valid persisted duplicate story slugs are prevented by the service/domain and unique index; duplicate values returned by the API are rejected before output. Existing tests cover duplicate story slugs and assert route files and sitemap are absent. |
| Content page | Content pages have normalized, unique slugs, but `prerender.mjs` does not fetch or emit content-page routes. | Content-page slugs cannot collide in this prerender output today. |
| Malformed story slug `.` or `..` | The prerender validates story slugs only as non-empty, non-blank, unique strings. It encodes each slug into a route, then `writeRoute` decodes safe segments and passes dot segments through `path.resolve`. On Windows, direct path resolution confirms `/stories/.` maps to `dist/stories/index.html`, while `/stories/..` maps to `dist/index.html`. | These inputs bypass the service's `ContentSlug` character rule but are not rejected by the prerender's slug validator. `writeFileSync` overwrites the colliding in-dist HTML file; the containment check only prevents paths outside `dist`. A malformed or contract-bypassing story API response can therefore overwrite the story listing or SPA shell during the build. |

### Path-normalization cases

| Case | Current result |
| --- | --- |
| Duplicate `/` characters or a slash inside the slug | Route generation applies `encodeURIComponent` before `writeRoute`. The decoded segment contains `/`, so `writeRoute` retains its encoded form (`%2F`); `a//b` maps to a literal `%2F`-encoded segment rather than collapsing to nested directories. No target collision was observed for these values. |
| Leading/trailing slash | The service's `ContentSlug.Create` trims boundary slashes, so valid `/my-story`, `my-story/`, and `my-story` become the same stored slug and are subject to the unique story index. If malformed API data bypasses that rule, the prerender preserves the encoded slash in the filename; `/my-story` and `my-story/` resolve to distinct encoded targets, while the prerender's exact-key check does not treat them as duplicates. |
| Backslash or `./` inside a segment | `encodeURIComponent` encodes backslash and slash. `writeRoute` keeps an encoded segment whenever the decoded value contains either separator, so those characters do not become path separators. A whole-segment `.` or `..` is the exception described above because `encodeURIComponent` leaves those values unchanged. |
| NUL (`%00`) | A NUL in a malformed slug is percent-encoded by `encodeURIComponent`, then decoded by `writeRoute`. `path.resolve` forms a string target, but Node's filesystem call rejects a path containing NUL with `ERR_INVALID_ARG_VALUE` before a file is written; this aborts rather than overwrites a target. `ContentSlug` also rejects NUL. |
| Case-only variants | `ContentSlug.Create` lowercases valid story slugs before persistence, and the unique story index applies to the normalized value. `writeRoute` and `validateRouteKeys` do not perform their own case-folding. If malformed API data returns both `My-Story` and `my-story`, the targets are distinct strings on a case-sensitive filesystem but can alias on a case-insensitive filesystem; the later write can replace the earlier file. This is not reachable through normal story creation, but is filesystem-dependent for bypassed data. |
| Unicode canonical forms | `ContentSlug` lowercases but does not call Unicode normalization. Its character check rejects combining marks and ZWNJ, so decomposed forms that require a combining mark (including the suggested Persian ZWNJ form) are rejected by normal service writes. JavaScript `path.resolve` does not canonicalize Unicode strings. Filesystem-specific Unicode equivalence is not explicitly checked by the output writer; no cross-filesystem guarantee is made. |

### Collision detection and verification

`writeRoute` has no registry of resolved output targets, so it does not independently reject two routes that resolve to the same file. It writes each route sequentially with `writeFileSync`, which replaces an existing file. The release verifier checks sitemap paths and canonical metadata, but does not precompute a unique set of filesystem targets. If a dot-segment story overwrites `/stories` or `/`, the affected sitemap route should fail its canonical URL check after the overwrite; this is a later detection, not an early collision guard. There is no existing test specifically proving the dot-segment collision or a resolved-target collision.

For valid service data, story normalization and the unique index prevent case-only and boundary-slash duplicates before prerender. The prerender's own duplicate check is exact-string only, so malformed API data is not protected against filesystem-specific case folding or duplicate logical slugs with encoded boundary slashes. The practical behavior can therefore differ by filesystem for invalid source values.

## VERIFICATION

- Inspected `Presentations/WebApp.React/scripts/prerender.mjs`, `scripts/prerender.test.mjs`, and `scripts/verify-prerender.mjs`, plus the Catalog product slug writer/resolver and Content slug/domain persistence paths.
- Existing tests include duplicate category IDs, duplicate story slugs, duplicate product IDs within a page, and duplicate product IDs across pages. They assert failure before route output for those cases.
- Read-only Node path checks on Windows confirmed the `.` and `..` targets, showed slash-bearing values stay percent-encoded in output paths, and confirmed an NUL path is rejected with `ERR_INVALID_ARG_VALUE`. No files were written by these checks.
- `dotnet test OnlineShop.slnx`: PASS — Domain.Tests 303/303; Integration.Tests 390/390; 693 total.
- `npm.cmd test` in `Presentations/WebApp.React`: PASS — 184 Vitest tests across 46 files and 57 prerender tests; 241 total.
- `npm.cmd test` in `Presentations/backoffice.react`: PASS — 386 tests across 53 files.
- `git diff --check`: PASS.
- `git diff --cached --check`: PASS on the staged documentation diff.

## RISKS AND FOLLOW-UP

- A normal service-created story cannot use `.` or `..`, and valid exact duplicate story slugs are rejected. The confirmed overwrite scenario requires malformed or contract-bypassing source data.
- Build-time output has no target-level collision guard. The release verifier may detect an overwritten canonical route later, but there is no direct test for this sequence.
- This document describes existing behavior; it does not change slug validation, file writing, tests, or release policy.

## SUMMARY

Current product and category static files are keyed by IDs, and duplicate story slugs from valid data are blocked before prerender writes. The writer itself overwrites resolved targets, so malformed story slugs containing dot segments can collide with the story-list or root HTML while remaining inside `dist`; release verification can catch some resulting canonical mismatches, but there is no early target-collision check.
