# D-552 — operator observations: pre-encounter pacing, flirts/displays, and beat budget

**Status:** NOTES ONLY — open operator observations; **no implementation, no code/content/pack change** in this pass.
Backlog **D-552**. Related: D-551 (facade take-cover opening), D-549 (old Open/0 vs Public+Covered), D-545
(acceptance owed), D-550 (catch precondition), D-546 (parked design), D-441/D-442 closed, D-447 accepted-advance.

**Operator observations (verbatim).** "My overall obersvatsios, take notes of these do not start making changes yet,
the first encounter started to quick, should be more flirt, word events, low rung facade covers, before encounter.
After first encounter the flirts shoould be less likely, the higher displays and flashes are the womens offer, the man
in proposition or move to facade area to see if she follows, the beat budget does not appear to make logical sense
base on what the spec says, short encounters for risk is high, when discovery is lowere the beat budget should be
higher."

## 1. First encounter started too quickly

**What the session shows [journal: 21984a4b].** The first encounter opens at **step 5** with
`act.touch.clothed.other`; before it there are only step 3 `display.kneel.unaware` and step 4 `om.proposition`
(formal offer + secret meeting). There is no run of flirts/word events, and no low-rung facade cover before the first
true act. The plan at step 5 is `actKind facade` with the long-couch cover; the trigger is the act itself.
[plan/render steps 3-5]

**Observation.** The operator wants more **flirt / word events / low-rung facade covers** before the first encounter,
not the current display → formal proposition → act opening. This overlaps D-551 (facade take-cover opening must be a
wife/other move like a flirt) and the D-549 old Open problem: the pre-encounter sequence is currently too thin.

**Open design questions (later).** What counts as a "low rung facade cover" (which rungs/acts, if any, should be
pre-encounter)? Is this manager/phase weighting, content additions, or both? How does it coexist with D-447's
accepted-advance path and the closed D-441/D-442 gate? No rule is proposed here.

## 2. After the first encounter: flirts less likely; higher displays/flashes are the woman's offer; the man's proposition or move to the facade area tests the follow

**What the session shows [journal: 21984a4b].** After the first encounter: steps 18-19 are card-post-encounter beats;
step 20 `husband.watchful`; steps 22-23 are `display.pretends` (deniable) and `om.leading-question` (overture); step 24
is the watcher take; step 25 opens the second act. There is no formal `om.proposition` after the first encounter, no
higher display/flash used as the woman's offer, and no "man moves to the facade area to see whether she follows" beat;
the second encounter is D-549's old Open/0 plan. [plan/facts/render steps 18-26]

**Observation.** After the first encounter the operator wants:

- ordinary **flirts to be less likely**;
- **higher displays and flashes** to be the woman's offer;
- the man to make a **proposition or move to the facade area** to see whether she follows.

This is a post-first-encounter progression/tendency/content expectation. It is not a request for a new universal gate;
D-441/D-442 remain closed and D-447 accepted-advance remains the rule. It intersects D-551 (the facade area/take-cover)
and D-549 (the old Open path must not swallow the public/facade sequence).

## 3. Beat budget does not appear to make logical sense

**What the current content says [content].** The encounter-policy `actBudget` follows the `Time` label and
shared/one-man count, not a direct risk/discovery axis:

- `policy.private.brief.one` 2, `private.brief.shared` 3
- `policy.private.some.one` 3, `private.some.shared` 4
- `policy.private.long.one` 5, `private.long.shared` 6
- `policy.public.covered.brief` 2, `public.covered.extended` 3
- `policy.public.covered.husband-joins` 2
- `policy.public.exposed.exhibition` 2 (all times)

**What the session shows [journal].** The first encounter's frame is
`policy.public.covered.brief` (Public/Covered/Brief, `actBudget: 2`) and after the route becomes
`policy.private.long.one` (Private/Long, `actBudget: 5`); the encounter played five act beats before the finish.
The second encounter opens `policy.public.covered.brief` (budget 2), routes to `policy.private.long.one` (budget 5),
and finishes under that policy. [frames/facts steps 5-12 and 25-31]

**Observation.** The operator expects **short encounters when risk is high** and **higher beat budgets when discovery is
lower**. The current policy table maps budgets primarily through the `Time` label (Brief/Some/Long) and the
one/shared count, with no explicit risk/discovery budget term. The exact spec mapping needs a design pass; the
observation is recorded, not resolved.

**Open design questions (later).** Should `actBudget` be a function of risk/discovery (with Time as a separate axis),
or should the `Time` label be derived from them? Which policy rows and budgets change? How do public/covered vs
private, one-man vs shared, and the D-527 policy table relate? No budget change is made now.

## Status

**No changes implemented.** This is a notes-only entry for a later design pass. D-551 (facade take-cover) and D-549
(old Open) remain open; D-545 acceptance remains owed; D-550's pack 2.0.2 content fix is separate and already applied;
D-546 is parked (D-548). Session `21984a4b` remains the evidence.

---

## 4. Feasibility analysis — how these observations map to the existing engine (added 2026-12-24; analysis only, no implementation)

