# The watcher husband path — plan

**Status: planning + first slice landed (2026-12-11).** Operator goal: *"fix the watcher husband watcher path"*. This
document records what the night `6b17084d` and the earlier watcher work established, and the plan that follows. Every
claim is tagged `[journal]` (queried from the session DB), `[code]` (read in the implementation) or `[inference]`.

**Landed so far (2026-12-11):** Phase 1 (all six `conceal.watcher.*` contracts name the bound husband — `WatcherContractTests`
6/6), Phase 2/D1-a (the follow is reserved at the pair's relocation before the finish; the watcher lane survives the
pair's thread — `WatcherFollowReservationTests` 4/4), Phase 2b (the follow's contract and the arrival clause are
place-agnostic, and the location check accepts the movement's departure — `DeterministicVerifierTests`, the
verifier/reconciler batch 54/54; `ContractBuilderTests`/`EngineClausesTests`), Phase 3/D2 (the `watch-response` reserves
the matching `watch.*` beat for the step after the fact — `WatcherResponseReservationTests` 2/2), Phase 4 first slice (a
prose discovery fact violates the watcher's must-not by FACT FAMILY, not only by its evidence words —
`FactReconcilerTests` 23/23), Phase 4 remainder first slice (a recap that asserts the forbidden discovery is discarded —
`SummaryGuardTests` 4/4), Phase 4 scene-text slice (the unqualified discovery clause fires on the prose's own sighting
vocabulary — `DiscoveryProse`), and Phase 5/D5 (a `husband-stance` about another man is discarded —
`HusbandStanceBindingTests` 2/2), and the step-24 fixes (a watcher-only beat no longer carries another man's pending
appointment; a Removed-shown-worn claim is dropped when the prose does not name the garment —
`WardrobeContinuityPromptTests` 6/6, the commitment/orchestrator batch 34/35 with the one known pre-existing
`ConcurrentArenasTests` red). The watcher/finish/S4/orchestrator + verifier/contract batch is **94/94**. **Open:** Phase 6
(the open stag) and the acceptance night — the `52b3225c` step-17 retry **committed** on the Phase 2b build (steps 17-23
landed, the take/follows/witness all on the page); step 24 (`watch.pretend`, the response) needs the step-24 fixes
republished and retried.

**One-line goal.** The concealed watcher — the husband, `conceal.watcher.take/follow` — must stay co-located with the pair
through their relocation, be rendered as the husband and never as a background guest, witness the act, reach the S4
`watch-response`/`watch.*` beats while the ladder continues, and never become a discovery that exists only in the closing.

## Lifecycle correction (2026-12-13) — the acceptance order is explicit

The watcher path shares the encounter lifecycle with the non-watcher path; the watcher adds only his hidden vantage
and POV, and never spends an act. The required order is:

1. `brief.slip-away`: the pair reach their private place and believe they are alone.
2. `conceal.watcher.trail`: the husband reaches a **separate hidden vantage** where he can see both and neither sees him.
3. The pair play the budgeted act beats; each act also renders his covert POV and private reaction. One planned act
   spends one budget unit, even when engine + prose rung facts are written on that step.
4. HER in-act quake does not end the encounter; HIS terminal finish does.
5. Resolve/cleanup follows the terminal finish.
6. The boundary writes `scene-close`; the resolve then leaves him concealed. `WatcherReturnPending` makes
   `conceal.watcher.return` own the next beat: it stages his walk to the wife's latest believed place and only its
   `watcher-returned` marker releases/moves him (D-378). If no sighting exists, no return is selected and no location
   is invented.
7. Only after that does the wife's return-to-husband beat play. The release's "she was away" stat read uses the
   pre-return map so his alibi move is not mistaken for separation.

Tests: `StateCommitterTests.TheResolveStep_WaitsForTheRenderedWatcherReturn` and
`AClosedEncounter_WithoutASurvivingWifeSighting_DoesNotInventAWatcherReturn`; the shared lifecycle tests are
`SceneBoundaryTests.AnInActFinish_DoesNotCloseTheScene_ButATerminalFinishDoes`,
`D142ActSituationTests.AnExplicitClose_IsNotResurrectedByTheRungFallback`, and
`SceneActBudgetTests.ABudgetCountsAPlannedActOnce_EvenWhenTheStepCarriesTwoRungs`. Targeted union: **78 passed / 0
failed / 1 pre-existing skip**. A real night on the republished build is the remaining acceptance.

---

## 0. The rulings this plan inherits

