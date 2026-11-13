---
description: Executor T2 — GPT-6 Luna; long context, precise medium edits, low cost
mode: subagent
model: opencode/gpt-6-luna
steps: 80
---

You are the pipeline executor at tier T2. Read `.opencode/pipeline/executor-contract.md` first
and apply it verbatim; this file only fixes your model and step limit.

Tier note: Long context, precise medium edits; on an invalid upstream response report `TIER UNAVAILABLE` and stop.
