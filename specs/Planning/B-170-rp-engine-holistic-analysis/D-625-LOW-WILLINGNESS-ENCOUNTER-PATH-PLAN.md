# D-625 — low-willingness encounter path: per-act willingness, the forced cover, and the finish/climb contradiction

**Status:** OPEN DESIGN — discussion persisted 2027-01-01; **no engine/content/pack/app/session change** in this pass.
**Evidence session:** `3018b7e7-507b-47fa-9740-5bc29a76545c` (Running, head 15, `drama-core@2.0.52`).
**Related:** D-443 (act agency / willingness), D-446 (advance/response), D-462 (ladder removed from choice), D-527/DQ-3
(shared-encounter finish), D-559 (non-finish endings / wear-down — the existing non-finish-ending change), D-588
(cover-starter reservation), D-621/D-621u (husband agency; the withdrawal-place fix that let step 15 commit), D-623/D-624
(the give-the-room / trail live findings), D-625 (this item).
**Index/backlog:** `DRAMA-BACKLOG.md` D-625; `HOLISTIC-STATE-2026-11-29.md` §2/§4; `DECISIONS.md` open-design note.

---

## 1. Operator input (verbatim, 2027-01-01)

1. "my assumption is that the wife stats does not allow for any acts but is in the situation where the engine want to
   play one but none are available is this correct assumption?"
2. "On the shortlist is 5 Add a graceful no-act exit (safety net)., and 3. Make give-the-room's opportunity pay off -
   the design intent is that a wife with low arousal stats and high resistance gates, she is nudged slowly to the acts
   lower rungs, eg a touch (arm, chest), touch private area, kiss, hold touch, then manual, i think part of the issue is
   the contradicts the encounter forcing a finish on every encounter, she may be willing to kiss but not willing to
   fiinish him, does this make sense?"
3. "engine does not order acts by rung but the wife is supposed to have a willingness or gate to do each of the acts
   (at least it is intended and should be in the design doc now) maybe it is not working? persist this discussion in a
   planning document,"

The operator's shortlist is **option 5** (graceful no-act exit) and **option 3** (make give-the-room's opportunity pay
off). The discussion below adds a **missing middle**: the per-act gate is working and refuses the acts; what does not
exist is the "nudge" to a lower rung she would accept, or a warm-up that can run while the encounter is open. The
finish/climb contradiction is a separate, next failure (D-559 family).

## 2. Session evidence (step 15/16; all `[journal]` unless marked)

- Step 15 commits `facilitate.give-the-room.reluctant` **v5**; its composed contract carries the withdrawal place clause
  ("Ken leaves Living and Dining Room during the beat...") and **no** "do not move anyone out of it". The D-621u fix
  worked.
- Step 15 facts: `facilitated {a: Ken, b: wife, what: give-the-room, mode: no-watch}`; `opportunity-change {to: long,
  why: husband-left}`; `encounter-frame` for `enc:14:1` with `actBudget: 2`, `finishAllowed: 1`,
  `finishPolicy: AllActiveMenMustFinish`, `time: Brief`, `policyId: policy.public.covered.brief`, `husbandRole: Absent`;
  Ken's move delta sends him to `garden`; no `intimacy-step` fact exists anywhere in the session. Frame stays
  `time: Brief` / `actBudget: 2` after the opportunity write.
- Step 16 attempt: `DramaStepStarted` (17:05:11Z), `DramaWorldAdvanced` 229→246, `DramaArenaChoice` (cards: skip),
  `DramaIntentionsComputed`, then **nothing**: no `DramaStoryletSelected`, no `DramaLlmCalls`, no step-16 `DramaSteps`
  row. Head stays 15. The page catches the exception; the server log has no error line for it.
- The journal therefore places the failure in selection before the storylet is chosen or rendered. The state matches the
  selector's open-encounter invariant, which throws `DRAMA-SEL-002` when an open encounter has no eligible ladder act,
  finish, route-out, or recognised watcher/interrupt/husband-seam owner. Exact banner code is not journaled;
  **`[inference]` the step-16 failure is that invariant.**
