---
description: Plan one .NET vertical slice without changing project files
agent: architect
model: opencode/claude-haiku-5-5
---

Analyze this feature or change: $ARGUMENTS

Use existing repository conventions and AGENTS.md. Produce:
- Current flow and relevant files.
- Target module / bounded context and why it owns the behavior.
- Command or query, endpoint, direct handler, dependencies, and DTOs.
- Business invariants and transaction boundary.
- Minimal ordered file changes, focused tests, and verification commands.
- Assumptions and decisions requiring my approval.

Do not edit files. Do not add MediatR or a generic mediator abstraction.
