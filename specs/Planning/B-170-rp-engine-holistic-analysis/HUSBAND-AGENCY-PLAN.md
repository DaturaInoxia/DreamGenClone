# Husband Agency — the husband's perception, motives, and beats in the encounter (plan)

**Status:** APPROVED + IMPLEMENTED + REMEDIATED (operator rulings 2026-12-31, see §9.3; implementation 2026-12-31, pack `drama-core@2.0.47`). Slices 1–5 and 3b landed; the audit gaps IG-01..IG-14 in `D-621-IMPLEMENTATION-GAPS.md` are remediated. Agent decisions for the unruled settings/mapping and remediation are append-only in `DECISIONS.md` (D-621b/c/d/e/f/g, operator-vetoable) per D-621a. See the implementation status at the end of §15. No app publish/restart was performed.
**Backlog id:** D-621 (filed 2026-12-31 in `DRAMA-BACKLOG.md`).
**Session evidence:** `75d271ec-8fdb-4571-ba9f-1e53feb1e30a` (The Party `a3f6e87d-a6b0-4161-9888-efec7db35039`), Running,
head 11 at the last read, pack `drama-core@2.0.44` — the observer husband; and `0bafd771-8d0a-4cec-9ba1-733885069fec`
(The Party), head 9, pack `drama-core@2.0.44` — the `husband.caring` + `sexself.swinger` husband with a `wife.devoted` +
`sexself.swinger` wife and an `om.dominant` + `sexself.sharing` other man (second evidence, §12.1).
**Notes:** [75d271ec-beat-by-beat-notes.md](../../../artifacts/analysis/75d271ec-beat-by-beat-notes.md);
[0bafd771-beat-by-beat-notes.md](../../../artifacts/analysis/0bafd771-beat-by-beat-notes.md).
**Authority:** the session journal, the pinned content and the code are the evidence; every claim is tagged
`[journal]`, `[code]` or `[inference]`; the proposed design is `[proposal]`.

**Related documents:** `DECISIONS.md`; `DRAMA-ENGINE-INTENT.md`; `ENCOUNTER-ENGINE-REFERENCE.md`;
`ENCOUNTER-ACT-SELECTION-ORDER-COOLDOWN-SPEC.md`;
[WATCHER-HUSBAND-PATH-PLAN.md](WATCHER-HUSBAND-PATH-PLAN.md);
[D572-HUSBAND-PERMISSION-PLAN.md](D572-HUSBAND-PERMISSION-PLAN.md);
[D-613-HUSBAND-ALIGNMENT-SCALING-PLAN.md](D-613-HUSBAND-ALIGNMENT-SCALING-PLAN.md);
[D-618-REASON-EVALUATION-FIX-PROPOSAL.md](D-618-REASON-EVALUATION-FIX-PROPOSAL.md);
[D592-DISPLAY-WITNESS-AWARENESS-PLAN.md](D592-DISPLAY-WITNESS-AWARENESS-PLAN.md);
[D-604-PUBLIC-PROSE-KNOWLEDGE-BOUNDARY-INVESTIGATION-AND-PLAN.md](D-604-PUBLIC-PROSE-KNOWLEDGE-BOUNDARY-INVESTIGATION-AND-PLAN.md);
[DRAMA-VENUE-FIT-PLAN.md](DRAMA-VENUE-FIT-PLAN.md); `CHARACTER-DRIVEN-OUTCOMES-PLAN.md`.

---

## 0. Operator concepts (verbatim, 2026-12-31)

1. > "in this session the husband is observant, i want him to have observed all of the beats in this session … it is not
   > just a watched or observe story beat, so far the husband is not any factor or has not noticed his wife flirting,
   > getting concealed, doing concealed acts, then leaving the house, only until the follow them but it no explanation
   > of seeing them leave, the wife leaving etc big ending story engine gap, what do you think should be done?"
2. > "this makes sense for when the husband is observant but what about when he is oblivious, or in between"
3. > "the follow is already gated the oblivious will not follow currently the issue currently is he follows as a rule,
   > not because he noticed other man leave then the wife also leave, also the wife leaves with no explanation or concern
   > if the husband, also he just 'knows' where they went in the follow … during an encounter or even pre encounter the
   > husband does not play beats, how can the oblivious husband interupt? how can the voyuer husband facilitate? or
   > encourage? he is locked out"
4. > "if he is a voyeur he may facilitate because he want to watch it is his own internal goal, he may aslo facilitate
   > becuase of his compersion (he want her to be happy and satisfied) but does not want to watch."
5. > "what would that have looked like in this session … also is this approach along with the 'Make the husband's
   > perception a plan-time witness decision on every beat where he is present' approach?"

**Code-verification correction (2026-12-31, see §13 G1):** `[code]` The earlier note accepted that
`conceal.watcher.follow*` is already disposition-gated. Direct verification of
`content/drama/Storylet/conceal.watcher.follow.md`, `conceal.watcher.follow.hunting.md`,
`conceal.watcher.follow.ashamed.md`, and `StoryletSelector.ApplyWatcherFollowReservation` shows **no disposition gate
exists on any of the three follow variants** (intention is `affect.tension >= 0`; preconditions read only presence,
`not hidden(husband)`, `not colocated`, `together`, `intimacy-step`, and open scene). Before D-608, `follow` required
`hidden(husband)` and therefore inherited `conceal.watcher.take`'s `disposition.voyeurism >= 45`; D-608 flipped that
to `not hidden(husband)` and inadvertently removed the indirect gate. Restoring an explicit watching-motive gate +
no-watch exclusion on `conceal.watcher.follow*` is therefore required (see §9 Ruling R1 and §13 G1).

---

## 1. The gap in one paragraph

The engine can decide that the husband is in the room and even write observation facts about him, but the husband is
not a first-class **perceiving** presence on most beats and has no **beat** at the seams of an encounter. In `75d271ec`
the only beats where he was a factor were `husband.watchful` (step 3) and the display witness (step 4); steps 5-9
rendered only the wife and the other man even when the engine wrote `observed-interaction` (step 5), the pair's
departure was authored to be hidden and left no cue (step 9), and the follow (step 10) was triggered by a relocation
plus an intimacy step, not by his seeing the other man leave and then the wife. In the encounter itself the husband's
facilitator and interrupt beats exist in content but are shut out by the open-act rule and by disposition/moment gates.
The result is a man who is either absent from the page or teleported into the climax, and an encounter in which his
agency (interrupt, facilitate, encourage, watch, confront, join) cannot play.

---

## 2. What the session shows

### 2.1 The beat table (journal)

| step | beat | husband's position | husband facts | read |
|---|---|---|---|---|
| 1 | `drama.prologue` | rendered (guest-room) | none | private couple setup |
| 2 | `world.join-the-party` | rendered | `courted` (Prose/Public) by the other man; **no `observed-interaction`** | the hand-hold and the too-long compliment happen in front of him, unrecorded as an observation |
| 3 | `husband.watchful` | rendered | `noticed {a: husband, b: wife}` (Engine/Private) | the watchful beat works: he sees the bag buzz and her glance |
| 4 | `display.bend` | rendered by DisplayWitness | `display-response` (sees/knows/pretends), `hides-knows`, `displayed{deniability: deniable}` | he sees the display and pretends; the page shows him watching |
| 5 | `om.public-banter` | **not rendered** (positions = wife + other) | `observed-interaction` (heard/courted) | engine says he heard; the page says he "never turned his head" |
| 6 | `cover.pair.take` | **not rendered** | `cover` (sideboard), `encounter-frame` husbandRole Outsider, `scene-open` | the pair take cover; no husband observation |
| 7 | `act.touch.clothed.other` | **not rendered** | `intimacy-step 1f`, `act-in-progress` | first covered act |
| 8 | `act.touch.clothed` | **not rendered** | `intimacy-step 1f` | second covered act |
| 9 | `world.commit.a-private-room` | **not rendered** | `cover-change how:left`; frame `policy.private.long.one`, husbandRole Absent | pair slip to bunkies; **no departure cue** |
| 10 | `conceal.watcher.follow` | only husband renders | `concealed{dark}`, `both-absent`, `gathered`, `secret-voyeur-watch`, `moved{garden}` | he finds them; the plan's destination is `bunkies` |
| 11 | `act.oral.her` | husband renders as `WatcherPov` | `watch-response {pretend, drive: voyeurism}`, `hides-knows`, `intimacy-step 5a` | the watcher lane works once he is there |

`[journal: DramaSteps/DramaFacts/DramaStateSnapshots for 75d271ec]`

Husband's genesis/head dimensions `[journal]`: attentiveness 76.02 -> 81.02, perceptiveness 89.14 -> 91.14,
discretion 51.97, voyeurism 76.72, jealousy 41.25, assertiveness 50.01, encouragement 44.94, compersion 63.70,
humiliation 17.09; `husband-attentive` genesis fact. The values fall inside the `husband.observer` preset ranges
(attentiveness 75-95, perceptiveness 75-95, voyeurism 70-90, compersion 55-72, encouragement 25-45)
`[inference; content/drama/CharacterPreset/husband.observer.md]`; he is not an oblivious husband (attentiveness 0-20,
perceptiveness 0-20, voyeurism 0-15).

### 2.2 The defects, tagged

- **D1 — the husband's observation is not carried on ordinary public beats.** Step 5 commits `observed-interaction`
  (heard), but the plan renders only the wife and the other man and the page has him "never turned his head"
  `[journal]`. The observation fact exists in the journal; it is not in the scene.
