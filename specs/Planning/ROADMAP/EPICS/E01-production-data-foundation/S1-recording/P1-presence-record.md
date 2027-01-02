# E01-S1-P1 — Per-step presence record

**Status:** draft

## Goal

The engine commits, for each person in a beat: location, role (acting, watching, present but unaware) and whom they
can see. Decided by the engine at commit, never read from prose ([DESIGN](../DESIGN.md) §10.4). Approved, D-633.
People and locations are recorded as references ([DESIGN](../DESIGN.md) §11); placement is added by P4.

## Rulings needed

- The cover and concealment rules that separate "present" from "perceived"
  ([D-604 §17](../../../../B-170-rp-engine-holistic-analysis/D-604-PUBLIC-PROSE-KNOWLEDGE-BOUNDARY-INVESTIGATION-AND-PLAN.md)).

## Code sites

- `DreamGenClone.Domain/RolePlay/Drama/Director/PlanRecords.cs` (`StepPlan`)
- `DreamGenClone.Domain/RolePlay/Drama/State/` (`DramaState`, `StateDelta`)
- `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs` (commit path)

## Tasks

- [ ] Map what the plan and state already decide about location, watching and concealment.
- [ ] Present the record's fields, file list and blast radius; wait for approval.
- [ ] Implement it, including retry and replay.
- [ ] Update DESIGN and the Drama component documents.

## Tests (targeted filters only)

New `DramaPresenceRecordTests`: pair and watcher, concealed watcher, a person who does nothing, replay.

## Acceptance

`helpers/dbq.ps1 drama-steps` on a new session shows the record on each committed beat.

## Session log
