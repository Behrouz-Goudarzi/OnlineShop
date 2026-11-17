---
description: Build an evidence-based DDD context map for this .NET solution
agent: build
model: opencode/qwen3.8-flash
---

Create or update `docs/tech/shared/context-map/context-map.md` for scope: $ARGUMENTS

Its index is `docs/tech/shared/context-map/README.md`; list the document there if the index does not
already do so. Never create `docs/CONTEXT-MAP.md`.

This is a documentation task. Do not modify application code.

1. Inspect the solution and the smallest relevant set of projects,
   module entry points, public contracts, DI registrations,
   persistence ownership, and cross-module calls/events.
2. Identify bounded contexts from actual business responsibilities.
   Do not assume each .csproj or namespace is a bounded context.
3. For every context, record:
   - business responsibility and owned data;
   - relevant modules/projects with file-path evidence;
   - aggregates or important domain concepts, if observable;
   - exposed API/contracts and consumed contracts.
4. For each relationship, record direction, integration mechanism,
   and evidence. Distinguish "Observed" from "Proposed".
5. Draw a Mermaid diagram of observed contexts and relationships.
   Show proposed relationships in a separate section, not as facts.
6. Add a table of boundary violations, unknowns, and recommended
   next investigations. Avoid unsupported claims.
7. Keep the document concise and navigable; do not paste source files.
8. Re-read the resulting document and report its path and key findings.

If the scope is large, map the named module(s) first rather than
pretending to have audited the entire repository.
