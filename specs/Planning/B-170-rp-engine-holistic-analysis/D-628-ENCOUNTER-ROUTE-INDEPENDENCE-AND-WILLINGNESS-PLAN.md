# D-628 — encounter route beats are independent: cover, slip-away, and private-room commitment

**Live acceptance correction (2027-01-02): NOT end-to-end accepted.** [journal] Session
`c477a2ba-8ea0-4924-a64e-090eb0168454` took cover at 7; both actors proposed eligible contact at 12, but the husband
agenda won; contact opened the encounter only at 16, with private routing at 17. [code] Slice 3 intentionally removed
the old cover intent facts; the independent-cover/ready-pair continuation and ordinary observer prose contract remain
incomplete. Generic hearing armed a public-positioning trail, and watchful cleanup released concealment.
Full historical evidence, attribution and operator quotations are in
[D-628-IMPLEMENTATION-HANDOFF.md](./D-628-IMPLEMENTATION-HANDOFF.md#live-acceptance-failure---c477a2ba-2027-01-02-diagnosed-not-fixed).
**Approved follow-up implemented, 2027-01-02:** active covered-pair contact keeps the per-act response authority;
concrete drawable contact suppresses only redundant pair display/flirt/passive observation inside the existing
director/policy/scheduler; bounded husband private prose accompanies public contact and concealed preludes; passive
watch does not release concealment; hearing requires a real open pair act and authored sound path, and public cover
does not arm a private trail. The handoff's approved-repair section records exact owners, configuration sources,
consumer proofs and **382/382** focused results, solution build **0 errors**, and manifest `drama-core@2.0.56`.
The shared passive-observation classifier excludes actual facilitator/interrupt/confrontation actions in both the
director and committer; the safety gate includes those consumer families rather than treating every watchful tag as passive.
No new fallback, preset override, forced encounter, DB seed, publish/restart or night run. This repairs the diagnosed
integration defects, not proof of every character/preset/knowledge-state night. New-session acceptance remains owed.

**Status:** SLICES 0–6 VERIFIED (2027-01-02); PASS 2 AND ADDON PASSES REMAIN OUT OF SCOPE.
Slice 1 passed (`D-628b` logged); Slice 2 + Slice 3 compiled (`0 errors`) and restored `DramaFolders_HaveNoFallbacks`
to its 19-entry baseline, **but independent audit caught 10 blocking defects, test-integrity violations, and missing
regression tests (`S23-G1`..`S23-G10`)**: unauthorized edit + deleted assertions breaking D-527 multi-man finish
satiety (`StoryletSelector.cs:9680`, `StoryletSelectorTests.cs:161`), inverted `plan:needed` assertions in
`AdvancePlanTests`, broken `RouteOpenerUnearnedRungTests` (`DRAMA-SEL-001`), $O(N^2)$ salience bug in
`ApplyRouteVarietyDamping` + missing `"private-room"` in `LatestRouteOpenerFamily`, `DramaStepOrchestrator` reading
origin-room `eligibleStoryletIds` instead of destination `RouteReadiness.Evaluate`, `IsFrameRouteProducer` matching
`brief.slip-away.talk` + `ApplyRouteReadinessGate` skipping open Facade chaining, `EncounterPhase.Act` admitting
standalone `cover`/`talk`, Encounter-2 append-only bug in `conceal.watcher.trail.md`, residual `SceneBoundary` cover
release/NRE bugs, and **0** written Slice 3 regression tests. Full remediation spec & 3-command gate:
[D-628-IMPLEMENTATION-HANDOFF.md](./D-628-IMPLEMENTATION-HANDOFF.md) §4.3A. **Do NOT start Slice 4 until `S23-G1`..`S23-G10` pass re-verification.**
**Evidence sessions:** `3018b7e7-507b-47fa-9740-5bc29a76545c` (gap); `76fc7fe6-cad9-46a9-b176-19fb3d5733f5` (step 15
resolved as separate D-629 watcher-follow variant bug; step 14 still illustrates the frame-bound route-out gap).
**Related:** D-284 (route-out), D-372 (open-encounter invariant), D-379 (private route once / S2 Path A),
D-443/D-446/D-513 (willingness/consent), D-462 (no rung order), D-527/DQ-3 (finish policy), D-535 (Facade ->
`brief.slip-away`), D-540 (facade cover release on route), D-559 (non-finish endings), D-588 (cover starter), D-590
(route opens, act never — note: D-589 is the husband camera-plant fix; stale code comments in `ActRungs.cs`,
`SceneBoundary.cs`, `DramaStepPlanner.cs`, and `StateCommitter.cs` mis-cited D-589), D-590f (closed-pair route
reservation & `IsOpenEncounterActionCandidate`), D-591 (route writes `wife-desire-other` + `desire-spoken`), D-598
(pre-encounter route gate), D-601 (facade cover-zone pinning), D-608 (scenario-generic routes), D-609 (watcher follow
requires open scene), D-612 (slip-away min beats), D-620 (route opener durable id), D-621 (husband witness & S1–S4
seams), D-625 (low-willingness encounter path), D-627 (Party living world), D-629 (watcher-follow variant owner fix).
**Current design/code references:** `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` §13.2/§13.11,
`ENCOUNTER-ENGINE-REFERENCE.md` §7.2, `DRAMA-ENGINE-INTENT.md` "Encounter exposure is authored and live",
`content/drama/Storylet/{cover.pair.take,brief.slip-away,world.commit.a-private-room}.md`.

---

## 1. Operator requirements (verbatim, 2027-01-01)

> "is this a bug or a gap, a bug is that there should be acts available but there is not, a gap is that the engine
> but them in a situation where they are not willing to be, other larger issues is that cover.pair.take,
> world.commit.a-private-room and brief-slip-away should be independent of each other, a world.commit.a-private-room
> should not ONLY be from the cover.pair.take, a cover.pair.take can start and end on it's own, same with
> world.commit.a-private-room and brief-slip-away should also be able start and end on there own. a cover.pair.take
> can also lead to world.commit.a-private-room or brief-slip-away. A world.commit.a-private-room should mean the wife
> and other are willing and want to have encounter EG. Meet me in the bunkie in 5 minutes, Her internal thoughts (i
> will jerk him off, i will suck hime off, i will let him fuck me howerver he wants to and cum on my face), a slip-away
> can also mean she is willing but CAN also "lest go somewhere less quit and talk" talk can lead to or mean other
> things. private room is lets go have sex, she is willing to cross she wants it, not all encounter acts may be on the
> table, Do you understand the overall requirments? This should already be in the desing docs, update this as
> planning doc with these requirements."

## 2. Bug vs gap (operator definition)

- **Bug:** there should be acts available but there are none.
- **Gap:** the engine put them in a situation where they are not willing to be.

Applied to the two reported sessions:

- **`3018b7e7` step 16 = gap.** The per-act gates were right: the wife's target verdict was `defer` on every
  other-initiated ladder act, the wife-initiated `act.kiss` failed on the other man's `compromise`, and the private
  route was below its arousal/attraction gates. The engine forced `cover.pair.take` / the open encounter while neither
  target accepted the lowest ladder act; the only legal open-encounter action was the husband's S2 seam beat, and after
  that was spent the invariant threw `DRAMA-SEL-002`. The hard throw is a safety-net/symptom bug, but the root is the
  **gap**: they were put in an encounter they were not willing to be in. [journal; code; inference]
- **`76fc7fe6` step 15 = resolved as D-629 bug (see §11).** The failed-candidate list received 2027-01-01 proved every
  act failed `watcher:follow-reserved` while `conceal.watcher.follow.hunting` was eligible; `ReservedWatcherBeatOwnsThePool`
  exact-matched the base id instead of the follow family and falsely threw `DRAMA-SEL-002` (fixed in D-629). Step 15 is
  therefore NOT evidence for the D-628 route gap, though **step 14** of `76fc7fe6` remains valid evidence of the
  frame-bound route model (see §6). `[journal; code]`
- **Route independence = design gap.** The current design/code ties each route beat to a frame/kind and makes the
  route beat an encounter opener; the operator requires independent route lifecycles and standalone starts/ends. This
  is a requirements gap in the design docs/code, not a content typo. [code; docs]

## 3. Requirements restated

**R1.** `cover.pair.take`, `world.commit.a-private-room`, and `brief.slip-away` are **independent route beats**.
Each can start and end on its own. None requires another route, an act, an encounter, or a finish to be meaningful.

**R2.** `cover.pair.take` can lead to `world.commit.a-private-room` or `brief.slip-away`; `world.commit.a-private-room`
is not only a follow-up to `cover.pair.take`. Each of the three can be used without a prior route.

**R3.** `world.commit.a-private-room` means the wife and other are **willing and want to have an encounter**: e.g. "Meet
me in the bunkie in five minutes", her internal willingness for acts ("I will jerk him off, I will suck him off, I
will let him fuck me however he wants to and cum on my face"). A private room is "let's go have sex"; she is willing to
cross and wants it. **Not all encounter acts are guaranteed to be on the table.**

**R4.** `brief.slip-away` can also mean she is willing, but it **can also mean "let's go somewhere less quiet and
talk"**; talk can lead to or mean other things. It is not automatically a sex/encounter commitment, and it can end as a
talk beat.

**R5.** `cover.pair.take` can start and end on its own; it is not itself a sex/encounter commitment and can lead to
private or slip. Taking cover does not make every act available.

**R6.** The route beats must not force an encounter, a ladder act, or a finish. An open encounter decides its acts by
the per-act state/place/consent gates; a route with no accepted act must have a designed end (D-559/D-625), not a
`DRAMA-SEL-002` throw. A bug is when acts that should be available are not; a gap is when the engine put the pair in a
situation they are not willing to be in.

**R7.** Per-act willingness/consent remains: the private-room commitment is an intent/willingness to have an
encounter, not blanket consent for every act. Each act still has its own band-adjusted target accept and its own
preconditions; "not all encounter acts may be on the table" is the normal state.

**R8.** The existing frame/producer model is **not** the final rule for these three beats. `ProducerForFrame`,
`MayOpenEncounter`, the cover-starter force, the D-284 route-out, the `brief.slip-away` pre-encounter-only condition,
the `world.commit.a-private-room` movement-only role, and the open-encounter invariant are all under revision for this
area.

## 4. What the engine/design does today (current implementation, not the final requirements)

- **D-590 (route opens encounter, act never; mis-cited as D-589 in code comments):** a route fact (`slipped-away` from
  `brief.slip-away*`, `cover` from `cover.pair.take`) or a finish opens the encounter; an act never opens, and
  `world.commit.a-private-room` writes neither fact so it cannot open an encounter on its own.
  `DramaStepPlanner.MayOpenEncounter` = finish or `ActRungs.WritesRouteOpener(payload)`. `[code: ActRungs.cs:54,
  DramaStepPlanner.cs:146, SceneBoundary.cs:528, StateCommitter.cs:1143, HeadlessSimulator.cs:610; docs: DRAMA-BACKLOG D-590]`
- **D-372 / D-590 / D-590f (open-encounter invariant):** an open encounter (even with 0 acts landed, D-590) must have
  an eligible `IsOpenEncounterActionCandidate` (ladder act, finish, entry act, live-thread continuation, or S2/S3 husband
  seam) or one of the recognised reserved transitions (D-284 route-out, D-379 S2 frame route producer, D-315/D-609/D-629
  watcher response/follow/trail, D-621 oblivious interrupt or S2 husband seam); otherwise `EnforceOpenEncounterHasAction`
  throws `DRAMA-SEL-002`. `[code: StoryletSelector.cs:3281-3315, 5799-5925]`
- **D-588 cover starter + D-590f closed-pair route reservation:** while the pair are together and no scene is open,
  `ApplyCoverStarterReservation` promotes `cover.pair.take` (preserving `brief.slip-away*` and S1 husband moves) and
  displaces warm-up flirts and ordinary beats; `DramaStepPlanner.IsReservedBeat` bypasses `AgentDirector` so the forced
  cover wins regardless of willingness. After any encounter closes (`Epoch > 0`), `ApplyClosedPairRouteReservation`
  similarly forces `brief.slip-away*` or `cover.pair.take` (ignoring `world.commit.a-private-room`) and bypasses
  `AgentDirector`. `[code: StoryletSelector.cs:2700-2845, 5312-5370; DramaStepPlanner.cs:951-983]`
- **D-535 / `ProducerForFrame`:** `ProducerForFrame` maps `Facade -> brief.slip-away`, `Brief -> brief.slip-away`,
  `Private -> world.commit.a-private-room`; D-284's route-out (`ApplySceneExitReservation`) is the stuck/cannot-finish
  path; `ApplyPrivateRouteReservation` has the policy/stuck/cover-blocked branches and enforces `route:completed` once
  `frame.RouteCompletedAtStep is not null`. `[code: StoryletSelector.cs:5091-5240, 5482-5585, 5748-5785; docs:
  ENCOUNTER-ENGINE-REFERENCE.md §7.2; ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md §13.2/§13.11]`
- **`brief.slip-away*` preconditions & D-591 effects:** all three variants require
  `count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other}))`, unconditionally
  write `wife-desire-other` + `desire-spoken` (D-591), and force spoken sexual desire in their contracts. Because of
  `scene-open <= scene-close`, **D-535's `Facade -> brief.slip-away` mid-encounter route is already dead in live
  content** (`ApplyPrivateRouteReservation` never promotes an ineligible producer), and `brief.slip-away*` cannot
  follow an open `cover.pair.take` or act as a non-sexual talk beat. `[code: StoryletSelector.cs:5212; content:
  brief.slip-away*.md]`
- **`world.commit.a-private-room` initiator, preconditions, & effects:** authored with
  `initiator: {role: null, world: true}, intention: null`, tags `content:world` + `content:route` + `content:relocation`,
  preconditions `arousal >= 45 and tension >= 35 and attraction >= 55`, and effects `joined-activity` + `scene-beat`
  only. Because `initiator.role` is null, **`AgentDirector.Decide` (`:181`) and `ApplyPlanNeededReservation` (`:5712`)
  skip it completely**; `ApplyClosedPairRouteReservation` (`:5337`) and `ApplyRouteOpenerPreEncounterGate` (`:2555`)
  ignore it; `ActRungs.WritesRouteOpener` (`:62`) ignores it; and it writes neither `wife-desire-other` nor
  `desire-spoken`. In session `76fc7fe6` step 14 it fired from a covered facade only because `brief.slip-away*` failed
  `scene-open <= scene-close`, leaving `world.commit.a-private-room` as the sole eligible relocation for D-284's
  `ApplySceneExitReservation`. `[code; content: world.commit.a-private-room.md; journal]`
- **`cover.pair.take` & `cover.pair.slip`:** `cover.pair.take` writes `cover {scope: 'facade', zoneId}` +
  `wife-desire-other` + `desire-spoken` (D-591), forces a quiet unmistakable sexual intent line in its contract, and
  opens a `policy.public.covered.brief` (actBudget 2) encounter; `cover.pair.slip` requires an `intimacy-step` in the
  current scene (D-593), so cover has no 0-act exit and cannot end on its own. In `3018b7e7` step 14 it forced the
  encounter open with 0 accepted acts; after step 15 spent the S2 seam, step 16 hit `DRAMA-SEL-002`. `[code; content:
  cover.pair.take.md, cover.pair.slip.md; journal]`
- **D-559 / D-625:** warm-up codes `1a–1f`/`2a–2d` (and clothed grind `1g`, D-457) are in no finish family while frames
  expect a finish (`AllActiveMenMustFinish` / `SingleFinishEnds`); there is no designed non-finish or 0-act exit beat in
  an open encounter. `[docs; code: FinishMoveSelector, SceneBoundary.PolicyCloseReason]`

## 5. Gap map against the requirements

| requirement | current design/code | gap/impact |
|---|---|---|
| R1/R2 each route starts/ends on its own | route beats are encounter openers (D-590); cover/slip/private are tied to frame kinds (`ProducerForFrame`); cover is forced by D-588; post-close routes are forced by D-590f; slip is pre-encounter only; `world.commit.a-private-room` is `world: true` (invisible to `AgentDirector`) and writes no opener fact | **gap**: independent route lifecycles not implemented; route beats cannot start independently (`world.commit.a-private-room` cannot be agent-proposed or open on its own) or simply end |
| R2 cover -> private or slip | Facade producer is `brief.slip-away`, which ALREADY fails `scene-open <= scene-close` once cover opens (live D-535 breakage); private route only fires as D-284 stuck route-out; standalone cover -> route never triggers `ReleaseFacadeCoverOnRoute` (D-540) | **gap + live contradiction**: cover-to-private/slip is broken for slip and undesigned for standalone cover |
| R3 private room = willing to have an encounter | `world.commit.a-private-room` is `world: true`, preconditions are arousal/tension/attraction only, writes only `joined-activity`/`scene-beat` (no advance gate, no commitment fact, no private-channel willingness preview) | **gap**: the semantic is not encoded; cannot be agent-proposed; does not unlock ladder acts on its own; does not ground her internal thoughts in live admitted acts |
| R4 slip-away may be talk | all three `brief.slip-away*` rows write `desire-spoken`, force spoken sexual desire in contracts, open `scene-open`, and are gated by D-612's 7-beat floor + D-598 | **gap**: no talk-only lifecycle; can't be a social beat that ends cleanly or later escalates; `SlipIsLive` and `conceal.watcher.trail` lack standalone return cleanup |
| R5 cover standalone | cover forced by D-588 (bypassing `AgentDirector`), writes `desire-spoken`, opens an encounter; invariant demands acts/finish; `cover.pair.slip` requires `intimacy-step` (D-593) | **gap**: cover cannot start/end without the encounter; forced cover before readiness displaces warm-up flirts |
| R6 no forced encounter/act/finish | D-590 route opens; D-372/D-590 invariant throws `DRAMA-SEL-002`; D-559 non-finish ending open; D-625 no-act exit open; `ReleaseStaleHusbandConcealment` un-hides without returning husband to `LastSeenPlace` | **gap** + **safety-net bug** (hard throw where a designed end is needed) + **watcher-strand hazard** on non-finish close |
| R7 per-act gates remain | `AdvanceResponse`/`AdvanceMatrix` per-act target accept + act preconditions + `ExposurePolicy`; route beats are not act consent | **working** per-act gate; route semantics must not override it; private-room willingness is not blanket consent |
| R8 docs/model revision | current D-590/D-590f/D-372/D-588/D-591/D-535/D-284/frame-producer model conflicts with R1–R6; stale `D-589` mis-citations in code comments and docs | **design docs need amendment** in lockstep with implementation after operator rules Q1–Q11 |

## 6. Session evidence

- **`3018b7e7` step 16** (head 14 before step 15; `cover.pair.take` step 14 opened `enc:14:1`; step 15 gave-the-room
  and spent the S2 seam; step 16 failed): gap — per-act gates refused; the cover/encounter was forced; no valid
  open-encounter action after the seam. `[journal; code; inference]`
- **`76fc7fe6` step 15** (resolved 2027-01-01 as **D-629 bug**, see §11): every act failed `watcher:follow-reserved`,
  `conceal.watcher.follow.hunting` was eligible, and `ReservedWatcherBeatOwnsThePool` exact-matched the base id instead
  of the follow family. Not evidence for D-628. `[journal; code]`
- **`76fc7fe6` step 14** remains direct evidence of the route-independence gap and live D-535 contradiction:
  `world.commit.a-private-room` was selected from a covered facade ONLY as the D-284 `FinishPending` route-out (and only
  because `brief.slip-away*` failed `scene-open <= scene-close` while `enc:10:1` was open), not as an independent
  agent-chosen private-room commitment. `[journal; code; content]`

## 7. Open decisions (operator rulings needed — see §14 for full options & recommendations, plus Q9–Q11)

**Q1 — What does "start and end on its own" mean for each route?**
Can a route beat be a complete beat/scene with no encounter (and no following route/act)? Does `cover.pair.take`
still open a facade encounter, or only take cover and leave the encounter unopened until an act? Same questions for
`world.commit.a-private-room` and `brief.slip-away`. What state transition does each perform when it ends?

**Q2 — Which route chains are allowed, and in what state?**
`cover.pair.take` -> `world.commit.a-private-room` and `cover.pair.take` -> `brief.slip-away` are required. Are
private -> slip, private -> cover, slip -> private, or slip -> cover allowed? Can a chain happen before any act, after
an encounter, after a scene close, or from a covered facade? Does a chain preserve one encounter or start/stop one?

**Q3 — What exactly makes `world.commit.a-private-room` mean willingness?**
Is the commitment itself the willingness/consent signal (no separate gate), or does it require an accepted advance/
per-act target accept? Does the beat open an encounter immediately, move the pair and wait for the first act, or set
a private-room frame/intent? How does "not all encounter acts may be on the table" get represented (per-act gates
only, or an authored willingness subset/band)? What can she refuse (e.g. handjob yes, penetration no) while still
having committed to the room? How does the finish policy/D-559 apply?

**Q4 — What does `brief.slip-away` mean: talk, willingness, or both?**
How does the engine decide/express "less quiet and talk" vs "willing"? Is a talk-only slip-away a non-encounter
social beat? What turns it into an encounter later (an act? a later private-room commit? the other man's advance?)? Does
it have its own willingness gate? Can it start/end with no encounter and no act? Does the D-612 minimum-beat floor /
D-598 pre-encounter gate still apply?

**Q5 — What does `cover.pair.take` mean, and what happens when no act is accepted?**
Does taking cover imply willingness for any act, or not? Can cover end with no act/encounter? If the pair take cover and
she is not willing for a ladder act, what is the designed end (D-559/D-625) instead of `DRAMA-SEL-002`? Should the
D-588 cover starter be gated on readiness and stop displacing the warm-up?

**Q6 — Which current rules are superseded?**
D-590 (route opens encounter, act never), D-590f (closed-pair route reservation), D-372/D-590 (open-encounter
invariant), D-591 (unconditional `desire-spoken` on routes), D-535 (Facade/Brief producer), D-588 cover starter, D-284
route-out, D-598 pre-encounter gate, D-612 slip-away min beats, `ProducerForFrame`, `ApplyPrivateRouteReservation`,
`ApplySceneExitReservation`, `ApplyCoverStarterReservation`, `ApplyClosedPairRouteReservation`, the `brief.slip-away`
scene-open condition, the `world.commit.a-private-room` `world: true`/movement-only role, and the frame/policy packets
that fix route producers. Which are replaced, widened, or kept only as one path?

**Q7 — Finish and partial-encounter rules.**
May a private-room encounter end with only the acts she is willing for (no finish)? Is D-559 the mechanism? Does a
warm-up-only private encounter close without a finish, or must it climb to a finishable family? How do D-527/DQ-3
(`SingleFinishEnds`/`AllActiveMenMustFinish`) and the per-act gates interact with the route semantics?

**Q8 — Priority, acceptance, and docs.**
Which design docs get the amended model first (`DRAMA-ENGINE-INTENT`, `ENCOUNTER-ENGINE-REFERENCE`, `ACT-BUDGET...`,
`ENCOUNTER-ACT-SELECTION-ORDER-COOLDOWN-SPEC`, D-535/D-588/D-590/D-590f/D-591/D-372/D-559/D-625)? What is the
acceptance session shape? No harness run unless the operator explicitly authorizes it; `3018b7e7` and `76fc7fe6` are
evidence, not test beds.

*(Additional code-surfaced decisions **Q9** private-room agency/arrival shape, **Q10** concealed watcher cleanup on
non-finish close, and **Q11** D-612 hardcoded 7-beat constant disposition are detailed in §14.)*

## 8. Affected subsystems (after rulings)

- **Selection (`StoryletSelector`):** `ProducerForFrame`, `ApplyCoverStarterReservation`,
  `ApplyPrivateRouteReservation`, `ApplySceneExitReservation`, `ApplyRouteOpenerPreEncounterGate`,
  `ApplyClosedPairRouteReservation`, `ApplyPlanNeededReservation`, `ApplyLadderOwnsTheOpenAct`,
  `EnforceOpenEncounterHasAction`, `IsOpenEncounterActionCandidate`, `EvaluateScene` (`route:not-the-open-pair`),
  `ApplyThread`, new `ApplyNonFinishEndReservation`, and `LatestRouteOpenerFamily`.
- **Planning & Director (`DramaStepPlanner`, `AgentDirector`, `AgentPolicy`, `EncounterPhase`, `EncounterSeam`):**
  `MayOpenEncounter`, `IsReservedBeat`, `IsClosedPairRouteReservation`, `SceneBudget`, `ResolvePendingFrame`,
  `AgentDirector.Decide` (initiator/phase matching), `AgentPolicy.Alignment` (pricing independent routes),
  `EncounterSeam.Of` (S2 seam on standalone cover if Q1-B), new pure `RouteReadiness`/`PrivateRoomWillingness`.
- **Lifecycle & Commit (`ActRungs`, `SceneBoundary`, `StateCommitter`, `WatcherReturn`, `WatcherTrailCue`,
  `ActSituationDerivation`, `EncounterPolicyContext`, `EncounterAxesDerivation`):** `WritesRouteOpener`, Stage 1
  openers, Stage 3b `ReleaseFacadeCoverOnRoute` (must also fire when relocating out of standalone cover),
  `ValidateRouteRequest`, `PolicyCloseReason`, `AppendPolicySuccessorFrames`, `OpeningFrame`,
  `ReleaseStaleHusbandConcealment` / `WatcherReturn.AwaitingReturn` (non-finish watcher return), `SlipIsLive` cleanup,
  and reading pinned `CoverZoneId` from active `cover` facts on Facade open (D-601).
- **Orchestration & Simulation Parity (`DramaStepOrchestrator`, `HeadlessSimulator`, `ContractBuilder`,
  `SceneBriefBuilder`):** shared encounter-opening & route-metadata helper across both `DramaStepOrchestrator` and
  `HeadlessSimulator`; `ContractBuilder` private-channel admitted-act preview for `world.commit.a-private-room` (wife
  `PrivateDirectives` only, D-603/D-604/D-630); `FacadeSharedSpaceProhibition` skip on all relocation routes;
  `SceneBriefBuilder` cover-zone continuity.
- **Configuration & UI (`EngineSettings`, `PayloadSchemaValidator`, `DramaKindDescriptors`, Guided Editor,
  `DirectorPanelViewBuilder`):** any new route/readiness/non-finish/min-beat knobs persisted in `EngineSettings` (zero
  hardcoded C# literals/defaults); inspector labels for any new selection failure codes.
- **Content (`content/drama/`):** `Storylet/{cover.pair.take,cover.pair.slip,brief.slip-away,brief.slip-away.hungry,
  brief.slip-away.escaping,world.commit.a-private-room,conceal.watcher.trail,conceal.watcher.follow*}.md`; new
  storylets (`cover.pair.leave.md`, `brief.slip-away.talk.md`, `encounter.end.step-back.md` /
  `encounter.end.without-finish.md`); new `FactType/private-room-committed.md`; `EngineSettings/engine.md`;
  `EncounterPolicy/*.md` review.
- **Willingness/consent:** `AdvanceResponse`/`AdvanceMatrix` per-act gates (preserved untouched as the single consent
  authority — consumed read-only by `PrivateRoomWillingness`); D-443/D-446/D-513; D-559/D-625; no blanket consent.
- **Tests:** 38 test files (173 matches) reference route/cover/invariant primitives — see §13 & §15 Slice 6 for the
  exact consumer-family test matrix.
- **Docs:** D-628 this plan; D-625; D-559; D-535; D-588; D-590/D-590f; D-591; D-372; D-284; D-379; D-598; D-612;
  `DRAMA-ENGINE-INTENT`; `ENCOUNTER-ENGINE-REFERENCE`; `ENCOUNTER-ACT-SELECTION-ORDER-COOLDOWN-SPEC`;
  `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN`; backlog D-628; HOLISTIC; DECISIONS.

## 9. Status / next action

- **This pass (2027-01-01 review & plan):** operator requirements preserved verbatim; citation errors corrected
  (`D-589` -> `D-590`/`D-590f`/`D-372`); `76fc7fe6` step 15 reconciled with D-629; full feasibility review and
  14 code-verified gap findings (§12), 15-subsystem compatibility matrix (§13), Q1–Q11 decision options and
  recommendations (§14), and phased implementation plan Slices S0–S6 (§15) persisted. **No engine/content/pack/app/
  session change.**
- **Next:** operator rules on **Q1–Q12** (at minimum Q1 route-vs-encounter split, Q2 chains, Q3/Q9/Q12 private-room
  willingness/agency/pre-encounter gate, Q4/Q11 slip-away talk/floor, Q5 cover exit, Q7/Q10 non-finish close & watcher
  return). Once ruled, execute Slices S0–S6 end-to-end in lockstep with design docs and targeted consumer tests.
- **Acceptance:** new app sessions on the rebuilt app exercising all independent route paths and partial-table /
  non-finish endings while per-act gates govern every act; no harness run unless explicitly authorized.

## 10. Sources

- Operator message 2027-01-01 (verbatim in §1).
- Sessions `3018b7e7-507b-47fa-9740-5bc29a76545c` and `76fc7fe6-cad9-46a9-b176-19fb3d5733f5` journals (DramaSteps,
  DramaFacts, RolePlayDebugEvents, state snapshots).
- Code: `StoryletSelector.cs` (`ApplyLadderOwnsTheOpenAct`, `ApplyRouteOpenerPreEncounterGate`,
  `ApplyCoverStarterReservation`, `IsOpenEncounterActionCandidate`, `ApplyPrivateRouteReservation`,
  `ApplyClosedPairRouteReservation`, `ProducerForFrame`, `CoverBlockedEscalationNeeded`, `SceneExitRouteNeeded`,
  `ApplyPlanNeededReservation`, `ApplySceneExitReservation`, `EnforceOpenEncounterHasAction`, `EvaluateScene`,
  `ApplyWatcherFollowReservation`); `ActRungs.cs`; `DramaStepPlanner.cs`; `SceneBoundary.cs`; `StateCommitter.cs`;
  `ActSituationDerivation.cs`; `EncounterAxes.cs`; `EncounterPolicyContext.cs`; `EncounterPhase.cs`;
  `EncounterLegalityEvaluator.cs`; `ExposureRoutePlanner.cs`; `AgentDirector.cs`; `AgentPolicy.cs`;
  `AdvanceResponse.cs`; `AcceptedAdvanceGate.cs`; `FacadeCover.cs`; `ContractBuilder.cs`; `SceneBriefBuilder.cs`;
  `PostEncounterState.cs`; `WatcherReturn.cs`; `WatcherTrailCue.cs`; `EncounterSeam.cs`; `HusbandWitness.cs`;
  `AffairPlacement.cs`; `LocationMap.cs`; `Storylet.cs`; `HeadlessSimulator.cs`; `DramaStepOrchestrator.cs`.
- Content: `cover.pair.take.md`, `cover.pair.slip.md`, `brief.slip-away*.md`, `world.commit.a-private-room.md`,
  `brief.return-composed.md`, `publicfacade.composed-return.md`, `wife.meet-me.md`, `wife.proposition.md`,
  `act.touch.clothed.other.md`, `conceal.watcher.follow.md`, `conceal.watcher.trail.md`, `FactType/{cover,slipped-away}.md`,
  `EncounterPolicy/*.md`, `EngineSettings/engine.md`.
- Tests audited: `PrivateRouteContentTests.cs`, `PrivateRouteTests.cs`, `EncounterRouteTests.cs`,
  `ConcurrentArenasTests.cs` (plus grep inventory of 38 test files / 173 matches under `DreamGenClone.Tests/RolePlay/Drama`).
- Design docs: `DRAMA-ENGINE-INTENT.md`; `ENCOUNTER-ENGINE-REFERENCE.md` §7; `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md`
  §13.2/§13.11; `D559-NON-FINISH-ENCOUNTER-ENDINGS-CHANGE.md`; `D-625-LOW-WILLINGNESS-ENCOUNTER-PATH-PLAN.md`;
  `DRAMA-BACKLOG.md`; `HOLISTIC-STATE-2026-11-29.md`; `DECISIONS.md`.

---

## 11. Update - 76fc7fe6 step 15 is a separate watcher-follow variant bug (D-629), not a route gap

The failed list received 2027-01-01: every act fails `watcher:follow-reserved`; `conceal.watcher.follow.hunting` fails `[]` and is the reserved beat; `ReservedWatcherBeatOwnsThePool(evaluations, "conceal.watcher.follow")` exact-matches the base id and does not recognize the `.hunting` variant, so the invariant throws `DRAMA-SEL-002`. The acts were correctly excluded by the follow reservation; the bug is the false invariant failure (D-629). Session `76fc7fe6` is therefore not evidence for the route-independence gap; the D-628 requirements remain open and separate. `[journal; code]`

---

## 12. Feasibility Review & Code-Verified Gap Audit (2027-01-01)

### 12.1 Feasibility verdict

**Feasible within the existing Drama Engine architecture without rewriting the pipeline or violating I-01..I-19.**
`[code; docs]`

The root cause of every D-628 failure is **one architectural conflation**: the current engine equates **"a route beat
played"** with **"an erotic encounter (`scene-open` + `encounter-frame` + mandatory ladder ownership + mandatory
finish) is open"**. Decoupling **(a) spatial/social positioning (`cover`, `slipped-away {how: 'talk'}`)** from
**(b) explicit encounter commitment / active intimacy (`world.commit.a-private-room`, willing `brief.slip-away`, or a
landed contact act)** plus adding **(c) a designed non-finish/no-act encounter ending (D-559/D-625)** satisfies R1–R8
cleanly while preserving every working subsystem (D-601, D-592, D-621, D-527, D-466, D-446/D-513, D-516, D-568, D-603/D-630,
D-608, D-609, D-620, D-629).

The **one ruling that governs blast radius is Q1** (whether `cover.pair.take` and talk-mode `brief.slip-away` stay
outside `scene-open` until an act or private-room commit lands, vs. opening a lightweight frame that can exit at 0
acts). Everything else composes cleanly on top of existing pure domain evaluators (`AdvanceMatrix`, `ExposurePolicy`,
`EncounterPolicyContext`, `SceneBoundary`, `ContractBuilder`).

### 12.2 Fourteen code-verified findings (gaps, hidden bugs, and doc defects)

1. **Citation errors in D-628, `DRAMA-ENGINE-INTENT.md`, and code comments `[code; docs]`:**
   - `DRAMA-BACKLOG.md:5889` defines **D-589** as the husband camera-plant fix. **D-590** (`DRAMA-BACKLOG.md:5911`) is
     "the ROUTE beat opens the encounter, never an act"; **D-590f** (`:5936`) is closed-pair route reservation +
     `IsOpenEncounterActionCandidate`; **D-372** (`StoryletSelector.cs:5789`) is `EnforceOpenEncounterHasAction`.
   - Stale XML comments naming `D-589` live in `ActRungs.cs:46`, `SceneBoundary.cs:468,528`, `DramaStepPlanner.cs:143`,
     and `StateCommitter.cs:1146` and propagated the wrong id into D-628 and `DRAMA-ENGINE-INTENT.md`. Corrected in
     both docs this pass; code comments queued for Slice 0.
2. **Malformed heading in `DRAMA-ENGINE-INTENT.md:216` `[docs]`:**
   - Inserting the D-628 section before the `- The display is a **seduction...**` bullet produced a broken
     `## - The display...` heading. Fixed this pass by placing the D-628 section cleanly after the D-621 bullet and
     restoring the bullet list.
3. **`world.commit.a-private-room` is `world: true` with `intention: null` — structurally unable to act as an
   independent route `[code; content]`:**
   - `content/drama/Storylet/world.commit.a-private-room.md` declares `initiator: {role: null, world: true}, intention: null`,
     tags `["content:route","content:world","content:relocation","witness:public-surface"]`, and effects
     `joined-activity` + `scene-beat` ONLY.
   - `AgentDirector.Decide` (`AgentDirector.cs:181-185`) skips every candidate whose `initiatorRole is null`, so **no
     character can ever propose `world.commit.a-private-room`**.
   - `ApplyPlanNeededReservation` (`StoryletSelector.cs:5712`) skips `Initiator?.Role is null`.
   - `ApplyClosedPairRouteReservation` (`StoryletSelector.cs:5337`) and `ApplyRouteOpenerPreEncounterGate`
     (`StoryletSelector.cs:2555`) only match `cover.pair.take` and `brief.slip-away*`, never `world.commit.a-private-room`.
   - `ActRungs.WritesRouteOpener` (`ActRungs.cs:62`), `SceneBoundary` Stage 1 (`:535`), and
     `StateCommitter.openingTriggered` (`:1143`) only check `slipped-away`, `cover`, and `finish` — so standalone
     `world.commit.a-private-room` cannot open a `Private` encounter or satisfy the D-591 ladder precondition
     (`(courted or wife-desire-other) and desire-spoken`).
4. **Live content/code contradiction: D-590d broke D-535 (`Facade -> brief.slip-away`) `[code; content; journal]`:**
   - `ProducerForFrame` (`StoryletSelector.cs:5487`) maps `Facade -> brief.slip-away`, and `ApplyPrivateRouteReservation`
     (`:5177`) checks `routeOwesCover` while `scene.IsOpen == true`.
   - Yet all three `brief.slip-away*.md` files carry
     `count(fact('scene-open', {a: wife, b: other})) <= count(fact('scene-close', {a: wife, b: other}))` — which is
     **false whenever a Facade encounter is open**! Because `ApplyPrivateRouteReservation` never promotes an ineligible
     producer (`:5212`), D-535's `Facade -> brief.slip-away` is dead in live sessions. That is also why `76fc7fe6` step
     14 fell into `world.commit.a-private-room` via D-284 (`ApplySceneExitReservation`) instead of `brief.slip-away`.
5. **Fact-derivation collision: `world.commit.a-private-room` must NOT write `slipped-away` `[code]`:**
   - `ActSituationDerivation.Derive` (`ActSituationDerivation.cs:256`) puts `Brief` first:
     `if (facts.CoverInForce || facts.SlippedAway) return ActSituationKind.Brief;` (operator 2026-12-13 ruling:
     *"slipped-away IS BRIEF ENCOUNTER"*).
   - Therefore, making `world.commit.a-private-room` an encounter opener requires its own distinct fact type
     (`private-room-committed {a: wife, b: other, place}`), NOT `slipped-away` — otherwise every private-room encounter
     would mis-derive as `Brief` instead of `Private`!
6. **D-591 unconditional `desire-spoken` contradicts standalone cover (R5) and talk slip-away (R4) `[content; code]`:**
   - All ~120 ladder acts (`act.*.md`, verified on `act.touch.clothed.other.md`) require
     `(((courted or wife-desire-other) and desire-spoken) or crossed)`.
   - Today `cover.pair.take.md` and `brief.slip-away*.md` all unconditionally write `wife-desire-other` + `desire-spoken`
     and force spoken sexual desire in their contracts, while `world.commit.a-private-room.md` writes NEITHER.
   - Under D-628, the polarity is inverted: `world.commit.a-private-room` (and willing `brief.slip-away`) SHOULD satisfy
     the advance gate (with readiness verified first); standalone `cover.pair.take` and talk-only `brief.slip-away.talk`
     should NOT force `desire-spoken` or spoken sexual intent, AND must leave warm-up flirts/propositions (`om.flirt`,
     `om.proposition`, `wife.proposition`, `act.gaze`, `act.hand-brush`) eligible while under cover or talking so
     willingness can grow organically (D-625 nudge).
7. **Grounded private-room internal thoughts without blanket consent (R3 + R7 + D-603/D-604/D-630) `[code; content]`:**
   - The operator's verbatim example (`"Meet me in the bunkie in 5 minutes"` + her internal thoughts naming acts she is
     willing to do) must stay **scenario-generic (`{place}`, D-608; verified pinned in
     `PrivateRouteContentTests.PrivateRoomCommit_IsScenarioGenericAndPreservesConcealment`)** and **never hardcode
     acts her live state refuses or hard-limits**.
   - A pure `PrivateRoomWillingness` evaluator reading `AdvanceMatrix` + `ExposurePolicy` + hard limits at the resolved
     destination room can compute the exact `AdmittedActFamilies` (and finish allowance) and inject a grounded clause
     into **her `PrivateDirectives` only** (`ContractBuilder`), keeping the shared scene external and honoring
     D-603/D-604/D-630.
8. **D-601 `CoverZoneId` pinning & `cover.pair.slip` 0-act lock `[code; content]`:**
   - Under Q1-B (standalone `cover.pair.take` does not immediately write `scene-open`), the pinned `CoverZoneId` is
     already persisted on the `cover` fact (`content/drama/FactType/cover.md`, `FacadeCover.ZoneIdArg`). Reading the
     active `cover` fact's `zoneId` inside `EncounterPolicyContext.Open` preserves D-601's single-move cover pinning
     when a subsequent contact act opens the Facade encounter.
   - `cover.pair.slip.md` requires `exists(fact('intimacy-step', {a: wife, b: other, scene: world.scene.number}))`
     (D-593). A standalone cover needs a clean exit beat (`cover.pair.leave.md`, no `intimacy-step` gate, writing
     `cover {kind: 'none'}` / `cover-change {to: 'none', how: 'left'}`) distinct from the tense cover-fail slip.
9. **D-540 `ReleaseFacadeCoverOnRoute` misses standalone cover -> route `[code]`:**
   - `SceneBoundary.cs:815-828` runs `ReleaseFacadeCoverOnRoute` ONLY inside `if (request.RouteApplied)` AND
     `if (routePair is { IsOpen: true } && !openedThisStep.Contains(routePair.Key))`.
   - If `cover.pair.take` did not open a scene (Q1-B) and the pair then relocate via `brief.slip-away*` or
     `world.commit.a-private-room`, `routePair` is not open (or opened this step), so the living-room `cover` fact
     would remain stuck on the pair in the garden/bunkie, breaking D-540 and blinding any concealed watcher!
   - Fix: release any active facade-scoped `cover` whenever the pair relocates out of the cover's room, regardless of
     whether `scene-open` preceded the relocation.
10. **D-621 S2 husband seam coupling (`EncounterSeam.cs:117-125`) `[code]`:**
    - `EncounterSeam.Of` defines `S2EncounterOpen` as
      `scene.IsOpen && !scene.FinishPending && scene.OpenActCode is null && scene.ActsLanded == 0`.
    - If Q1-B leaves `cover.pair.take` outside `scene-open`, an S2 check that only reads `scene.IsOpen` would **stop
      offering `facilitate.give-the-room` after `cover.pair.take`**! `EncounterSeam.Of` must treat active standalone
      `cover` (0 acts landed, not yet spent this scene) as S2-eligible alongside 0-act `scene.IsOpen` encounters.
11. **Watcher cleanup & stale-cue hazards on non-finish / standalone closes `[code; content]`:**
    - **`ReleaseStaleHusbandConcealment` (`StateCommitter.cs:1265-1285`) releases `concealed` on `closedWithoutFinish`
      but does NOT move the husband back to `LastSeenPlace`!** If a voyeur followed them into the bunkie and the
      encounter ends without a finish, un-hiding him in place leaves him standing visibly inside the bunkie with them!
      Needs Q10 ruling: either widen `WatcherReturn.AwaitingReturn` + `conceal.watcher.return` to run on non-finish
      closes too (rendered walk back), or move him back to `LastSeenPlace` on stale release.
    - **`conceal.watcher.follow*.md` (D-609)** requires `count(fact('scene-open', {})) > count(fact('scene-close', {}))`.
      Under Q1-B, a concealed watcher will follow open-encounter relocations (`world.commit.a-private-room`, willing
      `brief.slip-away`, or mid-encounter `cover + act -> route`), and will NOT auto-follow a non-encounter talk slip
      (where non-concealed voyeurs still use `conceal.watcher.trail` on perceived departures).
    - **`conceal.watcher.trail.md` (D-582)** checks `beats_since(slipped-away) <= beats_since(aftermath return)` (it
      does NOT check `returned-composed` or `scene-close`), and **`ActSituationDerivation.SlipIsLive` (`:135-169`)**
      only clears on `returned-composed` or `aftermath {kind: 'return'}`. Every standalone slip-away end or non-finish
      brief close MUST commit `returned-composed` (and `conceal.watcher.trail`'s precondition must also clear on
      `returned-composed` / `scene-close`), preventing D-291's permanent-Brief bug and stale-trail misfires!
12. **`PostEncounterState` (D-466) stays cleanly isolated on non-finish closes `[code]`:**
    - `PostEncounterState.Of` (`PostEncounterState.cs:115-170`) activates ONLY on `aftermath {a: wife, kind: 'return'}`
      (written by `finishresolve.return`). Non-finish closes and standalone route returns therefore do NOT force
      `OtherManAway = true` or trap the night in `Settling -> World -> Realized`, which aligns directly with D-559
      (multi-encounter wear-down).
13. **D-612 `RouteOpenerMinBeats = 7` is a hardcoded C# literal (`StoryletSelector.cs:2533`) `[code]`:**
    - Hardcoded `public const int RouteOpenerMinBeats = 7` conflicts with the repo's No-Hardcoded-Defaults RP rule and
      (as a beat counter) sits in tension with I-18 ("counters may only suppress repetition"). Must be ruled in Q11: if
      retained for any route family, move it to UI-backed `EngineSettings` (fail-fast when absent, zero C# default).
14. **Missing subsystems & test blast radius omitted from original §8 `[code; test]`:**
    - `HeadlessSimulator.cs:605-660` duplicates `DramaStepOrchestrator`'s `MayOpenEncounter`, `ResolvePendingFrame`,
      `RouteRelocation`, and `RouteApplied` logic — both must share one domain helper.
    - `AgentPolicy.Alignment` (`:466-495`) currently gives wife `agenda:conceal` a flat `0.60m` (below display `0.70–1.0`
      and act `0.90m`) and gives `other` `0.15m` for `agenda:conceal` — so once forced D-588/D-590f reservations are
      removed, independent route pricing MUST be explicitly designed in `AgentPolicy` so routes can actually win when
      appropriate without starving warm-up!
    - 38 test files (173 matches) reference route/cover/invariant primitives — notably `PrivateRouteContentTests.cs:40-71`
      and `PrivateRouteTests.cs:88-93` hard-assert the exact 4-item `IsPrivatePolicy` producer list,
      `PrivateRouteTests.cs:114-158` hard-assert `DRAMA-SEL-002` when no route/exit exists, and
      `EncounterRouteTests.cs:44-59` hard-asserts `SceneThread.Escalation` on the 4 relocation storylets.

---

## 13. Working-Subsystem Compatibility & Non-Regression Matrix

Every currently working Drama Engine subsystem that touches routes, cover, encounters, or closes is listed below with
the invariant that D-628 MUST preserve and the consumer test(s) that prove no regression (per `AGENTS.md` shared-primitive
rule):

| Working subsystem | Load-bearing invariant to preserve | D-628 hazard if careless | Required guard & consumer tests |
|---|---|---|---|
| **D-601 Facade cover-zone pinning** | `cover.pair.take` resolves one room-graph `CoverZone` (`DiscoverRisk <= maxCoverDiscoverRisk`), stamps `zoneId` on `cover`/`cover-change`, pins subsequent acts to that zone with no second move | Under Q1-B, standalone `cover.pair.take` has no `EncounterFrame` yet; opening an encounter on the next act could lose `CoverZoneId` or re-pick a zone | `EncounterPolicyContext.Open` reads active `cover` fact's `zoneId` when opening `Public+Covered`; `FacadeCoverD601Tests` |
| **D-534 / D-537 / D-540 Facade visibility & cover release** | Public+Exposed admits only `publicContact == Open`; covered facade hides pair from visible husband (`Hidden`); relocating out releases facade cover so watcher can see them | Standalone `cover.pair.take` -> `brief.slip-away`/`world.commit.a-private-room` bypasses `ReleaseFacadeCoverOnRoute` because `routePair` isn't open | Release active facade-scoped `cover` on ANY relocation leaving the cover's room; `FacadeCoverCapacityTests`, `SceneFrameContentTests`, `StateCommitterTests` |
| **D-568 Facade voice & speech budgets** | Covered facade uses whisper/low-voice rules without exceeding 4000-char speech budget | Standalone cover before `scene-open` has no `EncounterFrame` yet | `FacadeVoice` reads active facade-scoped `cover` OR `Public+Covered` frame; `DramaScenePromptBuilderTests`, `SpeechBandsTests` |
| **D-592 Discovery grounding** | Discovery requires committed `observed-interaction` along authored sightline/sound path; `discovery.near-catch` requires live `ActContinuity.Open` + sound path | Standalone talk slip-away / cover with 0 acts must NOT trigger `discovery.near-catch` | `ActContinuity.Open` remains null until a contact act lands; `DiscoveryObservationTests`, `AwarenessAndDiscoveryGroundingTests` |
| **D-621 Husband witness & S1–S4 seams** | Public beats (`witness:public-surface`) resolve husband witness at origin room; S1 (pre), S2 (open/0-act), S3 (fresh departure), S4 (post) stay bounded; `no-watch` stays encounter-scoped | Under Q1-B, standalone cover has `scene.IsOpen == false`, silently disabling S2 (`facilitate.give-the-room`) | Keep `witness:public-surface` on all route beats (incl. `brief.slip-away.talk`); extend S2 in `EncounterSeam.Of` to active standalone cover (0 acts); `HusbandWitnessTests`, `EncounterSeamTests` |
| **D-315/D-316/D-378/D-397/D-487/D-609/D-629 Watcher lane** | Terminal encounters run `finish -> resolve -> conceal.watcher.return -> finishresolve.return`; follow family (`.hunting`/`.ashamed`/base) owns beat after perceived relocation; trail catches up on perceived departure | (a) Non-finish close releases `concealed` in-place in bunkie without moving husband back; (b) standalone slip end leaves stale `slipped-away` for `conceal.watcher.trail`; (c) D-629 variant owner check broken | Resolve Q10 (return watcher to `LastSeenPlace` or render `conceal.watcher.return` on non-finish close); clear `SlipIsLive` + trail cue on `returned-composed`/`scene-close`; keep D-629 family check; `WatcherFollowReservationTests`, `WatcherReturnTests`, `WatcherTrailTests`, `WatcherPovTests` |
| **D-527 EncounterPolicy & multi-man (DQ-3/DQ-4)** | Pinned `EncounterPolicy` drives `actBudget`, `finishAllowed`, `finishPolicy`, `locationPolicy`, `privacyFloor`; material changes write successor frames without resetting encounter id or `ActsLanded`; `route:not-the-open-pair` blocks other suitors | Allowing `world.commit.a-private-room` as opener could bypass `route:not-the-open-pair` or `PolicyContext.Origin` or break `ValidateRouteRequest` single-route I-59 | Extend `EvaluateScene`'s `route:not-the-open-pair` to `world.commit.a-private-room`; keep `EncounterPolicyContext.Origin` recognizing `private-room-committed`; keep single-route-per-open-encounter (`ValidateRouteRequest`, I-59); `EncounterPolicyResolverTests`, `EncounterIdentityGapTests`, `AgentDirectorMultiManTests` |
| **D-446 / D-513 Per-act target consent** | Every non-initiator target evaluates `AdvanceResponse.Willingness` against authored per-band floors; non-accept acts never render | Private-room willingness could accidentally bypass or override `AdvanceMatrix.ActFailures` | `PrivateRoomWillingness` READS `AdvanceMatrix` read-only and NEVER waives per-act consent (R7); `AdvancePlanTests`, `AdvanceMatrixTests` |
| **D-516 / D-560 / D-598 Display response debt** | A taken display leaves the viewer owing his own `advance-started` overture; routes cannot jump ahead of unpaid display debt | Standalone `world.commit.a-private-room` omitted from `ApplyRouteOpenerPreEncounterGate` could bypass display debt or beat-2 prose `courted` | Include `world.commit.a-private-room` in `ApplyRouteOpenerPreEncounterGate` (D-516 display debt + D-598 Engine pre-encounter check); `DisplayResponseSelectionTests`, `EscalationIsNeverExcludedTests` |
| **D-466 / D-478 / D-482 Post-encounter window** | Terminal return (`aftermath {kind: 'return'}`) opens `Settling -> World -> Realized` with `OtherManAway` for participating men only | Non-finish close or talk return accidentally writing `aftermath {kind: 'return'}` would lock out the other man and break D-559 wear-down | Standalone/non-finish exits write `returned-composed` (clearing `SlipIsLive`), NEVER `aftermath {kind: 'return'}`; `PostEncounterTests` |
| **D-462 / D-519 / D-594 / D-597 Act menu & variety** | No rung ordering; band-fit + family variety + register progression remain soft/authored | Changing route opening must not reintroduce rung order or counter-gated escalation (I-18) | Zero rung ordering added; `AgentPolicyTests`, `NoScriptChecksTests` |
| **D-603 / D-604 / D-630 Public vs private prose boundary** | Shared scene never carries outsider knowledge or prohibited private leaks; wife's internal willingness thoughts belong in her `PrivateDirectives` | Putting "I will suck him off / let him cum on my face" into shared scene contract would violate D-603/D-604/D-630 | Inject grounded admitted-act willingness preview ONLY into wife `PrivateDirectives`; `ProseFirstVerificationTests`, `DramaScenePromptBuilderTests`, `ContractBuilderTests` |
| **D-608 Scenario-generic route content** | `world.commit.a-private-room` never hardcodes `"the party"` or `"bunkie"` — uses `{place}` | Copying operator's `"bunkie"` example verbatim into contract breaks Campground and fails `PrivateRouteContentTests` | Keep `{place}` placeholder in contract; `PrivateRouteContentTests` |
| **D-620 Durable encounter identity on opener** | Route opener keeps `EncounterId`/`EncounterFrame`/`SpeechModes` even when its prose misses a rung | Widening opener set to `private-room-committed` must flow through identical `EncounterId` / `PendingSpeechModes` path | Single shared opener helper read by `DramaStepPlanner`, `DramaStepOrchestrator`, `SceneBoundary`, `StateCommitter`, `HeadlessSimulator`; `RouteOpenerUnearnedRungTests`, `SceneBoundaryTests` |
| **D-372 Bug-detector invariant (`DRAMA-SEL-002`)** | Real bugs (e.g., broken catalog, selector pass accidentally excluding all acts with no designed exit) still fail loudly | Weakening or deleting `EnforceOpenEncounterHasAction` would hide real bugs like D-629 | Keep `EnforceOpenEncounterHasAction` strict; exempt ONLY an explicitly reserved designed non-finish exit beat (exact same pattern as D-284/D-379/D-629); `PrivateRouteTests`, `WatcherFollowReservationTests` |

---

## 14. Open Decisions Analysis & Grounded Recommendations (Q1–Q11 — ALL PENDING OPERATOR RULING)

> **Rule:** Every decision below is **OPEN**. Recommendations are grounded in code evidence and engine invariants to
> help the operator rule; **no code or content is changed until the operator rules**.

### Q1 — Route lifecycle: what opens `scene-open` vs. what is standalone positioning?
- **Option Q1-A (Willing routes open; talk/cover stay non-encounter):** `world.commit.a-private-room` and willing
  `brief.slip-away` open `scene-open` (only when willingness readiness passes); `cover.pair.take` and
  `brief.slip-away.talk` do NOT open `scene-open` — they set positioning state (`cover` / `slipped-away {how: 'talk'}`),
  let warm-up flirts/propositions run freely, can end cleanly via `cover.pair.leave` / `brief.return-composed`, or can
  transition into an encounter via a landed contact act (inheriting D-601 `CoverZoneId`) or via chaining to
  `world.commit.a-private-room` / willing `brief.slip-away`.
- **Option Q1-B (Only `world.commit.a-private-room` and first landed contact act open `scene-open`):** `cover.pair.take`
  and ALL `brief.slip-away*` stay positioning beats until a contact act lands or `world.commit.a-private-room` commits.
- **Option Q1-C (Every route still opens `scene-open`, and every open encounter can exit at 0 acts):** Keeps D-590
  strictly, relies on `encounter.end.step-back` for 0-act exits. **Con:** forces encounter frame, budget, speech modes,
  and watcher-follow machinery onto a simple "let's go talk" beat or a low-willingness cover.
- **Recommendation: Option Q1-A** (cleanest match to R1–R6: "private room = let's go have sex" opens Private encounter
  when ready; willing slip opens Brief/Private when ready; standalone cover & talk slip never force encounter
  machinery yet seamlessly host warm-up, chain into private/slip, or end cleanly; D-537/D-601 still prevent unrouted
  plain-sight acts in public rooms).

### Q2 — Allowed route chains & encounter continuity
- **Required by R2:** `cover.pair.take -> world.commit.a-private-room` and `cover.pair.take -> brief.slip-away*`.
- **Additional natural chains to rule on:**
  - `brief.slip-away.talk -> world.commit.a-private-room` (talk in garden/den escalates to "meet me in the bunkie") —
    **recommend ALLOW** (under Q1-A, talk didn't open a scene so I-59 single-route-per-encounter is completely untouched!).
  - `brief.slip-away (willing, open) -> world.commit.a-private-room` — **recommend ALLOW ONLY after closing** (or if
    current place privacy < private floor, keeping single private route per open encounter per I-59).
  - `world.commit.a-private-room -> cover.pair.take` / `-> brief.slip-away` — **recommend DISALLOW while Private
    encounter is open** (already in a private room; can happen only after encounter closes).
- **Encounter continuity on chain:** When chaining from an **open** covered Facade encounter (`cover` + ≥1 landed act
  -> `world.commit.a-private-room` or willing `brief.slip-away`), **recommend PRESERVE one encounter** via existing
  `AppendPolicySuccessorFrames` + `ReleaseFacadeCoverOnRoute` (keeps durable id, landed act count, speech modes, watcher
  follow). When chaining from a **standalone** (0-act) cover or talk slip-away, open a fresh encounter at the destination.

### Q3 — What makes `world.commit.a-private-room` mean willingness (without blanket consent)?
- **Option Q3-A (Live per-act readiness check + grounded wife private thoughts — recommended):**
  `PrivateRoomWillingness` evaluates `AdvanceMatrix` + `ExposurePolicy` + hard limits for the pair at the resolved
  destination private room. Eligible when **both** wife and other have at least one admitted encounter act at band ≥
  configured `minPrivateRoomBand` (e.g., band 1 or band 3 — configurable in `EngineSettings`, zero code default!).
  Commits `private-room-committed` + `wife-desire-other` + `desire-spoken`. Injects the exact live `AdmittedActFamilies`
  (manual / oral / penetrative / finish-permitted, or warm-up only) into **wife `PrivateDirectives` only**. Each
  subsequent act still runs its own `AdvanceMatrix` + precondition + limit gate (R7: "not all encounter acts may be on
  the table").
- **Option Q3-B (Separate explicit acceptance beat first, e.g. `wife.proposition` / `om.proposition`):** Requires a prior
  `advance-answered: accept` before `world.commit.a-private-room`. **Con:** slows spontaneous passionate nights where
  both are already hot after display + flirt.
- **Recommendation: Option Q3-A** (works for both spontaneous high-heat nights and warmed-up reserved wives, never puts
  an unwilling pair into an empty private room, never grants blanket consent, and directly powers the operator's internal
  thoughts requirement).

### Q4 — How `brief.slip-away` expresses "talk" vs "willing"
- **Option Q4-A (Separate authored variant `brief.slip-away.talk` alongside willing `brief.slip-away`/`.hungry`/`.escaping`
  — recommended):** Deterministic, I-06 compliant (prose never guesses the outcome). `brief.slip-away.talk` has low
  arousal/attraction floors, writes `slipped-away {how: 'talk'}` (no `desire-spoken`, no `scene-open`), hosts private
  conversation/flirts/propositions, can end via `brief.return-composed` (clearing `SlipIsLive`) or escalate to an act or
  `world.commit.a-private-room`. Willing `brief.slip-away`/`.hungry`/`.escaping` require `RouteReadiness` (≥1 admitted
  destination act), drop `scene-open <= scene-close` (repairing D-535!), and open/re-frame a `Brief` encounter.
- **Option Q4-B (Single storylet with a `Check` deciding talk vs willing):** Less transparent in the inspector and harder
  to tune per persona (a reserved wife wants to propose *talk*; an uninhibited wife wants to propose *hungry slip*).
- **Recommendation: Option Q4-A.**

### Q5 — `cover.pair.take` standalone semantics & D-588 cover starter
- **Recommendation:**
  1. **Retire forced `ApplyCoverStarterReservation` (D-588) and `IsReservedBeat`'s cover bypass.** Let `cover.pair.take`,
     `brief.slip-away*`, and `world.commit.a-private-room` compete via `AgentDirector` / `AgentPolicy` with tuned
     alignment (persisted in `EngineSettings.director`) + generalized `recentRouteOpenerDamping` across all three
     families! That stops cover from displacing warm-up flirts when she isn't ready (`3018b7e7`) AND ensures cover,
     slip, and private room all genuinely appear across a night.
  2. **Remove unconditional `desire-spoken` and forced sexual line from `cover.pair.take.md`** (unless already willing);
     add **`cover.pair.leave.md`** so standalone cover can end cleanly with 0 acts without triggering `cover.pair.slip`'s
     panic/exposure.
  3. **Preserve D-601** (single-move `CoverZone` pinning via `cover.zoneId`) and **D-621 S2** (extend `EncounterSeam` S2
     to standalone active cover).

### Q6 — Superseded vs. retained rules (exact disposition table)
| Rule | Current behavior | Recommended disposition |
|---|---|---|
| **D-590** (route opens, act never) | Only `slipped-away`/`cover`/finish open `scene-open` | **Amend:** explicit encounter-commitment routes (`world.commit.a-private-room`, willing `brief.slip-away`) OR first contact act under active cover/talk-slip open `scene-open`; unrouted plain-sight public contact still blocked by D-537/D-601 |
| **D-588** (forced cover starter) | Forces `cover.pair.take`, bypasses `AgentDirector`, displaces warm-up | **Supersede** with readiness-aware `AgentPolicy` route pricing + soft 3-family variety damping |
| **D-590f** (`ApplyClosedPairRouteReservation`) | Forces `brief.slip-away*`/`cover.pair.take` after any close, bypasses `AgentDirector`, ignores private room | **Supersede** (or keep ONLY as non-forced post-close utility weight across all 3 route families) |
| **D-591** (routes write `desire-spoken`) | `cover.pair.take` & `brief.slip-away*` always write it; private room never | **Re-scope:** `world.commit.a-private-room` & willing `brief.slip-away*` write it (after readiness passes); standalone `cover.pair.take` & `brief.slip-away.talk` do NOT |
| **D-535** (`ProducerForFrame` Facade -> slip) | Hardcodes `Facade -> brief.slip-away` (and broken by `scene-open <= scene-close`) | **Widen & Fix:** remove `scene-open <= scene-close` from `brief.slip-away*`; allow open covered Facade to route to **either** `brief.slip-away*` **or** `world.commit.a-private-room` |
| **D-284** (`ApplySceneExitReservation`) | Stuck-at-budget route-out to any eligible `content:relocation` | **Keep** as one path when an unused route is eligible; **pair with D-559/D-625 non-finish exit** when no route is eligible or route already completed |
| **D-372 / D-590** (`EnforceOpenEncounterHasAction`) | Throws `DRAMA-SEL-002` when no action/route/watcher/seam owns open encounter | **Keep as bug detector;** add exemption for the reserved designed non-finish exit beat (`ApplyNonFinishEndReservation`) |
| **D-598** (`ApplyRouteOpenerPreEncounterGate`) | Engine pre-encounter + no unpaid display debt on cover & slip | **Extend** to `world.commit.a-private-room`; decide exemption for `brief.slip-away.talk` (Q4/Q11) |
| **D-612** (`RouteOpenerMinBeats = 7`) | Hardcoded 7-beat floor on `brief.slip-away*` only | **Rule in Q11** (migrate to `EngineSettings` or retire for state readiness) |

### Q7 — Finish & partial-encounter endings (D-559 / D-625 / DQ-3)
- **Recommendation:** Keep `SingleFinishEnds` / `AllActiveMenMustFinish` as the **satiety** rule (unchanged for
  encounters that reach finishable acts!). Add **two designed non-finish exit storylets** reserved by
  `ApplyNonFinishEndReservation` (running AFTER finish, D-284/D-379 route, watcher, and S2/S3 husband seam reservations):
  1. **`encounter.end.without-finish`** (when `FinishPending == true` and no eligible his-finish, no eligible finishable
     act, and no unused eligible route): closes the encounter (`endsEncounter: true`, `reason: declared` or new
     `budget-non-finish`), commits `returned-composed` (clearing `SlipIsLive`) and releases any cover, applies D-559
     wear-down deltas (boundary/conscience drift, lingering arousal/thrill) so repeated encounters carry progress across
     the night, and does NOT write `aftermath {kind: 'return'}` (so `PostEncounterState` doesn't lock out the other man).
  2. **`encounter.end.step-back`** (safety-net 0-act / sudden-refusal stand-down when an open encounter has zero eligible
     open-encounter actions and no route/watcher/seam): cleanly steps back, closes `scene-close`, releases cover, clears
     `SlipIsLive`, and avoids `DRAMA-SEL-002`.

### Q8 — Priority, doc order, & acceptance shape
- **Doc order:** Amend `DRAMA-ENGINE-INTENT.md`, `ENCOUNTER-ENGINE-REFERENCE.md`,
  `ENCOUNTER-ACT-SELECTION-ORDER-COOLDOWN-SPEC.md`, `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md`, `D559`, `D-625`,
  `D-628`, `DECISIONS.md`, `DRAMA-BACKLOG.md`, and `HOLISTIC-STATE` in lockstep with code slices (Slice 0 records
  rulings first; each code slice updates its referenced docs in the same pass).
- **Acceptance shape:** Operator's own app sessions on the rebuilt build covering six observable paths (see §15 Slice 6);
  no SessionHarness run unless explicitly authorized (DQ-17 = A).

### Q9 *(new from code audit)* — `world.commit.a-private-room` agency & arrival shape
- **Why this must be ruled:** Today `world.commit.a-private-room.md` is `world: true` (`AgentDirector` skips it
  completely!) and performs immediate simultaneous relocation (`relocation: "private-room"`).
- **Option Q9-A (Recommended):** Change `world.commit.a-private-room` initiator to `role: "wife"` (preserving entryId
  for backward compatibility with pinned sessions/tests, removing `content:world`, adding wife intention + `AgentPolicy`
  alignment, and optionally adding a partner-initiated `other.commit.a-private-room` variant so the other man can also
  initiate!), keeping **single-beat staggered-arrival relocation** (`relocation: "private-room"`: contract stages
  "Meet me in {place} in five minutes" / staggered walk -> door closing around them in `{place}`, with her private
  channel carrying her live admitted-act willingness thoughts).
- **Option Q9-B (Two-beat split):** Split into an appointment beat (like `wife.meet-me`, staying in the shared room) +
  a later arrival beat. **Con:** adds delay/extra state machine (`secret-meeting` fulfillment) and duplicates
  `wife.meet-me`'s existing post-crossed appointment lane.
- **Recommendation: Option Q9-A** (one clean beat, agent-proposable, immediately delivers the pair into `{place}` ready
  for acts, preserves `PrivateRouteContentTests`/`PrivateRouteTests` scenario-generic `{place}` & relocation contract).

### Q10 *(new from code audit)* — Concealed watcher cleanup on non-finish / standalone route close
- **Why this must be ruled:** `StateCommitter.ReleaseStaleHusbandConcealment` (`:1265`) clears `concealed` on
  `closedWithoutFinish` without moving the husband back to `LastSeenPlace`, which would strand an unconcealed husband
  inside the bunkie with the pair.
- **Option Q10-A (Recommended):** Widen `WatcherReturn.AwaitingReturn` + `ApplyWatcherReturnReservation` +
  `conceal.watcher.return.md` so a concealed watcher who watched an encounter that closed without a finish STILL gets
  his rendered `conceal.watcher.return` beat back to `BelievedPlace` (when a sighting exists), and keep
  `ReleaseStaleHusbandConcealment` as a secondary cleanup that ALSO moves him back to `LastSeenPlace` if no return beat
  was possible.
- **Option Q10-B:** Update `ReleaseStaleHusbandConcealment` to silently move him back to `LastSeenPlace` on non-finish
  close without a rendered return beat.
- **Recommendation: Option Q10-A** (consistent with D-378 "no silent teleport" and D-621 husband agency).

### Q11 *(new from code audit)* — D-612 `RouteOpenerMinBeats = 7` disposition
- **Why this must be ruled:** `StoryletSelector.RouteOpenerMinBeats = 7` (`:2533`) is a hardcoded C# constant scoped
  only to `brief.slip-away*`.
- **Option Q11-A (Recommended):** Migrate `minBeatsBeforePrivateRoute` (e.g. `7`, or `0` to disable) into UI-backed
  `EngineSettings.routes` (fail-fast when missing, zero C# default), apply it to willing `brief.slip-away*` and
  `world.commit.a-private-room` (preventing beat-3 private-room jumps!), and **exempt** `brief.slip-away.talk` and
  `cover.pair.take`.
- **Option Q11-B:** Retire the beat counter completely (aligning strictly with I-18) and rely on D-598 (Engine
  pre-encounter move + no unpaid display debt) + `RouteReadiness` state thresholds.
- **Recommendation: Option Q11-A** (honors the operator's D-612 ruling from session `c1ffadfb` while removing the
  hardcoded C# literal and keeping talk/cover unblocked).

---

## 15. Phased Implementation Plan (Slices S0–S6, Gated on Operator Rulings Q1–Q11)

> **Execution Gate (Hard Rule: No RP Engine Code Changes Without Plan + Confirmation):**
> Do NOT start Slice 1 until the operator confirms rulings on Q1–Q11 and gives explicit go-ahead. Once approved,
> execute Slices S0–S6 in order without stopping between slices (unless a scope change, unapproved DB mutation, or
> blocker arises). Every slice ends with targeted `--filter` tests green (never full suite) and lockstep doc updates.

### Slice 0 — Operator Rulings & Specification Lockstep (Docs + Comment Cleanup Only)
- **Objective:** Lock Q1–Q11 rulings as binding authority before touching runtime behavior.
- **Edits:**
  - Append `D-628` ruling entry to `DECISIONS.md` recording operator choices for Q1–Q11.
  - Update `DRAMA-ENGINE-INTENT.md`, `ENCOUNTER-ENGINE-REFERENCE.md` (§3, §4.3, §7.1, §7.2, §7.3),
    `ENCOUNTER-ACT-SELECTION-ORDER-COOLDOWN-SPEC.md`, `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` (§13.2/§13.11),
    `D559-NON-FINISH-ENCOUNTER-ENDINGS-CHANGE.md`, `D-625-LOW-WILLINGNESS-ENCOUNTER-PATH-PLAN.md`, and this plan
    (moving status from `OPEN DESIGN` to `APPROVED PLAN`).
  - Fix stale `D-589` -> `D-590` XML doc comments in `ActRungs.cs:46`, `SceneBoundary.cs:468,528`,
    `DramaStepPlanner.cs:143`, `StateCommitter.cs:1146`.
- **Verification:** Docs consistent; zero runtime behavior change.

### Slice 1 — Shared Pure Domain Primitives, `EngineSettings.routes`, & Opener Consolidation
- **Objective:** Introduce fail-fast configuration and pure readiness/opener helpers with zero runtime behavior change
  yet (additive + tested in isolation).
- **Code touchpoints:**
  - `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/EngineSettings.cs`: add required `RouteSettings` block
    (e.g., `privateRoomMinAdmittedBand`, `willingSlipMinAdmittedBand`, `minPartyBeatsBeforeWillingRoute`,
    `wifeRouteAlignment`, `otherRouteAlignment`, `privateRoomRouteAlignment`, `nonFinishEndEnabled` — exact fields
    locked by Q1–Q11 rulings; every accessor fail-fast `DRAMA-CFG-002`, zero defaults).
  - `PayloadSchemaValidator.cs`, `DramaKindDescriptors.cs`, Guided Editor (`EngineSettings` editor component),
    `content/drama/EngineSettings/engine.md`, and inline test `EngineSettings` fixtures (e.g., `DramaFixtures.cs`).
  - New pure domain service `DreamGenClone.Domain/RolePlay/Drama/Director/RouteReadiness.cs`:
    - `Evaluate(StoryletEntry route, IReadOnlyDictionary<string, string> bindings, string destinationLocationId, SelectionRequest request)`
      -> `RouteReadinessResult(bool Ready, IReadOnlyList<string> AdmittedActFamilies, int? HighestAdmittedBand, bool FinishPermitted, string? FailureReason)`.
    - Evaluates candidate ladder acts at `destinationLocationId` using **existing** `AdvanceMatrix.ActFailures`,
      `ExposurePolicy.Evaluate`, and hard limits — strictly read-only, zero fallback, zero blanket consent.
  - New `content/drama/FactType/private-room-committed.md` (`Engine`, `Private`, args `a`, `b`, `place`).
  - Consolidate encounter-opening & route-ownership checks into ONE shared domain helper in `DramaStepPlanner.cs`
    (`PlanEncounterTransition`) called by BOTH `DramaStepOrchestrator.cs:1395-1455` and `HeadlessSimulator.cs:605-655`,
    reading `ActRungs.WritesRouteOpener` (updated per Q1 ruling to include `private-room-committed` and handle talk vs
    willing `slipped-away` + standalone vs opening `cover`).
- **Tests (targeted):**
  - New `RouteReadinessTests.cs` (willing uninhibited wife admits multiple families; reserved wife in `3018b7e7` state
    fails readiness; partial-table wife admits manual only and excludes oral/penetrative; hard limits excluded; missing
    `EngineSettings.routes` throws `DRAMA-CFG-002`).
  - Existing: `PayloadSchemaValidatorTests`, `DramaKindDescriptorsTests`, `RolePlayNoFallbackGuardTests`,
    `PackValidityTests`.

### Slice 2 — Independent Route Content, State Transitions, Cover Pinning & Release Fixes
- **Objective:** Make all three route families independently startable, endable, and clean on state transitions.
- **Content touchpoints (`content/drama/Storylet/`):**
  - `cover.pair.take.md`: per Q1/Q5 ruling, drop unconditional `desire-spoken` / forced sexual line (keep
    `cover {scope: 'facade', zoneId}`, `cover-change`, `witness:public-surface`, D-601 `relocation: "covered"`).
  - New `cover.pair.leave.md`: clean standalone step-out from cover (requires active pair `cover`, no `intimacy-step`
    required, writes `cover {kind: 'none'}` + `cover-change {to: 'none', how: 'left'}`, lowers concealment cleanly).
    Keep `cover.pair.slip.md` as the tense mid-act cover failure.
  - `brief.slip-away.md`, `brief.slip-away.hungry.md`, `brief.slip-away.escaping.md`: remove `scene-open <= scene-close`
    (fixing live D-535 breakage and enabling `cover -> brief.slip-away`!); guard instead against already-live slip /
    already-routed frame (`not exists` active slip or selector `route:completed`). Keep `wife-desire-other` +
    `desire-spoken` on these willing variants (gated by `RouteReadiness` in Slice 3).
  - New `brief.slip-away.talk.md`: low-floor social/talk variant ("let's go somewhere less quiet and talk"),
    `relocation: "private-if-needed"`, `witness:public-surface`, writes `slipped-away {a: wife, b: other, how: 'talk'}`
    ONLY (no `desire-spoken`, no `scene-open`), contract stages quiet conversation with no forced sexual line.
  - `world.commit.a-private-room.md`: per Q3/Q9 ruling, set `initiator: {role: "wife", world: null}` + intention (remove
    `content:world`, keep `content:route`, `content:relocation`, `witness:public-surface`, `relocation: "private-room"`,
    scenario-generic `{place}` wording per D-608); write `private-room-committed` + `wife-desire-other` +
    `desire-spoken` (keep `scene-beat` for `EncounterPolicyContext.Origin`); contract supports staggered-departure
    commitment phrasing ("Meet me in {place} in five minutes" -> door closes around them). Optionally add
    `other.commit.a-private-room.md` if Q9 rules dual agency.
  - `conceal.watcher.trail.md`: update D-582 slip-freshness clause so `returned-composed` or `scene-close` also clears
    an ended slip cue (preventing stale trail after standalone talk return or non-finish close).
- **Code touchpoints:**
  - `EncounterPolicyContext.cs`: (a) `Open` reads active `cover` fact's `zoneId` (when opening `Public+Covered` from
    standalone cover) so D-601 cover pinning survives Q1-A/B; (b) `Origin` recognizes `private-room-committed` as
    `EncounterOrigin.Planned`.
  - `SceneBoundary.cs`:
    - Stage 1 openers updated per Q1 ruling (`private-room-committed`, willing `slipped-away {how != 'talk'}`, finish,
      and contact act under active standalone cover/talk-slip if Q1-A/B).
    - Stage 3b `ReleaseFacadeCoverOnRoute` runs whenever a pair relocates out of their covered room (even when
      `routePair` was not previously open or opened this step), closing the standalone-cover D-540 leak!
  - `EncounterSeam.cs`: extend `S2EncounterOpen` to active standalone `cover` (0 acts landed, 1 husband move bound) if
    Q1-A/B leaves cover outside `scene-open`.
  - `ContractBuilder.cs`:
    - For `world.commit.a-private-room`, inject grounded admitted-act willingness clause from `RouteReadiness` into
      **wife `PrivateDirectives` ONLY** (never shared scene, honoring D-603/D-604/D-630 & R7).
    - Ensure `IsRelocationBeat` skips `FacadeSharedSpaceProhibition` for all route beats (D-576).
  - `ActSituationDerivation.cs`: verify `SlipIsLive` returns false for `how: 'talk'` if talk is non-Brief, or clears
    cleanly on `returned-composed` / `scene-close` (preventing D-291 permanent-Brief regression).
- **Tests (targeted):**
  - Update & expand: `PrivateRouteContentTests`, `ConcealmentContentTests`, `FacadeCoverD601Tests`, `SceneBoundaryTests`,
    `ContractBuilderTests`, `DramaScenePromptBuilderTests`, `EncounterSeamTests`, `D142ActSituationTests`,
    `WatcherTrailTests`, `RouteOpenerUnearnedRungTests`.

### Slice 3 — Selector, Director, & Chaining Decoupling (`StoryletSelector`, `AgentPolicy`, `DramaStepPlanner`)
- **Objective:** Replace forced frame-bound route overrides with readiness-gated independent route selection and flexible
  cover -> slip/private chaining.
- **Code touchpoints:**
  - `StoryletSelector.cs`:
    - **Retire/replace forced `ApplyCoverStarterReservation` (D-588)** and **`ApplyClosedPairRouteReservation`
      (D-590f)** so routes are no longer force-reserved over warm-up flirts or bypassing `AgentDirector`. Move
      `recentRouteOpenerDamping` into a clean soft variety pass covering all **three** families (`cover`, `slip`,
      `private-room`).
    - **Add `ApplyRouteReadinessGate`**: for willing routes (`world.commit.a-private-room`, willing `brief.slip-away*`),
      exclude with named failure (`route:not-willing-for-encounter` / `route:no-admitted-act`) when
      `RouteReadiness.Evaluate` returns `!Ready`. Never gate `brief.slip-away.talk` or standalone `cover.pair.take` on
      ladder acceptance!
    - **Update `ApplyRouteOpenerPreEncounterGate` (D-598 / D-612):** include `world.commit.a-private-room`; read
      `minPartyBeatsBeforeWillingRoute` from `EngineSettings.routes` (removing hardcoded `RouteOpenerMinBeats = 7` per
      Q11); exempt `brief.slip-away.talk` / `cover.pair.take` per Q4/Q11.
    - **Widen `ProducerForFrame` / `ApplyPrivateRouteReservation` / `CoverBlockedEscalationNeeded` /
      `ApplyLadderOwnsTheOpenAct`:** an open `Facade` frame accepts **either** `brief.slip-away*` **or**
      `world.commit.a-private-room` as legal escalation/exit routes (preserving D-535 & R2), ranked by salience/agent
      preference through `ExposureRoutePlanner.Plan`, while preserving single-route-per-open-encounter
      (`route:completed` / `ValidateRouteRequest`, I-59).
    - **Update `EvaluateScene`:** extend `route:not-the-open-pair` to `world.commit.a-private-room` for multi-other-man
      safety (D-527).
    - **Preserve warm-up & enforce pre-encounter flow boundaries (see §16):**
      - Update inline `scene-continuity` stand-down (`StoryletSelector.cs:1823`) keep-set to include `content:route`
        (so removing D-588's forced cover starter does not let `scene-continuity` silently kill `cover.pair.take`,
        `cover.pair.leave`, or `brief.slip-away.talk` whenever a ladder act is eligible in `Phase.None`).
      - Update `EncounterPhasePolicy.ServesInApproachOver` (`EncounterPhase.cs:225`) to block `content:route` (closing
        the existing leak where `cover.pair.take` bypassed `EncounterPhase.Deferred` and `EncounterPhase.Rebuffed`
        because it does not carry `content:relocation`!).
      - Filter `ApplyPlanNeededReservation` (`StoryletSelector.cs:5710`) to willing encounter routes ONLY (excluding
        `brief.slip-away.talk`, so an accepted `om.proposition` / `wife.proposition` routes into
        `world.commit.a-private-room` or willing `brief.slip-away*`, never "let's just talk"!).
      - Apply Q12 pre-encounter prerequisite on `world.commit.a-private-room` / willing `brief.slip-away*` so high-heat
        willing routes do not jump past `om.flirt`/`wife.flirt`/`om.leading-question`/`wife.leading-question`/
        `om.proposition`/`wife.proposition`/`act.gaze*`/`act.hand-brush*`.
      - Update `CrossingUtility` (`CrossingUtility.cs:32`) for `brief.slip-away.talk` (fade with courtship post-crossed
        or keep neutral per Q12) and keep `world.commit.a-private-room` as the natural fulfillment of `secret-meeting`
        (from `wife.meet-me` or a matured `defer` appointment).
      - Verify `ApplyThread`, `ApplyLadderOwnsTheOpenAct`, and `EncounterPhasePolicy.Serves` keep pre-encounter flirts,
        propositions, `om.touch`, `act.gaze*`, `act.hand-brush*`, `cover.pair.leave`, and `brief.return-composed`
        eligible during standalone cover / `brief.slip-away.talk` (and audit `IsEntryAct` in
        `IsOpenEncounterActionCandidate` so `act.gaze*`/`act.hand-brush*` never contradict their "encounter is not
        open" contract).
  - `DramaStepPlanner.cs`: remove `CoverStarterId` and `IsClosedPairRouteReservation` from `IsReservedBeat` so
    `AgentDirector` actually chooses among eligible routes, displays, flirts, and approaches!
  - `AgentPolicy.cs`: price independent route beats cleanly via `EngineSettings.routes` alignment knobs so wife (and
    other man, if Q9 rules dual agency) can propose `cover.pair.take`, `brief.slip-away*`, and
    `world.commit.a-private-room` competitively without crushing warm-up or displays.
  - `DirectorPanelViewBuilder.cs`: surface any new failure reason codes (`route:not-willing-for-encounter`, etc.)
    cleanly in the session inspector.
- **Tests (targeted):**
  - Update & expand: `StoryletSelectorTests`, `PrivateRouteTests`, `EncounterRouteTests`,
    `EscalationIsNeverExcludedTests`, `AgentPolicyTests`, `AgentDirectorTests`, `AgentDirectorMultiManTests`,
    `DramaStepPlannerTests`, `DisplayResponseSelectionTests`, `AdvancePlanTests`, `HeadlessSimulatorTests`,
    `DramaSessionInspectorDirectorPanelTests`.
  - **Regression proof for `3018b7e7` state:** fixture with `wife.reserved` / `om.awkward` head-14 dims proves
    `world.commit.a-private-room` & willing `brief.slip-away` fail `route:not-willing-for-encounter`, `cover.pair.take`
    does NOT displace warm-up flirts or force an empty encounter, and `brief.slip-away.talk` / warm-up flirts remain
    playable!

### Slice 4 — Designed Non-Finish & No-Act Encounter Endings + Watcher Cleanup (D-559 / D-625 / D-628 R6)
- **Objective:** Close any open encounter cleanly when it reaches budget without a finishable act (D-559) or runs out
  of accepted acts (D-625 / `3018b7e7`), and guarantee concealed watchers return cleanly instead of stranding in the
  bunkie (Q10).
- **Content touchpoints (`content/drama/Storylet/`):**
  - New `encounter.end.without-finish.md` (tagged `content:encounter-end`, `endsEncounter: true`): warm-up-only /
    partial-table wear-down ending — closes encounter without terminal finish, releases cover, writes
    `returned-composed` (clearing `SlipIsLive`, NOT `aftermath {kind: 'return'}` so `PostEncounterState` stays off for
    D-559 multi-encounter wear-down!), applies modest wear-down deltas (boundaryFirmness/conscience drop, lingering
    arousal/thrill), moves back to shared space when away.
  - New `encounter.end.step-back.md` (tagged `content:encounter-end`, `endsEncounter: true`): 0-act / sudden-refusal
    stand-down when no act is accepted in an open encounter — clean withdrawal, releases cover, clears `SlipIsLive`.
  - `conceal.watcher.return.md`: if Q10-A is ruled, widen precondition so a concealed watcher can also return after a
    non-finish `scene-close` (when no terminal finish occurred and no `watcher-returned` was written since that close).
- **Code touchpoints:**
  - `StoryletSelector.cs`:
    - Add `ApplyNonFinishEndReservation` (runs AFTER `ApplyFinishReservation`, `ApplyPrivateRouteReservation`,
      `ApplySceneExitReservation`, watcher reservations, and S2/S3 husband seams, and BEFORE
      `EnforceOpenEncounterHasAction`):
      - Branch A (D-559 budget-spent non-finish): `FinishPending == true`, no eligible his-finish, no eligible
        finishable act, and no eligible unused relocation route -> reserve `encounter.end.without-finish` with failure
        `encounter:non-finish-end-reserved`.
      - Branch B (D-625 / R6 no-accepted-act exit): open encounter with zero eligible `IsOpenEncounterActionCandidate`
        and no reserved route/watcher/interrupt/seam owner -> reserve `encounter.end.step-back` (if `ActsLanded == 0`)
        or `encounter.end.without-finish` (if `ActsLanded > 0`) with `encounter:non-finish-end-reserved`.
    - `EnforceOpenEncounterHasAction`: recognize `NonFinishEndOwnsThePool` (exact same proof pattern as
      `ReservedWatcherBeatOwnsThePool` / `SeamHusbandMoveOwnsThePool`: one eligible `content:encounter-end` survivor +
      other candidates carry `encounter:non-finish-end-reserved`). **Keep `DRAMA-SEL-002` throwing whenever no
      designed exit beat exists in the pool!**
  - `DramaStepPlanner.cs`: include reserved `content:encounter-end` in `IsReservedBeat` so the reserved exit commits.
  - `WatcherReturn.cs` & `StateCommitter.cs`: implement Q10 ruling — widen `WatcherReturn.AwaitingReturn` for non-finish
    closes (Q10-A) and ensure `ReleaseStaleHusbandConcealment` restores `LastSeenPlace` (never leaving an unconcealed
    husband stranded inside the bunkie with the pair).
  - `SceneBoundary.cs`: verify `PolicyCloseReason` closes cleanly via `request.EndsEncounter` (`DeclaredReason` or new
    `NonFinishReason`) and releases any remaining pair cover on close.
- **Tests (targeted):**
  - New `NonFinishEncounterEndTests.cs`:
    - `c52586d4` shape (Private encounter, budget 5/5, only warm-up `1c–1g` landed, `finish:no-permitted-move`) ->
      reserves `encounter.end.without-finish`, closes encounter cleanly, preserves `PostEncounterState.Active == false`,
      clears `SlipIsLive`, next encounter starts fresh with wear-down deltas!
    - `3018b7e7` shape (open encounter, 0 acts accepted, S2 spent) -> reserves `encounter.end.step-back`, closes
      cleanly without `DRAMA-SEL-002`!
    - True bug shape (empty pool with no `content:encounter-end` beat) -> STILL throws `DRAMA-SEL-002`!
    - Watcher non-finish close shape -> concealed husband in bunkie returns to `LastSeenPlace` (never stranded visibly
      in bunkie)!
    - Terminal finish shape -> `finish -> resolve -> conceal.watcher.return -> finishresolve.return -> PostEncounter`
      completely unchanged!
  - Existing: `WatcherReturnTests`, `WatcherFollowReservationTests`, `PostEncounterTests`, `SceneBoundaryTests`,
    `PrivateRouteTests`, `StateCommitterTests`.

### Slice 5 — Optional Coupled D-625 Slice (`give-the-room` Opportunity Payoff, Only If Ruled With D-628)
- **Objective:** If the operator bundles D-625 Option 3 with D-628, make `opportunity-change {to: long, why: husband-left}`
  re-resolve the open frame's `EncounterTime` (`Brief` -> `Long`, switching `policy.public.covered.brief` ->
  `policy.public.covered.extended`, `actBudget: 2 -> 3`) inside `EncounterAxesDerivation.Derive` /
  `EncounterPolicyContext.Successor`.
- **Isolation:** Zero coupling to Slices 1–4; can land independently under D-625 if deferred.

### Slice 6 — Content Pack Manifest, Full Consumer Verification, Trail & Live Acceptance
- **Pack & DB:**
  - Bump & manifest `content/drama/pack.json`; run `helpers/dbq.ps1 drama-seed --check`; seed `dreamgenclone.dev.db`
    ONLY with operator authorization (never touch `dreamgenclone.snapshot.db` directly).
- **Targeted Test Unions (run in focused groups, never full suite):**
  1. Route & selector union: `RouteReadinessTests|NonFinishEncounterEndTests|PrivateRouteTests|EncounterRouteTests|EscalationIsNeverExcludedTests|StoryletSelectorTests`
  2. Content & cover union: `PrivateRouteContentTests|ConcealmentContentTests|FacadeCoverD601Tests|ConcurrentArenasTests|PackValidityTests`
  3. Director, consent & planner union: `AgentPolicyTests|AgentDirectorTests|AgentDirectorMultiManTests|DramaStepPlannerTests|AdvancePlanTests|DisplayResponseSelectionTests|HeadlessSimulatorTests`
  4. Lifecycle, watcher, seam & prompt union: `SceneBoundaryTests|StateCommitterTests|WatcherReturnTests|WatcherFollowReservationTests|WatcherTrailTests|EncounterSeamTests|HusbandWitnessTests|PostEncounterTests|ContractBuilderTests|DramaScenePromptBuilderTests|RouteOpenerUnearnedRungTests`
  5. Schema, guard & UI union: `PayloadSchemaValidatorTests|DramaKindDescriptorsTests|RolePlayNoFallbackGuardTests|DramaSessionInspectorDirectorPanelTests`
- **Live Acceptance Matrix (operator's own new sessions on rebuilt app — no harness unless explicitly authorized):**
  1. **Standalone cover -> leave:** pair takes cover (`cover.pair.take`), stays low-heat or flirts, steps back out
     (`cover.pair.leave`) with no forced act, no forced finish, no `DRAMA-SEL-002`.
  2. **Cover -> private room (R2):** pair takes cover (0 acts or 1–2 covered `1f` acts), then transitions to
     `world.commit.a-private-room`; facade cover releases (D-540), frame becomes Private, acts continue cleanly.
  3. **Cover -> slip-away (R2 + D-535):** pair takes cover, then transitions to `brief.slip-away*`; no precondition block.
  4. **Standalone private room with partial act table (R1 + R3 + R7):** pair goes straight to
     `world.commit.a-private-room` without prior cover; wife's private channel names ONLY acts her live state admits;
     she accepts lower/mid acts, refuses higher acts, and either finishes or exits cleanly via
     `encounter.end.without-finish` (D-559).
  5. **Talk-only slip-away -> talk & return, AND talk -> escalate (R1 + R4):** `brief.slip-away.talk` moves pair to
     quiet spot for conversation/flirts with no forced encounter; one session returns cleanly (`SlipIsLive` cleared),
     another escalates into `world.commit.a-private-room` or a first act.
  6. **Watcher regression check:** voyeur husband follows/trails perceived departure, watches terminal finish + resolve +
     rendered return, AND on a non-finish close returns cleanly to his believed room instead of stranding in the bunkie.

---

## 16. Pre-Encounter, Warm-Up, Flirt, Offer & Acceptance Flow Integration (Audit Addendum, 2027-01-01)

In response to the operator's audit question (*"has this plan already taken into account the existing pre-encounter and
'warm up', the flirt, offer, acceptance overall flows?"*), the full pre-encounter pipeline was audited against D-628
`[code; content]`.

### 16.1 Existing pre-encounter chain (verified in code & content)

1. **Display -> Display Debt -> Overture (D-508 / D-516):** `display.*` writes `displayed`; engine writes
   `display-answered {how: taken | refused}`. A `taken` display sets `DisplayResponseState.Owed = true` for that viewer
   until he plays a non-contact overture writing `advance-started` (`om.flirt`, `om.leading-question`,
   `om.proposition`). `[code: DisplayResponseState.cs, AdvanceMatrix.cs:112]`
2. **Mutual Flirts & Warm-Up (D-443 / D-446 / D-554):**
   - `om.flirt` writes `advance-started` + check `lands -> courted {a: other, b: wife}`.
   - `om.leading-question` writes `advance-started` + check `lands -> desire-spoken {a: wife, b: other}`.
   - `wife.flirt` writes check `lands -> wife-desire-other {a: wife, b: other}`; `wife.leading-question` writes check
     `lands -> desire-spoken {a: wife, b: other}`.
   - `act.gaze*` / `act.hand-brush*` (16 `content:flirt` entries) raise wife arousal (+6/+7), thrill, and lower
     boundary (-0.5) while stating *"no one is having sex and the encounter is not open"*. `[content]`
3. **Formal Offer & Engine Acceptance (D-446 / D-513):**
   - `om.proposition` & `wife.proposition` (`advance:formal`) require `(((courted or wife-desire-other) and
     desire-spoken) or crossed)` `[content]`.
   - Engine resolves `AdvanceResponse` at band 1 -> `advance-answered {kind: formal, verdict}`:
     - `accept` -> `AcceptedAdvanceGate.HasAccepted == true` -> `ApplyPlanNeededReservation` (`plan:needed`) reserves a
       character-initiated `content:relocation` route if no act is eligible in the current room (`StoryletSelector.cs:5675`);
     - `compromise` -> `HasPendingCompromise` -> `ApplyAdvanceCompromiseCeiling` withholds the highest eligible act band;
     - `defer` -> `SecretMeeting` writes `secret-meeting {atMinute}` -> `EncounterPhase.Deferred` holds off acts,
       approaches, and routes until `atMinute` (`SecretMeeting.cs`, `EncounterPhase.cs:114`);
     - `refuse` -> `Rebuff` writes `advance-refused` -> `EncounterPhase.Rebuffed` holds 2 beats (`Rebuff.cs`). `[code]`
4. **Covered Public Touch (`om.touch`, D-508 / D-242):** requires `cover`/concealment + `advance-started` +
   `((courted or wife-desire-other) and desire-spoken) or crossed`; check `lands` writes `intimacy-step 1f`, `falls-flat`
   writes `advance-refused` + `endsEncounter: true`. `[content: om.touch.md]`
5. **Post-Crossed Lead-Up (D-555 / D-560 / D-563):** `CrossingUtility` fades courtship (`0.35×`: `om.flirt`,
   `om.proposition`, `wife.flirt`, `wife.proposition`, `act.gaze*`, `act.hand-brush*`) and boosts direct moves (`1.5×`:
   `om.assumes`, `om.asks-again`, `om.hovers`) and invitations (`1.5×`: `wife.invites`, `wife.meet-me`, `wife.waiting`,
   deliberate `display.*`). `scene-close` resets `MayPreferAct` (D-560) so subsequent encounters open on lead-up, and
   `ApplyThread`'s `watch` exemption (`IsPairLeadUpBeat`, `StoryletSelector.cs:8841`) protects any 2-role wife/other
   beat initiated by either of them. `[code]`

### 16.2 Six integration gaps surfaced & closed in Slice 3

| # | Existing flow | What the first D-628 draft missed | How the plan now integrates it |
|---|---|---|---|
| **P1** | **Offer/acceptance -> `ApplyPlanNeededReservation` (`plan:needed`)** `[code: StoryletSelector.cs:5675]` | First draft did not check `plan:needed` against `brief.slip-away.talk` and wife-initiated `world.commit.a-private-room`. | Converting `world.commit.a-private-room` to wife-initiated (Q9-A) makes an accepted `om.proposition`/`wife.proposition` naturally route into `world.commit.a-private-room`! And filtering `ApplyPlanNeededReservation` to willing encounter routes ONLY (excluding `brief.slip-away.talk`) guarantees an accepted sex proposition never routes into "let's just talk". |
| **P2** | **Warm-up / flirt / proposition starvation** `[content: om.proposition.md, world.commit.a-private-room.md]` | Today `world.commit.a-private-room` only checks `arousal >= 45 / tension >= 35 / attraction >= 55`, with NO `courted`/`desire-spoken`/`advance-answered` gate. Removing D-588 and pricing `world.commit.a-private-room` competitively could let a hot pair jump `display -> om.flirt -> world.commit.a-private-room`, starving `om.leading-question`, `wife.flirt`, `om.proposition`, `wife.proposition`, `act.gaze*`, `act.hand-brush*`. | Surfaced as **Q12** below: require the pack's existing spoken-desire/crossing gate (`((courted or wife-desire-other) and desire-spoken) or crossed`) — or an explicit `advance-answered: accept` — on `world.commit.a-private-room` and willing `brief.slip-away*`, while keeping `cover.pair.take` and `brief.slip-away.talk` open earlier as genuine warm-up spaces! |
| **P3** | **Pre-scene inline `scene-continuity` stand-down** `[code: StoryletSelector.cs:1806-1835]` | In `Phase.None`, whenever any ladder act is eligible, `scene-continuity` excludes everything except `IsSexAct`, `IsSceneInterruption`, `IsApproach`, `IsEncounterRelocation`, and S1 husband moves. Because `cover.pair.take` does NOT carry `content:relocation`, removing D-588's forced cover starter would let `scene-continuity` silently **exclude** `cover.pair.take`, `cover.pair.leave`, and `brief.slip-away.talk`! | Add `content:route` to the `scene-continuity` keep-set in Slice 3 (plus explicit regression test). |
| **P4** | **`EncounterPhase.Deferred` / `Rebuffed` (`ServesInApproachOver`)** `[code: EncounterPhase.cs:225]` | `ServesInApproachOver` blocks `content:relocation` (`brief.slip-away*`, `world.commit.a-private-room`), NOT `content:route` — so `cover.pair.take` **currently leaks through** `Deferred` and `Rebuffed` after a deferred/refused proposition! | Block `content:route` in `ServesInApproachOver` so a deferred or refused approach cleanly holds off all three routes until the appointment minute or rebuff hold clears. |
| **P5** | **`om.touch` & `act.gaze*`/`act.hand-brush*` under standalone cover / talk slip** `[content; code: StoryletSelector.cs:3290]` | (a) `om.touch` requires `cover` + `advance-started` + spoken-desire/crossed and writes `1f` or `advance-refused`; (b) `act.gaze*`/`act.hand-brush*` contracts explicitly say *"the encounter is not open"*, yet `IsEntryAct` currently treats them as open-encounter actions! | Under Q1-A (standalone `cover.pair.take` and `brief.slip-away.talk` do NOT open `scene-open`), `act.gaze*`/`act.hand-brush*` run inside cover/talk with ZERO contract contradiction and actually warm up reserved wives, and `om.touch` naturally fires under cover once spoken desire exists and opens the Facade encounter on `lands` (or steps back on `falls-flat`)! Audit `IsEntryAct` in Slice 3 so open encounters don't feed "encounter is not open" flirts. |
| **P6** | **Post-crossed `CrossingUtility`, `wife.meet-me`, & `MayPreferAct`** `[code: CrossingUtility.cs, StoryletSelector.cs:494,8841]` | (a) `wife.meet-me` already authors post-crossed *"Meet me — the whisper and the place"* (`secret-meeting`), overlapping with `world.commit.a-private-room`'s *"Meet me in {place} in 5 minutes"*; (b) `brief.slip-away.talk` post-crossed weight was unspecified; (c) live `watch` thread exemption verified safe (`IsPairLeadUpBeat` already covers any 2-role wife/other beat!). | `world.commit.a-private-room` fulfills an open `secret-meeting` (from `wife.meet-me` or a matured `defer` appointment) without colliding with it; `brief.slip-away.talk` joins `CourtshipIds` (`0.35×` fade after `crossed`, optional per Q12); D-560 scene-scoped `MayPreferAct` stays untouched (resets on close, smoothly lets accepted acts open an encounter once under cover or in talk room). |

### Q12 *(new from pre-encounter audit)* — Pre-encounter prerequisite before `world.commit.a-private-room` & willing `brief.slip-away*`
- **Option Q12-A (Spoken-desire / crossed gate — recommended):** Require `(((courted or wife-desire-other) and
  desire-spoken) or crossed)` (the exact D-554 vocabulary `om.proposition`, `wife.proposition`, `om.touch`, and every
  ladder act already use!) PLUS `RouteReadiness` + D-598/D-516 (no unpaid display debt) on `world.commit.a-private-room`
  and willing `brief.slip-away*`. **Effect:** Display + flirts + leading-questions (and optionally `cover.pair.take` or
  `brief.slip-away.talk`!) ALWAYS get room to establish mutual desire before a private-room commitment can fire; once
  mutual desire is spoken, EITHER a formal proposition (`om.proposition`/`wife.proposition` -> `accept` -> `plan:needed`
  -> private room) OR a direct passionate `"Meet me in {place} in 5 minutes"` (`world.commit.a-private-room`) can lead
  into the encounter! And if `om.proposition`/`wife.proposition` returns `defer` or `refuse`, `Deferred`/`Rebuffed`
  cleanly blocks all routes.
- **Option Q12-B (Strict formal-acceptance gate):** Require an accepted formal proposition (`advance-answered: accept`)
  or `crossed` before `world.commit.a-private-room` (making `world.commit.a-private-room` strictly follow formal
  offer/acceptance on a first encounter). **Con:** an uninhibited wife cannot spontaneously say "Meet me in the bunkie"
  straight after flirting and speaking desire without first running a separate proposition beat.
- **Option Q12-C (Readiness-only gate, no spoken-desire requirement):** Rely only on D-598 (any single Engine flirt) +
  `RouteReadiness` (+ D-612 beat floor if kept). **Con:** risks starving `om.leading-question`, `wife.flirt`, and
  `om.proposition`/`wife.proposition` for high-arousal wives.
- **Recommendation: Option Q12-A** (plus fade `brief.slip-away.talk` in `CrossingUtility.CourtshipIds` after `crossed`,
  and wait for unpaid D-516 display debt on `brief.slip-away.talk` so it never cuts off the other man's answer to her
  display).

---

## 17. End-to-End Scope & Honesty Audit — Patch vs. Full Encounter Engine (2027-01-01)

In response to the operator's end-to-end readiness question (pre-encounter, public covered, private, planning,
budgeting/urgency, all character presets & multiple other men, willingness, and all four husband-knowledge states),
every dimension was checked against the live codebase `[code; content; docs]`.

### 17.1 Verdict: Architectural Foundation Slice, Not a Hacky Patch — and Not the Entire Engine Alone

- **Not a patch:** Slices S0–S4 + S6 replace the broken frame-bound route/opener conflation (`D-588`/`D-590`/`D-590f`/
  `D-591`/`ProducerForFrame`) with a clean separation between positioning (`cover`, `brief.slip-away.talk`), explicit
  willingness-gated encounter commitment (`world.commit.a-private-room`, willing `brief.slip-away*`), and designed
  non-finish wear-down endings (D-559/D-625).
- **Not the entire end-to-end encounter engine by itself:** Most other encounter subsystems already exist in the engine,
  but **four concrete end-to-end gaps lie adjacent to D-628** (and four separate open backlog items remain outside
  D-628).

### 17.2 End-to-End Coverage Matrix

| Dimension | Already exists in engine `[code; content]` | Fixed by Core D-628 (S0–S4 + S6) | Remaining gap outside Core D-628 |
|---|---|---|---|
| **Pre-encounter warm-up, display, flirt, offer, acceptance** | `DisplayResponseState` (D-508/D-516), `om.*`/`wife.*`/`act.gaze*`/`act.hand-brush*`, `AdvanceResponse` (`accept`/`compromise`/`defer`/`refuse`), `SecretMeeting`/`Rebuff`, `CrossingUtility` (D-555/D-560) | **Yes** — removes D-588 warm-up crushing; fixes `scene-continuity` (`content:route`), `ServesInApproachOver` (`Deferred`/`Rebuffed` cover leak), `plan:needed` (`world.commit.a-private-room` enabled, talk excluded), and Q12 spoken-desire prerequisite | **D-446 spontaneous band-1 act `compromise`/`defer` counter-beat** remains open (formal propositions already render all 4 verdicts; spontaneous band-1 acts filter out non-accepts) |
| **Public covered vs. Private encounters** | `EncounterPolicy` (10 rows), `RoomGraph` + D-601 `CoverZone` pinning, D-534/D-537 exposure gates, D-568 `FacadeVoice`, `AffairPlacement` (`covered`/`private-if-needed`/`private-room`) | **Yes** — independent start/end for all 3 routes, `cover -> private`/`slip` chaining, repairs dead D-535 (`scene-open <= scene-close`), fixes D-540 standalone cover release, preserves D-601 `zoneId` | None within route/cover layer (live acceptance owed on D-601/D-621/D-629/D-630) |
| **Budgeting & urgency (brief urgent release vs. lingering)** | `EncounterFrameResolver` maps `Brief -> Urgent` (`actBudget 2`, `AgentPolicy.TargetBand` `6.5+3*heat`, D-416 `QuickUrgencyStyle`), `Some -> Ordinary` (`actBudget 3–4`), `Long -> Lingering` (`actBudget 5–6`, `TargetBand` `1.5+4.5*heat`) | **Yes** — non-finish/wear-down exit (D-559) stops budgets from deadlocking or looping indefinitely when no finish is permitted; `world.commit.a-private-room` opens `Long`/`Lingering` private room when room opportunity is `Long` | **Addon A:** `EncounterOrigin.Planned` vs `Spontaneous` is derived (`EncounterPolicyContext.Origin`) but **ALL 10 `EncounterPolicy` rows match both identically** — `Planned` currently changes neither budget nor urgency! **Addon D (Slice 5):** `give-the-room` (`opportunity-change {to: long}`) does not re-resolve `Brief -> Long` |
| **Encounter planning (planned time & place)** | `wife.meet-me` & `defer` write `secret-meeting {place, atMinute}`; `EncounterPhase.Deferred` holds until `atMinute`; `CameraPlacement` reads `secret-meeting` | **Partial** — `world.commit.a-private-room` can follow a matured meeting as an ordinary candidate | **Addon A:** Zero files in `World/` (`LocationMap`/`AffairPlacement`) read `secret-meeting.place`, and nothing reserves/fulfills a matured `atMinute` meeting at its planned room! |
| **Character presets (47 total: 8 wife, 9 OM, 12 husband, 8 sexself, 6 marriage, 4 bg)** | Genesis presets, D-446/D-513 target willingness formula, D-613 6-family husband alignment, D-621 husband witness/motives/S1–S4 seams | **Yes for structural stalls** — `wife.reserved`/`devoted` + `om.awkward` stop hitting `DRAMA-SEL-002` and get talk/standalone-cover/wear-down; `wife.uninhibited` + `om.experienced` get standalone private room + grounded private thoughts | Quantitative cross-preset divergence proof (`CHARACTER-DRIVEN-OUTCOMES-PLAN.md` Phases C–G) remains unrun until after implementation; **D-623 / D-624** (M3B stall, M2A trail verification) are separate open items |
| **Multiple other men (`other2`)** | `AdvanceMatrix` per-pair consent, `DisplayResponseState.ReadAll`, `EncounterPolicy` `Multiple` (`actBudget 3/4/6`, `AllActiveMenMustFinish`), `om.ask-to-join`, `route:not-the-open-pair`, `PostEncounterState.OtherMenAway` | **Partial** — `RouteReadiness` & `EvaluateScene` bind concrete partner | **Addon C:** `ApplyPlanNeededReservation` (`StoryletSelector.cs:5684` uses `OtherIdOf`), `DramaStepPlanner.SceneSituationFacts` (`:204` uses `FirstOrDefault`), and `IsPairLeadUpBeat` (`StoryletSelector.cs:8846` checks `DramaRoles.Other` only) still collapse to the first other man! |
| **Willingness (per-act, no blanket consent)** | `AdvanceResponse`/`AdvanceMatrix` per-band raw willingness, hard limits (`FinishMoveSelector.Permitted`), `ExposurePolicy` | **Yes** — routes gated by live `RouteReadiness`, private-room wife thoughts reflect live admitted families, per-act consent untouched | None (D-446 spontaneous band-1 counter-beat noted above) |
| **All 4 knowledge states (`Unaware`, `Secret`, `Mutual`, `Open`)** | `SituationKnowledge.cs` derives all 4 (`Unaware`, `Secret` = `knows-she-does-not`/`hides-knows`, `Mutual` = `mutual-pretense`, `Open` = `accepted`/`encouragement-known`); `ContractBuilder`, `ActFrames`, `EncounterIntentBuilder`, `wife.performs-for-him`, `policy.public.covered.husband-joins`, `D-592` grounding, `D-621` witness all exist | **Preserved** — D-628 keeps `witness:public-surface`, D-592 grounding, D-603/D-630 boundaries, and Q10 watcher non-finish return | **Addon B:** The ONLY writer of `mutual-pretense` ("she knows he knows, tacit") — `wife.catches-him.md` — requires an open scene (`scene-open > scene-close`) and `hidden(husband)`, yet carries only `["agenda:watchful"]`, so **`ApplyLadderOwnsTheOpenAct` excludes it whenever any ladder act is eligible**! Also **D-604** (public-prose / verifier knowledge leak) is a separate open item, and full `Mutual`/`Open` post-encounter variants are explicitly deferred under D-466 |

### 17.3 Optional End-to-End Addon Slices (Operator Scope Choice)

When ruling on **Q1–Q12**, the operator can approve **Core D-628 (Slices S0–S4 + S6)** alone, or bundle any of these
four bounded addons into the same plan:
- **Addon A (Planned Time/Place & Origin Urgency):** Teach `LocationMap`/`AffairPlacement` to honor an active
  `secret-meeting.place`, trigger/boost `world.commit.a-private-room` when `secret-meeting.atMinute` matures, and split
  `Planned` vs `Spontaneous` urgency/budget where desired in `EncounterPolicy` / `EncounterFrameResolver`.
- **Addon B (Un-starve `KnowledgeState.Mutual`):** Preserve `wife.catches-him` (or `content:mutual-pretense` /
  `agenda:watchful` wife catch) in `ApplyLadderOwnsTheOpenAct` so *"she knows he knows, tacit"* can actually land in
  live encounters.
- **Addon C (Full `other2` Route & Lead-Up Parity):** Replace the three remaining first-other-man shortcuts
  (`ApplyPlanNeededReservation`, `SceneSituationFacts`, `IsPairLeadUpBeat`) with concrete-binding evaluation.
- **Addon D (Slice 5 — D-625 `give-the-room` Opportunity Payoff):** Re-resolve `EncounterTime` (`Brief -> Long`,
  `actBudget 2 -> 3`) when `opportunity-change {to: long, why: husband-left}` commits.

---

## 18. Implementation Progress Ledger (Updated 2027-01-01)

| Phase / Slice | Status | Evidence & Notes |
|---|---|---|
| **Slice 0** — Operator Rulings Q1–Q12 + `D-589 -> D-590` Doc/Comment Fixes | **DONE** | Logged in `DECISIONS.md` (`D-628 RULINGS ACCEPTED (Q1–Q12)` + `D-628b`); handoff created at `D-628-IMPLEMENTATION-HANDOFF.md`. |
| **Slice 1** — `RouteSettings`, `FactType/private-room-committed`, `RouteReadiness`, Schema/Editor/Fixtures | **DONE & VERIFIED** | Gate 1 `253/254` (19-hit fallback baseline only), Schema/Catalog/Editor `214/214`, Gate 2 `166/166` (`§4.1B` in handoff). |
| **Slices 2 & 3** — Independent `cover.pair.take`/`leave`, `brief.slip-away.talk`, Willing `world.commit.a-private-room` + Admitted-Act Wife Private Directives, Cover Chaining/Release, P1/P3/P4 Alignment, 3-Family Damping & Watcher Trail Freshness | **DONE & VERIFIED** | All `S23-G1`..`S23-G10` remediated directly + 5 additional bugs caught by `D628RouteIndependenceTests` (`7/7` green); `dotnet build` **0 errors**, Gate 2 **601/606** (**0** D-628 regressions, exact 19-hit fallback baseline), Gate 3 **216/216** (`§4.3B` in handoff). |
| **Slice 4** — Designed Non-Finish & 0-Act Encounter Endings (`encounter.end.without-finish`, `encounter.end.step-back`) + Q10 Watcher Non-Finish Return | **DONE & VERIFIED** | Independent audit caught & fixed `S4-G1`..`S4-G8` (`§4.4A` in handoff); Slice 4 + Pack/Catalog Gate **173/173**, Combined Slices 1–4 Gate 2 **690/695** (**0** D-628 regressions, exact 19-hit fallback baseline), Gate 3 **216/216**. |
| **Slice 6** — `pack.json` Manifest + `drama-seed --check` + 5 Consumer Test Unions + Lockstep Design Docs | **DONE & VERIFIED** | `content/drama/pack.json` bumped to `drama-core@2.0.54` (`988` entries, hash `9f0ec3aacfaa8b37e49130a05ba67b062f71bf01dce092bfeecbfec4315df3c4`), read-only `drama-seed --check` passes, all 5 consumer unions verified (`112/112`, `72/72`, `133/134`, `351/354`, `259/260`; documented HEAD baselines + exact 19-entry fallback ratchet only), and all subsystem design docs updated in lockstep. |
| **Pass 2** — Non-Sequential Multi-Other-Man Encounter Alternation | **DONE & VERIFIED** | Audited & remediated `P2-G1`..`P2-G5` (`D-628-IMPLEMENTATION-HANDOFF.md` §5.1): per-other-man `DeferredOtherIds`/`RebuffedOtherIds` across `StoryletSelector` + `AgentDirector` + `EncounterPhasePolicy`, composed/noticed back-to-back allowance for uninvolved men while keeping `OtherMenAway` away (D-478), concrete `otherId` in `SceneSituationFacts` & `IsPairLeadUpBeat`, Pass 2 + Multi-Man + D-628 Gate **165/165**, Gate 3 **216/216**, exact 19-hit fallback baseline. |