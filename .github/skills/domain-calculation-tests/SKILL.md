---
name: domain-calculation-tests
description: Design and implement focused tests for Pellet Monitor season chronology, refill consumption, daily averages, and (in Phase 2) weighted-stock costing. Use when changing or verifying these calculations.
---

# Domain calculation tests

Use this skill when changing or verifying calculation or chronology behavior defined in `Requirements/requirements.md`.

## Workflow

1. Read the relevant requirement and identify which decisions are accepted versus proposed or open. Do not encode an unresolved proposal as expected behavior.
2. Locate the existing Domain/Application implementation and test conventions. Keep tests in the existing projects and use the smallest test layer that verifies the rule.
3. Express each behavior as a deterministic input and expected output. Cover the normal path plus boundary cases that can change the result, such as same-day dates, season boundaries, a start with an initial amount, a closed season, or a historical edit.
4. For Phase 1 consumption, verify that `SeasonStart` contributes no consumption and that each later `Regular` or `SeasonEnd` quantity is assigned to the interval since the preceding entry. Verify daily averages and date-range calculations against the documented day-count rules.
5. For Phase 2 stock costing, when that phase is in scope, verify chronological weighted-average updates, consumption valuation, edits to historical purchases, and unknown-cost shortages without inventing costs.
6. Run the focused tests and report the exact validation performed. Avoid broad test scaffolding or introducing new abstractions solely to make tests pass.

Do not use this skill for UI-only changes unless the UI change alters a calculation or its displayed result.