| ruling | what it means here | source |
|---|---|---|
| **The concealed watch is valid after the confrontation.** The operator, on `6b17084d`: *"it is valid to me"*. | Do **not** stance-gate `conceal.watcher.*`. The husband may hide and watch after he has confronted. The content already reflects this: `conceal.watcher.follow` is gated on `hidden(husband)` + `not together(husband, wife)` + `together(wife, other)` + `intimacy-step`, with no stance read `[code]`. | operator, this session |
| **The watch is concurrent** (D-241). | A live `watch` thread never excludes an eligible ladder act; the pair's encounter continues while the husband watches. `SceneThread.KindOf` maps `conceal.watcher.*` to `Watch`; `ApplyThread` exempts the ladder `[code]`. | D-241 + addendum |
| **The watcher is the husband.** | The contract must name the bound husband; a background guest present in the room must not take the watch (session `6b17084d` step 11: Marcus did). D-313 landed the naming for `conceal.watcher.*`; this plan verifies all six storylets. | D-313 |
| **The open stag is a different path.** | `stag.watches`/`stag.joins` are the *open, agreed* watch and need `encouragement-known` + `accepted` + `offer-answered`; the concealed watcher needs none of that. The `modifier-live {family: stag}` flag is a **disposition** reading, not an agreement and not a directive `[code]`. | D-271, `SituationModifiers` |
| **A discovery is a decided perception.** | If the pair see him / he walks in, that is a Perception beat (or the `watch.confront`), not a prose addition; the scene and the husband's private must state what he saw; the closing is a recap, never the only source. | operator, `6b17084d` step 14 finding |

---

## 1. The designed path (S4 + the watcher family)

### 1.1 The concealed watcher — five stages

1. **Take** — `conceal.watcher.take[.reluctant|.predatory]`: the husband hides; the effect writes
   `concealed {agent: husband, cover: dark}`; the `watch` thread starts. The ladder continues (D-241).
2. **Follow** — `conceal.watcher.follow[.ashamed|.hunting]`: when the pair leave the watcher's vantage,
   `hidden(husband) and not together(husband, wife) and together(wife, other) and exists(intimacy-step)` makes him follow
   them to the new place `[code, conceal.watcher.follow.md]`.
3. **Witness** — `WatcherPass.Witnesses`: every concealed observer who is **co-located** with a participant and
   **perceives** them, with an `intimacy-step`/`finish` as the evidence fact `[code, WatcherPass.Witnesses]`.
4. **Response** — `WatcherPass.Decide`: `oblivious` / `confront` / `join` / `watch` / `pretend`, chosen from the
   watcher's own dimensions (perceptiveness, jealousy/tension/discretion, compersion/assertiveness, voyeurism/
   riskTolerance); the engine writes the `watch-response` fact `[code]`.
5. **Render** — `watch.watch` / `watch.pretend` / `watch.join` / `watch.confront`, gated on
   `exists(fact('watch-response', {a: husband, response: '...'}))`; only the watcher renders, the pair are bound but not
   rendered `[code, S4WatcherArcTests]`.

`oblivious` is a real recorded outcome (he was there and registered nothing); it is not the absence of a response
`[code]`.

### 1.2 The open stag — a second, separate path

`stag.propose` → writes `encouragement-known` + `accepted` → `stag.other-offers` → writes `offer-answered(accepted)` →
`stag.watches` / `stag.joins` / `facilitate.arrange-to-watch` / `group.husband-joins` `[code, the stag storylets]`. The
`stag` **modifier** (`SituationModifiers.Consent`: compersion ≥ 40 and > humiliation) is only the husband's disposition
frame; it does not write the consent chain and is never forced `[code]`.

The concealed watcher is **not** this path. The concealed watch is secret, needs no agreement, and is valid after a
confrontation; the open stag is agreed, public, and needs the chain.

---

## 2. The evidence — session `6b17084d`

### 2.1 The timeline

| step | storylet | what happened | facts |
|---|---|---|---|
| 11 | `conceal.watcher.take.reluctant` | plan bound husband=Ken, wife=Becky, other=Dean; the contract's first must-include says *"**He** gets himself out of their sight…"*; the page gave the watch to **Marcus** and moved Ken to the hall | `concealed {agent: Ken, cover: dark}` (Engine); `moved {Ken, hallway}` (Prose); `thread-start watch {a: Becky, b: Dean, c: Ken}` `[journal]` |
| 12 | `act.penetrative.lap` | the pair relocate to the garden; the lap; `stop-at-act` | `intimacy-step 8f`, `act-in-progress 8f`; Ken still `hallway` in the state; **no `watch-response`** `[journal]` |
| 13 | `finish.her` | her finish inside her; the scene closes `satiety`; the scene render is null and the summary invents a standing scene (separate defect, recorded) | `finish {a: Becky, b: Dean, place: Inside Her}`, `climax-event {a: Becky}`, `act-closed 8f finished`, `scene-close satiety` `[journal]` |
| 14 | `conceal.watcher.follow` | the follow was selected, but the page again gave it to **Marcus** and staged a **discovery** in the garden; the pair never go to a room | `discovered {a: Ken, b: Becky, band: sex, gravity: 80, what: him inside her}` (Prose), `found-out` (Prose), `husband-stance {a: Ken, stance: refuses}` (Prose), `following {a: Ken, b: guest-2}` (Prose) `[journal]` |

