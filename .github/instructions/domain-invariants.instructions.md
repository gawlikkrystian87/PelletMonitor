---
applyTo: "**/*.cs"
---

# Pellet Monitor domain invariants

When changing season, refill, consumption, or statistics behavior, preserve these Phase 1 rules from `Requirements/requirements.md`:

- Each season has exactly one `SeasonStart`. An active season has no `SeasonEnd` yet; a closed season has exactly one. `Regular` entries follow the start and, for a closed season, precede the end. A new season can start only after the previous season ends, and its start date must be later than that end date.
- Entry dates are date-only, cannot be in the future, and are unique: at most one entry per date. A backdated `Regular` entry or date edit must remain inside the same season and preserve chronology.
- `SeasonStart` does not generate consumption. Its optional initial quantity is a reference amount. The quantity added by each later `Regular` or `SeasonEnd` entry is the consumption for the interval since the preceding entry.
- Derive consumption and statistics from source entries; do not store daily consumption as independent source records. Historical changes must recalculate dependent results, and a failed recalculation must block the change and surface its reason.
- Keep calculations deterministic and use full precision internally; apply display rounding only when presenting values. Do not calculate statistics for intervals whose midpoint is in the future.
- Add or update focused Domain/Application tests for the changed rule, including relevant boundary dates and invalid transitions.