**Scope.** This section answers: can the three observations be reached with the engine as it is, by data/content/policy,
without a new engine behaviour? It re-reads the live decision path and session `21984a4b`. Nothing below is a ruling;
values and flow choices marked **proposed** need the operator's decision. D-441/D-442 stay closed; D-447's
accepted-advance remains the rule; D-551 (take-cover) and D-549 (old Open) remain dependencies.

**Short answer.** Almost all of it is data-reachable, but not through the authored "interest" numbers: the live
agent-directed pick is decided by `AgentPolicy`'s role/goal/tag alignment, not by storylet `interest`/`salience`.
So "more/less likely" can be done by eligibility state (`preconditions`, tags, cooldowns) or by changing the existing
manager; it cannot be done by editing the interest formulas. The encounter budget can be re-authored by risk/discovery
likelihood using the six existing policy axes, but the numeric place `EncounterRisk`/traffic/attentiveness is **not**
a policy input and using it would be an engine extension, not data.

### 4.1 Correct the §3 evidence before designing on it

[journal: session `21984a4b-eaa6-42d6-8e58-824f09414942`]

| | first encounter `enc:5:1` | second encounter `enc:25:2` |
|---|---|---|
| opening frame | step 5 `policy.public.covered.brief`, `actBudget: 2` | step 25 same |
| successor frame | step 6 `policy.private.some.one`, `actBudget: 3`, `hot-tub` | step 27 `policy.private.long.one`, `actBudget: 5`, `bunkie-one` |
| landed `intimacy-step` steps | steps 5 (`1f`), 8 (`6b`), 9 (`6b`) = **3** | steps 25 (`1g`), 26 (`1g`), 28 (`1c`), 29 (`1c`), 30 (`6a`) = **5** |
| finish | step 10 | step 31 |

So the first encounter did **not** route to `policy.private.long.one` and did **not** play five act beats; the
five-beat private-long case is the second encounter. The policy table behaved as authored in both. The budget
observation is therefore a question about the **policy design**, not a mismatch between the table and the runtime.
`actBudget` counts landed Engine `intimacy-step` steps (weighted by authored `budgetCost`), not every beat or the
finish; the finish is promoted once the budget is exhausted, and a material-change successor preserves `ActsLanded`
[code: `EncounterBudgetAccountant`; handoff 01 §4].

### 4.2 The load-bearing fact: what actually picks the live beat

- The app sets `AgentDirected = true` [code: `DramaSessionService.PlayStepAsync`]. The planner runs
  `DramaStepPlanner.PlanStep` → `Direct` → `AgentDirector.Decide` → `AgentPolicy.Propose`; `TurnScheduler.Next`
  plays the highest-utility proposal whose agent has not acted this round; the planner then re-selects that exact
  storylet, and the pick is law [code: `DramaStepPlanner.Direct/PlanStep`; `AgentDirector.Decide`;
  `TurnScheduler.Next`].
- `AgentPolicy` utility = goal alignment × urgency × feasibility × manager bias × continuation preference
  [code: `AgentPolicy.Propose`]. Alignment is a role/goal/tag switch with fixed coefficients: the wife's act `0.90`,
  the other man's act `1.10` with an accepted advance/open act and `0.15` otherwise, an approach
  (`agenda:pursue`/`agenda:opportunity`) `0.85`, the wife's display `0.70 + 0.30 × exhibitionism/100` (settings,
  max 1.0), attention-seeking `0.70`, conceal `0.60` [code: `AgentPolicy.Alignment`/`DisplayAlignment`; pack
  `EngineSettings.director`].
- The authored storylet `interest`/`salience` is **not** a term of that utility for non-acts; it only gates
  `Salience > 0`, and for acts it gives a 0.95–1.0 ratio among acts [code: `AgentPolicy.Propose`]. Therefore
  `CrossingUtility` (D-283 ×0.35 courtship / ×1.5 direct and invitations) and the scene thread's 3× continuation
  multiplier, which scale interest/salience, do **not** change the live agent-directed pick; the thread's
  **exclusion** does [code: `StoryletSelector.ApplyCrossingBias`; `SceneThread.ContinueInterestMultiplier`;
  `AgentPolicy.Propose`].
- Consequences: content weight edits are inert for the pick. Data can control the **menu**: `preconditions`
  (state/CEL facts), tags (which alignment class a beat falls in), cooldowns, and the seeded tiebreak among
  equal-utility candidates. The one-reaction round can exclude a higher proposal (D-445; session step 4). If the
  operator wants authored weights (e.g. `CrossingUtility`) to decide the live pick, that is a **design change to the
  existing agent policy**, not a data edit; it would also touch the act-vs-display balance protected by D-522.

### 4.3 Observation 1 — the first encounter started too quickly

**What happened** [journal: steps 3-5; code: `AgentPolicy`, `SceneThread`, `AcceptedAdvanceGate`].

