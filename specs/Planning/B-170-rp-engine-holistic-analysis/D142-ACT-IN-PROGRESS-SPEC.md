# D-142 — ACT IN PROGRESS (spec v2, revised after review)

**Status: strategy v2; implementation landed in slices.** The original header "Nothing implemented" is retained in history
only — it is not the current state. The first implementation landed 2026-11-29 (the archive's D-142 landing report) and the
subsequent notes below record later changes (D-241, D-245 and onward). For the six-invariant night contract, the exact code
sites, tests and proof levels, read **`NIGHT-INVARIANTS.md`** in this folder; do not infer "nothing implemented" from this
2026-11-29 revision header. The spec body below remains the design rationale and the acceptance wording.

---

## Review responses (the ten findings)

| # | finding | decision |
|---|---|---|
| 1 | the one-act-per-beat conflict is unanswered | **resolved (§3)**: while an act is open the act storylet's "one act per beat" clause and its "a new act starting" must-not are **suppressed for that act** and re-emitted as "continue or escalate this act"; the suppression is a contract-builder rule keyed on the open act, with a content-visible marker. |
| 2 | a bonus cannot beat eligibility gates | **accepted**: the budget cannot make an ineligible finish eligible. §4 now separates **promotion** (what the budget does) from **eligibility** (unchanged gates), and adds a required **brief-path eligibility audit**; the acceptance is weakened to "the finish lands on the first eligible beat", not "within two beats". |
| 3 | existing finish machinery is ignored | **resolved (§5)**: the budgeted finish uses the **existing** `FinishAtCeilingInterestMultiplier` term (scaled, not stacked) and is **exempt from the escalation reservation** only on a budget-spent beat; acceptance asserts **ranking**, with the seeded stream pinned for a deterministic test. |
| 4 | "once per scene" contradicts interruption; rows don't partition | **resolved (§2)**: re-derived **per beat** as a pure function of journal facts, with four exhaustive kinds and an explicit precedence; the minutes column is **deleted** (nothing consumes it). |
| 5 | I-18 (no script) not reconciled | **resolved (§6)**: the budget is state-derived, bounded, named-constant, and documented as a **suppression/promotion** rule, citing I-18; a measured-evidence requirement is added. |
| 6 | where the numbers live | **resolved (§7)**: the kind table lives in **`PacingBudget` catalog entries** (the kind already exists, 3 active) with provenance; only the bonus multiplier is a bounded code constant with a named identifier. |
| 7 | clause leaks to the unaware husband position; fixed dressing | **resolved (§8)**: per-position scoping — the named-act clause goes to rendering participants only; the husband position gets a **soft** clause (no act named); the "brief quiet" dressing is **derived from the place's label**, not fixed words. |
| 8 | record has no subject args | **resolved (§9)**: `{a, b, code, what, started, scene}`; clearing is a **superseding fact** (`act-closed`), appended; group scenes carry the acting pair; facade scenes have no act record — **accepted and stated**. |
| 9 | missing tests | **added (§10)**: the contradiction case, no-matching-finish, the uncovered kind, mid-scene change, husband-position clause, group pairs, and the selector interaction; plus a debug event. |
| 10 | naming/placement duplicates SceneBrief | **resolved (§1)**: the kind and budget live on the **existing `SceneBrief`/`SceneFrame`** path (already journalled and replayed); no new `Situation` type, no new parallel request field. |

---

## 1. Where the scene's kind lives

The existing `SceneBrief` already carries the pacing budget, the committed beats and the window bands, is journalled on
the step and compared on replay. The scene kind and its act budget are added **there**, not in a new type:

```
SceneBrief.ActKind : facade | brief | private | open
SceneBrief.ActBudget : the number of act beats this scene allows before the finish is promoted
```

`open` is the fourth kind: a public/near-public place with no cover, no slip-away and no husband — the case v1's
three rows could not classify.

## 2. Derivation (per beat, pure, exhaustive, ordered)

Re-derived **every beat** from journal facts — not cached, not once per scene:

| precedence | kind | predicate (journal facts only) |
|---|---|---|
| 1 | `brief` | `cover{a,b}` in force **or** `slipped-away{a}` |
| 2 | `private` | the scene's place is private — `location.privacy ≥ the kind entry's `privacyFloor` (recommended: the entry carries it; otherwise the named constant `LocationMap.PrivateEnoughPrivacy = 67m`) — **and** no one else present |
| 3 | `facade` | the husband is present in the scene |
| 4 | `open` | everything else (the total case) |

The kinds are exhaustive by construction: `open` is the complement. A mid-scene change is therefore a **new kind on the
next beat**, and the budget is recomputed from the *current* kind plus the acts already landed in the scene. The
minutes column is deleted — `SceneBoundary` has no time-based close, and nothing consumes minutes.

## 3. The one-act-per-beat conflict (finding 1)

Every ladder act carries:

```
must-include: "The beat ends on this act, not on the next one: one act per beat."
must-not:     "a new act starting in this beat"
```

While an act is open, an act beat would carry both those and the continuity clause. **Resolution:** when an act is
open, the contract builder **suppresses** that act's one-act clause and its "new act starting" must-not, and emits in
their place:

> *"This beat continues the act in progress, or escalates it. It does not start a different act and it does not stop
> the open one."*

The suppression is keyed on the open act's code (not on a free-text match), is visible in the clause list, and is
covered by a test (`OpenAct_SuppressesTheOneActClause_AndReplacesIt`). This is a **code + content** change: the
suppressed text is in the storylets, so the change is a builder rule, not an edit of 18 files.

## 4. Promotion vs eligibility (finding 2)

The budget **promotes** the matching finish; it does **not** make it eligible. The finish gates are unchanged:
matching `intimacy-step` code, wife arousal ≥ 50, thrill ≥ 25, the other's arousal ≥ 45 + 0.35·stamina, his recovery
cooldown (2–8 beats since his last finish), the refusal guards, and the per-variant gates.

**Required before implementation: a brief-path eligibility audit.** For each of the 12 finishes, record on a real
seed whether the gates can be met in 1–2 acts (arousal, thrill, his arousal, cooldown). If a gate cannot be met, the
choice is explicit: change the content (with provenance) or accept that some briefs end without a finish and clear the
open act by the return. **Acceptance is weakened accordingly:** *the budget promotes the matching finish on the first
beat it is eligible; if none is eligible before the scene's last act beat, the act closes with the return and no
finish.*

## 5. Interaction with the existing finish machinery (finding 3)

`StoryletSelector` already owns:

- `FinishAtCeilingInterestMultiplier = 3m` — promotes a finish at the ladder ceiling;
- the escalation reservation (`EscalationReservationEveryBeats = 3`, finishes included);
- `SceneOrdinaryInterestCap`;
- `StopPointPolicy` (`finish-in-act` at arousal ≥ 85);
- the scenario's `sceneSatiety` CEL predicate.

The budgeted finish therefore **scales the existing term, it does not add a new one**:

```
finish interest = base interest × FinishAtCeilingInterestMultiplier × (budgetSpent ? BudgetFinishBonus : 1)
```

- `BudgetFinishBonus` = **1.5m**, a named code constant, bounded, never stacked with itself.
- **Amendment 1 (reviewer, required):** a budget-spent beat promotes the matching finish family **even below the
  intensity ceiling**. It keeps `FinishAtCeilingInterestMultiplier × BudgetFinishBonus` on that beat regardless of
  `LadderDepth ≥ Ceiling` — otherwise a brief at depth 1–2 never reaches the window ceiling and the promotion is dead
  code in its primary case. The bonus applies once and the ceiling term is never re-applied on top of it.
- A **budget-spent finish is exempt from the escalation reservation** (which otherwise excludes it), because the
  reservation exists to force variety and the budget is the stronger state signal; this exemption is bounded (once per
  scene) and journaled as `budget-finish-exempt`.
- **Acceptance asserts ranking, not landing**: a deterministic test pins the seeded draw stream and asserts that the
  matching finish is the top-ranked candidate on the budget-spent beat; the night asserts *that a finish lands* only in
  the aggregate (over N briefs, most end with one).

## 6. I-18 (no script) (finding 5)

The budget is a **counter that promotes and suppresses**, never a gate that requires an action. It is:

- **state-derived** (the kind of the current scene and the acts already landed);
- **bounded** (`0 ≤ acts ≤ 6`, one exemption per scene);
- **named** (`BudgetFinishBonus`, `PacingBudget` entry ids);
- **measured** (each night records `budget-spent`, `budget-finish-exempt`, and the finish that followed, in the debug
  events);
- cited in the code comment as **I-18**: *a counter may suppress repetition or promote an eligible outcome; it may not
  script a beat.*

## 7. Where the numbers live (finding 6)

- **The kind table and the act budget live in `PacingBudget` catalog entries** — the Kind already exists (3 active),
  it ships seeded with provenance, and it has an editor surface. New entries: one per kind (`facade`, `brief`,
  `private`, `open`) with `actBudget`, `finishAllowed`, and the precedence note.
- **The bonus multiplier** is a bounded salience constant in code (`BudgetFinishBonus = 1.5m`), beside
  `FinishAtCeilingInterestMultiplier`, with its measured rationale in the comment.

## 8. Clause scoping and dressing (finding 7)

- **Wife and other positions** get the named-act clause.
- **The husband position gets a soft clause** — *"Something is being kept from you; do not name it"* — never the act's
  name, never the pair's mechanics. Tested (`HusbandPosition_NeverReceivesTheNamedAct`).
- **The brief suffix is derived from the place's label** (`SceneBrief` already carries it): *"brief, quiet, half-undone,
  the party audible"* only when the place is indoors and the party is audible; a garden/corridor brief gets its own
  derived dressing, never the indoor words.

## 9. The record (finding 8)

```
act-in-progress {a: <agent>, b: <agent>, code: '3a', what: 'her hand on his cock', started: <beat>, scene: <n>}
act-closed      {a: <agent>, b: <agent>, code: '3a', how: finished|escalated|scene-closed|separated, scene: <n>}
```

- **Subject args** are mandatory (`a`, `b`) so a group scene names *whose* act is open; the record is written by the
  pair that lands it.
- **Clearing is a superseding fact** (`act-closed`), appended — never an edit of the open record.
- **Escalation** writes `act-closed{how: escalated}` then a new `act-in-progress` for the higher code.
- **Facade scenes have no act record** (display/facade beats write no `intimacy-step` and have no `betrayalWhat`) —
  accepted and stated: the facade is a *display*, not an act. **Superseded for the encounter lifecycle by D-241
  (2026-12-08):** the facade is one kind of the SHARED encounter, so authored contact acts that land under the facade
  still open `act-in-progress`, count against the facade's act budget, and may reach the matching terminal finish;
  resolve and return follow the same D-364 lifecycle. The old sentence "the facade ... has no finish" is obsolete and
  must not be used to weaken acceptance.

## 10. Tests (finding 9)

1. `OpenAct_SuppressesTheOneActClause_AndReplacesIt` — the contradiction case.
2. `BudgetSpent_PromotesTheMatchingFinish` — ranking on a pinned stream.
3. `BudgetSpent_NoEligibleFinish_ClosesWithTheReturn` — no matching finish for the open code.
4. `Open_IsTheComplement` — the third/uncovered case.
5. `MidSceneChange_RecomputesTheKindAndBudget`.
6. `HusbandPosition_NeverReceivesTheNamedAct`.
7. `GroupScene_RecordsTheActingPair`.
8. `BudgetFinishExemption_IsOncePerScene`.
9. `Facade_NeverFinishes` (already true by content).
10. A debug event `budget-spent` / `budget-finish-exempt` per beat, asserting id, kind, budget, acts landed.

## 11. Acceptance (weakened, per finding 2)

- **brief:** 1–2 acts; the matching finish **on its first eligible beat**; the return after it. If no finish is
  eligible, the act closes with the return — recorded, not a failure.
- **facade:** displays/contact, the husband present, the husband position never names the act; a landed contact act
  opens the act record and, when the facade budget is spent, reaches the matching terminal finish before resolve and
  return (D-241/D-364); displays alone are not an act and do not claim a finish. The old "no finish" wording is
  superseded.
- **private:** 3–6 acts climbing, a finish, an aftermath.
- **open:** contact only; no finish.
- No act beat anywhere without a kind that permits it.

## 12. Not in scope

The husband's stance/awareness (D-124/D-090/D-137), the night's ending (D-040/D-042), the prose rung over-classification
that fails act beats (separate defect), and the oral-finish code lists flagged in D-143.

---

## 13. Implementation order (reviewer-corrected)

1. **The eligibility audit** — `D142-ELIGIBILITY-AUDIT.md`, one row per finish × seed, dated, so "content change or
   accept no finish" is recorded rather than remembered.
2. **The `PacingBudget` kind entries** (and the schema amendment: exactly one of Mode/Kind, fail fast).
3. **§1 + §2 + §9 together** — the per-beat kind derivation, the `SceneBrief` fields, and the
   `act-in-progress` / `act-closed` records. The clause rule is unimplementable without the record it keys on, so
   these land as one change, not three.
4. **The builder suppression + continuity clause** (per-position scoping).
5. **The budget promotion** (Amendment 1) and its journaled exemption.
6. **The tests, then one night per kind.**
## 2026-12-13 — the encounter lifecycle correction (session 093d0854)

**The shared rule (watcher and non-watcher).** An in-act prose finish is a record, never the encounter's terminal
finish. `SceneBoundary` closes a scene on a `finish` only when `FinishTerminal.IsInAct(fact)` is false, so HER in-act
climax cannot end the pair's encounter. A `finish-in-act` plan and an explicit `EndsEncounter` outcome remain the
deliberate early-close paths.

**The open act's bounds.** The D-358 fallback exists only while the pair's latest scene is open and only reads
`intimacy-step` evidence stamped with that scene. Once `scene-close` is committed, no historical rung can resurrect
`OpenActAroundClause`. The active records are:
`ActContinuity.CurrentOpenScene`, `FactSceneIs`, and `AnExplicitClose_IsNotResurrectedByTheRungFallback`.

**The budget unit.** `ActsLandedInKind` counts distinct act-producing step indices. One planned act cannot spend two
units because it wrote an engine rung and a prose rung on the same step. Test:
`SceneActBudgetTests.ABudgetCountsAPlannedActOnce_EvenWhenTheStepCarriesTwoRungs`.

**The encounter frame is one value, and world beats cannot change it (D-368).** `SceneBudget` resolves the open scene's
kind, act budget and act count from the place recorded on `scene-open` and passes the same `SceneSelectionContext` to the
brief. `BuildSceneBrief` creates `SceneFrame.EncounterActBudget` / `EncounterSituation` from that context, and the prompt's
`BudgetMin`/`BudgetMax`/`BeatsRemaining` use them. The selected beat's own place still drives its prose, exposure and
situation; it does not re-derive the open encounter's budget. Supplying only one of the two encounter fields is a
configuration error, not a fallback. Tests:
`SceneActBudgetTests.AWorldBeat_UsesTheOpenEncountersBudget_NotItsOwnLocation`,
`SceneBriefBuilderTests.AnInterruptBeat_UsesTheOpenEncountersBudgetAndKind_NotItsOwnPlace`.

**The open-scene budget record is not null, and its spend flag is explicit.** `StoryletSelector.ApplyEscalationShare`
constructs `BudgetPromotion` for every open-scene beat (including a theme-reserved beat); `Spent` is the exact
`ActFinishAllowed && ActBudget > 0 && ActsLanded >= ActBudget` transition. The debug spend event remains emitted only on
that transition. Tests: `D142ActSituationTests.AnUnspentBudget_IsStillRecordedOnThePlan`,
`DirectedSelectionIgnitionTests.AReSelection_KeepsTheBaselinesBudgetRecord`.

**A commitment clause is not an act clause (D-367).** D-161 appends open-commitment clauses for the writer. The
orchestrator passes `RungOwnedClauses` to `RungEarned`: exactly the injected commitment clauses are excluded, so a missed
appointment does not turn a staged act into an `intimacy-attempt`, while every authored act/frame clause still vetoes.
Test: `RungEarnedTests.AnInjectedCommitmentClause_DoesNotVetoTheActRung_ButARealActClauseStillDoes`.

**The act's page is what the positions answer (D-369).** A selected `act.*` does not by itself put the act on the page.
`RepairLoop.RenderSceneAsync` must produce a non-empty shared scene and insert it into `sceneSoFar` before any
position render. The writer may answer in plain prose; an untagged reply arrives as `ParseFailed` (CH-001 + CH-004),
so D-259's recovery must cover that result as well as `Rendered`. The recovery is deliberately narrow: any other parse
error, or any `<` in the raw reply, remains the malformed-scene empty path. Session `4237d9ec` step 9 showed the failure
mode: the hand-brush scene existed in the LLM response but `RendersJson.scene` was null, and the positions replayed the
prior wine-glass beat. Tests:
`RepairLoopTests.Run_UntaggedSceneProse_IsKeptAndGivenToPositions`,
`Run_SceneWithMalformedTags_StaysEmpty`,
`Run_SceneRenderDoesNotParse_LeavesThePositionPublicAlone`.

**The stop clause resolves the generic scene instructions (D-371).** A no-speech stop (`act.gaze`'s `stopHint`,
composed as `Stop at: before either of them speaks`) makes the scene prompt's interaction, attribution, contract and
style lines silent; the generic "who speaks and what is said back" instruction cannot compete with the act. Also,
`format` is the deterministic `ChannelParser`'s class: once the parser accepts the channels, the model's `Format`
verdict is discarded before repair/policy, while a genuine parse failure remains `DRAMA-FMT-001` with no model call.
Session `a83efe65` step 8 had a real speech violation and a false format verdict; tests:
`RepairLoopTests.Run_ModelFormatClaimOnParsedRender_IsDiscarded_NotRejected`,
`Run_ChannelFormatRejected_RejectsWithDramaFmt001AndNoRender`,
`DramaScenePromptBuilderTests.Build_AStopBeforeSpeech_OverridesTheGenericDialogueRules`,
`DramaVerifierClientTests.ThePrompt_DoesNotTreatDialoguePunctuationAsChannelFormat`.

**The watcher's hidden vantage is part of his current view (D-370).** The position `LOCATION` section states the
place's `VoyeurDescription` as a "Hidden vantage OF THIS ROOM": the route and sightline are reachable from the current
place during the beat, not evidence of a second place he was already in. The same section is the verifier's
`perceivedContext`, so it must not be reported as `knowledgeOutsideView`. This is a prompt framing correction,
not a watcher relocation or gate change. Session `90ce0319` step 7 was the false positive; tests:
`DramaPromptBuilderTests.Build_VoyeurProfileFlag_GetsTheCurrentRoomsHiddenVantage`,
`DramaVerifierClientTests.ThePrompt_TreatsTheSuppliedHiddenVantageAsInsideThePositionsView`.

**The watcher return order (the watcher variant).** `WatcherReturn.Decide` runs after `SceneBoundary.Apply` has appended
`scene-close`, and it no longer releases on the resolve: the resolve only makes the rendered watcher return pending.
`conceal.watcher.return` owns the beat (with `WatcherReturnPending` holding `FinishReturnPending` false), stages his
walk to the wife's latest `seen` place, and writes `watcher-returned`; only that marker releases him. If no sighting
exists, the return has no destination and no beat is selected; nothing is invented. Tests:
`StateCommitterTests.TheResolveStep_WaitsForTheRenderedWatcherReturn` and
`AClosedEncounter_WithoutASurvivingWifeSighting_DoesNotInventAWatcherReturn`, plus
`ReturnSettleTests.WatcherReturnPending_ReservesTheRenderedReturn_AndHoldsTheWifeReturn`.

**The open encounter never has a world-beat fallback (D-372, 2026-12-14).** An open act plus an empty ladder and an
empty terminal finish must stop loudly, not fall through to social/world texture. `StoryletSelector` has a final
`EnforceOpenEncounterHasAction` check: if the open act has no eligible ladder act, no eligible finish and no legal
route-out, selection throws `DRAMA-SEL-002` with `encounter:no-act-or-finish` and the candidate report. The legal
exceptions are deliberately the designed transitions only: an act, a finish, the watcher's own lane,
the finish's resolve/return chain, and **D-284's reserved route-out** — the route is exempt only when that pass
actually reserved it and stamped the other candidates `scene:route-out`; an ordinary relocation is not a route. The
terminal finish's unresolved/return state exits before this check because its own reservation owns the beat. The old
`ApplyLadderOwnsTheOpenAct` boundary "no eligible ladder act leaves the pool alone" is retired.
Session `a83efe65` step 11 is the defect: the open act was `4c` at 3/8, the state had collapsed, and
`world.movement.husband-cards` won. Tests:
`EscalationIsNeverExcludedTests.AnOpenAct_WithNoEligibleLadderBeat_OrFinish_FailsExplicitly`,
`EncounterRouteTests.AnUnspentOpenEncounter_WithNoActOrFinish_AndNoRoute_FailsExplicitly`,
and the existing D-284 route suite. The guard recognises only reservations that have already given the whole beat to
the designed watcher follow/response; it does not make an arbitrary watcher beat legal. `[code/journal/test]`

**The ladder cannot be emptied by HER in-act climax (D-372).** The release that emptied it is a different bug: an
in-act finish is not terminal. `PostCrossing.Release` skips `FinishTerminal.IsInAct(fact)` and leaves the D-283 release
on the terminal finish only; the act state gates and D-361's ascend-only rule are then evaluated against intact state,
not bypassed. See `POST-CROSSING-PLAN.md`; `a2686db1` is the working-path oracle. `[code/journal/test]`

**Targeted proof (2026-12-14):** the D-372 proof set passed **10 / 0 / 0**, including the real-content
`AfterHerInActFinish_TheRealStateStillHasALadderActOrFinish` regression: with authored acts and finish moves, the state
preserved from HER in-act finish has `finish.him` eligible rather than a world beat or a hard stop. The wider affected
union `EscalationIsNeverExcludedTests`, `EncounterRouteTests`, `PostCrossingFactsTests`,
`WatcherFollowReservationTests`, `WatcherResponseReservationTests`, `NonTerminalFinishTests`, `WatcherReturnTests`,
`FinishReservationTests` and `SceneActBudgetTests` passed **68 / 1 / 0**; the one failure is the documented
`ALiveThemeReservation_NeverExcludesAnEligibleAct` theme baseline. The stale `watch.watch` fixture (retired by D-316/P5
W12) remains outside this union as a separate known red. **No publish/restart, harness, or new session.**

**Targeted proof (2026-12-13):** the affected union `SceneBoundaryTests`, `D142ActSituationTests`,
`SceneActBudgetTests`, `StateCommitterTests`, `WatcherReturnTests`, `NonTerminalFinishTests`,
`FinishReservationTests` = **78 passed / 0 failed / 1 pre-existing skip**. The pre-existing
`EscalationIsNeverExcludedTests.ALiveThemeReservation_NeverExcludesAnEligibleAct` failure is outside this work.

## 2026-12-08 (D-241) - the facade scene stays in the shared space

Operator ruling: the facade is a full encounter like `brief-disappearance` - an encounter start (the first act opens the
scene) and a finish - with a different flow: it stays in the household's presence instead of slipping to a private room.
Every beat of a facade brief now carries the shared-space prohibition ("the pair leaving the shared space or retreating
to a private room"), so the flirt/display cannot walk the pair out of the facade before its act plays. The facade
ActSituation's `actBudget 2` / `finishAllowed true` is unchanged (the 2026-11-29 operator override); this note adds the
scene constraint, not a gate and not a forced act (D-236 stands).

**D-245 (2026-12-08, session `2f921cd8` steps 7-8): the act budget counts ACTS, not every committed beat.** A world
frame (`frame.window.opens.last-guest`) in the same scene spent the second act beat because `PairSceneState.BeatsInScene`
was `headStepIndex - openedAt + 1`; the next brief printed 0 beats left and the observer watch
(`conceal.watcher.take.reluctant`) took the pair's beat. `PairSceneState.ActBeatsInScene` now counts the pair's
`intimacy-step` beats; the brief's `BeatsRemaining` and the selector's escalation/finish cadence read it. The narrative
`BeatNumber` still counts every committed beat. A world frame or an observer watch never spends the encounter's budget.

## 12. The dynamic ladder within a tier and the top-rung finish (D-374, 2026-12-14)

The ordering rule is **not exact-code-only**. A same-band move is lateral and legal (the oral and penetrative position
families may vary in any order inside their tier); a higher band is legal when the live state admits it (D-226); a
lower band is refused (D-361); the exact act just played remains blocked. `session 4f7e9d76` step 13 exposed the old
exact-code reading: after `8g`, `8a-8f` were all treated as `ladder:down`, and the watcher-hidden finish left
`DRAMA-SEL-002` at 6/8. **The operator's ruling:** lateral movement is available at any time the live state permits, and
**the highest rung and step must trigger the finish**.

`ActRungs.BandOf` owns the tier, `ActRungs.TopCode`/`IsTop` owns the authored top (`8g`), and `LadderPolicy.Deny` returns
`ladder:at-top` for a non-finish act after the top. `SceneBudget` sets `FinishPending` on `actsLanded >= actBudget` **or**
the top rung; `ApplyFinishReservation` then uses the existing eligible finish. The finish's watcher visibility is
`finish_unobservable(wife, other)`: a concealed watcher does not block the finish, a visible third party does. The
finish is never made eligible by a fabricated state: the normal act/finish preconditions and D-372's state-preserving
in-act release remain authoritative. `[code/journal/test]`

Proof: `LadderPolicyTests`; `SceneActBudgetTests.ATopRung_PromotesTheFinish_EvenWhenTheBudgetHasUnitsLeft`;
`EscalationIsNeverExcludedTests.AtTheTopRung_TheFinishOwnsTheBeat_AndNoWorldBeatDoes`;
`FinishWillingGateTests`. Combined D-374/D-375 targeted union **145/0** excluding the pre-existing ALiveThemeReservation baseline; full union 145/1. Acceptance is a fresh non-harness session on
the republished build.