- **D2 — the first overt flirt was not grounded as observation.** Step 2's hand-hold (`courted`, Prose/Public) was
  made with the husband standing there, but `DiscoveryObservation` writes `observed-interaction` only for tagged
  public interactions (step 5's `om.public-banter`), and `world.join-the-party` is not tagged
  `[journal; code: DiscoveryObservation]`.
- **D3 — the observation family is locked after `hides-knows`.** Step 4's `pretends` writes `hides-knows`; at steps
  9 and 10 `husband.look-for-wife` and `husband.hears-something` failed **only** on `fact:hides-knows`
  `[journal]`. The unaware variants are deliberately gated at `attentiveness <= 39` (`display.unaware`) or `<= 45`
  (`publicfacade.*`); `display.pretends` could not fire because the step-4 display was `deniable`, not `plain`;
  `publicfacade.pretends` needs cover/at-table/together and did not fit. After one display, the observant husband has
  no eligible ongoing-watch beat. `[code: display.unaware/publicfacade.* preconditions]`
- **D4 — the departure is authored to be invisible and writes no cue.** `world.commit.a-private-room` says
  "keep the transition hidden or unnoticed" and writes only `joined-activity` + `scene-beat`
  `[code: content/drama/Storylet/world.commit.a-private-room.md:9,16; journal]`. The page says "Nobody watched us come
  out" `[journal]`. No `slipped-away`/`overheard` exists.
- **D5 — the follow has no perception/cue trigger and its destination is not knowledge-derived.** The
  `conceal.watcher.follow*` precondition is `not hidden(husband) + not colocated(husband, wife) + together(wife,
  other) + intimacy-step + open scene`; it reads no observation `[code: content/drama/Storylet/conceal.watcher.follow.md:17]`.
  `conceal.watcher.trail` needs `slipped-away`/`overheard` and was ineligible; the follow was eligible and
  `ApplyWatcherFollowReservation` force-reserves it `[journal; code: StoryletSelector.cs:5919-5957]`. Its effect is
  `move_to(husband, wife)` and the plan's place is supplied (`bunkies`) — he "knows" where they went.
- **D6 — the wife leaves with no alibi or concern for the husband.** The step-9 page has her whisper "Nobody watched us
  come out" and goes; there is no cover story, no handling of Ken's attention `[journal; code: the world.commit
  contract]`.
- **D7 — the husband is locked out of his own beats.** Pre-encounter, several husband beats were eligible at step 5
  (`husband.encourage`, `couple-time`, `check-in`, `watchful`, `settle-in`, ... interest 7-17), but step 6 the live
  escalation thread excluded the social ones with `thread:escalation` `[journal]`. In the open encounter, at step 7
  `facilitate.look-away*` and `stay-the-night` were eligible (interest 26-39) but lost the draw to the act; at step 8
  they failed `encounter:the-open-act-owns-the-beat`; at step 9 `scene:route-out` `[journal]`.
  `ApplyLadderOwnsTheOpenAct` (D-363, "THE OPEN ENCOUNTER OWNS EVERY BEAT") zeroes every non-ladder eligible candidate
  except act/finish, `watch.*`, concealment and relocation `[code: StoryletSelector.cs:2111-2257]`.
- **D8 — the facilitator gates read one dimension, not the motive.** Every `facilitate.*` storylet carries its
  encouragement threshold as the **intention predicate** too (`look-away` >= 35, `give-the-room` >= 50,
  `encourage-him` >= 55, `arrange-to-watch` >= 45, `ask-for-it` >= 60, `retire-early` >= 45, `stay-the-night` >= 40)
  `[code: facilitate.*.md intention]`. Ken's encouragement is 44.94, so only `look-away` (and `stay-the-night`, 40)
  pass the intention; `arrange-to-watch`'s intention fails by 0.06 `[journal; code]`. The compersion motive
  (`compersion` 63.70) opens nothing by itself. Only `arrange-to-watch` reads voyeurism — and its **precondition also
  requires `offer-answered{answer: accepted}`** (the open stag consent chain), so it is not the covert voyeur beat:
  the session committed no `offer-answered`/`accepted`/`encouragement-known` facts `[journal]`. There is therefore no
  covert "arrange to watch" facilitator storylet at all; the covert voyeur has only `give-the-room`/`look-away` (which
  say nothing about watching and are encouragement-gated) plus the separate `conceal.watcher.*` lane.

### 2.3 Why (root causes)

1. **The witness is a display-only pass.** `DisplayWitness` resolves perception -> knowledge -> response and adds the
   husband's render position only on display beats; the other public beats have no witness decision and no observer
   clause. `observed-interaction` can be written about him without being rendered for him.
2. **The observation model is storylet-tag dependent.** Only tagged public exchanges qualify; the step-2 courtship did
   not.
3. **The knowledge gates are binary and event-blind.** `hides-knows` (the operator's "pretends") disables the
   first-notice family for the rest of the session; the "unaware" variants require low attentiveness (`<= 39` /
   `<= 45`); the "pretends" display needs a `plain` prior display. The spectrum has no middle.
4. **The open-act rule is right for the pair and too broad for the husband.** D-363 stopped a real failure
   (`facilitate.look-away` took step 12 mid-act and the world moved the pair); the rule now also removes the husband's
   legitimate seams (encounter open/transition/return), and the pre-encounter thread excludes him.
5. **The facilitator's reason is not modelled.** Encouragement is defined as "how actively he wants it to happen", not
   why; voyeurism (his own goal to watch) and compersion (her happiness, no audience need) are not read by the
   facilitator beats except `arrange-to-watch`'s voyeurism check.

---

## 3. Historic references — what exists, and what each leaves open

### 3.1 Decisions and rules

| ref | what it already does | what it leaves open for this plan |
|---|---|---|
| **D-063** claim modes + `husband-stance` | stance {a: husband, b: wife, stance, source, knownToWife}; stances include `unaware`, `suspects`, `knows-and-ignores`, `confronts`, `permits`, `passive-allow`, `prefers-not-to-know`, `watches`, `joins`, `refuses`; `HusbandStance.Current` newest-wins; knowledge ladder monotonic | `permits`/`passive-allow` have no behaviour consumer (D-572 §2.1); the stance is a state, not the beat witness; the plan must not duplicate it |
| **D-124** one monotonic stance | the stance does not go down the knowledge ladder | keep; a later observation must not need a new stance layer |
| **D-186** idle beats | `husband.look-for-wife`, `settle-in`, `drifts-off`, `hears-something` (`hears-something` writes `overheard`) | these are the search/hear beats the oblivious/in-between husband needs; their gates are the D-321/D-336 question below |
| **D-241** the watch is concurrent | a live `watch` thread never excludes an eligible ladder act; the pair's encounter continues while he watches | do not turn the watcher lane into a blocker; the husband's action must be an interlude, not a ladder rival |
| **D-271** the open stag is a different path | `stag.*` needs `encouragement-known` + `accepted`; the `stag` modifier is disposition only | the concealed watcher and the facilitated watch are not the open stag; keep the consent chain distinct |
| **D-292/D-305** discovery chain / the find is a find | `discovered` needs `what`; `look-for-wife` ends on the find, not the affair | the witness must write the right fact for what he perceived; no "discovery" from a hairpin |
| **D-313** the watcher is the husband | `conceal.watcher.*` contracts name the bound husband (no background-guest substitution) | extend the named-observer principle to the general witness |
| **D-316 / D-397 / D-487 / D-489** watcher trail | `conceal.watcher.take` (conceal) -> `watch-response` -> `watch.*`; trail is cued by `slipped-away` or `overheard`, with the repeat-cue/return rules `[code: WatcherTrailCue.cs]` | the cue-grounded sibling exists; the follow lacks the same cue (D5) and the trail's own precondition is history-based |
| **D-321 / D-325 / D-336** the D-321 gate | `husband.look-for-wife`/`hears-something` require `not exists(hides-knows)` + `not exists(watch-response)` (session `45e7a979`: a man who had watched the acts got a first-time overhear beat) | the gate must be scoped to the already-known event, not all future observation; it is a shared primitive (consumer list + tests) |
| **D-363** the open encounter owns every beat | once a ladder act is eligible, only the act/finish, `watch.*`, concealment and relocation play; `facilitate.look-away` mid-act was the named failure | preserve the core; add the husband's seam eligibility; never let a facilitator beat move the pair mid-act |
| **D-443** opening gate | an opening act/finish needs `asked` + `desire-spoken` + (`slipped-away` or `secret-meeting`); crossed/lovers-before exempt | the husband's facilitation is not an act and must not satisfy the pair's opening gate |
| **D-449 / D-502 / D-534 / D-535 / D-540 / D-601** display, facade, cover | display witness, husband in the room and not watching, the cover hides the pair from him, the covered-zone geometry, the cover's audience roles, the single move/cover pinning | keep the cover contract; the plan's "public surface" and the covered acts must stay separated (D-534); the approach/concealment/departure is the public surface |
| **D-527** policy-source | the participating cast and visible outside audience determine the policy; a hidden observer is not outside company | the husband's presence must not be counted as outsider/audience in the encounter policy (already the rule) |
| **D-572** the husband's passive permission (plan) | the stance fact and a proposed `permits`/`passive-allow` behaviour (unimplemented); the permission is not participation and not automatically watch/join | the facilitator/encouragement distinction must not collapse permission into a watch/join stance; the plan's motive layer is the "why", D-572's permission is the "may" |
| **D-580** cover family preserved | the cover/concealment family is the pair's own risk beat, preserved during an act | the husband's concealment/observation is not the pair's cover; keep the two families separate |
| **D-589** route opens an encounter | an encounter opens on its route fact (`slipped-away`/`cover`) or finish | the departure cue must not accidentally open a second encounter (D-Q8) |
| **D-592** discovery grounding and awareness | `observed-interaction` (Public, non-Genesis, wife-other interaction along an authored sightline/sound path); `om.public-banter` tagged observable; `DiscoveryGround`; `DisplayWitness` (perception/knowledge/response); `AwarenessPass` (+5/+2 noticed, +3/+1 near-discovery; caps +10/+4); `HusbandAcceptance` | reuse this as the general witness core; extend it beyond displays and beyond the one tagged storylet; make a miss explicit |
| **D-603** prose-first narration | narration scope for present participants; narrator access is not character knowledge | the witness is a decided perception fact, not a writer sentence; keep the narration/knowledge boundary |
| **D-604** public-prose / knowledge boundary (plan) | public facts leak independently of contract clauses; if the husband should notice residue it must be a decided perception outcome writing the right fact | this plan is the concrete decided-perception outcome for the husband's observation; this plan should feed D-604's workstream E |
| **D-608** the relocation preserves concealment (Q4) | `world.commit.a-private-room` becomes a generic hidden/unnoticed relocation; follow is not gated on already-hidden (Q5) | D4/D5: no cue on the hidden relocation; the follow has no trigger; the contract's "unnoticed" must become an outcome, not a hardcoded truth |
| **D-609** the follow is first after a private relocation | `ApplyWatcherFollowReservation` runs before the open-act rule, excludes the rest, and the follow cannot re-fire after scene close | the follow's timing is right; its trigger and destination are not — keep the timing, fix the cause |
| **D-613** the husband's aligned utility scales per stance | `AgentPolicy.Propose`: the husband's base scales per stance family — watching on `voyeurism`, facilitating on `max(encouragement, compersion)`, participating on `compersion`, couple/presence on `attachment`, confrontation on `max(assertiveness, humiliation)`; the operator ruled **regular mechanics, not a scheduler or a reserved slot** | the utility already reads voyeurism/compersion for some families; the *content preconditions* do not; any "beat window" must be an eligibility window, not a forced reserved slot, or it supersedes D-613 (ruling) |
| **D-618** reason evaluation | Phase 1+2 (`ReasonEvaluation` at commit) + Phase 3a (`ReasonMood` `MOTIVES` prose + genesis role bindings) live; `reason.permission` progresses from `facilitated`/`opportunity-change`; Phase 3b/3c open | fix `reason.permission` covert-facilitation leak + confrontation exit (G11) and `CatalogValidator.ValidateReasonCel` fact-arg bindings (G12); optionally add `subjectRole: "husband"` reason tracks (G13) and fold Phase 3b storylet-interest reads as Slice 3b while keeping Phase 3c deferred (G14 / R7) |
| **D-619** the silent watch + relationship context | `husband.watchful` forbids a question/accusation; engine `asked`; `lied` no target influence; `courted` role-pair; `RELATIONSHIPS` in the prompt | the witness must not turn into a question/accusation beat; the silent watch is the default response for a pretends husband |
| **D-620** route opener keeps its durable encounter id | the route opener's `scene-open` keeps the encounter id when the rung is withheld | the departure/follow path must respect the durable encounter identity |

### 3.2 Systems and plans

- **`WATCHER-HUSBAND-PATH-PLAN.md`** — the concealed watcher's five stages (take -> follow -> witness -> response ->
  render) and the separate open stag. It is the existing blueprint for the *watch* form; this plan extends it to the
  husband as a whole (public-beat witness, motive, seam moves, interrupt).
- **`DRAMA-VENUE-FIT-PLAN.md`** — **unapproved / unimplemented** (`[code]` 13 open decisions; see §13 G2). Proposes
  required venue fields `InterruptionOdds`, `DiscoveryCost`, `CoverStory`, `RouteOdds` and
  `ScenarioEnvironment.HusbandPresence` (`active` / `asleep-or-passed-out`). Slice 4 therefore decouples from D-384 via
  existing `WalkIn`/`Traffic`/`EncounterRisk` + `EngineSettings.husbandInterrupt` (Ruling R2 Option A) unless the
  operator explicitly defers Slice 4 behind D-384 (Option B). Note the name collision: `AffairPlacement.HusbandPresence`
  (CoPresent/Nearby/Elsewhere/Absent/Unknown) is the physical-proximity enum, while the proposed
  `ScenarioEnvironment.HusbandPresence` is the venue's active/asleep fact; do not name the feature "Husband Presence".
- **`D-604-PUBLIC-PROSE-KNOWLEDGE-BOUNDARY-INVESTIGATION-AND-PLAN.md`** — **unimplemented** (`[code]` investigation +
  plan only; see §13 G5). Workstreams A-E for the public-fact / knowledge boundary; this plan supplies the general
  decided-perception machinery the husband needs (from which D-604's Workstream E — residue perception — could later be
  built; E's residue scope itself remains open here) and keeps hidden witness records on `Private`/`Backstory` channels
  while Workstream A remains unbuilt.
- **`D592-DISPLAY-WITNESS-AWARENESS-PLAN.md`** — the DisplayWitness, `DiscoveryGround`, `AwarenessPass`,
  `observed-interaction` design; reuse it as the template.
- **`D-613-HUSBAND-ALIGNMENT-SCALING-PLAN.md`** — the stance-family utility map and the "regular mechanics, no
  reserved slot" ruling; the reconciliation section below is required.
- **`D-618-REASON-EVALUATION-FIX-PROPOSAL.md`** — **Phase 1+2 (engine `ReasonEvaluation`) and Phase 3a (`ReasonMood`
  `MOTIVES` prose + 2026-12-31 genesis role-bindings fix) are IMPLEMENTED; Phase 3b (storylet `interest` reads) and
  Phase 3c (`AdvanceResponse` reason term) remain OPEN** `[code]`. The live engine is role-generic (supports
  `subjectRole: "husband"` out of the box), runs at the end of `StateCommitter.Commit` after `DiscoveryObservation`,
  and directly links Husband Agency to the wife's `reason.permission` / `reason.neglect` tracks and optional
  husband-side motive tracks. Two verified D-618 gaps (G11 `reason.permission` covert-facilitation leak + missing
  confrontation exit; G12 `CatalogValidator.ValidateReasonCel` missing fact-arg bindings) and Phase 3b/3c sequencing
  are folded into §6.8, §9 R7, §13 G11–G14, and §15 below.
- **`D-572-HUSBAND-PERMISSION-PLAN.md`** — the `permits`/`passive-allow` plan and its open questions; the "why" must not
  conflate with "may".
- **`CHARACTER-DRIVEN-OUTCOMES-PLAN.md`** — the all-cast parity/variety program; this plan is a husband-side slice
  and needs a §7 session-log entry if landed.

### 3.3 Code and content anchors

- `DreamGenClone.Domain/RolePlay/Drama/Director/DisplayWitness.cs` — `Resolve`, `KnowledgeOf`, `ResponseOf`,
  `EffectsOf`; the perception/knowledge/response model to generalise.
- `DreamGenClone.Domain/RolePlay/Drama/Journal/DiscoveryObservation.cs` — `observed-interaction` writer and the
  sightline/sound grounding.
- `DreamGenClone.Domain/RolePlay/Drama/Journal/AwarenessPass.cs` — the awareness gain policy and caps.
- `DreamGenClone.Domain/RolePlay/Drama/Director/WatcherTrailCue.cs` — `slipped-away`/`overheard` cue, repeat rules.
- `DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs` — `ApplyLadderOwnsTheOpenAct` (2111-2257),
  `ApplyWatcherFollowReservation` (5919-5957), `ApplyWatcherTrailReservation` (5967-6013),
  `ApplyHusbandRotation` (3119+).
- `DreamGenClone.Domain/RolePlay/Drama/Director/AgentPolicy.cs` — the D-613 stance-family utility (facilitating =
  `max(encouragement, compersion)`, watching = `voyeurism`).
- `content/drama/Storylet/conceal.watcher.follow*.md`, `conceal.watcher.trail.md`, `world.commit.a-private-room.md`,
  `husband.look-for-wife.md`, `husband.hears-something.md`, `husband.interrupt-unaware.md`, `husband.encourage.md`,
  `facilitate.*.md`, `stag.*.md`, `cuckold.excludes-him.md`, `watch.*.md`.
- `content/drama/DimensionDefinition/agent.disposition.{encouragement,compersion,voyeurism}.md` — the dimension
  help text (`encouragement` currently says "the facilitate.* beats are gated on it").
- `content/drama/EngineSettings/engine.md` — `awareness` (+5/+2 and +3/+1; caps +10/+4) and the display settings
  (`knownAttentiveFloor` = 40).

---

## 4. The model — Husband Agency

**Husband Agency** = the husband as a perceiving and acting agent, not an unaware/aware switch. It has four axes,
all one feature:

1. **Husband Witness** — what he perceives, knows and responds to. Runs on **every** beat where he is present, is
   passive (no beat cost), and writes the facts + the page clause.
2. **Husband Motives** — why he acts: voyeurism (his own goal, he wants to watch), compersion (her happiness, no
   audience need), encouragement (the general drive/blessing), jealousy (confront/stop), discretion
   (pretend/keep-secret), compersion/assertiveness (join).
3. **Husband Moves** — what he does: watch/follow, facilitate (arrange-to-watch vs give-space), encourage/bless,
   interrupt, confront, join, keep-secret, look-for-wife/hears-something.
4. **Seams** — when a move is eligible: the encounter-lifecycle points, not every act.

And one pipeline:

```
every present beat : Witness (sees/hears/misses -> knows/explains-away -> response)
                     -> facts (observed-interaction / noticed / missed / display-response / hides-knows ...)
                     -> public observer clause (+ an optional private reaction position)

at a seam          : the husband's moves become eligible (or a venue event triggers an interrupt)
                     -> the regular proposal race / authored event (D-613)
                     -> the winning beat writes its facts / moves / opportunity / stance

