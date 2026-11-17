---
name: tech-review
description: Technical review of a request - affected modules, contracts, persistence and migrations, tests, risks, and verification commands. Use in pipeline Stage 2 (technical pass) after the business pass and before the execution prompt.
---

# Technical review

Apply to every request that touches code, data, configuration, or build. Run it after the business analysis
(or directly when the business stage was skipped). It decides **where** and **how** the change lands; it does
not decide **what** the business wants.

Do not repeat the rules of `dotnet-vertical-slice`. Name that skill when a slice is created or changed, and
state which of its rules the change must follow.

## 1. Read order (bounded)

1. `.opencode/context/LEDGER/index.md`, then at most three matching `tech-delta:` entries.
2. `.opencode/context/PROJECT.md`: module list, boundary rules, known gaps.
3. Only the files the request names, plus the files those point to. Use `glob` and `grep` to find them;
   do not read whole folders.
4. Documentation is index-first: `docs/tech/README.md` → the module index `docs/tech/<module>/README.md`
   → the feature index `docs/tech/<module>/<feature>/README.md` → only the documents those feature
   indexes list, and only for the section the change touches. Never open a document the feature index
   does not list. If a needed document is unlisted, report `stale-index: <path>` and read it. If an
   index is missing, report `index missing: <path>` and fall back to glob on that folder.

Every file cited must be opened in this session. A ledger entry older than the file it describes is re-checked
before it is cited.

## 2. What to produce

Return these labelled parts, in this order:

- **IMPACT** - modules, projects, and layers touched. One line each, with the reason.
- **BOUNDARIES** - which cross-module contracts or ACL calls are involved. State "none" if no boundary is crossed.
  Module-to-module references must go through the shared contracts; flag any direct project reference as a conflict.
- **DATA** - tables, columns, or migrations affected. State "no schema change" when none. A schema change needs
  the migration name pattern and the module that owns the migration.
- **FILES** - exact paths to create or edit, each verified by opening it. Never list a path from memory.
- **TESTS** - the smallest test set that proves the change: domain tests for invariants, slice tests for
  handlers and validators. Name the test project. Tests are never placed inside a slice folder.
- **RISKS** - behavior change for existing callers, data loss, concurrency, performance, security. Each risk
  has a mitigation or a question.
- **VERIFY** - the exact commands, for example `dotnet build <solution-or-project>` and
  `dotnet test <test-project>`. Use the smallest command that proves the change. Mark any command not verified
  in this session as `unverified`.
- **OPEN** - technical questions, in the same format as the business questions (see section 3).

## 3. Questions

Use the same shape as the business analysis: one decision per question, 2 to 4 options, a recommended option with
a reason, and a `Blocking: yes|no` line. Ask only when the choice changes files, contracts, data, or risk.

Typical technical questions:
- Two valid places for the same logic (aggregate vs domain service vs handler).
- A breaking change to a public contract: keep it, version it, or change the caller in the same run.
- A schema change that needs a migration now or can wait.

## 4. Stop conditions

- A blocking technical question keeps the analysis unfinished. Return the questions only.
- A boundary violation found in the request (for example a direct reference between modules) is raised as a
  question. Never silently work around it.
- Do not plan edits to `Infrastructures/ACLs/` unless the request asks for an ACL change.
- If the business analysis left a blocking question open, do not start the technical review; wait.

## 5. Record

- Technical decisions go to the ledger entry as `tech-delta:` - one line per decision, with the file path and the
  question ID if one existed.
- Do not paste code or whole files into the ledger.

## 6. Limits

- No business rule invention. If a rule is missing, send it back to the business analysis.
- No speculative refactor. The FILES list contains only what the request needs.
- Keep the output under 120 lines.