| step | pick | why |
|---|---|---|
| 3 | wife `display.kneel.unaware` (0.97543) | exhibitionism-driven display alignment; the other man's best (`act.hand-brush.other`, 0.85) is a `content:flirt` beat, not a ladder act; display-answered `taken`; a display answer is not an accepted advance (D-508/D-516), so he owes his own overture |
| 4 | other `om.proposition` (0.85) | the wife's `display.bend.daring` (0.97543) was **round-excluded** (she acted at step 3 — D-445/one-reaction round); his top proposal is 0.85, a tie among `agenda:pursue` beats (flirt/leading-question/proposition/etc.) resolved by the seeded tiebreak; the formal answer is engine `accept` |
| 5 | other `act.touch.clothed.other` (0.9438) | the step-4 formal accept lifts his ladder-act alignment to 1.10; the escalation thread started at step 4, so the thread record excludes the exposure/display family (`thread:escalation`); his act beats the wife's `act.touch.clothed` (0.799425); the act opens `enc:5:1` |

The speed is the existing accepted-advance + one-reaction round + escalation thread + act preference — not a missing
gate.

**Data-reachable path (no new engine behaviour):**

1. **Put the formal offer behind a landed word/desire state.** `om.proposition` (`advance:formal`) currently has only
   `present`/`together` preconditions. `om.flirt` writes `courted` on its landing branch; `om.leading-question` writes
   `desire-spoken`; `wife.flirt` writes `wife-desire-other`; `wife.leading-question` writes `desire-spoken`
   [content: those storylets]. A state precondition on `om.proposition` (and `wife.proposition`) requiring the
   relevant landed fact (e.g. `exists(fact('courted', {a: other, b: wife}))` or `exists(fact('desire-spoken', ...))`)
   keeps the formal offer out until a word event has landed. The man's approach beats then fill the pre-encounter
   beats; the round/cooldowns/tiebreak decide which. This is a **state predicate on a specific storylet**, not a
   stage/cursor/counter (I-18) and not the closed A+B universal gate; D-447 remains. Do not use a `count(...) >= N`
   script to force "N flirts".
2. **If a risk-tolerant wife can still open early with her own act**, add the same state predicate to the opening act
   rows. Her act alignment is 0.90 × feasibility, so she can outbid the man's 0.85 approach depending on her
   risk-tolerance; the current session's 0.799 < 0.85 made her lose. This is a per-storylet content choice, not a
   universal gate.
3. **The display is already the early offer; the thread ends exposure when his escalation starts.** D-188 makes the
   display an exposure thread and the man's pursuit/escalation its resolution; while escalation is live, displays
   are excluded. That is why the wife's high display at step 5 could not play. Data can choose what his escalation
   response is (e.g. require the proposition only after a word fact); it cannot make a display play during the
   escalation thread, give the woman two beats in a row, or script a number of flirts. Those are thread/round/agent
   policy decisions.
4. **Low-rung facade covers** are the D-551 gap. The existing facade content requires a husband present and
   cover/at-table/attentiveness conditions (`publicfacade.under-cover`/`slip-aside`/`pretends`), an open scene
   (`frame.cover.take`), or an `intimacy-step` (`cover.pair.take`) [content]. A pre-encounter content beat can use the
   existing `cover`/`cover-change`/`set(concealment)` effects and, importantly, write `scope: 'facade'` so the open
   encounter is not turned into Brief (D-523) and tag itself into the desired thread family (`content:flirt` is
   classified Escalation before the conceal rules; `agenda:conceal` would be Conceal and be excluded under a live
   escalation thread) [code: `SceneThread.TagRules`; `FacadeCover`]. What is engine-side is which room-cover zone hides
   the pair and the D-545 placement clause; today only a facade contact act receives that clause. So content can add
   the take-cover move; "the pair are placed at the authored cover zone" remains D-545/D-551 contract work (existing
   engine clauses, not a new subsystem). Do not hard-code a zone kind the room graph does not carry.

### 4.4 Observation 2 — after the first encounter

**Flirts less likely.**

- D-283 already specifies the intent: after the pair has `crossed`, the other man's courtship moves keep existing at
  ×0.35 interest and direct moves/her invitations gain ×1.5, as a multiplier on authored interest
  [code: `CrossingUtility`; `StoryletSelector.ApplyCrossingBias`]. Per §4.2 that multiplier does not reach the
  agent-directed pick; the flirts' own `not exists(intimacy-step)` interest bonus is likewise inert. In the session
  the post-first-encounter `om.leading-question` at step 23 (0.85) tied with `om.proposition` (0.85); nothing made
  flirts less likely [journal].
- **Data-only options** (stronger than "less likely"): gate selected flirt/overture beats on history state —
  `not exists(fact('crossed', ...))` or, for "after the first encounter", `not exists(fact('scene-close',
  {a: wife, b: other}))`. Cooldowns can reduce frequency but are not conditional. Removing the `agenda:pursue`/
  `agenda:opportunity` tags lowers alignment, but also before the first encounter (wrong for observation 1).
  There is no data weight that makes them *less* likely only after the first encounter.
- **If "less likely" must remain a weight**, the existing mechanism is the D-283 crossing multiplier; making it
  affect the live pick is a design/code decision on `AgentPolicy` (not new data). Also decide the boundary:
  `crossed` is written at first genital contact (inside an encounter); `scene-close` is the encounter end. Use the
  one the operator means.
