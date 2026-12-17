# Draft Plan - Exposure, Display, and Encounter-Privacy Separation

**Status:** THIRD-PASS REVIEW COMPLETE, decisions requested (compiled 2026-12-15, America/Toronto). **Slice 1 (display)
was implemented on 2026-12-15 as D-383** (source + generated content + targeted tests; pack `drama-core@1.9.133`, no
publish/reseed/night yet). **Slice 2 (encounter exposure) is implemented in source/content/tests under D-385
(completion)** (2026-12-15): authored metadata, `ActExposure`/`ExposureContextReader`/`ExposureRisk`/
`ExposurePolicy.Evaluate`, required `exposureRisk` config/editor, content + pack `drama-core@1.9.134`, the shared
`ExposureRoutePlanner` for the selected act/S2/D-284, D-189 and manager soft-condition retirement, and
`SceneBriefBuilder` context consumption. D-386 fixes the `64fcc280` facade budget loop. No publish/reseed/night yet.
This is not a D-379 acceptance record and no S5 closure is proposed. **Section 0A is the current decision-ready plan;
later sections are the review history and evidence trail.**

**Second pass, 2026-12-15 (review + the operator's actor-risk addition).** The draft's factual claims were re-verified
against the code, the 19 display rows and the decision log (section 0); three corrections were applied to the change
list (C4 row scope, C6 route ownership, C9 red surface, OD12's "content rows only") and the operator's second report
of the same day added the **actor-risk leg** (section 1.1 verbatim, section 4.3b the model, C10-C13 the change rows,
OD13-OD15 the open decisions, and the section 6.1 tests). Still a draft: no code, content, pack, test or database
change has been made for any of it.

**Purpose:** record the operator's issue report verbatim, show how the issue manifests in the session journal, inventory
the model as it is now, and put the proposed separation of concerns on one page for review. The operator will refine the
model; implementation waits for approval.

---

## 0A. Third pass — the decision-ready plan (2026-12-15; supersedes conflicting text below)

**Status:** full reviewed proposal for operator rulings. Every decision below is marked **SUGGESTED**, with its reason and
its link to the product vision. Nothing is implemented. This section supersedes the earlier 13/6 display split, the
"optional witness" wording, the "lock field does not exist" statement, the "D-189 is dead code / the S2 stuck branch
handles the pre-scene" statement, the `TendencyEditor` UI seam, and the OD15 proposal to exempt displays. The older
sections remain as the review history and evidence trail; on any conflict, this section wins.

### 0A.1 The product vision this must serve

From `DRAMA-ENGINE-INTENT.md`:

1. **The encounter is the goal.** A night must reach the encounter, its finish, its resolve and its return; the emotional
   texture is fuel, not a substitute.
2. **The people drive.** The same room means different acts for a cautious wife, an aroused wife, a fearless wife, an
   oblivious husband or a watchful husband. Different characters must produce different nights.
3. **The manager decides; the pick is the law.** No lower layer may veto or silently replace a legal pick. Genuine
   boundary/limit/consent is the only hard no.
4. **The gates are routes.** Privacy, exposure, cast and the husband's awareness are conditions to route around, not
   excuses to stop the encounter.
5. **The escalation is state.** The ladder is a guideline; clothing and exposure are not the ladder.
6. **The journal is the truth; the prose is the render.** Characters may act only on their own belief, never on hidden
   facts, and the prose may not contradict the selected act or the state.

### 0A.2 Executive recommendation

**Two distinct features are in this plan. Do not merge them:**

| Feature A — DISPLAY (wife flashing) | Feature B — EXPOSURE (encounter nudity / clothing) |
|---|---|
| The wife's seduction of the other man; his answer; her thrill from the risk; the husband's proximity, perception, knowledge and response. | The encounter's clothing/undress legality: what the act does to clothing, whether the live place, entry conditions and actors allow it, and how the pair route to a place that can. |
| Input: display metadata/deniability and visible audience/husband context. | Input: encounter act `exposureTier`/`publicContact` and the live place/actor exposure context. |
| It is not an encounter intimacy act and carries no ladder code or exposure window arm. It does not enter `ExposurePolicy`. | It applies only to encounter exposure acts; a display is not an `EncounterExposure` consumer. |
| Its own policy, facts, response seam and tests. | Its own policy, route planner, config and tests. |

The only shared machinery is the **world situation**: presence/perception, the live environment/place readings, and
the belief model. Sharing inputs does not make the two features one rule. They have separate slices, acceptance and
configuration. Do not put `exposureTier`, `publicContact`, `ExposureRoutePlanner`, or `exposureRisk` onto display rows.

Ship this as **two independently approved slices** (one per feature):

- **Slice 1 — DISPLAY.** Remove universal `alone`; make the display an act the wife offers to the other man whether the
  husband is absent or nearby; split display eligibility correctly; make the husband's presence, perception, knowledge
  and response separate, state-driven axes; add the display witness/response seam; keep the manager's pick as the law
  and make the Director panel show original pick versus final played beat. Numeric display risk tuning is separate
  (R4a, below); the slice does not depend on the encounter exposure config.
- **Slice 2 — ENCOUNTER EXPOSURE / PRIVACY.** One encounter-act exposure/contact metadata source; one live
  place-and-entry reading; one actor-risk reading; one shared encounter exposure route planner; persisted/UI-backed
  `exposureRisk` config; then retire the manager's intensity/privacy/cast ownership. The S2 frame route and D-284
  become callers of the same planner, not alternative route logic.

D-379 remains a **separate owed acceptance**. Nothing here claims D-379 accepted, closes S5, or changes the required
fresh non-harness night for that work.

### 0A.3 Suggested decisions, why, and the vision link

| ID | SUGGESTED decision | Why this is the right shape | Product-vision link |
|---|---|---|---|
| **D1** | **A display is the wife's seduction of the OTHER MAN.** `aim` continues to describe what she does for him. Husband proximity is separate context, never an eligibility requirement. | Fixes the actual defect without turning every display into a display for the husband or making a nearby husband irrelevant. | The encounter is the goal; she is enticing him. The husband is the danger and the texture. |
| **D2** | **Sixteen rows are legal with the husband absent.** Only three explicit knowledge-situation rows require him: `display.unaware`, `display.pretends`, `display.knows-she-does-not`. The earlier 13/6 split is withdrawn. `.unaware` on the three family variants is her inattention, not proof that the husband must be present. | Matches the meaning of all 19 rows. The three exceptions have "he is present" as their premise; the other sixteen do not. | People drive: the same display can work alone or under his nose, depending on the situation and the cast. |
| **D3** | **Presence, perception, knowledge and response are four separate axes.** Nearby is not seen; seen is not understood; understood is not consent. | A watchful husband can see; an oblivious one can miss; either can explain it away. Knowledge does not force confrontation or delight. | Character state, not a row-level script, decides his response. Prose acts only on belief and perception. |
| **D4** | **The husband's response is his own state-driven model:** miss / explain away / pretend (`hides-knows`) / thrill / know and not care / confront later / participate where the situation permits. Dispositions select/weight; facts and affect record the outcome. Trait values do not change. | Covers the operator's "pretends, gets a thrill, does not care" without adding a branch for every sentence. "Knows and does not care" is a valid outcome, not an absent branch. | Different husbands produce different nights; the emotional engine fuels the encounter instead of replacing it. |
| **D5** | **The wife's extra thrill comes from her BELIEVED proximity and the risk, not from the hidden truth.** Her known/oblivious/watchful reading of him raises or lowers it; a concealed husband she does not believe is nearby adds no thrill. | Otherwise the wife reads omniscient state and the Concealed/Secret models break. The reader may know more than she does. | The journal is the truth; the prose is belief-bound; dramatic irony stays intact. |
| **D6** | **Use a display-witness mechanism, not `WatcherPov`.** The husband can be openly nearby; a display is not an encounter/finish beat. When he is present and able to perceive, append the witness/response path appropriate to the row and the resolved perception. | `WatcherPov` is specifically the CONCEALED watcher's POV on encounter beats; it cannot describe an openly nearby husband. | One mechanism per real question, reusing the existing append/perception patterns without conflating them. |
| **D7** | **The display is a separate feature from encounter exposure; it has its own risk/audience policy.** It does not read the encounter's `exposureTier`, `publicContact`, `ExposurePolicy`, `ExposureRoutePlanner`, or `exposureRisk` block. A display keeps its own authored reveal/deniability requirements and visible-audience rules; explicit nudity in front of uninvolved people stays refused **by the display's own rule**, never by an encounter route (display gets no encounter route). | The wife flashing is not the pair getting naked, and the two decisions must not contaminate each other. The shared part is the world situation, not one policy. | The display serves the seduction; exposure serves the encounter. Each has one owner and no silent merged gate. |
| **D8** | **Remove universal `alone` first.** The manager's `secrecy: concealed` goal must not route a legal public pick. Keep D-187 public-company behavior until the new contact metadata replaces the intensity proxy. | The reported step-3 slip is eliminated without reopening band-3+ acts in company. The manager currently evaluates this rule only for ladder-tagged acts; displays and ordinary `om.*` approaches are not made slip-able by it. | The manager's pick is the law; the public approach/display/flirt actually plays. |
| **D9** | **ENCOUNTER exposure metadata is authored data, not ladder/code/intensity.** One `exposureTier` (`none/cloth/freed/bare/undressed`) and one `publicContact` (`open/covered/private`) feed the encounter gate, `ActStaging`, `GarmentClauses`, the contract and the verifier. Register variants inherit/declare the same metadata. This metadata is on encounter acts only, never on `display.*` rows. | Today `ExposurePolicy` and `ActStaging.ReadingOf` derive depth independently from code/family and can disagree; one source is required. Display is a different feature with its own payload. | The ladder is state/sequence, not clothing; gaze/kiss/touch work while naked and undress is not mis-staged. |
| **D10** | **The live place cap is composed, not a permanent location verdict.** Start with `undressLimit`, then read live environment/time, visible occupancy, nearby people, traffic, `walkIn`, cover, and the existing `lock` facility. | The 8 PM full living room and 3 AM empty room are different states. `Facilities` already contains `lock`; a second lock field would be duplication. | The situation is the unit; the same place can support different nights. |
| **D11** | **ENCOUNTER actor risk is a second cap, never a pick-veto or a staging clamp:** `requiredTier <= placeCap` AND `requiredTier <= actorCap`. If too deep, the shallower encounter ACT is used or the encounter route fires. This formula does not run for `display.*`; display has its own D3-D7 policy. | The place can host more than a cautious wife will risk, and the encounter act must stay honest (`bare` is not re-staged as `cloth`). | People drive the encounter; exposure gates are routes; staging never contradicts the act. |
| **D12** | **Actor risk uses belief and configured terms.** Husband proximity/attention comes from `BelievedPresenceBuilder` and the husband she knows; his secret facts never enter her calculation. `KnowledgeState.Open` alone turns the husband-caution term off in this slice; `Secret`/`Mutual` do not. | Prevents omniscient cheating and preserves dramatic irony. Sanctioned does not mean "in front of other people". | The journal is the truth, and the actor is a person with her own knowledge. |
| **D13** | **The state surge is bounded.** Arousal/thrill/need may raise the configured willingness by at most the configured one-tier bonus; visible bystanders, entry risk, place limits and hard limits are never removed. | Produces "caught up in the moment" without "she is horny, therefore undress in a crowded room". | The people drive, but consent/boundaries and the genre's discovery risk remain real. |
| **D14** | **The other man is a bounded modifier, not a veto.** His pursuit/assertiveness can encourage; discretion can restrain; if both undress, the lower willing cap governs. | The operator asked for his dispositions too, without making him the owner of her choice. | The other man is a person, while the wife remains the actor who chooses. |
| **D15** | **One shared encounter `ExposureRoutePlanner` replaces manager-unmet routing.** It plans an eligible route for an actual encounter act's exposure/contact need (pre-scene) or the open frame's policy/stuck need (S2), validates destination against both encounter caps, and runs once. Displays, public gaze/flirt/proposition/pursue are not route inputs. | D-189 cannot simply be deleted: S2 requires an open frame and therefore cannot route the first exposure act. The shared planner removes that gap and keeps one decision path, without owning display behavior. | Gates are routes for the encounter; the public approach/display is not pre-empted by a privacy route. |
| **D16** | **Remove `NoUndressBand` and the manager's privacy/cast ownership AFTER D9/D14/D15 land.** Keep only genuine hard boundaries in the manager. The public-contact metadata preserves D-187's low-act legality and D-242's cover model. | Simply deleting the checks would undo the party's legal gaze/kiss behavior and re-admit high-band contact in company. | One hard no for boundaries; no lower-layer veto over a legal pick. |
| **D17** | **All ENCOUNTER exposure-risk values are persisted, UI-backed config.** Add the required `exposureRisk` block to EngineSettings schema/payload and the `DramaKindDescriptors` editor (the `commitments` path), not `TendencyEditor`. Missing/invalid values fail `DRAMA-CFG-002`. This block is not read by display; any display risk knobs are a separate block/surface, not a hidden second use of this one. | Matches the repo's no-fallback rule and gives the operator the encounter dials without entangling the display feature. | The people drive through tuneable, explicit data; no invented defaults. |
| **D18** | **Preserve the existing public sequence by state, not a hard script.** The display, his flirt and the low acts can win legally; the route fires only for a real exposure/contact need. Keep D-012/D-182/D-294 behavior under test and re-read D-211 after Slice 1. | A hard-coded "flash → flirt → facade" sequence would re-create the script the engine rejects; the bug is the pre-empt, not the proposal model. | The manager's pick is the law and the encounter unfolds from state. |

### 0A.4 The display model in one picture — separate from encounter exposure

**Display is the wife flashing the other man. Encounter exposure is the pair removing clothing for the encounter.** The
display is not an encounter act and does not enter `ExposurePolicy` or `ExposureRoutePlanner`. They may happen in the
same scene, but the selection, facts, configuration and acceptance are separate.

| Axis | Legal values / source | What it may change |
|---|---|---|
| Audience | `other` for the base display; an explicit husband-directed performance is its own authored case | the viewer, the display contract, the other man's answer |
| Husband proximity | absent / nearby / believed-near from the wife's view | her risk/thrill; never the base eligibility of the 16 |
| Perception | automatic only when present and able to perceive; propensity from his perceptiveness + attentiveness | nothing / `watched` / his attention |
| Knowledge | unaware / explains away / knows-it-was-for-the-other-man | what he can say and do later; never her hidden-truth reading |
| Response | misses / explains away / pretends (`hides-knows`) / thrill / does not care / confront later / participate when the situation allows | his affect/facts and future behavior, not a script |

The three exception rows remain authored knowledge situations (above). On the other sixteen, a nearby husband can still
notice, pretend, thrill or not care; on all nineteen, the display is still the wife's offer to the other man.

### 0A.5 The ENCOUNTER exposure gate — NOT the display gate

This gate is for **encounter acts that remove clothing or need bare/full exposure**. It applies to no display row.

```text
requiredTier (encounter act metadata)
    <= placeCap (authored undressLimit + live occupancy + nearby + traffic + walkIn + lock/cover + environment/time)
    AND <= actorCap (wife willingness + bounded state + other-man modifier + belief-of-husband + arrangement)
    AND <= hardCeiling (configured visible-bystander and entry bounds; never raised by state)
```

- Missing required encounter config/affordance/dimension = `DRAMA-CFG-002`, naming the storylet/agent/place/field.
- No defaults, no clamp, no `intensityBand` proxy, no ladder-family inference at runtime.
- The route is not a failure. The selected encounter act stays the law when legal; when its real exposure need cannot
  be met where the pair are, the shared encounter planner offers the one eligible route.
- **Display keeps its own eligibility and audience/perception/response rules (0A.4). It does not pass through this
  gate and gets no exposure route from it.**

### 0A.6 Implementation slices and files

**Slice 1 — DISPLAY (wife flashing; engine + content + tests; no encounter exposure config):**

- Remove `EncounterIntentBuilder.SoftAlone` and `EncounterManager`'s `alone` branch, preserving the privacy/cast checks.
- Display rows + `DisplayStoryletConverter` as one approved migration/content pass: 16 optional-presence rows; the 3
  explicit husband-context rows; remove the base family's universal "husband must not see" clauses; retain/rehome the
  `display.kneel` Perception model and `display.unaware`/`pretends`/`knows-she-does-not` knowledge setups.
- Add the display witness/response seam (bindings, placement, presence-conditional check, contract, fact/affect
  outcome). Do not reuse `WatcherPov`; the husband can be openly nearby. Do not add generic optional roles unless a
  consumer audit supports that wider change. Do not call `ExposurePolicy` for a display.
- Add display-specific risk/audience inputs only where required by D7 (the visible-uninvolved-people safety bound), in
  the display policy/payload. No `exposureTier`, `publicContact`, `ExposureRoutePlanner`, or `exposureRisk` dependency.
- `DirectorPanelView`: show the original picked storylet and the final played storylet/route reason separately, with
  plain-language conditions. The wife's `act.gaze` pick must never read as "the slip was proposed".
- Update existing tests and the named red surface. No pack/publish/reseed until the implementation "go" includes it.

**Slice 2 — ENCOUNTER EXPOSURE (getting naked / clothing removal; no display rows):**

- Add metadata to the `Storylet` payload + schema + converters for ENCOUNTER acts only: `exposureTier`,
  `publicContact` (register variants inherit unless re-authored); one `ActExposure.For(...)` reader;
  `ExposurePolicy`, `ActStaging.ReadingOf`, `GarmentClauses` and the contract consume it. Explicitly exclude
  `display.*` from this metadata and from `ExposurePolicy.RequiredCap`.
- Add one live **ExposureContext** reader in Domain: place + environment/clock + occupancy + nearby + traffic + walk-in
  + lock + cover + pair/frame. `SceneBriefBuilder` and `ExposurePolicy` consume the same reading; no duplicated
  environment resolution. The reader is shared world state; its consumer is the encounter model.
- Add the `exposureRisk` EngineSettings payload/schema/editor (`DramaKindDescriptors`, not `TendencyEditor`) and the
  strict loader. All policy inputs are required.
- Add `ExposureRoutePlanner`; route the selected encounter act's genuine requirement, then the frame policy/stuck
  need; D-189's `Unmet` block and `RoutingCandidateOrNull`/`IsRoutingBeat` are removed once the planner is proven;
  S2 and D-284 keep their own triggers through the planner. A display is never a route requirement.
- Retire `NoUndressBand`, `SoftPrivacy`, `SoftCast` from `EncounterManager` only after `publicContact` carries their
  legal-party behavior and the targeted tests prove D-187/D-242 survive.

### 0A.7 Acceptance matrix (map back to the vision)

**A. DISPLAY acceptance (separate):**

1. **The encounter is the goal:** at the party with company, the wife's legal `act.gaze` remains the played beat; no
   `alone` route replaces it. A display is legal with the husband absent and with him nearby; his flirt and low acts get
   their legal turns; no forced script is added.
2. **The display is the seduction of the other man:** his `displayed` outcome remains aimed at him; a nearby husband
   may miss, explain away, pretend, thrill or not care; she is never told hidden facts; "knows and does not care" is
   legal. The three knowledge variants retain their explicit premises.
3. **The people drive:** oblivious vs watchful husbands produce different perception/response outcomes on the same
   display; her believed-proximity thrill differs from the omniscient truth; no display result is sourced from
   `ExposurePolicy`, `ExposureRoutePlanner`, or `exposureRisk`.
4. **Bounds:** a display's explicit nudity is refused in front of uninvolved people by the display's own
   audience/safety rule; the husband's presence never makes nudity legal.

**B. ENCOUNTER EXPOSURE acceptance (separate):**

5. **The gates are routes for encounter clothing/nudity needs only:** the first exposure-blocked act gets one legal
   route when one exists, including before a frame exists; no public gaze/display/flirt/proposition/pursue is routed
   by this mechanism. A missing route leaves a named ineligible result, not unsafe prose.
6. **The escalation is state:** gaze/kiss/touch/grope while naked passes without a clothing step or exposure failure;
   `act.undress`/bare/full depth obey the live place/actor/entry caps; the gate and `ActStaging` read the same value.
7. **The people drive:** cautious vs uninhibited wives produce different encounter exposure depth in the same room;
   the same room at 8 PM with people differs from 3 AM while empty; arousal/thrill may raise her cap by the configured
   bound but never past visible/entry/place ceilings.
8. **No fallbacks:** every missing encounter config/affordance/required dimension fails by name; state arousal cannot
   lift a visible-bystander/entry/place ceiling; `KnowledgeState.Open` turns off only the husband term; sanctioned
   nudity in front of other people remains refused. `husband-allows` is not silently treated as Open without a ruling.

**C. Night proof (one per slice, separate):** one fresh non-harness night per slice after the implementation "go",
with the exact session ids, beats, display perception/knowledge/response outcomes for Slice 1, and route/exposure
outcomes for Slice 2. The harness is not run unless explicitly requested.

### 0A.8 Operator rulings requested now

| Ruling | Suggested answer | What changes if the operator disagrees |
|---|---|---|
| R1 — display target/proximity | D1-D5: the display is for the other man; absence is legal; husband proximity changes risk/response. | Decide whether any display should be husband-directed; those become explicit rows, not the base family. |
| R2 — display scope | D6-D7: the display is its own feature; the 16/3 eligibility split; witnessed responses are possible on every row; display has its own audience/safety policy and never consumes encounter exposure config/routing. | If no displays should be husband-required, the three knowledge variants are re-authored rather than deleted. |
| R3 — encounter exposure metadata | D9-D10: one `exposureTier` + `publicContact` on encounter acts only; existing lock facility; live environment. | The exact tier names may change before schema implementation; the one-source rule and the display exclusion must not. |
| R4a — display risk/safety values | D3-D7: tune the display's own reveal/deniability and audience bounds; no `exposureRisk` dependency. | The operator sets any display-specific numbers; explicit nudity to uninvolved people remains refused. |
| R4 — encounter actor-risk values | D11-D14: tune weights/thresholds/hard ceilings in `exposureRisk`; proposed starting shape in 0A.9. | The operator sets the numbers; the mechanism stays config-only and fail-fast. |
| R5 — routing | D15-D16: one ENCOUNTER ExposureRoutePlanner; remove manager-unmet routing only after it covers the pre-scene and open frame; preserve D-187/D-242. Display is not a route input and gets no exposure route. | No alternate router is introduced; a different owner is acceptable only if it is still one decision path. |
| R6 — rollout | Slice 1 and Slice 2 are separately approved, built, targeted-tested and night-proven; D-379 acceptance remains separate. | No combined big-bang implementation. |

### 0A.9 Proposed ENCOUNTER `exposureRisk` starting values (for R4 tuning, not code defaults)

**This block is for encounter exposure (getting naked / removing clothing). It is not read by display.** Display
risk/safety is a separate R4a decision and may use its own authored values; it must not be inferred from this block.

**Approved and persisted 2026-12-15 (D-385).** The exact JSON starting values (the Slice 2 proposal) are recorded in
`DECISIONS.md` D-385 and `content/drama/EngineSettings/engine.md`; the runtime reads only that authored block through
`ExposureRisk`. Slice 2 is partial: the manager/D-189 retirement and S2/D-284 caller migration remain (D-385).

| Input | Starting rule for the operator to tune |
|---|---|
| Tier order | Use the existing `ActStaging` vocabulary and indexes, ONE time: `cloth=0`, `freed=1`, `bare=2`, `undressed=3`. `none` is a separate marker meaning "this act has no clothing requirement"; it never enters the cap comparison. Do not create a second 1=4 numbering. |
| Place ceiling | authored `undressLimit`: `none=0` (`cloth` only), `partial=2`, `full=3`. Visible-alone/cover can lift the authored place as the existing `FrameBands` rule does; no invented fallback. |
| Visible bystander who can perceive | ceiling = `cloth`; `freed`/`bare`/`undressed` refused in plain sight |
| `walkIn && !lock` or high traffic/nearby people | ceiling = `cloth`; locked + empty 3 AM removes this ceiling |
| Wife willingness | configured weighted score over the authored dimensions; thresholds map to tiers; below the first threshold = `cloth` |
| State bonus | max +1 tier from arousal/thrill/climax; never raises a hard ceiling |
| Husband near + watchful | ceiling = 2 unless Open; near + oblivious = configured higher ceiling; believed elsewhere = configured; unknown = configured caution value |
| Other man | bounded modifier; min of the pair's own undress willingness when both remove clothes |
| Open arrangement | removes only the husband-caution term; visible-bystander/entry/place ceilings remain |

**Why these numbers are suggested:** they make the three deniability tiers legible (mostly clothed / partial / full),
let the cautious and the uninhibited differ, and make the 3 AM room different without ever allowing a visible-bystander
nudity exception. They are the operator's tuning surface, not an implementer choice.

---

## 0. Review of this draft (second pass, 2026-12-15)

**Verdict:** the diagnosis stands. Every code claim below was re-verified in this pass and is correct. Three
corrections and one large addition are needed before implementation: C4's row scope, C6's route ownership, C9's red
surface (and OD12's "content rows only" for the display change), and the **actor-risk leg** the operator added the
same day, which turns the exposure model from a place-only cap into place x actor willingness.

### 0.1 Verified claims (evidence, re-read this pass)

- `EncounterManager.NoUndressBand` is 2, documented "the highest intensity band that needs NO undress", and is the
  privacy/cast gate; the `alone` branch has no act check at all (it fires whenever the intent carries `alone` and more
  than two are co-located). `EncounterManager.cs:47-54, 100-117`. Verified.
- The intent conditions are ENGINE-authored, not content: covert visibility + same-room/nearby adds `privacy` +
  `alone`; unaware knowledge adds `cover`; threesome/cuckold/stag adds `cast-exclusive`.
  `EncounterIntentBuilder.cs:62-77`. Verified. (So removing `alone` is an engine change; no content row carries it.)
- The D-189 route prefers an eligible routing beat over the chosen act when `Verdict.Unmet` is non-empty, and the
  note string matches the journal verbatim ("routed the unmet ... via ..."). `DramaStepOrchestrator.cs:6641-6663,
  6773-6783`. Verified.
- `SceneBriefBuilder` computes `Interruption` from traffic + `place.WalkIn` + audibility, and its comment states
  "the door is the interruption reading, not the exposure one". `SceneBriefBuilder.cs:141, 174`. Verified.
- `ExposurePolicy.RequiredCap` derives depth from the window arm + `ActRungs.CodeOf` / `ActStaging.FamilyOf`
  (2b -> 3; 2a/2d -> 2; manual/oral/grinding/penetrative -> 2); `EffectiveCap` reads the place's authored
  `undressLimit` + `CelFunctions.VisibleAlone` + the dyad cover. It reads NO clock, no occupancy distribution, no
  traffic, no walk-in. `ExposurePolicy.cs`. Verified.
- All **19** display rows carry `present(husband)` AND `location(wife).privacy >= 20 or dyad(wife, other).concealment
  >= 20` (read across all 19 files this pass). Verified.
- `act.gaze.md` has no `alone` in its preconditions and carries band 1-2. Verified.
- The decision log: D-012 (the display is the entry, once per encounter), D-211 (the display/flirt/facade counts are
  open), D-294 (a serving act outranks the pursuit; the display is not an escalation act), D-310 (the watchful preset
  calibrated to the gates), D-311 (the kneel husband Perception check, decided not forbidden). Verified in
  `DECISIONS.md`.
- The D-379 correction pass touched `ActDefiningClauses`/`RepairLoop`/`VerificationRecord`, the 2a/2d rows and
  `ExposurePolicy.RequiredCap` - not the manager's soft conditions, the scheduler, or the D-189 route. Verified.
- The S2 frame route already exists and owns exposure/access routing:
  `StoryletSelector.ApplyPrivateRouteReservation` fires on two named branches - the frame's policy floor (the pair's
  place below the frame's `privacyFloor`) and the stuck ladder (no eligible real act, no finish) - and a completed
  frame never routes again; D-284 owns the cannot-finish route-out. Verified in `StoryletSelector.cs:3898-3945` and
  the `PrivateRouteTests`/`EncounterFrameTests` payloads.

### 0.2 Corrections applied to the change list

1. **C4 scope (SUPERSEDED by section 0A.3 D1-D7).** The second pass split the rows two ways:
   - **13 base/daring rows** (`kneel`, `kneel.daring`, `bend`, `bend.daring`, `flash.tits`, `flash.pussy`,
     `flash.ass`, `down-blouse`, `reach-up`, `self-touch`, `upskirt`, `upskirt.daring`, `upskirt.showpussy`): the
     husband gate is the reported bug. These lose `present(husband)`.
   - **6 husband-presence STORY rows** (`display.unaware`, `display.pretends`, `display.knows-she-does-not`, and the
     three family `.unaware` variants `kneel.unaware`/`bend.unaware`/`upskirt.unaware`): their contract is "the
     husband is present and does not see / sees and pretends / knows she does not know". Removing his presence
     breaks their story. These keep a presence requirement.
   Also: the rows are GENERATED by `DisplayStoryletConverter` (the D-310/D-311 pattern - the converter carries the
   gates so a regeneration keeps them). A content-only edit would be reverted by the next convert; the change is
   converter + content in one pass, then `pack-manifest` + seed. OD12's "content rows only" was wrong for C4 and is
   corrected in section 7.

   **Third-pass correction:** the correct split is 16/3, not 13/6, and the base display is the wife's seduction of
   the other man with the husband's proximity/perception/knowledge/response as separate axes (0A.3 D1-D7). Do not
   implement the 13/6 split above.
2. **C6 route ownership (SUPERSEDED by section 0A.3 D15-D16).** The second pass proposed delete + prove. The third
   pass found the pre-scene gap: S2 requires an open frame, so it cannot route a first exposure-blocked act. The
   decision is one shared `ExposureRoutePlanner` called by the selected-act requirement and the open frame/stuck
   ladder; the D-189 `Unmet` branch retires only after that planner is proven. Do not implement the old "S2 stuck
   branch is enough" claim.
3. **C9 red surface (named, not generic).** C1's retirement is expected to redden: `AgentPolicyTests` (the
   privacy/cast unmet tests), `AgentDirectorTests` (the `Intent([Privacy])` set, including the pre-existing
   veto-behavior test), `EncounterPhaseTests`, `ExposureStateTests`, the `DirectorPanelView` condition-label mapping
   (`DirectorPanelView.cs:444`), plus the display/pack classes for C4 (`DisplayContentTests`, `PackValidityTests`,
   `DisplayPerceptionDecisionTests`). Those are this change's own reds to update; the pre-existing reds list must be
   reported separately per the repo rule.

### 0.3 Gaps found in this pass

- **G1 (the largest): no actor leg.** The model has a place leg only. The operator's same-day addition (section 1.1)
  requires the actors' risk calculus - section 4.3b adds it, C10-C13 implement it.
- **G2: OD9 is resolved by the belief model, pending the operator's confirm.** Her risk reads what SHE believes
  (`BelievedPresenceBuilder` never sights a concealed target; the preset she knows him by is state), so an actual
  concealed watcher does not raise her risk - the dramatic irony is the reader's, and the
  discovery/vantage machinery already carries the "he might catch them" consequence. D-317's visible-occupancy rule
  stays. **Third-pass correction:** do NOT read `husband-stance` or other private knowledge facts into her risk. Use
  only her believed proximity, her knowledge of his personality, and the explicit arrangement she knows (D12).
- **G3: no-fallback compliance for the new leg.** Every input and weight must be persisted config (`EngineSettings`)
  with a UI surface; missing/invalid fails by name (`DRAMA-CFG-002`), never a default. The D-161 `commitments` block
  and `sessionDefaults.crossingPropensityScale` are the in-repo precedents. **Third-pass correction:** the UI seam is
  the EngineSettings catalog descriptor (`DramaKindDescriptors`, the `commitments` section), not `TendencyEditor`.
- **G4: one vocabulary.** Section 4.2's proposed taxonomy (none/reveal/partial/remove/full/require-state) would
  create a second vocabulary beside `ActStaging.ExposureOrder` (`cloth`/`freed`/`bare`/`undressed`) - the staging
  clause and the gate must not disagree. The metadata adopts the four existing tiers plus `none`, and
  `ActStaging.Select` reads the same metadata (one source).
- **G5: contact visibility is not this slice.** C2's `none` for gaze/kiss/touch must not silently exempt visible
  contact from the risk story: contact in company is the facade/cover model (D-242 slice 1) plus D-187's ruled
  low-band legality. OD14 puts the boundary on the record; the two mechanisms share the one risk reading (C11) but
  do not merge responsibilities.
- **G6: the D-294 dynamics change when `alone` retires.** The measured alternation in `6dfc7865` steps 6-9 (her act's
  utility fell when the urgency floor dropped once `alone` was met; the om then took beats) was partly driven by that
  drop. With `alone` never emitted, the serving act keeps the floor - that is D-294 as ruled - but the acceptance
  night must confirm the om's pursuit still takes beats when no act is proposed/eligible (the round machinery).
- **G7: the display's husband side needs mechanics, not only eligibility.** The kneel trio's `Perception` check reads
  `agent(husband)` from the state regardless of his location: with him absent, the dice could still resolve `lands`
  and the prose would claim a sighting from another room. His check and his rendered position must be
  presence-conditional. **Third-pass correction:** the precedent is an engine-appended witness/response seam, not
  `WatcherPov` (which is the concealed watcher on encounter beats); the husband may be openly nearby, and the
  perception/knowledge/response axes are separate on all rows (section 0A).
- **G8: C8's lock input already exists.** `LocationDefinition.Facilities` is authored and its valid vocabulary
  includes `lock`; use `Facilities.Contains("lock")` with `WalkIn`. Do not add a duplicate lock field. The live-cap
  inputs are occupancy, `world.clock`, traffic, `WalkIn`, `Opportunity`, sound, cover and the environment.
- **G9: sequencing.** The D-379 republish/reseed + ONE fresh non-harness night is still owed; the S-slices are in
  flight and the running binary predates the correction. This plan's implementation is sequenced after it
  (section 10).

---

## 1. Operator report (verbatim)

The following are the operator's statements from the 2026-12-15 review, in the order raised. They are the requirement
and are preserved as written:

> "something is out of whack, display it not supposed to depend on the husband being there, she should do whether he is
> there or not, she does want the husband to see her do it is the nuance, she will do it if she is alone with the other
> man. the acts need to model the real world, act like gaze kiss touch groping CAN happpen while naked, are we modelling
> that kissing cant happen if they are naked? No. the specifice storlet Act.Undress was happening in locations that did
> not make real world sense, prose were happening removing clothes in scenarios that do not make real world sense. WE
> ALREADY had this in the design AND Implemetions, locations have a level of what nakedness is allowed, the actual
> scenario should define if it can happen or not, the Living Room at 8;00 PM full of people is differetn thant 3;00 AM
> when NOBODY is around"

> "gaze does not need to be alone"

> "so confusing, the undress rule is meant to stop actors getting naked IN PLAIN SITE of other people that she is not in
> an enounter with, these 2 things should not be related at all act.gaze has intensity band max 2, NoUndressBand is 2,
> undress should be prevented in NOT private areas or where it is likely somebody else may come into the area, No
> locking door, not private area, people nearby, not sure how it got embeded into the intensity and ladder and whatever.
> No changes just proposals"

> "I dont understand 'The wife is chosen. display.kneel is eligible but no agent proposed it;' The Wife Agent proposed
> it? There is not Slip Away proposed here, Step 3 ... Proposals (3) ... i would expect Becky own pleasure act.gaze
> 2.01 ... what am i missing?"

The operator's expected public sequence, from `DECISIONS.md` (D-012 and the arc ruling), is:

> "flash -> his flirt -> facade grope (touch/grope over the clothes) -> brief private (blow job) -> composed return ->
> repeat/escalate -> penetration -> facial."

### 1.1 The operator's second report (verbatim, same day 2026-12-15 - the actor-risk requirement)

> "i also want to add the concept that the actors stats can also influence if they will get naked, the wife in an
> encounter with another man first does not want to get to get caught, which means she does not want her husband to
> see what is happening primarily and also other people to see which may lead to her husband finding out. getting
> undressed fully is more risk because if somebody was to come by it will be harder to deny what is happening, partial
> undress the same but less risk (taking of top only), keeping clothes mostly on (pull pants down, lift top up)
> carries less risk beacuse it is easier to cover up quicly."

> "the point i want to make is that given this the wifes desire or being caught up in the moment or other relevant
> constituions may allow for riskier behavours, this does not mean she will take top off or drop her dress becuse "she
> is horny" in room with people nearby espesially her husband."

> "I do not want to fully restrict a location from allowing full, partial, half on as a hard rule, it will depend on
> the wife actor, also the other man stats and dispostions, the husbasd dispostions as well, if the with knows the
> husband is ovblivious vs watchfull also plays into the risk factor, also there will be scenarios where the wife is
> allowed to be with other men and the husband knows, this does not mean she will get naked and do sex acts in a room
> with other people around."

Read together with the first report: the undress rule is the risk rule - "the undress rule is meant to stop actors
getting naked IN PLAIN SITE of other people that she is not in an enounter with" - and the place's level is a base,
not a permanent verdict: "the Living Room at 8;00 PM full of people is differetn thant 3;00 AM when NOBODY is
around". The actor leg in section 4.3b is this report's model.

### 1.2 The operator's third report (verbatim, same day 2026-12-15 - the display clarification)

> "Are you confusing the display somehow, the display are the wife "flashing" the other man, this is her way (with the
> correct stats and dispostion) of enticing tghe other man, the thrill of doing it when her husband is nearby raises
> the elictness for her and the reader of the prose, the husband may actuall see or know she is doing this Display for
> the OHTER MAN, depending on him he acts differently (pretends not to know, gets a thriill form it, just does not care
> at all ETC)"

This is binding requirement D1-D7 in section 0A.3: the display is for the OTHER MAN; the husband may be absent or
nearby; proximity, perception, knowledge and response are separate; and his response belongs to his own state.

## 2. How the issue manifests in sessions

### 2.1 The new session jumps from the party to `brief.slip-away`

Session **`597d281e-74bb-4b67-9823-4cb8c824d208`** was created at 18:45 on the corrected build, with pack
`drama-core@1.9.132` and the app restart at 18:44:49. `[journal]`

At **step 3** the final plan is `brief.slip-away`, at the hot tub, with `agentDirection.chosenAgentId` = the wife and
`chosen` = `act.gaze`. The recorded proposals are:

| Agent | Goal | Storylet | Utility |
|---|---|---|---|
| Becky | own-pleasure | `act.gaze` | 2.01 |
| Dean | pursue-sex | `om.flirt` | 0.85 |
| Ken | his-agenda | `discovery.someone-notices` | 0.8 |

`[journal: 597d281e step 3]`

The manager intent is `encounter / with other / finish / secrecy: concealed`, conditions `boundary, privacy, alone,
cover`. The manager is `allowed` but reports `unmet: ["alone"]`; the note is `routed the unmet alone via brief.slip-away`.
`[journal: 597d281e step 3]`

The eligibility report at the same step still has the public approach candidates eligible:

| Storylet | Eligible | Salience |
|---|---|---|
| `brief.slip-away` | yes | 639.4 |
| `act.gaze` | yes | 2100.9 |
| `display.kneel` | yes | 2088.8 |
| `om.flirt` | yes | 2354.9 |
| `om.proposition` | yes | 885.8 |
| `om.pursue` | yes | 1893.9 |

`[journal: 597d281e step 3]`

So the display and the other man's approach are not absent from the candidate pool. They are not the proposal/pick in
this beat; the wife's serving `act.gaze` is the pick, and the manager's soft `alone` condition causes D-189 to replace
the storylet with a routing beat. The display and `om.flirt` never get the turn. `[journal/code: DramaStepOrchestrator
D-189 routing]`

### 2.2 The same shape predates the D-379 correction pass

Session **`1e56d413-5ff9-46ff-9032-90eddc425299`** (the failed D-379 acceptance) has the same step-3 shape: the final
storylet is `brief.slip-away`, the wife's `act.gaze` is chosen, the manager reports `unmet: ["alone"]`, and the note is
`routed the unmet alone via brief.slip-away`. `[journal: 1e56d413 step 3]`

The jump is therefore not introduced by the D-379 correction pass. The correction pass (S4 `ActDefining`, 2a/2d window
arms, buffer/audit, pinning) did not touch the manager's soft `alone`, the scheduler, or the D-189 route. `[code]`

### 2.3 The display family is hard-gated on the husband

All **19** `content/drama/Storylet/display*.md` rows currently contain `present(husband)` in their preconditions.
`[code: content/drama/Storylet/display*.md]` `display.kneel`, for example, requires:

```
present(wife) and present(other) and together(wife, other) and present(husband)
and (location(wife).privacy >= 20 or dyad(wife, other).concealment >= 20)
and (agent(wife).disposition.exhibitionism >= 40 or agent(wife).affect.thrill >= 45)
...
```

`[code: content/drama/Storylet/display.kneel.md]`

The same row's `displayed` effect records `aim: direct` and its Perception check is on the husband (`subjectRole:
husband`; `watched` on `lands`, `falls-flat` otherwise). `[code: display.kneel.md]` The display is therefore already
aimed at the other man, while its eligibility still requires the husband to be present. That is the contradiction the
operator is reporting.

The session journal shows the gate in use: `display.kneel` is ineligible with `presence:husband` in `597d281e` steps 4
and 11, in `1e56d413` steps 4 and 10, and in further sessions including `1d8b0748` step 4, `3ff90c7b` step 6, and
`4f7e9d76` steps 7/15/16. `[journal]` In `597d281e` step 3 the husband is present, so `display.kneel` is eligible, but
the wife does not propose it and the manager's route wins. `[journal: 597d281e step 3]`

This is not the same as the display being proposed and chosen; it is a hard eligibility gate. The operator's nuance is **not merely a witness/aim**. The corrected third-pass model (section 0A, D1-D7) is:
the display is the wife's seduction of the OTHER MAN; the husband may be absent or nearby. If he is nearby, his
presence, perception, knowledge and response are separate state-driven axes; his proximity can thrill her and the
reader even when he never sees it, and his own dispositions decide whether he misses it, pretends, enjoys it, does not
care, or acts later. A woman who wants him to see may deliberately create that situation; that is a specific authored
case, not a universal base-row eligibility rule.

### 2.4 Public exposure was committed in a place that did not permit it

In `1e56d413` steps 14-15 the plan is at `living-room` with `brief.undressLimit: none`; `act.bare-skin` and
`act.breast` are committed, with visible people and the actor's dress/bra removed; step 16 then failed verification.
`[journal: 1e56d413 steps 14-16]` This is the failed D-379 acceptance. The D-379C correction later added the canonical
2a/2d window arm and `ExposurePolicy.RequiredCap` cap 2 for `act.bare-skin`/`act.breast`. `[code: ExposurePolicy.cs]`
That correction addressed the window-arm/cap, not the live scenario/time/entry gate described in this draft.

The historical **`b1ed44a5-6651-4c90-b454-fc3cee359620`** session shows the older form: steps 8-12 play gaze/hand-brush/
bare-skin/breast in the garden with `brief.undressLimit: full` and effective budget 8, step 13 commits `act.undress` in
the garden, and step 14 fails. `[journal: b1ed44a5 steps 8-14]` D-379A recorded that the Brief situation said 2 but
the effective budget became 8, and that `act.undress` played in the open garden. `[operator: D-379A]` The S1 frame now
owns the budget; the live exposure/entry question is still open here.

### 2.5 The low-act / nakedness question

`act.gaze` has no `alone` in its preconditions; its intensity band is 1-2. `[code: content/drama/Storylet/act.gaze.md]`
The manager reports `alone` anyway because the intent contains it and more than the pair are co-located. `[journal:
597d281e step 3; code: EncounterManager.cs]` The live `ExposurePolicy` is keyed to the window arm; gaze, kiss, and the
touch/groping family have no window arm. `[code: ExposurePolicy.cs]` The manager's intent-level `alone` can still route
them. `[journal: 597d281e step 3]` This draft does not assert that a session has already shown a clothing-gated kiss; it
guarantees the opposite with a naked-low-act test. The risk is the manager's intent-level `alone` and the legacy
intensity proxy, not an existing nakedness ceiling.

## 3. Current model - what is out of whack

### 3.1 The manager mixes encounter privacy, intensity, and undress

- `EncounterManager.NoUndressBand` is documented as "the highest intensity band that needs NO undress" and used as the
  privacy/cast-exclusive gate. `[code: EncounterManager.cs:47-54, 100-112]` It treats intensity as a clothing/nudity
  property.
- The `alone` branch has no act check at all: it adds `alone` whenever the intent contains it and the co-located count
  is above two. `[code: EncounterManager.cs:114-117]` This is why `act.gaze`, `display`, `om.flirt`, and the public
  approach get an `alone` unmet.
- The manager intent conditions are applied to every proposal. The `secrecy: concealed` intent is therefore turning
  the first eligible public act into a private-route trigger. `[journal: 597d281e step 3; code: EncounterManager.cs]`
- D-189 then prefers a routing beat over the chosen act: `unmet` is routed, not vetoed. `[code:
  DramaStepOrchestrator.cs:6641-6662]` The final plan storylet becomes the route, while `chosenAgentId`/`Chosen` still
  show the original pick. This is what the operator saw in the panel. `[journal: 597d281e step 3]`

### 3.2 The display's eligibility and its audience are conflated

- All 19 display rows require `present(husband)`. `[code]` The display fact aims at the other man (`aim: direct`); the
  husband's Perception check is a witness outcome. `[code: display.kneel.md]` The husband is made an eligibility
  condition even though the row's own story is a display for the other man.
- D-012 made the display the encounter's entry (once per encounter); D-182 made the wife's display alignment; D-211
  still records the open display/flirt/facade count issue. `[operator: DECISIONS.md D-012, D-182, D-211]` The current
  hard husband gate means the display entry is unavailable exactly when the wife is alone with the other man, which is
  the operator's case.
- The display's `privacy >= 20 or concealment >= 20` clause is also a place gate. It is not the same as the husband
  condition, but it must be reviewed against the operator's "she wants him to see her" aim: a display aimed at the
  husband needs visibility, not privacy. `[code: display.kneel.md; operator report]`

### 3.3 Eligibility is not proposal, and the public approach is not guaranteed

At `597d281e` step 3 the display and `om.flirt` are eligible but the wife's `act.gaze` is the only serving act proposal;
the wife's display is not proposed. `[journal]` This matters separately from the husband precondition and from the
false `alone` route. D-182's display alignment and D-211's count ruling say the wife's display/approach is expected.
`[operator: DECISIONS.md D-182, D-211]` The current `AgentDirector.ServingAct` rule explicitly puts the highest
serving ladder/finish act before the pursuit; the display is not an escalation act. `[operator: DECISIONS.md D-294]`
The `om.flirt` is proposed at 0.85 but loses to the wife's 2.01; `om.proposition` and `om.pursue` are eligible but not
proposed. `[journal: 597d281e step 3]` The draft treats this as an open approach/proposal decision, not as a reason to
reverse the manager's pick.

### 3.4 Exposure depth is derived from the ladder/code and the gate reads the static place

- `ExposurePolicy.RequiredCap` derives the depth from the window arm plus `ActRungs.CodeOf` / `ActStaging.FamilyOf`
  (`2b` -> full 3; `2a`/`2d` -> bare 2; manual/oral/grinding/penetrative -> bare 2). `[code: ExposurePolicy.cs]` The
  exposure requirement is therefore embedded in the ladder code/family, which is the ladder coupling the operator is
  rejecting.
- `ExposurePolicy.EffectiveCap` reads the location's authored `UndressLimit`, live visible occupancy, and the pair's
  cover. `[code: ExposurePolicy.cs]` It does not read the live scenario's time/party state, walk-in entry risk, or the
  brief's `WalkIn`/traffic reading. The gate's cap is the static place score, lifted by concealment.
- `SceneBriefBuilder` reads `place.WalkIn` and environment `traffic` for `Interruption`, and explicitly comments that
  "the door is the interruption reading, not the exposure one." `[code: SceneBriefBuilder.cs:141, 174]` The operator's
  rule says a door that can open / people who may enter is exactly an exposure-safety fact. This is the clearest
  contradiction in the current model.
- The location data already has the pieces: `Privacy`, `UndressLimit`, `WalkIn`, `Opportunity`, `Facilities`, `Sound`,
  and cover zones. `[code: ScenarioSetup.cs LocationDefinition]` `SceneBriefBuilder` already computes a live
  `UndressLimit` from the place limit and live concealment. `[code]` The gate, the brief, and the manager are using
  different pieces instead of one live exposure reading.

### 3.5 Nakedness is not a ceiling on non-exposure acts

The model should keep these separate:

- current wardrobe/nakedness (state);
- what an act does to clothing (act);
- what the place/scenario currently permits (live place);
- who can see it (audience/visibility).

`act.gaze`, `act.kiss`, and the touch/groping family (for example `act.touch.clothed`) have no exposure effect and can
happen while naked. The engine must not
turn the current `ExposurePolicy` (or the manager's `NoUndressBand`) into a "must be clothed to kiss" gate. The tester
must include naked low-act cases.

### 3.6 The historical embedding

- D-167 introduced the place undress gate; D-176/D-177 introduced the manager's no-undress band / privacy-veto
  behavior; D-379 S3 added the window-arm exposure policy; D-379C added 2a/2d cap 2. `[operator/code: DECISIONS.md
  D-167, D-176, D-177, D-379C; ExposurePolicy.cs]`
- `NoUndressBand` is the literal place where intensity became a proxy for nakedness. `[code: EncounterManager.cs:47-54]`
- The ladder code/family is the other place: `ExposurePolicy.RequiredCap` maps `2b`/`2a`/`2d`/families to an exposure
  depth. `[code: ExposurePolicy.cs]`
- The display's husband gate is a separate hard precondition across the display family. `[code: display*.md]`

## 4. Proposed model (for review, not implementation)

### 4.1 One owner per concept

| Concept | Single owner | What it decides | What it must not decide |
|---|---|---|---|
| Current nude/partial/clothed state | Wardrobe state / extractor (D-382) | what the actor is wearing and exposing now | act eligibility, encounter privacy |
| Act's clothing effect | act metadata | none / reveal / remove / require-state | where it is allowed, who sees |
| Live place/scenario exposure safety | `SceneBrief`/live place reading + `ExposurePolicy` | the live nakedness/access cap at this place and moment | narrative intensity, the manager's goal |
| Display audience/aim | display act/aim field and witness facts | target (other, husband, both), witness, deniability | whether the husband is required for eligibility |
| Encounter privacy/goal | manager intent | what encounter the situation wants | global `alone`/undress for every proposal |
| Route | S2 frame/D-189 route for an actual exposure/access need | move once to a place that can host the act | route the public approach because the encounter is "concealed" |
| Intensity/ladder | narrative heat / act sequence | tone and progression | nakedness, private-ness, display eligibility |

### 4.2 Act exposure effect

Proposed per-act metadata (names to be decided; the current window arm can remain as a marker while the explicit
effect is introduced):

- **none**: no clothing/exposure effect. `act.gaze`, `act.kiss`, and the touch/groping family (for example
  `act.touch.clothed`); they can happen while naked and are never blocked by the exposure gate.
- **reveal/partial**: the act reveals a body part; the live cap must allow partial exposure.
- **remove/full**: the act removes clothing to the full state; the live cap must allow full nakedness. `act.undress` is
  the reference; `act.bare-skin`/`act.breast` are partial/bare cases.
- **require-state**: the act requires a body part to be bare but does not itself remove a garment. The gate checks the
  resulting state; if the actor is already bare, no clothing step is required.

The exposure depth must come from this act metadata, not from `IntensityBand`, `NoUndressBand`, the ladder code, or
the act family. If the existing window arm is kept, it is a data marker/validation, not the source of the depth.

### 4.3 Live scenario exposure cap

One live reading, shared by the brief and the gate:

- **Location base**: the location's authored `UndressLimit` is the physical base/allowance. `[code: LocationDefinition]`
- **Scenario state**: current time, party/guest state, visible people, nearby people, environment `traffic`, and
  `WalkIn`/lock/private access. The current 8 PM living room full of people and the 3 AM empty room are different
  scenario states even at the same location.
- **Entry risk**: a door that can open / an unlocked/private-access failure / high traffic lowers the live cap. This
  must not be only an interruption reading; the operator's rule puts it inside exposure safety. `[code:
  SceneBriefBuilder.cs:141 says the opposite today]`
- **Visible occupancy**: a visible third party blocks or lowers the cap; the existing `visible_alone` rule is the
  starting point. A concealed watcher is currently excluded by S3; whether an actual concealed viewer should count for
  exposure safety is an open decision. `[code: ExposurePolicy.cs; operator report]`
- **Cover**: the existing cover/sightline and frame `privacyFloor` remain inputs. `[code]`
- **Wardrobe**: the current state is an input only to the resulting state/act effect; it is not itself an act ceiling.

The draft distinguishes **location**, **legal/physical** and **live scenario** values. The operator's "the actual
scenario should define if it can happen" resolves to the live scenario cap, with the location's authored level as one
input. The current static location `UndressLimit` must not permanently encode the 8 PM party state if the same room is
meant to be usable at 3 AM when nobody is around.

### 4.3b The actor-risk leg (operator addition, 2026-12-15)

The place leg (4.3) says what the room could host. This leg says what the actors would risk. The exposure gate must
require the act's depth to fit BOTH:

```
RequiredCap(act) <= EffectiveCap(place)                                  // the place leg (4.3, as landed in S3)
AND RequiredCap(act) <= WillingnessCap(actors, belief, live reading)     // the actor leg (new)
```

One gate site (`ExposurePolicy` / `ApplyExposureRequirement`), one willingness reading, no second router. The
willingness cap never clamps the staging to a shallower depth of the same act (staging never contradicts the act,
D-192/D-162): a deeper tier is refused at this place and moment, and the shallower tier is the shallower ACT the
ladder already carries (`act.grind.through-cloth` vs `act.grind.bare`; the clothed-touch family vs the bare families).

**The risk terms, in the operator's order:**

1. **The husband term (primary).** She does not want her husband to see what is happening. Her risk is her BELIEF,
   never the truth: the stance she knows (`husband-stance`: unaware < suspects < knows-and-ignores < confronts), the
   husband she knows (his perceptiveness/attentiveness as authored - oblivious vs watchful), and where she believes
   he is (`BelievedPresenceBuilder`: sight / last-known decaying / unknown; a concealed agent is never sighted).
   Husband believed near, watchful, or suspecting -> the deepest tiers are refused; believed far and oblivious ->
   they open. The operator's "if the wife knows the husband is oblivious vs watchful" is this term's input.
2. **The bystander term (secondary, never off).** Other people seeing is a risk BECAUSE it may reach the husband.
   It is not nullified by any arrangement: even a sanctioned wife does not get naked with other people around (the
   operator's explicit bound). Inputs: visible occupancy, nearby people, the brief's `Interruption` reading (traffic,
   `WalkIn`, audibility), and the clock (the 8 PM party vs the 3 AM empty room are different scenario states at the
   same place).
3. **Depth as deniability.** The tiers are the EXISTING `ActStaging.ExposureOrder`
   (`cloth` -> `freed` -> `bare` -> `undressed`) - no second vocabulary (G4):
   - **mostly clothed** (`freed` / the `garment-adjusted` line: trousers down, top lifted) - least risk: easiest to
     cover quickly, most deniable;
   - **partial** (`bare`: skin at the contact, most clothes still on) - the same risk shape, harder to cover;
   - **full** (`undressed`) - most risk: if somebody comes in, there is no way to deny what is happening.
   The display family already carries its own depth-by-deniability fields (`deniability: plain|deniable`,
   `aim: direct|incidental`); those stay the display-side hooks (an OD13 sub-question whether displays ever read the
   willingness cap).
4. **The state term (bounded).** Her desire and being caught up in the moment may open the next tier - arousal,
   thrill, need, libido - but bounded: a state term may raise the willingness tier by at most a configured amount,
   and can never override terms 1 and 2. "She is horny" must not be able to put her top on the floor with people
   nearby, especially her husband. The D-283 crossing-bias pattern (scale the willingness, never remove the terms)
   is the precedent.
5. **The other man's term.** His dispositions scale her risk: assertiveness/pursuit push toward the riskier tier,
   discretion pulls back. His state is an input to the willingness reading, not a gate and not a veto.
6. **The arrangement exception (the husband term only).** When the situation is sanctioned - the knowledge state
   `open`, the `accepted`/`husband-allows` register (the D-154/D-156 facts) - the husband term is OFF: he knows, he
   allows, and in the stag/cuckold situations watching may even be the point. The bystander term is NOT off, and the
   operator's bound stands: a sanctioned wife still does not get naked and do sex acts in a room with other people
   around.

**The hard edges stay hard.** Visible bystanders at the point of contact still refuse `bare`/`undressed` regardless
of the actors' willingness (the operator's first-report rule: "stop actors getting naked IN PLAIN SITE of other
people that she is not in an encounter with"). A missing or invalid input - a dimension the term requires, a weight,
the believed-presence reading - fails by name (`DRAMA-CFG-002`), never a default (the repo's no-fallback rule).

**Configuration (no hidden defaults, G3).** The term weights, the tier thresholds, the bounded state delta and the
hard-edge flags live in the pack's `EngineSettings` as a new `exposureRisk` block (the D-161 `commitments` block
pattern), validated by `PayloadSchemaValidator`, surfaced through the existing EngineSettings editor; every consumer
reads the configured values only. Any change to the calculus is a config edit, not a code path.

**What this changes in the round-trip.** With the actor leg, the operator's arc composes: at the 8 PM party the
cautious wife's willingness cap is shallow - the display and the low acts play in public (D-187's ruled legality),
the deep acts are refused by BOTH legs, and the S2 stuck branch routes the pair once to the place that can host the
depth she is willing to risk; at the 3 AM empty room the place cap lifts, her belief (he is believed far/oblivious)
opens the deeper tiers, and how deep she goes is her own risk acceptance - a different wife a different night (the
intent page's "the people drive").

### 4.4 Display: audience and aim, not husband presence

Proposed display rule:

- **Remove `present(husband)` as a family-wide base eligibility requirement** (all 19 rows currently carry it), not just
  `display.kneel`; a display whose specific aim is the husband may still require him for that aim.
- Require the display's actual audience: the other man for the wife's display; if the display is aimed at the husband,
  require the husband present and in line of sight; if she is alone with the other man, the other man is the audience
  and no husband is required. The current `display.kneel` row already records `aim: direct` and a husband Perception
  check; the husband side must be conditional on his presence and visibility.
- The husband's seeing is a **witness/aim nuance**, not an eligibility gate. When he is absent, the display still
  resolves; the display's `displayed` fact records the aim/witness and the wife/other-man reaction. When he is present,
  the existing husband Perception check/`watched`/`falls-flat` outcome is retained.
- Review `privacy >= 20 or concealment >= 20`: if the aim is "she wants the husband to see her", the condition is
  visibility/line of sight, not privacy. A public display is a legitimate aim; privacy/concealment can be a deniability
  choice, not a universal gate.
- Preserve D-012's display is the entry (once per encounter since scene-close) and the display's outranking/entry
  policy; do not turn the display into a post-pick veto or a mandatory gate. The wife's display proposal/alignment
  (D-182) and the display/flirt/facade count (D-211) remain open and must be reviewed separately from this eligibility
  bug.

### 4.5 Manager: stop deciding exposure and stop applying `alone` globally

- Retire `NoUndressBand` and the `IntensityBand` privacy/cast/alone derivations from the manager. The manager should
  not own undress or the exposure cap. `[proposal]`
- Remove `alone` as a global intent condition applied to every proposal. The manager's chosen public act
  (`act.gaze`, display, flirt, proposition, pursue) must not receive `alone` merely because the encounter intent says
  concealed and more than two are co-located. The act's own requirement or the live exposure gate decides privacy; the
  manager's intent may remain a goal, but not a universal gate. `[proposal]`
- The manager must still be able to report a genuine, act-specific privacy/access need for an intimate act. The
  manager's pick remains the law; this draft is not adding a lower-layer veto or a new "encoder."
- The `secrecy: concealed` intent can remain as a goal. It must not route the public approach; it must not override a
  pick whose act has no exposure/private-access requirement. The phase of the encounter (public approach vs private
  encounter) needs a reviewable rule; see open decisions.

### 4.6 Route

- Keep the S2 frame-owned route and the once-per-frame rule; keep the route as a real selected beat.
- Trigger the route from the selected act's **exposure/access requirement** against the live cap, not from the
  manager's intent-level `alone`. A public gaze/display/flirt/proposition/pursue has no such requirement and is not
  routed.
- If the selected act is an exposure act and the live place cannot host it, the act is not played unsafe. The route may
  move the pair once to a place that can host it; if no route is available, the act is ineligible rather than played
  in plain sight. This preserves the operator's "undress prevented" rule and the interface "gates are routes" rule
  without routing the public approach.
- D-189's current "route any unmet before the act" behavior is the exact mechanism to rebase. The route is not a
  substitute for the exposure gate, and the display/approach is not a route candidate merely because the encounter is
  concealed. `[code: DramaStepOrchestrator.cs:6641-6662]`

### 4.7 Intensity and the ladder

- `IntensityBand` is narrative heat/register. It is not a nakedness cap, not a privacy requirement, and not a display
  eligibility condition.
- The ladder is act sequence. It is not a clothing sequence. A kiss/gaze/touch/grope can happen before, during, or
  while naked; an exposed act can happen at a low rung if the place/scenario and act metadata allow it.
- Remove the `NoUndressBand`/intensity proxy and the `ActRungs.CodeOf`/`ActStaging.FamilyOf` exposure-depth mapping from
  the exposure decision. Replace with the act's exposure effect.

### 4.8 Contract and prose

- The live exposure gate must run before the contract/prose. The writer must not receive a remove/full-exposure beat in a
  place where the live cap cannot host it. The existing `ActStaging`/`GarmentClauses` state-aware behavior stays: a
  garment already removed is not removed again, and a low act while naked has no clothing step.
- Add an explicit contract/verifier expectation for the resulting exposure: the prose must not remove clothes or stage
  nudity beyond the live cap even if a low act is selected. The `act.undress` storylet is the reference case; the
  low-act naked case is the no-exposure-effect case.
- Do not design this as an intensity or ladder clause; design it as the exposure gate's downstream contract rule.

## 5. Proposed change list (not implemented)

| ID | Proposed change | Current evidence | Owner |
|---|---|---|---|
| C1 | Retire `NoUndressBand`/intensity privacy/alone; no manager exposure ownership. | `[code: EncounterManager.cs]`; `[journal: 597d281e step 3]`; `[code: act.gaze.md]` | Domain / manager |
| C2 | Add explicit act exposure effect; low acts `none`; no ladder/code/intensity; naked-play tests. | `[code: ExposurePolicy.cs]`; `[code: act.gaze.md; act.kiss.md; act.undress.md]` | Domain / content |
| C3 | One live exposure cap from location base + scenario/time/party/occupancy/entry risk; gate consumes it; same reading as `SceneBrief`. | `[code: ExposurePolicy.cs; SceneBriefBuilder.cs; LocationDefinition]`; `[journal: 1e56d413 steps 14-16; b1ed44a5 steps 8-14]` | Domain / scenario |
| C4 | **SUPERSEDED by §0A.3 D1-D7 + §0A.6 Slice 1.** Display family: the display is the wife's seduction of the OTHER MAN. Remove the husband requirement from 16 rows; only `display.unaware`, `display.pretends`, `display.knows-she-does-not` require him. All rows support presence/perception/knowledge/response when he is nearby. Rows + `DisplayStoryletConverter` change in one approved pass; add the display witness/response seam, not `WatcherPov`; remove universal husband-blindness clauses. | `[code: display*.md x19; DisplayStoryletConverter]`; `[journal: 597d281e steps 4/11; 1e56d413 steps 4/10]`; `[operator report: §0A]` | Content / director |
| C5 | Review display entry/proposal: D-012 entry, D-182 alignment, D-211 counts; no post-pick veto; manager's pick law. | `[operator: DECISIONS D-012/D-182/D-211/D-294]`; `[journal: 597d281e step 3]` | Design / director |
| C6 | **SUPERSEDED by §0A.3 D15-D16.** Add one `ExposureRoutePlanner`: selected-act requirement pre-scene + open frame policy/stuck need in-scene; validate destination against both caps; once only; no route for public gaze/display/flirt/proposition/pursue. Retire D-189's `Unmet` branch / `RoutingCandidateOrNull` / `IsRoutingBeat` after the planner is proven; S2 and D-284 use the same planner. The old "S2 stuck branch alone covers the pre-scene" claim is withdrawn. | `[code: DramaStepOrchestrator.cs:6641-6663; StoryletSelector.ApplyPrivateRouteReservation]`; `[journal: 597d281e step 3]` | Orchestration |
| C7 | Contract/verifier: no removal/nudity beyond the live cap; low-act-while-naked has no clothing step. | `[code: ActStaging/GarmentClauses]`; `[operator report]` | Orchestration / verifier |
| C8 | **Corrected by §0A.3 D10.** Location `UndressLimit` is the base; the live Environment/time/occupancy/nearby/traffic/`WalkIn`/cover reading is the current cap. `LocationDefinition.Facilities` already carries `lock`: read `Facilities.Contains("lock")` with `WalkIn`; do not add a duplicate field. | `[code: ScenarioSetup.cs; FrameBands.KnownFacilities; SceneBriefBuilder.cs]`; `[operator report]` | Content / design |
| C9 | Targeted tests and a later freshness/night acceptance; no S5 / no D-379 acceptance claim. The named red surface to re-baseline is listed in §0.2 item 3 (`AgentPolicyTests`, `AgentDirectorTests`, `EncounterPhaseTests`, `ExposureStateTests`, `DirectorPanelView` labels, the display/pack classes); pre-existing reds reported separately. | `[code/journal]` | Verification |
| C10 | **Corrected by §0A D12.** The actor-risk willingness cap: a pure Domain policy reading her state/dispositions, her BELIEVED husband presence (`BelievedPresenceBuilder`) + the husband she knows (perceptiveness/attentiveness), the other man's dispositions, the arrangement she knows, and the live risk reading. His private stance/knowledge facts are NOT her inputs. Composed into `ApplyExposureRequirement` as the second cap; bounded state term; visible-bystander hard edge; no staging clamp. | `[operator: §1.1, §0A D12]`; `[code: ExposurePolicy.cs; BelievedPresenceBuilder/SightingWriter]`; D-283's bias precedent | Domain / director |
| C11 | One live risk reading shared: the place cap's live input set (visible occupancy, nearby people, traffic, `WalkIn`, clock) is computed once and read by `ExposurePolicy` and `SceneBriefBuilder` (the brief's exposure/interruption columns and the gate consume the same reading); composed with the facade cover check (D-242 slice 1) without merging responsibilities; no duplicated resolution logic across services. | `[code: ExposurePolicy.EffectiveCap; SceneBriefBuilder.cs:141/174; ApplyFacadeCover]` | Domain / scenario |
| C12 | Config + UI: the `exposureRisk` EngineSettings block (term weights, tier thresholds, the bounded state delta, the hard-edge flags), schema validation, editor surface; missing/invalid fails by name (`DRAMA-CFG-002`), never a default; no code-only defaults. **The editor is the EngineSettings `DramaKindDescriptors` section, not TendencyEditor.** | `[code: content/drama/EngineSettings/engine.md (the `commitments` precedent); DramaKindDescriptors.cs:528]`; the repo's no-fallback rule | Domain / content / UI |
| C13 | **Corrected by §0A D12.** The arrangement register: `SituationKnowledge.Open` (which reads `accepted` or `encouragement-known`) turns the HUSBAND term off only; `Secret`/`Mutual` do not switch it off in this slice. `husband-allows` is not a direct input unless the operator confirms it as an Open signal. The bystander term and the operator's modesty bound stay. | `[operator: §1.1, §0A D12]`; `[code: SituationKnowledge.cs; DECISIONS D-154/D-156]` | Domain / content |

## 6. Tests and acceptance to add after approval

### 6.1 Targeted unit tests

- Manager: `act.gaze` with the `alone`/concealed intent and a visible husband/guests -> no `unmet:["alone"]`, no slip
  route; the chosen public act stands. The manager only evaluates this condition on ladder-tagged candidates, so
  `display.*`/`om.flirt`/`om.proposition`/`om.pursue` need separate proofs that they are not routed as a consequence.
  `[proposal]`
- Display eligibility: all 16 optional-presence rows are eligible with the other man present and the husband absent;
  they remain eligible with him nearby; only the three knowledge rows require him; no unbound-role/check exception.
  Audit all 19 rows. `[proposal]`
- Display dynamics (the third-pass operator correction): the other man remains the target; husband nearby + missed is
  not `watched`; nearby + perceived resolves the perception; `pretends` writes `hides-knows`; voyeur/comperson-shaped
  state writes the configured thrill; high acceptance/low jealousy may resolve "knows and does not care" without a
  confrontation; the wife's risked thrill reads her BELIEVED proximity, never the concealed truth; a husband-directed
  performance is only an explicit authored case. **No display test resolves through `ExposurePolicy`,
  `ExposureRoutePlanner`, `exposureTier`, `publicContact`, or `exposureRisk`.** `[proposal]`
- Low acts: gaze/kiss/touch/grope while already naked in an allowed place -> no exposure failure, no clothing step, no
  false `alone` route. `[proposal]`
- Exposure: the same living room at 8 PM with visible people vs 3 AM empty/locked; unlocked/walk-in/people nearby;
  visible vs concealed watcher (per open decision); `act.undress`/bare-skin/breast full/partial caps; no default for
  missing location/lock/entry data. `[proposal]`
- Route: no route for public approach; a selected exposure act whose live cap fails is ineligible or routes once
  through the existing frame route; route never replays; no route from intensity or manager `alone`. `[proposal]`
- Contract/prose: a public/low act does not remove clothes beyond the cap; the writer never receives a remove/full
  contract in an unsafe scenario; state-aware garment clauses drop already-removed steps. `[proposal]`
- Regression: D-379 S3/S4 2a/2d cap tests remain; D-382 wardrobe; D-012 display entry; D-182 alignment; D-194/D-211
  open items are not silently reverted. `[proposal]`
- Actor leg (C10/C12, the operator's 2026-12-15 addition): the same act/place matrix with (a) a cautious wife (high
  boundaryFirmness/conscience, low exhibitionism/riskTolerance) -> only the shallow tiers eligible at a risky place;
  (b) the willing wife -> deeper tiers where the place and her belief allow; (c) the caught-up state (arousal/thrill
  high) raising the tier by at most the configured delta and never past the hard edges - "horny" cannot stage full
  undress with people nearby; (d) the husband believed near/watchful -> the deep tiers refused with the husband term
  named; (e) the husband believed far/oblivious -> eligible; (f) the concealed watcher / his secret stance -> her risk
  unchanged (they are not inputs to her belief; D-317's visible-occupancy rule stays); (g) the bystander term -
  visible guests / nearby / `WalkIn` / high traffic -> `bare`/`undressed` refused for every profile; the 3 AM empty
  scenario lifts the place cap while her willingness still gates the depth. `[proposal]`
- Arrangement (C13): knowledge `open` / `accepted` -> the husband term off, the bystander term on; the sanctioned
  pair still refused full undress with guests around. `[proposal]`
- Config (C12): a missing/invalid weight, threshold, or a required dimension absent from the acting agent fails by
  name (`DRAMA-CFG-002`); no default substitutes; the block is editable in the EngineSettings UI. `[proposal]`
- D-187 preservation: the low-band acts stay legal with company after `NoUndressBand` retires (the act-metadata
  `none` case). `[proposal]`
- Display mechanics (C4 corrected): the husband absent -> no husband render and no `lands`/`falls-flat` resolution;
  nearby -> the display-witness seam appends his position only after the perception is resolved; the three
  knowledge rows still require him; the other sixteen work alone; no `WatcherPov` use and no unbound-role/check
  failure. All 19 rows audited against §0A.3 D2-D6. `[proposal]`
- Route (C6 corrected): public gaze/display/flirt/proposition/pursue never route; a first exposure-blocked act routes
  through the shared planner when an eligible producer/destination exists even before a frame; the open frame's
  policy/stuck route and D-284 use the same planner; no manager `Unmet` substitution after the planner lands; missing
  route = named ineligibility, not unsafe prose. `[proposal]`
- D-294 watch: with `alone` retired the serving act keeps the urgency floor; the acceptance night confirms the om's
  pursuit still takes beats when no act is proposed/eligible (the round machinery), and the gaze does not loop
  alone. `[proposal]`

### 6.2 Night acceptance (after approval and a later republish/reseed)

The D-379 acceptance is still owed separately; this draft does not close it. A future non-harness night for this model
should show:

- display aimed at the other man alone (no husband); display with the husband nearby where he misses it; display
  where he sees it and pretends, thrills, or does not care according to his state; display where she does not know he
  knows; no `presence:husband` rejection on the sixteen optional rows and no omniscient knowledge leak.
- `act.gaze`/`kiss`/`touch`/`grope` while naked in a permitted private place; no clothing step; no false `alone`.
- `act.undress`/exposed acts blocked in an 8 PM full living room; allowed in a 3 AM empty/private/locked scenario if the
  location base permits; raised-cap tests for unlocked/walk-in/people nearby.
- no route from public approach; no "Slip Away" pre-empting the display/flirt/proposition; if a route happens, it is for
  an exposure/access need and is once.
- no prose removing clothes in a scenario the live cap refuses.

## 7. Open decisions for review

| # | Decision | Proposed direction | Why it needs the operator |
|---|---|---|---|
| OD1 | Is the location `UndressLimit` the physical base or the current scenario cap? | SUGGESTED (0A D10): base allowance + the live environment/time/occupancy/nearby/traffic/`WalkIn`/cover reading; the actor legs decide what she will risk. `lock` already exists in `Facilities` and is read with `WalkIn`; no new lock field. | the 8 PM/3 AM example cannot be solved by a static location value alone; the live inputs and the lock composition need one owner |
| OD2 | Act exposure metadata and levels | SUGGESTED (0A D9): `exposureTier` = `none/cloth/freed/bare/undressed`; `publicContact` = `open/covered/private`; the same metadata drives gate + `ActStaging` + `GarmentClauses` + contract; no intensity/ladder/code inference; variants inherit/declare. | the data shape and migration scope must be fixed before implementation |
| OD3 | Display audience/proximity/perception/response | SUGGESTED (0A D1-D7): the target is the other man; 16 rows allow absence, 3 knowledge rows require him; nearby presence, perception, knowledge and response are separate; his response is state-driven; her thrill uses only her believed proximity. | this is the central product correction and must be ruled explicitly |
| OD4 | Display privacy/concealment clause | SUGGESTED: review `privacy >= 20 or concealment >= 20`; remove it as a base-family eligibility gate where it blocks the legal public/under-his-nose display; keep it only where a specific display's own deniability requires it. Risk remains the exposure model's concern, not a private-only rule. | a display for the other man can be deliberately public/risky; impossible-private gating contradicts the premise |
| OD5 | Entry-risk inputs | `WalkIn`, lock/private access, traffic, time/people, nearby; same reading as interruption | "likely someone may come in" needs one owner and no default |
| OD6 | Is the public approach an enforced phase before a private route? | do not add a post-pick veto; review D-012/D-182/D-211; the display is the entry, the manager's pick is law | the current pick/route order and the operator's expected flash->flirt->facade arc |
| OD7 | Does an exposure failure route or make the act ineligible? | SUGGESTED (0A D15): a real selected exposure/contact need routes through the shared planner when an eligible route exists, including pre-scene; otherwise the act is ineligible and the manager picks a legal one. Public approach never routes. | "gates are routes" vs "undress prevented"; both must hold without a public slip or an unsafe page |
| OD8 | Management of `secrecy: concealed`/conditions | SUGGESTED (0A D8/D16): keep the goal; remove `alone`; remove privacy/cast ownership only after `publicContact` + actor leg preserve D-187/D-242; no universal route | the manager's pick law and the public approach need the defect removed without a public-company regression |
| OD9 | Concealed watcher in exposure occupancy | RESOLVED IN PROPOSAL (pending confirm): her risk reads her BELIEF (`BelievedPresenceBuilder` never sights a concealed target), so an actual concealed watcher does not raise her risk; D-317's visible-occupancy rule stays; the discovery/vantage machinery carries the catch consequence | the operator's "husband oblivious vs watchful" input is satisfied by belief, not secret facts |
| OD10 | Display/flirt/facade count | D-211 open; review D-012/D-182 after Slice 1; no forced sequence | expected multiple displays/flirts vs the once/encounter entry |
| OD11 | Route producer/ownership | SUPERSEDED by 0A D15-D16: one shared `ExposureRoutePlanner` for the selected act and the open frame/stuck case; manager-unmet routing retires after it is proven; D-189 cannot simply be deleted because S2 requires a frame; no second router | both the first exposure act and the open encounter must have a legal route |
| OD12 | Content/pack/rollout | CORRECTED: display rows are generated by `DisplayStoryletConverter`, so converter + content in one approved pass, then pack-manifest + seed. Act exposure metadata is schema + converter + content. EngineSettings editor is `DramaKindDescriptors`. No publish/restart/reseed/harness in review; implementation owns its bump and night. | the operator controls implementation and acceptance |
| OD13 | The willingness formula's exact inputs, weights and bounds (the `exposureRisk` block's shape), and the rule for a dimension an agent does not carry | SUGGESTED (0A D11-D14 + 0A.9): persisted config, named failure, no defaults; required dimensions per acting role; missing values fail rather than zero. Use the proposed tier/ceiling shape as the starting tune. | the operator's risk calculus must be tuned, not guessed |
| OD14 | Does the actor leg govern only exposure depth, or also the visibility of contact acts? | SUGGESTED: both, but as separate metadata. `exposureTier` = clothing; `publicContact` (`open/covered/private`) = visibility of contact. Contact-in-company is preserved via D-187/D-242; no narrative-intensity proxy. | the two rules keep low acts legal while preventing plain-sight exposure |
| OD15 | Do the display rows ever read the encounter willingness cap? | NO. Display is a separate feature: it has its own audience/safety/reveal policy (D7), and never reads `ExposurePolicy`, `exposureRisk`, `exposureTier`, `publicContact`, or `ExposureRoutePlanner`. A display happens before/outside an encounter and is the wife flashing the other man; its explicit nudity still needs its own display safety rule refusing uninvolved viewers. | keeps the two features distinct; the display thrill must not become a plain-sight nudity exception or an encounter-exposure consumer |

## 8. Explicitly not proposed / not done

- Not removing `IntensityBand` from narrative use; only from exposure/privacy/alone decisions. `[proposal]`
- Not using `NoUndressBand` or the ladder/family code to gate nakedness. `[proposal]`
- Not making kissing/gaze/touch/grope require clothing, and not adding an exposure gate to them. `[proposal]`
- Not making the display depend on the husband; not making it private or forbidden when alone with the other man.
  `[proposal]`
- Not adding a lower-layer veto over the manager's pick; not routing the public approach because the encounter intent
  says "concealed." `[proposal]`
- Not making the actor-risk leg a pick-veto: it is the exposure gate's second cap (a condition to route around, the
  shallower tier is the shallower act), never a layer that refuses a chosen beat the place and her willingness can
  host. `[proposal]`
- Not hard-coding the willingness weights, thresholds or state deltas in code: they are the `exposureRisk`
  EngineSettings block, UI-backed, fail-fast on missing/invalid values. `[proposal]`
- Not using a bare `slipped-away` as the exposure window; not restoring `private-if-needed` to acts. `[proposal]`
- Not editing migration converters; not hand-editing `pack.json`; not republishing, restarting, reseeding, or running
  the harness in this draft. `[proposal]`
- Not marking D-379 accepted, not closing S5, and not treating this draft's existence as proof. D-379 remains a failed
  acceptance (session `1e56d413`, head 15, step 16 failed); a fresh non-harness night is still owed. `[journal/operator:
  D-379C]`

## 9. Session and source index

- **New session:** `597d281e-74bb-4b67-9823-4cb8c824d208` (created 18:45, pack `drama-core@1.9.132`; app started
  18:44:49). `[journal]`
- **Failed D-379 acceptance:** `1e56d413-5ff9-46ff-9032-90eddc425299` (step 3 same route; steps 14-16 living-room
  exposure and failed verification). `[journal]`
- **Historical D-379A evidence:** `b1ed44a5-6651-4c90-b454-fc3cee359620` (steps 8-14: garden, `undressLimit:full`,
  budget 8, `act.undress`, failed bare-skin). `[journal]`
- **Display husband-gate examples:** `597d281e` steps 4/11; `1e56d413` steps 4/10; `1d8b0748` step 4; `3ff90c7b` step
  6; `4f7e9d76` steps 7/15/16. `[journal]`
- **Code reads:** `EncounterManager.cs`; `DramaStepOrchestrator.cs`; `ExposurePolicy.cs`; `SceneBriefBuilder.cs`;
  `ScenarioSetup.cs` (`LocationDefinition`); `content/drama/Storylet/display*.md`; `act.gaze.md`; `act.kiss.md`;
  `act.touch.clothed.md`; `act.undress.md`; `om.flirt.md`. `[code]`
- **Operator/decision context:** `DECISIONS.md` D-012 (display entry), D-182 (display alignment), D-211
  (display/flirt/facade counts), D-294 (serving act outranks pursuit), D-310/D-311 (display husband side), D-379C
  (correction), D-382 (wardrobe baseline). D-167 (the place-undress gate, inside the facial-model item's
  continuation), D-176 (the band-blind privacy veto) and D-177 (the candidate pre-filter) live in
  `DRAMA-BACKLOG.md`, not `DECISIONS.md` (corrected this pass). `[operator]`
- **Related backlog item:** D-194 (display entry/stand-down/pursuit; referenced by this draft, not changed).
- **Draft prepared from the operator's 2026-12-15 review.** No changes to code/content/pack/tests/DB; this file is the
  review artifact.
- **Second pass 2026-12-15:** every code claim re-verified (§0.1); the corrections applied to C4/C6/C9/OD1/OD9/OD11/OD12
  (§0.2, §5, §7); the operator's actor-risk addition recorded verbatim (§1.1) and modelled (§4.3b, C10-C13, OD13-OD15,
  §6.1). Evidence read this pass: `EncounterManager.cs`, `EncounterIntentBuilder.cs`, `AgentDirector.cs`, `ExposurePolicy.cs`,
  `ActStaging.cs`, `SceneBriefBuilder.cs`, `DramaStepOrchestrator.cs` (the D-189 route + `RoutingCandidateOrNull`),
  `StoryletSelector.ApplyPrivateRouteReservation`, `ScenarioSetup.LocationDefinition`, `WatcherPov.cs`, all 19
  `content/drama/Storylet/display*.md`, `act.gaze.md`, `content/drama/EngineSettings/engine.md`, `DECISIONS.md`
  (D-012/D-211/D-294/D-310/D-311/D-379C/D-382), `DRAMA-BACKLOG.md` (D-167/D-176/D-177), the `PrivateRouteTests` /
  `EncounterFrameTests` payloads.

---

## 10. Implementation order (superseded by section 0A.6)

The binding order is section 0A.6: **Slice 1** (remove universal `alone`; the corrected display model; the display
witness/response seam; the Director panel pick/played distinction) is approved and night-proven before **Slice 2**
(one act exposure/contact metadata source; the live ExposureContext; the actor-risk leg; the shared
`ExposureRoutePlanner`; the EngineSettings/editor config; then retirement of the manager's intensity/privacy/cast
ownership). Do not use the older "D-189 dead code" or "D-316 append pattern" wording here.

The repo's slice discipline applies: each slice is source + targeted tests + one pack bump where content changes, and
the acceptance is a fresh non-harness night (the harness is opt-in; the operator's own app session is the
acceptance). The owed D-379 republish/reseed + ONE fresh non-harness night is still outstanding; this plan's
implementation is sequenced AFTER it so the two correction sets never share a build. Nothing starts until the
operator rules R1-R6 in section 0A.8, including R4's risk weights and bounds.
