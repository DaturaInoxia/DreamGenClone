# ActSituation derivation and encounter policy — planning and design

**Status:** DRAFT for operator review — **no implementation**
**Date:** 2026-12-21
**Working name:** ActSituation derivation → encounter policy
**Related:** `D142-ACT-IN-PROGRESS-SPEC.md`, `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md`, `D441-ENCOUNTER-NEEDS-ACCEPTANCE-AND-PLAN.md`, `D442-PRE-ENCOUNTER-REFACTOR.md`, `D460` (facade cover), `D379` (encounter frame), `D521`/`D523` (facade-scoped cover), `D524` (touch initiator), `D526` (watch-stance revert)
**Companion master implementation plan:** [DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md](DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md)
— persists the refactor roadmap and adds the operator's 1–N other-man requirement (including simultaneous shared
encounters). The participant model there supersedes the pair-only assumptions in §4/§5 of this draft; this draft's
Setting/Exposure/Time/Origin axes remain the input proposal to that plan.

---

## 1. Why this document exists

The session that was meant only to stop **two touch acts in a row** expanded into facade-cover and encounter changes. That path exposed the real issue: the engine's four `ActSituation` kinds (`Brief`, `Private`, `Facade`, `Open`) mix several independent ideas — visibility, audience, company, time, exposure and origin — and then bake the encounter budget and finish into those kinds.

The operator's model separates them. This document records the operator's expected outcomes, the current engine behavior, the parts that are agreed, and the decisions still open. It is the starting point for the derivation table and the dynamic policy table, **not** an implementation plan yet.

---

## 2. Operator expectations (verbatim / near-verbatim)

The operator's statements, 2026-12-21:

- “There should be **Private or Facade** [Public] — the word Facade may be wrong, maybe **Public** is better. **Private** means they are alone (or they think they are alone). **Public** means they can see others and others can see them.”
- “A **Private** may be **brief** meaning they do not have much time, or they have **some time**, or they have **a lot of time**.”
- “An encounter can be **spontaneous** or **planned**. Spontaneous: they happen to already find themselves in the situation for it to happen. Planned: they want it to happen and make it happen, finding a private or concealed spot.”
- “Private may include the husband as **threesome** or **known watcher**. A **threesome** can happen that does not include the husband.”
- “What I am trying to model with the **Facade** is the ‘footsies’ under the table, the touch of the lower behind the counter, while the husband and/or other people can see them … but cannot see what they are doing in the concealed area.”
- “**Public + Exposed** would be true **exhibitionism**, like sex on a public beach. I do not want to restrict the model from doing that; we may create acts for this in the future.”
- “We still need to flow to encounters with a **beat budget**, **allowed acts**, and **finish**. The engine needs to determine the **beat budget** and **finish** dynamically.”

---

## 3. Brief history

| Date | Item | Relevance |
|---|---|---|
| 2026-11-29 | **D-142 ActSituation v2** | Introduced the four kinds and per-beat derivation: Brief (cover/slip), Private (private place + pair alone), Facade (husband present), Open (everything else). Authored fixed budget/finish rows. `[code: ActSituationDerivation.cs]` |
| 2026-12-03/13 | **D-316/D-317 visible cast** | A concealed husband is not an audience and does not flip the pair's scene kind. Hidden observers are known to the engine, not the pair. `[code: ActSituationDerivation.Facts]` |
| 2026-12-13 | **D-360/D-362 slip/brief** | Slip-away became Brief; the private-room precedence was contested and partially withdrawn. `[spec: D-360/D-362]` |
| 2026-12-14 | **D-379 encounter frame** | The selected budget/finish is frozen in an `encounter-frame` on the opening beat. `[spec: ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md]` |
| 2026-12-18 | **D-440/D-441** | Pre-encounter acts and the missing encounter-start gate: “The encounter must not start because a ladder act was picked. It needs a slip away or conceal, or an offer and acceptance then a plan to meet.” **OPEN — no implementation.** |
| 2026-12-18 | **D-442 pre-encounter refactor** | Separates flirt/display, offer/answer, plan/route, true encounter. Full refactor paused/discovery. Partial slices landed: 1a gaze/1b hand-brush no longer open; pre-encounter content; D-508 contact/advance gate. The offer/plan/route gate is **not** implemented. |
| 2026-12-18 | **D-460 facade cover** | A facade cover hides the act from the whole room; a kiss in plain sight is not a facade act. `[spec: D-460]` |
| 2026-12-21 | **D-521/D-523 facade-scoped cover** | The facade contact act writes a `cover`/`cover-change` with `scope: 'facade'`, so the open encounter stays Facade instead of collapsing to Brief. This is an in-encounter patch; it is not an encounter trigger. |
| 2026-12-21 | **D-524 touch initiator** | Other-initiated touch variants made initiator-authoritative (his hands on her); wife-initiated variants her hand on him. Content/test fix. |
| 2026-12-21 | **D-525/D-526 watch-stance attempt** | An unrequested watch-stance change was attempted and then **reverted** at the operator's direction. The watch entry was misnumbered D-525 (D-525 is the husband-reference speech axis); **D-526 records the revert**. The current code is back to the baseline watch behavior. |