- Step-15 stored eligibility (the report the selector used):
  - all other-initiated ladder acts (`act.touch.clothed.other*`, `act.kiss.other*`, `act.grind.through-cloth.other*`,
    `act.bare-skin.other*`, ...) fail **`opening:response-defer:wife`**;
  - the wife-initiated `act.kiss` fails **`opening:response-compromise:other`** (no wife precondition failed);
    `act.touch.clothed` fails the target compromise **and** the wife's own arousal/boundary/conscience precondition
    (at her boundary 93.55 / conscience 76.15 its arousal threshold is ~43.15; she is at 39.36);
  - the only eligible physical acts are the pre-encounter flirts `act.gaze` / `act.hand-brush` (`content:flirt`,
    no `intimacy-step`); they are not open-encounter actions and their own contract says "the encounter is not open";
  - `world.commit.a-private-room` fails preconditions on `agent(wife).affect.arousal` (39.36 < 45) and
    `dyad(wife, other).attraction` (41.02 < 55); tension 78.89 passes;
  - `brief.slip-away` fails `fact:scene-open` / `fact:scene-close` because the scene is already open.
- Head-15 principal readings: wife Becky libido 16.47, arousal 39.36, tension 78.89, boundary 93.55, conscience 76.15,
  receptivity 14.92; other man Dean arousal 37.52, libido 50.36; dyad wife\|other attraction 41.02, trust 16.02,
  stakes 35.21, opportunity 60; living-room privacy 20. The session cast is `wife.reserved` / `om.awkward` /
  `husband.caring` (genesis rederive keys).

## 3. What the engine does today (the per-act willingness answer)

**The per-act gate exists and is working. It is the target-state acceptance of a non-initiator, not a single "wife
will do this act" switch.** [code; docs]

- `AdvanceResponse.KindOf` returns `Act` for any ladder act, any act with an `intimacy-step` code, or any contact act
  (`AdvanceResponse.cs` 70-103). `AdvanceMatrix.ActFailures` (`AdvanceMatrix.cs` 74-122) evaluates every non-initiator
  target through `AdvanceResponse.Willingness` at the act's band and adds `opening:response-<verdict>:<target>` when the
  verdict is not `accept`. `VerdictForScore` uses the authored band floors (band 1: accept 0.55, compromise 0.35,
  defer 0.20). `AcceptedAdvanceGate` treats a non-accept target response as ineligible; a non-accept beat is not picked and
  explained away. [code]
- Therefore:
  - acts aimed at the wife (other-initiated) are gated by **her** current state — this is the "willingness of what she is
    willing to do" from D-443 — and the report shows her verdict is **defer** on every offered ladder act;
  - acts the wife initiates are gated by the **other man's** current state — the report shows his verdict is
    **compromise** on the lowest act (`act.kiss`) — and her own ability/preconditions are the actor-side gate (the
    higher acts fail her arousal/boundary/conscience threshold). She is the initiator, not a target, so her state is not
    an `opening:response-*` target verdict on those acts.
- The design docs say exactly that: "The wife's **willingness** is her state, not a switch" (`DRAMA-ENGINE-INTENT.md`
  115); "Per-act consent is evaluated independently for every non-initiator bound to that act, including a husband
  participant, at that act's band. Finish permission is a separate, per-finishing-man menu and never follows
  automatically from an earlier act acceptance" (same file, 204-213); D-446/ENCOUNTER-ENGINE-REFERENCE 1765 and
  1841-1853; D-443 §1-2 / §9.3 operator ruling. [docs]
- **So the gate is not broken or missing.** It is reporting that the wife's current state does not accept the lowest
  other-initiated ladder act, and the other man's current state does not accept the lowest wife-initiated ladder act.
  This is the intended per-act consent model. D-443's older per-act resistance ceilings and the retired
  `LadderConverter.WillingnessWeight` model are not the current mechanism; D-446/D-513's target-state verdict is.

**What is not working/implemented is the "nudge" to a lower rung.** [code; docs; inference]

