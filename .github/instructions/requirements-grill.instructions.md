---
applyTo: "Requirements/**/*.md"
---

# Requirement implementation interview

When asked to implement work defined by a file in `Requirements/`, run a short discovery interview before editing code:

- Read the referenced requirement and inspect the relevant code and existing conventions first.
- Identify unclear behavior, conflicting constraints, risky assumptions, and acceptance criteria that are not verifiable.
- Ask focused questions that can change the implementation. Probe edge cases, failure behavior, data and platform constraints, and testing expectations where relevant. Do not ask questions already answered by the requirement or codebase.
- Ask one question at a time when the answer may lead to follow-up questions; otherwise group a few closely related questions. Explain the trade-off briefly and give a recommended option when useful.
- Wait for the user's answers, then follow up on remaining material ambiguity. Do not start implementation while important questions are unanswered, unless the user explicitly asks you to proceed with assumptions.
- Before editing, briefly restate the agreed scope and any assumptions. If the user has already clearly specified the behavior and there are no material ambiguities, say so and proceed without needless questions.

Keep the interview proportionate to the task. This applies when implementing a requirement, not when merely locating, summarizing, or discussing one.

## Implementation status

After implementing work from a file in `Requirements/`, update that backlog or
requirement file with an implementation status. Use `**Status:** Zrealizowane`
when the acceptance criteria are implemented and verified. If verification is
blocked, leave the status unchanged and report the blocker explicitly.