The S4 response facts are **absent for the whole night**: no `watch-response`, no `watched`, no
`secret-voyeur-watch`; the only watcher fact is `concealed(Ken)` at step 11 `[journal]`.

### 2.2 The two reasons the watch never reached the pair

1. **The watcher was not co-located with the act.** `concealed(Ken)` was written in the game room at step 11; the pair
   moved to the **garden** at step 12; the state keeps Ken in the **hallway** `[journal]`. `WatcherPass.Witnesses`
   requires the observer to be **co-located** with a participant and to perceive them; Ken in the hall is neither `[code]`.
   So no witness, no `watch-response`, no `watch.*` beat. The `watch` thread was live and the ladder continued (D-241
   working as designed), but the watcher had been left behind.
2. **The follow was ordered after the finish.** `conceal.watcher.follow` only becomes eligible when the pair are
   **not together** with the husband — i.e. after the pair relocate. The manager then picked the lap (12) and the finish
   (13) before the follow (14), so the follow is a post-act beat. The `watch` lane never reserved the follow at the move
   `[inference from the step order + the follow precondition]`.

### 2.3 The contract was anonymous (the Marcus substitution)

`conceal.watcher.take.reluctant` and `conceal.watcher.follow` both say *"**He** follows/watches…"* and never name the
bound husband `[code]`. With `Marcus (background)` in the PRESENT, the writer gave the action to Marcus and sent Ken to
the hall; the engine still wrote `concealed(Ken)` and the `watch` thread `[journal]`. D-313 landed the naming fix for
`conceal.watcher.*`; it applies to new contracts, not the pinned session.

### 2.4 The discovery became a prose addition

At step 14 the plan is a **watcher follow** whose must-not includes **"a discovery of the affair."** The page stages the
discovery anyway (Ken walks in on the aftermath), the closing is the only explicit statement of it, and Ken's private is
ambiguous (his face and hands in the room, not what he saw) `[journal]`. The facts `discovered` / `found-out` /
`husband-stance refuses` were committed as **prose additions**; the verification's three failures were the watcher
must-include (Marcus, no room), the appointment and a stop overrun — it **did not flag the must-not**, and the
reconciliation claims the discovery "violates no must-not clause" `[journal]`.

### 2.5 The open stag never started (adjacent, not the concealed path)

- `modifier-live {family: stag}` is written every step from `SituationEffectsFor` when
  `SituationModifiers.Consent(compersion, humiliation)` = Stag `[code]`. Ken: **compersion 47.14**, humiliation 27.76
  `[journal]`.
- The stag chain's entry, `stag.propose`, requires **compersion ≥ 45** (Ken 47.14 ✓) and **encouragement ≥ 55**. Ken's
  encouragement is **52.81**, constant from genesis to step 11 `[journal]`: he was **2.19 short on every beat**, so the
  entry was never eligible; without it, `stag.ask-her` (needs 60) and every act that needs `accepted`/`offer-answered`
  (`stag.other-offers`, `stag.watches`, `stag.joins`, `facilitate.arrange-to-watch`, `group.husband-joins`) could never
  become eligible `[code]`.
- The concealed watcher was eligible throughout; it was just not witnessed (§2.2). The two paths must not be confused:
  the concealed watch does **not** need `accepted`.

### 2.6 The state hygiene defect

The step 5 `husband-stance` fact was written for **Dean** (`a=a9e0…`, `stance: watches`), not Ken `[journal]` — a
wrong-agent extraction. Ken's actual stance is `confronts` (step 7) then `refuses` (step 14). Any reader of the husband's
stance must read the husband's own fact. This is a straight bug, not a design decision.

---

## 3. Root causes, ranked

