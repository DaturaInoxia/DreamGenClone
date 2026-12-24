# D-527 Specialist Handoff 04 — Advance, Join, Per-Act & Finish Consent + Per-Viewer Display

**Status:** PHASE 3 IMPLEMENTED IN CODE/CONTENT; operator-session lifecycle acceptance remains open.
**Addresses:** Challenge #5 (strict separation of join / per-act / finish consent, partial refusal/defer without silent
man substitution), `I-42` (per-agent display debt), `DisplayWitness` `thrills` knowledge gap (`[code: DisplayWitness.cs:447]`),
and `I-50` (`AdvanceResponse` C# weights & silent fallbacks).

**Implementation record (2026-12-21):** `[code; test]` `AdvanceMatrix` now evaluates join and per-act responses before
selection, reports refusal/defer/compromise against the exact bound target, and keeps join consent separate from the
other participants' act consent. Finish permission remains a separate per-finishing-man menu. `DisplayResponseMap`
is read per wife/viewer and `AgentDirector` receives that viewer's own debt; `DisplayWitness` persists
`hides-knows` for knowledge outcomes that the wife does not learn. `AgentDirector` uses only the viewer-keyed map for
display-debt proposals, with no legacy single-pair debt fallback. `AdvanceResponseSettings` requires persisted
bands, formula coefficients and deferral minutes; the existing `DramaKindDescriptors` editor exposes the policy.
`AcceptedAdvanceGate` no longer duplicates per-act decisions or retains the dead immediate-band-one branch. Targeted
tests: **184 passed, 0 failed** (the approved filter plus `AgentDirectorTests`). **At the 2026-12-21 snapshot,** the
join-target test did not yet prove refusal/defer/compromise effects or the accepted membership fact; those gaps are
covered by the 2026-12-22 implementation update below. Operator-session acceptance remains open.

**Phase 3 implementation update (2026-12-22; supersedes the remaining join-target gap above):** `[code; test]`
`AdvanceMatrix` evaluates only the joining man when the wife initiates, or the wife when the joining man initiates;
the initiator's own initiation is the required assent. Refuse/compromise/defer answers retain their
`advance-answered`/verdict effects and never add membership. Acceptance writes `encounter-joined` with the durable
encounter, concrete joining agent, wife, and the join storylet's required `joinPath`; existing men are not join targets
or vetoes. `CatalogValidator` requires the pinned FactType; `PayloadSchemaValidator` rejects missing/invalid authored
paths with `DRAMA-CFG-002`, and `ActiveEncounterRegistry` rejects malformed committed membership with
`DRAMA-CFG-003`. `AdvanceResponseTests`, `AdvanceMatrixTests`, `CatalogValidatorTests`,
`PayloadSchemaValidatorTests`, and `EncounterIdentityGapTests` pass in the combined **279/279** targeted filter,
including `PackValidityTests` and `PackCatalogValidationTests`.
Operator-session acceptance remains open; no session harness was run.

---

## 1. Three Strictly Separate Consent Layers (Challenge #5)

Never conflate display attention, joining a room/scene, performing a physical act, and permitting a finish landing:

| Layer | Question Answered | Trigger / Fact | Who Answers | What It Does NOT Grant |
|---|---|---|---|---|
| **0. Display Exchange** (NOT consent!) | Did viewer `V` notice/take her seduction? | `displayed {a: wife, b: V}` → `display-answered {a: wife, b: V, how: taken\|refused}` | Viewer `V` only (per-viewer!) | **ZERO contact consent.** Sets `DisplayResponseMap[(wife, V)].Owed = true` for `V` ONLY until `V` commits `advance-started {a: V, b: wife}` (D-508/D-516/D-520). |
| **1. Join Consent — RULED B** (`kind: 'join'`) | May outside man `M` enter open encounter `E`? **Only M and the wife answer**; there is NO existing-man join vote and NO `requireExistingMenConsent` gate. | `advance-answered {a: initiator, b: target, kind: 'join', encounter: E, verdict}` → on required accept: `encounter-joined {encounter: E, scene, agent: M, by, path}` | Independent `AdvanceResponse` for: (a) joining man `M` and (b) `wife` (if not initiator). An existing man is not a join target and cannot veto/approve the new man's entry. | Does **NOT** grant blanket consent to arbitrary higher-band acts, to using M in a specific act, or to intense finishes. Existing men retain their own per-act/boundary refusals; a join never downloads their consent onto a new shared act. |
| **2. Per-Act Consent** (`kind: 'act'` / `'formal'`) | Does every non-initiator participant accept THIS act at THIS band right now? | Evaluated **pre-pick** by `AdvanceMatrix` against raw uncapped willingness & `EngineSettings.advanceResponse.bands[band]`; journaled as `advance-answered {kind: 'act', ...}` per target on selected beat. | **Every** non-initiator participant in the bound beat (`wife` when man initiates; `man` when wife initiates; EVERY other participant in a multi-man act!). | Does **NOT** grant consent for a different man, a higher band, or an intense finish! |
| **3. Finish Consent & Menu** | Which finish landings are permitted for THIS finishing man `M` right now? | `FinishMoveSelector.Permitted` (act family + `Requires` + wife's hard limits + soft-limit dominance line) + `FinishSelectionPolicy.PermittedMoves` (`wifeHeat >= EngineSettings.finish.intenseWifeHeatThreshold` for `Intense: yes` facial/pearl). | Evaluated from wife's current state, hard/soft limits, `(wife, M)` heat, and `M`'s assertiveness/ejaculation — NEVER Dean's stats when Sam is finishing! | A prior accept on a handjob/oral act NEVER unlocks a hard-limited finish or bypasses the wife-heat gate for an intense facial! |

---

## 2. Partial Refusal / Compromise / Defer Without Silent Substitution

When a multi-target advance (group proposition, mid-encounter join, or 2-man act) receives mixed answers across targets
(e.g., `Dean: accept`, `Sam: refuse`, or `Sam: compromise`, or `Sam: defer`):

| Verdict Pattern | Engine Behavior (NO silent substitution of another man!) | Diagnostic / Route |
|---|---|---|
| **Wife or joining man = `refuse`** on a `join` beat | Join does **NOT** write `encounter-joined`. The refusing target's `advance-answered {verdict: 'refuse'}` (+ per current semantics `advance-refused`) commits; the joining man is marked `Declined`; **the existing encounter (`Becky + Dean`) stays open and continues!** An existing man's refusal is NOT a join veto, but remains binding for acts that would include him. | Subsequent join attempts by that man fail `advance:refused:<SamId>` until configured state/rebuff conditions change; a wife refusal follows the existing wife response/rebuff semantics. |
| **Any target = `refuse`** on a `2-man act` candidate (pre-pick) | That `(2-man act, {Dean, Sam})` candidate is marked ineligible (`opening:response-refuse:<SamId>`) **pre-pick**. Selection NEVER swaps in Man 3 silently; `AgentDirector` naturally chooses among the remaining legal candidates (e.g., a 1-man act with Dean, a lower act, or social/route). | Director panel displays exact blocked target name and raw willingness vs band floor. |
| **Any target = `compromise`** | Withholds the highest eligible act band **for that specific target `(initiator, target)`** (`AdvanceMatrix.HasPendingCompromise(facts, wifeId, targetId)`) until an act with that target lands or a newer answer arrives — so a lower counter-act with Sam is offered without artificially capping Dean! | Named `advance:compromise-ceiling:<targetId>` on withheld higher bands. |
| **Any target = `defer`** | Writes `secret-meeting` at `clock + EngineSettings.advanceResponse.deferralMinutes` for `(initiator, target)`. On a pre-scene formal advance, enters `EncounterPhase.Deferred` for that target only (never blocking an already-open separate encounter with another man!). | Named `opening:response-defer:<targetId>`. |

---

## 3. Per-Viewer `DisplayResponseMap` & `DisplayWitness` `thrills` Fix

1. **`DisplayResponseMap.ReadAll(facts, wifeId, otherManIds)`** (`DisplayResponseState.cs`):
   - Computes one `DisplayResponseSnapshot` per `(wifeId, manId)` pair.
   - `AgentDirector.Decide` (`AgentDirector.cs:242`) passes:
     `MayAnswerDisplayResponse: input.DisplayResponses.IsOwedFor(wifeId, agentId)`
     — fixing `I-42` where Dean's display debt previously locked Sam out of all non-overture proposals!
   - `StoryletSelector.ApplyThread` watch-lane exemption checks `WritesAdvanceStarted` for the **specific bound man** whose display debt is owed.
   - Multi-viewer display (`display.multi-viewer`): writes independent `displayed`, `advance-answered`, and `display-answered` facts per viewer; each viewer who answers `taken` incurs his own independent debt.
2. **`DisplayWitness` `thrills` knowledge bug (`[code: DisplayWitness.cs:446-474]`, `ACT-SITUATION §3`, session `4eec4d96`):**
   - Verified in code: `DisplayWitness.EffectsOf` (`:447`) ONLY writes `fact('hides-knows', ...)` when `response == Pretends`. When `response` is `Thrills` (voyeurism), `DoesNotCare`, `ConfrontLater`, or `ParticipateLater` — ALL of which resolve `knowledge: 'knows'` — **zero** knowledge fact is committed, so `SituationKnowledge.Of` returns `Unaware` on the next beat!
   - **Landed (Phase 3):** knowledge-knows responses where the wife does not learn, including `Pretends`,
     `Thrills`, and `DoesNotCare`, emit `hides-knows {a: husbandId, b: wifeId}`. Evidence:
     `DisplayPerceptionDecisionTests.Pretends_SeesAndGivesNoSign_AndWritesHidesKnows`,
     `AThrillShapedHusband_GetsTheThrillResponse`, and
     `AHighAcceptanceLowJealousyHusband_KnowsAndDoesNotCare_WithoutConfrontation`.

---

## 4. Removing C# Behavior Formulas & Fallbacks in `AdvanceResponse.cs` (`I-50`)

Verified `[code: AdvanceResponse.cs:93, 167-215, 310-350]` offenders to eliminate in Phase 3:
- Move hardcoded willingness weights (`0.45/0.35/0.20`, `0.40/0.25/0.20/0.15`, `0.50`, `1.15`), role weights (wife `0.15/0.10/0.20`, other man `0.20/0.15/0.10/0.05`), and `SecretMeeting.DeferralMinutes` (`60`) into persisted UI-backed `EngineSettings.advanceResponse`.
- Delete `TryDyad` silent `0m` fallback (`:346`): every principal pair in a seeded session has a `DyadRuntime` (require via `state.DyadDimension`, failing `DRAMA-CEL-003` / `DRAMA-CFG-002` on missing dyad!).
- Delete `CoupleSatisfaction` `catch (DramaConfigurationException ex) when (ex.Code == "DRAMA-CEL-003")` (`:337`): check `state.SpouseOf(agentId)` + `state.HasCouple(...)` explicitly; never swallow `DRAMA-CEL-003`!
- Delete `ActRungs.BandOf(code) ?? 1` (`:93`) fallback on acts: an act with an unparseable band fails `DRAMA-CFG-002` (non-act advances explicitly pass `band: 1`).
- Delete dead `AcceptedAdvanceGate.IsImmediateBandOneAct` branch (`AcceptedAdvanceGate.cs:79-85`, unreachable when `state != null`).