while he watches   : the existing Watcher POV lane (conceal / follow / watch-response / watch.*)
```

### 4.1 Husband Witness (every present beat)

`[proposal]` One plan-time perception decision, reusing `DisplayWitness`/`DiscoveryObservation`:

- **Perception** — sees / hears / partial / misses. Inputs: perceptiveness, attentiveness, the authored sightline
  (`RoomGraph`/`FrameBands`) and sound path, the cover, distance and distraction; no preset-category gate.
  A `miss` is an explicit outcome (write engine-owned `Private`/`Backstory` `witness-response` with `missReason`, never
  overloading `FactType/missed`, see §13 G5), not the absence of a fact.
- **Knowledge** — miss / explains-away / knows (and, via `HusbandAcceptance`/awareness, suspects/evidence later).
  `knows` if he saw and is attentive enough (the existing `knownAttentiveFloor` = 40) or the beat forces it;
  otherwise explains-away. The display's miss/explains/knows model is the template.
- **Response** — misses / explains-away / pretends / thrills / does-not-care / confront-later / participate-later
  (the existing `DisplayWitness.ResponseOf` axes), plus the no-watch compersion form below.
- **Facts** — reuse `observed-interaction` (`Backstory`) for a public, non-Genesis wife-other interaction along an
  authored sightline/sound path; `witness-response` (`Private`/`Backstory`) for explicit witness outcomes/misses;
  `noticed`/`overheard` for signs and sounds; `display-response`/`hides-knows`/`knows-she-does-not` on displays. No
  writer-invented noticing; the writer gets the resolved clause.
- **Render** — the resolved outcome is always written; add the husband as a render position only when he has a
  reaction worth rendering (as DisplayWitness does) or the beat is his. **Implemented (2026-12-31, D-621k / F9):**
  `HusbandWitness.RendersObserverPosition` requires the husband to be in the beat's scene room (`InScene`: at the
  witness origin and the scene location -- not sound-adjacent, and not left at the origin of a relocation to another
  room) and the response to be renderable -- `explains-away`, `pretends`, `thrills`, `confront-later` or
  `participate-later`; `misses` (no perception), `does-not-care` (explicitly no reaction), sound-adjacent and
  origin-of-relocation-to-another-room witnesses stay non-rendered, and a non-present Scene position is never created
  (the prose-first narration requires every Scene position to be present). A same-room cover relocation keeps him
  eligible. On a renderable response `ContractBuilder.Build`
  appends him as a `Scene` position with his own private channel and the orchestrator binds him before the contract,
  mirroring the `DisplayWitness` append. For non-rendered `sees`/`hears` beats, project recent witness records into the
  husband's `SELF`/`BELIEFS` prompt view so his future writer prompts retain what he observed (§13 G5). Do not add him
  to every scene.
- **Boundary** — the witness is his; it never changes the wife's belief/risk (her risk reads only her believed
  proximity and the husband she knows) `[code: DisplayRisk; intent "The display is for the other man"]`.

The current step-2 (hand-hold) and step-5 (banter) gaps close here: the public interaction is grounded for the
observant husband and shown in the page; the miss is explicit for the oblivious one.

### 4.2 Husband Motives (why)

`[proposal]` The engine already has the dimensions; the missing thing is a gate that reads them by form:

| motive | what he wants | natural forms |
|---|---|---|
| **voyeurism** | his own goal: he wants to watch | the open-stag `facilitate.arrange-to-watch`; a covert arrange-to-watch variant, or `give-the-room` + the watcher lane (`conceal.watcher.*`, `watch.*`); `facilitate.encourage-him` (spur it so he can see) |
| **compersion** | her happiness/satisfaction; he does **not** want to watch | `facilitate.give-the-room`, `look-away`, `retire-early`; a give-space, no-watch stance |
| **encouragement** | the general drive/blessing/permission | `husband.encourage`, `facilitate.ask-for-it`, `stag.propose`; the "how actively", not the "why" |
| **jealousy** | to stop/confront | `husband.confront`, `watch.confront`, `husband.boundary-assert` |
| **discretion/humiliation** | to hide it / his place in it | `husband.keeps-it-secret`, `watch.pretend`, `cuckold.excludes-him` |
| **compersion + assertiveness** | to join | `stag.joins`, `group.husband-joins`, `watch.join` |

The operator's rule: a voyeur may facilitate **because** watching is his own goal; a compersion husband may facilitate
**because** he wants her happy and satisfied **but does not want to watch**. The form decides whether the watch lane
opens; the motive is named in the contract's reason. `encouragement` stays the drive/intensity; it is not the why.
This also corrects the dimension help ("the facilitate.* beats are gated on it") and aligns the preconditions with
D-613's utility (facilitating already scales on `max(encouragement, compersion)` in `AgentPolicy`).

**D-618 runtime motive tracks (`ReasonDefinition` / `ReasonEvaluation` / `ReasonMood`) `[code]`:** D-618 Phase 1+2
and 3a are live and role-generic (`GenesisDraftBuilder`, `CatalogValidator.ValidateReasonCel`, `ReasonEvaluation`,
`ReasonMood`, `DramaPromptBuilder`, `DramaScenePromptBuilder`). Currently all five shipped `ReasonDefinition` rows
target `subjectRole: "wife"` (`permission`, `neglect`, `curiosity`, `connection`, `revenge`) and zero target
`subjectRole: "husband"`. Folding D-618 into Husband Agency connects both sides:
- **Wife's reactive reasons:** observable/explicit husband facilitation (`give-the-room*`, `retire-early`,
  `ask-for-it`, D-572 spoken permission) advances `reason.permission` (excluding purely covert `mode: 'watched'` /
  `encourage-him` so secret husband acts never leak into her `MOTIVES` prose — see §13 G11), while oblivious neglect
  connects to `reason.neglect`.
- **Husband's own motive tracks (optional per Ruling R7):** `subjectRole: "husband"` `ReasonDefinition` entries
  (`reason.husband.voyeur`, `reason.husband.compersion`, optionally `reason.husband.jealousy`) can reuse the live
  D-618 engine with zero new framework so his motives accrue as he observes/facilitates and render in his own `SELF` /
  scene `MOTIVES` block.

### 4.3 Husband Moves (what / forms)

`[proposal]` The move families and their forms:

- **Watch**: `facilitate.arrange-to-watch` is currently the **open-stag** beat (needs `offer-answered{accepted}`);
  the covert voyeur path is `give-the-room`/`look-away` then the watcher lane (`conceal`/`follow`/`watch-response`/
  `watch.*`), or a new covert arrange-to-watch variant. Watch is a lane, not a single beat.
- **Give space, no watch**: `facilitate.give-the-room`, `look-away`, `retire-early` (compersion). The beat must say
  he does not watch; no `concealed`, no `watch-response`, no follow.
- **Encourage / bless**: `facilitate.encourage-him` (either motive), `husband.encourage`, `facilitate.ask-for-it`,
  `stag.propose` (the open/agreed path; the blessing needs a moment with the wife).
- **Interrupt (oblivious)**: `husband.interrupt-unaware` — he comes in with a drink/question, sees nothing, the
  pair cover; the encounter pauses or closes as an interruption.
- **Confront / keep-secret / join**: the existing `husband.confront`, `watch.confront`, `husband.keeps-it-secret`,
  `watch.pretend`, `stag.joins`, `group.husband-joins`, `watch.join`.

**Form vs move:** the same move can serve two motives (e.g. `encourage-him` for the voyeur or for the compersion
husband); the storylet must declare the motive it serves and the watch/no-watch form, or be split into variants.

### 4.4 Seams (when)

`[proposal]` The encounter lifecycle seams, not every act:

- **S1 pre-encounter** — after the approach/flirt, before the encounter opens (the pair together; the husband may
  watch, bless, encourage, look away, or look for her).
- **S2 encounter open** — the route/cover opens the encounter, before the first act (the facilitator/interrupt
  window).
- **S3 phase transition** — the pair choose to relocate/finish (the slip/departure seam): the departure witness,
  the follow, give-room, interrupt.
- **S4 return/finish** — the finish resolve/return: the wife returns composed; his response.

An authored **pause** (the pair hesitate / the other man proposes) is a candidate extra seam; the initial slice uses
the four lifecycle seams only.

**Window, not reserved slot** `[reconciliation with D-613]`: the seam is an **eligibility window** — the husband's
moves are eligible at the seam and compete on the regular proposal race (`AgentPolicy.Propose`, D-613), not a forced
reserved slot. The only exception is the **interrupt**, which is an authored venue event (interruption odds +
husband presence + walk-in), not a proposal; when it lands the beat is an interruption by definition. If the operator
wants a forced reserved interlude for other moves, that is a new ruling superseding D-613 for this lane and must be
recorded.

**Reconciliation with D-363**: the open-act rule stays. Mid-act the only non-act beat remains the watcher/concealment
reaction lane. The husband's facilitator/interrupt/confront/join moves play at the seams; a facilitator beat must not
move the pair or reset the frame (the D-363 failure). `facilitate.look-away`/`arrange-to-watch`/`encourage-him` are
state-only; `give-the-room`/`retire-early`/`ask-for-it`/`husband.encourage`/`stag.propose` belong at the seam where
moving the pair/opening a route is intended.

### 4.5 The oblivious husband

`[proposal]` He is not "a husband who never sees"; he is a husband whose perception rolls low and whose interruption
is an active event:

- The witness resolves his public beats as **misses** (with a visible reason: at the bar, on his phone, across the
  room, the crowd/cover), and the page must show the miss, not omit him.
- The **interrupt** is his agency: `husband.interrupt-unaware` (perceptiveness <= 30), made eligible at the seams and
  triggered as a seeded event (`husband-interrupt` stream) from existing authored inputs (`LocationDefinition.WalkIn`,
  `Traffic`, `EncounterRisk`, `AffairPlacement.PresenceFor`) + required UI-backed `EngineSettings.husbandInterrupt`
  (Ruling R2 Option A, decoupling from unimplemented D-384; Option B defers behind D-384). On a hit he enters, sees
  nothing, the pair cover; `SceneBoundary` consumes `interrupted` (closing a `Private` encounter as `interruption`
  preserving D-283 `unfinished`, or holding/sightline-checking a covered `Facade`). The trigger is also reachable via
  `husband.look-for-wife`/`hears-something` (he goes looking, walks in).
- No cue → no follow. The oblivious husband's night is the affair under his nose; the tension is the chance he walks
  in, not a forced watch.

### 4.6 The voyeur / compersion husband

`[proposal]` Same pipeline, different motive:

- **Voyeur** — at S2 the covert facilitator beat must exist for him: `facilitate.give-the-room` (he clears the room
  and finds his angle) or a new covert `arrange-to-watch` variant. The current `facilitate.arrange-to-watch` is the
  **open-stag** beat (needs `offer-answered{accepted}`), not a covert voyeur beat `[code]`. At S3 the follow is a
  consequence of the observed departure; at the private encounter the watcher POV runs; the night is his deliberate
  watch. He may also have compersion and give her room first — the dominance/competition rule is a ruling (Q4).
- **Compersion, no watch** — at S2 `give-the-room`/`look-away`; the beat says he does not watch; no conceal/watch/
  follow lane; he knows he is giving them the room (Q5). At S3 he does not follow; at S4 the wife returns to him.
- **Both** — the observer preset is voyeurism 70-95, compersion 55-72, encouragement 25-45; both candidate forms
  should be available and the utility/manager picks; the contract names the stronger motive.

### 4.7 The wife's exit and the destination

`[proposal]`

- **Wife's exit** — the departure is a social beat, not a silent slip: she gives an alibi/cover and handles his
  attention ("getting air, back in a minute"), and the witness decides whether he believes it, notices the lie, or
  misses it. Add this to `world.commit.a-private-room` (or a seen variant) — its contract must not simply say
  "hidden or unnoticed".
- **Trigger** — the follow must be caused by his **observing the other man leave and then the wife** (or hearing the
  door), not by a generic relocation + intimacy. The departure writes the cue; the follow reads it.
- **Destination** — he follows on a perceived departure/overheard cue; the destination is not supplied as free
  knowledge: the page states how he found them (the departure he perceived, the sound he followed, or the vantage he
  found). `move_to(husband, wife)` stays the mechanical move; the follow/trail contract's how-he-knows clause carries
  the pursuit. **Amended by the operator ruling D-621n** (2026-12-31, f16be111 step 11): the cue need not carry the
  destination (`loc: unknown` is still a perceived departure); the earlier "known destination" requirement of R5/D-621g
  IG-03 is superseded. If he is not disposed to follow/trail (motive gate/ineligible), `husband.look-for-wife` (search)
  remains the next move.
  **Implemented (D-621m / D-621n / F16, f16be111 step 11):** the S3 window opens on a fresh perceived
  departure/overheard cue even when the destination is unknown, so the search moves survive the open-act ownership and
  compete; the same perceived cue now grounds the non-concealed follow/trail reservations (the trail when pending, the
  follow when the trail is not in the pool/ineligible).
- **Cue fact** (Q8): reuse `observed-interaction` for the observed departure (with how: saw/heard and, if known,
  where), or add a dedicated departure cue; do **not** overload `slipped-away` without checking its route-opener
  consumers (SceneBoundary/D-589).

---

## 5. The session under the model (75d271ec)

The witness pass runs on every beat; the seams S1-S4 are the eligibility windows. Step numbers shift when a window
inserts a beat.

| seam | actual steps | witness outcome for Ken | window offers | likely for Ken |
|---|---|---|---|---|
| **S1 pre-encounter** | 2-5 | step 2 sees the hand-hold -> `observed-interaction`; step 3 `husband.watchful` (already a beat); step 4 display -> sees/knows/pretends; step 5 hears the banter -> `observed-interaction` in the page | watchful / couple-time / encourage / pretend | same shape as today, plus the step-2 and step-5 observations carried into the page |
| **S2 encounter open** | 6 -> 7 | sees them step behind the sideboard; the oak hides the hands, not the approach | `facilitate.give-the-room`/`look-away` (compersion), a covert arrange-to-watch variant (does not exist yet; the current `arrange-to-watch` is the open-stag beat needing `offer-answered`), interrupt (oblivious only), confront (jealous) | voyeurism 76.72 > compersion 63.70 -> the covert watch form (or give-the-room then the watcher lane) under the dominance rule; or the manager picks; one husband move at the window |
| **S3 phase transition / slip** | 8 -> 9 | sees the other man leave first, then the wife (or hears the screen door) -> the departure cue; wife's alibi; decides believe/doubt/miss | follow (voyeur, grounded), give-room (compersion, stays), look-for-wife (destination missed), interrupt (oblivious) | follow at the current step 10 only because the cue landed; destination observed/heard. A compersion-give-room husband would not follow at all. D-621n amends the destination requirement: the perceived departure cue grounds the follow/trail even with `loc: unknown`; the contract states how he found them |
| **S4 private encounter / return** | 11 and after | watcher POV through the pine gaps; the wife returns composed; he sees her | watch POV; compersion give-room; interrupt (oblivious); join (stag); confront; keep-secret | step 11 as `WatcherPov`, now earned; return response per his axes |

What changes in this session's actual beats:

- step 2 and step 5: the observation is recorded and **shown**; he is not dropped for not being a render position.
- step 6 -> 7: a husband move is eligible at S2; the page shows either "he finds an angle" (voyeur) or "he gives them
  the room and does not watch" (compersion) instead of "nobody turned".
- step 9: the departure writes the cue and the wife's alibi/concern; the witness decides; he does not simply "know".
- step 10: the follow is a consequence of the S3 cue; the destination is grounded.
- step 11: unchanged in mechanism (the watcher POV already works); it is now earned by the S2/S3 chain.
- oblivious/in-between: the same beats resolve to misses or partial observations; the oblivious husband's S2 move is
  the interrupt event (venue odds), not the follow; the in-between husband drifts via `AwarenessPass` and acts on
  whichever cue/motive his state makes eligible.

---

## 6. What changes — design sketch (reconciled with 2026-12-31 code audit)

### 6.1 Witness (code + contract)

`[proposal]`

- Generalise `DisplayWitness.Resolve` into one plan-time `HusbandWitness.Resolve` decision (pure `Domain`, named RNG
  stream `husband-witness`, persisted on `StepPlan` and reused verbatim by `DramaStepOrchestrator.Retry.cs`, using
  `DramaRoles.OtherBindings` for multi-other-man parity). Scope it explicitly to beats involving a wife–other
  interaction, display, approach, cover-take, or pair departure where the husband is openly co-located (or adjacent
  for sound), is **not** the initiator, is **not** concealed (`WatcherPov` owns concealed beats), and the beat is
  **not** a covered facade act (D-534).
- Configure all new witness numeric parameters in a required, UI-backed `EngineSettings.husbandWitness` block
  (`EngineSettings.cs`, `PayloadSchemaValidator.ValidateEngineSettings`, `DramaKindDescriptors.cs`, `engine.md`) failing
  `DRAMA-CFG-002` when absent — no hardcoded code defaults.
- Establish **one** authority between plan-time `HusbandWitness` and commit-time `DiscoveryObservation`:
  `DiscoveryObservation.Apply` reads `plan.HusbandWitness` — a `misses` decision suppresses `observed-interaction`; a
  `sees`/`hears` decision grounds `observed-interaction` (channel `Backstory`) on planned public exchanges, departures,
  and tagged `world.join-the-party` (`observable:public-exchange`).
- Write explicit misses/witness records to a dedicated engine-owned `Private`/`Backstory` fact (`witness-response`,
  carrying `{a, b, what, perception, knowledge, response, missReason}`), never overloading `FactType/missed` (which is
  an `Observable`, prose-extracted display-target miss fact).
- Reuse `ContractBuilder.SceneContractFor` so writer and verifier share the resolved observer clauses; remove
  contradictory hardcoded husband-unaware clauses from `cover.pair.take.md` and `frame.cover.take.md` so the witness is
  the single authority on whether he notices the approach to cover.
- **Knowledge boundary & non-rendered memory (`[code]` D-604 note):** D-604 Workstream A is **not yet implemented**
  (`ViewBuilder.Perceives` still exposes all `Public` facts in history to any agent at the current scene location).
  Keep all witness-written hidden knowledge/miss/observation facts on `Private` or `Backstory` channels (never
  `Public`) so nothing leaks to the wife, and project recent non-rendered `sees`/`hears` witness records into the
  husband's own `SELF`/`BELIEFS` view in `DramaPromptBuilder` so his writer prompts retain what he saw/heard even when
  he did not receive a `PositionPlan` (see `ActorMemoryBuilder.cs:19-24`).
- **Prose-minted noticing guard (ruled 2026-12-31, Q9):** add the D-619 `FactReconciler` guard so a prose-extracted
  `noticed`/`discovered`/`evidence-found` (or equivalent perception fact) naming the husband on a witness-eligible beat
  is discarded by name and journaled when `plan.HusbandWitness` decided a `misses` outcome — the writer cannot override
  a decided perception (closes the D-604 Workstream B gap for witness beats; the general extractor workstream stays
  with D-604). Targeted test in Slice 1.

### 6.2 Departure / wife exit (content + code)

`[proposal]`

- Rewrite **both** private departure producers — `world.commit.a-private-room.md` AND `brief.slip-away.md` (plus any
  `brief.slip-away.*` variants) — so their contracts require her alibi/cover and her handling of his attention when the
  husband is co-present, and drop unconditional `"hidden or unnoticed"` / `"without explaining it"` / mustNot
  `"the husband noticing her go"` clauses; `HusbandWitness` owns whether he perceives the departure.
- Extend `observed-interaction` (`Backstory`) with optional `loc` (Text) and `scene` (Number) args. Ground `loc` from
  `LocationMap` adjacency/sightline/sound: `sees` + adjacent/visible path or `hears` + audible adjacent path sets
  `loc: <destId>`; missed/multi-hop/unseen route sets `loc: 'unknown'` (or omits `loc`). **D-621n (operator ruling,
  f16be111 step 11):** `loc: unknown` does not block the follow/trail cue -- the perceived departure/overheard is the
  cue; the follow/trail contracts state how he found the place (the departure he perceived, the sound he followed, or
  the vantage he found), never free destination knowledge.
- Unify **both** `ApplyWatcherFollowReservation` (`conceal.watcher.follow*`) AND `WatcherTrailCue`
  (`conceal.watcher.trail`) onto the same perception-grounded departure/overheard cue so `trail` cannot bypass `follow`
  via an unperceived `slipped-away`. **Concealed-lane carve-out (ruled 2026-12-31, R5):** the perceived-departure cue
  applies to the **non-concealed** consumer; the **already-concealed** watcher (D-609/D1-a's take → slip → follow
  chain, session `52b3225c`) keeps its existing cue — either `slipped-away` stays valid for the concealed lane alone,
  or the concealed lane grounds the cue through `WatcherPass`/vantage sightline. `HusbandWitness` never runs on the
  concealed husband (`WatcherPov` owns concealed beats), so it must not be the cue producer for that lane.
  Inject a `FollowGround` contract clause (mirroring D-592's `DiscoveryGround`) stating how he knows `{place}`.
- Separate search paths clearly: `husband.hears-something` is the covert search (`overheard` -> unlocks
  `conceal.watcher.trail`), while `husband.look-for-wife` is an open walk-in find (`move_to` unconcealed); do not
  treat `husband.look-for-wife` as a covert feeder to `conceal.watcher.follow`.

### 6.3 Seam eligibility (selection)

`[proposal]`

- Define **one** pure committed-state classifier `EncounterSeam.Of(state, request)` (zero step/turn counters, I-18
  compliant):
  - **S1 (Pre-encounter):** `!IsOpen && Phase == EncounterPhase.None`
  - **S2 (Encounter open, pre-first-act):** `IsOpen && OpenActCode is null && ActBeatsInScene == 0 && !FinishPending && !HusbandFacilitatedInCurrentEncounter`
  - **S3 (Departure transition):** `RouteCompletedAtStep == headStepIndex` (or a fresh perceived departure/overheard
    cue in the current encounter; D-621m/F16: the trigger does not require a known destination -- the follow/trail
    destination gate is separate, and the S3 window is the search window when the destination was missed)
  - **S4 (Return / Post-encounter):** `Phase == EncounterPhase.PostEncounter`
- Wire that single seam classifier through **all five** passes that currently filter husband moves:
  `ApplyLadderOwnsTheOpenAct` (D-590 widened it onto S2), `ApplyThread` (`thread:escalation`), the **Scene Continuity
  Stand-Down** pass (`StoryletSelector.cs:1788-1814`), `ApplyCoverStarterReservation` (S1), and
  `ApplyWatcherFollowReservation` (S3, so compersion/search moves are not crushed when he is not following).
- **Pass-order analysis (ruled 2026-12-31, R3/R6):** the handoff must state, per the selection spec's live pass order,
  how a seam-eligible husband move survives the passes the seam does not rewire — watcher follow/trail/response
  reservations run **before** open-act ownership (passes 16–18 vs 19), `ApplyCoverStarterReservation` runs **last**
  (pass 38, after thread 27 / continuity 31 / alternation 33 / husband-rotation 34 / recent-repeat 35 /
  stated-intention 36 / route-opener 37), and passes 30/32/33/35/36/37 shape husband candidates through
  `IsOpenEncounterActionCandidate`. Add one selector test per surviving pass family.
- **S2 invariant exemption (ruled 2026-12-31, R3):** `EnforceOpenEncounterHasAction` (`StoryletSelector.cs:5708-5822`)
  throws `DRAMA-SEL-002` when an open 0-act encounter's beat goes to a non-action candidate; G18 exempts the interrupt
  only. Mirror `ReservedWatcherBeatOwnsThePool` for the seam-owned husband beat (`SeamHusbandMoveOwnsThePool`) so a
  won S2 seam move is the pool's recognized owner and never crashes the guard.
- **S1 bound (ruled 2026-12-31, R3):** a husband seam move at S1 (pre-encounter) is bounded to **one per scene**
  (committed-state predicate: no husband `facilitated`/husband-scene-beat fact in the current scene), so the
  pre-encounter cannot stall the pair's route opener; the pair's route still competes and usually wins.
- Keep the seam as an **eligibility window** on D-613 regular mechanics, not a forced slot; keep D-363 mid-act
  ownership intact once the first act has landed.
- **Budget-spent guard (`0bafd771` F3 / §13 G17):** When `FinishPending == true` (`ApplyLadderOwnsTheOpenAct` returns
  early at `StoryletSelector.cs:2147`), husband facilitator beats are **never** eligible — S2 is strictly
  `OpenActCode is null && ActBeatsInScene == 0 && !FinishPending`, preventing a facilitator beat from stealing a
  budget-spent finish or scene-exit beat. (The separate `SceneExitRouteNeeded` bug in `0bafd771` F3 is tracked outside
  this plan.)
- The **oblivious interrupt** (`husband.interrupt-unaware`) is an authored **event** (not a proposal race, because an
  oblivious husband's `Urgency` is ~0.10–0.20):
  - **Prerequisite decoupling (see §13 G2):** `DRAMA-VENUE-FIT-PLAN.md` (D-384) is unapproved/unimplemented. Either
    drive the event from existing authored inputs (`LocationDefinition.WalkIn`, `Traffic`, `EncounterRisk`,
    `AffairPlacement.PresenceFor`, husband `perceptiveness`/`attentiveness`) + required UI-backed
    `EngineSettings.husbandInterrupt` on named RNG stream `husband-interrupt` (Option A, recommended), or defer Slice 4
    behind D-384 (Option B).
  - Fix the two silent dead-ends on `husband.interrupt-unaware` (§13 G3): add an interrupt tag recognized by
    `IsSceneInterruption` / `EncounterPhasePolicy.Serves` + event reservation before `ApplyLadderOwnsTheOpenAct`; wire
    `SceneBoundary.CloseReason` to consume `interrupted` (close `Private` encounters as `InterruptionReason` leaving
    D-283 `unfinished` intact; hold cover / check sightline in `Facade` encounters); handle `other` presence in the
    scene/roles.

### 6.4 Facilitate motive gates (content + alignment)

`[proposal]`

- Update **all 11** `facilitate.*.md` files (including `.eager` and `.reluctant` variants of `give-the-room` and
  `look-away`; also remove the duplicate `add(agent(husband).affect.arousal, 2)` in `facilitate.give-the-room.eager.md`):
  - Re-gate both `intention.predicate` and `preconditions` by motive/form (`compersion` OR `encouragement` for
    `give-the-room*`/`look-away*`/`retire-early`; `voyeurism` for covert watch-facilitation; blessing/encouragement
    tiers for `encourage-him`/`ask-for-it`/`husband.encourage`/`stag.propose`; keep open-stag `arrange-to-watch`'s
    `offer-answered{accepted}` untouched per D-271).
  - Add an explicit **husband withdrawal move effect** on `give-the-room*` and `retire-early` so "he has withdrawn from
    the room" actually moves `husband` out of the pair's location and clears `AffairContext.HusbandVisible`.
  - Write a persisted no-watch marker on compersion no-watch beats (**`facilitated{mode: 'no-watch'}`** — extending
    `FactType/facilitated.md`), scoped to the encounter, so
    `conceal.watcher.*` cannot fire on the next beat. (The `husband-stance{stance: 'prefers-not-to-know'}` alternative
    is **rejected** (ruled 2026-12-31): `HusbandStance.Current` is newest-wins and would clobber a prior `permits`, and
    `husband.interrupt-unaware`'s stance-exclusion list does not contain that stance.)
- Fix D-613 `AgentPolicy.HusbandAlignment` (`AgentPolicy.cs:518-534`) so covert voyeur watch-facilitation scales on
  `disposition.voyeurism` (the new `facilitate.arrange-to-watch.covert` beat — e.g. a `content:watch` tag or an
  `arrange-to-watch.covert` check, with the `content:watch` consumers verified) rather than `max(encouragement,
  compersion)`. This **amends D-613's covert-facilitating dimension for the watch-facilitation subset only**; the
  existing no-watch covert forms (`give-the-room*`, `look-away*`, `encourage-him`) keep D-613's
  `max(encouragement, compersion)` scale, and a separate DECISIONS entry records the amendment (ruled 2026-12-31, R4).
- Correct `agent.disposition.encouragement` help text and `facilitate.*` descriptions.

### 6.5 Follow / watch

`[proposal]`

- Restore an explicit **watching-motive gate + no-watch exclusion** on all three `conceal.watcher.follow*` variants
  (fixing the D-608 side effect verified in §13 G1; ruled 2026-12-31, R1: thresholds **45** on the register dimension
  — base -> `voyeurism >= 45`, `.hunting` -> `jealousy >= 45`, `.ashamed` -> `humiliation >= 45` — matching
  `conceal.watcher.take`'s gate, and none eligible when the no-watch marker is active for the encounter). This is a
  disposition-motive gate, not a stance gate; the inherited watcher-plan ruling "do not stance-gate
  `conceal.watcher.*`" (WATCHER-HUSBAND-PATH-PLAN.md) is narrowed only by the no-watch exclusion, and only for this
  family.
- Require the grounded departure/overheard cue (`observed-interaction{kind: 'departure', loc != 'unknown'}` or
  `overheard`) on both `conceal.watcher.follow*` and `conceal.watcher.trail` **for the non-concealed consumer**; the
  already-concealed watcher's follow keeps its existing cue (the R5 carve-out, §6.2).
- Keep the `watch-response`/`watch.*` and `WatcherPov` lane for the watch form (step 11 works).
- **Release stale concealment (`75d271ec` head 42 #4 / §13 G15):** `[code]` `WatcherReturn` (`WatcherReturn.cs:141-204`)
  currently releases `concealed{agent: husband}` **only** after a terminal finish + resolve + `watcher-returned`. When
  an encounter closes without a terminal finish (`declared` / `separation` / `interruption`) OR when the husband plays
  an open non-concealed beat (`husband.watchful`, `husband.keeps-it-secret`, `husband.couple-time`, `husband.check-in`,
  `husband.encourage`, `facilitate.give-the-room*`), commit `concealed{agent: husband, cover: 'none'}` so
  `HusbandWitness`, `EncounterFrame`, and `conceal.watcher.follow*`/`trail` are not silently disabled for the rest of
  the night.

### 6.6 Gates to relax/scope (shared primitives — full consumer inventory)

`[proposal]`

- **D-321/D-336 `hides-knows` gate (`[code]` 28 storylets + C# `DisplayWitness`, `SituationKnowledge`, `ContractBuilder`, `DiscoveryGround`):**
  Keep `hides-knows` intact as session-level concealment for all other readers. Scope **only** the `husband.look-for-wife`
  and `husband.hears-something` guards from session-wide `not exists(hides-knows) and not exists(watch-response)` to
  *"not already concealed/watching in this encounter"* (preventing D-321/D-336 regression from session `45e7a979` while
  allowing a husband who pretended on a display to hear/search after a later separation).
- **`attentiveness <= 39 / <= 45` category gates (`[code]` 13 storylets — `display.unaware.md`, `om.touch.md`, and 11 `publicfacade.*.md` files):**
  Replace static `attentiveness <= 45` on `om.touch.md` and `publicfacade.*.md` with cover/witness state (under
  D-534/D-601, valid cover hides the touch regardless of husband attentiveness; removing this unblocks `om.touch` for
  observant husbands). Align `display.unaware` with `HusbandWitness`/`DisplayWitness`.
- **`display.pretends` `plain` requirement:** replace with witness/knowledge state so a resolved sees/knows/pretends
  outcome unlocks it without requiring a `plain` prior display.
- **Mandatory AGENTS.md shared-primitive proof:** one targeted regression test per consumer family (D-321/D-336,
  `SituationKnowledge`, `om.touch` observant-husband-under-cover, `publicfacade.*`, `display.pretends`) + design docs
  updated in the same pass.

### 6.7 State, facts, and configuration (proposed, pending ruling)

- **Reuse:** `observed-interaction` (extended with optional `loc`, `scene`), `noticed`, `overheard`,
  `display-response`, `hides-knows`, `knows-she-does-not`, `watch-response`, `concealed`, `facilitated` (extended with
  `mode: 'no-watch'`), `opportunity-change`, `husband-stance`, `interrupted` (now wired into `SceneBoundary`).
- **New (if ruled):** engine-owned `witness-response` (`Private`/`Backstory`, replacing any overload of `missed`),
  required UI-backed `EngineSettings.husbandWitness` and `EngineSettings.husbandInterrupt` blocks (validated with
  `DRAMA-CFG-002` in `PayloadSchemaValidator` and surfaced in `DramaKindDescriptors`), and named RNG streams
  `husband-witness` + `husband-interrupt`.
- **Do not add:** a new permission layer (`D-572` owns `permits`/`passive-allow`), or unapproved D-384 venue schema
  fields unless Ruling R2 selects Option B.

### 6.8 D-618 reason tracks, covert-leak fix & Phase 3b/3c integration

`[proposal]` (reuses live D-618 `ReasonEvaluation` + `ReasonMood`; see §13 G11–G14)

- **Fix `reason.permission` knowledge leak and exit (`content/drama/ReasonDefinition/reason.permission.md`, G11):**
  `[code]` Today `reason.permission` activates on ANY `facilitated` fact — including purely covert
  `facilitate.arrange-to-watch` (`mode: 'watched'`) and `facilitate.encourage-him` (told only to the other man) — and
  Phase 3a `ReasonMood` prints *"She feels permitted: he cleared the room and wants this without saying it"* straight
  into the wife's `SELF` and scene `MOTIVES` blocks. Narrow `entry` and the `facilitated` `progress` row to
  wife-perceivable/explicit facilitation only (`mode: 'arranged' | 'no-watch' | 'asked'`, plus `encouragement-known` /
  D-572 `knownToWife: 'true'` if ruled), excluding covert `mode: 'watched'` and `what: 'encourage-him'`. Add
  retraction to `exit` when `husband-stance` becomes `confronts` or `refuses`.
- **Fix `CatalogValidator.ValidateReasonCel` fact-arg validation (G12):** `[code]` `ReasonEvaluation.BindingWithFact`
  binds triggering fact args (`a`, `b`, `what`, `mode`, `how`, `perception`, etc.) at runtime, but
  `CatalogValidator.ValidateReasonCel` (`CatalogValidator.cs:306-318`) validates `progress[i].condition` and
  `progress[i].amount` with only `self` + cast roles. Extend `ValidateReasonCel` to add the target `FactType`'s
  declared arg names to each `progress[i]` `CelContext` so fact-arg conditions validate cleanly in `PackValidityTests`.
- **Optional husband-side `ReasonDefinition` entries (Ruling R7, G13):** Author `subjectRole: "husband"` tracks
  (`reason.husband.voyeur`, `reason.husband.compersion`, optionally `reason.husband.jealousy`) fed by
  `observed-interaction`, `display-response`, `watch-response`, `facilitated`, and `opportunity-change` (which all
  commit BEFORE `ReasonEvaluation.Apply` at `StateCommitter.cs:1334`). Zero engine rewrite; `ReasonMood` immediately
  gives the husband a live `MOTIVES` block in his `SELF` and bound scene prompts without leaking to the wife's `SELF`.
- **D-618 Phase 3b (targeted storylet `interest`/`intention.strength` reads, G14):** Once facilitation and witness
  moves actually run in sessions, wire `reason(wife, 'reason.permission').progress` and `reason(wife,
  'reason.neglect').progress` (and husband reasons if R7 approves them) into the `interest`/`intention.strength` of a
  small operator-ruled set of matching storylets (6–12 storylets; content-only; **never** in `preconditions` as
  vetoes). Also rule whether `interrupted{how: 'unaware'}` feeds `reason.neglect`.
- **D-618 Phase 3c (`AdvanceResponse` reason term):** Keep **explicitly deferred** until 3a + 3b live acceptance
  demonstrates that the motives need systemic acceptance-formula teeth (matches `D-618-REASON-EVALUATION-FIX-PROPOSAL.md`
  §9).

---

## 7. Requirements (proposed)

- **R1.** `HusbandWitness` runs at plan-time for the openly present (or sound-adjacent) non-initiator, non-concealed
  husband on witness-eligible wife–other public beats (never covered facade acts under D-534); it records
  sees/hears/misses, knowledge, and response on `StepPlan` (reused on `RetryProseAsync`) with explicit miss reasons via
  `witness-response` (`Private`/`Backstory`), supporting multiple other men (`DramaRoles.OtherBindings`).
- **R2.** The public observer clause is shared by writer and verifier (`ContractBuilder.SceneContractFor`); contradictory
  hardcoded husband-unaware clauses are removed from `cover.pair.take.md`/`frame.cover.take.md`; non-rendered
  `sees`/`hears` witness records are projected into the husband's own prompt view (never the wife's); the wife's
  belief/risk never reads his hidden knowledge; no hidden witness facts are written on `Public` (D-604 Workstream A is
  unimplemented).
- **R3.** `DiscoveryObservation` and `HusbandWitness` form one decision path: a witness miss suppresses
  `observed-interaction`, while sees/hears grounds public courtship/approach/arrival beats (including tagged
  `world.join-the-party`), not only `om.public-banter`.
- **R4.** Both `world.commit.a-private-room.md` AND `brief.slip-away.md` (and variants) require her alibi/concern when
  the husband is present, drop unconditional `"unnoticed"` assertions, and emit grounded `observed-interaction`
  departure cues (`loc`, `scene`) via `LocationMap` without breaking `slipped-away`'s D-589 route-opener semantics.
- **R5.** Both `conceal.watcher.follow*` and `conceal.watcher.trail` require a grounded perceived departure/overheard
  cue (`FollowGround`/trail how-he-knows clause in contract) **for the non-concealed consumer**; by the operator ruling
  D-621n (2026-12-31, f16be111 step 11) the cue need not carry a known destination -- the page states how he found the
  place. (The already-concealed watcher's follow keeps its existing cue — the R5 carve-out, ruled 2026-12-31.) AND
  `conceal.watcher.follow*` carries an explicit watching-motive gate (base `voyeurism >= 45`; `.hunting`
  `jealousy >= 45`; `.ashamed` `humiliation >= 45`) + no-watch exclusion (fixing the D-608 regression).
- **R6.** Husband moves are eligible at committed-state lifecycle seams (`EncounterSeam` S1–S4, zero counters, I-18)
  across all five selector passes (`ApplyLadderOwnsTheOpenAct`, `ApplyThread`, Scene Continuity Stand-Down,
  `ApplyCoverStarterReservation`, `ApplyWatcherFollowReservation`) on D-613 regular mechanics, **bounded one-per-scene
  at S1 and one-per-encounter at S2** (D-590 amendment, ruled); a won seam beat is recognized by
  `EnforceOpenEncounterHasAction` (`SeamHusbandMoveOwnsThePool`); D-363 mid-act ownership
  stays intact; facilitator beats never move the pair or reset the frame.
- **R7.** The oblivious interrupt (`husband.interrupt-unaware`) is an authored seeded event (`husband-interrupt` stream,
  decoupled from unbuilt D-384 unless Option B is ruled), recognized by selection (`IsSceneInterruption` /
  `EncounterPhasePolicy.Serves` / event reservation), and wired in `SceneBoundary.CloseReason` to consume `interrupted`
  (close `Private` encounter as `interruption` preserving `unfinished`; respect cover sightline in `Facade`).
- **R8.** All 11 `facilitate.*.md` storylets are re-gated by motive/form on intention + precondition; `give-the-room*`
  and `retire-early` include an explicit husband withdrawal move clearing `HusbandVisible`; covert voyeur
  watch-facilitation scales on `voyeurism` in `AgentPolicy.HusbandAlignment`; open-stag `arrange-to-watch` keeps its
  `offer-answered` chain (D-271).
- **R9.** A compersion no-watch husband writes a persisted encounter-scoped no-watch marker (**`facilitated{mode:
  'no-watch'}`** — the stance alternative is rejected, §9.3) that actively excludes `conceal.watcher.*` and `watch.*`
  for that encounter.
- **R10.** The D-321/D-336 `hides-knows` gate is narrowed only on `husband.look-for-wife`/`hears-something` to
  current-encounter watching (preserving all other 26 storylet + C# consumers); static `attentiveness <= 39/45` gates
  on `om.touch.md`, `publicfacade.*.md`, and `display.unaware.md` plus `display.pretends` `plain` are replaced by
  cover/witness state with one test per consumer family.
- **R11.** All new numeric witness/interrupt settings live in persisted, UI-backed `EngineSettings` validated with
  `DRAMA-CFG-002` (no hardcoded fallbacks); dimension help, `facilitate.*` descriptions, and all design docs
  (`DRAMA-ENGINE-INTENT.md`, `ENCOUNTER-ENGINE-REFERENCE.md`, `ENCOUNTER-ACT-SELECTION-ORDER-COOLDOWN-SPEC.md`,
  `D-604`, `DRAMA-BACKLOG.md`, `HOLISTIC-STATE-2026-11-29.md`, `DECISIONS.md`, `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` §7)
  are updated in the same pass.
- **R12.** Content edits touch `content/drama/**` only (no converter edits without explicit operator permission, D-002);
  pack re-manifest + `drama-seed` on `dev.db` only (never `snapshot.db`); new operator session is the acceptance.
- **R13.** Targeted tests only (never the full suite); no app publish/restart and no SessionHarness runs (DQ-17 = A)
  unless separately authorized by the operator.
- **R14 (D-618 integration — leak fix & validator parity).** `CatalogValidator.ValidateReasonCel` binds the target
  `FactType`'s declared arg names for `progress[i].condition`/`amount`; `reason.permission.md` activates/pays only on
  wife-perceivable or explicit facilitation (`arranged`/`no-watch`/`asked`/`encouragement-known`), never on secret
  `mode: 'watched'` or `encourage-him`, and exits on husband `confronts`/`refuses`.
- **R15 (D-618 Phase 3b/3c & husband reasons).** If approved in Ruling R7: author `subjectRole: "husband"`
  `ReasonDefinition` tracks (`reason.husband.voyeur`, `reason.husband.compersion`, optionally `jealousy`) and apply
  D-618 Phase 3b targeted `reason(...)` `interest`/`intention.strength` reads on the operator-approved 6–12 storylets
  (never in `preconditions` as vetoes). Keep D-618 Phase 3c (`AdvanceResponse` reason knobs) deferred until post-3b
  live acceptance.

---

## 8. Suggested slices (implementation order)

1. **Slice 1 — generalized plan-time `HusbandWitness` on the public surface** (highest value, lowest structural risk):
   `HusbandWitness.Resolve` + `EngineSettings.husbandWitness` + `StepPlan`/`RetryProse` parity + `witness-response`
   fact + `ContractBuilder.SceneContractFor` + `DiscoveryObservation` unification + prompt memory projection +
   `world.join-the-party`/`cover.pair.take`/`frame.cover.take` content updates.
2. **Slice 2 — grounded departure, wife alibi & unified follow/trail cue**: `observed-interaction` `loc`/`scene` args,
   `world.commit.a-private-room.md` + `brief.slip-away.md` rewrites, unified `WatcherTrailCue` +
   `ApplyWatcherFollowReservation`, `FollowGround` contract clause, and restored watching-motive + no-watch gate on
   `conceal.watcher.follow*`.
3. **Slice 3 — committed-state seam eligibility (`S1–S4`), facilitator motive re-gating & D-618 reason fixes**:
   `EncounterSeam` across all five selector passes, all 11 `facilitate.*.md` updates + withdrawal move + no-watch
   marker + optional `facilitate.arrange-to-watch.covert.md`, `AgentPolicy.HusbandAlignment` voyeurism scaling,
   `CatalogValidator.ValidateReasonCel` fact-arg binding fix, `reason.permission.md` covert-leak + confrontation-exit
   fix, optional `subjectRole: "husband"` `ReasonDefinition` entries (per R7), and dimension help updates.
   - **Slice 3b (D-618 Phase 3b — content-only, after R7 mapping):** targeted `reason(...)` `interest`/`intention.strength`
     reads on the operator-approved 6–12 storylets (never preconditions). D-618 Phase 3c (`AdvanceResponse` reason
     knobs) stays deferred.
4. **Slice 4 — oblivious interrupt event** (per Ruling R2: decoupled Option A with `EngineSettings.husbandInterrupt` +
   `husband-interrupt` RNG stream, or deferred Option B behind D-384): selection tag/event reservation + `SceneBoundary`
   `interrupted` consumer + `husband.interrupt-unaware.md` update (plus optional `reason.neglect` link per R7).
5. **Slice 5 — shared-primitive gate clean-up**: scoped D-321/D-336 on `husband.look-for-wife`/`hears-something`,
   cover/witness replacement for `attentiveness <= 39/45` across `om.touch.md` + 11 `publicfacade.*.md` +
   `display.unaware.md`, `display.pretends` `plain` gate, one test per consumer family, and same-pass design docs
   (including `D-618-REASON-EVALUATION-FIX-PROPOSAL.md` status sync).
6. **Slice 6 — spectrum acceptance (SEPARATELY AUTHORIZED ONLY, DQ-17 = A)**: only after explicit operator approval to
   publish/restart and run a named preset suite (1 run per preset: observer, oblivious, distracted/caring/watchful,
   Medium-integrity `icacls` preflight before any live DB write). Never run automatically during Slices 1–5.

Pack re-manifest and `drama-seed` (`dev.db` only) after each content slice; the acceptance is a new operator session.

---

## 9. Open questions & consolidated operator ruling packet (rulings needed)

**All Q1–Q13 are now answered — see §9.3 (Ruling record) and §9.4 (Confirmed assumptions), recorded 2026-12-31.**
The question index below stays as the question history.

### 9.1 Detailed question index (Q1–Q13)

- **Q1 — the name.** Confirm **Husband Agency** = **Husband Witness** (perception) + **Husband Motives** (why) +
  **Husband Moves** (what). Avoid "Husband Presence" (`AffairPlacement.HusbandPresence` is the proximity enum).
- **Q2 — the seams.** S1 pre-encounter, S2 encounter open, S3 phase transition/slip, S4 return/finish — enough, or
  add an authored mid-encounter pause?
- **Q3 — window type.** Eligibility window on the regular race (D-613-compatible) vs a reserved interlude (supersedes
  D-613 for this lane). Recommend the eligibility window; the interrupt is an event.
- **Q4 — when both motives are high.** Dominance (stronger motive picks the form), both candidates compete, or a
  combined form ("gives the room because he wants her happy, but can't help watching")?
- **Q5 — compersion no-watch knowledge.** Confirm he knows he is giving them the room (not unaware) and that this is
  a distinct state with no watch lane; or should he be allowed to not know?
- **Q6 — the interrupt mechanics.** Decouple from unbuilt D-384 via existing `WalkIn`/`Traffic`/`EncounterRisk` +
  `EngineSettings.husbandInterrupt` (Option A, recommended) vs defer Slice 4 behind D-384 (Option B); confirm `Private`
  close as `interruption` (preserving `unfinished`) vs `Facade` cover hold/sightline check.
- **Q7 — covered acts.** Does the in-room husband observe the covered acts themselves (changes D-534), or only the
  public surface (flirt, approach, concealment, departure) with the acts seen only after he follows? Recommend the
  public surface (D-534/`ENCOUNTER-ENGINE-REFERENCE`).
- **Q8 — the departure cue fact.** Reuse `observed-interaction` (with optional `loc`/`scene`), add a dedicated
  departure cue, or extend `slipped-away` (check SceneBoundary/D-589 consumers)? Recommend the first.
- **Q9 — the facilitator threshold and the covert voyeur beat.** With the motive gates, is the observer's
  encouragement 44.94 still supposed to miss `arrange-to-watch` (>=45) by 0.06, or should the voyeur route be enabled
  by voyeurism itself (intention + precondition)? And because `arrange-to-watch` is the open-stag beat
  (`offer-answered`), should a covert voyeur `arrange-to-watch.covert` variant be authored, or is `give-the-room` ->
  `conceal.watcher.*` the intended covert voyeur path? Should the `encourage`/`bless` tiers stay at 55-60 (the
  observer is not an encourager)?
- **Q10 — mid-encounter facilitator.** Should the state-only facilitator beats (`look-away`/`arrange-to-watch`/
  `encourage-him`) be allowed between acts in an open encounter, or only at S2/S3? Recommend S2/S3 (D-363), with the
  watcher POV concurrent.
- **Q11 — backlog.** File this plan as D-621 in `DRAMA-BACKLOG.md` and re-stamp `HOLISTIC-STATE` §2/§4 (this pass
  only updates the plan).
- **Q12 — D-572 overlap.** How should the `permits`/`passive-allow` permission work (D-572) compose with the
  compersion no-watch form and the facilitator motive? The plan treats permission as "may", motive as "why", form as
  "how".
- **Q13 — D-618 reason tracks & Phase 3b/3c.** Confirm: (a) fixing `reason.permission` so covert `mode: 'watched'` /
  `encourage-him` never leaks into the wife's `MOTIVES` prose and `confronts`/`refuses` exits it; (b) adding
  `subjectRole: "husband"` `ReasonDefinition` tracks (`reason.husband.voyeur`, `reason.husband.compersion`, optionally
  `jealousy`); (c) the D-618 Phase 3b storylet-interest mapping table (6–12 storylets + weights, e.g., wife displays /
  `brief.slip-away` / `cover.pair.take` / approaches reading `reason.permission` & `reason.neglect`, and whether
  `interrupted{how: 'unaware'}` feeds `reason.neglect`); and (d) keeping D-618 Phase 3c (`AdvanceResponse` formula
  knobs) deferred until post-3b live acceptance.

### 9.2 Consolidated operator ruling packet (unblocks implementation)

| Ruling | Covers | Decision needed | Recommended option |
|---|---|---|---|
| **R1** | **NEW (G1)** | Restore explicit watching-motive gate (`voyeurism`/register dim) + no-watch exclusion on `conceal.watcher.follow*` (fixing D-608 regression)? | **Yes** — required so oblivious & compersion no-watch husbands cannot be force-reserved into `follow`. |
| **R2** | **Q6, G2, G3** | Slice 4 dependency & close semantics: decouple from unbuilt D-384 via existing `WalkIn`/`Traffic`/`EncounterRisk` + `EngineSettings.husbandInterrupt` (**Option A**) or defer behind D-384 (**Option B**)? Close `Private` encounter as `interruption` (keeping `unfinished`) and hold/sightline-check `Facade`? | **Option A + Private close / Facade sightline**. |
| **R3** | **Q1, Q2, Q3, Q7, Q10** | Confirm **Husband Agency** naming; S1–S4 state-predicate seams only (no mid-act facilitator); D-613 eligibility window (only interrupt is an event); public surface only (preserve D-534 cover). | **Yes to all four**. |
| **R4** | **Q4, Q5, Q9, Q12** | High voyeurism + compersion: both compete on D-613 utility; author `facilitate.arrange-to-watch.covert` scaling on `voyeurism` (open-stag `arrange-to-watch` untouched); compersion `give-the-room*`/`look-away*`/`retire-early` gate on `compersion`/`encouragement` and write encounter-scoped no-watch state; blessing tiers stay 55–60. **D-572 / `0bafd771` F1 bridge:** should `husband.encourage`'s `lands` outcome also write `husband-stance{stance: 'permits', knownToWife: 'true'}` (and feed `reason.permission`) while leaving D-572's heavier `SituationKnowledge`/`ExposureRisk` changes separate (**Option A**), or leave `husband.encourage` on generic `told` until D-572 lands (**Option B**)? | **Yes + Option A minimal bridge** (fixes `0bafd771` F1's state-inert permission immediately without preempting D-572's `SituationKnowledge` rulings). |
| **R5** | **Q8, G4, G8** | Reuse `observed-interaction` (`Backstory`) with optional `loc`/`scene`; update both `world.commit.a-private-room.md` and `brief.slip-away.md`; unify `WatcherTrailCue` + `ApplyWatcherFollowReservation` on this cue. | **Yes**. |
| **R6** | **Q11, G10** | File as **D-621** in `DRAMA-BACKLOG.md`; authorize Slices 1–5 (code + content + targeted tests + same-pass docs; no app publish/restart, no Slice 6 harness run until separately requested). | **Yes**. |
| **R7** | **Q13, G11–G14 (D-618)** | Fix `reason.permission` covert-leak + confrontation exit + `CatalogValidator.ValidateReasonCel` fact-arg binding; add `subjectRole: "husband"` reason tracks (`voyeur`, `compersion`); approve Phase 3b storylet-interest mapping (start small: 6–12 storylets, never preconditions); keep Phase 3c (`AdvanceResponse` knobs) deferred until post-3b night. | **Yes** — fix G11/G12 in Slice 3, add husband tracks, fold 3b as Slice 3b, keep 3c deferred. |

### 9.3 Ruling record (operator, 2026-12-31 — all decided; this is the binding decision record)

- **R1 — RULED: yes, gate at 45.** Base `voyeurism >= 45`; `.hunting` `jealousy >= 45`; `.ashamed` `humiliation >= 45`;
  plus the no-watch exclusion (R9 marker). Matches `conceal.watcher.take`; observer (76.7) follows, caring-swinger
  (24.0) cannot, oblivious excluded. Not a stance gate; the watcher-plan's "no stance-gating `conceal.watcher.*`"
  ruling is narrowed only by the no-watch exclusion.
- **R2 — RULED: Option A.** Interrupt decoupled from unbuilt D-384 via existing `WalkIn`/`Traffic`/`EncounterRisk` +
  husband dims + required UI-backed `EngineSettings.husbandInterrupt` (stream `husband-interrupt`); `Private` closes as
  `interruption` preserving D-283 `unfinished`; `Facade` holds cover / checks sightline. Authored values are decided +
  documented by the implementing agent (D-621a), not pre-approved here.
- **R3 — RULED: yes to all four** (naming **Husband Agency**; S1–S4 state-predicate seams only; D-613 eligibility
  window with the interrupt as the only event; public surface only, D-534 preserved). Includes the two amendments
  recorded here: the **D-590 amendment** (a husband move may win at S2, bounded one-per-encounter, and at S1, bounded
  one-per-scene; the pair's act/route still competes and usually wins) and the **S2 invariant exemption**
  (`SeamHusbandMoveOwnsThePool` in `EnforceOpenEncounterHasAction`).
- **R4 — RULED: approve all + Option A bridge.** Motive model as already ruled in the 12-31 notes (voyeur = wants to
  watch; compersion = her happiness, no watch; encouragement = the drive/blessing); new
  `facilitate.arrange-to-watch.covert` on `voyeurism` (open-stag `arrange-to-watch` and its `offer-answered` chain
  untouched — D-271); `give-the-room*`/`look-away*`/`retire-early` gated on `compersion OR encouragement` (≥50 on
  either); blessing tiers stay 55–60; `husband.encourage` lands additionally writes `husband-stance{a: husband, b:
  wife, stance: 'permits', source: 'engine', knownToWife: 'true'}` (D-572 minimal bridge; heavier D-572
  `SituationKnowledge`/`ExposureRisk` work stays separate; the `reason.permission` entry must read the stance
  history-aware, not `Current` alone). The D-613 amendment (covert watch-facilitation scales on `voyeurism` for the new
  covert beat only) gets its own DECISIONS entry.
- **R5 — RULED: yes with the concealed-lane carve-out.** Perceived departure cue (`observed-interaction{kind:
  'departure', loc}` / `overheard`) gates follow/trail for the **non-concealed** consumer; the already-concealed
  watcher's take → slip → follow chain (D-609/D1-a, session `52b3225c`) keeps its existing cue. `slipped-away`'s
  D-589 route-opener semantics untouched; D-608's concealment-preserving relocation ruling respected in the alibi
  clause.
- **R6 — RULED: yes.** D-621 filed in `DRAMA-BACKLOG.md`; Slices 1–5 authorized (targeted tests, same-pass docs);
  Slice 3b executes with its 6–12 storylet mapping decided + documented by the implementing agent (D-621a, never
  preconditions); no publish/restart, no
  harness runs (DQ-17 = A) until separately requested. Housekeeping folded in: D-620's missing DECISIONS entry, D-613
  status-line correction, stale doc line anchors, WATCHER-HUSBAND-PATH-PLAN.md encoding repair.
- **R7 — RULED: yes to all.** (a) `reason.permission` narrows entry + `facilitated` progress to wife-perceivable
  modes (`arranged`/`no-watch`/`asked`/`encouragement-known`/spoken `permits`), excludes covert `watched` and
  `encourage-him`, exits on `confronts`/`refuses`; (b) `ValidateReasonCel` binds the target `FactType`'s declared arg
  names; (c) `reason.husband.voyeur` + `reason.husband.compersion` tracks (`jealousy` deferred); (d) Phase 3b mapping
  is decided + documented by the implementing agent (D-621a; 6–12 storylets, never preconditions; the 3b night-read
  precondition stands); 3c deferred.
- **Q8 — RULED: public surface only.** An in-room observant husband observes the public surface (flirt, approach to
  cover, concealment, departure); the covered acts' details are seen only via the watcher lane after he follows. The
  "observed all the beats" expectation is satisfied through the earned chain, not by weakening the D-534 cover.
- **Q9 — RULED: add the reconciler guard + fold both bugs.** Slice 1 adds the prose-minted-noticing reconciler guard
  (D-619 pattern); G15 (stale `concealed`) and G16 (`husband-stance` wrong-actor) are folded into D-621's slices
  (Slices 2 and 1 respectively), not filed separately.

### 9.4 Assumptions confirmed with the operator (2026-12-31)

- Q2 seams: S1–S4 only for the initial slice; an authored mid-encounter pause is deferred (not ruled out later).
- Q3 window type: eligibility window (D-613 regular mechanics); the interrupt is the only authored event.
- Q4/Q5: both candidate forms compete on utility when voyeurism and compersion are both high; the contract names the
  stronger motive. The compersion no-watch husband **knows** he is giving them the room — a distinct state with no
  watch lane, not unawareness.
- Q10: state-only facilitator beats play at S2/S3 only (D-363 mid-act ownership intact); the watcher POV stays
  concurrent.
- Q12: permission (D-572) = "may", motive = "why", form = "how"; Option A is the minimal bridge only.
- The D-590 and D-613 amendments above are the two places this plan intentionally narrows an earlier operator ruling;
  both are recorded in DECISIONS.md with the D-621 entry.
- **Work-process ruling (2026-12-31, DECISIONS D-621a):** the implementing agent **decides and documents instead of
  stopping to ask**. Anything not already ruled — the `husbandWitness`/`husbandInterrupt` authored values, the Slice 3b
  storylet mapping, any threshold or scope question, a plan error — is decided with the best approach (codebase
  precedent → plan recommendation → smallest change meeting §11), appended to DECISIONS.md as an **"agent decision —
  operator-vetoable"** entry in the same pass (plus the D-621 ledger and this plan's status), and the agent keeps going
  until done. The only hard stop is migration/converter edits (D-002). Vetoes are implemented forward-only.

---

## 10. Non-goals / guardrails

- No per-preset content branches; no `attentiveness <= 45`-style category switches as the final design.
- No writer-invented noticing/concealment/discovery; every perception is a decided witness outcome.
- No fallback/default for a missing gate or state input; all new numeric thresholds live in persisted, UI-backed
  `EngineSettings` and fail loudly with `DRAMA-CFG-002` when missing.
- No step/turn/beat counters for seam eligibility (I-18 No Script); seams read committed encounter state only.
- No removal of D-363 (the mid-act facilitator failure is real); no removal of D-534/D-601 cover; no change to the
  open stag consent chain (D-271).
- The wife's risk/thrill never reads the husband's hidden knowledge; no hidden witness facts are written on `Public`
  while D-604 Workstream A remains unimplemented.
- Do not overload `slipped-away` without the route-opener/SceneBoundary consumer review (D-589), and do not overload
  `FactType/missed` (display-target miss).
- Do not edit migration converters without explicit operator permission (D-002); never commit/modify `snapshot.db`;
  never publish/restart the app or run multi-preset harness sweeps (DQ-17 = A) without separate operator approval.
- Do not leave `conceal.watcher.follow*` ungated on watching motive/no-watch state (G1 correction to the earlier
  premise).

---

## 11. Acceptance (new session, republished build)

- **Observer**: sees and hears the public flirt (the page shows him); at S2 the facilitator form is chosen (watch or
  give-space) and shown; at S3 he sees the other man leave, then the wife leave (with her alibi/concern); the
  follow/trail happens because of that perceived cue and the page states how he found them (D-621n: the destination
  need not be in the cue); the watcher POV at the private encounter is earned. No "nobody saw" while a present witness
  resolved sees/hears.
- **Oblivious**: the public beats resolve as misses with visible reasons; no observed-interaction, no cue, no follow;
  the venue interrupt event can still bring him in (drink/question, pair covers; pause/close); the night is the
  affair under his nose, not a teleport.
- **In-between** (distracted/caring/watchful): some beats land (`noticed`/`overheard`/partial) and some explain away;
  `AwarenessPass` moves his attentiveness/perceptiveness; he acts on whichever cue/motive his state makes eligible
  (search, facilitate, follow, confront, keep-secret).
- **Facilitator**: a voyeur husband can facilitate the watch (the covert arrange-to-watch variant, or give-the-room ->
  watcher lane) and encourage the other man; a compersion husband can give the room and not watch; the no-watch form
  writes no conceal/watch-response/follow; the observer preset can actually facilitate for one of his motives (not
  only `look-away`). The open-stag `arrange-to-watch` keeps its `offer-answered` chain.
- **Regression**: no mid-act facilitator moves the pair (D-363), no open-stag consent bypass (D-271), no wife-belief
  leak, no writer-invented noticing (a prose-minted `noticed`/`discovered` cannot override a decided witness miss), no
  `DRAMA-SEL-002` from a won seam beat (the S2 exemption), no stalled pre-encounter (one S1 husband move per scene),
  the concealed watcher's take → slip → follow chain still plays (D-609/D1-a), and the existing watcher night still
  works (step 11 equivalent).

---

## 12. Evidence index

- Session `75d271ec-8fdb-4571-ba9f-1e53feb1e30a` (`The Party`), head 11, pack `drama-core@2.0.44`; the notes at
  [75d271ec-beat-by-beat-notes.md](../../../artifacts/analysis/75d271ec-beat-by-beat-notes.md).
- Queries used for the evidence: `beat-list.sql`, `step-overview.sql`, `facts.sql`, `_tmp-75d-*` (session renders,
  plans, positions, dims, eligibility, plan positions, facilitate eligibility) under
  `DreamGenClone.DbQuery/queries/`.
- Key code: `DisplayWitness.cs`, `DiscoveryObservation.cs`, `AwarenessPass.cs`, `WatcherTrailCue.cs`,
  `StoryletSelector.cs` (`ApplyLadderOwnsTheOpenAct`, `ApplyWatcherFollowReservation`,
  `ApplyWatcherTrailReservation`, `ApplyHusbandRotation`, `ApplyThread`, `ApplyCoverStarterReservation`,
  `ApplyPrivateRouteReservation`, `IsSceneInterruption`, Scene Continuity Stand-Down), `AgentPolicy.cs` (D-613),
  `AgentDirector.cs`, `EncounterPhase.cs`, `ContractBuilder.cs`, `SceneBoundary.cs`, `StateCommitter.cs`,
  `DramaStepOrchestrator.cs`, `DramaStepOrchestrator.Retry.cs`, `AffairPlacement.cs`, `ReasonEvaluation.cs`,
  `ReasonMood.cs`, `CatalogValidator.cs`, `GenesisDraftBuilder.cs`, `DramaPromptBuilder.cs`,
  `DramaScenePromptBuilder.cs`, `AdvanceResponse.cs`, `HusbandStanceBinding.cs`, `WatcherReturn.cs`.
- Key content: `conceal.watcher.follow*.md`, `conceal.watcher.take.md`, `conceal.watcher.trail.md`,
  `world.commit.a-private-room.md`, `brief.slip-away.md`, `cover.pair.take.md`, `world.join-the-party.md`,
  `husband.look-for-wife.md`, `husband.hears-something.md`, `husband.interrupt-unaware.md`,
  `husband.encourage.md`, all 11 `facilitate.*.md`, `om.touch.md`, `display.pretends.md`, `display.unaware.md`,
  11 `publicfacade.*.md`, `stag.*.md`, `watch.*.md`, `cuckold.excludes-him.md`, `FactType/observed-interaction.md`,
  `FactType/missed.md`, `FactType/facilitated.md`, all 5 `ReasonDefinition/reason.*.md`, `EngineSettings/engine.md`.
- Historic plans: `WATCHER-HUSBAND-PATH-PLAN.md`, `D572-HUSBAND-PERMISSION-PLAN.md`,
  `D-613-HUSBAND-ALIGNMENT-SCALING-PLAN.md`, `D-618-REASON-EVALUATION-FIX-PROPOSAL.md`,
  `D592-DISPLAY-WITNESS-AWARENESS-PLAN.md`, `D-604-PUBLIC-PROSE-KNOWLEDGE-BOUNDARY-INVESTIGATION-AND-PLAN.md`,
  `DRAMA-VENUE-FIT-PLAN.md`, `D-619-SILENT-WATCH-AND-WRITER-CONTEXT-PLAN.md`.

---

## 12.1 Second evidence session — `0bafd771` (different presets)

**Presets** `[journal: DramaGenesisSeeds]`: Becky `wife.devoted` + `sexself.swinger` (conscience 99.65, boundary
85.44, guiltProneness 85.19; compersion 93.66, exhibitionism 76.85); Ken `husband.caring` + `sexself.swinger`
(attentiveness 94.05, perceptiveness 47.67, voyeurism 23.96, encouragement 38.75, compersion 87.87, conscience 94.06);
Dean `om.dominant` + `sexself.sharing` (assertiveness 87.13, discretion 8.25). Head 9, pack 2.0.44.

**What worked** `[journal]`:
- Step 3 `husband.encourage` — Ken's proposal utility 1.0, chosen over the wife's display 0.93 and the other man's
  0.85; the page gives the "it's allowed" permission speech and Becky hears it. The preset produces a husband beat.
- Step 4 `display.kneel` — Ken's propensity `(47.67 + 94.05)/2 / 100` = 0.709; the DisplayWitness resolves `misses`
  and the page has him at the sideboard, back turned, reading a label. The miss is a decided perception, not an
  absence.
- Step 9 `facilitate.look-away` — Ken turns his shoulder and phone, his private says "I could get up and cross the
  room and stand at her shoulder ... and I will not"; the compersion/no-watch form, with no `concealed`/`watch-response`/
  follow. The covered acts at 7-8 stay behind the forty-inch oak.

**What fell apart** `[journal; code]`:
- **F1 — the permission is state-inert.** Step 3 writes only `told {a: husband, b: wife}`; no `husband-stance`
  (`permits`/`passive-allow`), no `encouragement-known`/`accepted`, no `SituationKnowledge.Open`; the encounter frame
  is the ordinary `policy.public.covered.brief` with `husbandRole: Outsider`. The wife's privates at 6-9 read as a
  covert affair ("I have never done this to Ken ... the stone of it sits in my chest") despite the swinger sexual self
  and the husband's permission. Second night proving the D-572 gap (plan §7/R8/Q12); the permission is "may", the
  motive "why".
- **F2 — compersion does not open the facilitator beats.** Ken's compersion 87.87 / encouragement 38.75: the
  facilitate intention/precondition gates read encouragement only (`give-the-room` >= 50, `encourage-him` >= 55,
  `arrange-to-watch` >= 45 + accepted offer, `ask-for-it` >= 60, `retire-early` >= 45); only `look-away` (>= 35) is
  eligible. The D-613 utility scales facilitating on `max(encouragement, compersion)` but the content gate does not;
  the no-watch give-room beat was ineligible on intention. This is the plan's D8/motive-gate item (§6.4, Q9).
- **F3 — the encounter stalls at step 9 and hard-crashes with `DRAMA-SEL-002` on step 10.** At step 9 the frame is
  `actBudget 2`, `beatsRemaining 0`; the two acts were both `1f` (clothed touch) and the wife's arousal 52.86 is below
  the manual threshold (~62 from boundary 82.73/conscience 94.30), so manual/oral/penetrative are ineligible and
  `finish.him`/`finish.her` fail `finish:no-permitted-move` (open act `1f` is not finishable). The route
  `cover.pair.slip` is eligible, but the husband's `facilitate.look-away` (1.0) wins over the route (0.60) and the
  other man (0.587). Generating the next beat (step 10) then throws a hard crash:
  `DRAMA-SEL-002 Open encounter has no eligible ladder act, finish, or route-out (act '1f', scene 1, kind 'facade', budget 2/2). encounter:no-act-or-finish; world/social beats may not take the encounter's beat. no eligible storylet: 'act.bare-skin' failed [preconditions]`
  `[operator/app error; code: StoryletSelector.EnforceOpenEncounterHasAction:5714-5826]`. Mechanism `[code]`:
  `SceneExitRouteNeeded` (`StoryletSelector.cs:5466-5505`) returned false because `act.grind.bare.other` (2e) was
  eligible at step 9; `ApplyLadderOwnsTheOpenAct` returned early on `FinishPending == true` (`:2147`), letting
  `facilitate.look-away` steal step 9; then on step 10 `ApplyPrivateRouteReservation`'s `routeOwesStuck`/`routeOwesCover`
  both require `FinishPending == false` (`:5055, 5078`) and `EnforceOpenEncounterHasAction` threw `DRAMA-SEL-002`.
  **The `SceneExitRouteNeeded` / `FinishPending` route deadlock is a separate encounter-lifecycle defect; Husband
  Agency adds the G17 `FinishPending` facilitator guard and G18 `EnforceOpenEncounterHasAction` interrupt-event
  exemption.**
- **F4 — knowledge is inconsistent with the state.** No `observed-interaction` at steps 2/5, no `noticed`, no `missed`
  (only the display miss), no `hides-knows`, no `husband-stance`; yet at step 9 the husband's private knows "whatever
  she is doing at that oak". The writer inferred awareness from the permission/context; the state has none. This is
  the plan's Witness (§4.1) gap.
- **F5 — the facilitator is late.** Steps 7-8 already show Ken at the far couch with his back turned; the
  `facilitate.look-away` fires only at step 9 after the budget is spent. The form is right; the seam (S2 encounter
  open, §4.4) was missed — the facilitator became the budget-spent transition beat instead.

**Follow-ups**: file F3 separately (budget-spent finish/route stall with an open warm-up act and an eligible
finishable act; Husband Agency adds the `FinishPending` facilitator guard in §13 G17 so a facilitator cannot steal the
budget-spent beat); use `0bafd771` as the second evidence case for D-621 (F1 -> R4 minimal permission bridge / D-572,
F2 -> Slice 3 compersion gates, F4 -> Slice 1 `HusbandWitness`, F5 -> Slice 3 S2 seam). The notes are at
[0bafd771-beat-by-beat-notes.md](../../../artifacts/analysis/0bafd771-beat-by-beat-notes.md).

## 12.2 Post-first-encounter evidence — `75d271ec` head 12–42 (scope boundary & two agency-blocking bugs)

Session `75d271ec` continued through head 42 across `enc:27:2` (steps 27–39, closed `declared` with 0 acts) and
`enc:40:3` (steps 40–42, open with 0 acts) `[journal: 75d271ec-beat-by-beat-notes.md]`. Code verification separates
**two defects that directly break Husband Agency** (folded into §13 G15/G16 and §15) from **six non-agency defects**
that belong in separate backlog items:

- **Folded into Husband Agency (G15 — stale `concealed`):** Step 26 `conceal.watcher.take.predatory` writes
  `concealed{agent: Ken, cover: dark}`. Because `enc:27:2` closes `declared` with no terminal finish,
  `WatcherReturn.AwaitingReturn` (`WatcherReturn.cs:141-204`) never fires, and open husband beats at steps 35
  (`husband.watchful`) and 38 (`husband.keeps-it-secret`) never release concealment. Result: `IsConcealed(Ken)` stays
  `true` permanently, **silently disabling `HusbandWitness`/`DisplayWitness`**, marking `enc:27:2` and `enc:40:3`
  `husbandRole: Absent`, and blocking `conceal.watcher.follow*`/`trail` (`not hidden(husband)`).
- **Folded into Husband Agency (G16 — `HusbandStanceBinding` bypass):** At step 37 (`display.reach-up`), Ken was not
  bound in `plan.RoleBindings` (because stale `concealed` returned `null` from `DisplayWitness`), and
  `HusbandStanceBinding.KeepForTheBoundHusband` (`HusbandStanceBinding.cs:29-32`) returns all facts **unfiltered** when
  `"husband"` is absent from `plan.RoleBindings` — committing `husband-stance {a: Dean, b: Becky, stance: watches,
  knownToWife: true}` and corrupting `HusbandStance.Current`. Fix: resolve the session's cast husband from
  `state.Agents` so any non-husband `husband-stance` is always discarded regardless of beat bindings.
- **Separate non-agency defects (file independently; do not conflate with D-621):**
  1. Second/third-encounter non-act loop (`om.asks-again` 1.275 outscoring eligible acts under pick-is-law).
  2. `wife.waiting` step 30 semantic stop overrun with 4 `discardedMustNots` and discarded `intimacy-step`
     (verifier/extraction state-prose divergence).
  3. `act.touch.clothed*` permanently blocked after step 13 by append-only `not exists(fact('garment-removed', ...))`
     despite step-23 re-dressing (`garment-worn`).
  4. `frame.camera.plant.watching` step 29 dangling (never viewed).
  5. Step 18 `alibi` fact (`"garden"`) vs prose (`"kitchen"`) mismatch (adjacent note for Slice 2 alibi wording).
  6. Step 21 attempt 1 location-drift (repaired cleanly on attempt 2) and step 10 minor walk-prose `moved{garden}`.
  7. `0bafd771` F3 `SceneExitRouteNeeded` (`StoryletSelector.cs:5466-5505`) + `ApplyPrivateRouteReservation`
     `FinishPending == false` guard (`StoryletSelector.cs:5055, 5078`) escalating into the step-10 hard crash
     `DRAMA-SEL-002 Open encounter has no eligible ladder act, finish, or route-out (act '1f', scene 1, kind 'facade', budget 2/2). encounter:no-act-or-finish; world/social beats may not take the encounter's beat. no eligible storylet: 'act.bare-skin' failed [preconditions]`.

---

## 13. Code-verified gap audit & solutions (2026-12-31 review)

Every gap below was verified directly against the live codebase and content pack on 2026-12-31 before handoff.

| ID | Severity / Class | Verified Finding | Resolution Persisted in Plan |
|---|---|---|---|
| **G1** | **CRITICAL** (`SPEC/CODE MISMATCH` + `DESIGN GAP`) | `[code]` `conceal.watcher.follow.md`, `.hunting.md`, `.ashamed.md`, and `StoryletSelector.ApplyWatcherFollowReservation` (`StoryletSelector.cs:5919`) have **no disposition gate** (`affect.tension >= 0` only). D-608 flipped `hidden(husband)` to `not hidden(husband)`, dropping the indirect `voyeurism >= 45` gate inherited from `conceal.watcher.take.md`. An oblivious or attentive compersion no-watch husband can still be force-reserved into `follow`, violating R9. | Restore explicit watching-motive gate (`voyeurism` / `jealousy` / `humiliation`) + no-watch exclusion on all three `conceal.watcher.follow*` variants (§0, §6.5, §7 R5, §9 R1). |
| **G2** | **CRITICAL** (`DESIGN GAP` — blocked dependency) | `[code]` `DRAMA-VENUE-FIT-PLAN.md` (D-384) is `Status: PLAN — reconciled, NOT approved, NOT implemented` with 13 open operator decisions; neither `LocationDefinition.InterruptionOdds` nor `ScenarioEnvironment.HusbandPresence` exists in `Domain/RolePlay/Drama/`. | Decouple Slice 4 via Ruling R2: Option A (recommended) uses existing `WalkIn`/`Traffic`/`EncounterRisk` + `AffairPlacement.PresenceFor` + required UI-backed `EngineSettings.husbandInterrupt` on stream `husband-interrupt`; Option B defers Slice 4 behind D-384 (§6.3, §7 R7, §9 R2). |
| **G3** | **CRITICAL** (`IMPLEMENTATION GAP` + `DESIGN GAP`) | `[code]` `husband.interrupt-unaware.md` has two silent dead-ends: (1) its sole tag `agenda:oblivious` is absent from `AgentPolicy.HusbandAlignment` (`0.20`), `EncounterPhasePolicy.Serves` (`phase:not-the-encounter`), and `StoryletSelector.IsSceneInterruption` (dropped by `ApplyLadderOwnsTheOpenAct`, `ApplyThread`, and Scene Continuity Stand-Down), and it binds no `other` role; (2) its `interrupted` fact has **zero** consumers in `Domain/RolePlay/Drama/`, and `SceneBoundary.RoomInterruption` (`SceneBoundary.cs:1323-1371`) only closes when an active `cover` fact has a `clear` sightline — leaving `Private` rooms open with the husband inside; `SceneBoundary` has no "pause" state. | Add interrupt tag to `IsSceneInterruption` / `EncounterPhasePolicy.Serves` + dedicated event reservation before `ApplyLadderOwnsTheOpenAct`; wire `interrupted` in `SceneBoundary.CloseReason` (close `Private` as `InterruptionReason` preserving D-283 `unfinished`; hold/sightline-check `Facade`); handle `other` role (§6.3, §7 R7, §9 R2). |
| **G4** | **CRITICAL** (`SPEC/CODE MISMATCH` + `IMPLEMENTATION GAP`) | `[code]` `brief.slip-away.md` (primary private opener) was omitted from §6.2/R4: its contract forbids explaining / husband noticing and writes `slipped-away{how: 'unnoticed'}`, which `WatcherTrailCue.Pending` (`WatcherTrailCue.cs:23`) and `conceal.watcher.trail.md` consume even when missed. Also `cover.pair.take.md` hardcodes `"(and her husband, if present) ... unaware"`, which contradicts a Slice 1 witness `sees` clause (`DRAMA-VER-001` conflict). | Bring `brief.slip-away.md` into Slice 2 and unify `WatcherTrailCue` + `ApplyWatcherFollowReservation` onto one perceived-departure cue; bring `cover.pair.take.md` and `frame.cover.take.md` into Slice 1 to remove hardcoded husband-unaware clauses (§6.1, §6.2, §7 R2/R4/R5). |
| **G5** | **HIGH** (`DESIGN GAP` + `IMPLEMENTATION GAP`) | `[code]` Five witness-pipeline gaps: (1) D-604 Workstream A is **unimplemented** (`ViewBuilder.Perceives` leaks `Public` facts across steps/locations); (2) plan-time `DisplayWitness` (`DramaStepOrchestrator.cs:1193`) vs commit-time `DiscoveryObservation` (`StateCommitter.cs:813`) risks dual authority, and step-2 `courted` on `world.join-the-party` was prose-extracted; (3) `FactType/missed.md` is an `Observable`, prose-extracted display-target miss fact; (4) non-rendered witness beats leave **no** `ActorMemoryBuilder` prose memory for the husband's future writer prompts; (5) `StepPlan`/`RetryProseAsync` parity and multi-other-man (`DramaRoles.OtherBindings`) were unspecified. | Explicit witness-eligible beat scope (excluding covered facade acts, concealed husband, husband-initiated beats); single authority (`DiscoveryObservation` reads `plan.HusbandWitness`); dedicated `Private`/`Backstory` `witness-response` fact; project non-rendered `sees`/`hears` records into husband's prompt view; persist on `StepPlan` with `RetryProseAsync` and `OtherBindings` parity (§6.1, §7 R1–R3). |
| **G6** | **HIGH** (`DESIGN GAP` + `IMPLEMENTATION GAP`) | `[code]` Five selection passes block husband moves (plan only named `ApplyLadderOwnsTheOpenAct` and `ApplyThread`): D-590 widened `ApplyLadderOwnsTheOpenAct` onto S2 (`IsOpen && 0 acts`); Scene Continuity Stand-Down (`StoryletSelector.cs:1788`) blocks `husband.encourage`, `couple-time`, `interrupt-unaware`, `stag.*` at S1 & S2; `ApplyCoverStarterReservation` force-reserves S1; `ApplyPrivateRouteReservation` / `ApplyWatcherFollowReservation` force-reserve S3. Also seams S1–S4 lacked I-18-safe committed-state predicates. | One pure `EncounterSeam.Of(state, request)` classifier (zero counters: `!IsOpen`, `IsOpen && OpenActCode is null && ActBeatsInScene == 0 && !HusbandFacilitated`, `RouteCompletedAtStep == headStepIndex`, `PostEncounter`) consumed across all five passes (§6.3, §7 R6). |
| **G7** | **HIGH** (`IMPLEMENTATION GAP` + `DESIGN GAP`) | `[code]` Four facilitator gaps: (1) `facilitate.give-the-room*` and `retire-early` write `opportunity-change{why: 'husband-left'}` and say *"he has withdrawn"* but have **no move effect** (`HusbandVisible` stays true); (2) 11 `facilitate.*.md` files exist (including `.eager`/`.reluctant` variants; `.eager` has duplicate `affect.arousal +2`); (3) `AgentPolicy.HusbandAlignment` (`AgentPolicy.cs:525`) checks `content:facilitate` before `agenda:watchful`, scoring covert voyeur watch-facilitation on `max(encouragement, compersion)` instead of `voyeurism`; (4) no committed state blocks `conceal.watcher.*` after a compersion no-watch beat. | Update all 11 files + remove `.eager` duplicate; add explicit husband withdrawal move on `give-the-room*`/`retire-early`; scale covert watch-facilitation on `voyeurism` in `HusbandAlignment` (the new covert beat only — D-613 amendment, ruled); write encounter-scoped no-watch marker (`facilitated{mode: 'no-watch'}` only; the stance alternative is rejected) and exclude `conceal.watcher.*` on it (§6.4, §7 R8/R9). |
| **G8** | **MEDIUM-HIGH** (`DESIGN GAP` + `IMPLEMENTATION GAP`) | `[code]` `FactType/observed-interaction.md` has no `loc` or `scene` args for destination/encounter grounding; `husband.look-for-wife.md` is an **open unconcealed walk-in find** (`move_to`), not a covert search feeding `conceal.watcher.follow` (only `husband.hears-something.md` writes `overheard` covertly). | Add optional `loc`/`scene` to `observed-interaction`, grounded from `LocationMap`; add `FollowGround` contract clause; keep `husband.hears-something` as covert ear -> `trail` and `husband.look-for-wife` as open walk-in search (§6.2, §7 R4/R5). |
| **G9** | **MEDIUM-HIGH** (`IMPLEMENTATION GAP` — shared primitive) | `[code]` `hides-knows` has **28** storylet consumers + C# readers (`DisplayWitness`, `SituationKnowledge`, `ContractBuilder`, `DiscoveryGround`); `attentiveness <=` has **13** storylet consumers — including **`om.touch.md`** (`attentiveness <= 45`), which locks out the other man's covered touch for observant husbands. Unscoped removal of `hides-knows` would regress D-321/D-336 (session `45e7a979`). | Keep `hides-knows` intact everywhere except narrowing D-321/D-336 on `husband.look-for-wife`/`hears-something` to current-encounter watching; replace `attentiveness <= 45` on `om.touch.md` and `publicfacade.*.md` with cover/witness state; require one regression test per consumer family (§6.6, §7 R10). |
| **G10** | **MEDIUM** (`IMPLEMENTATION GAP` — engine contracts) | `[code]` No `EngineSettings` schema/UI config specified for new numeric thresholds (violating no-fallback / `DRAMA-CFG-002` / guided-editor rules); Slice 6 multi-preset harness sweep conflicts with opt-in harness rule **DQ-17 = A** unless separately authorized. | Require UI-backed `EngineSettings.husbandWitness` & `husbandInterrupt` validated in `PayloadSchemaValidator` + `DramaKindDescriptors`; mark Slice 6 strictly operator-authorized acceptance with Medium-integrity `icacls` preflight (§6.7, §7 R11/R13, §8 Slice 6). |
| **G11** | **CRITICAL** (`BUG` / `DESIGN GAP` — D-618 knowledge leak) | `[code]` `content/drama/ReasonDefinition/reason.permission.md` activates on ANY `facilitated` fact (including purely covert `arrange-to-watch` `mode: 'watched'` and `encourage-him` told only to the other man), and live D-618 Phase 3a `ReasonMood` prints *"She feels permitted: he cleared the room..."* straight into Becky's `SELF` and scene `MOTIVES` — leaking hidden husband facilitation (violates `DRAMA-ENGINE-INTENT.md` and I-07). Its `exit` (`conscience >= 60`) also ignores husband `confronts`/`refuses`. | Narrow `reason.permission` `entry` + `facilitated` `progress` to wife-perceivable/explicit modes (`arranged`/`no-watch`/`asked`/`encouragement-known`), excluding secret `watched` & `encourage-him`; add `husband-stance` `confronts`/`refuses` to `exit` (§6.8, §7 R14, §9 R7). |
| **G12** | **HIGH** (`IMPLEMENTATION GAP` — D-618 validator mismatch) | `[code]` `ReasonEvaluation.BindingWithFact` (`ReasonEvaluation.cs:204-213`) binds triggering fact args (`a`, `b`, `mode`, `what`, `how`, `perception`, etc.) at runtime, but `CatalogValidator.ValidateReasonCel` (`CatalogValidator.cs:306-318`) validates `progress[i].condition`/`amount` with only `self` + cast roles — any fact-arg condition fails `PackValidityTests`. | Extend `CatalogValidator.ValidateReasonCel` to add the target `FactType`'s declared arg names to each `progress[i]` `CelContext` + targeted validator tests (§6.8, §7 R14, §15 Slice 3). |
| **G13** | **MEDIUM-HIGH** (`DESIGN GAP` — D-618 role parity) | `[code]` D-618 (`ReasonEvaluation`, `ReasonMood`, `GenesisDraftBuilder`, `CatalogValidator`, prompt builders) is already 100% role-generic (`subjectRole: "husband"` works with zero engine change), yet all 5 shipped `ReasonDefinition` entries target `wife` and 0 target `husband`. Husband motives remain static dispositions with no `MOTIVES` prose or dynamic accrual. | Optionally author `subjectRole: "husband"` `ReasonDefinition` tracks (`reason.husband.voyeur`, `reason.husband.compersion`, optionally `jealousy`) fed by witness/watch/facilitation facts (per Ruling R7; §4.2, §6.8, §7 R15). |
| **G14** | **MEDIUM** (`DESIGN GAP` — D-618 Phase 3b/3c sequencing) | `[code]` Zero storylets read `reason(...)` (grep `reason(` in `content/drama/Storylet/` = 0) and `AdvanceResponse.cs` has zero reason terms; D-618 Phase 3b (storylet `interest`) and 3c (`AdvanceResponse`) are open while Husband Agency finally makes `reason.permission` and `reason.neglect` accrue in play. | Fold D-618 Phase 3b as **Slice 3b** (content-only `interest`/`intention.strength` reads on 6–12 operator-mapped storylets, never preconditions; optionally tie `interrupted{how: 'unaware'}` to `reason.neglect`); keep Phase 3c deferred until post-3b live acceptance (§6.8, §7 R15, §9 R7). |
| **G15** | **CRITICAL** (`BUG` — `75d271ec` head 42 #4) | `[code]` `WatcherReturn.AwaitingReturn` (`WatcherReturn.cs:144-204`) releases `concealed{agent: husband}` **only** after a terminal finish + resolve + `watcher-returned`. When an encounter closes without a finish (`declared`/`separation`/`interruption`) or the husband plays open beats (`husband.watchful`, `husband.keeps-it-secret`), `concealed` stays stuck `true` forever — silently disabling `HusbandWitness`/`DisplayWitness`, marking frames `husbandRole: Absent`, and blocking `conceal.watcher.follow*`/`trail`. | Release `concealed{agent: husband, cover: 'none'}` at commit on non-finish encounter close OR when the husband executes an open non-concealed beat (§6.5, §12.2, §15 Slice 2). |
| **G16** | **HIGH** (`BUG` — `75d271ec` head 42 #5) | `[code]` `HusbandStanceBinding.KeepForTheBoundHusband` (`HusbandStanceBinding.cs:30-33`, called at `DramaStepOrchestrator.cs:7876`) returns all extracted facts **unfiltered** whenever `"husband"` is absent from `plan.RoleBindings` — letting prose extraction commit `husband-stance {a: Dean, ...}` on non-husband-bound beats and corrupt `HusbandStance.Current` (which Husband Agency & `reason.permission` rely on). | Pass the session's cast husband id (from `state.Agents`, role `"husband"`) to `HusbandStanceBinding` so any non-husband `husband-stance` is always discarded even when the husband is unbound (§12.2, §15 Slice 1). |
| **G17** | **HIGH** (`GUARD` — `0bafd771` F3 / F5 + step-10 `DRAMA-SEL-002`) | `[code]` `ApplyLadderOwnsTheOpenAct` returns early when `FinishPending == true` (`StoryletSelector.cs:2147`). Combined with the separate `SceneExitRouteNeeded` (`:5466`) / `ApplyPrivateRouteReservation` (`:5055, 5078`) bug, `facilitate.look-away` (utility 1.0) stole step 9 over `cover.pair.slip` (0.60), and generating step 10 threw `DRAMA-SEL-002` (`act '1f', scene 1, kind 'facade', budget 2/2; encounter:no-act-or-finish`). | Explicitly forbid husband facilitator moves in `EncounterSeam` whenever `FinishPending == true` (S2 requires `OpenActCode is null && ActBeatsInScene == 0 && !FinishPending`); file `SceneExitRouteNeeded` / step-10 `DRAMA-SEL-002` separately (§6.3, §12.1, §15 Slice 3). |
| **G18** | **CRITICAL** (`IMPLEMENTATION TRAP` — `EnforceOpenEncounterHasAction`) | `[code]` `EnforceOpenEncounterHasAction` (`StoryletSelector.cs:5708-5822`) throws `DRAMA-SEL-002` if an open encounter has no eligible ladder act/finish/relocation, exempting **only** `IsOpenEncounterActionCandidate`, `FinishPending` relocations, `owedFrame` route producers, and `ReservedWatcherBeatOwnsThePool` (`watch.join`/`confront`, `follow`, `trail`). A Slice 4 event reservation for `husband.interrupt-unaware` that excludes acts inside an open encounter will **crash with `DRAMA-SEL-002`** unless explicitly exempted here — and the same trap applies to a won S2 seam move (ruled: add `SeamHusbandMoveOwnsThePool`). | Add an explicit `ReservedInterruptEventOwnsThePool` exemption inside `EnforceOpenEncounterHasAction` mirroring `ReservedWatcherBeatOwnsThePool`, plus `SeamHusbandMoveOwnsThePool` for the S2 seam beat, and assert non-throw in `ObliviousInterruptTests` (§15 Slice 4). |

---

## 14. Engine requirements & invariants alignment check

| Binding Rule / Decision | Status After §13 Fixes | Required Invariant Proof |
|---|---|---|
| **North Star** (`DRAMA-ENGINE-INTENT.md`: encounter is goal; personas causal; gates are routes) | Aligned | Distinct observer / oblivious / compersion / in-between outcomes without stalling the encounter. |
| **I-01 No Fallbacks** (`drama-engine.instructions.md`) | Aligned | All numeric witness/interrupt config in persisted `EngineSettings`; missing fields throw `DRAMA-CFG-002`. |
| **I-03 / I-04 Purity & Seeded RNG** | Aligned | Pure `Domain` `decimal` logic; named streams `husband-witness` / `husband-interrupt` journaled on `StepPlan` and preserved on `RetryProseAsync`. |
| **I-06 / I-07 Plan-decided outcomes & `ActorView` isolation** | Aligned (target state; `reason.permission` reads hidden covert facilitation until Slice 3's G11 fix lands) | Witness outcomes decided pre-render; hidden facts on `Private`/`Backstory` only (no D-604 `Public` leak); wife's `DisplayRisk` and `reason.permission` never read husband hidden facilitation/state. A Slice 1 test pins that `Backstory` witness facts never enter the wife's `ActorView`. |
| **I-18 No Script** | Aligned | `EncounterSeam` reads committed encounter state only (`!IsOpen`, `OpenActCode is null && ActBeatsInScene == 0`, `RouteCompletedAtStep == headStepIndex`, `PostEncounter`); zero beat/turn counters. |
| **D-002 Content vs Migration** | Aligned | Edit `content/drama/**` only; do not edit migration converters without explicit operator approval; re-manifest `pack.json` and `drama-seed` `dev.db` only. |
| **D-241 Concurrent Watch / D-363 Mid-Act Ownership** | Aligned | Mid-act stays ladder/finish/watcher/concealment; husband facilitator/confront/join moves play at seams only; no facilitator moves the pair mid-act. |
| **D-271 Open Stag Consent / D-534 & D-601 Cover** | Aligned | Open-stag `arrange-to-watch` keeps `offer-answered{accepted}`; covered facade acts stay hidden from openly co-present husband. |
| **D-608 / D-609 (the follow rulings this plan amends)** | Aligned with carve-outs | D-608 made `conceal.watcher.follow*` concealment-establishing and ungated on `hidden(husband)`; D-609 reserves the follow first after a private relocation and closes the window after scene close. R1 restores the motive gate the D-608 flip dropped (ruled); R5's perceived-cue requirement exempts the already-concealed watcher so D-609's landed chain (session `52b3225c`) is preserved; D-609's timing (follow owns the next beat, open-scene only) is untouched. |
| **D-613 Regular Mechanics** | Aligned (D-613 amended for the covert watch-facilitation subset by R4 — separate DECISIONS entry) | Seams are eligibility windows competing on `AgentPolicy` utility; only the oblivious interrupt is an authored venue event; the new `facilitate.arrange-to-watch.covert` scales on `voyeurism` while the existing no-watch covert forms keep D-613's `max(encouragement, compersion)`. |
| **D-604 public-prose / knowledge boundary** | Aligned (machinery, not E's residue scope) | Witness facts stay on `Private`/`Backstory` while Workstream A is unbuilt; the reconciler guard closes the prose-minted-noticing hole for witness beats (Workstream B); the prompt projection follows Workstream C's writer side; the decided-perception machinery is what a future Workstream E (residue) would reuse. |
| **D-618 Runtime Reasons (Phase 1+2+3a live; 3b/3c open)** | Aligned | Reuse live `ReasonEvaluation` + `ReasonMood` without a second motive framework; fix `reason.permission` leak + `ValidateReasonCel` fact-arg bindings; Phase 3b stays `interest`/`intention.strength` only (never precondition vetoes); Phase 3c deferred. |
| **Code Change = Design Doc Change + Shared-Primitive Rule** | Aligned | Same-pass updates to intent/reference/selection/D-604/D-618/backlog/holistic/decisions/outcomes-plan §7 + per-consumer-family tests. |

---

## 15. Implementation agent handoff specification

**Precondition before touching any code or content:** Operator rulings **R1–R7** are **recorded and approved
(2026-12-31, §9.3, DECISIONS D-621)**; the precondition is satisfied. Execute Slices 1–5 (including Slice 3b once its
mapping table is operator-approved) in order; do **not** publish/restart the web app or run Slice 6 harness sessions
unless separately authorized.

### Slice 1 — Generalized Plan-Time `HusbandWitness` (Public Surface)
- **Code:**
  - `DreamGenClone.Domain/RolePlay/Drama/Director/HusbandWitness.cs` (or generalized `DisplayWitness.cs`): plan-time
    `Resolve` on witness-eligible public wife–other beats (excluding covered facade acts, concealed husband, and
    husband-initiated beats), using `DramaRoles.OtherBindings` and named stream `husband-witness`.
  - `EngineSettings.cs`, `PayloadSchemaValidator.cs`, `DramaKindDescriptors.cs`, `content/drama/EngineSettings/engine.md`:
    add required, UI-backed `husbandWitness` settings block (`DRAMA-CFG-002` on missing/invalid).
  - `PlanRecords.cs`, `DramaStepOrchestrator.cs`, `DramaStepOrchestrator.Retry.cs`, `DramaPromptBuilder.cs`: persist
    `HusbandWitness` on `StepPlan`, reuse verbatim on `RetryProseAsync`, emit `ExtraEffects`, project non-rendered
    `sees`/`hears` witness records into husband's `SELF`/`BELIEFS` view (never wife's).
  - `ContractBuilder.cs`: extend `SceneContractFor` with shared writer/verifier observer clauses and explicit miss
    reasons.
  - `DiscoveryObservation.cs`: read `plan.HusbandWitness` as single authority (suppress on `misses`; commit
    `observed-interaction` on `Backstory` for `sees`/`hears`).
  - `HusbandStanceBinding.cs` & `DramaStepOrchestrator.cs:7876` (G16): resolve cast husband from `state.Agents` so
    wrong-actor `husband-stance` claims (e.g., `a: Dean`) are always discarded even when `"husband"` is unbound
    (keep the helper's no-binding contract for fixture/preview callers; only the live call site resolves the cast
    husband).
  - `FactReconciler` (Q9 guard, D-619 pattern): discard prose-minted `noticed`/`discovered`/`evidence-found` (and
    equivalent husband perception facts) by name on witness-eligible beats where `plan.HusbandWitness` decided
    `misses`, journaled in the extraction discards.
- **Content:**
  - New `content/drama/FactType/witness-response.md` (`Private`/`Backstory`, engine-owned; do not overload `missed.md`).
  - Tag `content/drama/Storylet/world.join-the-party.md` (`observable:public-exchange` / witness-eligible).
  - Update `content/drama/Storylet/cover.pair.take.md` and `frame.cover.take.md` to remove hardcoded husband-unaware
    clauses.
- **Targeted Tests:** `HusbandWitnessTests` (sees/hears/misses, miss reason, D-534 covered-act exclusion, concealed
  exclusion, multi-other-man binding, wife-risk isolation, `RetryProse` determinism, `Backstory` witness facts never
  enter the wife's `ActorView`) + `HusbandStanceBindingTests`
  (unbound husband beat discards `a: other` stance) + the reconciler guard test (prose `noticed` over a decided miss
  is discarded and journaled) + `DisplayWitness` / `DiscoveryObservation` / `ContractBuilder` /
  `PayloadSchemaValidator` / `DramaKindDescriptors` / `PackValidityTests`.

### Slice 2 — Grounded Departure, Wife Alibi & Unified Follow/Trail Cue
- **Code:**
  - `DiscoveryObservation.cs`: write `observed-interaction{kind: 'departure', how, loc, scene}` grounded via
    `LocationMap` adjacency/sightline/sound (`loc: 'unknown'` when missed/unseen route).
  - `WatcherTrailCue.cs` & `StoryletSelector.cs`: unify `ApplyWatcherTrailReservation` and
    `ApplyWatcherFollowReservation` onto the perceived departure/overheard cue for the **non-concealed** consumer;
    the already-concealed watcher keeps its existing cue (the R5 carve-out — either `slipped-away` stays valid for
    the concealed lane alone, or the concealed lane grounds the cue via `WatcherPass`/vantage); never crush eligible
    compersion no-watch or search moves when follow does not apply.
  - `WatcherReturn.cs` / `StateCommitter.cs` (G15): release stale `concealed{agent: husband, cover: 'none'}` on
    non-finish encounter close (`declared`/`separation`/`interruption`) and when the husband executes an open
    non-concealed beat (`husband.watchful`, `husband.keeps-it-secret`, `husband.couple-time`, `husband.check-in`,
    `husband.encourage`, `facilitate.give-the-room*`).
  - `ContractBuilder.cs`: inject `FollowGround` clause naming how the husband knows `{place}`.
- **Content:**
  - `content/drama/FactType/observed-interaction.md`: add optional `loc` (Text) and `scene` (Number).
  - `content/drama/Storylet/world.commit.a-private-room.md` AND `brief.slip-away.md` (plus any variants): require
    alibi/concern when husband is co-present; drop unconditional `"unnoticed"` assertions.
  - `content/drama/Storylet/conceal.watcher.follow.md`, `.hunting.md`, `.ashamed.md`, and `conceal.watcher.trail.md`:
    require perceived departure (`loc != 'unknown'`) or `overheard` for the non-concealed consumer, watching-motive
    gate (R1 thresholds 45: base `voyeurism`, `.hunting` `jealousy`, `.ashamed` `humiliation`), and no-watch
    exclusion.
- **Targeted Tests:** `DepartureCueAndFollowTests` (seen adjacent departure -> grounded follow; missed departure -> no
  follow, search eligible; compersion no-watch -> no follow/trail; oblivious -> no follow; `slipped-away` D-589
  route-opener non-regression; G15 non-finish close & open husband beat release `concealed` so next encounter is not
  `husbandRole: Absent`) + `WatcherFollowReservationTests` (D-609/D1-a: the concealed take → slip → follow chain
  still reserves) + the D-487/D-488/D-489 `WatcherTrailCue` repeat/return/post-window regressions + `WatcherTrail` /
  `WatcherReturn` / `StoryletSelector` / `PackValidityTests`.

### Slice 3 — State-Driven Seam Eligibility (`S1–S4`), Facilitator Motive Re-Gating & D-618 Reason Fixes
- **Code:**
  - New `DreamGenClone.Domain/RolePlay/Drama/Director/EncounterSeam.cs`: pure committed-state S1–S4 classifier (zero
    counters; explicitly excludes facilitator beats when `FinishPending == true` per G17; **bounded one-per-scene at
    S1 and one-per-encounter at S2** per the D-590 amendment).
  - `StoryletSelector.cs`: wire `EncounterSeam` into `ApplyLadderOwnsTheOpenAct`, `ApplyThread`, Scene Continuity
    Stand-Down, `ApplyCoverStarterReservation`, and `ApplyWatcherFollowReservation`; **state the pass-order analysis**
    (how the seam move survives watcher reservations 16–18, thread 27, continuity 31, alternation 33, rotation 34,
    recent-repeat 35, stated-intention 36, route-opener 37 and the cover-starter reservation 38 — see the selection
    spec) and add one selector test per surviving pass family. Add **`SeamHusbandMoveOwnsThePool`** to
    `EnforceOpenEncounterHasAction` (mirroring `ReservedWatcherBeatOwnsThePool`) so a won S2 seam beat never throws
    `DRAMA-SEL-002`.
  - `EncounterPhase.cs` & `AgentPolicy.cs`: scale covert voyeur watch-facilitation on `disposition.voyeurism` in
    `HusbandAlignment` for the new covert beat only (D-613 amendment, ruled; verify the `content:watch` consumer
    list if that tag is used).
  - `CatalogValidator.cs` (`ValidateReasonCel`): bind the target `FactType`'s declared arg names into each
    `progress[i]` `CelContext` so fact-arg conditions validate cleanly alongside `ReasonEvaluation.BindingWithFact`.
- **Content:**
  - All 11 `content/drama/Storylet/facilitate.*.md` files: motive-gated intention + precondition; explicit husband
    withdrawal move on `give-the-room*`/`retire-early` clearing `HusbandVisible`; encounter-scoped no-watch marker;
    remove duplicate `affect.arousal +2` in `facilitate.give-the-room.eager.md`.
  - `content/drama/Storylet/husband.encourage.md` (if R4 Option A approved): add `husband-stance{a: husband, b: wife,
    stance: 'permits', source: 'engine', knownToWife: 'true'}` to `lands` outcome (fixes `0bafd771` F1).
  - New `content/drama/Storylet/facilitate.arrange-to-watch.covert.md` (if ruled in R4; keep open-stag
    `facilitate.arrange-to-watch.md` `offer-answered` untouched).
  - `content/drama/FactType/facilitated.md` (`mode: 'no-watch'`), `DimensionDefinition/agent.disposition.encouragement.md`.
  - `content/drama/ReasonDefinition/reason.permission.md`: narrow `entry` + `facilitated` `progress` to
    wife-perceivable/explicit modes (`arranged`/`no-watch`/`asked`/`encouragement-known`, plus `husband-stance{permits,
    knownToWife: 'true'}` if R4 Option A), excluding covert `watched` & `encourage-him`; add `confronts`/`refuses` to
    `exit`.
  - Optional (per R7): new `content/drama/ReasonDefinition/reason.husband.{voyeur,compersion}.md` (`subjectRole:
    "husband"`).
- **Targeted Tests:** `EncounterSeamTests` (S1/S2 eligibility, one-per-scene/one-per-encounter bounds, mid-act D-363
  still blocks facilitator, `FinishPending`
  G17 blocks facilitator from stealing budget-spent beat, no frame reset, observer & caring-swinger presets eligible at
  S2 for voyeur or compersion, open-stag D-271 intact, `give-the-room` clears `HusbandVisible`, a won S2 seam beat
  passes `EnforceOpenEncounterHasAction`) + `EscalationIsNeverExcludedTests` + `ReasonEvaluationTests` (covert
  `mode: 'watched'` does NOT activate/pay `reason.permission`;
  `arranged`/`no-watch`/`asked`/spoken `permits` DOES; `confronts`/`refuses` exits; husband-side tracks accrue and
  render via `ReasonMoodTests`) + `CatalogValidatorTests` + `AgentPolicyTests` + `AgentDirectorTests` +
  `PackValidityTests`.

### Slice 3b — D-618 Phase 3b Targeted Reason Reads (Content-Only, per Ruling R7)
- **Content:** Add `reason(wife, 'reason.permission').progress` / `reason(wife, 'reason.neglect').progress` (and
  husband reasons if approved in R7) to `interest` and/or `intention.strength` of the operator-mapped 6–12 storylets
  (never in `preconditions` as vetoes). Keep D-618 Phase 3c (`AdvanceResponse` formula knobs) deferred until post-3b
  live acceptance.
- **Targeted Tests:** `PackValidityTests` + targeted selector/interest sensitivity tests confirming high reason
  progress lifts matching storylets without gating any beat out.

### Slice 4 — Oblivious Interrupt Event (per Ruling R2)
- **Code:**
  - `EngineSettings.cs`, `PayloadSchemaValidator.cs`, `DramaKindDescriptors.cs`, `engine.md`: required UI-backed
    `husbandInterrupt` settings (Option A) + named stream `husband-interrupt` (or wait for D-384 under Option B).
  - `StoryletSelector.cs`, `EncounterPhase.cs`, `AgentPolicy.cs`: interrupt tag in `IsSceneInterruption` / `Serves`,
    event reservation before `ApplyLadderOwnsTheOpenAct`, AND explicit `ReservedInterruptEventOwnsThePool` exemption in
    `EnforceOpenEncounterHasAction` (`StoryletSelector.cs:5708-5822`, per G18 — prevents `DRAMA-SEL-002` when the
    interrupt event owns an open encounter's beat).
  - `SceneBoundary.cs`: consume `interrupted` fact in `CloseReason` (`Private` closes as `InterruptionReason`
    preserving `unfinished`; `Facade` respects cover sightline).
- **Content:**
  - `content/drama/Storylet/husband.interrupt-unaware.md`: interrupt tag + `other` presence handling.
- **Targeted Tests:** `ObliviousInterruptTests` (seeded trigger/miss determinism, triggered interrupt inside an open
  encounter passes `EnforceOpenEncounterHasAction` without throwing `DRAMA-SEL-002`, `Private` close with
  `unfinished`, `Facade` sightline behavior, non-oblivious excluded) + `SceneBoundaryTests` + `PackValidityTests`.

### Slice 5 — Shared-Primitive Gate Clean-Up
- **Content:**
  - `content/drama/Storylet/husband.look-for-wife.md` & `husband.hears-something.md`: narrow D-321/D-336 guard to
    current-encounter watching (keep `hides-knows` unchanged on all other 26 storylets and C# consumers).
  - `content/drama/Storylet/om.touch.md`, 11 `publicfacade.*.md` files, `display.unaware.md`, and `display.pretends.md`:
    replace static `attentiveness <= 39/45` and `plain` gates with cover/witness state.
- **Targeted Tests (one per consumer family):** D-321/D-336 non-regression, `SituationKnowledge` `hides-knows`
  intact, `om.touch` observant-husband-under-cover, `publicfacade.*`, `display.pretends`, plus `AwarenessPass` /
  `DisplayWitness` regression coverage for the replaced display gates, `PackValidityTests`.

### Mandatory Closing Steps (Same Pass as Implementation)
1. Re-manifest `content/drama/pack.json` and run `helpers/dbq.ps1 drama-seed` against `dreamgenclone.dev.db` only
   (never `dreamgenclone.snapshot.db`; never edit converters without operator approval).
2. Run **targeted** `dotnet test DreamGenClone.Tests --nologo --filter "..."` per slice (never the full suite); report
   any pre-existing reds separately.
3. Update in the same pass: `DRAMA-ENGINE-INTENT.md`, `ENCOUNTER-ENGINE-REFERENCE.md` (and `NIGHT-INVARIANTS.md` if an
   invariant changes), `ENCOUNTER-ACT-SELECTION-ORDER-COOLDOWN-SPEC.md` (including the stale
   `EnforceOpenEncounterHasAction` line anchor: actual def is `StoryletSelector.cs:5708`),
   `WATCHER-HUSBAND-PATH-PLAN.md` (the R1 gate + R5 carve-out amend the follow spec),
   `D572-HUSBAND-PERMISSION-PLAN.md` (mark Q2/Q1-A answered by the D-621 Option A bridge),
   `D-604-PUBLIC-PROSE-KNOWLEDGE-BOUNDARY-INVESTIGATION-AND-PLAN.md`,
   `D-618-REASON-EVALUATION-FIX-PROPOSAL.md`, `DRAMA-BACKLOG.md` (D-621 + D-618 status),
   `HOLISTIC-STATE-2026-11-29.md` (§2/§4 re-stamp), `DECISIONS.md` (the D-621 entry records R1–R7 plus the **D-590**,
   **D-613**, and **D-608/D-609** amendment notes; D-613's stale "implementation pending" status line and D-613a's
   supersession by D-618's fact-based entry are corrected there), and
   `CHARACTER-DRIVEN-OUTCOMES-PLAN.md` (§7 SESSION LOG).
4. Do **not** publish/restart the web app or run Slice 6 harness sessions until separately authorized (and run the
   `icacls` Medium-integrity preflight before any live harness write).

### Implementation status (2026-12-31)

- **Slices 1–5 + 3b: LANDED; IG-01..IG-14 remediation landed** in pack `drama-core@2.0.47` (983 entries, hash
  `2fdad22af92cdc75935bc71ee960b07ef75c25de2fb188a48e02e656fcf4a197`), seeded into
  `DreamGenClone.Web/data/dreamgenclone.dev.db` only. No converter edit, no app publish/restart.
- **Slice 1:** `HusbandWitness.cs` plan-time public-surface witness on `StepPlan.HusbandWitness` with
  `EngineSettings.husbandWitness`, `witness-response`, `DiscoveryObservation` single authority, shared
  `ContractBuilder.SceneContractFor` clauses, `BeliefWriter` own-view projection, ViewBuilder holder isolation,
  `HusbandStanceBinding` cast-husband guard (G16), `FactReconciler` prose-minted-noticing guard (Q9), content tags and
  the hardcoded husband-unaware clauses removed from `cover.pair.take`/`frame.cover.take`.
- **Slice 2:** `observed-interaction` `loc`/`scene`; departure cue written from the witness; both departure producers
  and variants updated (wife alibi/concern, no unconditional unnoticed); non-concealed follow/trail cue gate with the
  concealed-watcher carve-out; motive thresholds (45) and no-watch exclusion on all three follow variants; `FollowGround`
  clause; stale concealment release (G15) on non-finish close and open husband beats.
- **Slice 3:** `EncounterSeam` S1–S4 pure classifier (S1 one per scene, S2 one per encounter, `FinishPending` excluded,
  concealed watcher excluded), wired into the five named passes plus `SeamHusbandMoveOwnsThePool`; `facilitate.*` motive
  re-gating and withdrawal (`withdraw('husband')`), `facilitate.arrange-to-watch.covert`, no-watch marker/global
  watcher-lane exclusion, `husband.encourage` `permits` stance bridge, `reason.permission` G11 fix,
  `CatalogValidator.ValidateReasonCel` fact-arg bindings (G12), husband reason tracks.
- **Slice 3b:** the 9-storylet mapping below (interest reads only, never preconditions), documented in DECISIONS D-621c.
- **Slice 4:** `EngineSettings.husbandInterrupt` seeded event on the `husband-interrupt` stream, `content:interrupt`
  recognition, event reservation before the open-act pass, `ReservedInterruptEventOwnsThePool`; `SceneBoundary`
  consumes `interrupted` (Private closes interruption; covered Facade holds).
- **Slice 5:** D-321/D-336 narrowed on `husband.look-for-wife`/`hears-something`; `attentiveness <= 39/45` removed from
  `om.touch`, the 11 `publicfacade.*` rows and `display.unaware`; `display.pretends`' plain gate replaced by a resolved
  witness/knowledge state.
- **Tests:** targeted only; see `DRAMA-BACKLOG.md` D-621 for the exact filters and results. Milestone nights M1–M5 and
  their fresh seeds/session ids are recorded there. Slice 6 (multi-preset acceptance) remains the operator's own
  session.
- **Night finding (D-622/D-621e):** the first observer milestone crashed at `cover.pair.take` because prose extraction
  misattributed another character's kitchen line to the wife as a `moved` fact; the pair were no longer together and
  the route fact could not open the planned encounter. Route-opening beats now ignore prose-originated presence moves
  on the first pass and retry (journaled), so the plan's own placement owns the opener; the general extractor
  attribution defect is filed as D-622 (unrelated remainder).
- **Post-implementation audit remediation (`D-621-IMPLEMENTATION-GAPS.md`, IG-01..IG-14; DECISIONS D-621g):**
  relocation beats witness at the pair's origin; `withdraw` moves the husband to another authored room (default shared
  adjacent, `'bedroom'` hint for `retire-early`) instead of off-stage; no-watch/departure cues are encounter-scoped;
  `reason.neglect` is a positive motivation; missing reason tracks fail fast and storylet reason literals are
  validated against pinned definitions; the interrupt draw is journaled, its perceptiveness ceiling is the authored
  policy, presence comes from `AffairPlacement.PresenceFor`, and headless/orchestration parity is restored; facilitator
  forms emit one `facilitated` fact; S1/S2 bounds count any husband-initiated beat, S1 no-watch survives scene-open,
  and S3 seam moves survive open-act ownership; the witness excludes covered contact, consults authored sightlines,
  gives a caring non-voyeur husband a give-space response, and the writer projection is bounded/contextual; covered
  Facade interrupts fall through to the sightline check; the search beats are current-encounter scoped; `.gitignore`
  covers `.acl-reports/`; descriptions, line endings, manifest 2.0.47 and seed are clean. Live M2A/M3B re-verification
  is recorded in the D-621 ledger and DECISIONS D-621g.
- **Round 2 audit remediation, part 1 (`D-621-IMPLEMENTATION-GAPS-ROUND2.md`; DECISIONS D-621i/D-621j):** R2-01/R2-02
  fixed the required `husbandWitness`/`husbandInterrupt` test fixtures and seeded `FactType/witness-response` with a
  load-time pinned-catalog coherence check; R2-03 makes `IsOpenEncounterActionCandidate`/`SeamHusbandMoveOwnsThePool`
  recognize the S3 departure seam, with one consumer-family test per D-590/D-600 alternative pass and a guard test.
  R2-04..R2-09 remain open. [code; test]
- **F9 general-witness render position (2026-12-31; DECISIONS D-621k; session `f16be111` steps 5 and 6, recurring):**
  the section 4.1 render rule is implemented. `HusbandWitness.RendersObserverPosition` requires `InScene` and a
  renderable response (`explains-away`/`pretends`/`thrills`/`confront-later`/`participate-later`); `ContractBuilder.Build`
  appends the husband as a `Scene` position with his own private channel and `DramaStepOrchestrator` binds him and
  supplies his control before the contract. `misses`, `does-not-care`, sound-adjacent witnesses and those left at the
  origin of a relocation to another room stay non-rendered in the shared observer clause (never a non-present Scene
  position); a same-room cover relocation still renders. Source only; pack
  `drama-core@2.0.47` unchanged; `HusbandWitnessTests` 17/17; new-session acceptance owed. [code; test]
- **Round 2 R2-04 shared husband response policy (2026-12-31; DECISIONS D-621l; operator chose Option 3):** the
  public-surface witness, display witness and covert watcher pass now read one authored
  `EngineSettings.husbandResponse` block (`confrontJealousy`/`confrontTension`/`confrontDiscretion` 60/55/50,
  `giveSpaceCompersionFloor`/`giveSpaceVoyeurismCeiling` 55/45, `joinCompersion`/`joinAssertiveness` 60/60,
  `watchVoyeurism`/`watchRiskTolerance` 60/40). The give-space branch stays public-surface-witness-only; the
  `HusbandAcceptance` acceptance fallback and the watcher's `PerceptiveFloor` (35) stay with their own policies.
  Pack `drama-core@2.0.48`; consumer/validator/descriptor tests added. R2-05..R2-09 remain open. [code; content; test]
- **F16 watcher S3/follow cue (2026-12-31; DECISIONS D-621m/D-621n; session `f16be111` step 11; operator report):**
  the S3 window opens on a fresh perceived departure/overheard cue even when the destination is unknown, so the
  husband's search (`husband.look-for-wife`/`husband.hears-something`) competes with the pair's act; by the operator
  ruling D-621n the same perceived cue grounds the non-concealed follow/trail reservations (the trail when pending, the
  follow when the trail is not in the pool/ineligible), amending R5's destination requirement. Source only; pack
  unchanged by this fix; `EncounterSeamTests` 11/11; new-session acceptance owed. [code; test]
- **Round 2 R2-05 trail freshness and non-concealed cue exclusion (2026-12-31; DECISIONS D-621o):** the trail content's
  return-freshness clause accepts a post-return observed departure as well as a post-return slip; the selector excludes an
  eligible trail with `watcher:follow-cue-missing` whenever the husband is not concealed and has no perceived
  departure/overheard cue (regardless of `WatcherTrailPending`), so an unperceived/stale slip cannot leak into the
  ordinary pool. D-621n's unknown-destination cue still counts. Pack `drama-core@2.0.49`; new tests; R2-06..R2-09 open.
  [code; test]
- **Round 2 R2-06 pair-room protection in `PairPlacementIntegrity` (2026-12-31; DECISIONS D-621p):** the authored-move-out
  guard takes the plan's `RoleBindings` and now also refuses a prose move into a bound partner's (wife and every bound
  other man) current room when the authored move placed the principal elsewhere, not only back into `sceneLocationId`.
  The existing scene and out-of-scene guards are unchanged. New unit tests plus a `StateCommitter` consumer test; pack
  `drama-core@2.0.49` unchanged (code-only); R2-07..R2-09 open. [code; test]
- **Round 2 R2-07 witness origin on every `witness-response` (2026-12-31; DECISIONS D-621q):**
  `HusbandWitness.Resolve` writes `originLocationId` as `loc` and as `HusbandWitnessDecision.LocationId` for every resolved
  witness (`sees`/`misses` included); a relocating beat uses the pair's origin, otherwise the scene place. `BeliefWriter`
  already renders `at <loc>`; a writer test pins the miss line. Pack `drama-core@2.0.49` unchanged (code-only);
  R2-08..R2-09 open. [code; test]
- **Round 2 R2-08 descriptions, observability catalogue and line endings (2026-12-31; DECISIONS D-621r):** the seven
  facilitate descriptions now say `mode=no-watch`; `ObservabilityCatalogueTests` asserts 187 fact types / 120 load-bearing /
  67 texture and lists `observed-interaction` + `witness-response` as LoadBearing/Interpretive; the 12 LF-warning files are
  CRLF; pack `drama-core@2.0.50` re-manifested and seeded. R2-09 remains. [code; test]
- **Round 2 R2-09 live verification (2027-01-01; operator-authorized; not accepted):** M2A session
  `b5d2f0d1-e728-410d-b664-4e7da3b97805`, seed `7465577684448317490`, 7 committed steps; failed at step 7
  (`b5d2f0d1-e728-410d-b664-4e7da3b97805:step:7:1`) on `conceal.watcher.trail` verification (DRAMA-VER-001, 3 attempts;
  how-he-knows / forbidden-touch / first-movement violations) — no departure/follow beat, D-624. M3B session
  `5ab5552d-7455-4f29-b4b3-74305210995a`, seed `-424814440817248545`, stopped at head 19 after the operator's finding
  that step 7 (`5ab5552d-7455-4f29-b4b3-74305210995a:step:7:1`, `facilitate.give-the-room.eager`) is stuck not starting
  the encounter, stuck at touch and watch — D-623; the journal shows steps 8-19 clothed touch/watch, no
  `finish`/`finishresolve.return`; no `conceal.watcher.*`/`watch.*` after the no-watch marker. R2-07 `loc` live-visible;
  R2-06 guard not triggered by a prose move-back. Live acceptance remains owed. [journal; test]
- **Round 3 follow-up - `facilitate.give-the-room.reluctant` withdrawal/stay-put contradiction (2027-01-01; DECISIONS
  D-621u; session `3018b7e7` step 15):** `DRAMA-CFG-006` fired because R3W1's guard met a composer that still emitted
  the generic `do not move anyone out of it` place clause beside the withdrawal clause on a withdraw-only beat.
  `ContractBuilder` now emits `SceneWithdrawalPlaceClause` only on a withdrawal beat (departing name from role or agent
  id), and the missed `.reluctant` must-include re-stage (key/bed handover -> leaving the space) is completed. Pack
  `drama-core@2.0.52` seeded dev DB only; new tests 3/3; targeted 94/97 and 78/79 with the pre-existing reds reported
  separately. No app publish/restart; live acceptance owed (retry step 15 or a new session; the session pins v4). [code; content; test]