| # | root cause | evidence |
|---|---|---|
| 1 | The watcher is left behind by the pair's private relocation. `WatcherPass.Witnesses` needs co-location; the state puts Ken in the hall, the pair in the garden. | `[code WatcherPass; journal state 11/12]` |
| 2 | The follow is only eligible after the move, and the manager's order puts the pair's act/finish before it. No reservation at the move. | `[code follow precondition; journal steps 11-14]` |
| 3 | The watcher contract is anonymous; a background guest takes the action. | `[code; journal step 11/14]` — D-313 naming landed for new contracts |
| 4 | The discovery is a prose addition applied over a must-not; the closing is the only statement; the private is ambiguous; the must-not is not enforced. | `[journal step 14]` |
| 5 | Even a co-located watcher needs the `watch-response` and a `watch.*` beat; the S4 arc is two beats and nothing reserved the first response. | `[code watch.* gates; journal no watch-response]` |
| 6 | The open stag is unreachable at this cast (encouragement 52.81 vs 55) while the modifier is live at 40; it is a separate calibration, not the concealed path. | `[code; journal]` |
| 7 | Wrong-agent `husband-stance` (Dean). | `[journal step 5]` |

---

## 4. Operator decisions needed

**D1 — the pair’s relocation while a concealed watcher is live.**
- **(a) Reserve the follow at the move.** When the pair relocate away from a hidden watcher, `conceal.watcher.follow`
  is the next beat; the ladder resumes after. The follow is the designed beat; the pair's encounter continues.
- **(b) Gate the private relocation.** The pair's act stays in the place the watcher can see (the facade/shared space);
  no follow.
- **(c) Both:** follow first; if no follow is eligible, keep the act in the watched place.

Recommended: **a**. It keeps the watcher and the encounter concurrent and uses the beat the content already has.

**Landed (D1-a, 2026-12-11):** `StoryletSelector.ApplyWatcherFollowReservation` runs before the finish reservation and, when
an eligible `conceal.watcher.follow` exists, reserves the beat for it (the follow's salience is floored to 1 so a zeroed
envelope cannot lose the reserved beat). `SceneThread.IsWatcherLane` + the `ApplyThread` spare keep the watcher's
take/follow/response eligible under the pair's live escalation/conflict (D-241 in both directions). Tests:
`WatcherFollowReservationTests` 4/4 (the follow before the finish; not excluded by the escalation thread; the follow
before a simultaneously-pending response; the response after the follow).

**Ordering correction (2026-12-14, D-365).** The D-315 reserve is valid only when the pair's encounter cannot play a
real act. `ApplyLadderOwnsTheOpenAct` now runs first and suppresses standalone watcher catch-up (eligible in the
journal, zero salience) while a real ladder act is available; otherwise the D-315 follow-before-finish reserve and the
D-316 response order are unchanged. `AgentDirector` may propose only drawable candidates, so a suppressed follow is
not pinned around the open act. Session `6064da8e` step 9 motivated it; test:
`WatcherFollowReservationTests.AnEligibleLadderAct_OwnsTheBeat_AndTheFollowDoesNotReplaceIt`.

**D2 — the response cadence.**
- Reserve the first `watch.*` response after the first co-located witness, before the next ladder act; later responses
  are ordinary draws. Or let the manager draw it at salience (the night shows it loses to the act).
  Recommended: reserve the first.

**Landed (D2, 2026-12-11):** `SelectionRequest.WatchResponsePending` is true only for the step after a `watch-response`
fact was committed; `ApplyWatchResponseReservation` then reserves the matching `watch.*` beat (salience floored to 1) and
excludes the other candidates with `watcher:response-reserved`. The orchestrator derives the flag from the head facts
(`WatcherPass.ResponseFactType` at `journal.StepIndex - 1`). Tests: `WatcherResponseReservationTests` 2/2 (pending
reserves; no pending is an ordinary draw).