- The display-answer debt sequence (D-508/D-515/D-516/D-520) already makes her display the offer and his own
  overture the answer; that part needs no new behaviour.

**Higher displays/flashes as the woman's offer.**

- The chain is content state: `displayed` facts carry `what`/`deniability`; `flash.*` require
  `count(displayed deniable) >= 1` and a safe audience; `display.pretends` requires a plain display and
  `hides-knows`/attentiveness; `upskirt.showpussy` requires a prior upskirt [content: `display.*`]. At step 22 the
  session had only the step-3 plain `kneel.unaware`; the flashes were still ineligible and the tiebreak chose
  `display.pretends` from the eligible display tie [journal step 22 eligibility; step 23 round exclusion].
- All displays have the same alignment/urgency/feasibility, so the director cannot prefer a higher display over a
  lower one; the seeded tiebreak is uniform among eligible displays [code: `AgentPolicy.Alignment`; tiebreak in
  `AgentPolicy.Propose`]. To make "higher" the offer, content must make the lower ones ineligible in that state
  (state preconditions, or adjust the existing display-chain progression). True preference among displays is the
  same weight gap as flirts.
- Do not retag displays as acts to win alignment: their advance kind (`display`), response debt and exposure thread
  depend on `content:display`/`displayed` [code: `AdvanceResponse.KindOf`; `DisplayResponseState`].

**The man's proposition or move to the facade area.**

- `om.proposition` exists as the formal offer; its `advance-started` effect is recognised by
  `DisplayResponseState.WritesAdvanceStarted`, so it clears the display debt and is an allowed answer while the debt
  is owed [code: `DisplayResponseState.WritesAdvanceStarted`; `StoryletSelector.IsDisplayResponseOverture`;
  `AgentDirector` `MayAnswerDisplayResponse`].
- A new content overture can do the same: `fact('advance-started', {a: other, b: wife, kind: 'overture', ...})` is
  recognised by the same predicate. The man's "move to the facade area" can be a new content storylet using the
  existing `move('other', '<locationId>')` effect (literal place id) plus a state fact; the existing
  `wife.follow-him` follows him when `not together` and `dyad(wife, other).attraction >= 40`, or a new same-room
  follow storylet can read the fact [content: `wife.follow-him.md`; code: `CelEffects.ApplyMove`]. This is
  content/data; the engine already resolves the resulting movement/facts.
- Limit: the engine has **locations**, not sub-room positions. "The facade area" as a cover zone inside the same
  room is not a location; `move` to the same place is a no-op and `wife.follow-him` requires `not together`. A content
  beat can narrate the move and write a fact, and a same-room follow beat can be authored, but no position state is
  recorded. If the operator wants the engine to record/place them at the authored cover zone, that is D-551/D-545
  contract work (existing engine clauses), not content alone.

### 4.5 Observation 3 — the beat budget

**How it is chosen and counted.**

- `EncounterAxes`: Setting (Private iff there are no visible outsiders), Exposure (Covered if a room/shared cover
  hides from the visible audience), HusbandRole, Time (the narrowed place/environment `OpportunityBand`; `Open`
  folds into `Long`), Origin (Spontaneous/Planned), OtherManBand [code: `EncounterAxesDerivation.Derive`;
  `EncounterAxes.Time`]. `EncounterPolicyResolver.Resolve` matches those six axes and takes the single highest
  priority; the row's one `actBudget` freezes on the frame; a material change appends a successor frame with the
  same encounter and preserved `ActsLanded` (DQ-10b; handoff 01 §4) [code: `EncounterPolicyResolver`;
  `EncounterPolicyContext`; `SceneBoundary`].
- The policy match has **no** place id, no numeric risk/discovery, no traffic/discretion/attentiveness, no CEL;
  priority only chooses among rows matching the six axes [code: `Payloads/EncounterPolicy.cs`;
  `EncounterPolicyMatch.Matches`]. `LocationDefinition.EncounterRisk` (D-263: what being caught there costs) is read
  by `AffairPlacement` for the private destination ranking, not by the policy [code: `AffairPlacement`]. The
  place/environment `opportunity` is the Time source and also drives scene urgency/pace in `SceneBriefBuilder`
  [code: `SceneBriefBuilder`]; do not edit it as a risk proxy without a ruling.
- The ten rows cover 132/132 reachable cells; `EncounterPolicyResolverTests` asserts per-row budgets, finish, route
  and floor, and V-015 rejects gaps/ties [code/tests]. Budget unit = distinct landed Engine `intimacy-step` steps
  weighted by `participantSpec.budgetCost`; the finish is promoted at exhaustion, not counted as an act
  [code: `EncounterBudgetAccountant`; intent "Escalation is the state"].

