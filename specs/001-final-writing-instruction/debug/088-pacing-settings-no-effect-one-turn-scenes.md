# 088 — Pacing/Tempo/Span settings appear to have no effect; NSFW scenes always resolve in one turn

**Created:** 2026-11-10
**Status:** Analysis complete, plan pending approval
**Session examined:** `8bc36efb-b235-485b-8675-b98ad7754e59` ("Campground Intimacy", 264 interactions, Sept 3 → Nov 11)

## Report

User reports that the continuation settings (Pacing / Beat Style / Time Shift / Granularity) "simply have no
effect": with Pacing=Slow the user expects a scene moment to be drawable over several turns (2–10, not
hardcoded), and with fast settings many moments per turn. Instead every scene — most visibly NSFW Climax —
begins and ends within a single turn. User suspects the "+1 character" (position 2+ actors) is involved.

## Analysis

### Verified facts (from stored `promptText` in `Sessions.PayloadJson.interactions`)

1. **The sticky `ContinuationOverride` on the session is:**
   `pacing=0 (Slow), beatScope=0 (Single), timeShift=2 (Medium), granularity=2 (Macro)`,
   `forceMultiEncounterClimax=true`, `forceAftermathHusbandContrast=true`.

2. **The prompt renders the DERIVED pair, not the raw quartet** (`SceneDirection.Tempo`/`Span` are computed
   properties; `ContinuationOverrideSlot` was retired in B-085; `FinalInstructionSlot` renders Tempo + Span):
   - `Tempo = TempoFrom(Slow, Medium, Macro)` → **Linger** (Pacing=Short-circuits to Linger; TimeShift and
     Granularity are ignored in this branch).
   - `Span = SpanFrom(Single)` → **Moment** → turn budget = **1**.

3. **Because budget=1, `isFinalBeatTurn = (0+1) >= 1` is ALWAYS true.** Every position-1 prompt since
   2026-09-23 (ixn [149] through [252] today) contains:
   - `HARD CONSTRAINT — Tempo: Linger. This is the final turn of this moment — conclude it now …`
   - `HARD CONSTRAINT — Span: Moment. This moment lasts a single turn — resolve it now.`

   **The model is obeying the prompt.** The settings DO reach the prompt and ARE followed — the configured
   combination itself commands one-turn resolution.

4. **Two of the four raw settings are dead controls.** Raw `TimeShift` and `Granularity` have no prompt
   consumer anywhere in `Prompts/` (grep verified). They only feed `TempoFrom`, and when Pacing=Slow they are
   ignored entirely. The popup still displays them ("Time Shift current: Medium — Hours to half a day",
   "Granularity current: Macro — One response = a day") as if active.

5. **When the override was coherent, it worked.** Sept 23 (ixn [137]–[148]) the override produced
   `Span: Scene` (budget 3): prompts cycled "turn 1 of 3 — establish it only, do NOT conclude" → "turn 2 of 3
   — develop it further" → "turn 3 of 3 — bring it to its climax now", and the model held the act across
   three rounds without concluding early. The mechanism works when configured coherently.

6. **Position 2+ (the "+1 character") get no duration constraint.** Subsequent actors receive only
   `Subsequent actor: The first actor has set the pace — continue the beat at that pace…` — no beat position,
   no "do NOT conclude" negative (per B-094/D-1). The response that *completes* a moment is therefore
   unconstrained by Span even when the lead actor's Span says otherwise.

7. **Encounter boundary counting is interaction-based.** With 3 actors + 1 narrative per round, the
   `minIxns=4` multi-encounter guard is satisfied within a single round (ixnInEnc 1→4), so an encounter can
   never be forced to span more than ~1 round in multi-actor sessions (verified: [158] encStart → [161]
   encBoundary, exactly 4 interactions).

### Root cause

The stored override `BeatScope=Single` (Span=Moment, budget=1) is the dominant duration control and it
commands one-turn resolution on every prompt; `Pacing=Slow` only sets density (Linger) and, with budget=1,
always renders Linger's *final-turn* wording ("conclude it now") instead of its hold wording. The user's
intent ("slow = moments drawn over several turns") is expressed by **Span**, not Pacing — and the UI presents
the dead raw fields (Time Shift, Granularity) as if they were active while showing the contradictory
"Resolve this moment in one turn." text under Beat Style without flagging that it defeats the Slow setting.

