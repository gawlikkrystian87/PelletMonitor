---
applyTo: "**/*.{cs,axaml}"
---

# Project decisions and phase scope

When implementing application or UI changes:

- Consult `Requirements/requirements.md` and the relevant backlog item. Treat decisions explicitly marked as accepted as requirements. Treat proposals and open questions as undecided; do not silently make them binding. If an undecided choice materially affects behavior or architecture, ask the user before choosing.
- Keep each change within the phase and release scope of its task. Do not implement later-phase features or features explicitly deferred beyond the MVP. Prepare for future phases only where the accepted architecture requires it; do not build speculative infrastructure.
- Preserve the Clean Architecture direction: Domain stays independent of other layers, Application owns use cases and abstractions, and Infrastructure owns persistence implementations (including EF Core/SQLite if selected). Application must not depend directly on `DbContext`.
- Keep business logic shared across Windows and Android. The Phase 1 MVP supports Polish and English; do not hard-code user-facing text or introduce platform-specific business behavior.
- Follow the requirement's test expectations, prioritizing Domain and Application behavior. Do not add broad UI or integration-test infrastructure unless the task calls for it.