**Data-only path (no new behaviour).** Re-author the ten `content/drama/EncounterPolicy/*.md` rows' `actBudget`
values so the budget is risk/discovery-first over the **existing** axes (Setting/Exposure/HusbandRole are the
discovery-likelihood inputs; Time is opportunity; Origin is planning; OtherManBand is the all-men-finish count).
Split a merged row when a husband role should differ (e.g. a higher-priority row for `husbandRoles: ["Outsider"]`),
or change the row's match; the resolver already supports either [code: `EncounterPolicyResolver.Resolve`]. Then
update `EncounterPolicyResolverTests`' expected table, re-pack/seed, and take a new session (sessions pin the policy
versions; changed content does not enter a pinned session). Keep the shared rows' all-men-finish budget constraint.
This is a values ruling, not code. A risk-first shape proposed for discussion (values are **not** ruled):

- Public + Exposed: short at every Time (currently 2).
- Public + Covered + visible husband (Outsider): cap short at every Time (currently Brief 2 / Some+Long 3).
- Public + Covered + Absent/KnownWatcher or Husband participant: short; the operator may allow a slightly higher
  tier than the visible-husband case if the difference is wanted.
- Private: the existing opportunity-based progression (Brief 2 / Some 3 / Long 5; shared 3/4/6) is the
  low-discovery, longer case. Whether `public.covered.extended = 3` may exceed `private.brief = 2` is the exact
  cross-time question the operator should rule; a strict risk cap would keep every public row at 2.

**What is not data-only.**

- A budget that reads the **numeric** `EncounterRisk`, traffic/discretion, visible-outsider count/attentiveness or
  any discovery quantity beyond the six axes needs a new match input (`EncounterAxes`/`EncounterPolicyMatch`/row
  schema/V-015/tests). That is an extension of the existing resolver, not a content edit, and is the only way to
  implement the literal "budget by risk/discovery" if that is the meaning. Clarify the meaning first. A higher
  priority row cannot read risk today; it only narrows the same six axes.
- The observed 2→5 growth is the designed material-change successor (public-covered-brief 2 → route →
  private-long 5): moving to a lower-discovery private place re-resolves to a longer budget. If the operator wants
  the high-risk opening to cap the whole encounter, that changes DQ-10b's successor rule or the private budgets (a
  design change), not a data mismatch. The first encounter's 2→3 is the same rule with a `some` destination.
- A new "risk" policy axis would multiply the 132-cell coverage and needs its own authored rows and tests; it is a
  new behaviour, not data.

### 4.6 Data-only vs engine-work matrix

| requirement | data-only with existing mechanisms | needs a change to existing engine/design | needs a new subsystem/axis |
|---|---|---|---|
| more flirts/word events before the first encounter | state preconditions on the formal offer and (if needed) opening acts; cooldowns; content tags | display during escalation, woman two-beat run, true weight | — |
| low-rung facade covers before the encounter | new content take-cover using `cover`/`cover-change`/concealment and `scope: 'facade'`; D-551 flow | placement at the authored cover zone (D-545 clause) | sub-room cover-zone position, if required |
| flirts less likely after the first encounter | history-state preconditions (`crossed`/`scene-close`); cooldown; tag changes | apply existing D-283 `CrossingUtility`/interest to the live agent pick | — |
| higher display/flash as the offer | display-chain state/precondition changes; gate lower displays | preference among tied displays | — |
| man's proposition / move to the facade area | `om.proposition`; new overture content (`advance-started`, `move`/fact); existing follow | — | real sub-room position, if required |
| budget by risk/discovery | re-author row values; split by existing axes; preserve the material successor | — | numeric risk/discovery match axis |

### 4.7 Decisions needed (blocking; no values chosen)

1. **Budget meaning.** Is "risk/discovery" the existing visibility/cover/husband axes (data-only re-author of the ten
   rows) or the numeric `EncounterRisk`/traffic/attentiveness (needs a new match input)? If the latter, approve an
   extension of `EncounterAxes`/`EncounterPolicyMatch` or keep the budget on the axes.
2. **"Flirts less likely" after the first encounter.** Accept a content gate (ineligible after the fact) or approve
   using the existing D-283 crossing weight in the live agent pick (changes the act/display balance; D-522)? And is
   "after the first encounter" `crossed` (first genital contact) or `scene-close` (the encounter end)?
3. **First-encounter pacing.** Approve state preconditions on the formal offer (and, if needed, opening acts)
   without restoring D-441/D-442 or a universal gate. The "more" must be state-driven (no counters/stages).
4. **D-551 flow.** Does the take-cover itself open the encounter or precede it; does it set the authored zone or a
   generic cover; wife/other mirrors; what thread class; and must the engine place the pair at the authored zone
   (D-545 contract)?
5. **Budget table.** Which risk ordering/values; whether every public row is capped at 2; whether `public.covered.
   extended = 3` may exceed `private.brief = 2`; whether material-change expansion (2→5) is desired.
6. **Evidence correction.** Accept §4.1 (first encounter `private.some.one` 3, three acts; second `private.long.one`
   5, five acts) as the baseline for the budget ruling.

**Superseded by §5/§6 (2026-12-24):** 1 and 5 are closed by the budget withdrawal; 2 is `crossed`; 3 is the
no-gates/no-counters constraint (the §4.3 state-precondition proposal is not approved); 4 has the D-551 direction in
§5; 6 is a documentation correction and needs no operator decision. New open decision: the §6.4 weight route vs
gates vs a new band preference.

