# D-553 — a Covert watcher near-discovery closes the pair's encounter; the pair do not know, and the page continues

**Status:** FIXED at source + targeted tests (2026-12-24); **rebuild + a new operator session is the acceptance**. Backlog
**D-553**. The defect is the **scene-close/interruption rule**, not the existence of the Covert watcher fact and not the
watcher's camera. D-549's Public+Covered opening at step 5 passes; D-549 acceptance remains pending the D-553 fix's
new-session acceptance. D-552 is a **future feature request, notes only, not implemented** — it is not this defect.
D-546 (watcher/camera special) stays parked and is not judged.

**Operator conclusions (verbatim).**
- "Ken’s covert POV — his belief that he had been seen - This is fine fact Maybe she did, 'A covert near-discovery must be a risk/knowledge fact for the watcher, not a scene-close' CORRECT"
- "Ok that is the bug then, you understand that correct... WHY WOULD a interuption - Becky and Dean DO NOT KNOW THEY WERE INTERUPTED, now they continuity is broken, hey were having sex, next second they still are but they dont know they are?"
- Earlier: "interuptions are fine and something wanted in the system except this did not properly end the encounter wiith a interuption (i dont care what was recorded as fact it is not what was read on page)."
- Earlier: "the husband plantin a camera is allowed, the sequence of this session is broken badly, are you paying attention to the beats, they are supposed to flow one to next you know this correct?"

**Session.** `27b5ca1e-316c-4b06-bf90-2138ffbe56a3`; scenario `a3f6e87d-a6b0-4161-9888-efec7db35039`;
**Running**; **head 21** at this read; active pack `drama-core@2.0.2`; created 2026-12-25T02:05:11Z. `[journal: session meta]`

## The actual mechanism

1. **The page at step 9 has no interruption.** `act.penetrative.missionary.hesitant` shows the same act continuing:
   "Wait — Dean"; her eyes go past him to the bamboo/lit house; "Go on, do it, don't stop — I just needed a second,
   that's all. I just needed a second to know I was doing it." The act resumes. `[journal: step 9 scene]`
2. **The husband's covert POV has a belief, not a pair interruption.** Ken's covert position (the watcher in the
   bamboo) says: "her eyes go over his shoulder and stop at the stalks. **One heartbeat I am certain of it**... Then her
   head drops back, her legs lock, and the water starts again." This is Ken's risk/knowledge fact; the operator says it
   is fine and she may have seen him. `[journal: step 9 watcher covert]`
3. **The extraction commits that as a `near-discovery`.** The step-9 extraction (`qwen4`) wrote:
   `near-discovery {a: husband, b: wife, how: saw, what: "Becky's eyes went over his shoulder and stopped at the stalks..."}`,
   `channel: Covert`, confidence 0.85, with the evidence span from Ken's covert. The fact is a valid watcher
   risk/knowledge fact. `[journal: step 9 extraction; step 9 DramaFacts]`
4. **`SceneBoundary` closes the pair encounter on it.** For an open pair scene, `PolicyCloseReason` closes when a
   `near-discovery` names a participant and `NearDiscoverySeenAny` returns true. `NearDiscoverySeenAny` checks only
   that the fact names a participant and that `args.how == "saw"`; it does **not** check that the pair experienced an
   interruption or that the sight is confirmed in the public page. The fact names the wife and has `how: saw`, so the
   boundary returns `InterruptionReason` and the commit writes `scene-close enc:5:1 reason: interruption`.
   `[code: SceneBoundary.PolicyCloseReason / NearDiscoverySeenAny]`
5. **Step 10 inherits the closed state.** Step 10's plan has `encounter {number:1, isOpen:false, epoch:1}`. Every act in
   step 10's eligibility report fails `scene-gap`; `display.upskirt.daring` is eligible and is selected (wife 0.98128 vs
   other act.gaze 0.85 vs husband watchful 0.80). `[journal: step 10 plan/eligibility/agentDirection]`
6. **The page does not break.** Step 10 continues the act and gives the woman's offer; Ken's camera visit is step 11;
   step 12 is the flirt; steps 13-16 are the same encounter's pounding/manual/finish; step 16 is the finish; 17-21 are
   resolve/return/post. The engine opens **new `enc:13:2`** at step 13 because the first encounter was closed at step 9.
   The pages 8-16 are one encounter. `[journal: 27b5ca1e steps 10-16 pages/facts; step 13 plan]`

**Why it is wrong:** Becky and Dean do not know they were interrupted. There is no interruption to the pair on the
page; the only event is Ken's covert certainty. The engine's state says the pair's encounter ended; their page/action
continues. The pair's continuity is broken by an event they do not perceive. A Covert watcher near-discovery must stay
a risk/knowledge fact for the watcher; it must not be a `scene-close` for the pair.

## Fix implemented (2026-12-24)

