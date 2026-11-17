---
name: business-analysis
description: Business-side analysis of a request - rules, actors, edge cases, and ambiguities turned into multiple-choice questions. Use in pipeline Stage 2 before any technical review.
---

# Business analysis

Apply when a request changes behavior, rules, permissions, money, stock, or user-visible flows.
Skip it for a purely technical request (refactor, build fix, test-only change, tooling); say so in the analysis.

## 1. Read order (bounded)

1. `docs/business/README.md` — root index.
2. The module index `docs/business/<module>/README.md` of each module the request touches; at most three.
3. The feature index `docs/business/<module>/<feature>/README.md` of each feature that names the rule; at most three.
4. Only the documents those feature indexes list.

Never open a document the feature index does not list. If a needed document is unlisted, report
`stale-index: <path>` and read it. If an index is missing, report `index missing: <path>` and fall back
to glob on that folder. An index line is navigation, never a rule.

Never read a whole large specification. Search it with `grep` for the term, then read the matching section.

If none of these exist, use the request itself and label every rule that is not in the request as `unknown`.

## 2. What to produce

Return these labelled parts, in this order:

- **FACTS** - rules observed in the documents, each with its file path and section. Label anything not opened in this session `unknown`.
- **ACTORS** - who acts, who is affected, who approves. Use `unknown` for missing roles.
- **RULES** - the behavior the request needs, as short testable statements ("when X, Y happens unless Z").
- **EDGE CASES** - empty input, repeated action, cancelled action, partial failure, permission denied. Only cases the request makes relevant.
- **CONFLICTS** - any contradiction with FACTS or between two documents. Quote both sides.
- **QUESTIONS** - see section 3.
- **OUT OF SCOPE** - what the request does not change, so the technical stage does not widen it.

## 3. Questions

Ask only what changes the outcome. A question is blocking when no sensible default exists; otherwise state the default and mark it non-blocking.

Format every question like this:

```
Q1. <one-sentence business question>
   a) <option>
   b) <option>
   c) <option>
   Recommended: <a|b|c> - <one-line reason>
   Blocking: yes|no
```

Rules:
- 2 to 4 options. Include an option "other - explain" only when the set may be incomplete.
- One decision per question. Never ask two things in one question.
- Never ask what a document already answers. Cite the document instead.
- A question about a number, price, limit, or deadline must offer concrete values, not "what should it be?".

## 4. Stop conditions

- Any blocking question keeps the analysis unfinished. Do not produce the final business rules section; return the questions only.
- After answers arrive, re-run the analysis from section 1 and mark each answer as `user-confirmed` with its question ID.
- A rule the user did not confirm and that is not in a document stays `unknown`. It is never presented as fact.

## 5. Record

- Business decisions go to the run's ledger entry as `business-delta:` - one line per decision, with the question ID and the document it changes, if any.
- Do not copy document text into the ledger. Store the decision and the path only.

## 6. Limits

- Do not name modules, tables, endpoints, or code. That is the technical review's job.
- Do not invent a business rule, price, role, or regulation to fill a gap.
- Keep the output under 120 lines unless the user asks for more.
