# Drama venue fit — the concrete proposal (D-384, 2026-12-15)

**What this is.** The location model for encounter venues: the law, the situation catalog, the venue-fit table,
the four authored fields, and the record of the data corrections that already landed. The implementation plan
(the file-by-file slice, the blast radius, the order, the acceptance) is
[`DRAMA-VENUE-FIT-PLAN.md`](DRAMA-VENUE-FIT-PLAN.md) — status **PLAN, reconciled 2026-12-16, not approved, nothing
implemented**. No engine code has been touched.

**The reconciliation (2026-12-16).** D-384 is **one venue-fit layer under the existing route machinery**, not a new
relocation system. `ExposureRoutePlanner` remains the one route decision (D-385); the venue layer resolves the
place/destination candidates and their stay/move values for it. The old `AffairPlacement.Choose`/`ChooseRoom` and
`LocationMap.MostPrivate` destination decisions retire together once every caller uses the venue resolution. The
score formula, band multipliers and floor values remain proposed configuration until the operator approves them —
they must not become hidden code constants. D-384 does not add a stage, a cooldown, a location-history rule or a
second route. The design must still be able to say "no eligible venue/route" by name; "all locations are used" is
a data/coverage requirement, never a forced pick.

**Related:** `AffairPlacement.cs` (the current ranking), `content/drama/location-risk/party.json` (the authored
risk), `content/drama/room-graph/party.json` (the watch/facade geometry), `DECISIONS.md` D-263 (the encounter-risk
ruling this builds on), D-384 (tonight's rulings).

---

## 1. The law (operator, 2026-12-15)

1. **All locations are used.** Every authored place can surface beats; no place is effectively unreachable.
2. **No "been there", no cooldown.** The engine has no location memory today (`AffairPlacement` reads only the
   live context; the route's once-per-frame rule is frame-scoped, not session memory) and the venue layer must
   not add one. **Variety comes from the state space, not from rotation**: the actors' states and the situation
   surface different locations that serve different acts.
3. **Act-fit first, state-scaled cost second.** The frame's intended act (family, duration, exposure kind)
   filters to the venues whose authored affordances can serve it; the hour's bands (traffic, discretion, the
   husband's position, the pair's warmth) rank among those. Same venue, different hour, different winner — and
   no venue is ever "used up".
4. **The worked examples are illustrations, not rulings.** The five the operator gave "just to get the concepts
   across" are points in the state space, not calibration targets the model must force.

## 1a. The privacy ruling (operator, 2026-12-15) — the amendment

*"the bunkie privacy should be the highest, garden and hot tub should be on the lower end"* — and privacy is **how
hard the place is to see into**, not how bad it is to be seen there (that is the cost) and not how likely someone is
to walk in (that is the odds). The current authored `privacy` numbers are D-263 relics (the garden 90, the hot tub
85); they are **re-authored**, not kept:

| place | privacy (how hard to see in) | why |
|---|---|---|
| bunkie-one / bunkie-two / bunkie-three | **100** | a cabin away from the house; a door, no one around |
| guest-room (husband-wife) | **85** | a locked upstairs door |
| guest-room-two (his) | **85** | a locked upstairs door |
| den | **80** | a closed lower room; the stairs give warning |
| bunkies (the yard node) | **45** | outdoors; the walk between the cabins is on view |
| garden | **45** | outdoors, walled, overlooked |
| hot-tub | **45** | an open deck off the garden |
| game-room | **30** | a shared party room |
| living-room | **25** | the party's centre |
| kitchen | **20** | the buffet's room |
| hallway | **10** | pass-through |

The cost (below) is the separate question of *how bad it is if seen*; the odds (below) are how likely someone is to
walk by. A place can be low-privacy and low-cost (the hot tub — seen easily, easily explained), which is exactly why
the hot tub is chosen for the quick act and never for the long one.

**The re-authoring is engine-wide, not ranking-only.** `place.Privacy` has more readers than `AffairPlacement` —
every one of them silently changes meaning under the new scale and must be re-read in the same slice:

| reader | what it does | effect at the new scale |
|---|---|---|
| `ExposurePolicy.cs:180` | `place.Privacy < floor` — the D-379 S3 exposure gate | the garden at 45 now fails exposure floors it passed at 90; what exposure acts the garden/tub can host changes |
| `StoryletSelector.cs:4005` | the private route's floor check (`Privacy < frame.PrivacyFloor`) | the frame floors (`ActBudgetPolicy`'s privacyFloor) must be re-read against the new table |
| `IntensityExecutor.cs:186` | `context.Privacy / 100` feeds the act intensity term | garden 90→45 halves the term |
| `SceneBriefBuilder.cs:142` | the plain-sight band (`Privacy <= 33`) | membership survives (45 > 33), but the band must be re-checked deliberately |
| `LocationMap.cs:96` | `PrivateEnoughPrivacy = 67` (the private-if-needed stay edge) | stays; the privacy it compares against is new |
| `PayloadSchemaValidator.cs:1306/1545` | the 0..100 range and the risk requirement at `Privacy >= 67` | the risk requirement is superseded by every-venue; the range stays |
| `CelEffects.cs:382` / `Storylet.cs:308` / `DesireAcceptance.cs:73` | `location(agent).privacy` in CEL and the desire projection | any authored expression that thresholds on privacy silently changes meaning — **a pack CEL audit** of `location(*).privacy` is part of the slice |
| `ActSituationDerivation.cs`, `PreconditionWindow.cs`, `SceneTableau.cs` | read the authored privacy (the private-kind derivation, the window, the tableau provenance) | re-read on the new scale |