**Current tree state at this document.** D-521/D-523 (facade-scoped cover bridge/scope) and D-524 (touch initiator) remain in the tree; the D-525/D-526 watch-stance change is reverted. No code, content or pack change has been made for this design.

**Recent sessions that exposed the problem**

- Session `1077f996-82f0-49e9-ac07-cab203457b37`: the pair are in the living-room; step 5 other-initiated touch opens the scene; `cover {kind: sofa, scope: facade}`; step 6 wife's oral; `publicfacade.pretends` fails `together(wife, husband)` (the `hides-knows` fact was present from the step-3 display). `[journal]`
- Session `4eec4d96-a1f8-47dd-ad76-d41a03889c2b`: the display witness response was `thrills` (voyeurism), saw/knew, but wrote no `hides-knows`/`watched`/`noticed`; `SituationKnowledge` therefore read Unaware; the acts opened with no watcher, and `publicfacade.pretends` failed both `together` and `hides-knows` `[journal]`. The `thrills` knowledge gap is a separate open issue.
- The original goal — **two touches in a row** — is partly the D-442 granularity issue: the 1c–1g acts are still separate one-act storylets; the target is one combined making-out beat, not five stopped gestures `[spec: D-442 §6/§7/§9]`.

---

## 4. Current engine: the mismatch

### 4.1 Current precedence

`ActSituationDerivation` returns four kinds in this order `[code: ActSituationDerivation.cs]`:

1. **Brief** — a `cover` is in force, or she has `slipped-away`;
2. **Private** — the place is at/above the private row's floor and **nobody else is present** (the pair only);
3. **Facade** — her **husband is present**;
4. **Open** — everything else.

The derivation inputs are `CoverInForce`, `SlippedAway`, `LocationPrivacy`, `NobodyElsePresent`, `HusbandPresent` `[code: ActSituationDerivation.Facts]`.

**D-549 update (2026-12-24, implemented):** the live derivation also reads the encounter frame's
`Public+Covered` axes via the required `ActSituationFacts.PublicCovered`; a Public+Covered encounter derives
`Facade` even when the husband is concealed and the pair have not written their cover fact yet, while Brief/Private
keep precedence. The frozen frame continues to own budget/finish; the plan's brief carries those frame values on
both open and opening beats. `DramaStepOrchestrator` resolves the opening pending frame before the live kind/brief.
`[code: ActSituationDerivation, DramaStepPlanner.SceneSituationFacts, DramaStepOrchestrator.BuildSceneBrief]`

### 4.2 Current authored cells

The four rows carry fixed policy `[code: content/drama/ActSituation/]` and `[spec: ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md]`:

| Kind | Act budget | Finish | Current meaning |
|---|---:|---|---|
| Brief | 2 | allowed | cover in force or slipped-away / short window |
| Private | 3 | allowed | private place, pair alone |
| Facade | 2 | allowed | husband present, covert in company |
| Open | **0** | **not allowed** | public, no cover, no husband; **contact only, cannot carry an act record or finish** `[code: content/drama/ActSituation/actsituation.open.md]` |

### 4.3 What that gets wrong against the operator's outcomes