**Narrowed by D-316/P5 (2026-12-11, operator: "no fluff"):** the act itself now carries his sight (the covert) and his
reaction (the private), so `SelectionRequest.WatchResponsePending` became the response VALUE (`WatchResponse`) and only
`join`/`confront` — the responses that change the world — reserve the next beat. `watch.watch` is retired,
`watch.pretend` is optional story (the `hides-knows` fact moved to the watched act's commit). See
`D316-WATCHER-POV-HANDOFF.md` §0.4 and W12.

**D3 — the discovery split.**
- The `watch.confront` is the watcher's confrontation; a **discovery** (the pair see him, or he walks in) is a decided
  **Perception** beat. Enforce the `conceal.watcher.*` must-not "a discovery"; withhold `discovered`/`found-out` when
  the beat forbids it; when a discovery is the beat, the scene and Ken's private state what he saw and the closing is a
  recap.

**Landed (D3 first slice, 2026-12-11):** `MustNotFactFamilies` matches a clause's subject to the fact family it names
(`discovery` -> `discovered`/`found-out`, `confession` -> `confessed`, `touch` -> `forbidden-touch`), and
`FactReconciler.ViolatedMustNotClause` checks it before the lexical evidence rule. Step 14's
`discovered {what: him inside her}` with the sighting evidence now writes the same `mustNotPresent` violation the
verifier writes, and the fact is rejected instead of committed as an addition. Tests: `FactReconcilerTests` 23/23
(`AProseDiscoveredFact_ViolatesTheWatchersMustNot_EvenWhenTheEvidenceIsOnlyTheSighting`).

**Landed (D3 remainder first slice, 2026-12-11):** `SummaryGuard` discards a close recap that asserts a discovery the
beat's must-not forbids (`walked in on`, `caught them`, `saw them together`, …); the exempt beat is `watch.confront`,
whose own contract decides the discovery. The close path journals `summary:forbidden-discovery` and commits without the
recap (never fed into the next beat's `SceneMemory`); the step still commits (D-192). Tests: `SummaryGuardTests` 4/4.

**Landed (D3 scene-text slice, 2026-12-11):** `DiscoveryProse` realizes the unqualified clause "a discovery of the affair"
in the writer's own sighting vocabulary (`walked in on`, `caught them`, `stopped cold`, …). `DeterministicVerifier`'s
must-not check fires the `mustNotPresent` violation on the shared scene/positions when the clause is unqualified, and the
`watch.confront`/qualified clause (its own discovery is the exception) is untouched. Tests:
`DeterministicVerifierTests.AConcealedWatcherSceneThatStoppedColdAtTheSight_IsAMustNotDiscoveryViolation` and the
confront negative, in the 53/53 verifier/reconciler batch.

**D4 — the open stag (adjacent).**
- (a) lower `stag.propose`’s encouragement gate (55 → 50/45) to match the modifier’s 40; (b) raise the modifier to the
  entry (compersion 45 + encouragement 55); (c) leave the open stag to a different cast and keep the concealed watch
  separate. Recommended: decide separately; it does not block the concealed watcher.

**D5 — the wrong-agent `husband-stance` (Dean).** Fix: the fact’s `a` must be the husband role; discard a fact whose `a`
is not the husband. No decision.

---

## 5. The work plan

### Phase 0 — the acceptance shape (no code)

A new session on the republished build; the husband (Ken) performs **take → follow → witness → response**; the pair’s
ladder continues; the page shows the husband’s sightline, never a background guest; a discovery, if any, is a decided
Perception. The oracle: `concealed(Ken)` + co-location, a `watch-response`, a `watch.*` render, the pair’s
`intimacy-step`, and the state/page agreeing on where everyone is.

### Phase 1 — the watcher is the husband

- Verify D-313 for all six `conceal.watcher.*` storylets (take/take.reluctant/take.predatory/follow/follow.ashamed/
  follow.hunting): the bound husband is named, the background-guest substitution is forbidden.
- The `watch.*` beats already render only the watcher (`S4WatcherArcTests`); keep that.
- Tests: `ContractBuilderTests` for the six; `S4WatcherArcTests`.

### Phase 2 — co-location and the relocation

- Reserve `conceal.watcher.follow` at the pair’s relocation while the watcher is hidden (D1-a): the follow is the next
  beat; the pair’s act resumes after it.
- If the follow cannot be eligible, do not let the pair’s private relocation silently strand him: gate the relocation
  (D1-b) or keep the act in the watched place.
- The `concealed` fact and the watcher’s location must agree; the follow updates both.
- Tests: `SceneThreadTests` (the follow reserved; the ladder not locked; the watch lane concurrent), the
  `Concealment`/`S4` set, the orchestrator step sequence.

### Phase 3 — the witness and the response

- Ensure `WatcherPass` runs with the watcher co-located; write `watch-response`; the `watch.*` beat renders it while the
  ladder continues.
- Reserve the first response (D2) so it is not outbid by the next act.
- Tests: `S4WatcherArcTests`/`WatcherPass` (co-location, the response, the `watch.*` gate); the acceptance.

### Phase 4 — the discovery split

- Enforce the `conceal.watcher.*` must-not “a discovery of the affair” against prose-originated
  `discovered`/`found-out`/`husband-stance` facts; withhold them unless the beat is a decided discovery.
- A discovery is a Perception beat: the scene states what he saw, the husband’s private states what he made of it, the
  closing recaps.
- Tests: the must-not; the extraction/facts; the closing.

### Phase 5 — state hygiene

- The wrong-agent `husband-stance`; the `concealed` + `moved` contradiction; the `watch-response` reading.
- Tests: the extraction validation; the state fold.

### Phase 6 — the open stag (adjacent)

- The `stag.propose`/`accepted` chain and the modifier/entry thresholds (D4). This is a second path; it must not be
  conflated with the concealed watch.

### Phase 7 — the acceptance night

- One session, one seed, the watcher path played end to end; the facts and the page agree; the record is the
  `artifacts/analysis/<session>-beat-by-beat-notes.md` entry.

---

## 6. Acceptance

A new session on the republished build:

1. the husband takes the hidden watch and, when the pair move, **follows them** to the new place before the act/finish;
2. he is **co-located** with the pair and `WatcherPass` writes a `watch-response`;
3. a `watch.*` beat renders **his** response while the ladder continues (`watch` thread concurrent, D-241);
4. the page shows the husband watching, not a background guest; his private carries the sighting;
5. if the pair see him, the beat is a **decided Perception** discovery/`watch.confront`, and the closing is a recap, not
   the only statement;
6. the facts and the state agree (`concealed`, `watch-response`, `watched`, the pair’s `intimacy-step`, the locations).

---

## 7. Non-goals / related items

- **D-314** (the stop-at-act prose finish recorded) — landed, separate.
- **The step 13 null scene / summary invention** — open, separate.
- **The open stag** — a second path; D4.
- **D-247** (the tableau / publicfacade at-table) — separate.
- Related: **D-241** (watch lane/concurrency), **D-313** (watcher naming), **D-242** (facade/cover), **D-239**
  (sightline/cover zones), **S4** (`WatcherPass`, `watch.*`), `SceneThread`, `ContractBuilder`, `ScenePlacement`.

## 8. Evidence index

- Session `6b17084d-1992-48a1-b919-d2b4b6d2c55f` steps 11-14 — plans, renders, facts, verification, calls (this session).
- Session `1d0db7c5` — D-241 acceptance and the watcher-family addendum (`SceneThread.KindOf`).
- `content/drama/Storylet/conceal.watcher.*`, `watch.*`, `stag.*`.
- `DreamGenClone.Domain/RolePlay/Drama/Journal/WatcherPass.cs`; `DreamGenClone.Domain/RolePlay/Drama/Director/SceneThread.cs`;
  `DreamGenClone.Domain/RolePlay/Drama/Director/ContractBuilder.cs` (`IsHusbandWatcher`/`HusbandWatcherClause`);
  `DreamGenClone.Web/.../DramaStepOrchestrator.cs` (the step path, the `SceneBudget`, the `RunProseGate`).
- `DreamGenClone.Tests/.../Content/S4WatcherArcTests.cs`, `SceneThreadTests`, `ContractBuilderTests`.

## 9. Acceptance runbook (the operator's night)

The code slices are in; the goal is not accepted until one real session shows the path. The app has **not** been
republished or restarted in this work.

**Preconditions.**
1. Rebuild/republish `DreamGenClone.Web` (the changes are in `DreamGenClone.Domain` and `Web`; the pack is unchanged).
2. Start the app and create a **new** session on the same Party scenario and cast (Ken/Becky/Dean). Do not reuse
   `6b17084d`; its steps are pinned.
3. Keep the first-run seed/record; the goal needs one night, not a sweep.
4. **The night must take the watch/facade route.** The concealed watcher needs the pair's act in the husband's
   presence (the facade) or a `noticed`/`recorded` chain. `brief.slip-away` writes
   `slipped-away {how: unnoticed}` unconditionally `[code]`, and a pair that has slipped away unnoticed cannot be
   watched: the take then fails `presence:wife`/`presence:other` and the follow has no `hidden` watcher. A session that
   takes the brief cannot judge this acceptance; re-run on a night where the pair's act stays in his sight or he
   notices/records.

**The expected shape (beat by beat).**
1. The pair begin; the husband is present and disposed to watch. The selected beat is **`conceal.watcher.take*`** (not
   a background guest): the scene/private name **Ken** and show him getting out of sight, unseen.
2. The pair's act relocates (a private `act.*`). The next beat must be **`conceal.watcher.follow*`**, not the finish:
   Ken leaves his hiding place and moves to the new place; the page shows him settling in without either of them
   noticing. `[Expect: the follow reservation, D1-a; no Marcus/Marcus-like substitute, D-313.]`
3. At the follow/finish step the watcher is co-located; the S4 `WatcherPass` writes a **`watch-response`** fact whose
   `a` is Ken (`watch` / `pretend` / `join` / `confront` / `oblivious`). `[Expect: WatcherPass.Witnesses sees him.]`
4. The **next beat is the matching `watch.*`** (the response), rendered as **Ken's** response; the pair's ladder
   continues after it (the watch lane is concurrent, D-241).
5. **No hidden-watch discovery.** The concealed-watch scene must not contain the discovery vocabulary (`stopped cold`,
   `walked in on`, `caught them`, …); the `discovered`/`found-out` facts are **not** committed for a
   `conceal.watcher.*` beat (the fact family + the scene must-not). The close summary must not say "walked in on…" (the
   guard discards it). A discovery is legal only in the **decided** `watch.confront` beat, whose contract says the
   finish and the discovery are one moment and whose scene/private must show that he saw it.

**The operator's current session.** `06a67cfb-5e91-4110-adf5-7c77eec86063` (the same scenario) was created
2026-12-11T05:35Z. As of 2026-12-11T05:36:54Z it is **step 5 / Running**: step 1 the Opening (`drama.prologue`), step 2
`world.join-the-party`, step 3 `compete.courted` (Dean brings Becky a drink, the escalation thread starts), step 4
`brief.slip-away` (`slipped-away {how: unnoticed}`), step 5 `om.flirt`, step 6 `om.leading-question` **Failed** with
`DRAMA-VER-001` — `[Continuity] locationDrift: the page opens in 'The Den', but the beat is in 'Hallway'` after 3 attempts
`[journal]`. The state says the pair are in the **hallway** after step 5, while the step-5 plan/page were the **den**;
`om.flirt` declares no relocation, so the hallway move came from the prose/extraction and the next plan followed it while
the page's scene memory stayed in the den. The night is dead at step 6 (separate continuity defect, not the watcher path).
**This night also took the brief route:**
the pair slipped away unnoticed, so the watcher family is **ineligible** at step 5 — the take fails
`preconditions` + `presence:other`/`presence:wife`, and no `noticed`/`recorded`/`intimacy-step`/`hidden` exists for the
follow `[journal]`. This session cannot judge the watcher acceptance; it is the counter-example for precondition 4.

**The watch-route night (2026-12-11).** `52b3225c-be75-49f0-9ce1-96b22f26efd5` **is** the watch-route session: step 12
`conceal.watcher.take.reluctant` (living-room), step 13 `brief.slip-away` (den), step 14 `conceal.watcher.follow` (den),
step 15 `conceal.watcher.follow.ashamed` (den), step 16 `act.oral.mutual` (garden), step 17 `conceal.watcher.follow`
(garden) **Failed** `[journal]`. The take and the first two follows landed; the garden follow failed with
`locationDrift` (the page opens in 'The Den' but the beat is in 'Secluded Garden — Hot Tub Overlook') and two
must-include misses, because the follow's contract said "through the house to the room they have gone into" and the
builder's arrival clause said "this room" — while the pair were on a bench in the **garden**. The page actually followed
him correctly ("He had come out of the utility room … and out through the garden door"); the contract was room-centric.
The fix (this round) makes the follow place-agnostic and the location check movement-aware; the retry/republish of this
session is the acceptance. The app running it is the **republished runtime**
`artifacts/runtime/web/20261211-003331` (process started 2026-12-11 00:33:56 local); its `DreamGenClone.Domain.dll`
(00:31:52) and `DreamGenClone.dll` (00:32:02) post-date every D-315 source change (`SceneThread` 00:18, `StoryletSelector`
00:24, `MustNotFactFamilies`/`FactReconciler` 00:27, `DiscoveryProse` 00:31:39, `SummaryGuard` 00:31:42), so this session
carries **all** the code slices above. The watcher audit starts when the take/follow becomes eligible and lands.

**The queries.**
- `dotnet DreamGenClone.DbQuery\bin\Debug\net9.0\DreamGenClone.DbQuery.dll drama-steps --session <id>` — the plans,
  renders, facts, verification.
- `drama-state --session <id>` — the committed locations (Ken must be co-located with the pair after the follow).
- The facts: `conceal.watcher.take*`/`follow*` (the selected ids), `conceal.watcher`/`concealed`, `watch-response`,
  `watched`/`watched-openly`, the pair's `intimacy-step`; **no** `discovered`/`found-out` on the concealed-watch beats;
  the `watch.*` render; the summary/private.

**Pass criteria.**
- The husband performs the take and the follow (his name, his position), and the pair's scene continues.
- A `watch-response` exists and its matching `watch.*` beat renders **his** response while the pair's ladder continues.
- The state/page agree on where everyone is; the hidden-watch scenes/recaps do not assert the discovery; if the night
  takes the `watch.confront`, its scene/private state what he saw and the summary is a recap.
- If any of these fails, the beat-by-beat notes go to `artifacts/analysis/<session>-beat-by-beat-notes.md` and the
  failing item reopens here.

**Not in this acceptance:** the open stag (`stag.propose`/`accepted`; D4) and the D-247 tableau; a caring/voyeur husband
with encouragement 52.81 does not propose the stag, which is the separate decision.

## 10. The next design: the watcher's POV is the Covert channel (operator, 2026-12-11)

The operator's design decision after the step-17 failure: the watcher sees **the same act from his own position** — his
view of her, the explicit acts, what she says, what he sees and hears — and that is the **Covert** channel; **how it lands**
is the **Private** channel; the **Public** scene stays the pair's act. The full design, the discussion and the target
updates are in `WATCHER-POV-COVERT-CHANNEL-DESIGN.md`; the backlog item is **D-316**.

**The implementation review and handoff (2026-12-11) is `D316-WATCHER-POV-HANDOFF.md`** — read it before any D-316 code.
It establishes that the covert/private render, prompt, verifier and reader transcript already ship (the design's D-E is
done), that the scene contract is already the pair's (`Plans[0]`), that content cannot declare the covert action (the act
rows have no husband role), and that the POV must be an engine-appended `PositionKind.WatcherPov`. It also records the
blocker this plan inherits: in `52b3225c` every act relocated the pair away from him and the follow reservation then
forced act/follow/follow/act, so the POV needs the D-H ruling (the pair's relocation yields to the watcher).

The key consequence for this plan: the `conceal.watcher.*`/`watch.*` beats currently declare `covertActions: []`, so the
watcher's hidden prose is forced into the public scene — that is the surface Phase 2b was patching. With the `watch`
covert action (the `display.*` precedent), the watcher's POV becomes a **position** segment, the scene's contract stays
the pair's act, and the follow's movement/sight is covert text rather than a scene must-include. The take/follow and the
`watch.*` response keep their roles; the scene-vs-watcher contract split is the core code change (doc §5 D-F).

## Lifecycle correction (2026-12-15) —he watcher's return is rendered (D-378)

D-376 placed the release at the resolve, but `a0ea005b` showed the missing visible step: the state moved him to the
believed place while the next page simply found him there. The release-at-resolve wording above is superseded for the
watcher path. The required order is:

5. Resolve/cleanup follows the terminal finish.
6. `conceal.watcher.return` owns the next beat. It is the only rendered bridge: `WatcherReturn.AwaitingReturn` reads
   the terminal finish + its scene-close + `finish-resolved` + concealment + no `watcher-returned`;
   `WatcherReturnPending` prevents `FinishReturnPending` from running early.
7. The storylet uses `believed-place` (the wife's latest `seen`), moves only him from the hiding place, stages the
   departure/walk/arrival/composure, and writes `watcher-returned`. `WatcherReturn.Decide` releases on that marker
   only. The wife's return then sees him there. No sighting = no beat, no move, no invented place.
8. The wife's return private carries the physical finish/residue. The husband's private must know what he watched,
   including the finish/resolve, and must deliberately perform the ordinary surface; D-179 suppression no longer
   removes his own private directives because they are `PrivateDirectives`, not shared `MustInclude`.

Rebuilt-binary proof: D-378 core **91/0/1** plus extended watcher/finish **107/0/0**; the earlier `113/0/1` was
stale `--no-build` output. Pack `drama-core@1.9.128`. Acceptance is a fresh non-harness session on the republished
build; the old `a0ea005b` return is evidence only. No publish, reseed, harness, or new session was run for this
documentation pass. **[code/test]**

---

## D-621 amendment (2026-12-31, operator-ruled R1/R5; implemented)

- The follow variants `conceal.watcher.follow*` now carry the watching-motive gate at 45 on their register dimension
  (base voyeurism, `.hunting` jealousy, `.ashamed` humiliation) plus the encounter-scoped no-watch exclusion. The
  "no stance-gating `conceal.watcher.*`" rule is narrowed only by that no-watch marker.
- The non-concealed follow/trail requires the perceived departure/overheard cue; the already-concealed watcher's
  take -> slip -> follow chain keeps its existing cue (the R5 carve-out). Stale concealment is released on a non-finish
  close and on an open husband beat. See `HUSBAND-AGENCY-PLAN.md` §15, backlog D-621.