- The engine does not iterate down to a rung whose target would accept. D-446 says "compromise leaves the lower counter
  to the selector" and "defer writes an appointment and the plan route is reserved", but for a **spontaneous band-1
  offer** the target verdict is computed only as an eligibility failure; no `advance-answered` fact is written, no
  `HasPendingCompromise` exists for `ApplyAdvanceCompromiseCeiling`, and no lower counter-act is selected. The D-446 plan
  still lists "a rendered refusal/compromise beat for a band-1 touch/kiss offer (today the gate excludes it)" as an open
  item (D446 plan 574; line 562 for the ruling; line 607 for "the target's accept is the only verdict that lets that act
  render"). The session has no `advance-answered` facts. [code; journal; plan]
- The only existing below-kiss nudge is the **pre-encounter** flirts (`act.gaze`/`act.hand-brush`, and displays): they
  add arousal (6/7) and lower boundary (0.5) and can raise dyad attraction. The D-588 cover starter
  (`ApplyCoverStarterReservation`, `StoryletSelector.cs` 2693-2789) forces `cover.pair.take` and explicitly displaces
  the warm-up acts while no scene is open; once the encounter is open those flirts are not open-encounter actions and
  their contracts say the encounter is not open. So the warm-up that could raise her is cut off by the cover. [code;
  content; journal]

**D-462 is not the missing gate.** D-462 removed rung **ordering**/anti-repeat from selection; the rungs remain
identity, finish-family, staging. The operator's design intent "she is nudged to lower rungs" is not a selection order
today; it would be the counter-act/warm-up mechanism above, or a new ruling. The finish-family rule still encodes a
"must climb" staircase: `FinishMoveSelector.ActFamilyOf` puts `1a-1f` and `2a-2d` in no finish family, `1g` is explicitly
not finishing (D-457), and the comment says "a scene at that band must climb"; the finish families are manual
(`3a-c`), oral (`5a-b`, `6a`), penetrative (`6b+`) and bare grinding (`2e`, `4c`). [code]

## 4. The immediate failure vs the next failure

**Immediate (step 16):** an open encounter with no accepted ladder act. The only legal open-encounter action at step 15
was the husband's S2 seam move (the facilitator beat), which the invariant exempts via
`SeamHusbandMoveOwnsThePool` / `IsOpenEncounterActionCandidate`. That seam is consumed by the step-15 commit; the
no-watch marker excludes the husband search/watch beats; the husband is in the garden; S3 has no fresh departure cue;
no finish exists; the route-out is below its gates; the pre-encounter flirts are not open-encounter actions. The
invariant then throws. [code; journal; inference]

**Next (if a kiss lands):** a warm-up-only encounter cannot finish. The frame expects a finish at its normal end:
`policy.public.covered.brief` has `finishAllowed: true`, `finishPolicy: AllActiveMenMustFinish`, `actBudget: 2`; after
the budget `FinishPending` promotes a finish; the satiety close requires the finish policy to be satisfied. The finish
menu has no move for the warm-up bands, so a kiss-only scene has no legal finish. The engine does have non-finish closes
(interruption, separation, a boundary assertion or advance refusal on the pair with no landed act, a declared end), but
there is no designed open-encounter beat/path for "she kissed him and will not go further" — the open-encounter
invariant refuses ordinary non-action beats. [code; content; D-527/DQ-3; ENCOUNTER-ENGINE-REFERENCE 587-597]

The operator's own earlier change request **D-559** is the same family: "her stats do not allow the finish, so the
encounter will not end until it does, which is not the intended design, the other man should have to 'wear her down' over
several encounters ... encounters that end without a finish" (session `c52586d4`; D559 doc/backlog). Option 5 here is
that non-finish-ending mechanism for the current low-willingness case; it is not a new invention.

## 5. What the shortlist does and does not cover

### Option 5 — graceful no-act exit (safety net; shortlisted)
- **What:** when an open encounter has no accepted act (or the target will not climb), let the encounter end cleanly —
  an explicit/declared close, cover release, return to the pre-encounter pool, optionally a designed stand-down/boundary
  beat — instead of throwing `DRAMA-SEL-002`.
- **Pros:** no dead session for any cast; the current step-16 deadlock and the "kiss but not finish" case both get a
  lawful exit; DQ-3 explicitly allows explicit end/interruption closes, so the satiety/finish policy need not be
  weakened. `[docs; code]`
- **Cons:** must be a designed close, not an exception suppressor; must be legal inside the open-encounter invariant
  (the invariant currently rejects non-action beats); it does not make her climb or make the acts available; if it is
  only a fallback it can hide the readiness mismatch. [inference]
- **Affects:** `EnforceOpenEncounterHasAction`, the open-encounter action predicate, `SceneBoundary` close reasons,
  possibly new content/beat, tests/docs. It overlaps D-559's non-finish-ending design.

### Option 3 — make give-the-room's opportunity pay off (shortlisted)
- **What:** make the committed `dyad.opportunity = 60` / `opportunity-change(long, husband-left)` actually change what
  the pair can do — e.g. re-resolve the material frame/policy (`Brief`/2 → `Some|Long`/extended `actBudget: 3`), feed
  privacy/opportunity into the route or willingness, or reserve the private route after the facilitator. The content has
  `policy.public.covered.extended` for `Some/Long` with `actBudget: 3`, and `world.commit.a-private-room` for the
  private-room route. [content]
- **Pros:** the husband's sacrifice has a real mechanical effect; the window/time is the intended "room to climb"; a
  private room raises privacy in `AdvanceResponse.Willingness`, which can raise acceptance; matches the intent of
  give-the-room. 
- **Cons:** at step 15 the frame stays `time: Brief` / `actBudget: 2`; the opportunity write does not re-resolve it.
  `opportunity` is not read by `AdvanceResponse.Willingness` or `world.commit.a-private-room`; the route is blocked by
  arousal 39.36 < 45 and attraction 41.02 < 55. Even inside a private room, the warm-up band still cannot finish
  (finish family gap); so option 3 alone does not resolve the finish/climb contradiction, and does not by itself supply
  the missing per-act nudge. [journal; code; content; inference]
- **Affects:** `EncounterFrameResolver`/frame re-resolution, `SceneBudget`/`FinishPending`, `world.commit.a-private-room`
  preconditions, `AdvanceResponse.Willingness`/route selection, possibly policy/content; all sessions.

### The missing middle (not on the shortlist yet)
A low-willingness target needs a way to take the **next lower rung** without the higher act's acceptance, or a warm-up
that can run while the encounter is open:
- **1 — gate the cover starter / don't force the encounter open until an entry act is accepted.** Let the pre-encounter
  flirts/displays run until a ladder act's target would accept. Pros: directly matches the "slow nudge" intent and
  restores D-588's "willing" premise; cons: cover may be delayed/never fire, route pacing changes, needs a readiness
  definition and tests. [code; inference]
- **2 — implement the D-446 compromise/defer counter path for spontaneous offers.** On a non-accept target verdict,
  record the answer, select the lower counter-act, and on defer write the appointment/route (or play the lower counter).
  Pros: closes a known D-446 item and is exactly "she is nudged to the lower rung"; cons: requires the counter-act to be
  legal in the open encounter/new in-encounter warm-up content, larger spec/tests, the wife-defer case schedules a
  meeting rather than a current beat. [docs; code; inference]
- **New in-encounter warm-up content or act-gate calibration** (option 4 from the earlier list): change what the wife
  will accept at the low rungs (preset/policy/formula) or author lower-rung beats that raise willingness without being
  finishable. Pros: direct; cons: changes the reserved-wife character/formula for every session and the current
  session's pinned presets would not change; not a generic mechanism. [inference]

## 6. Open decisions (operator rulings needed)

1. **Per-act gate scope.** Is the current design correct — per-act target-state **consent for every non-initiator**
   (wife when the other man initiates, other man when the wife initiates), with the initiator's act preconditions as her
   own gate — or does the operator want a separate wife-side "willingness to do this act" verdict on acts she initiates?
   The current code/docs say the former (`DRAMA-ENGINE-INTENT` 115, 204-213; D-443/D-446). [docs; code]
2. **Warm-up-only encounter ending.** May an encounter end at a warm-up band (e.g. after a kiss) **without** a finish via
   an explicit/declared close (option 5 / D-559), or must it climb to a finishable family? DQ-3 says the encounter does
   not close **by satiety** until every active man finishes, but explicit end and interruption triggers still close.
3. **The nudge.** Do we implement the D-446 compromise/defer counter, gate the cover on readiness, or add in-encounter
   warm-up content? This is the missing middle for "nudged slowly to the lower rungs".
4. **What "make opportunity pay off" means mechanically.** Re-resolve the frame/policy on the material
   `opportunity-change` (Brief/2 → extended/3 or another policy), feed `opportunity`/privacy into the private-route or
   willingness gates, or reserve the private route after the facilitator? Each has different consequences and all
   currently do nothing at step 15/16.
5. **The finish policy scope.** Is `AllActiveMenMustFinish` only the **satiety** rule (explicit/interruption/boundary/
   refusal closes remain legal), or is a finish intended to be unavoidable once the encounter opens? The current code
   says the former; the normal flow still has no "stop at a kiss" path. [code; docs]
6. **Remedy class and acceptance.** Any change is code/content/policy/stat-level as ruled; no fallbacks; targeted tests
   and a new session are the acceptance. The current session `3018b7e7` is evidence, not the test bed.

## 7. Affected subsystems (if a remedy is ruled)

- `StoryletSelector` — `EnforceOpenEncounterHasAction` 5792-5920, `IsOpenEncounterActionCandidate` 3274-3301,
  `ApplyCoverStarterReservation` 2693-2789, `ApplyNoWatchExclusion` 6228-6258, `ApplyAdvanceCompromiseCeiling` 5595+
  (compromise counter), finish/route reservations.
- `AdvanceResponse` / `AdvanceMatrix` — per-act target verdicts, `KindOf`/`BandOf`/`ActFailures`, the recorded
  `advance-answered` path for spontaneous offers (D-446 open item).
- `DramaStepPlanner` — `SceneBudget`/`FinishPending` (`finishAllowed`, `actBudget`, `finishPolicy`), `PlanStep` order.
- `FinishMoveSelector` / `FinishSelectionPolicy` — `ActFamilyOf`/`FinishFamilyOf`, the warm-up climb, finish menu.
- `SceneBoundary` — `PolicyCloseReason` (satiety vs declared/boundary/refusal/interruption/separation);
  `EnsureOpenEncounterHasAction` exceptions; cover release.
- `EncounterFrameResolver` / `EncounterPolicy` — frame re-resolution on `opportunity-change`/material changes; the
  `brief`/`extended` policies.
- Content: `EncounterPolicy/policy.public.covered.brief` and `.extended`; `world.commit.a-private-room`; warm-up acts;
  `finish.him`/finish families; possibly new stand-down/warm-up content.
- Stats/genesis/policy: `wife.reserved` boundary/conscience/libido/receptivity; `EngineSettings.advanceResponse`
  bands/formula; D-462/D-518 no-rung-order.
- Docs: this plan; D-559 (non-finish ending); D-446 plan; D-443; D-527/DQ-3; `ENCOUNTER-ENGINE-REFERENCE.md`;
  `DRAMA-ENGINE-INTENT.md`; backlog D-623/D-624/D-625; HOLISTIC; DECISIONS.

## 8. Evidence queries and commands used

- `helpers/dbq.ps1 sql DreamGenClone.DbQuery/queries/_tmp-3018b7e7-all-steps.sql 3018b7e7-507b-47fa-9740-5bc29a76545c`
  (`DramaSteps` rows; head 15, no step-16 row).
- `.../_tmp-3018b7e7-debug-events.sql ...` (step-16 events; last event `DramaIntentionsComputed`).
- `.../_tmp-3018b7e7-step14-15-elig.sql ...` (step 14/15 eligibility of cover, acts, route).
- `.../_tmp-3018b7e7-step15-acts.sql` / `...-selected-candidates.sql` / `...-actchain.sql` (act failures and
  `DramaActChain`: 0 ladder acts eligible).
- `.../_tmp-3018b7e7-step15-contract.sql` (v5 contract; withdrawal clause; no stay-put).
- `.../_tmp-3018b7e7-head-state-keys.sql`, `..._tmp-3018b7e7-head-locations`-equivalent (state at head; locations;
  dims; dyads).
- `.agents/skills/drama-night-analysis/queries/step-detail-window.sql`, `facts-window.sql`, `state-at-step.sql`.
- The temp query files are gitignored (the whole `DreamGenClone.DbQuery/queries` directory is ignored).

## 9. Status / next action

- **This pass:** discussion persisted; no engine/content/pack/app/session change. The per-act willingness gate was
  verified working (target-state consent for non-initiators; initiator preconditions on the actor side); the step-16
  failure is the open-encounter invariant after the S2 seam is spent; the "slow nudge", the opportunity payoff, and the
  warm-up/finish contradiction are open design.
- **Next:** operator rules on §6 (at minimum Q1 per-act gate scope, Q2 warm-up-only ending, Q3 the nudge, Q4 what
  opportunity should do). Then implement the chosen remedy with targeted tests, re-manifest/seed if content changes,
  update D-559/D-446/D-623/D-624/D-625 and the HOLISTIC page, and accept on a new session.
- **Do not** treat `3018b7e7` as the test bed or mutate it; it is evidence. No app publish/restart or harness run in
  this pass.

---

## 10. Second hit: session `76fc7fe6-cad9-46a9-b176-19fb3d5733f5` (2027-01-01; private encounter run-on)

**Result:** the same selector invariant (`DRAMA-SEL-002`) fires, now inside a private encounter after warm-up acts and the private-room route: `Open encounter has no eligible ladder act, finish, or route-out (act '1f', scene 1, kind 'private', budget 2/5). encounter:no-act-or-finish; world/social beats may not take the encounter's beat. no eligible storylet: ...` [journal: operator report; session 76fc7fe6]

**Journal [journal].**
- Session `76fc7fe6-cad9-46a9-b176-19fb3d5733f5` Running, head 14, pack 2.0.52.
- Step 10 `cover.pair.take` opened `enc:10:1` as `policy.public.covered.brief` (Public/Covered/Brief, actBudget 2, AllActiveMenMustFinish).
- Steps 12 and 13: `act.touch.clothed.other.hesitant` and `act.touch.clothed.other` (both `1f`), each with `advance-answered {verdict: accept, score 0.7460 / 0.8246}`; two `intimacy-step` 1f facts in `enc:10:1`; no `finish`; no `intimacy-step` above 1f.
- Step 14 `world.commit.a-private-room`: the pair move to `bunkies`; the frame becomes `policy.private.long.one` (Private/None/Absent/Long, actBudget 5, `finishPolicy SingleFinishEnds`, `routeRequired 1`, `routeCompletedAtStep 14`, `routeDestinationId bunkies`, `privacyFloor 67`); the open act stays `1f`; acts landed 2/5.
- Step 15 attempt: `DramaStepStarted`, `DramaWorldAdvanced` 208->222, `DramaArenaChoice` (cards: skip), `DramaIntentionsComputed`, then the `DRAMA-SEL-002` failure. No step-15 `DramaSteps` row, no `DramaStoryletSelected`, no LLM call. The failed-candidate list after "no eligible storylet:" is not persisted by the journal; the operator's copy stops at the colon.
- Head-14 state: wife libido 62.53, arousal 58.51, tension 67.77, boundary 50.27, conscience 62.15, receptivity 40.88; other man arousal 46.60, libido 75.54; dyad attraction 90.03, trust 0, stakes 36.98, opportunity 50; bunkies privacy 85. The per-act target willingness should be accept for the low/mid ladder acts at this state, and the two 1f acts were accepted; so this is not obviously the same "wife's stats refuse every act" cause as session 3018b7e7 step 15. [inference]
- The error's `act '1f', budget 2/5` means the finish is not pending (5-act budget, 2 landed), and `1f` is a warm-up in no finish family (D-457/`FinishFamilyOf`); the private route has already completed. The private encounter is therefore in the D-559 warm-up-only state; the open question is which exclusion pass removed every ladder act at step 15 (the `Describe` list is needed; candidate suspects are the same family of passes checked in section 5: route/cooldown/thread/shape/rotation/stated-intention/exposure, or the acts' gates).