| Current behavior | Operator expectation |
|---|---|
| Brief is a kind from cover/slip | Brief is **Time**; a private may be brief, some time, or long. |
| Facade is a kind from the husband's presence | Facade is **Public + Covered**; the husband may be one of the audience, a known watcher, or absent. Public/Covered is decided by the setting and the act's concealment, not by him. |
| Private means “only the pair” | Private is a **closed circle**; the husband may be a participant, a known watcher, or a third participant without the husband may be inside. |
| Open is the fallback, contact-only, 0/no finish | **Public + Exposed** is exhibitionism; the model must be able to give it a budget, allowed acts and finish when those acts exist. It is not a contact-only definition. |
| The Open row says it cannot carry an act record or finish | The model still needs to **flow** to encounters with a budget, allowed acts and finish; the engine should determine those dynamically. |
| Hidden observers are a visibility input | The pair think they are alone/Private; a hidden observer is known to the engine but does not flip the setting. A **known** watcher is inside the circle. |

The current engine also **opens on the first `intimacy-step`** (`ActRungs.OpensEncounter` excludes only 1a/1b; `SceneBoundary` opens on the first such step). D-441's acceptance/plan/slip gate is not implemented `[code: ActRungs.cs; SceneBoundary.cs; spec: D-441]`. The touch opening an encounter is therefore a separate but adjacent open problem, not solved by renaming the kinds.

---

## 5. Target model

### 5.1 Axes

| Axis | Values | Meaning |
|---|---|---|
| **Setting** | **Private / Public** | Private = no outsider can see them / they believe they are alone; the inner circle is closed. Public = outsiders are present and mutually visible. |
| **Exposure** | **Covered / Exposed** (Public only) | Covered = the audience can see the pair but not the act in the concealed area (Facade). Exposed = the act itself is visible (exhibitionism). |
| **Company** | Structured summary of `EncounterParticipantSet`: `OtherManCount` (`1..N`), `HusbandRole` (`Absent \| Outsider \| KnownWatcher \| Participant`), `ThirdParticipants` | Who is inside the known inner circle (participants & known watchers). A threesome or 1–N shared scene without the husband is a `Company`, not a different setting. **Hidden observers are NOT part of `Company`** — they live in a strictly separate engine-only `ObserverContext` so they can never leak into `Setting` or the pair's `ActorView` (D-317/D-526). |
| **Time / Opportunity** | Brief / Some / Long | How much time is available. Drives the budget. Not a setting. |
| **Origin** | Spontaneous / Planned | Spontaneous = the setting already exists. Planned = they arrange/seek a private or concealed spot. Separate from Setting/Time. |

### 5.2 Definitions that must stay stable

- **Private is a closed circle, not a count of two.** The pair, the husband as participant, a known watcher, or a third participant can be inside; no outsider can see them. The pair may believe they are alone; an undetected hidden observer does not change the pair's Private setting, but the engine may know and use it for risk/watchers.
- **Public means the pair are mutually visible with outsiders.** The act can still be Covered: the audience sees them at the table/counter, not what happens in the concealed area. If the act is visible, the exposure is Exposed.
- **The husband is Company, not the definition of Public.** His presence as a known watcher or participant does not make a closed circle Public. He can also be an outsider/public audience member.
- **Time is not a setting.** A Private encounter can be Brief, Some or Long; Public+Covered can be Brief, Some or Long. Cover/slip no longer decide Brief.
- **Spontaneous/Planned does not decide Setting/Exposure.** It describes how the encounter came to be; the trigger gate (D-441) is a separate design.

### 5.3 Old-to-new mapping

| Old kind | Target treatment |
|---|---|
| **Brief** | Not a setting. Brief is a **Time/Opportunity** band. |
| **Private** | Remains **Setting = Private**, but Company may include the husband participant, known watcher, or a third participant. |
| **Facade** | **Public + Covered**. Facade becomes an exposure/setting combination, not a separate visibility kind. |
| **Open** | **Public + Exposed** (exhibitionism) in the model. The old `Open` 0/no-finish/contact-only policy must not define Public; it was a policy fallback, not a visibility definition. |

### 5.4 Concrete derivation (aligned with D-527 reviewed master plan §5.2–§5.3)

Inputs describe the encounter's **visible/known inner circle**, the visible outsiders, the setting, the exposure, the
available time, and the origin — never `HusbandPresent` as a visibility switch and never `CoverInForce`/`SlippedAway`
as setting/time definitions. **Hidden observers are strictly separated into an engine-only `ObserverContext`** so they
never appear inside `Company`, `Setting`, or the pair's `ActorView` (D-317/D-526).

