# D-558 / D-459 / D-226 — Act Variety, Encounter-Scoped Register, and Situation+Arousal Pacing Plan

**Status:** Approved by operator (2026-12-27); implementing.
**Scope:** Drama Engine act selection (`AgentPolicy`, `AgentDirector`, `DramaStepPlanner`, `DramaStepOrchestrator`, `ActRegisters`, `EngineSettings.director`, `PayloadSchemaValidator`, `DramaKindDescriptors`, `content/drama/EngineSettings/engine.md`).
**Reconciles:** D-226 (short urgent quickie starts high vs. long lingering encounter builds from state), D-459 (rolling recent-use preference), D-462 (menu-based, no ladder or rung-order gates), D-519 (open-act continuation preserved), D-522 (act preferences never override better-aligned non-acts), D-558 (act variety and progression within/across encounters), and I-18 (no step/turn/act counters driving intensity).

---

## 1. Root Cause (`[journal: d5d7bda7]`, `[code]`)

1. **Flat base tie (`AgentPolicy.cs`):** Every wife act scores `Alignment = 0.90m` (`OwnPleasure`) and every man act `1.10m` once `MayPreferAct` or `OpenActCode` is set. `Salience` and `IntentionStrength` are unused; `Interest` is a `0.95m..1.00m` shave so all interest-100 acts tie identically and go to `director.agent-tiebreak`.
2. **D-519 continuation (`1.25 × 1.10 = 1.375`):** Repeats whatever act opened for `maxOpenActContinuationBeats = 1` beat.
3. **Multi-code families bypass per-code cap (`DramaStepPlanner.CountOpenActBeats`):** Grinding has three rung codes (`1g`, `2e`, `4c`), so when `4c` finishes its continuation beat, the flat tie can pick `2e` and re-arm continuation (`4c → 4c → 2e → 2e`).
4. **Cross-encounter register leak (`ActRegisters.LatestKind`):** Pair-wide with no encounter-open step floor; `act-register: hesitant` from an earlier encounter (`enc:8:3` step 13) leaked `×1.10` into `enc:22:4` step 24.
5. **D-226 inert after D-462/D-527 (`EncounterFrameResolver.cs`, `AgentPolicy.cs`):** `EncounterFrameResolver` maps `EncounterTime` (`Brief`/`Some`/`Long`) to `DurationIntentKind` (`Urgent`/`Ordinary`/`Lingering`), but `AgentPolicy.Propose` never reads `DurationIntent` or live arousal band-fit — so a 2-beat quickie and an 8-beat lingering encounter have identical act scoring.

---

## 2. Design Contracts

### 2.1 Encounter-scoped register (`ActRegisters.LatestKind`)
- Add `int? minStepIndex = null` to `ActRegisters.LatestKind(facts, wifeId, otherId, minStepIndex)`.
- Expose `EncounterId.OpenedAtStep` (computed from the already-validated canonical `enc:<openedAtStep>:<sceneNumber>` string).
- Both live callers (`DramaStepPlanner.cs` and `DramaStepOrchestrator.cs`) pass `scene.EncounterId?.OpenedAtStep` so `act-register` facts written before the current encounter opened are ignored.

### 2.2 D-459 rolling last-N beats act-family recent-use penalty (`AgentPolicy.Propose`)
- New required UI-backed settings in `EngineSettings.director` (fail-fast `DRAMA-CFG-002` when missing/invalid):
  - `recentActFamilyWindow` (`int >= 0`, authored `8`): number of most recent committed `intimacy-step` beats for the pair (rolling across encounters) to inspect.
  - `recentActFamilyPenalty` (`0 < decimal <= 1`, authored `0.75`): multiplier per recent hit of the candidate's act family (`FinishMoveSelector.ActFamilyOf(code) ?? code`).
  - `recentActFamilyPenaltyFloor` (`0 < decimal <= recentActFamilyPenalty`, authored `0.40`): minimum penalty multiplier so repeated acts remain selectable when no unplayed act is legal.
- Applied **only when `continuation == 1m`** (preserving D-519's active continuation beat).
- Keyed by **act family** (`grinding`, `manual`, `oral`, `penetrative`, or exact warm-up code when `ActFamilyOf` is `null`), so `1g`/`2e`/`4c` all share `"grinding"`.

### 2.3 D-226 situation + character-arousal band-fit preference (`AgentPolicy.Propose`)
- New required UI-backed settings in `EngineSettings.director` (fail-fast `DRAMA-CFG-002` when missing/invalid):
  - `actBandFitSpread` (`0 <= decimal <= 0.25`, authored `0.03`): per-band drop `1 - spread * |actBand - targetBand|`.
  - `actBandFitFloor` (`0 < decimal <= 1`, authored `0.79`): minimum band-fit multiplier.
- Pure state + authored frame calculation (no step/turn/act counters driving intensity — honors I-18):
  - `heat`: `max(affect.arousal, need.climax) / 100` for `OwnPleasure`; `max(affect.arousal, drive.pursuit) / 100` for `PursueSex` (clamped `0..1`).
  - `targetBand` (clamped `1..8`):
    - `DurationIntentKind.Urgent` (brief/quickie, e.g. 2 beats): `6.5 + 3.0 * heat` (opens at the highest state-admitted band).
    - `DurationIntentKind.Ordinary` (some, e.g. 3–4 beats): `3.5 + 3.5 * heat`.
    - `DurationIntentKind.Lingering` (long, e.g. 5–8 beats): `1.5 + 4.5 * heat` (starts lower when cool, opens mid/high when already heated, and climbs naturally as acts raise arousal and D-459 penalizes played families).
    - `null` (pre-encounter / no frame): `1.0 + 7.0 * heat`.
- Applied **only when `continuation == 1m`**; since both factors are `<= 1.0`, they never lift an act over a better-aligned non-act (preserves D-522) and never act as a gate (preserves D-462).
- With `actBandFitFloor = 0.79` and `recentActFamilyPenalty = 0.75`, any unplayed legal family (`>= 0.79`) outscores a recently played family (`<= 0.75`), while among unplayed families the situation + arousal band-fit chooses the intensity.

### 2.4 D-519 continuation preserved
- `maxOpenActContinuationBeats` remains `1` (per-code), preserving D-519 continuity and multi-position penetrative continuation in long encounters.

---

## 3. Verification Plan
- Targeted tests:
  - `ActRegisters` encounter scoping (prior encounter `act-register` ignored; current encounter `act-register` returned).
  - `AgentPolicy`:
    - Rolling D-459 family penalty (`4c` landed → `2e` penalized, unplayed `oral`/`manual`/`penetrative` wins; active D-519 continuation on `4c` still wins; floor prevents zeroing when only played families remain).
    - D-226 situation + arousal band-fit (2-beat `Urgent` opens high vs. 8-beat `Lingering` cool opens lower vs. `Lingering` high-arousal opens higher; D-522 display protection preserved).
    - Missing/invalid new `DirectorPolicySettings` fields fail `DRAMA-CFG-002`.
  - `DramaStepPlanner` passes `DurationIntent` and rolling `RecentActFamilyCounts` + encounter-scoped `OpenActRegister`.
  - `PayloadSchemaValidatorTests`, `DramaKindDescriptorsTests`, `PurposeBuiltEditorWiringTests`.
- Content pack manifest + dev DB seed (`drama-core` version bump).
- Design docs updated in the same pass: `DECISIONS.md`, `DRAMA-ENGINE-INTENT.md`, `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md`, `DRAMA-BACKLOG.md`, `HOLISTIC-STATE-2026-11-29.md`.
