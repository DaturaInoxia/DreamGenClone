# Encounter acts — selection, order and cooldowns (gathered spec)

## D-628 approved regression correction - 2027-01-02

- [code] The eight `act.touch.clothed*` entries accept active scoped pair cover as an alternative to the old
  disclosure prerequisite; all ordinary eligibility and target-response rules remain. Released cover and refusal
  do not become accepted acts. Neutral `cover.pair.take` does not manufacture encounter or consent facts.
- [code] `DramaStepPlanner` supplies concrete active-route partners through
  `SceneBoundary.HasActiveIndependentRoutePosition`. `AgentDirector` intersects this with drawable eligible contact,
  removes only redundant ready-pair display/flirt and passive watchful proposals, and sets the existing
  `MayPreferActByOther` map for those concrete partners. This corrects the pre-advance act discount without a new
  formula, preset threshold or category-priority picker. Genuine interrupt/confrontation and concealed-watcher
  beats remain.   The shared `HusbandWitness.IsPassiveObservation` excludes actual facilitation/interruption/confrontation actions,
  even if also tagged watchful; commit cleanup uses the same classification. `AgentPolicy.Propose` and the sole
  `TurnScheduler.Next` still own selection; manager pin/real vetoes
  and uninvolved men retain their existing paths.
- [code] `StoryletSelector.ApplyNearCatchAdjacency` now also grounds `husband.hears-something` through
  `ActContinuity.Open` and `DiscoveryObservation.HasAudibleActPath`; missing/invalid required sound is explicit
  `DRAMA-CFG-002`, never guessed. Near-catch retains its own existing interest bonus.
  `WatcherTrailCue.Pending`, `HasPerceivedDepartureCue` and the trail content consume only concrete
  `overheard {a:wife,b:other,by:husband,kind:'encounter'}`. Active public pair cover excludes trailing through both
  reservation and ordinary selector paths. Observed private departures still qualify.
- Targeted consumer proof: D-628 handoff approved-repair gate **382/382**, including ready/ineligible/different-man
  scheduling, all eight contact variants, refusal/release, sound-path and both trail consumers. No full-suite,
  all-preset or live-night acceptance claim; pack on disk `drama-core@2.0.56`, not seeded/deployed.

**Gathered 2026-12-29.** This page collects the three questions about encounter acts into one place: **how an act is
chosen**, **what orders them**, and **what their cooldowns are**. It is a gather, not a design: every line is either
read in the implementation (`[code]`, with file:line) or read in the authored pack (`[content]`, with file), and the
contradictions between the two are listed in §7 rather than smoothed over.

**Independently re-read the same day** (a second gather over `StoryletSelector.cs`, `AgentPolicy.cs`, `AgentDirector.cs`,
`EngineSettings.cs` and the pack): every pass, reason string, multiplier and authored value above was re-verified
against the code; no drift found. This page is referenced from `AGENTS.md` ("Where the rest lives"), this folder's
`README.md`, the holistic page §5 document map, and `ENCOUNTER-ENGINE-REFERENCE.md` §7 — read it before changing any
selection pass.

**It is not the authority.** `DRAMA-ENGINE-INTENT.md` is the north star, `DECISIONS.md` is the operator's log, and
`ENCOUNTER-ENGINE-REFERENCE.md` is the change contract. Where this page and one of those disagree, that document wins
and this page is wrong.

File legend (all paths relative to the repository root):

| short | file |
|---|---|
| **SS** | `DreamGenClone.Domain\RolePlay\Drama\Director\StoryletSelector.cs` |
| **AP** | `DreamGenClone.Domain\RolePlay\Drama\Director\AgentPolicy.cs` |
| **AD** | `DreamGenClone.Domain\RolePlay\Drama\Director\AgentDirector.cs` |
| **AR** | `DreamGenClone.Domain\RolePlay\Drama\Director\ActRungs.cs` |
| **LP** | `DreamGenClone.Domain\RolePlay\Drama\Director\LadderPolicy.cs` |
| **ES** | `DreamGenClone.Domain\RolePlay\Drama\Catalog\Payloads\EngineSettings.cs` |
| **SC** | `DreamGenClone.Domain\RolePlay\Drama\Journal\StateCommitter.cs` |
| **DSO** | `DreamGenClone.Web\Application\RolePlay\Drama\Orchestration\DramaStepOrchestrator.cs` |
| **engine.md** | `content\drama\EngineSettings\engine.md` |

---

## 1. The act catalogue — the menu

`[content]` **166 act storylets**, all in `content\drama\Storylet\act.*.md`. They are the menu. There is no generated
ladder: the 32 `ladder.*` rungs were retired (D-156/D-089) and the converter that would emit them is dormant
(`DreamGenClone.SessionHarness\Convert\ConvertRunner.cs:275-280`; a retired copy survives only as
`DreamGenClone.Tests\Fixtures\retired-storylets\ladder.1a.md`).

**25 codes carry an act; 5 codes in the ordered list carry none.** `[code]` `ActRungs.Order` is 32 codes
(`AR:73-83`); `NoActCodes = ["1a","1b","4a","4b","4d"]` (`AR:93`) — 4a/4b/4d retired 2026-12-02 (D-160, the hands
content moved to 3a/3b/3c, 4c stays), 1a/1b reclassified 2026-12-18 (D-443 slice 2) as pre-encounter `content:flirt`
beats that write no `intimacy-step` code. A pack test proves the holes are intentional: every code in `Order` outside
`NoActCodes` must have an act (`DreamGenClone.Tests\RolePlay\Drama\Content\ActFamilyHygieneTests.cs:62-84`).

| code | band | acts (base + registers) | initiator | authored `intensityBand` | files |
|---|---|---|---|---|---|
| — | — | `act.gaze`, `act.hand-brush` (+ `.other`) — **write no code** | wife / other | 1-2 | 16 |
| 1c | 1 | `act.kiss`, `act.kiss.other` | wife / other | 1-2 | 8 |
| 1d | 1 | `act.neck` | other | 1-2 | 4 |
| 1e | 1 | `act.hold` | other | 1-3 | 4 |
| 1f | 1 | `act.touch.clothed`, `.other`, `act.group.shared-touch` | wife / other / wife | 1-3 (group row 1-2) | 9 |
| 1g | 1 | `act.grind.through-cloth`, `.other` | wife / other | 1-3 | 8 |
| 2a | 2 | `act.bare-skin` | other | 2-3 | 4 |
| 2b | 2 | `act.undress` | other | 2-3 | 4 |
| 2c | 2 | `act.show.him` (+ `display-answer` tag) | other | 2-3 | 4 |
| 2d | 2 | `act.breast` | other | 2-4 | 4 |
| 2e | 2 | `act.grind.bare`, `.other` | wife / other | 2-4 | 8 |
| 3a | 3 | `act.manual.him` | wife | 3-4 | 4 |
| 3b | 3 | `act.manual.her`, `act.group.shared-intimacy` | other / wife | 3-4 (group row 1-3) | 5 |
| 3c | 3 | `act.manual.mutual`, `.other` | wife / other | 3-4 | 8 |
| 4c | 4 | `act.grind.her`, `.other` | wife / other | 4-5 | 8 |
| 5a | 5 | `act.oral.her` | other | 5-5 | 4 |
| 5b | 5 | `act.oral.him` | wife | 5-5 | 4 |
| 6a | 6 | `act.oral.mutual`, `.other` | wife / other | 5-5 | 8 |
| 6b | 6 | `act.penetrative.missionary` | other | 5-5 | 4 |
| 7a | 7 | `act.penetrative.behind` **and** `act.penetrative.bent-over` | other | 5-5 | 8 |
| 7b | 7 | `act.penetrative.standing` | other | 5-5 | 4 |
| 8a | 8 | `act.penetrative.legs-up` | other | 5-5 | 4 |
| 8b | 8 | `act.penetrative.prone` | other | 5-5 | 4 |
| 8c | 8 | `act.penetrative.wall` | other | 5-5 | 4 |
| 8d | 8 | `act.penetrative.ride`, `.ride.other` | wife / other | 5-5 | 8 |
| 8e | 8 | `act.penetrative.spoon` | other | 5-5 | 4 |
| 8f | 8 | `act.penetrative.lap`, `.lap.other` | wife / other | 5-5 | 8 |
| 8g | 8 | `act.penetrative.pounding` | other | 5-5 | 4 |