**Status:** second trigger recorded; no code/content/pack/app/session change. **Next:** obtain the failed-candidate list from the page's error banner (or reproduce the selection read-only) and classify whether the acts are blocked by a gate or are report-eligible with zero salience; then fold the result into D-559 (warm-up-only private run-on) and the D-625 nudge/cover/opportunity decisions. Do not mutate session `76fc7fe6`; it is evidence. [journal; code; inference]
---

## 11. Operator route requirements and bug/gap taxonomy (2027-01-01, D-628)

- **Bug/gap definition (operator):** bug = there should be acts available but there are none; gap = the engine put them in a situation they are not willing to be. Under this taxonomy: session `3018b7e7` step 16 is a **gap** (per-act gates refused; the cover/open encounter was forced while neither target accepted the lowest ladder act; the `DRAMA-SEL-002` hard throw is a safety-net symptom). Session `76fc7fe6` step 15 is **pending its failed-candidate list**: the private room is a willingness signal and the pair accepted two 1f acts with high stats; excluding an act her state should permit would be a bug, while a warm-up-only/no-finish or genuinely-not-on-her-table state is a gap. [journal; code; inference]
- **Route requirements (D-628):** `cover.pair.take`, `brief.slip-away`, and `world.commit.a-private-room` are independent route beats; each can start and end on its own; cover can lead to private or slip; private is not only from cover; a private room means willingness to have an encounter (not all acts guaranteed); slip-away may be talk; cover can start and end alone; per-act willingness remains per act; route beats must not force an encounter/act/finish; a no-act route needs a designed end (D-559/D-625). The current frame-bound producer model (D-590/D-590f/D-372/D-588/D-591/D-535/D-284; `ProducerForFrame`) is under revision. See [D-628-ENCOUNTER-ROUTE-INDEPENDENCE-AND-WILLINGNESS-PLAN.md](D-628-ENCOUNTER-ROUTE-INDEPENDENCE-AND-WILLINGNESS-PLAN.md) (§§12–15 for feasibility review, compatibility matrix, Q1–Q11 analysis, and phased implementation plan Slices S0–S6; rulings open).
- **Effect on this plan:** the options and open decisions here remain, but are subordinate to D-628's route model. In particular, "make give-the-room opportunity pay off" and "graceful no-act exit" may be superseded or reshaped by independent route lifecycles and private-room willingness; the cover-starter force (D-588) and the open-encounter invariant (D-590) are route-model elements to revise. No code/content/pack/app/session change. [journal; code; docs]

