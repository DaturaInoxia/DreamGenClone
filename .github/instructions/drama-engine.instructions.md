---
applyTo: 'DreamGenClone.Domain/RolePlay/Drama/**,DreamGenClone.Application/RolePlay/Drama/**,DreamGenClone.Infrastructure/RolePlay/Drama/**,DreamGenClone.Web/Application/RolePlay/Drama/**,DreamGenClone.Web/Components/Pages/Drama*.razor,DreamGenClone.Web/Components/Shared/Drama/**,DreamGenClone.Tests/RolePlay/Drama/**,DreamGenClone.SessionHarness/**,tools/drama-*/**,content/drama/**,specs/Planning/B-170-rp-engine-holistic-analysis/**,specs/Planning/B-193-character-relationship-genesis-model/**'
description: 'Drama Engine (B-170 round 4/4b/4c/4d) implementation rules: binding architecture and data model, purity and determinism, no fallbacks, CEL-only rules, view-scoped prompts, hard content boundaries, journal-based edits, legacy isolation, naming, migrated seed content with provenance, guided editors, no script (no stages, counters, or arc-driven selection), genesis at every session start, and when to stop and ask.'
---

# Drama Engine Implementation Rules (B-170)

The binding architecture is `specs/Planning/B-170-rp-engine-holistic-analysis/ARCHITECTURE-V2.md`; the binding content
scope is `CONTENT-MIGRATION-PLAN.md` in the same folder; every table, payload, CEL path, diagnostic code, and event is
in `DATA-MODEL.md`; the character and genesis model is
`specs/Planning/B-193-character-relationship-genesis-model/DESIGN-SPEC.md`. Read your slice spec (`SLICE-Sx.md`) and
your task entry (`TASKS-Sx.md`) before editing; S2 work also reads `CONTENT-S2.md` and `EDITORS-S2.md`. These rules
restate the invariants (I-01..I-19) so every task inherits them.