### 4.8 Verification plan once a data design is ruled

- Content-only: bump the pack/seed; take **one** new session; read the journal for (a) the first encounter sequence
  (display → word flirts → formal offer → act), (b) the post-first-encounter cycle (higher display → proposition or
  facade move → follow/act), (c) frames/budgets matching the re-authored cells, (d) no new gates and D-447/D-441/
  D-442/D-508/D-516/D-520 unchanged. Run the targeted content/pack tests and, if the policy values change,
  `EncounterPolicyResolverTests` + V-015. The harness stays opt-in; one session only unless the operator asks.
- If any engine change is approved, it needs its own design doc + targeted tests + a new session; none is proposed
  for implementation here.

**Status:** analysis only; no code/content/pack change. D-552 remains notes/open; D-551, D-549 open; D-545 acceptance
owed; D-546 parked.

---

## 5. Operator clarifications (2026-12-24) — rulings recorded

**Budget observation withdrawn.** Operator: "you said budget was fine i just misintrepeted it." The budget table and
the 2→3 / 2→5 frames are as designed; no budget change. §4.1 is a documentation correction only; the budget
observation in §3 and decisions 1 and 5 in §4.7 are closed. (The operator did not follow §4.1 — "I done know what you
are talking avout"; no decision is needed from them. It only corrects the note's step numbers.)

**Boundary.** Operator: "i think crossed." Use the per-pair `crossed` fact (written at first genital contact; D-283
PostCrossing) as "after the first encounter" for the flirt/weight change, not `scene-close` [code: `PostCrossing`].

**No new gates or counters / fit the existing design (scope resolved 2026-12-24).** Operator: "whatever is needed
without new gates or counters", then "I do not want new layers or mechanisms or rewriting, i do not want this change
request to break other things becuse i am asking for it i want it to fit into the system that is already designed."
Recorded reading: **existing content state preconditions are allowed** (they are the state-gate mechanism the
content already uses — "the acts are the menu, the state opens them"); **no new gate/counter type, no new layer, no
manager rewrite**, and the change must preserve what is already decided (D-447; D-462's menu with no band order;
D-522 act-vs-display; D-508/D-516/D-520; D-441/D-442 closed). The broad "make the live manager honour all authored
interest" proposal in §6.4 is therefore **not in scope as a rewrite**. The only candidate engine touch is the
already-designed D-283 `CrossingUtility` being applied to its named sets (if that is not judged a rewrite); otherwise
use existing content preconditions, the existing display chain, and existing settings only. If this reading is wrong,
say so.

**D-551 take-cover flow.** Operator: take-cover "should preceed it" (the encounter) and "yes it places the pair at the
covered zone, or one goes to zone it is the offer with a gaze, or a 'come over here I want to show you something',
'lets grab a drink', eg lets get cover." Recorded direction: the take-cover / come-to-the-zone move is the
pre-encounter offer; the following act opens the encounter; the pair are placed at the authored cover zone; the offer
can be a gaze or a spoken invitation. D-551's remaining handoff questions (one or both move, the exact cover fact,
thread class, mirrors, naming) are design work; the D-545 placement clause is the existing contract place that must
apply.

**Display escalation means the deliberate variants, not `.unaware`.** Operator: "display flash panties, display show
ass, show pussy escalations not unaware (does unaware mean she does not know what she is displaying?)"
Answer: yes — the `.unaware` register is that **she does not register the display / does not intend it as an offer**
(incidental, attention elsewhere; the title/description/contract say she does not notice or arrange it). It does not
mean "she does not know he is looking." [content: `display.kneel.unaware.md`, `display.upskirt.unaware.md`,
`display.bend.unaware.md`]
The unaware variants' **interest** formulas use low attentiveness/intoxication, but their **preconditions do not**
[content]. The live manager ignores interest (§4.2), so an attentive/sober wife can select an unaware display exactly
like a deliberate one. That is the data defect: the unaware register is not enforced.
Deliberate mapping proposed (not ruled): panties → `display.upskirt`/`display.upskirt.daring`; ass →
`display.bend`/`display.bend.daring` or `display.flash.ass`; pussy → `display.flash.pussy` or
`display.upskirt.showpussy`; the neckline/kneel line → `display.kneel`/`display.kneel.daring` [content].
**"Lowest?"** Within the **upskirt** family the `.unaware` variant is the lowest exposure: it shows only the bare
inside of her thigh, no panties; the base `display.upskirt` is the panty flash, `.daring` holds the panties, and
`.showpussy` is bare pussy [content: `display.upskirt.unaware.md`, `display.upskirt.md`,
`display.upskirt.daring.md`, `display.upskirt.showpussy.md`]. `display.flash.pussy` is a different family —
explicit nudity, unmistakable, bare pussy — and is above the plain/deniable panty/ass shows; it is not a rung of
the upskirt chain [content: `display.flash.pussy.md`]. The display `intensityBand` is 1–3 for these and does not
rank them [content]; the order is content metadata/preconditions, and the live manager currently ties them all.
Repair without a new gate mechanism: put the unaware state (attentiveness/intoxication) into the unaware variants'
existing preconditions so the register only fires when she is actually inattentive/intoxicated; and/or make the live
manager honour the authored interest so the deliberate variants can be weighted. The values are authoring decisions.
All displays tie in the current manager, so a "higher" deliberate display is chosen only when the lower/unaware ones
are ineligible in that state or the manager weights them.

