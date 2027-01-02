# E01-S1-P4 — Placement

**Status:** draft

**Shape:** [composer data contract](../COMPOSER-DATA-CONTRACT.md) §3 and §5 (D-639): posture, spot, facing and
relations, with facing giving a side relative to the camera.

## Goal

The journal records, for each person in a beat, their spot, posture, facing, relations to others and body contacts,
inside and outside encounters ([DESIGN](../DESIGN.md) §11;
[research §5](../../../RESEARCH/studio-image-dependencies-and-pov.md)).

## Rules (D-634)

- The writer decides placement and reports it. The engine does not dictate it.
- Imperfect is fine. A missing or unreadable item is recorded as unknown.
- The report never fails or retries a beat, and stays outside the render format check.

## Frame placement (operator requirement, D-635)

Composition needs to know who is left, centre or right, and front or back. This depends on the viewer, so:

- The beat record holds how people are placed relative to each other and the room (beside, behind, facing).
- The moment record (P5) turns that into left/centre/right and front/back for the Omniscient view and for each
  character view. The operator's composer selectors still override.

## To try (D-635)

- The writer reports inside its story response, against a small second call. Compare added retries, missing or
  wrong items, story quality, time and cost.
- Unchanged placement: carry it over until the person moves, marked as carried over (proposed), against unknown.

## Trial finding (P5, 2027-01-02)

Asked for one room plan per beat, `qwen4` placed the fixed features sensibly but left people "centre" after they moved
to a feature it had placed "left". Proposed: each scene has named spots with fixed frame positions; the record says
which spot a person is at, and code derives left/centre/right and front/back from the spot and the viewer.

## Code sites

- `DreamGenClone.Domain/RolePlay/Drama/Director/ActStaging.cs` (staging, encounters only)
- `DreamGenClone.Domain/RolePlay/Drama/Director/PlanRecords.cs` (`StepPlan.StagingPosition`)
- `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/ScenarioSetup.cs` (surfaces and facilities have no ids)
- `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs` (commit path)

## Tasks

- [ ] Map what staging, cover zones and sightlines already decide.
- [ ] Trial both reporting methods on real beats (ask before running).
- [ ] Propose the record, vocabularies and content changes; wait for approval.
- [ ] Implement it, including replay.
- [ ] Update DESIGN and the Drama component documents.

## Tests (targeted filters only)

New `DramaPlacementTests`: a good report, a missing one, a garbled one (no retry), replay.

## Acceptance

On a new session, committed beats show placement where the writer reported it, with no added retries.

## Session log
