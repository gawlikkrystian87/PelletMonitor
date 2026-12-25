---
name: requirements-grill
description: Interview the user about a task from a Markdown file under Requirements/ before implementing it. Use when implementing requirement or backlog items, especially when behavior, edge cases, acceptance criteria, or constraints need clarification.
---

# Requirements grill

Use this skill before implementing a task specified by a file in `Requirements/`.

## Interview flow

1. Read the referenced requirement and inspect relevant existing code, tests, and project conventions.
2. Make a short internal checklist of unresolved decisions that could materially affect the implementation. Consider:
   - intended user-visible behavior and scope;
   - edge cases, validation, and failure handling;
   - data ownership, persistence, and compatibility;
   - platform, performance, and security constraints;
   - acceptance criteria and how they should be tested.
3. Ask the user focused questions about those decisions. Prefer one question at a time if an answer may determine the next question; group only tightly related questions. Explain why a decision matters and offer a recommended choice when that helps.
4. Wait for the user's response and ask follow-ups only for important ambiguity that remains. Do not repeat questions answered by the requirement or repository. Keep the interview proportionate; do not manufacture uncertainty to reach a question count.
5. Once the key decisions are clear, briefly summarize the agreed scope and assumptions. Then implement the task and verify the stated acceptance criteria.

Do not edit implementation files before the interview is complete. If the user explicitly asks to skip questions or proceed with assumptions, state the material assumptions and continue. If there are no consequential open questions, say that briefly and proceed.

Use an interactive ask-user interface when available; otherwise ask in the conversation and wait for the user's answer.

Do not use this flow for a request that only asks to find, explain, or summarize a requirement.

## Implementation status

After implementing work from a file in `Requirements/`, update that backlog or
requirement file with an implementation status. Use `**Status:** Zrealizowane`
when the acceptance criteria are implemented and verified. If verification is
blocked, leave the status unchanged and report the blocker explicitly.