**Root cause [code; journal].** `SceneBoundary.NearDiscoverySeenAny` (policy pair/group path via `PolicyCloseReason`)
and `SceneBoundary.NearDiscoverySeen` (non-policy pair path) tested only the fact type, the participant names and
`how == "saw"`; they never checked the fact's channel. `[journal: session 27b5ca1e step 9 DramaFacts]` the facts row
confirms the near-discovery is `Provenance: Prose`, `Channel: Covert`, `how: saw` — Ken's covert risk/knowledge, not a
shared-page event — yet the boundary closed the pair scene as an interruption.

**Fix [code].** A near-discovery can end a scene only when it is stated on the shared page: both helpers now require
`FactChannels.Public` (the new `SceneBoundary.SharedPage` gate) before names/`how: saw` can close. Covert and Private
watcher near-discoveries stay in `DramaFacts` as risk/knowledge and never close the pair/group encounter. Genuine
`discovered`, Public `near-discovery {how: 'saw'}`, clear-sightline room interruption, separation, satiety and declared
ends are unchanged; the watcher/camera path stays. No content or pack change.

**Tests [test].** `SceneBoundaryTests.ANearDiscovery_ClosesOnlyWhenItIsPublicAndRecordsThatTheyWereSeen` (Public saw
closes; Covert and Private saw do not close, and the fact stays), `SceneBoundaryTests.AGroupNearDiscovery_ClosesOnlyWhenTheSharedPageShowsTheSighting`
(non-policy group, Covert/Private/Public), `EncounterPolicyResolverTests.PolicyNearDiscovery_ClosesOnlyWhenTheSharedPageShowsTheSighting`
(pair and shared/group policy paths, Covert/Private/Public). Targeted `SceneBoundaryTests|EncounterPolicyResolverTests`:
**84 passed / 0 skipped / 0 failed**; build **0 errors**. No full suite/harness.

**Status / acceptance.** FIXED at source + targeted tests; the step-9 act continues, no `scene-close` from the Covert
watcher near-discovery, step 10's plan still has the open encounter, display/camera/flirt/acts stay in the one
encounter, step 16 finishes, no new `enc:13:2`, and D-549's opening still passes — proven only by a **new operator
session** on the republished build. D-549 selector pre-pick/plan-frame follow-up remains separate; D-546 parked;
D-552 notes-only; D-545 acceptance owed.

## What is not the defect

- **The interruption is allowed; the camera is allowed.** Do not suppress interruptions or the husband's camera/watcher
  behaviour. The fix is the close rule for a Covert watcher near-discovery, not the existence of the watcher or the
  interruption mechanic.
- **The Covert fact is fine.** It may be true that she glimpsed him. The fact stays as risk/knowledge; it must not
  close the pair's encounter.
- **D-552 is a future feature request, notes only and not implemented.** "First encounter too quick", "flirts less
  likely", "man in proposition/move to facade", and the `om.flirt` beat-12 expectation are D-552 notes, not the
  current implementation and not this defect. Do not use them to classify current beats.
- **D-549's Public+Covered opening at step 5 passes.** It is not the cause of the close. The D-549 selector
  pre-pick/plan-frame follow-up remains separate; D-549 acceptance is blocked by this chain split.
- **D-546 watcher/camera special stays parked.** The step-11 camera plant and step-18 watcher return are allowed and
  not judged here.

## Fix requirements (implemented 2026-12-24; acceptance owed)

1. **Keep the near-discovery fact.** A Covert watcher near-discovery remains in the facts/knowledge as the watcher's
   risk/uncertainty; it is not an error.
2. **Do not close the pair's encounter on it.** `SceneBoundary` must not treat a Covert watcher near-discovery as a
   pair-facing interruption. The pair must actually experience an interruption (page-visible/pair-facing event) for a
   scene close; a watcher's unconfirmed belief is not one. The close rule must distinguish the watcher risk fact from
   the pair's scene-ending interruption.
3. **Preserve real interruptions.** Genuine interruption closes remain enabled; the camera/watcher path stays; do not
   disable interruption mechanics globally.
4. **Keep the beat chain continuous.** The encounter stays open through steps 10-16 (display, camera, flirt, pounding,
   manual, finish); step 16 is its finish; 17-21 are resolve/return/compose/probe. No spurious `enc:13:2` while the
   page continues the same encounter.
5. **Acceptance.** A new session: step 9's act continues; no `scene-close` from the Covert watcher near-discovery; step
   10's plan still has the open encounter; display/camera/flirt/acts stay in the one encounter; step 16 finishes; no new
   `enc:13:2`; D-549 opening still passes. Targeted tests: a Covert watcher near-discovery does not close the pair
   encounter; a genuine pair-facing interruption still closes; the D-552 future feature is not tested as implemented.

**Code/evidence sites:** `SceneBoundary.PolicyCloseReason` (near-discovery branch), `SceneBoundary.NearDiscoverySeenAny`,
`SceneBoundary.NearDiscoverySeen`, `SceneBoundary.SharedPage`; step-9 extraction response and `near-discovery` fact
(Covert, how=saw); step-10 plan `encounter.isOpen=false` and `scene-gap` eligibility; pages 9-16; D-549 handoff;
D-546 parked (D-548); D-552 notes-only. **Fix implemented 2026-12-24; no content/pack change.**