Registers are tone variants of one act, never a progression: base, `.hesitant`, `.hungry`, `.performative`
(`[content]`; the `.hesitant` progression guard is §5.4 pass 8).

**`7a` carries two distinct position families** — `act.penetrative.behind.*` and `act.penetrative.bent-over.*`, both
other-initiated, both code `7a` `[content]`. The code no longer identifies the position, so every code-keyed reader
(`ActContinuity`, `ActStaging`, `RoomGraph`, `FinishMoveSelector.CodesOfFamily`) cannot tell them apart.

**Act families** `[code: FinishMoveSelector.cs:396-431]`: grinding `1g/2e/4c`, manual `3a/3b/3c`, oral `5a/5b/6a`,
penetrative `6b/7a/7b/8a…8g`. `1a-1f` and `2a-2d` belong to **no** family by design. `FinishFamilyOf` returns empty for
`1g` only, and `CodesOfFamily("grinding") = [2e, 4c]` — the clothed grind is not a finishing act (D-462-era fix).

---

## 2. Order — what orders acts today

**Nothing orders the act menu.** `[code]` D-462 (2026-12-18, operator: *"the engine is still stuck on this act ladder
concept, i want to just remove the whole thing now"*) removed the ladder as the selection/advancement model.
`DRAMA-ENGINE-INTENT.md:244-247` states the ruling: the acts are a menu, not a rung sequence; no act is ordered,
anti-repeated, suppressed as a same-rung sibling, or preferred for a higher code.

`LadderPolicy` survives as **55 lines with one active path** `[code: LP:25-39]`:

```
Deny(candidateCode, recordedCodes, sceneFinished, isFinish)
  -> discards candidateCode and isFinish
  -> returns "ladder:closed-by-finish" when a terminal finish landed in the scene, else null
```

The 5-argument overload (`LP:45-54`) also delegates and never consults `implementedCodes`. Production callers are
exactly two, both the bool overload: `SS:8849` (the `AllActiveMenMustFinish` frame path) and `SS:8861` (the default
path), each computing `sceneFinished` from a his-not-in-act `finish` fact in the current scene (`SS:8852-8859`).

**The three dead refusal codes.** `[code]` A repo-wide grep finds **no code or test** that produces or asserts
`ladder:down`, `ladder:repeat` or `ladder:at-top`. They survive only in comments (`ActRegisterConverter.cs:41`,
`S4FailedActConsistencyTests.cs:111`, `EscalationIsNeverExcludedTests.cs:451-452`, `SceneBoundary.cs:1161`), in stale
docs (§7), and in history. `LadderPolicyTests.cs:16-35` asserts the opposite: repeat, lower band, after-the-old-top,
top repeat, the step-6 hold, a jump and a non-act all now return `null`.

**What still carries order-like weight** (all soft, none a gate):

| mechanism | what it does | where |
|---|---|---|
| open-act ownership | while an act is open and a ladder act is eligible, every non-ladder candidate is excluded | `SS.ApplyLadderOwnsTheOpenAct` `SS:2117`, called `SS:1703` |
| finish reservation | when `FinishPending`, the reserved finish keeps the beat | `SS.ApplyFinishReservation` `SS:6021`, called `SS:1705` |
| finishable-last-act | on the last allowed act beat a non-finishable warm-up is withheld **only if** a finishable act is eligible | `SS.ApplyFinishableLastAct` `SS:4485`, called `SS:1751` |
| alternation | no more than `AlternationRun = 3` consecutive beats of one act kind | `SS:1363`, `SS.ApplyAlternation` `SS:2969` |
| recent repeat | storylets chosen in the last `RecentRepeatWindow = 6` beats are excluded while an alternative exists | `SS:1406`, `SS.ApplyRecentRepeatExclusion` `SS:2833` |
| rolling act-family variety | the family played in the last `recentActFamilyWindow = 8` beats is penalised | `AP:620-655`, `engine.md:272-274` |
| register progression | `.hesitant` never follows normal/hungry and never fires above `hesitantMaxWifeArousal = 70` | `SS.ApplyRegisterProgression` `SS:2380`, `engine.md:278` |
| between-scene gap | the escalation family is ineligible for exactly the beat after a scene closes | `SS:8195-8198`, failure `scene-gap` |

**The top rung no longer ends the ladder.** `[code]` D-462 removed the top-rung finish promotion:
`DSO:4900-4907` sets `FinishPending` from the budget alone. `ActRungs.IsTop`/`TopCode` (`AR:118-122`) still exist and
are still read by the budget/finish plumbing, but they are no longer an ending condition.

**Ceiling.** `[code]` `ActRungs.CeilingOf` returns the code's leading digit, `null` for a `finish`-tagged payload
(`AR:153-172`). `[code]` The `IntensityRung` catalog is 1..5 (`content\drama\IntensityRung\rung.1..5.md`), so the
clamp is a silent no-op for every act in bands 6-8 (`DSO:1301-1306` looks the ceiling up, gets `null`, leaves the
intensity untouched). Moot in practice — those acts author band 5-5 — but the code path is dead and its comment claims
otherwise.

---

## 3. The budget — how many acts an encounter gets

**Live source: the `EncounterPolicy` catalog, 10 authored rows** (`content\drama\EncounterPolicy\*.md`), resolved by
`EncounterPolicyResolver` from the participant-aware encounter axes. `[code: ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md:5-8]`
states it outright: production opening frames use `EncounterPolicyResolver`, not `ActBudgetPolicyTable`. Kind is derived
at `EncounterFrameResolver.cs:25-26` (Private if the setting is Private; else Facade if exposure is Covered; else Open).

| kind | row (priority) | actBudget | finishAllowed | finishPolicy | locationPolicy | privacyFloor |
|---|---|---|---|---|---|---|
| Private | `policy.private.brief.one` (100) | 2 | true | SingleFinishEnds | RouteIfNeeded | 50 |
| Private | `policy.private.brief.shared` (110) | 3 | true | AllActiveMenMustFinish | RouteIfNeeded | 50 |
| Private | `policy.private.some.one` (100) | 3 | true | SingleFinishEnds | RouteIfNeeded | 67 |
| Private | `policy.private.some.shared` (110) | 4 | true | AllActiveMenMustFinish | RouteIfNeeded | 67 |
| Private | `policy.private.long.one` (100) | 5 | true | SingleFinishEnds | **RouteRequired** | 67 |
| Private | `policy.private.long.shared` (110) | 6 | true | AllActiveMenMustFinish | **RouteRequired** | 67 |
| Facade | `policy.public.covered.brief` (100) | 2 | true | AllActiveMenMustFinish | RouteIfNeeded | 0 |
| Facade | `policy.public.covered.extended` (100, Some/Long) | 3 | true | AllActiveMenMustFinish | RouteIfNeeded | 0 |
| Facade | `policy.public.covered.husband-joins` (105) | 2 | true | AllActiveMenMustFinish | RouteIfNeeded | 0 |
| Open | `policy.public.exposed.exhibition` (100) | 2 | true | AllActiveMenMustFinish | **CurrentOnly** | 0 |

All ten carry `allowPartialDepartureContinuation: true`. The ceiling is `EngineSettings.encounter.maxActBudget = 8`
(`engine.md`), enforced at `EncounterPolicyResolver.cs:14-20`; the largest authored cell is 6.

**The frame is frozen once, by the opening beat.** `[code]` `EncounterFrameResolver.Resolve` produces one frame with
exactly one `actBudget` and one `finishAllowed`; `EncounterPolicyContext.cs:69,136` is the only production caller.
`DSO:4878-4908` and `DramaStepPlanner.cs:170-181` then read `frame.ActBudget` / `frame.FinishAllowed` /
`frame.StartRungMode` off the frozen `encounter-frame` fact and throw `DRAMA-CFG-003` when the frame is missing
(`DSO:4869-4876`) — **no default, no fallback**.

**`FinishPending` is promotion, not eligibility** `[code: DSO:4902-4907]`:

```
FinishPending = frame.FinishAllowed
  && frame.ActBudget > 0
  && EncounterBudgetAccountant.IsExhausted(frame.ActBudget, actsLanded)
  && (no terminal his-finish in the scene, or — for a shared encounter — an unfinished active man)
```

**What counts as an act landed** `[code: DSO:3193-3256]`: distinct `StepIndex` values carrying an `intimacy-step` fact
for the scene, filtered by the kind recorded on that step's plan. World frames, watcher-only beats and multiple rung
facts on one step do not spend extra units.

**Two dormant layers still in the tree.** `[content]`

- `content\drama\ActBudgetPolicy\` (8 cells) + `ActBudgetPolicyPacket\` (4 packets) — the D-379B layer. Loaded, pinned
  and *required* (`DramaStepCatalog.cs:437-461` throws when a kind has no packet), but no production code reads them
  for a budget: the only caller of the `ActBudgetPolicyTable` overload of `EncounterFrameResolver.Resolve` is
  `DramaStepPlanner.ResolveOpeningFrame` (`:106-119`), which has **zero callers**. Their numbers: Brief 2/2/2 (urgent/
  ordinary/lingering), Facade 2, Open **0 / finishAllowed false**, Private 3/3/3.
- `content\drama\ActSituation\` (4 rows) — the legacy per-kind table, read for the **live kind** only
  (`ActSituationDerivation.Resolve`; `DramaStepPlanner.cs:166`). Its `actBudget`/`finishAllowed` are consulted only as
  `SceneBrief`'s fallback when `EncounterActBudget` is null (`SceneBrief.cs:284-298`). Brief 2/true/0, Facade 2/true/0,
  Open **0/false**/0, Private 3/true/67.

**`startRungMode` is dead metadata.** `[code]` The dormant cells author Any/State/Low/High, but the live resolver
hard-codes `StartRungMode.Any` (`EncounterFrameResolver.cs:36`) and D-462 removed start-rung ranking from selection
entirely (`SS:1665-1667`; `DECISIONS.md:3972`). No `ApplyStartRungPreference` method exists in the file.

---

## 4. How an act is chosen

### 4.1 The shape of the choice

Three layers, in this order: **eligibility** (gates, per candidate) → **salience** (a weight per candidate) → **the
manager's pick** (the law). `[code]` `DRAMA-ENGINE-INTENT.md:271-276`: the director chooses from the situation's
candidates and the chosen beat is committed; no lower layer may refuse or zero a picked beat. Those layers shape an
ordinary draw among undecided beats; they are weights and notes, never gates on the pick. The only hard no is the
genuine boundary/limit/consent.

### 4.2 Eligibility — the gate family

`[code]` Every catalog entry is evaluated by `EvaluateForEntry` (`SS:1597-1600`, def `SS:6768`) → `Evaluate`
(`SS:7108`). Multi-man casts are evaluated per initiator/partner (`SS:6797-7039`). The gates, in evaluation order:

1. **Ladder gate** (`SS:7146-7150`, def `SS:8788-8862`) — any beat tagged `ladder`, tagged `finish`, or writing
   `intimacy-step`. Scene open: denied when the scene already carries a terminal his-finish (`LadderPolicy.Deny`), or
   under `AllActiveMenMustFinish` when every participating man has finished. No scene open → `OpeningGate`.
2. **`OpeningGate`** (`SS:8633-8730`) — pair together and (phase None or a physical-contact beat) →
   `AcceptedAdvanceGate.Fail`; post-finish refractory → `ladder:aftermath (<n> beat(s) since his finish, refractory <w>)`.
3. **Finish follows the act** (`SS:7157-7168`) — a finish whose code list does not end the open act →
   `finish:not-the-open-act (open act <code>)`.
4. **Finish renderer permitted move** (`SS:7289-7342`) → `finish:no-permitted-move`.
5. **Intention** (`SS:7200-7204`) → `intention`.
6. **Binding** (`SS:7213-7240`, def `SS:7660-7811`) → `binding` / `role:<name>`.
7. **Display debt** (`SS:7344-7347`) — `AdvanceMatrix.DisplayDebtFailure`.
8. **Advance matrix** (`SS:7349-7378`) — act-kind beats run `AdvanceMatrix.ActFailures`; a Join needs an open encounter.
9. **Preconditions CEL** (`SS:7400-7430`) — **this is where willingness / arousal / limits / place are checked.**
   Example, `act.bare-skin` (`content\drama\Storylet\act.bare-skin.md:18`): `present(wife) and present(other) and
   together(wife, other) and agent(wife).affect.arousal >= min(40 * (0.5 + ((boundaryFirmness/100 +
   conscience/100)/2)), 92) and <scene-open count clause> and (exists(fact('cover'…)) or location(wife).privacy >= 50
   or visible_alone(wife, other)) and ((courted or wife-desire-other) and desire-spoken) or crossed`.
10. **Boundaries** (`SS:7970-7997`) → `boundary:<ruleId>`.
11. **Hard limits** (`SS:8432-8449`) → `hard-limit:<tag>`.
12. **Cooldowns** (`SS:8451-8489`) → `cooldown:<key>` (§6).
13. **Scene** (`SS:8155-8199`) → `phase:not-the-encounter`, `route:not-the-open-pair`, `scene-gap`.
14. **Arena** (`SS:7447-7467`) → `arena:<name>`.
15. **Presence** (`SS:7492-7554`) → `presence:scene` / `presence:<role>`.
16. **Surface** (`SS:7563-7567`) → `surface:<surface>`.

Pass-level gates can still exclude an act after evaluation: exposure requirement, facade cover, exposed-contact gate,
register progression, shape gate, consent frame, encounter-policy rules, ladder ownership, finish reservation,
finishable-last-act, scene continuity, alternation, husband rotation, recent repeat, stated intention, route-opener
pre-encounter gate, cover-starter reservation — and the final invariant `EnforceOpenEncounterHasAction` (`SS:5647`),
which throws `DRAMA-SEL-002` with `encounter:no-act-or-finish` when an open encounter is left with no act, finish or
route candidate.

### 4.3 Salience — the selector's weight

`[code: SS:7633]` `salience = intentionStrength × interest × envelopeFit × tendencyBias`.

- `intentionStrength` — the best initiator's intention-predicate strength (`SS:7194-7209`); a World-initiated
  storylet carries 1 (`SS:1133`).
- `interest` — the authored CEL evaluated per binding (`SS:7585-7588`), clamped at 0, then × arena bias, then
  × `SceneOrdinaryInterestCap = 0.2` while a scene is open, the pair together and the candidate is ordinary
  (`SS:7621-7628`, constant `SS:1205`).
- `envelopeFit` — `IntensityExecutor.EnvelopeFit(IntensityBand, IntensityWindow)`; the window's authored floor/ceiling
  are 1/5 (`engine.md:92-93`).
- `tendencyBias` — `1 + clamp(raw, ±min(TendencyInfluence, cap))`; authored `tendencyInfluence 0.5`,
  `tendencyInfluenceCap 0.5` (`engine.md:21,90`; `SS:8491-8544`).

Pass multipliers ride on interest and recompute salience through `ScaleInterest` (`SS:6235-6250`): scene cap 0.2,
near-catch 1.25, mode bias 1.20, crossing 0.35/1.5, finish-at-ceiling 3, budget bonus 1.5, route-opener damping 0.50.

### 4.4 The agent utility — the manager's own pricing

`[code: AP:139-144, computed AP:226-238, AP:398-404]`

```
utility = baseUtility × continuation × registerContinuation
          × interestFactor × partnerArousalFactor × actPreferenceFactor × crossingBias

baseUtility = alignment × effectiveUrgency × feasibility × managerBias
```

| term | value | source |
|---|---|---|
| alignment (PursueSex) | finish 1.0; act with `MayPreferActFor` 1.10; act with an open act code 1.10; any other act 0.15; `agenda:pursue`/`opportunity` 0.85; else 0.15 | `AP:480-485` |
| alignment (OwnPleasure) | act 0.90; display `clamp(0.70 + 0.30×exhibitionism/100, 0.70, 1.0)`; `agenda:attention-seeking` 0.70; `agenda:conceal` 0.60; else 0.20 | `AP:486-490`, `AP:559-568` |
| alignment (Husband) | D-613 stance map: aligned base `clamp(0.80 + familyScale × familyDim/100, 0, husbandMaxUtility)` — watching `voyeurism`; facilitating open/covert `max(encouragement, compersion)` (open = `agenda:encourage`, covert its absence; `stag.joins` special-cases to participating); participating `compersion`; couple/presence `attachment`; confront `max(assertiveness, humiliation)`; content tag outranks agenda tag; unaligned 0.20 | `AP:491`, `AP:506-549` |
| urgency | PursueSex `max(drive.pursuit, need.sexual)`; OwnPleasure `max(affect.arousal, need.climax)`; else `max(attentiveness, need.attention)`; ÷100 clamped to `[0.0, 1.0]` | `AP:657-668` |
| feasibility | ladder acts `0.5 + riskTolerance/200`; non-ladder 1 | `AP:685-696` |
| continuation | `OpenActContinuation = 1.25` when the candidate's code equals `OpenActCode`, `mayContinue`, and `OpenActBeats <= MaxOpenActContinuationBeats` | `AP:155`, `AP:347-356` |
| registerContinuation | `RegisterContinuation = 1.10` when same code **and** same register kind | `AP:158`, `AP:358-365` |
| interestFactor | acts only, `0.95 + 0.05 × (interest / maxActInterest)` | `AP:367-381` |
| partnerArousalFactor | wife only, when continuation == 1: `0.96 + 0.04 × (partnerArousal / max)` | `AP:383-412` |
| actPreferenceFactor | `bandFit × recentFactor`; `bandFit = clamp(1 − 0.03×|actBand − targetBand|, 0.79, 1)`; `recentFactor = clamp(0.75^hits, 0.40, 1)` over the rolling window | `AP:620-655` |
| TargetBand | Urgent `6.5 + 3.0×heat`; Ordinary `3.5 + 3.5×heat`; Lingering `1.5 + 4.5×heat`; no frame `1.0 + 7.0×heat`; clamped [1, 8] | `AP:607-618` |
| crossingBias | courtship ids ×0.35, direct/invitation ids ×1.5, else 1; **acts are in no named set → 1** | `CrossingUtility.cs:95,98,101-114` |

**D-522** `[code: AP:241-247, AP:347-349]`: `mayContinue` requires the act's base utility to be **at least** the best
non-act base utility. A better-aligned display, approach or conceal beat is never lifted over by continuity.

**`ActFamilyKey`** `[code: AP:576-590]`: multi-code non-penetrative families share one key (grinding `1g/2e/4c`,
manual `3a/3b/3c`, oral `5a/5b/6a`); penetrative positions (`6b..8g`) and warm-ups (`1c..2d`) keep their own code
(D-597, so `pen 1 -> pen 2` flows cleanly).

**Threshold and tiebreak** `[code]`: an agent below `DefaultThreshold = 0.15` proposes nothing (`AP:149,457-460`);
equal-utility ties are broken by the seeded `director.agent-tiebreak` draw (`AP:161,462-471`).

**Consequence of the authored values:** `maxOpenActContinuationBeats: 0` (`engine.md:271`) makes the continuation
inert — `OpenActBeats` is ≥ 1 whenever an act is open and 0 only when none is, so neither 1.25 nor 1.10 can fire in the
authored pack. D-597 set this deliberately: no forced back-to-back same-act repeat.

### 4.5 The pass order

`[code]` `TrySelect` evaluates once, then a deliberate order of passes decides what may be drawn (`SS:1457-2037`).
The act-relevant order, with each pass's exclusion reason:

| # | pass | act-relevant effect | reason |
|---|---|---|---|
| 1 | `ApplySilentBeatExclusion` | a storylet rendering no role is refused unless it is the only candidate | `silent:no-render` |
| 2 | `ApplyExposureRequirement` | an act the live place cannot host is excluded; route candidates serving it are promoted | named exposure failure |
| 3 | `ApplyDisplayOutOfEncounterExclusion` | while an act is open the display family is excluded | `display:act-open` |
| 4 | `ApplyFrameOutOfEncounterExclusion` | same shape for the camera-frame family | `frame:act-open` |
| 5 | `ApplyEncounterPolicyRules` | `FinishAllowed=false` excludes finishes; `RouteOrBlock` excludes contact | `encounter-policy:finish-not-allowed`, `encounter-policy:route-or-block` |
| 6 | `ApplyFacadeCover` | a contact act is drawable only when the room's authored cover hides its family from the visible audience | `facade:no-cover`, `contact:no-cover` |
| 7 | `ApplyExposedContactGate` | under Public+Exposed only `publicContact == Open` contact survives | `exposure:exposed-contact` |
| 8 | `ApplyRegisterProgression` | above `hesitantMaxWifeArousal`, or after a non-hesitant rung landed, hesitant acts are excluded | `register:hesitant-superseded` |
| 9 | `ApplyShapeGate` | a shape-exclusive act whose shape ≠ this beat's shape is not a candidate | `shape:<label>` |
| 10 | `ApplyNearCatchAdjacency` | preference only (×1.25), never excludes | — |
| 11 | `ApplyConsentFrame` | permission set stag-only, humiliation set cuckold-only | `consent:<frame>` |
| 12 | `ApplyModeBias` | `mode(wife-reawakening)` armed: codes ≥ 3 get ×1.20 | — |
| 13 | `ApplyCrossingBias` | crossed pair: courtship ×0.35, direct/invitation ×1.5; acts unaffected | — |
| 14-15 | `ApplyThemes` / `RetireThemeChain` | theme sparks; every `content:theme` entry excluded by tag | named theme failure |
| 16-18 | watcher trail / follow / watch-response reservations | each owns the beat ahead of the ladder | `watcher:trail-reserved`, `watcher:follow-reserved`, `watcher:response-reserved` |
| **19** | **`ApplyLadderOwnsTheOpenAct`** | every non-ladder candidate excluded; an unpromoted finish and the watcher family drop to salience 0; relocations preserved when D-284/D-535 exit is needed; returns early when D-559/D-628 spent-budget non-finish end owns the beat | `encounter:the-open-act-owns-the-beat` |
| **20** | **`ApplyFinishReservation`** | the reserved ending owns the beat; every other eligible candidate excluded | `finish:reserved-for-the-encounter` |
| 21-24 | finish-resolve / watcher-return / finish-return / return-settle reservations | each owns the beat (watcher-return widened by D-628 Q10 to cover non-finish closes with `BelievedPlace`) | `finish:resolve-reserved`, `watcher:return-reserved`, `finish:return-reserved`, `return:settle-reserved` |
| 24a-24b | `ApplyRouteOpenerPreEncounterGate` / `ApplyRouteReadinessGate` | closed-scene route pre-encounter & beat-floor checks (`EngineSettings.routes`) + destination `RouteReadiness.Evaluate` on closed scenes and open non-`Private` frames | `route:display-response-owed`, `route:pre-encounter-required`, `route:min-beats-unmet`, `route:not-willing-for-encounter` |
| 25 | `ApplyPrivateRouteReservation` | the frame-owed route reserves its named producer from `ProducersForFrame` (`brief.slip-away.talk` excluded) | `route:private-reserved`, `route:completed`, `route:private-frame-ladder-owns` |
| 26 | `ApplySceneExitReservation` | budget spent and no eligible finish/finishable act → the pair's relocation route owns the beat | `scene:route-out` |
| 27 | `ApplyThread` | continuation kind ×3, resolving ×2, world ×0.35, other ordinary kinds excluded | `thread:<live kind>` |
| 28-29 | post-encounter phase / theme-act reservation | — | — |
| **30** | **`ApplyFinishableLastAct`** | on the last allowed act beat a non-finishable warm-up is excluded, provided a finishable act is eligible | `budget:must-end-finishable` |
| **31** | scene continuity (inline `SS:1818-1848`) | every ordinary candidate excluded while a sex act with salience > 0 is eligible (`IsRouteBeat` and `IsEncounterEnd` preserved) | `scene-continuity` |
| **32** | **`ApplyBudgetAllocation`** | budget spent → `ApplyFinishAtBudget`: every eligible **his**-finish interest ×(3 × 1.5 = **4.5**). Ceiling reached and not spent → `ApplyFinishAtCeiling`: ×3 | — |
| **33** | **`ApplyAlternation`** | after 3 consecutive beats of one kind, that kind is excluded while a playable alternative remains | `alternation:<kind>` |
| **34** | **`ApplyHusbandRotation`** | if the last 4 beats bound no husband and an engine-controlled husband exists, candidates that do not bind him are excluded | `husband:due` |
| **35** | **`ApplyRecentRepeatExclusion`** | storylets chosen in the last 6 beats are excluded while a non-recent alternative exists | `repeat:recent` |
| **36** | **`ApplyStatedIntention`** | beats that do not bind every person named in the previous step's live `intention` fact are excluded | `intention:due` |
| 37 | `ApplyRouteVarietyDamping` | single-pass `recentRouteOpenerDamping` (`×0.50`) on the latest opener family (`cover`, `slip`, `talk-slip`, `private-room`); D-588 `ApplyCoverStarterReservation` & D-590f `ApplyClosedPairRouteReservation` retired in D-628 | — |
| 38-39 | finish variation / arrival reservation | — | named finish-variation failures, `arrival:reserved` |
| 40-41 | advance-compromise ceiling / plan-needed | withhold highest eligible act band on pending compromise; reserve highest-salience willing relocation route (`world.commit.a-private-room` or willing `brief.slip-away*`, never `talk`) on accepted advance with no eligible act | `advance:compromise-ceiling:<otherId>`, `plan:needed` |
| **42** | **`ApplyNonFinishEndReservation`** | when `EngineSettings.routes.nonFinishEndEnabled` is true and no act/finish/route/watcher/interrupt/seam owns the open encounter (or warm-up budget is spent with no finish/finishable act/route), reserves `encounter.end.without-finish` (`ActsLanded > 0`) or `encounter.end.step-back` (`ActsLanded == 0`); otherwise excludes `content:encounter-end` | `encounter:non-finish-end-reserved`, `encounter:active-progression-available` |
| **43** | **`EnforceOpenEncounterHasAction`** | an open encounter must retain at least one admissible action or one of the 8 designed transition/exit owners with salience > 0 | throws `DRAMA-SEL-002` / `encounter:no-act-or-finish` |
| 44 | selectable filter | only `Eligible && Salience > 0`; best evaluation per storylet id | — |
| 45 | weighted draw | the `director.select` stream, salience as weight | — |

**Why the order matters** (`ENCOUNTER-ENGINE-REFERENCE.md` §7.1; `[code: SS:1690-1960, AD:130-150]`): watcher trail,
follow, and `join`/`confront` response reservations run **before** open-act ownership (D-397, D-609) so a post-slip
trail, private-relocation follow, or world-changing watcher response owns its beat ahead of the ladder; open-act
ownership preserves D-284/D-535 relocation routes (`SceneExitRouteNeeded`, `CoverBlockedEscalationNeeded`), concealment
beats (D-580), and yields on D-559/D-628 spent-budget warm-up exits (`NonFinishSpentBudgetExitNeeded`); finish/resolve/
return reservations run before thread/post-encounter/theme/continuity or those passes exclude the only legal aftermath;
the watcher-return reservation runs before the wife return so he is back first; `ApplyRouteOpenerPreEncounterGate` and
`ApplyRouteReadinessGate` run **before** `ApplyPrivateRouteReservation` so unready willing routes are excluded before
any route reservation can pick them; `ApplyNonFinishEndReservation` runs right before `report` construction and
`EnforceOpenEncounterHasAction` so `outcome.Report.Candidates`, `AgentDirector`, and the open-encounter invariant all
see the same surviving set (`Eligible && Salience > 0`).

### 4.6 The manager's pick

`[code]` The director reads only the selector's **drawable** rows — `Eligible && Salience > 0` (`AD:143-145`). Each is
then filtered by phase/intent match, the phase-expects-act filter, the one-display-per-family gate and the
other-man-away gate (`AD:224-288`). Each agent proposes through `AgentPolicy.Propose`; `TurnScheduler.Next` picks the
next proposal, resetting the round when every proposer already acted (`AD:326-334`).

Applying the pick is **pinning** `[code: DramaStepPlanner.cs:384-390]`: `TrySelect` re-runs with
`PickedStoryletId`/`PickedInitiatorAgentId`/`PickedPartnerAgentId`. The pin must exist in the pinned catalog
(`DRAMA-CFG-001`) and resolve to a scene location (`DRAMA-SEL-001`); the re-resolution must return the same storylet
and bindings or `DRAMA-SEL-001` is thrown and the baseline is **not** substituted.

- **The manager may override** every coherence pass (thread/continuity/escalation/alternation/rotation/repeat/
  finish-variation — D-190, `SS:1564-1568`) and the envelope/eligibility block (D-191, `SS:1569-1572`). The pin returns
  regardless of eligibility or salience (`SS:1576-1593`), is never displaced by the arrival or cover-starter
  reservations, and `EnforceOpenEncounterHasAction` exempts it.
- **The manager may not override** the drawable filter, the phase filter, the display-family consumption gate, the
  opening gate's contact rule and refractory (evaluated for the pinned beat too), catalog existence, or place
  resolution. Its own hard veto also binds: `verdict.Allowed == false` blocks the proposal and re-selects without it.
- **The report** carries every candidate. On a pin the rest are evaluated for the report only, on a scratch tiebreak
  stream so the pin's own draws are unchanged (D-273, `SS:1538-1556`), and the live crossed-pair `CrossingBias` is
  applied to the whole report afterwards (D-610, `SS:1558-1562`).

---

## 5. Cooldowns

### 5.1 The data model

`[code]` `Cooldown(int? UntilMinute, int? UntilStep)` — `DramaState.cs:9`, "a repetition-suppression cooldown
(DATA-MODEL 6.1: `cooldowns`)". Both ends are nullable; a cooldown carries whichever end(s) the author declared. It
lives in `DramaState.Cooldowns`, a `SortedDictionary<string, Cooldown>` at `JsonPropertyOrder(10)` (`DramaState.cs:44`)
and is part of the canonical hash target.

The delta form is `CooldownUpdate(string Key, int? UntilMinute, int? UntilStep)` (`StateDelta.cs:33`), riding
`StateDelta.CooldownUpdates` and the journaled `DramaJournalDelta.Cooldowns`.

**The half-open convention.** `[code]` `UntilStep` is the **first allowed step**, not the last blocked one. The reader
blocks while `StepIndex < UntilStep` (`SS:8483`), so the writer adds `+1`:
`untilStep = input.Plan.StepIndex + declared.Steps.Value + 1` (`SC:1072`). The minute end is equally exclusive: the
reader blocks while `ClockMinute < UntilMinute` (`SS:8477`) and the writer sets
`untilMinute = input.Plan.ClockEnd + declared.Minutes.Value` (`SC:1066`).

**Writers** — two: the declared storylet cooldown at StateCommitter **Stage 5** (`SC:1043-1079`), and the `cooldown()`
CEL effect (`CelEffects.cs:233-270`, dispatched `:94-96`).

**Reader** — exactly one: `StoryletSelector.EvaluateCooldowns` (`SS:8451-8489`), called from the candidate loop at
`SS:7434`. The state reaches it as `SelectionRequest.Cooldowns` (`SS:893`, null-checked `SS:1474`) from
`DSO:976-981`, the two editor previews and the headless simulator.

**No pruning, ever** `[code: SC:1509-1513, SC:1541]`: `Compose` copies the prior map and overwrites by key; nothing
removes an expired entry. A stale key is harmless because the read is a strict `<`. `[inference]` the map therefore
only grows within a session, bounded by the number of distinct keys played.

**Commit step names** `[code: SC:1078]`: one `CommitStep("cooldown", key)` per key, the detail being the literal key.

### 5.2 The keys

`[code: PlanRecords.cs:488-524]`, class `CooldownKeys` — "the ones a storylet's declared cooldown uses, so the commit
that plays a storylet and the selection that filters on it always agree."

| scope | key shape | producer |
|---|---|---|
| `StoryletScope` | `storylet:{storyletId}` | `CooldownKeys.Storylet` (`:490`) |
| `BindingScope` | `binding:{storyletId}:{agentId}` | `CooldownKeys.Binding` (`:492`) |
| `TagScope` | `tag:{tag}` | `CooldownKeys.Tag` (`:494`) |

`CooldownKeys.For` is the single scope switch and always returns a **one-element** list. A `BindingScope` with no
character initiator throws `DRAMA-CFG-002` ("a Binding-scoped cooldown needs a character initiator, not World",
`:507-512`); an unrecognised scope throws `DRAMA-CFG-002` ("unknown scope '<Type>'", `:519-522`).

The fourth, unscoped family is the **effect form**: `cooldown('<key>', …)` writes whatever string the author passed,
verbatim (`CelEffects.cs:240`). It does not go through `CooldownKeys`, so an effect key can collide with or shadow a
declared key. **No authored content uses it** — a grep for `cooldown(` over `content\drama` returns nothing.

**Not** a cooldown key: the per-theme head. `ThemeState.CooldownUntil` is keyed by theme name (`ThemeIgnition.cs:47`),
derived rather than persisted, and never enters `DramaState.Cooldowns`.

### 5.3 The authored values

`[content]` Census over `content\drama` (986 entries, 26 kinds): **511 `Storylet` entries, all 511 carry a `cooldown`
block.** No other kind does. The global rule, verified across all 511: `minutes` is `null` in 511/511; `scope` is
`"Storylet"` in 511/511; `Binding` appears 0 times; a `{tag: …}` scope appears 0 times. Step histogram
`0→61, 1→252, 2→65, 3→112, 4→14, 6→3, 8→3, 12→1`.

**The act family, exactly:** all **166** `act.*` storylets declare
`{"minutes":null,"steps":1,"scope":"Storylet"}` — zero exceptions. Example row read verbatim:
`content\drama\Storylet\act.breast.md:18`.

So one act blocks **only its own storylet id for one step**. `act.kiss` playing does not block `act.kiss.hungry`,
`act.kiss.other`, or any other code. The variety that stops a loop is not the cooldown: it is the rolling act-family
penalty and the alternation/recent-repeat passes (§4.5 passes 33-35) plus `maxOpenActContinuationBeats = 0`.

Other families, for contrast `[content]`: `group.takes-two*` 3 steps; the `affair/after/awaken/collect/compete/
conceal/fling/frame/group/humiliate/rival/stag/watch/wife/world` families 2-4; five ids at 6/8/12; and 61 rows at
`steps: 0` (the payload's "no block", the field being required).

**The ladder cooldown was never authored as a tag scope.** `[code: LadderConverter.cs:304-316]` argues at length for a
`ladder`-**tag**-scoped cooldown ("a per-storylet cooldown only blocks the rung that just played… A cooldown scoped to
the `ladder` tag blocks the whole chain for one step"). That `{steps: 1, tag: 'ladder'}` block was removed by iteration
11 (`LadderConverter.cs:783-791`), which replaced it with `{"minutes":null,"steps":0,"scope":"Storylet"}` — the
payload's "no block" — and moved the pacing to story-time rung spacing and the between-scene gap. The tag scope
survives only as a declared capability and as the tag the 166 acts and 3 `group.takes-two*` still carry.

**Rung latency is story time, not a cooldown** `[code: LadderConverter.cs:25-29, 702-711]`:
`RungSpacingMinutes = 10`, applied as a precondition CEL term
`since(fact('intimacy-step', …), none: 9999) >= 10 or since(fact('intimacy-attempt', …), none: 9999) >= 10`. The
comment says 30; the constant is 10 — the comment is stale. (Dormant: the converter is never run.)

**Engine-built storylets** also write cooldown keys: `Prologue.cs:499` and `ArenaMontage.cs:65`, both
`StoryletCooldown(null, 1, StoryletScope)`.

### 5.4 What is explicitly NOT a cooldown

| mechanism | why it is not a cooldown | where it lives |
|---|---|---|
| ladder rung spacing | a precondition CEL term over committed facts, not a state entry | `LadderConverter.cs:705-711` (dormant) |
| between-scene gap | a step rule over committed facts; "it is not a cooldown and reads no clock" | `SS:1222-1226`, derived `SS:378-396`, enforced `SS:8195-8198` |
| open-act ownership | a reservation pass, not a window | `SS:2117`, called `SS:1703` |
| finish reservation | a beat reservation | `SS:6021`, called `SS:1705` |
| alternation | a run cap over the recent-beat window | `SS:1363`, `SS:2969` |
| recent repeat | a window over chosen storylet ids | `SS:1406`, `SS:2833` |
| the old every-third-beat escalation reservation | retired (D-518); retained for journal compatibility only | `SS:1239`, `SS:1244` |
| `ThemeIgnition.CooldownBeats = 4` | keyed by theme name, derived not persisted, beats only, never in `DramaState.Cooldowns` | `ThemeIgnition.cs:718-719`, computed `:1299`, read `:1453-1456` |

### 5.5 Validation

`[code]` `PayloadSchemaValidator.ValidateCooldown` (`:813-827`, called `:545`) — `cooldown` required; at least one of
`minutes`/`steps`; both non-negative; `scope` required; a `TagScope` tag must be a non-empty string. Every failure is
`DRAMA-SEED-001`, formatted `Kind='<kind>', EntryId='<id>', Field='<field>': <reason>` (`:2831-2837`).

JSON shape `[code: Payloads\Storylet.cs:501-560]`: `"Storylet"` / `"Binding"` / an object with `tag`; anything else
throws `JsonException`.

Commit time `[code: SC:1043-1054]` and selection time `[code: SS:8459-8462]` both throw `DRAMA-CFG-002` with the same
message, so a storylet missing its cooldown fails identically on both sides. Scope-resolution failures are
`DRAMA-CFG-002` (`PlanRecords.cs:509-512`, `:520-522`). The effect form throws `DRAMA-CEL-003` when neither or both of
`minutes:`/`steps:` are named (`CelEffects.cs:245-253`).

**Asymmetry worth knowing:** the effect form forbids both ends at once, while the declared form permits both
(`SC:1063-1073` writes both when both are declared). The "exactly one of the two ends is set" wording at
`StateDelta.cs:32` therefore describes the effect form and the common authored case, not an enforced invariant.

---

## 6. The authored knobs that move act selection

`[code]` `DirectorPolicySettings` (`ES:280-363`); every accessor throws `DRAMA-CFG-002` when missing — **no code
defaults**. Authored values in `engine.md:255-279`:

| field | authored | read at |
|---|---|---|
| `husbandAlignedUtility` | 0.80 | `AP:549` |
| `husbandUnalignedUtility` | 0.20 | `AP:536` |
| `husbandWatchingScale` | 0.30 | `AP:514`, `AP:528` |
| `husbandFacilitateOpenScale` | 0.25 | `AP:521` |
| `husbandFacilitateCovertScale` | 0.30 | `AP:522`, `AP:530` |
| `husbandParticipatingScale` | 0.25 | `AP:516`, `AP:524` |
| `husbandCoupleScale` | 0.20 | `AP:526`, `AP:532` |
| `husbandConfrontScale` | 0.20 | `AP:534` |
| `husbandMaxUtility` | 1.0 | `AP:549` |
| `displayBaseUtility` | 0.70 | `AP:565` |
| `displayExhibitionismScale` | 0.30 | `AP:565` |
| `displayMinUtility` | 0.70 | `AP:566` |
| `displayMaxUtility` | 1.0 | `AP:566` |
| `urgencyMin` / `urgencyMax` | 0.0 / 1.0 | `AP:667` |
| `maxOpenActContinuationBeats` | **0** | `AP:349` — at 0 the continuation multipliers are inert |
| `recentActFamilyWindow` | 8 | `AP:196`, `DramaStepPlanner.cs:751-753` |
| `recentActFamilyPenalty` | 0.75 | `AP:645-649` |
| `recentActFamilyPenaltyFloor` | 0.40 | `AP:651` |
| `actBandFitSpread` | 0.03 | `AP:631-634` |
| `actBandFitFloor` | 0.79 | `AP:634` |
| `recentRouteOpenerDamping` | 0.50 | `SS:2697`, applied `SS:2719-2725` |
| `hesitantMaxWifeArousal` | 70 | `SS:2387` |

Outside the director block: `tendencyInfluence` 0.5 / `tendencyInfluenceCap` 0.5 (`engine.md:21,90`);
`intensityFloor` 1 / `intensityCeiling` 5 (`engine.md:92-93`); `crossingPropensityScale` 1.0 (`engine.md:91`, the
multipliers themselves are code constants); `exposureRisk.hardCeilings.maxCoverDiscoverRisk` 60 (`engine.md:111`).

---

## 7. Document / code contradictions found while gathering

These are real and unresolved. Each names the stale side and the live side.

1. **`ENCOUNTER-ENGINE-REFERENCE.md` §5.2 (L668-684) vs `LadderPolicy.cs`.** The doc lists `ladder:at-top` /
   `ladder:down` / `ladder:repeat` as active refusals and cites `LadderPolicy.cs:37-117`; the file is 55 lines with one
   refusal and cites nothing but D-462. L682-684 compounds it ("a lower band is the only directional refusal. The
   immediate repeat guard is the only remaining exact-code ordering rule below the top"). Same defect at L196.
2. **`ENCOUNTER-ENGINE-REFERENCE.md` §5.5 (L734-766) vs `SS:1665-1667`.** The section specifies the four
   `StartRungMode` rankings in detail; D-462 removed start-rung ranking from selection and the live resolver
   hard-codes `StartRungMode.Any` (`EncounterFrameResolver.cs:36`). No `ApplyStartRungPreference` exists.
3. **`ENCOUNTER-ENGINE-REFERENCE.md` §4.3 (L614-623) vs `DSO:4900-4907`.** The doc's `FinishPending` includes
   "or `ActRungs.IsTop(openActCode)` (`8g`)"; D-462 removed the top-rung promotion. The live rule is budget-only.
4. **`VERIFICATION-LOG.md:3253`** names `DisplayAnswerTests.TheLadder_AllowsADisplayAnswerFromAnyLowerAnchor…` as a
   live pre-existing red on `ladder:down`. **That test no longer exists** — the logged red is gone with the rule.
5. **D-589 vs D-590.** `ActRungs.cs:46` and `DramaStepPlanner.cs:144` attribute the route-opener rule to D-589;
   `DECISIONS.md:5757` numbers it D-590 and says D-589 was taken the same day by the camera-plant ruling.
6. **Three authored budget sources, one read.** `ActBudgetPolicy`/`ActBudgetPolicyPacket` are loaded, pinned and
   required, but no production code reads them for a budget. The live numbers are the ten `EncounterPolicy` rows.
7. **Open kind: 0/false vs 2/true.** `actsituation.open.md` and `actbudget.open.ordinary.md` both say
   `actBudget 0, finishAllowed false` (and `PayloadSchemaValidator.cs:2519-2521` enforces it for the `ActBudgetPolicy`
   kind), while the only live Open row gives `actBudget 2, finishAllowed true`.
8. **`D142-ACT-IN-PROGRESS-SPEC.md:131-133`** says the kind table and act budget live in `PacingBudget` entries.
   `content\drama\PacingBudget` holds three *pacing modes* (`pacing.collapse/normal/playout`) and no budget fields.
9. **`ActRungs.CeilingOf` vs the `IntensityRung` catalog.** The ceiling returns 6/7/8 for codes `6a`…`8g`; the catalog
   is 1..5, so the lookup misses and the D-122 clamp is a silent no-op for bands 6-8.
10. **`BandOf` vs the authored `intensityBand`.** For `6a/6b/7a/7b/8a-8g` the leading digit is 6/7/8 while every one of
    those storylets declares `intensityBand {min:5,max:5}`. `AdvanceResponse.BandOf` reads the leading digit and the
    `advanceResponse.bands` array does carry 1..8, so that consumer is self-consistent — but "the band the act renders
    in" and "the band the ladder/advance math uses" are different numbers for every code ≥ 6a.
11. **`LadderConverter` bands vs the authored act bands.** The dormant converter maps stage 1 `1c+` → [2,4], stage 2 →
    [3,5], stages 3-4 → [4,5], stages 5-8 → [5,5]. The pack says 1c/1d = 1-2, 1e/1f/1g = 1-3, 2a/2b/2c = 2-3,
    2d/2e = 2-4, 3x = 3-4, 4c = 4-5, 5x+ = 5-5. Only `4c` and the 5x+ band agree.
12. **`7a` carries two position families** (§1). The code no longer identifies the position.
13. **The tag-scoped ladder cooldown was never authored** (§5.3). The mechanism that replaced it is
    `EngineSettings.director`.
14. **`D-374`'s top-rung finish trigger is stated as current but is removed** — `D142-ACT-IN-PROGRESS-SPEC.md:340-343`
    and `HOLISTIC-STATE:487` both survive D-462.
15. **`LadderConverter` is dormant, not live.** Its call is commented at `ConvertRunner.cs:370` with the note "the
    converter stays in the tree for the record and is never run. Do NOT re-enable without reversing D-089". Its
    constants are still read by `RefusalWearAndNeglectTests.cs:383-384` and referenced by `FinishStoryletConverter.cs:75`
    / `AgendaStoryletConverter.cs:911`, so it is superseded as a generator but live as a constants source.
16. **`ISSUES.md:628` (I-65) is stale.** It records `group.takes-two*` writing `2a` and `2b`, which threw
    `DRAMA-CFG-002` through `ActRungs.CodeOf`; all three files now write **no** intimacy-step code.

**Verified clean, not contradictions:** `NoActCodes` vs the pack test (every non-listed code has an act); the 166-file
cooldown uniformity; the `EncounterPolicy` ceiling against `maxActBudget = 8`.

---

## 8. Safe-change notes

- **Change the budget before the promotion.** Never substitute a guessed number for a missing kind/act count; a missing
  frame on an open encounter is `DRAMA-CFG-003`, a missing/ambiguous packet or cell is `DRAMA-CFG-002`.
- **A change to a pass must include a test for every consumer family** of the shared predicate it touches. The
  2026-12-13 `together` perception change broke the follow's place gate for seven beats because no test asserted it.
- **The acts are a menu.** Restoring any ordering rule (band escalation, repeat ban, one-per-rung, a forced sequence)
  is a D-462 design change and needs the operator's ruling, not a quiet edit.
- **The cooldown field is required** on every storylet. A new act storylet without one fails at catalog validation, at
  selection and at commit — all three, with the same message.
- **`maxOpenActContinuationBeats = 0` is deliberate** (D-597). Raising it re-enables the 1.25/1.10 continuation
  preferences; it does not re-enable an ordering rule.
---

## D-621 addendum — husband seam eligibility in the live pass order (2026-12-31)

- [code] `EncounterSeam.Of` is a pure committed-state classifier (S1 pre-encounter, S2 encounter-open no act/no
  `FinishPending`, S3 fresh departure, S4 post-encounter; zero step counters). S1 is bounded to one husband move per
  scene and S2 to one per encounter by `facilitated` facts since the latest boundary; a concealed husband is not a seam
  actor.
- [code] The seam move survives the passes that do not rewire: `ApplyThread` (pass 27) treats a husband seam move as a
  `husband-seam` survivor, Scene Continuity Stand-Down preserves it, `ApplyCoverStarterReservation` (pass 38) preserves
  it at S1, and `ApplyHusbandRotation`/`RecentRepeatExclusion`/`StatedIntention`/`RouteOpenerPreEncounterGate` see it
  through `IsOpenEncounterActionCandidate` (S2 or S3) or ordinary eligibility. `ApplyLadderOwnsTheOpenAct` preserves it
  at S2 and S3 before zeroing non-ladder candidates.
- [code] `EnforceOpenEncounterHasAction` recognises a won S2/S3 seam move through `SeamHusbandMoveOwnsThePool` and a won
  oblivious interrupt through `ReservedInterruptEventOwnsThePool`; neither throws `DRAMA-SEL-002` (R2-03 added the S3
  seam window to the predicate and the pool check, with one consumer-family test per alternative pass). `ApplyWatcherFollowReservation`
  gates the non-concealed follow on the perceived departure/overheard cue and leaves an ineligible follow as a no-op, so
  compersion/search moves are not crushed when he is not following. The D-463 watch-yields-to-act rule now precedes the
  D-619 watch-lane exemptions (it was dead code); the watcher regression suite passes.
- [code] D-621g IG remediation: the interrupt chance is drawn at `HusbandInterruptDrawIndex` and journaled on
  `SelectionResult.Draws`; the authored `ObliviousPerceptivenessCeiling` is the C# gate (the static `<= 30` CEL clause
  is gone); `AffairPlacement.PresenceFor` excludes Absent/Unknown walk-ins and the environment table has no fallback;
  the S3 seam move is preserved by `ApplyLadderOwnsTheOpenAct` and recognized by
  `IsOpenEncounterActionCandidate`/`SeamHusbandMoveOwnsThePool` (R2-03); the no-watch marker survives `scene-open` and clears
  on `scene-close`; the follow/trail cue is scoped to the current encounter; and S1/S2 bounds count any
  husband-initiated beat, not only `facilitated`. See `D-621-IMPLEMENTATION-GAPS.md`.