## 6. New observation — the second encounter's act sequence (2026-12-24)

**Operator.** "i guess i am expecting second steps 25, 26, 28, 29, 30 to not by kiss, kiss, grind, oral, oral, more like
kiss, oral, pen 1, pen2 , pen 3." The journal order at those steps is `act.grind.through-cloth.other`,
`act.grind.through-cloth.hungry`, `act.kiss`, `act.kiss.other.hungry`, `act.oral.mutual` [journal: session `21984a4b`
steps 25/26/28/29/30]. The expectation is the escalation kiss → oral → penetrative (three penetrative variants), not
the low/repeating mix.

### 6.1 What the journal shows [journal; plan `agentDirection` utilities]

- Step 28: wife `act.kiss` **0.75177927** vs other `act.penetrative.pounding` **0.66066**; her kiss wins.
- Step 29: wife `act.kiss.hungry` 1.099209375 is round-excluded (she acted at 28); other `act.kiss.other.hungry`
  **0.9084075** wins. Its base is 0.66066; 0.66066 × 1.375 = 0.9084075. The 1.375 is the existing
  `OpenActContinuation` 1.25 × `RegisterContinuation` 1.10 continuation preference, not a rung rule
  [code: `AgentPolicy.Propose`; `EngineSettings.director.maxOpenActContinuationBeats = 1`].
- Step 30: wife `act.oral.mutual` **0.799425** vs other `act.penetrative.bent-over` **0.66066**; her oral wins.

So: (a) the same-act kiss repeat is the existing continuation preference; (b) the lower acts winning over the man's
penetrative are the agents' own proposals/utilities (the wife's own-pleasure acts outrank the man's pursue-sex acts
by urgency/feasibility/role), not a rung gate; (c) the engine has **no** band/position order: D-462 removed the
ladder as the selection model ("no act is ordered ... or preferred for a higher code"); `LadderPolicy` now only
refuses an act after a terminal finish; D-518 removed the exact-open-act/register preference and D-519 restored the
continuation preference [code: `LadderPolicy`; `AgentPolicy`; D-462/D-518/D-519]. The authored act `interest` is
still not in the live utility (§4.2), so content cannot currently tune the order.

### 6.2 Existing content/settings changes (fit the designed system)

- `EngineSettings.director.maxOpenActContinuationBeats = 0` removes the same-act/register continuation (the ×1.375
  at step 29) [code: `AgentPolicy.Propose`; `EngineSettings.director`]. It is an existing persisted setting. It stops
  the repeat but does not itself prefer penetrative.
- The act rows' **existing state preconditions** are the designed "state opens the acts" mechanism; tuning them is
  content, not a new layer. However, making lower acts ineligible after higher ones or requiring a prior lower act is
  an ordering rule/counter and would rebuild the ladder D-462 removed — do not use that to force kiss→oral→pen.
- A legal higher act winning over a lower one has no existing data weight in the live manager; the authored
  `interest` is ignored (§4.2). The scoped existing-rule option is §6.4; a broad manager rewrite is out of scope.

### 6.3 What does not fit the existing design (needs an operator design ruling, not this request)

- A strict kiss → oral → penetrative order (and different penetrative positions) is a **rung/band preference**.
  D-462 explicitly removed it; restoring it is a design change. Under the current scope (no new layers/mechanisms/
  rewriting, no new gates/counters) it will not be added.
- The same applies to a strict deliberate-display order (panties → ass → pussy): all displays tie today. Existing
  state preconditions can make lower/unaware variants ineligible in the attended state (existing mechanism), and
  the display chain can require prior facts; a true preference among tied deliberate variants needs a weight or a
  design change.

### 6.4 Existing weight design vs the no-rewrite scope

The storylets carry authored `interest` (CEL) and D-283 defines `CrossingUtility`; the agent-directed manager
(`AgentPolicy.Propose`) does not read them (§4.2). The broad option — make the live utility honour all authored
interest — would change the act/display/approach balance that D-522/D-462 protect and is a **manager rewrite**; the
operator's scope ("I do not want new layers or mechanisms or rewriting … I want it to fit into the system that is
already designed") rules it out. Two scoped options remain:

1. **Existing-rule, scoped (requires explicit approval; may still be judged a rewrite):** apply the already-designed
   D-283 `CrossingUtility` multiplier to its named storylet sets (`om.flirt`/`pursue`/`leading-question`/`proposition`
   ×0.35; direct moves and her invitations ×1.5) in the live utility only, not a general interest rewrite. This makes
   the after-`crossed` "flirts less likely / direct moves more likely" work exactly as D-283 specifies, with
   regression tests around D-522/D-462. If the operator considers this a rewrite, do not do it.
