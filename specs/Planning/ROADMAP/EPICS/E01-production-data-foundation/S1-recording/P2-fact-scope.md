# E01-S1-P2 — Stored fact scope

**Status:** draft

## Goal

Every new fact carries where it happened and who perceived it, taken from the presence record and never changed.
A later discovery adds a new fact.

## Rulings needed

None. Fact scope is approved (D-633; "Ruled" in [EPIC.md](../EPIC.md)).

## Code sites

- `DreamGenClone.Domain/RolePlay/Drama/State/DramaState.cs` (`Fact`)
- `DreamGenClone.Domain/RolePlay/Drama/State/StateDelta.cs`

## Tasks

- [ ] List every producer of facts, and where a fact has no beat (genesis, cast admission).
- [ ] Present the plan, including what a fact with no presence record stores; wait for approval.
- [ ] Implement it. A missing required value fails loudly.
- [ ] Update DESIGN and D-604.

## Tests (targeted filters only)

New `DramaFactScopeTests`: commit, replay, later discovery.

## Acceptance

Every fact written in a new session has a scope.

## Session log