**Encounter work also reads `specs/Planning/B-170-rp-engine-holistic-analysis/ENCOUNTER-ENGINE-REFERENCE.md`.** It is the
canonical safe-change reference for the encounter lifecycle (start/identity, kind and effective act budget, ladder,
finish/resolve/returns, the watcher's rendered return), the render/verify/extract/commit pipeline, the section-by-
section extension seams, and the symptom-to-owner recovery map. `NIGHT-INVARIANTS.md` is the six-invariant acceptance
checklist over it. When an encounter subsystem changes, update both pages in the same pass; a change that contradicts
the reference must fix the code or record the design change, never silently leave the doc stale.

**Budget/placement work also reads `specs/Planning/B-170-rp-engine-holistic-analysis/ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md`**
(D-379/D-379B; S1 landed 2026-12-14; S2 landed 2026-12-15 — its implementation record is that document's §13.11). The
D-227 `OpportunityActBudget(...) ?? situation.ActBudget` line is DELETED: the budget and the finish permission come
from the frozen `encounter-frame` — the per-kind `BudgetPolicyPacket`'s one persisted selector names one
`ActBudgetPolicy` matrix cell (one budget, one finish behavior). The private route (S2) is an explicit one-time actor
action: the frame's route fields are the one trigger source (`ApplyPrivateRouteReservation`, the frame's named route
producer per kind), a committed route appends the successor `encounter-frame`, and a completed frame never routes
again. Occupancy is the D-317 visible read (`AffairContext.HusbandVisible`): a concealed watcher is not a visible
occupant, a visible husband still blocks. The acts carry no relocation (the route is the producers' beat) and the
undress gate reads the place, never a bare `slipped-away` fact. Do not change the D-226 dynamic-budget semantics to a
hardcoded 2/4/8 patch; the source is the authored cell and the frame.

## Hard rules

1. **No fallback.** No literal defaults (`?? <literal>`, ternary defaults, `GetValueOrDefault(<literal>)`), no
   `catch { }` recovery, no "best effort" branches. Missing or invalid configuration throws with a named diagnostic
   that identifies the catalog kind, entry id, and field.
2. **Configuration lives in DB catalogs** (generic catalog storage, edited through the guided editors of
   ARCHITECTURE-V2 section 18.1 or markdown import). Never add behavior settings to `appsettings*.json`; appsettings
   is for infrastructure only.
3. **Domain code is pure** (`DreamGenClone.Domain/RolePlay/Drama/**`): no I/O, no `DateTime.Now` / `UtcNow`, no
   `Random` / `Random.Shared`, no LLM calls, no `Guid.NewGuid()` inside decision logic (ids are passed in), and no
   `double` in state or CEL arithmetic (`decimal` only, `DATA-MODEL.md` section 0).
4. **Randomness only through named seeded streams**; every draw is recorded in the step plan.
5. **LLM calls only through the Drama role clients**, each resolved by its own `AppFunction` via
   `IModelResolutionService`; every call is journaled.
6. **The prose model never decides a load-bearing outcome.** Outcomes come from checks in the `StepPlan`; render
   prompts carry the beat contract.
7. **Character prompts are built only from that character's `ActorView`.** Never pass the reader transcript, the
   narrative close, or another agent's private or unnoticed covert text into a character prompt.
8. **Hard content boundaries are filters.** Never turn them into weights; a steer can never override them.
9. **Every predicate and effect is CEL.** No behavioral formulas in C#.
10. **Every decision emits a Drama debug event** through the existing `RolePlayDebugEventSink`; keep payloads compact
    and reference journal ids instead of embedding prompts.
11. **Edits truncate the journal.** Never mutate committed state in place.
12. **Legacy isolation.** Never reference `NarrativePhase`, `NarrativeGateProfile*`, `ScenarioLifecycleService`,
    `ScenarioSelectionService`, `ThemeMachine*`, `ClimaxBeatEntry`, `IClimaxBeatRepository`, `DecisionPointService`,
    `SteerGenerationJobHandler`, `RolePlayAdaptiveStateService`, `CharacterStatProfileV2`, the legacy prompt slots,
    `WifeWillingnessCalculator`, or `RolePlayDerivedFormulaEvaluator`. Do not edit legacy RP files unless your slice
    spec lists the touch point (routing or shared-component extraction only). The allowed legacy dependencies are listed
    in `SLICE-S2.md` section 6 and enforced by the isolation test.
13. **Tests.** Table-driven tests for domain logic; contract tests over recorded fixtures for LLM adapters; replay
    tests for determinism; the full suite stays green. Live harness runs are never part of the default test run.
    Before a live write, verify the harness executable is not Low-labeled (see
    `DreamGenClone.SessionHarness/README.md` § "Integrity preflight before a live write"); a Low-integrity exe makes
    SQLite report the writable dev DB as `attempt to write a readonly database`.
14. **Naming.** Use `Drama`. `StoryEngine` is taken by story mode and `RolePlayV2` by the adaptive-state tables.
15. **Content ships with the code (I-15).** A catalog kind is not done until its migrated or generated seed entries
    exist in the content pack (`CONTENT-MIGRATION-PLAN.md` fate map) and a new session runs without manual data entry.
    Never leave a kind empty and never ask the operator to author content to make a feature work.
16. **Seeding is a data migration, not a fallback (A-33).** Seed entries live in the versioned content pack
    (`content/drama/<Kind>/<entryId>.md`, format in `DATA-MODEL.md` section 10) and reach the catalog tables only
    through the idempotent seeder or its DbQuery command,
    which never overwrites operator-edited entries. Runtime code reads catalog tables only; it never reads pack files
    and never substitutes seed values for missing configuration.
17. **Provenance (I-17).** Every seeded entry records its sources (legacy table + row id, corpus file + section, or the
    conversion prompt id for generated entries) and a plain-language description of its runtime effect.
18. **Guided editors (I-16).** Editor UI follows ARCHITECTURE-V2 section 18.1: pickers instead of raw ids, no JSON
    required, field help with examples, the CEL builder, previews, and versioning. Extend the existing scenario editor
    and session-creation flow and reuse shared components; never fork them or ship a wireframe form.
19. **No script (I-18).** Never add a stage, phase, or cursor; never make anything eligible, decided, or more intense
    because of a step or turn count or a threshold gate (counters may only suppress repetition); never let selection,
    checks, or intensity read an arc recognizer; every storylet has an initiator (a character with an intention, or
    `World`); contracts describe only the current moment. If a spec or task asks for an ordered sequence of situations,
    stop and report it - that is the legacy phase system under a new name. State predicates are fine (a character
    wants something when its own state says so); a counter or a copied legacy gate rule as the cause is not.
20. **Genesis starts every session (I-19, A-45, A-46).** No session takes a step without an accepted genesis seed
    journaled as step 0. Genesis never invents the cast (O-14) and never samples, proposes, or edits hard limits
    (O-16); numbers are drawn on seeded streams and only categorical or narrative items come from the LLM.

## When something is unclear

Stop and report the ambiguity. Do not guess a value, invent a default, or add a fallback branch "to be safe". If the
spec cannot express what the task needs, it needs an architecture change request (ARCHITECTURE-V2 section 25), not a
local workaround.

## Working protocol: the spec is the authority (anti-drift)

Drift happens when a model answers from its own reasoning instead of the binding documents, then changes the code — or
the design — to match that reasoning. The rules below exist to make drift detectable before it is committed, and they
bind every change in the `applyTo` scope.

**P1. Cite before you claim.** Any statement about how the engine is *supposed* to behave cites a document and section
(`ARCHITECTURE-V2 §11.4`, `DATA-MODEL §4.2`, `DESIGN-SPEC §3.1`). If you cannot cite it, you do not know it: go and read
it. Never describe intended behaviour from memory or from what the code appears to do — code shows what *is*, never what
*should be*.

**P2. Classify before you change.** Every issue resolves to exactly one of:

- **DESIGN GAP** — the spec is silent, ambiguous, or contradictory. The fix is a spec change (ARCHITECTURE-V2 §25), and
  only the operator can authorise it. Do not implement around it and do not invent a mechanism.
- **IMPLEMENTATION GAP / BUG** — the spec says it, the code does not do it. The fix is code. The spec is not to be
  edited to match the code, not even "to keep them consistent".

Record the classification, with its citation, in `ISSUES.md` (same folder as the specs) before touching code. An issue
with no classification does not get worked on.

**P3. The code is wrong until proven otherwise.** When code and spec disagree, the default assumption is that the code
is wrong. The reverse — editing the design to match what was built — is how this project drifted, and it is forbidden
without an explicit operator decision recorded in `EXECUTION-PLAN.md`.

**P4. No claim without evidence.** "It works", "it is implemented", "it is wired" are not findings. A finding is a
query result, a test name, a journal row, a log line, or a rendered page. Report the evidence inline, not the
conclusion alone.

**P5. A test that bypasses the operator path is not coverage.** Scripted clients, fakes, and pre-built state prove the
pipeline around a feature, never the feature. A feature is implemented only when something exercises the path the
operator actually uses — the real client, the real catalog, the real page — or when a test asserts the user-visible
effect (state changed, fact recorded, next beat different).

**P6. One change, one proof.** Every work item ends with a before/after that a reader can check without trusting the
author. "The tests pass" is not a proof when the tests did not cover the thing that was broken.

**P7. Trace the whole chain before declaring a cause.** A symptom ("nothing happens", "it cannot end") is not a cause.
Follow the chain end to end — catalog entry → plan → render → verify → extract → reconcile → commit → state → next
selection — and state where it breaks. Earlier links often look healthy while the break is later.

**P8. Do not fix by removal.** Deleting a guard, loosening a check, or disabling a knob to make a symptom disappear is a
design change (P2) and requires the operator. If a test fails because a real behaviour is missing, the failure is the
finding.

**P9. Generated artefacts are never hand-edited.** Everything a tool writes — `content/drama/**`, migration output, the
pack manifest (`pack.json`), seed output, and any ledger or debt list — is a build product, not a source. When generated
output disagrees with its source, fix the source (the database row, the converter, or the seed input) and regenerate;
never edit the output to make a diff tidy. A clean diff is not a reason to touch generated output, and a dirty diff that
reflects the real source is the correct outcome. If a row appears in generated output that should not exist, the fix is
still at source, but "looks duplicate in the generated output" is not evidence that the row is redundant: check who else
consumes it (a legacy engine, another tool) before deleting, then remove the genuinely stale row with a targeted,
reversible delete after a backup, and regenerate. (Incident: a duplicate-looking `## Source` line was a real legacy
mapping, and the correct fix was the generator.) Never add another author's violation to a debt list; fix it or report
it.

## Character-driven outcomes program (operator direction, 2026-11-29)

`specs/Planning/B-170-rp-engine-holistic-analysis/CHARACTER-DRIVEN-OUTCOMES-PLAN.md` is the binding program plan for
cast parity and outcome variety (wife, husband, other man, second other man; the divergence instruments; click
calibration; the funnel audit). Its **RULING LOG (§5)** is the authority for what the operator has already decided —
never re-ask a ruled question — and its **DECISION QUEUE (§5)** is what the operator must still choose: present those
options with pros/cons and a recommendation in outcome language, and never decide one yourself. The plan is the
approval unit: once a step's rulings are taken, execute it end-to-end and report once. The plan's §7 SESSION LOG is
the cross-session resume point: read its tail before starting, and append your entry (done / evidence / unproven /
next) in the same pass before reporting — not logged = not done.

## Also obey

`.github/copilot-instructions.md` (RP-engine change gate, never kill the web app, no `git restore`, tests green,
shared components, DbQuery for database work), `.github/instructions/razor-editing.instructions.md` for `.razor`
files, and the RP no-fallback contracts.