```text
Inner circle     = Wife + Active/Finished OtherMen (1..MaxOtherMen) + Husband (only if Participant or KnownWatcher) + ThirdParticipants
Visible outsiders = agents at SceneLocationId NOT in InnerCircle AND NOT Concealed (includes uninvolved principal other men!)
ObserverContext  = [ENGINE-ONLY] concealed agents at SceneLocationId perceiving >= 1 participant (NEVER inside Company or Setting)

Setting  = Private if VisibleOutsiders is empty (see DQ-10 on optional privacyFloor); Public if VisibleOutsiders is non-empty
Exposure = None (when Private); Covered (Public + single shared CoverZone hiding contact from ALL VisibleOutsiders, or active participant-set cover fact); Exposed (Public + act visible to outsiders)
Company  = structured summary of EncounterParticipantSet: { OtherManCount: 1..N, HusbandRole: Absent|Outsider|KnownWatcher|Participant, HasAdditionalParticipants }
Time     = Brief | Some | Long from authored EngineSettings.Encounter.TimeBandMatrix(ScenarioEnvironment.Opportunity, LocationDefinition.Opportunity) + live window facts
Origin   = Planned iff preceded since last scene close by an engine planning/route/arrangement fact (secret-meeting, world.commit.a-private-room, brief.slip-away, offer-answered accepted, or formal accept+route); else Spontaneous
```

**Critical `[code]` cover-check correction (D-527 review, `ISSUES.md` I-40 / I-43 / I-44):**
- `RoomGraph.ReadFacadeForAudience` (`[code: RoomGraph.cs:212-238]`) currently checks each audience role independently (Zone A hiding from husband + Zone B hiding from guests falsely passes). Under `Public + Covered`, all visible outsiders MUST be occluded by **one shared `CoverZone`** (returning the worst sightline on that shared zone), and uninvolved principal other men MUST be included in visible outsiders (`[code: StoryletSelector.cs:3355]`).
- `ConcealmentState.InForce` (`[code: Concealment.cs:111-165]`) must carry participant-set `cover` groups so two other men sharing cover with the wife do not overwrite `byAgent[wife]`.

### 5.5 Expected outcomes

| Situation | Inner Circle | Visible Outsiders | ObserverContext (engine-only) | Setting | Company | Exposure | Time | Origin |
|---|---|---|---|---|---|---|---|---|
| Hotel room, wife + other | Wife, Man A | none | none | Private | `1 OM, Husband=Absent` | None | Brief/Some/Long | Spontaneous/Planned |
| Same, husband joins | Wife, Man A, Husband | none | none | Private | `1 OM, Husband=Participant` | None | any | any |
| Same, husband knows and watches | Wife, Man A, Husband | none | none | Private | `1 OM, Husband=KnownWatcher` | None | any | any |
| Private room + 2 other men, no husband | Wife, Man A, Man B | none | none | Private | `2 OM, Husband=Absent` | None | any | any |
| Private room + hidden observer they don't know | Wife, Man A | none | Husband (hidden) | Private (their belief) | `1 OM, Husband=Absent` | None | any | any |
| Public couch/booth, 1 man + uninvolved 2nd man + husband | Wife, Man A | Husband, Guests, Man B | none | Public | `1 OM, Husband=Outsider` | **Covered** (1 shared zone) | any | any |
| Public couch/booth, **2 other men joined**, act hidden | Wife, Man A, Man B | Husband, Guests | none | Public | `2 OM, Husband=Outsider` | **Covered** (1 shared zone) | any | any |
| Public table/counter, act visible | Wife, Man A (+ B) | Husband, Guests | none | Public | `1..N OM` | **Exposed** | any | any |
| Public beach, sex visible (future exhibitionism) | Wife, Man A (+ B) | Outsiders | none | Public | `1..N OM` | **Exposed** | any | any |

The husband can be an outsider in any Public row; he is never a separate setting. A known watcher/participant in a Private row is inside the closed circle.

---

## 6. Encounter flow and dynamic policy

The operator's requirement is still an encounter with a **budget**, **allowed acts**, and **finish**. Removing the four kinds and retiring `ActBudgetPolicyPacket.DefaultSelector` (`[code: ActBudgetPolicyTable.cs:148-181]`, which is hard-wired 1:1 and only varied on D-462's deleted `StartRungMode`) replaces static tables with an authored, UI-edited **`EncounterPolicy`** catalog resolved dynamically by `EncounterPolicyResolver`.

### 6.1 Flow