The **privacy-scale re-pins** are a still-open item in the plan's §3: the frame `privacyFloor`s, `SuitableEnoughScore`
67, the plain-sight band 33 and the CEL audit. **The campground's privacy is on the old scale** — its audit must
include its own §1a-style table, or the two scenarios' privacy numbers stop meaning the same thing.

**The reconciled scale contract (2026-12-16).**

- `67` is the **enclosed/private threshold**, not a synonym for low interruption or high suitability. Every row in
  §1a at 67 or above is an enclosed place; every shared/outdoor/transit row is below 67. The private route's
  `privacyFloor` and the closed-room readings therefore keep their meaning. A venue below 67 can still host a
  brief/exposure act; it is simply not a private-room destination.
- `33` remains the **plain-sight threshold** unless the operator explicitly re-pins it. Under the proposed table
  the bunkie cabins, bunkies, den, guest rooms, garden and hot tub are **not plain-sight** (all are above 33);
  the game room (30), living room (25), kitchen (20) and hallway (10) remain plain-sight. The proposed table does
  not change the pre-existing party membership at the 33 edge; the implementation must still assert it.
  Room privacy does **not** include physical cover, visible occupancy, walk-in, or traffic; those remain separate
  exposure inputs (D-385).
- `SuitableEnoughScore` 67 and `PrivateEnoughPrivacy` 67 decide the same "private enough / enclosed enough"
  question; the STAY score (rating a current place against its alternatives) and the private-room destination
  eligibility are separate decisions, but neither may invent its own constant. Venue-fit scoring may rank places
  below or above the stay floor; it may not turn a public square into a private-room destination, and it may not
  drop below the private floor merely to manufacture a pass. "Private enough to stay" and "private enough to host
  a required exposure act" are also separate checks: the latter reads the act's authored exposure requirement and
  the live place cap.
- The current `ActSituation.private` floor 67, the three private `ActBudgetPolicy` cell floors 67, and
  `ActSituation.open`/`brief`/`facade` floor 0 are retained **as proposed unchanged values**. The venue fit's
  duration/exposure fit must not mutate the scene-kind or frame policy. If the operator wants different floors,
  those are content edits to the named rows and are their own decision, not a side effect of venue ranking.
- `SceneBriefBuilder` and `ExposurePolicy` each keep one authoritative reader of privacy. The plain-sight and
  frame-floor checks must be re-pinned and tested against the same table, not reimplemented with new hidden
  thresholds.
- The CEL audit found only two content predicates with an explicit privacy threshold: `wife.invites` and
  `wife.performs-for-him`, both `location(wife).privacy >= 20 or dyad(wife, other).concealment >= 20` [code,
  `content/drama/Storylet/wife.invites.md`, `wife.performs-for-him.md`]. Their `20` is an *invitation/display*
  condition, not the private-route floor. Under the proposed party values, kitchen 20 and living-room 25 still
  satisfy it while hallway and game-room do not; this is a deliberate content decision to confirm. No act's
  exposure metadata or route is derived from this CEL.
- `DesireAcceptance` **does** construct its exposure term from `location(wife).privacy` [code,
  `DesireAcceptance.cs:71-73`]; it is a continuous exposure reader and needs a deliberate re-pin test, not a
  dismissal. `IntensityExecutor` likewise reads privacy as one continuous 0..100 intensity input [code,
  `IntensityExecutor.cs:186`]; changing its meaning is a real behavior change and needs its own re-pin/test, not a
  silent side effect of the data. `GenesisCelState`, `StateCelView`, `CelEffects` and `CelEvaluator` are readers,
  not separate threshold owners.