## Plan (approved 2026-11-10 — items 2, 3, 4, 5; item 1 dropped per user: "Don't touch session data")

1. ~~Data fix~~ — **dropped by user decision**; the override will be corrected via the UI by the user.
2. **Code — `ContinuationSettingsPopup.razor`:** show the derived effective Tempo/Span consequence; mark raw
   Time Shift / Granularity as inert when a set Pacing/Tempo makes them dead; warn on stored Slow+Single.
3. **Code — `FinalInstructionSlot.cs` (design change vs B-094/D-1, approved):** give positions 2+ the Span
   stage line on NON-final beat turns ("turn x of y — develop it further, do NOT conclude, end mid-action");
   keep the existing subsequent-actor line on the final beat turn.
4. **Code — configurable turn budget (approved):** UI-backed per-override turn budget (1–10) that replaces
   the hardcoded 1/3/5 mapping when set; wired through `ContinuationOverride` → resolver → prompt slot and
   engine beat cursor.
5. **Code — encounter guard counts turns (approved, user clarification: "there is no lead actor, it should
   be using Turns not interactions"):** the multi-encounter minimum-length guard must count user turns
   (rounds), not raw generated interactions.

## Resolution

Implemented 2026-11-10 (all changes forward-only):

- `DreamGenClone.Domain/RolePlay/SceneDirection.cs` — added `TurnBudget` (explicit override budget)
  and `EffectiveTurnBudget` (explicit budget wins, else the Span preset mapping Moment=1/Scene=3/ExtendedArc=5).
- `DreamGenClone.Web/Domain/RolePlay/ContinuationOverride.cs` — added `SpanTurnBudget` (1–10, UI-backed),
  included in `HasSceneDirectionOverride`.
- `DreamGenClone.Web/Application/RolePlay/ContinuationOverrideResolver.cs` — carries `SpanTurnBudget` into
  `SceneDirection.TurnBudget`; `ValidateCoherentOverride` fails fast on out-of-range budgets; new
  `ResolveTurnBudget` single decision path shared by the prompt slot, the engine beat cursor, and the
  encounter guard.
- `DreamGenClone.Web/Application/RolePlay/Prompts/Slots/FinalInstructionSlot.cs` — beat budget now comes
  from `EffectiveTurnBudget`; positions 2+ receive the Span stage line on NON-final beat turns
  (supersedes B-094/D-1 for non-final turns, user-approved) so the completing actor can no longer resolve
  the moment while the lead actor holds it; on the final beat turn position 2+ get no Span line.
- `DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs` — `ResolveBeatStyleTurnBudget` uses the
  same `ResolveTurnBudget` path; `TurnsInCurrentEncounter` now counts USER TURNS only (increment gated to
  `InteractionType.User`; the pipeline-run increment removed — it double-counted); the multi-encounter
  premature-advance guard floor is the resolved Span turn budget (was hardcoded `minIxns=4` interactions).
- `DreamGenClone.Web/Components/Pages/ContinuationSettingsPopup.razor` — Span row gains the turn-budget
  input (1–10) with description; raw Time Shift / Granularity rows are annotated "inactive: only read when
  Pacing is Fast" (they have no prompt consumer otherwise); a visible warning fires on the Slow+Single
  combination; `SpanTurnBudget` round-trips through the popup.
- Tests updated/added: `TempoSpanDirectiveTests` (subsequent-actor Span hold on non-final turns, no Span on
  final turn, explicit budget rendering, Moment budget-1), `SceneDirectionConsolidationTests`,
  `TempoSpanUiFlowTests`, `ContinuationOverrideResolverTests` (budget carry/resolve/range validation).
  Note: two `??` usages were restructured to `HasValue ? : ` ternaries to satisfy the B-176 no-fallback
  guard (F1) without growing the debt list.

## Validated

- Build: full solution 0 errors.
- Tests: targeted classes 233/233 pass (incl. `RolePlayNoFallbackGuardTests`); full RolePlay suite re-run —
  see final summary. One flaky pre-existing Drama test (`DepartureStarvationTests`) failed twice and passed
  twice across runs; Drama code has zero references to the changed files.
- [ ] pending user validation: clean build + fresh RP session with the override set to Tempo=Linger +
  Span=Scene (or a turn budget) via the popup.