2. **Content/preconditions only (the current scope):** use existing state preconditions for the first-encounter
   pacing (the formal offer waits on a landed state fact) and for the unaware display's attention/intoxication
   state; use the existing display chain and `maxOpenActContinuationBeats = 0`. For "flirts less likely after
   `crossed`" the content-only lever is a precondition that makes the named flirts ineligible after `crossed` — that
   is an existing gate, binary, and stronger than "less likely". The action order cannot be forced; the acts remain
   the menu.

**Status after the scope ruling:** budget withdrawn; boundary `crossed`; **existing content state preconditions are
allowed, no new gate/counter type, no new layer, no manager rewrite**; take-cover precedes and places the pair at
the covered zone; the display offer is the deliberate variants, with the unaware register's state enforced through
its existing preconditions (and/or the scoped D-283 option if approved); the act sequence is a new open observation
that does not fit the designed menu/order model without a D-462 design change — under this scope only the existing
`maxOpenActContinuationBeats = 0` and existing state preconditions will be used, not a forced band order. No
implementation yet; D-551 and D-549 remain open.

**Decision now needed:** (a) confirm the reading that existing content state preconditions are allowed and no new
mechanism/layer/rewrite is wanted; (b) choose the after-`crossed` flirt path: content precondition (ineligible after
`crossed`, no engine change) or the scoped existing D-283 `CrossingUtility` application; (c) confirm that the act
order is not forced (accept the menu + `maxOpenActContinuationBeats = 0`), since a strict order would be a D-462
design change.

## Scope note (2026-12-24)

This is a **future feature request, notes only, not implemented**. Do not use its proposed beats ("more flirt/word events/low-rung facade covers before the first encounter"; "after the first encounter flirts less likely, higher displays/flashes are the woman's offer, the man in proposition or move to the facade area") to classify current sessions or current implemented choices (`om.flirt`, encounter pacing, display order). D-553 is the separate actual defect: a Covert watcher near-discovery closes the pair's encounter.

## 7. Finalized design (2026-12-25, operator rulings; no implementation)

The decisions in §4.7/§6.4 are closed; full item rulings and exact id lists are in `DRAMA-BACKLOG.md` D-554/D-555/D-556. Summary:

- **D-554 (pre-first-encounter pacing).** Two landed word beats before the first act on a fresh pair: a landed flirt (`courted` or `wife-desire-other`) AND a landed `desire-spoken`, bypassed by `crossed` (seeded at genesis for history dyads). Existing CEL precondition on `om.proposition`, `wife.proposition`, the 148 one-on-one ladder acts (every `ladder`-tagged `act.*` except the two `act.group.*` rows), and `om.touch` (1f; it would otherwise bypass the beats). Not gated: `fling.first-time`, `affair.meets-again`, `group.*`/`collect.*`, the 16 non-ladder `act.gaze*`/`act.hand-brush*` flirts. The display-clearing overture (D-508) is unchanged; a display answer alone does not satisfy the gate.
- **D-555 (post-`crossed` fade).** Apply the existing D-283 `CrossingUtility` to the live agent utility per crossed pair (carry the multiplier on `EligibilityCandidate` like `ArenaBias` → `AgentCandidate` → multiply the utility in `AgentPolicy.Propose`) — not a content precondition. Courtship x0.35 adds the wife mirror + the 16 non-ladder flirts; direct x1.5 unchanged; invitations x1.5 adds the 17 deliberate `display.*` (not the three wife-unaware variants) + `wife.performs-for-him`. Facade display beats out of this pass. **No display-debt exemption**: the fade applies to the three debt-answering overtures too; a low-drive man's non-response is his answer and the D-508 debt stays owed (contact blocked; night continues non-contact). **Display raises his drive**: add `need.sexual +4` / `drive.pursuit +2` to the display family's other-man effects (matching values for the +2-arousal facade display beats and `display.multi-viewer`), so the display itself motivates the answer.
- **D-556 (deliberate display escalation + `.unaware`).** The three wife-unaware variants get the existing wife-state precondition (low attentiveness or high intoxication; thresholds to author); `display.unaware` is the husband-inattentive display and stays as is. The deliberate variants are the woman's offer and the D-555 invitation set.

**Status:** design finalized and implemented at source + tests (2026-12-25): `PreEncounterPacingContentTests` (4/4), the D-555 `CrossingUtility`/`AgentPolicy` tests, pack `drama-core@2.0.3` (979 entries; `drama-seed` upgraded=177 skippedOperatorEdited=2 unchanged=800). Content-namespace sweep at HEAD baseline 75 failed / 807 passed / 82 skipped / 964; after the change 75 failed / 811 passed / 82 skipped / 968 (the same 46 pre-existing failing methods, the 4 new tests passing). **Rebuild/restart + one new operator session per item are the acceptance.** Full item rulings and implementation notes: `DRAMA-BACKLOG.md` D-554/D-555/D-556; DECISIONS.md and VERIFICATION-LOG 2026-12-25. The HOLISTIC page re-stamp is appended (2026-12-25).