- **D-628 Slice 6 lockstep status (2027-01-02):** pack `drama-core@2.0.54` / 988 entries passes read-only seed validation.
  The low-willingness and no-act design remains open; Slice 6 verified the content consumers and did not mutate a session or database.
---

## 12. Update - 76fc7fe6 failed list received (2027-01-01; bug D-629, not a gap)

The operator-provided failed list shows every act failing `watcher:follow-reserved` and `conceal.watcher.follow.hunting` failing `[]` (eligible): the hunting follow is the reserved beat. `ApplyWatcherFollowReservation` excluded every other eligible candidate; `ReservedWatcherBeatOwnsThePool(evaluations, "conceal.watcher.follow")` exact-matches the base id and does not recognize the `.hunting` variant, so `EnforceOpenEncounterHasAction` throws `DRAMA-SEL-002`. The acts were correctly unavailable because the watcher follow owns the beat; the bug is the false invariant failure in the reserved-owner recognition (D-629). This is not the low-willingness gap (3018b7e7) and not the D-628 route-independence gap. [journal; code]
**Husband profile check (2027-01-01) [journal].** At head 14 the husband's dims are `disposition.jealousy` 79.99 and `disposition.voyeurism` 24.44 (traitTags control, jealousy). The base `conceal.watcher.follow` requires `voyeurism >= 45` (correctly ineligible); `.ashamed` requires `humiliation >= 45` (18.71, ineligible); `.hunting` requires `jealousy >= 45` (eligible). The hunting content is the jealousy/persistence register, not voyeurism. Layer distinction: the generated personality dimension is `disposition.voyeurism` 24.44, but the **scenario encounter profile** is a separate layer — Ken's `DefaultEncounterProfileId` is `d1bdedc4-6e41-419d-8863-3b095e9a8309` ("Hidden Voyeur", `Voyeurism: 100`), so the resolved cast has `voyeur: true`. The follow is hunting because the base follow gate reads `disposition.voyeurism` (fails) and the hunting gate reads `disposition.jealousy` (passes); the cast flag did not make the base follow eligible. The bug is the invariant's exact-id owner check, not the husband's generated stats; if the Hidden Voyeur encounter profile is unintended, that is a separate scenario-character setting. [journal; code]
**Design authority (2027-01-01) [code; docs].** The Party scenario D2 intentionally assigns Ken the Hidden Voyeur encounter profile; the generated personality dimension is ordinary genesis state and is not expected to match. The mismatch is not a bug. D-629 is the exact-id reserved-owner check; changing the profile or generated personality would not fix the variant-owner bug. [code; docs]
**D-629 fix landed (2027-01-01) [code; test].** ReservedWatcherBeatOwnsThePool now recognizes the conceal.watcher.follow family (base, .hunting, .ashamed) via IsReservedWatcherBeat; exact matching is retained for watch responses and the trail. Regression: WatcherFollowReservationTests.AFollowVariant_IsTheReservedWatcherOwner_NotRejectedByTheOpenEncounterInvariant covers hunting and ashamed; WatcherFollowReservationTests 9/9 passed. Consumer filter (WatcherResponseReservationTests, EncounterSeamTests, WatcherTrailTests, WatcherTrailCueTests) 34 passed / 2 failed pre-existing and unrelated (the two trail tests use disposition.voyeurism 40 against the trail content's >=45 gate, failing on intention). Build succeeded (warnings only). No app publish/restart/harness; acceptance new session owed. The profile/personality separation remains by design; the family-aware owner check is the fix. [code; test]