- The campground needs its own complete privacy table **before** any code requires the new venue fields. Its
  proposed re-authoring must preserve the 67/33 semantic edges and be applied in the same data slice. A party-only
  deployment with "campground later" is forbidden: the projection of either shipped scenario must have one
  complete venue author.
- **Fixture/legacy namespaces.** `PrivacyFromPathHints` is an authoring fallback for an asset row with no explicit
  privacy; it is not a runtime venue fallback. Once code lands, every shipped venue must carry explicit privacy.
  `LocationDefinition.EncounterRisk` and in-memory fixtures that supply only that value are retired/migrated in
  the same code slice; production never reads both shapes.

## 2. The three visibility systems (the scope boundary)

| system | the question | authored inputs | consumers |
|---|---|---|---|
| **the watch** | what does the husband see from his hiding place, without them knowing | vantages + sightlines (`clear/partial/blocked` + `reveals`) + the location's authored `VoyeurNarrativeDescription` | the POV contract's vantage clause (D-377 T1: the location's voyeur text precedes the generic `vantage` fact), the "Hidden vantage OF THIS ROOM" prompt block, the covert channel (D-316/D-375) |
| **the facade** | can the pair do THIS act with him present | cover zones (`covers` fits the act family's contact) + the occupied vantage's sightline | `RoomGraph.ReadFacade`, the brief's exposure drop, `CheckFacadeSightline`, `facade:no-cover` (D-242: no fitting cover → the pair's route is the slip, not a refusal) |
| **the venue ranking** | where does this frame's act happen | privacy, owner, encounterRisk (+ the proposed odds/cost/trope/route) | `AffairPlacement` |

One authored room graph serves the first two from opposite ends; the third is the layer this spec proposes. The
hot tub is a **first-class venue** in the third system (the setup's own `hot-tub` activity, `expectedRoles:
wife, other`, opens 22:30) — not a facade-only space.

## 3. The situation catalog (the acceptance matrix)

The five the operator gave, then seven more that stress different model terms. Each row is a real-world
situation for THIS cast (Becky `wife.devoted`, Dean `om.charmer`, Ken Hidden Voyeur 100) that the model must be
able to surface without any repetition mechanic.

| # | situation | the act-state that produces it | the venue it surfaces | the term it stresses |
|---|---|---|---|---|
| 1 | brief quickie in the garden *(operator)* | a one-beat exposure act at the loud hour, heated pair | **garden** | high odds barely bite a one-beat act; "carried away getting air" |
| 2 | hot tub handjob *(operator)* | seated manual under cover, party at height | **hot tub** | the water cover `covers: lap, lower-body, seated-act`; the trope is free; the bamboo gap is his line |
| 3 | bunkie, lay-down sex, short session *(operator)* | a bed and real privacy, mid-party or later | **bunkie** | the only unowned place with a bed; the yard walk is the one cost |
| 4 | she visits his room, late night, long session *(operator)* | 3 a.m., house asleep, the husband **passed out** | **guest-room-two** | window `long`, muffled, the husband-state factor collapses (not an alert interrupter) and the odds ≈ 0 — the 90-cost is real but nobody is up to collect it |
| 5 | she goes to the den hoping he follows, half undressed *(operator)* | the invitation/display, party thinning | **den** | a place she can BE without a relocation; his following is the beat |
| 6 | the hallway wall grope | thirty seconds, mid-party, the thrill pair | **hallway** | odds-high × one-beat duration = affordable; "standing still is the only oddity" |
| 7 | the cards-table lap | the husband dealing three feet away | **game-room** | the facade fit with the husband present; the table hides her hand |
| 8 | the kitchen counter during the buffet | a guest holds the doorway vantage | **kitchen** | the counter spot + the doorway/back-hall vantages |
| 9 | Dean slips into THEIR room while Ken "sleeps" | the dead hours; the voyeur husband concealing | **guest-room** | the marital room becomes a venue because his concealment hides HIM, not them (D-379 S2b visible occupancy) — the cast's built-in path |
| 10 | the garden bench warm-up | hours before anything; the slow talk, the first hand-hold | **garden** | venues serve the warm-up rungs; the same place reappears later at a higher rung — no "been there" to stop it |
| 11 | the hot tub with guests in it | two others in the water; her foot finds him | **hot tub** | the crowd IS the cover; the exhibitionist's half of tolerance does the work |
| 12 | breakfast, the morning after | no act; daylight | **kitchen** | the consequences venue (the authored morning: traffic low, discretion relaxed, window brief) — the night's choices are remembered, not repeated |

## 4. The venue-fit table (13 places, from the authored affordances)

Which beat families each place can serve. The state bands decide which qualifying venue wins the moment.

| place (owner, **privacy**) | warm-up | facade (cover + vantage) | exposure brief | private act | long dead-hours | watch line |
|---|---|---|---|---|---|---|
| living-room (shared, **25**, undress none, window brief) | the drinks circle | the couch hides the lap from his chair | no | no | no | the chairs |
| kitchen (shared, **20**, none, brief) | the buffet | the counter + the doorway/back-hall vantages | no | no | no | the doorway |
| hallway (shared, **10**, none, brief) | pass-through | no | no | no (window brief) | no | the stairs |
| game-room (shared, **30**, partial, some) | the cards table | the card table hides the lap | partial lift | no | no | the table seats |
| garden (shared, **45**, partial, long, carries) | **the bench** | no | yes (dark) | the dark hours | no (sound carries) | the terrace edge |
| hot-tub (shared, **45**, partial, some) | the tub edge | no (watch, not facade) | yes (the water covers) | seated acts | no (window some) | **the bamboo gap** |
| bunkie-one / two / three (none, **100**, full, long, muffled) | the walk there | no | no | **the bed** | **yes** | the doorway |
| bunkies — the yard node (none, **45**, long, muffled) | the walk there | no | the yard | no | no | the yard edge |
| den (shared, **80**, full, long, muffled) | the fire | the couch/armchair + the doorway | yes | yes | yes | the doorway, the return |
| guest-room (husband-wife, **85**, full, long, muffled) | — | — | no | yes | if unoccupied | the bed (his concealment) |
| guest-room-two (other, **85**, full, long, muffled) | — | — | no | **yes** | **yes** | the thin door |

## 5. The four authored fields (the proposed layer)

Per place, **required for every venue** (the ranking scores every place — all locations are used, the D-384 law 1),
a missing value is the named refusal `DRAMA-CFG-002`. The **old `encounterRisk` is reinterpreted as the discovery
cost** (the old notes read that way: "the hardest thing to explain"), carried over where it fits the trope and
re-priced where it does not; the **interruption odds** are authored fresh: the operator's definition — the odds
somebody walks by, in or past — a locked door is low, the deck off the garden is high.

| place | privacy (§1a) | interruptionOdds | discoveryCost | coverStory (dependence) | routeOdds |
|---|---|---|---|---|---|
| living-room | 25 | 80 | 5 | everyone is here (always) | — |
| kitchen | 20 | 70 | 5 | getting a drink (always) | — |
| hallway | 10 | 60 | 10 | passing through (always) | — |
| game-room | 30 | 55 | 10 | a shared party room (always) | — |
| garden | 45 | 50 | 25 | getting some air (crowd) | 15 |
| hot-tub | 45 | 45 | 15 | two in the tub — normal (crowd) | 15 |
| bunkie-one / two / three | 100 | 10 | 80 | no story (never) | 55 (the yard walk) |
| bunkies — the yard node | 45 | 60 | 20 | getting some air (crowd) | 15 |
| den | 80 | 30 | 30 | the fire room, talking (crowd) | 30 |
| guest-room | 85 | 18 | 95 | why is he in our room (never) | 40 |
| guest-room-two | 85 | 15 | 90 | the thin door across the hall (never) | 35 |

The cost re-pricing follows the operator's trope ruling: the hot tub 35 → **15** ("totally normal for two people to
be in a hot tub at a party"), the garden 40 → **25** ("getting some air"), the den 35 → **30** ("talking about the
artwork — fine until the party thins out"). The guest rooms (90/95) and the bunkie cabins (80) carry over: "why are
you two in his room at night" and "just getting some air" at a cabin are the hard stories.

**Band semantics** (each state term on its proper side; **odds × cost is the expected cost**, so the pair accept a
high-odds place when the story is cheap and avoid a hard-to-explain place unless the odds are tiny):

```
score(stay) = privacy − stayCost
score(move) = privacy − stayCost − routeCost        (route priced once, only on a move)

stayCost  = (odds × traffic) / 100 × cost × discretion × tropeDecay × husband × (1 − tolerance)
routeCost = (routeOdds × traffic) / 100 × pathCost × husband × (1 − tolerance)
```

**The scale.** odds, cost, routeOdds and tolerance are authored 0–100 (as the old `encounterRisk` was). With the two
percentages multiplied raw the score would run into the thousands, so the odds are taken as a 0–1 probability
(`odds / 100`) and the cost stays the 0–100 number — the stay cost lands on the same 0–100 scale the privacy sits
on (his room, 3 a.m., husband passed out: 0.15 × 0.6 × 90 × 0.32 ≈ 2.6; hot tub, loud party: 0.45 × 1.2 × 15 ×
1.25 ≈ 10). The journal's `Reasons` prints the raw authored values and the scaled result.

- traffic scales **odds**: High ×1.2, Low ×1.0, None ×0.6. The authored night environments (`party`,
  `party-winding-down`, `house-asleep`) are the one truth for loud/thinning/asleep — no second authored clock.
- discretion scales **cost**: Relaxed ×0.9, Normal ×1.0, Critical ×1.15 (unchanged from D-263).
- tropeDecay scales **cost**, crowd-dependent tropes only: guests-up ×1.0, thinning ×1.2, asleep ×1.4;
  `always` tropes never decay. The den's "talking about the books" is a lie at 2 a.m. — the two sides finally
  move in opposite directions.
- **husband factor now reads his STATE as well as his distance** (the amendment): the proximity factor is the old
  table — co-present 1.25, nearby 1.15, elsewhere 0.9 — multiplied by the state factor: **awake 1.0, asleep /
  passed out 0.35**; participant 0.15 and absent 0.5 stay as the whole factor; no husband 0.8. `AffairContext`
    gains `HusbandState` (**Awake / AsleepOrPassedOut / Unknown**), read at the decision beat from the **authored
    `ScenarioEnvironment.husbandPresence` field** (`active` / `asleep-or-passed-out`, plan §5C) — no new clock and
    no traffic-as-alertness fallback. The earlier phrase "`house-asleep` implies" is superseded: the environment
    must author the state, and a missing value is `DRAMA-CFG-002`; `Unknown` is fixture-only. There is **no
    `Looking` state**: nothing in the state space says "he is up and looking for her" today (the no-guessing rule);
    a later husband-agenda source can add it.
  - The operator's **his-room-at-3-a.m.** case: the husband is passed out **in the couple's room** → elsewhere
    0.9 × 0.35 ≈ **0.32** (or 1.15 × 0.35 ≈ **0.40** if the across-the-landing adjacency is authored as nearby).
    The pair's perceived risk prices the concealed watcher absent only in catalog #9 (the watcher in their room);
    the odds collapse while the 90-cost stays real.
  - **Data question to settle:** the two guest rooms are both off the hallway, not adjacent — the graph currently
    says elsewhere; decide whether across-the-landing is authored as nearby.
- tolerance: ×(1 − tolerance/100), the existing live pair reading (`AffairContext`).
- **the route cost is the path's own authored discovery cost**, not a fraction of the destination's: the walk to
  the bunkie is priced from the yard node's cost (**20**) — *"getting some air"* is the trope for being seen
  crossing the yard. The `.6` constant is dropped. `routeCost = (routeOdds × traffic)/100 × pathCost` — the
  destination's `routeOdds` **55** is the approach's visibility; `pathCost` is the last non-destination node on
  the resolved path's authored `discoveryCost`, so the bunkie path prices the yard's 20. Intermediate nodes are
  not summed and the destination's own cost does not double as the path cost. A stay has zero route cost. A move
  with no declared origin or no declared path is a named no-route/configuration result, never a zero-cost escape.
  With the values above the cabins are reachable mid-party for a long frame (≈ 0.55 × 1.0 × 20 × 0.9 ≈ 10–11 ×
  applicable bands, not ≈ 26).

**The duration route-condition (from data that already exists).** The frame's intended budget must fit the
place's authored `Opportunity` band: a long/full-ladder frame never routes to a `some`/`brief` place (the hot
tub's `some` window serves the quick frames; the bunkie/his-room `long` serves the full ladder). This is a
route-condition at the decision — the same shape as `ChooseRoom`'s owner filter — not a fifth score field and
not new authoring: `SceneBriefBuilder` already narrows the frame's window by the place's band after arrival;
the ranking reads it before choosing.

**The pair-tolerance read is the live state.** `AffairContext` reads the live dims at the decision beat — the
warmed pair, not the genesis baseline. For the shipped cast (Becky `devoted/reserved`, Dean `om.charmer`
dominance 90) the tolerance at a decision beat after warm-up is high; an unwarmed mid-party reading is
moderate. The examples in §3 span both.

### 5A. Route authority and the shape of the venue decision

The venue layer is **candidate scoring**, not a second route and not a hidden second relocation policy. The current
code has three decisions that must remain distinct:

1. `ScenePlacement.TryResolve` resolves a storylet's authored `location`/`arena`/`believed-place` or a private
   relocation's destination [code, `LocationMap.cs`, `StoryletSelector.cs`];
2. `ExposureRoutePlanner.Plan` chooses whether an exposure/frame/stuck need routes and which named route producer
   may run [code, `ExposureRoutePlanner.cs`, `StoryletSelector.ApplyPrivateRouteReservation`];
3. `SceneBoundary` appends the route successor `EncounterFrame` only after that producer commits [code,
   `EncounterFrame.Routed`, `StoryletSelector`].

D-384 changes the destination input to (1)'s private-policy branches, and exposes stay/move candidates to the
route callers. It does not change the trigger, the producer, the once-only reservation, the committed successor
frame or the spouse/occupant guards. `PreconditionWindow` and `ScenePlacement.RelocationApplied` must call the
same venue resolver, so a route is never priced/validated against a different destination from the one the
committed beat will use.

The route's unit is a **VenueCandidate**:

```
VenueCandidate(
    destinationId,                 // the place the pair would be in
    isStay,                        // destination == origin; route cost is zero
    pathNodeIds,                   // empty for stay
    pathCostNodeId / pathCost,      // destination/route node, no invented path
    opportunityFit,                // authored duration requirement -> place Opportunity
    exposureFit,                   // the LIVE ExposurePolicy result for the selected requirement
    privacyFit,                    // frame floor and, for private-room, the private-room floor
    stayValue, moveValue,          // accumulated score terms, both journaled
    reasons)
```

`VenueRequirement` is the producer's required destination behavior, not a re-derivation of the act from prose.
It carries the frame's frozen `durationIntent`, `privacyFloor`/`LocationPolicy`, the optional act exposure need
(`RequiredCap`), and the route-required/stuck origin. It is passed by the one boundary that already owns those
readings. `ExposurePolicy` remains the sole authority for an act exposure gate; the venue layer must not infer an
undress/privacy need from intensity, act family, or storylet prose.

**Eligibility precedes scoring.** A candidate is not made eligible merely by having the highest score. It must
first satisfy, in order:

1. declared place / route reachability, owner/audience/occupancy/hard constraints;
2. duration-fit (`VenueDurationFit` authored on the frozen policy cell);
3. the live exposure gate for the selected exposure need and the frame privacy floor;
4. the private-room destination contract when the producer is `private-room`, or the shared-venue contract when
   the producer is a brief/exposure route;
5. project the pair to the destination for the live exposure gate exactly as the current agent-directed route
   does [code, `DramaStepOrchestrator.ProjectPairTo`], while preserving the pair's other committed state.

A candidate that fails any of these is ineligible with its named reason and is never converted into a route by
score. Only then are stay/move values compared. This preserves "gates are routes, not secret vetoes": an
exposure need finds an eligible route, but a place that cannot physically host the named act is not made safe
by arithmetic.

**Stay and move are both first-class.** Every candidate carries a complete value and reasons. A stay candidate is
only valid when the *current place* is already valid for the need and (for an open frame) the route policy is
RouteIfNeeded, or it is the explicit no-route producer. A route-required frame needs an actual move unless the
frame's policy already says its destination requirement is met. The old "score >= 67 stays" decision is retired
as a broad relocation shortcut; it survives only as the explicit private-if-needed stay rule to be re-expressed
on the venue policy. The route is charged only for a move, and only once per route decision (D-379's once-per-frame
successor stays).

**The hot-tub/shared-venue decision becomes policy data, not an edit to `ChooseRoom`.** A route producer declares
`targetScope` = `private-room` or `venue-eligible`; `private-room` excludes `shared` owners as today,
`venue-eligible` may choose any place that passes the named exposure/privacy need, including the hot tub. The
route producer's producer id remains the authority for whether it routes, with an explicit target scope in its
scene policy/config; a missing target scope fails `DRAMA-CFG-002`. This is not an inferred fallback based on
storylet id.

### 5B. Where duration fit is authored (no inference at runtime)

The old "frame intended budget vs place opportunity" sentence is replaced. `DurationIntentKind` is already
frozen on `EncounterFrame` from the selected `ActBudgetPolicy` cell [code, `EncounterFrame.DurationIntent`,
`ActBudgetPolicyTable.Resolve`]. The venue fit reads **an authored requirement on that same cell**:

```
venueDuration = { "minOpportunity": "long" | "some" | "brief" }
```

and `ActBudgetPolicyPacket` pins the cell exactly as it does now; no new runtime input re-resolves it. The frame
carries the frozen ` VenueDuration` (and any route target scope required by the cell) into the route read. The
meaning is exact: destination `Opportunity` must be **at least** the authored minimum (`long` accepts
`long|open`; `some` accepts `some|long|open`; `brief` accepts every band). `SceneBriefBuilder` already narrows
the environment and place bands after arrival [code, `SceneBriefBuilder.cs:79-90`]; the route reads the authored
requirements before choosing. It must not infer duration from `StartRungMode`, act-family heuristics, prose, or
the word "brief" in a situation name.

**Proposed cell values, subject to operator approval** (duration is a venue need, not a new budget/number):

| cell | proposed minOpportunity | reason |
|---|---|---|
| private.urgent | some | urgent, not the full dead-hours ladder |
| private.ordinary | long | the ordinary private encounter needs the room |
| private.lingering | long | the lingering cell needs the room |
| brief.urgent | some | quickie can use the `some` tub window |
| brief.ordinary | long | ordinary brief encounter window |
| brief.lingering | long | lingering brief still needs a window |
| facade.ordinary | brief | facade/display acts live on the current table/counter |

`open.ordinary` has no route (`CurrentOnly`); its cell may carry `brief` only to keep the schema total and has no
route effect. If these values would silently force an outcome the operator does not want, the operator tunes
them; no code default is permitted.

**Why this is not a script (I-18):** these are physical venue affordance constraints for an already-selected
act/policy. They do not select an act, order situations, raise intensity, or count turns. They only determine
where the chosen encounter can be hosted.

### 5C. Husband state and privacy: one source each

`AffairContext.HusbandState` is not inferred from traffic. Traffic is the crowd, not the husband. The current
`ScenarioEnvironment` has id/traffic/discretion/opportunity/description [code,
`ScenarioSetup.cs:271`]; it has no husband-state field. Therefore D-384 adds an **authored environment field**,
required on every environment:

```
husbandPresence = "active" | "asleep-or-passed-out"
```

This is a scenario/scene-level assertion about the off-stage husband; it is not asserted for a husband who is
visibly co-located or concealed in the current place, and does not assert that he is looking. The ambient read
maps the environment to `Awake`/`AsleepOrPassedOut`; a scenario that lacks the field is `DRAMA-CFG-002`, not an
inferred state. `Unknown` remains only for fixtures/editor contexts that are not built from a scenario.

For The Party the **proposed** mappings are `party` and `party-winding-down` -> `active`, and `house-asleep` ->
`asleep-or-passed-out`; `morning` is `active` but has no encounter route in the acceptance matrix. The
campground needs its own `active`/`asleep-or-passed-out` mappings from its authored environments. This replaces
the old sentence "`house-asleep` implies" with an authored source, satisfying "no fallbacks, no guessing".

The occupancy/visible-husband rules stay exactly as D-379 S2b: a visible co-present husband is an occupant;
a concealed one is not, but his proximity remains priced. `HusbandState` scales only the distance term for a
husband who is not a visible occupant. A co-present participant keeps the whole participant factor; a co-present
concealed/asleep husband is never treated as absent.

`privacy` remains "how hard to see **into** the place", not a generic safety score. `discoveryCost` remains "how
bad/being discovered is"; `interruptionOdds` remains "how likely someone comes by/in/past"; the route cost is
the path's own authored discovery cost. Those four meanings may not be re-merged.

### 5D. Required persistence, configuration and legacy boundary

**Authored location fields** (one record, no dual read):

| field | meaning | requirement |
|---|---|---|
| `privacy` | hard to see into (0..100) | required for every venue, explicit |
| `interruptionOdds` | someone walks by/in/past (0..100) | required for every venue, explicit |
| `discoveryCost` | how bad it is to be seen there (0..100) | required for every venue, explicit |
| `coverStory` | the prose of the plausible explanation, plus `crowdDependence` `always|crowd` | required for every venue, explicit; empty only for "never" dependence |
| `routeOdds` | visibility of the approach (0..100) | required for every venue that can be a route destination/path; an origin-only venue may author `0` |
| old `encounterRisk` | retired | no runtime read and no conversion fallback; migrate data once to `discoveryCost`, with the authored note preserved as cover-story source |

`RouteOdds` is the **destination's** approach visibility, not the path node's. The path node's `discoveryCost`
is the cost of the walk; the destination's `routeOdds` is how visible the approach is. This keeps the bunkie's
55 route and the yard's 20 path cost distinct.

**Score coefficients are configuration.** The existing `AffairPlacement` already hardcodes multipliers (husband,
traffic, discretion, quiet, tolerance) [code, `AffairPlacement.EffectiveRisk`]. Under the repository's RP config
contract [code, `.github/instructions/roleplay-engine-no-fallback.instructions.md`] those new multipliers must not
be extended as magic constants. D-384 therefore adds a persisted `VenueRiskSettings` block, mirroring the
`EngineSettings.exposureRisk` all-required/editor/validator pattern [code, `EngineSettings.cs`,
`DramaKindDescriptors.EngineSettings`, D-385]. It owns traffic/discretion/trope-decay/husband-state/proximity
pricing, the private-room/stay floors, and the target scope vocabulary. No field may have a runtime default;
missing/invalid is `DRAMA-CFG-002`, with raw values + resolved coefficients in `Reasons`.

**Compatibility is a hard boundary, not a fallback.** `ResolvedSetupJson` is the session's pinned inputs [code,
`DramaLocationsProjector`]. A pinned session created under the old shape has no `interruptionOdds`,
`coverStory`, or venue config and cannot be silently reinterpreted. Recommended posture: **block such sessions
from running new venue-aware steps with an explicit upgrade-required diagnostic**, not run a legacy placement
branch. Existing sessions are read-only/exportable; new sessions project the new shape. If operator work on an
in-flight session must survive the upgrade, that requires an explicit one-time, reviewed migration that writes
the new venue fields into that session's resolved snapshot through the normal journal/edit rules — not a dual
code path.

**Headless, previews, fixtures.** `HeadlessSimulator`, `HeadlessWhatIfPreview`, `DramaPreviewSnapshot`,
`PreconditionWindow`, and direct fixture constructions of `LocationDefinition` must all provide the new venue
inputs and `VenueRiskSettings`. A fixture may construct deterministic values explicitly; it may not omit them
and rely on a default. The real-pack tests must continue to go through the real projection [code,
`DramaPartyAssets.ProjectAsync`], and the campground needs the equivalent coverage before the new required
fields ship.

## 6. What already landed tonight (data only, no engine code; historical)

- `content/drama/location-risk/party.json`: **13 rooms** — guest-room-two added (asset
  `c4a9e2d7b1f64a8e9c3d5f7a1b2e4d6f`, risk 90, the thin-door note); the den relabeled **"The Den — Lower
  Floor"** with risk **35** (the operator's live DB tuning — the file's 20 was stale) and the lower-floor
  note; **the bunkies unified** — bunkies/one/two/three all risk **80** with one note ("unassigned cabins away
  from the house; nobody has a reason to be in them").
- The dev DB: the den's `Name` fixed to "The Den — Lower Floor" (1 row, sql command); the applier wrote the
  4 bunkie rows (`drama-encounter-risk --force`, backup `artifacts/tmp/db-backup-encounter-risk-20261216-041758.db`).
- **The operator-approval amendments patched 2026-12-15** (§1a privacy, §5 scale/husband state/scope, the
  bunkie split + route odds): the plan is PLAN, not implemented; the privacy/cost/odds/route values above are the
  proposal to approve.
- `EncounterRiskContentTests` re-pinned (13 rooms, the 80s, den 35, guest-room-two 90). The **pre-existing
  red** — 13 room-graph ids vs 12 risk rows (guest-room-two was added to the room-graph and DB but never to the
  risk file) — is closed: **2/2 green**.
- **The den-name revert root cause:** no content applier writes `SceneAssets.Name` (the risk applier writes
  only the two risk columns [code, `DramaEncounterRisk.cs`]; the only Name writer is the Asset Manager rename
  path [code, `SceneAssetRepository`]). The stale "Other Man's Overnight Room" came back through an
  asset-editor/snapshot path, not the content files.

## 7. Open confirmations and next actions

The full decision set is in `DRAMA-VENUE-FIT-PLAN.md` §3. In short:

1. **Values and behavior, both scenarios.** Approve/tune §1a/§5 for Party and the complete campground table
   (room-graph/risk labels, owner mapping, privacy, route odds, cover/forecast) before code. Include the cell
   `venueDuration`, target scope, environment `husbandPresence`, and the score coefficients.
2. **Shared venues and duration.** `venue-eligible` brief/exposure routes may target the hot tub;
   `private-room` remains non-shared; the old `ChooseRoom` shared-filter question is **resolved as authored
   target scope**, not a code-only widening.
3. **Legacy sessions.** Approve upgrade-required or a one-time reviewed snapshot migration. The old snapshots
   must not run through a hidden old venue path.
4. **Prompt wiring.** Recommended: ranking and cover-story wiring land together; §5A/§5D names the exact
   contract/brief behavior. Splitting is a separate operator decision.
5. **The legacy den/DB/snapshot work.** The risk file value is historical input to the new `discoveryCost`
   migration, not a field to keep. The den label needs its authoritative writer; a snapshot refresh is a
   separate operator-approved DB step.
6. **The acceptance**: one operator night, not the harness. The observable is in the plan §5.2: eligibility
   reasons for every venue considered, different acts/surfaces when the manager picks them, correct stay/move
   and cover semantics, and no coerced repetition or hidden fallback. Rows not exercised remain unexercised.

The previous claim that Campground could follow a Party code deploy is explicitly withdrawn. No intention
here authorizes implementation; the plan remains NOT approved until the operator answers §3 and says go.