```text
derive EncounterAxes (Setting / Exposure / Company / Time / Origin) + EncounterParticipantSet
        ↓
EncounterPolicyResolver.Resolve (authored EncounterPolicy rules: axis match + optional CEL when + unique priority; 0 or tied matches -> DRAMA-CFG-002)
  • actBudget + defaultActBudgetCost
  • finishAllowed + finishPolicy (SingleFinishEnds | AllActiveMenMustFinish | MinFinishes)
  • allowedContactModes (SingleMan | Sequential | Simultaneous)
  • routePolicy (CurrentOnly | RouteIfNeeded | RouteRequired) + privacyFloor + maxExposureTier
  • allowMidEncounterJoin + allowPartialDepartureContinuation
        ↓
pre-pick EncounterLegalityEvaluator (exposure, shared-zone cover, route promotion BEFORE manager pick)
        ↓
act beats (1 landed step = budgetCost units, NEVER reset on mid-scene axis change)
  -> finish (per FinishPolicy; per-finisher release vs encounter-end release)
  -> resolve -> (watcher return) -> wife return -> post-encounter
```

*(Note: `StartRungMode` is omitted here because D-462 deleted `StartRungRanking` from selection `[code: StoryletSelector.cs:1456]`.)*

### 6.2 Budget

- **Driven dynamically by `EncounterPolicy`** over `(Setting, Exposure, Time, Company)` — not cover/husband and not `DefaultSelector`.
- Recommended unit (DQ-2): one **landed intimate-act step** spends `storylet.budgetCost` (authored `1` for ordinary acts), counted by `EncounterBudgetAccountant` against the encounter's `SceneNumber` across successor frames — eliminating the live-kind `ActsLandedInKind` vs frozen `frame.ActBudget` disagreement (`[code: DramaStepOrchestrator.cs:4256-4345]`).

### 6.3 Allowed acts

Allowed acts are evaluated **pre-pick** by `EncounterLegalityEvaluator` as the intersection of:

1. **Setting/Exposure** — Private: inner-circle acts passing live `ExposurePolicy` (`undressLimit`, `WalkIn`/lock, traffic, actor risk); Public+Covered: only acts whose contact family fits **one shared `CoverZone`** hiding from **all** visible outsiders; Public+Exposed: acts authored with `publicContact == Open` (future exhibition content). Un-hostable acts with a valid route promote the route producer **before** `AgentDirector` proposes (retiring post-pick `ResolveExposureSelection`, `[code: DramaStepOrchestrator.cs:7498]`).
2. **Company & Dynamic Binding** — `EncounterBinder` binds semantic pool roles (`other`, `other2`, `AllCurrent`) over active encounter participants (`EncounterParticipantSet`) rather than cast order. Hidden observers stay in `ObserverContext` and never become participants.
3. **State & Per-Target Consent** — `AdvanceMatrix` (independent per-target willingness via authored `EngineSettings.advanceResponse`, per-viewer `DisplayResponseMap` debt), hard boundaries, and authored CEL preconditions.

### 6.4 Finish

- Controlled by `EncounterPolicy.FinishAllowed` + `EncounterPolicy.FinishPolicy` (`SingleFinishEnds | AllActiveMenMustFinish | MinFinishes`) rather than a per-kind boolean.
- `FinishMoveSelector.ForState` and `FinishSelectionPolicy.WifeHeat` read the **specific bound finishing man** (fixing the first-cast-man bug `[code: FinishMoveSelector.cs:157; FinishSelectionPolicy.cs:46]`) with UI-backed thresholds (`EngineSettings.finish`).
- `PostCrossing.Release` splits per-finisher release (finishing man cools immediately) from encounter-end release (wife/husband full release when `FinishPolicy` closes the scene).

### 6.5 Freeze and successor frames on material change

- Resolve the policy at encounter open and freeze it onto `EncounterFrame` v2 (`schemaVersion: 2`, `MaterialChangeSeq: 0`).
- On a material change (committed route, `encounter-joined`, `encounter-left`, or live Setting/Exposure/Time shift), append a successor `encounter-frame` (`MaterialChangeSeq + 1`) with the re-resolved remaining budget/finish policy while **preserving `EncounterId`/`SceneNumber` and committed `ActsLanded`**. (Confirmed in DQ-10.)

---

## 7. Decisions confirmed by the operator

1. The two settings are **Private** and **Public** (Facade is not the second setting; the old word may be wrong).
2. **Private** = they are alone or think they are alone; a closed circle. **Public** = they can see others and others can see them.
3. **Private may include the husband** as a threesome participant or a known watcher.
4. A **threesome can happen without the husband**.
5. **Public + Covered** is the “footsies under the table / lower touch behind the counter” case: the audience can see the pair but not the act in the concealed area.
6. **Public + Exposed** is true exhibitionism (e.g. a public beach). The model must not prohibit it; acts may be authored later.
7. A Private encounter may be **Brief, Some time or Long**.
8. Encounters may be **Spontaneous or Planned**.
9. Encounters still need a **budget**, **allowed acts** and **finish**; the engine should determine the budget and finish **dynamically**.

## 8. Operator decision queue (RULED 2026-12-21; see D-527 §6 answer key + `DECISIONS.md`)

The queue below is retained as the design's original option/open-question rationale. Its operative answers are the
operator rulings in `DECISIONS.md` and the answer key at the top of
[DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md §6](./DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md#6-consolidated-decision-queue-dq-1dq-13--ruled-2026-12-21),
not any "recommendation" listed here.

All open decisions are consolidated in the single Decision Queue in
[DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md §6](./DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md#6-consolidated-decision-queue-dq-1dq-13--all-open-design-gaps)
and the exhaustive 132-cell policy coverage matrix lives in
[d527-handoffs/01-ENCOUNTER-IDENTITY-FRAME-AND-POLICY.md](./d527-handoffs/01-ENCOUNTER-IDENTITY-FRAME-AND-POLICY.md):

- **DQ-1:** `maxOtherMen` ceiling & per-scenario scope.
- **DQ-2:** Budget unit (landed intimate-act step × authored `budgetCost`) & initial `EncounterPolicy` matrix.
- **DQ-3:** Shared-encounter `FinishPolicy` (`SingleFinishEnds` / `AllActiveMenMustFinish` / `MinFinishes`).
- **DQ-4:** Mid-encounter joining consent rule (wife + joining man + optional existing-men consent flag).
- **DQ-5:** Shared encounter frame vs simultaneous pair frames.
- **DQ-6:** Initial multi-man content scope (engine N, acceptance validated on 1/2/3 men).
- **DQ-7:** Old v1 sessions (replay-only + `DRAMA-MIG-001`) & uninvolved men during post-encounter window.
- **DQ-8:** Retaining `other`/`other2` as semantic pool slot names vs renaming all 503 storylets.
- **DQ-9:** Men-touching-each-other as content/opt-in boundary + `CoverZone.maxCoveredParticipants`.
- **DQ-10:** `Private` setting rule (`VisibleOutsiders == 0` vs also `privacyFloor`) & successor-frame re-resolution on material change.
- **DQ-11:** `ArcRecognizer`/`DramaState.Arcs` drift & D-209 cooldown timers.
- **DQ-12:** D-514 `Belief.Evidence` + `watch.confront` `what` in Phase 5; keeping D-442 pre-encounter merge separate.
- **DQ-13:** Missing-policy fail-fast posture (`DRAMA-CFG-002` + V-015), `Public+Covered+Husband=Participant` disposition, and `FallbackScanner` false-positive refinement alongside Bucket-1/2 fixes.

*(Naming note: `ActSituation` is retired as runtime policy key in favor of `EncounterAxes` (`Setting`, `Exposure`, `Company`, `TimeBand`, `Origin`) + `EncounterPolicy`, avoiding all "open scene" vs `Public + Exposed` ambiguity!)*

## 9. Out of scope for this document

- The D-441/D-442 offer/acceptance/plan/route gate and the combined making-out beat (1c–1g granularity, still paused in discovery; DQ-12).
- The watch-stance behavior (D-526 revert; baseline preserved).
- Any code, content, pack, DB, or session change. This is design only.

## 10. Next step

1. Product decisions are complete: **DQ-1..DQ-13 + D-209 ruled 2026-12-21**. Use the answer key in
   [DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md §6](./DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md#6-consolidated-decision-queue-dq-1dq-13--ruled-2026-12-21)
   and `DECISIONS.md`; no recommendation in this draft is an operator ruling.
2. Append the operator's rulings to `DECISIONS.md` (append-only; never invented in advance).
3. Request an explicit **go** for Phase 0 (`EngineSchemaVersion`, `DRAMA-MIG-001`, retry deadlock fix, strict journal JSON diagnostics, Bucket-1/2 no-fallback cleanup), then execute Phases 1–8 sequentially with per-phase approvals and targeted tests.
