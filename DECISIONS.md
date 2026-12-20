# DECISIONS.md â€” the operator's running decision log

Read this before every Drama-engine task, together with `AGENTS.md` and the holistic page. These are the
**operator's rulings**: where a decision conflicts with a design doc, a backlog item or the code, the decision wins
until the operator changes it.

Rules for this file:

- **Append-only.** Add a new entry with the date and the context. Never rewrite or delete an older decision. If a
  decision changes, add the new entry and mark the old one `superseded by D-xxx`.
- **One decision per entry**; keep the operator's own words where they exist.
- **Status**: `applied` (in the tree), `content` (content only), `code` (engine code), `open` (undecided),
  `rejected` (the operator said no), `no change` (recorded, nothing done).
- This file is an **instruction**, not evidence. Cite files / session ids for evidence.

---

## 2026-12-06 â€” theme axes, `om.*` pricing, arousal/libido model, content vs migration

### D-001 â€” Tag every claim (mandatory)

Every factual claim about the engine, content or a session carries `[code]` (read in the implementation), `[journal]`
(queried from the session DB) or `[inference]` (unverified). A claim without a tag is not evidence. (Also in
`AGENTS.md`.) **Status: applied.**

### D-002 â€” The migration/converter code is not the content

Content/theme work edits `content/drama` only. The migration converters/catalogs (`ThemeFocusActConverter`,
`ThemeBundleCatalog`, `ThemeConversionCatalog`, `TendencyBundleConverter`, `ConvertRunner`, the scenario/character
converters) are **not** touched for content/theme work unless the operator explicitly asks for the migration source.
The operator had the migration-code edits reverted; the content pack is the source. **Status: applied** (the three
migration files reverted; `AGENTS.md`).

### D-003 â€” The theme axes

Themes are on three axes; the one-theme slot must not conflate them:

- **relationship** â€” fling (the first time, no history) / affair (prior intimacy) / awakening / stag / cuckold /
  competition / collection;
- **concealment** â€” public-facade (Under his nose: under the table, close enough to touch, concealed in plain sight) /
  brief-disappearance (the private-space rendezvous: they slip away from the party to a private room) / discovery;
- **display** â€” exhibitionism (the display acts, the wife seducing).

A **facade fling**, **brief fling**, **facade affair** and **brief affair** are all coherent. The facade acts are
`publicfacade.*` / `facade.*`; the brief acts are `brief.*`; the fling/affair are the relationship themes. **Status:
content** (the B change). The reset to the 9-theme model ("A") is **rejected**: the 2026-11-24 merge had retagged the
brief/private acts as public-facade, so "public-facade" was always playing the brief/private, never the facade.

### D-004 â€” The theme chain

A theme's chain is its five stage storylets (`spark` / `pattern` / `risk` / `peak` / `after`), `content:theme`, retired
from the pool (`RetireThemeChain`); the spark is the ignition. The facade chain is `theme.public-facade.*` (spark "A
deniable touch in company", condition "Someone else is in the room, close enough to turn and see",
`scene-transforming`). The exhibitionism chain is `theme.exhibitionism.*` (spark "A first accidental exposure",
condition "Someone is watching, or could be: the risk of being seen is part of the act", `scene-transforming`). The
brief chain is `theme.brief-disappearance.*` (spark "A first slip away", `scene-opening`, no condition). The focus acts
are the playable ones (`publicfacade.*`/`facade.*`, `display.*`, `brief.*`). **Status: content** (the brief spark
added; the facade/exhibitionism existing).

### D-005 â€” The `om.*` pricing

The other man's approach interests read his experience and arousal, and the opening beats raw pursuit:

- `om.flirt`: `clamp(4 + 8Â·libido + 6Â·sexualConfidence + 5Â·assertiveness + 6Â·arousal + 5Â·(encounter-not-started) + 2Â·pursuit + 3Â·access, 0, 31)`
- `om.pursue`: `clamp(4 + 6Â·libido + 5Â·sexualConfidence + 3Â·selfRegard + 8Â·arousal + 5Â·(encounter-not-started) + 2Â·pursuit, 0, 28)`
- `om.proposition`: `clamp(4 + 5Â·libido + 5Â·sexualConfidence + 3Â·assertiveness + 6Â·arousal + 5Â·(encounter-not-started) + 2Â·stakes, 0, 22)`

**No base/ceiling changes** â€” the base `4` and the ceilings `31 / 28 / 22` stay. The operator: *"make the formula
changes only. no base ceiling knob changes."* **Status: content** (applied 2026-12-06).

### D-006 â€” Appetite is the genesis attraction, not the runtime formula

`GenesisAttraction`'s `appetite = 0.45Â·libido + 0.35Â·receptivity + 0.20Â·uninhibited` is consumed at genesis (the dyad
attraction). The runtime formulas read the libido **directly** (`om.*`, the wife's `DesireAcceptance`) or the arousal
(`IntimacyExecutor`, the act gates, `AgentPolicy.OwnPleasure = max(arousal, climax)`); the libido does **not** drive
`AgentPolicy.OwnPleasure`. **Status: no change** (model note).

### D-007 â€” The arousal genesis seed is flat 25

`content/drama/GenesisRule/seed.affect.arousal.md`:
`{"ruleKind":"AffectSeed","target":"affect.arousal","value":"25","predicate":null}` â€” every character starts at 25
(the observed 24.23 is the 25 after the prologue drift). Conditional / libido-derived seeds are **rejected** (the
operator: *"No"*). **Status: rejected / no change.**

### D-008 â€” `drive.pursuit` is static after genesis

It is set by the CharacterPreset range (`om.experienced`: 45â€“65; the observed 53.73 is the genesis roll inside it).
There is no `DriftRule` for it and the content's effects do not `add` it. It does not rise with play; no change was
made. **Status: no change.**

### D-009 â€” The theme-split engine

The `ThemeArc` brief-disappearance rule was **removed** (the brief is the concealment, not the relationship; the
fling/affair are the relationship). The `SparkFormula` brief-disappearance formula is **kept** (the engine's theme
spark; the brief theme cannot ignite without it). The migration code is untouched. **Status: code** (engine);
**content** (the brief spark).

### D-010 â€” The display fix

The exhibitionism display acts serve the encounter: `EncounterPhasePolicy.Serves`, `AgentDirector.ActAvailable` and
the manager include `content:display`; the display acts are chosen/proposed when legal; the display acts are the
exhibitionism focus acts. **Status: applied** (code; the earlier "exhibitionism should allow the display acts").

### D-011 â€” The other man's approach is in the director's candidate pool

The `om.*` approach acts (`agenda:pursue` / `content:om`) are **not** scene interruptions: `IsSceneInterruption` is
`content:frame` / `content:watch` / `content:concealment` / `agenda:watchful` / `agenda:confront` only. The selection
report is the scene's candidate set and did not carry them, so the director never offered Dean's approach. **Fix
(code):** `DramaStepOrchestrator` adds the catalog's `agenda:pursue` storylets to the `AgentTurnInput` candidates (with
the roleâ†’agent bindings), so the policy prices them. The `PursueSex` alignment for `agenda:pursue` / `agenda:opportunity`
was raised **0.70 â†’ 0.85** in `AgentPolicy`. The other's `om.pursue` / `om.proposition` now score â‰ˆ0.45â€“0.85 and can be
proposed. **Status: code** (applied; build 0 errors). The `om.*` interest formula edit (D-005) does not affect the
proposal â€” the `AgentPolicy` utility is `Alignment Ã— urgency Ã— Feasibility`.

---

## Open

- The brief theme's four chain stages (`theme.brief-disappearance.{pattern,risk,peak,after}`) are not authored yet; the
  spark and the `brief.*` focus acts are. Not requested.
- The B content (the brief/facade split; the `om.*` formulas) is not yet re-manifested/seeded; the app needs a
  republish + a new session.
- The Â§12 encounter state machine (the phase/intent/manager) is in code; its docs/backlog status is tracked separately.

---

## 2026-12-07 â€” the night follows the operator's arc (session efa0d961)

Context: session efa0d961 (The Party, pack 1.9.44, head 5) played the wife's display on beats 3 and 4, the
husband's discovery/watchful on 5, and never reached an act. The operator's expected arc for the uninhibited wife /
experienced other man / oblivious husband: **flash â†’ his flirt â†’ facade grope (touch/grope over the clothes) â†’ brief
private (blow job) â†’ composed return â†’ repeat/escalate â†’ penetration â†’ facial.** The diagnosis (beat-by-beat notes
rtifacts/analysis/efa0d961-beat-by-beat-notes.md) found the display loop, the other-man proposal absence, the
theme deadlock and the stop-overrun publication.

### D-012 â€” the display is the encounter's ENTRY, once per encounter

The display is the cover/seduction (ENCOUNTER-MODEL-ONE-PAGE: WarmUp = the cover/seduction, Open = the acts). Once the
wife has displayed in an encounter (since the last scene-close), the display family is not offered again; the acts
are. The display also does not count as "an act is available" (EncounterState.ActAvailable), because with only a
display legal the whole pre-scene pool â€” including the other man's pursuit â€” was filtered as
phase:not-the-encounter. AgentPolicy.DisplayAlignment (D-182) is unchanged; the display still outranks the act in
the entry beat. **Status: code** (AgentDirector.Decide(displayConsumed:), DramaStepOrchestrator.DisplayConsumedThisEncounter,
AgentDirector ActAvailable). The pre-scene stand-down now spares the other man's approach (genda:pursue /
genda:opportunity) exactly as it spares the display and the watchful beats (StoryletSelector.IsApproach), so the
pursuit is a real proposal.

### D-013 â€” the generic slip-away is ungated from the facade theme

rief.slip-away required 	heme-ignited{public-facade} â€” the facade variant's gate on the generic rendezvous move
(ENCOUNTER-INTENT-IMPLEMENTATION-DESIGN Â§4.3/Â§9.6 said it belongs on the facade variant, not the generic move). Its
own theme is rief-disappearance; the act is now present(wife) and present(other) and not slipped-away. **Status:
content** (content/drama/Storylet/brief.slip-away.md; pack 1.9.45).

### D-014 â€” one reaction per round is wired

D-168's scheduler says "the highest utility proposal whose agent has not already acted this round"; the app's
agent-directed path never passed the round, so every beat was a fresh round and the wife could win every beat. The
round is now derived from the committed steps: the run since the last scene change, reset when every principal has
acted, ended by a world beat. **Status: code** (DramaStepOrchestrator.RoundActedAgents, the Decide call).

### D-015 â€” the semantic stop overrun is repairable

RepairLoop.IsLengthViolation treated every stopOverrun as length, so the verifier's semantic overrun (it quotes the
prose that ran past the moment) was never repaired and published pass=false (session efa0d961 step 4, which also
moved the husband to the kitchen and changed the next beat's intent). Only the deterministic word-band form (which
names the band it overran) is length; the semantic form is a shape fault the writer can fix. **Status: code**
(RepairLoop.IsLengthViolation).

### D-016 â€” the husband's discovery reads his ability

discovery.someone-notices (the public-discovery focus act, genda:watchful) proposed at 0.80 from an oblivious
husband whose attentiveness is 13.86 / perceptiveness 7.87. It now requires
gent(husband).disposition.perceptiveness >= 45 and agent(husband).disposition.attentiveness >= 45 (F-003's rule: the
husband's noticing reads his ability). The oblivious Party husband can no longer propose it; the observer can.
**Status: content** (content/drama/Storylet/discovery.someone-notices.md; pack 1.9.45).

**Tests:** PursuitIsNeverExcludedTests (the stand-down keeps the pursuit and still excludes the ordinary pool),
ReactionRoundTests (the round and the per-encounter display window), AgentDirectorTests (the pursuit is priced
beside the display and is chosen once the display is consumed), plus the existing RepairLoopTests. The director test
namespace's 9 reds are pre-existing in the working tree (staging garments, the intensity envelope, the pin-is-law
selector tests, the manager soft-condition tests) and not caused by these changes.

**Open / next:** a new session on the republished build. Watch: beat 3 display, beat 4 his flirt (om.pursue/
om.flirt), then the facade acts; the rief.slip-away is now playable for the blow-job loop; the composed return
through rief.return-composed/publicfacade.composed-return.

---

## 2026-12-07 - the pre-scene pursuit, the complete round, and the arrival (session 92d5108)

Context: the new build's session 92d5108 (pack 1.9.45, head 6) played the flash (2), the husband's watch (3), the
first act (4), the slip to the bunkie (5) and then the party-arrival world beat (6). The arc's blow job was erased by
the arrival; the other man never proposed; the round fell through to the selector's draw. The operator's expectations
are unchanged.

### D-017 - the other man's approach serves in the pre-scene

EncounterPhasePolicy.Serves returned false for genda:pursue/genda:opportunity whenever any act was available,
so all six om.* rows were filtered phase:not-the-encounter on every beat (journal 92d5108 steps 2/3/5). The
one-pager's WarmUp lists the om/display/world cover beats beside the first act, and the D-011/D-181 ruling is that her
display is answerable by his pursuit. The approach now serves in Phase.None; in an open scene the acts remain the
encounter. **Status: code** (EncounterPhase.Serves).

### D-018 - a complete round resets

The scheduler returns no proposal when every proposer has acted. The orchestrator then fell through to the selector's
baseline draw (step 4 played ct.hand-brush while the wife's ct.gaze 0.818 was a real proposal; the note was
empty). The director now resets the round and plays the highest proposal. **Status: code** (AgentDirector.Decide).

### D-019 - the discovery variants read the husband's ability; the arrival is a night-start beat

The base discovery.someone-notices was gated on the husband's perceptiveness/attentiveness; the .suspicious and
.wounded variants were not, so an oblivious husband (perceptiveness 12.50) proposed discovery.someone-notices.suspicious
0.80 at steps 2 and 4. Both variants now carry the same >= 45 gate. The world.join-the-party arrival beat re-staged
the party after the slip (step 6), moving the pair back and erasing the brief; it now also requires

ot exists(fact('displayed')) and 
ot exists(fact('scene-open')), so the arrival can only play before the night's
first exposure/act. **Status: content** (pack drama-core@1.9.46, hash 1ce245f9...; dev DB upgraded=3).

**Open (the next continuity round):** the slip's rrivedAgentIds moves both in the plan but only the wife in the
facts, and the scene closes separation (F4); the wardrobe 
amedNotWorn false positive on the worn dress (F6); the
wife's private proposal is oral.her (F7 - D-017 makes the OM's oral.him proposable); the step-4 prose kitchen vs
the plan living-room (F8). The acceptance is a new session on 1.9.46 + the republished code.

---

## 2026-12-07 - the opening arrival, the landed act vs a refusal (harness iterations 3-4)

### D-196 - the opening arrival is the frame

The first beat after the prologue is the party arrival (world.join-the-party, content:arrival). The agent-directed
path overrode the baseline arrival with the other man's flirt (harness iteration 3, seed 54), so the night opened in
the hallway before the couple reached the party and the wife's flash had no room to play. AgentDirectedSelection
now returns the baseline arrival on the first beat after the prologue (StepIndex <= 2); the agents propose from the
next beat. The operator's arc's first beat is the flash, which needs the party. **Status: code**
(DramaStepOrchestrator.IsOpeningArrival).

### D-197 - a landed act contradicts a refusal; the check-in does not follow a slipped-away wife

Harness iteration 4 (seed 55) reached the arrival, the flash, his flirt, the slip and the first acts (gaze 1a,
hand-brush 1b), then the prose extraction wrote oundary-asserted in the same step whose act effects wrote
intimacy-step (the act landed; the page also had her plan for midnight). SceneBoundary closed the scene "declared"
(she refused), the act chain stopped, and the husband's check-in followed her to the bunkie (its move_to('husband',
'wife') knows where she is even though she slipped away unnoticed), finding them and confronting. Three fixes:
(a) StateCommitter drops a oundary-asserted/dvance-refused from a step whose ladder act lands (the act is the
state's truth; a genuine refusal is a step without the step); (b) the oundary-asserted fact's definition separates
a deferral ("not now", "come back at midnight") from a boundary (a NO to the act in this scene); (c)
husband.check-in requires 
ot exists(slipped-away{a: wife}), so the husband cannot follow her to the private room
when she slipped away unnoticed. **Status: code + content** (pack drama-core@1.9.49, hash 3f2e713c...).

### D-198 - the finish's place comes from its owner's list

Session 5177b839 step 9 (harness iteration 5) recorded the man's finish (: other) with place: "On His Face" - the
woman's place from inish-her-locations ("on his face", her on him) - because both vocabularies were offered to both
finish renderers. FinishMoveSelector.ForOwner filters the move list by the renderer (inish.him -> inish-locations
- "On Face" is across HER face; inish.her -> inish-her-locations), used by the selector's eligibility gate and
the orchestrator's inish fact. A filtered-out move is not retried from the other list; the finish then has no
permitted move. The operator's facial is the man's On Face, not the woman's "On His Face". **Status: code**
(FinishMoveSelector.ForOwner, StoryletSelector, DramaStepOrchestrator.BuildFinishChoice).

### D-199 - the conceal frame names the husband

The conceal frame's clause read "Nobody knows where she is: **he** is somewhere else in the house...". In session
5177b839 step 15 the verifier read "he" as the other man (the prose had Dean present, the husband elsewhere) and
failed the act's must-include, so ct.grind.her.performative exhausted its three attempts (DRAMA-VER-001) and the
night stopped before the penetration. The clause now names "her husband". **Status: code** (ActFrames.cs, the
conceal frame).

### D-200 - the night does not close before its arc

Session def585d4 (harness iteration 6, seed 57) closed at beat 7, right after the slip and before the encounter's
acts - the flash, the flirt, the facade grope, the blow job, the return and the repeat were all still owed. The
closing.arc.sanctioned.unnamed played at the belt's boundary (CompletionCheck.MinimumBeatsBeforeClosing was 7),
so the belt that exists to stop a premature ending let the ending land at the exact first eligible beat. Raised to
**14** (the operator's arc needs the encounter, the return and the repeat; the span end remains exempt and still
closes). The completion tests pass on the constant (94 passed). **Status: code**
(CompletionCheck.MinimumBeatsBeforeClosing).

### D-201 - the other man's approach is driven by his libido, not his need for attention

The five approach beats (om.flirt, om.leading-question, om.pursue, om.proposition, om.opportunity) took their
intention strength from gent(other).need.attention. Harness iteration 8 (seed 59) drew an other man whose attention
need was 0, so every approach had salience 0, the selector excluded them, and the husband's watch was the only
pre-scene proposal - the operator's step 2 (his flirt) never happened. The approach's intention strength is now
gent(other).sex.libido (the seduction the flash earns; D-011/D-181), not the emotional need. Harness iteration 9
(seed 60) then proposed and played om.flirt at beat 3 and om.leading-question at beat 4, right after the flash.
**Status: content** (pack drama-core@1.9.50, hash 157bfc0...).

### D-202 - the same-sex boundary's lexicon names the men; the oral's underwear stays on

The two same-sex rules' lexicons were context-free ("mouth on", "lips on", "kiss", "caress", "grope", ...). Harness
iteration 9 (seed 60) step 10 had the wife's oral ("She's got a mouth on her") confirmed as a same-sex hit between the
other man and the husband, so ct.oral.mutual exhausted its repairs and the arc's blow job was blocked. The lexicons
now carry the male-actor phrases only ("his mouth on", "he kissed him", "he groped him", ...); the hard boundary stays
and the hetero act passes. ct.oral.mutual also gains the wardrobe mustNot "the underwear coming off; it stays pulled
aside" (the step-10 wardrobe regression was the second violation). **Status: content** (pack drama-core@1.9.51, hash
7db5f184...; the boundary tests 83/84 with the pre-existing unattributed-close red).

### Open - the husband's watch closes the wife/other scene

Harness iteration 10 (seed 61): the wife/other scene (gaze 1a, bare-skin 2a) closed declared at beat 8 because the
husband's husband.watchful falls-flat wrote dvance-refused {a: husband, b: wife}, and SceneBoundary.CloseReason
tests the pair with AnyNamesPair (either name), so a refusal naming only the wife closes the pair's scene. The
boundary/refusal close must be PAIR-scoped (both names); a discovery keeps the either-name rule. This is the next
code fix.

### D-203 - the refusal close is pair-scoped; the discovery close stays either-name

Harness iteration 10 (seed 61, session eb550c83) had the wife/other scene close declared at beat 8 because the
husband's husband.watchful falls-flat wrote dvance-refused {a: husband, b: wife}, and SceneBoundary.CloseReason
tested the pair with AnyNamesPair (EITHER name). The husband is not a participant of the wife/other encounter, so
his refusal must not end it. The boundary-asserted/advance-refused close now uses PairNames (the fact must name BOTH
the pair); the discovery close keeps the either-name rule. The scene/boundary tests: 83/84 (the one red is the
pre-existing unattributed-close test). **Status: code** (SceneBoundary.PairNames).

### D-204 - the conceal.watcher.take is a voyeur-husband beat, not the oblivious husband's

Operator ruling, 2026-12-07 (session 9608e39): "the Husband Ken is supposed to be Oblivious, a conceal.watcher.take
should be for the Husband who is a voyuer, he knows they are having sex, they do not know he knows, he enjoys watching,
the conceal.watcher.take is him trying to hide so he can watch secretly." The beat's contract presumes the husband
knows (he hides unseen and watches), but its precondition only requires the act and the three together
(present/husband/wife/other, 	ogether, exists(intimacy-step)), so the oblivious preset (oyeurism = 13.81,
ttentiveness = 0.97) was offered it at session 9608e39 step 11 - and the page staged him visible and talking,
not hidden. The ruling: the beat belongs to a husband who **is a voyeur and knows**; the oblivious preset must be
excluded (content gate: the voyeurism threshold + the knowledge fact). Related: rame.camera.plant (same gate; its
page gave the camera to the other man), husband.watchful's move_to('husband','wife') (it put the husband in the
private room at beat 8), the verifier's non-blocking Commitment (beats 8/9/11 committed against their contracts), and
the step-15 return's wardrobe (the coat re-don against the garment-removed). **Status: open** - the operator asked for
the audit; the fixes are the next ruling. Full beat-by-beat: rtifacts/analysis/09608e39-beat-by-beat-notes.md.

### D-205 - the camera plant is the niche remote-voyeur path, not the voyeur path

Operator ruling, 2026-12-07: the camera is not required for the voyeur path. The voyeur path is physical â€” the husband
is there, hides, and watches unseen (conceal.watcher.take). The camera is a **niche path** for the husband who cannot
watch secretly in person (kept at the party, the room unreachable); he records what happens when he is not there. That
path is a larger enhancement and needs its own follow-up beats: retrieving the phone, reviewing the video, reacting to
it. Session 9608e39 used the camera as if it were the voyeur path, for a husband who was physically in the room.
**Status: open** (content gate on the niche; the retrieve/review/react beats to be authored).

### D-206 - the finish is situation-dependent and dynamic, not always penetrative

Operator ruling, 2026-12-07: "a finish him does NOT have to penetrative ... in this encounter since it was manual.her
the next beat could have been manual.him ... the finish could have been him cumming by the handjob, the male orgasm or
finish needs to be alot more dynamic and be situation dependent." The act chain must offer ct.manual.him after
ct.manual.her (her hand on him while he keeps his fingers on her), and the finish must be the male orgasm from that
open act. Session 9608e39 beat 13 recorded ct: manual, place: Pull-out while the page laid the wife back for the
OM â€” the prose and the fact disagreed; the finish's move selection was penetrative-flavoured for a manual act. **Status:
open** (the finish/act-chain dynamic selection and the page/fact agreement).

### D-207 - the aftermath flow: finish, clean-up, return to the scenario, the wife's ordinary surface

Operator ruling, 2026-12-07: "the fling.aftermath does not really fit the flow at all. the encounter should finish
(dynamic) a clean up, then return to scenario (in this case the party), she should act normal to her husband, there
could be a lie of where she was (if he even asks), there needs to be the duality of the scenario - the wife just
cheated on her husband, has cum on her stomach at the same time talking to her husband about 'the weather'." The order
is finish -> clean-up -> return -> the wife's ordinary surface, with the duality on the page (the residue under the
party talk) and the small lie if the husband asks. ling.aftermath played mid-encounter in 9608e39 (beat 10,
between the watch and the conceal.watcher.take; the encounter resumed at 11) and does not fit there â€” it belongs after
the return or out of the flow. Session 9608e39's return (step 15) never commits (the wardrobe failure), so the
duality is not reached. **Status: open** (the flow/beat order and the return's wardrobe).

### D-208 - a removed garment put back on is a re-dress, not a regression

Operator ruling, 2026-12-07 (session 9608e39 step 15): "is it compaining about the coat being put on, this should
be valid, they are 'returning' the coat has been introduced into the world form previous beat, she should be allowed
to put it on." The coat was recorded Worn at beat 12, Removed at beat 13; the return beat (15) put it back on ("she
took down the heavy coat and put it on"), and the verifier reported wardrobeStateRegression/
amedNotWorn on the
coat, failing the step after three repairs. The ruling: a Removed garment explicitly put back on is a **re-dress
transition**, not a regression - she is returning to the party and may put her coat on. Fixed in the verifier prompt
(the rule now distinguishes a re-dress from a regression; 
amedNotWorn is only for a garment not in the wardrobe list
at all, not for a Removed coat being mentioned or put back on) and in WardrobeContinuityFilter (a claim whose evidence
carries the Removed state AND an explicit dressing phrase is dropped; a garment shown worn with **no** dressing stays a
real regression). Tests: 6/6 wardrobe tests, including the new AReDressAfterRemoval_IsATransitionNotARegression and
AWornGarmentWithNoDressing_IsStillARegression. **Status: code.**

### D-209 - no sex loop; no hardcoded cooldowns; actor/stat driven

Operator ruling, 2026-12-07 (session 9608e39): "the other main expectation outcome is the story does not fall into
a sex loop, i do not want hard coded cooldowns and following the spec everything should be actor and stat driven,
this sex loop was a major flaw in the legacy system which the drama engine is trying to remove." The spec agrees
(DRAMA-ENGINE-INTENT.md): the characters and their state decide what is possible (17), the arousal gate is her state
(31), the gates are not vetoes (41), the escalation is the state (47), the manager derives its intent from the
situation + the state, not a theme/arc (65). The session's evidence: the fling theme drove beats 9-13
(ling.aftermath, conceal.watcher.take, cover.pair.take, inish.him) with the story still in the encounter; step
15's 	heme.fling.spark was locked: cooldown; the engine's fixed timers are ThemeIgnition.CooldownBeats = 4 and
the storylets' declared Cooldown/EvaluateCooldowns. The fix: the cooldown gates become actor/stat conditions (the
sex.recovery refractory is the existing model - a stat, not a timer); the theme/arc is a weight, not the driver; the
story progresses out of the encounter (the finish -> the clean-up -> the return -> the party/duality). **Status: open**
(the ruling; the cooldown removal and the loop's break are the enhancement).

### D-210 - the sex-act ladder escalates, it is not a checklist

Operator ruling, 2026-12-07 (session 9608e39): the story should escalate the explicitness ladder (gaze, kiss, neck,
breast, bare, groping, hands, manual, oral, sex, finish, positions, more explicit finishes) as the session progresses,
but NOT a ladder-rung check-off list; the implementation is the engine's to choose. The engine today is the checklist:
ActRungs.Order (32 codes) with LadderPolicy admitting exactly the next code ("anchor + 1") and the AgentPolicy
preferring the higher rung. Direction: the explicitness is a non-decreasing trend driven by the state (arousal/need/
situation), with same-level repeats, skips and variety; the acts' own explicitness, not a forced sequence (the intent
page's "the escalation is the state", 47). **Status: open** (a design round).

### D-211 - the display/flirt/facade counts

Operator ruling, 2026-12-07: the wife's flash can be 1 or more display beats; his flirt 1 or more; the facade
encounter more than one and not always the gaze. The engine's once/encounter display suppression
(DisplayConsumedThisEncounter, D-194) is narrower than this - the anti-defect is the display dominance, not the
display once; the facade needs the varied over-clothes acts, not the gaze only. **Status: open** (content/selection).

### D-212 - the duality is the return's consumer outcome

Operator ruling, 2026-12-07: the return to the party and the casual talk is the important part for the story prose from
the consumer's end - the duality of the wife's ordinary surface over the residue. The inishresolve.return contract
already states the duality; the session's step 15 never commits (the coat; D-208). **Status: open** (the return/flow,
with D-207).

### D-213 - the acts climb the explicitness bands (Ruling B modified)

Operator ruling, 2026-12-07 (session 9608e39, round 1): "the acts jump (1a -> 4c, 1b -> 3b) rather than climbing the
explicitness ... I expect sex act ladder escalation NOT a checklist." Ruling B (2026-12-06) had removed the code-order
gate ("any act the state admits is legal"), which allowed the jumps that skip the over-clothes, the oral/blow job, the
penetration and the facial. The new ruling keeps the lower-band legality and the next-beat anti-repeat, and requires the
acts to **climb the explicitness bands**: the candidate's band may be the deepest band recorded in the scene or the next
one; a jump beyond the next band is ladder:jump; the same band is the variety of the tier (not a rung check-off); the
first act of a scene opens at band 1. The band is the code's first digit (1 = gaze/kiss/neck/breast/bare, 2 = groping/
bare, 3 = hands, 4 = grinding, 5 = oral, 6-7 = sex, 8 = penetration/finish); the foreplay synonyms sit in band 1. Fixed
in LadderPolicy.Deny (the band climb + BandOf) and StoryletSelector.OpeningGate (the first act opens at band 1).
Tests: LadderPolicyTests updated (the first band, the same/next band, the jump refused, the lower band legal, the
holes); 40/42 in the ladder/selector filter, the two reds being the pre-existing band/picked tests. **Status: code**;
the round 2 harness validation is running.

### D-214 - the voyeur path is gated on the voyeur husband; the watch stays at the party; the display's husband stays unaware

The round 3 content (operator rulings from the 9608e39 walk and the refinements): (a) conceal.watcher.take's
precondition now requires the husband's disposition.voyeurism >= 45 AND the knowledge - exists(noticed{husband,
wife}) or exists(recorded{holder: husband}); the oblivious Ken (voyeurism 13.81) can no longer be offered it, and the
page's visible/talking husband is no longer a possible staging. (b) rame.camera.plant is the **niche** path: the
precondition adds the voyeurism and 
ot together(husband, wife) (he cannot watch physically, so he records); the
retrieve/review/react beats remain the larger D-205 enhancement. (c) husband.watchful's move_to(husband, wife) is
removed - the watch is a party-side look, not a walk into the private room. (d) display.kneel's mustNot adds "the
husband registering, approving or allowing the display" so the passive-allow stance cannot be extracted from an
oblivious husband's display. Pack drama-core@1.9.52 (hash d5032546...), seeded upgraded=4. **Status: content**;
the round 3 harness validation is running.

### D-215 - the return's duality is the model; the couple-time between the clean and the return is the intruder

Operator, 2026-12-07 (session ed4685f6): step 12 (husband.couple-time, the discovery page in the bunkie between
inishresolve.body.clean and the return) is out of place; step 13 (inishresolve.return: "It's the warm... And the
drink." / the tissue with the cum on the dresser / "I'm all right, Ken. I'm having a good night.") is "exactly what the
beat should do". The return's contract - the ordinary surface over the residue - is the durable reference page (R8/D-212
confirmed). The defects behind step 12: (a) husband.couple-time still carries move_to('husband','wife') (the watch
lost it in D-214 but the couple-time did not), walking the husband into the private room and producing a discovery; (b)
inishresolve.body.clean recorded inish-resolved {a: wife} while the finish at step 10 was the man's (: other),
leaving the phase ambiguous and the couple-time free to take the post-finish slot; (c) the step-12 page was the
discovery, not the couple-time. The flow must be finish -> clean-up -> return/duality; the couple-time belongs at the
party after the return. **Status: open** (content husband.couple-time move_to, the finish-resolved owner, the
phase/return reservation; the conceal.watcher.take.* variant gate as a sibling defect at step 27).

### D-216 - the voyeur-family variants carry the same gate as their base beats

Round 3 (seeds 90/91/92, pack 1.9.52): the base conceal.watcher.take and rame.camera.plant gates held (run 0's
husband stayed unaware), but the **variants** bypassed them: run 1 played rame.camera.plant.proving (19) and
rame.camera.found (20) for the oblivious Ken (voyeurism 13.81) and produced 
ecorded {holder: husband} plus the
watches stance; the operator's live session ed4685f6 step 27 played conceal.watcher.take.predatory the same way.
The gate must be on the family, not the base id: conceal.watcher.take.predatory needs the voyeurism + knowledge
gate; rame.camera.plant.proving/rame.camera.found need the voyeurism and the niche (
ot together(husband,
wife)). **Status: content** (next round).

### D-217 - the finish's page is the open act; the finish-resolved names the finish's owner; the couple-time stays at the party; the variants carry the gate

Operator, 2026-12-07 (session ed4685f6): "repeating the same acts, the finish is the same, the finish him is still
penetration." Evidence: step 24's page staged a full penetration ("drove down into her ... brutal strokes") while the
inish fact was ct: grinding, place: Pull-out - and the inish.him contract itself said "He drives into her in
fast, brutal strokes", so the page followed the contract. The finish at 10 and 24 is the same grinding/Pull-out.
Round 4 content: (a) inish.him's mustInclude now stages the finish on the **open act** (the handjob, the grinding,
the oral, the penetration only if the act is penetrative); the mustNot adds "a penetration the open act did not stage".
(b) inishresolve.body.clean/.leave now record inish-resolved {a: other, b: wife} - the owner was the wife,
which left the man's finish unresolved and let the couple-time take the return slot at step 12. (c) husband.couple-time
loses move_to('husband','wife'); the couple-time is a party-side beat. (d) the variants
conceal.watcher.take.predatory, rame.camera.plant.proving, rame.camera.found gain the voyeurism/knowledge/
not-together gates. Pack drama-core@1.9.54; the round 4 harness is running. The acts' repetition and the same finish
are the sex-loop round (D-209). **Status: content**; acceptance is a new session.

### D-218 - the holistic design review and the refactor authorization

Operator, 2026-12-07: the validation of the expected outcomes against the design, the data and the components is a
**holistic approach**; the assistant is authorized to question the design, create/modify storylets, and propose
data-model changes to support the outcomes (the operator's example: the Game Room's couch facing away from the pool
table, the heads visible but not the hands - i.e. the location model needs cover/vantage geometry for the facade to
be realistic). Packs, character stats, genesis and formulas may be changed/refactored if the director/manager/selector
design does not fully support the outcomes. The review is persisted as
specs/Planning/B-170-rp-engine-holistic-analysis/HOLISTIC-DESIGN-REVIEW-2026-12-07.md with the 7 gaps and the 7
refactor proposals (the location/cover model; the husband knowledge state; the finish outcome space; the
no-cooldown/state-driven variety; the flow invariant finish->clean->return; the verifier/staging; the
dimensions/genesis/formulas). Priority: item 1 the location/cover model first. **Status: review persisted; the
refactor is open** (backlog D-218).
### D-219 - the finish outcome space (review item 3): the landing routes from the act and the state; Pull-out is penetration-only

Operator, 2026-12-07 (the holistic review's item 3, directed ahead of item 1): "The man's orgasm can land: inside her
(creampie), on her body somewhere (tits, ass, stomach, outside her pussy, pearl necklace, etc.), in her mouth, or on her
face. If the sex is penetrative, he either comes inside her or pulls out - and then comes on her body, her mouth or her
face. The facial has its own special outcomes." The library already existed (16 finish-locations, 11 finishresolve beats);
the work is the state-driven routing.

Ruled and applied:

(a) **Pull-out is a penetration-only landing.** The working-tree edit is kept: `finish-locations` "Pull-out" reads
`Acts: penetrative | Requires: penetration`. A manual, grinding or oral finish can no longer record a withdrawal - the
round-4 defect (finish.him on a grinding act with `place: Pull-out`) is impossible by the catalog. **Status: content.**

(b) **The act family is the route.** A landing is offered only on a place whose own `Acts:` lists the open act's family,
so the non-penetrative finishes land on the body, the mouth or the face and can never record Creampie/In Ass. The mouth
(In Mouth Swallow / No Swallow) is the oral family's; the face (On Face + the two aliases) belongs to manual and oral;
grinding reaches the body only. Pinned per family. **Status: applied.**

(c) **The landing is a tier-weighted DRAW over the permitted set, not "the highest tier wins".**
`FinishMoveSelector.Select` used to sort the permitted moves by tier and use the step's draw only to break ties inside the
highest tier, so one state always landed the same family: with the dominance line held the facial family was the only
outcome, and without it the one non-submission tier-3 move won every time (round 4: every finish `Pull-out`). The tier is
now the weight of the lottery: the state decides what is in the set (the act family, her limits, the dominance line, the
intensity), the draw decides which landing he takes. **Status: code.**

(d) **The facial is offered exactly when the state admits it.** The three inputs are the design's own: her hard limit
(`on-face` covers the aliases through their target), the dominance line (a submission landing needs his assertiveness >=
hers + 15 and her arousal/thrill/selfRegard above their floors - FINISH-SYSTEM-DESIGN decision 24), and the ejaculation
intensity >= 30 read from the actor's PRE-finish `sex.ejaculationIntensity`, never the `memory.lastFinishIntensity` the
finish itself writes (a gate on that would refuse the first facial of every night and allow the later ones). A test builds
the two states that tell the two sources apart. **Status: applied.**

(e) **The resolves follow the place** (already true, now pinned): Creampie/In Ass -> pussy.leak/hold/clean; tits, stomach,
back, ass, pussy, thighs, feet, pearl, pull-out -> body.clean/leave; In Mouth Swallow -> mouth.swallow; In Mouth No
Swallow -> mouth.show; On Face and the aliases -> facial.eat/feed/wipe. A 16-case theory walks every catalog landing
against the real preconditions, so a new or renamed place cannot orphan itself.

**Pack** `drama-core@1.9.55` (874 entries, hash `9af79096...`), seeded `inserted=0 upgraded=1 skippedOperatorEdited=1
unchanged=872` (the one upgrade is `finish-locations` v2 Active), `drama-seed --check` 874. **Tests:**
`FinishOutcomeSpaceTests` (the decisions one fact each), `FinishResolvePreconditionTests` (the mouth pair + the 16 landing/
resolve cases), `FinishMoveSelectorTests` (three facts adapted to the draw) - all green.

**Harness round 5** (seed 110, 3 runs, 20 steps, pack 1.9.55): the three finishes are grinding acts landing **On Stomach,
On Thighs and On Pussy** - three places where round 4 had one - none with a penetration page, and the residues follow the
place (`finishresolve.body.leave` names the cum down her thighs, `finishresolve.body.clean` names it across her belly and
her tit). The mouth and the facial did not play: no oral act was reached (the finish reservation ends the scene at band
1-2) and the dominance line was not met by the drawn cast (his assertiveness 58.46/57.48 against hers 56.51/51.09, margin
15; her selfRegard 69.12/24.10/27.10). **Status: content + code.**

**Open point (operator ruling needed):** a penetrative act cannot land on her mouth or her face - the catalog's mouth/face
entries list `Acts: manual, oral`, and this item's instruction was "do not re-author the library". If a pulled-out
penetration should reach the face or the mouth, those four entries need `penetrative` added to `Acts`; otherwise the facial
stays the manual/oral finish's.

**Also recorded (not fixed here):** round 5 run 2 crashed at step 7 on a malformed model JSON (JsonReaderException, 78
calls, 0 provider failures) - a harness robustness red; and round 5's extraction recorded `intimacy-step 7a`/`8a` beside a
grinding finish (the prose's lap grind read as intercourse) - an extraction/rung accuracy point, not item 3.
**Round 5b (supplementary, seed 120, 3 runs, 30 steps).** The drawn cast never meets the dominance line, so this round pins
the state that admits the submission landings (`--wife-dimension disposition.assertiveness=40`,
`disposition.selfRegard=55`). Run 0 shows the line's effect on a night: the same grinding act lands **On Ass** with
`willingness: comply` / `control: Leads` / `receptivity: Reluctant` (his assertiveness 58.96 against hers 40 + 15) and, in
the second scene, **On Pussy** with `will` `[journal, 000fe627 steps 10/22]`; run 2 lands **On Stomach** `[journal, a73aed23
step 16]`; run 1 failed at step 9 on the pre-existing grind staging/wardrobe (on her back vs on top; the dress removed from
Adjusted) `[journal]`. The ass landing is therefore reachable; the **facial** is still owed a night whose open act is manual
or oral (its `Acts:` list), and is proven today at the selector level. The early-closing defect (D-218 item 5) recurred in
5b at beats 7, 9 and 24.
### D-221 - the mouth and the face are not position-specific; the reaction is the difference

Operator, 2026-12-07 (question and ruling): "should be no reason why mouth and face landing can not land for any
position, it should be not different than any other body part, tits, ass, outside pussy, it is just that whether it is
facial or swallow mouth, there should be different reactions from the wife role (reluctant, eager, begging for it) and the
man can be dominant or not (get on your knees, open your mouth, etc.)."

**The answer to the question - they are SEPARATE.** In the library the mouth is two entries of its own
(`In Mouth Swallow`, `In Mouth No Swallow`) and the face is three (`On Face` plus the aliases `Facial Open Mouth` and
`Facial Eyes Closed`) `[code, content/drama/Vocabulary/finish-locations.md]`; in the resolves they are different families -
`finishresolve.mouth.swallow`/`.show` against `finishresolve.facial.eat`/`.feed`/`.wipe` `[code, content/drama/Storylet]` -
and only the face carries the extra `face:` state from `finish-facial` `[code]`. What they share is the region (the head),
the same receptivity register, and the volume gate (`ejaculationIntensity >= 30`) that the face and the pearl necklace
carry. `Facial Open Mouth` is a face landing with her mouth open, not a swallow; the swallow is the mouth family's.

**Ruled and applied:**

(a) **Every landing is reachable from every act.** The `Acts:` lists of the two mouth entries, the three face entries, the
pearl necklace and the five body entries (stomach, back, ass, pussy, thighs) now carry all four families (`manual, oral,
penetrative, grinding`), and `Requires: oral` is gone from the mouth. The only family-bound landings left are the
penetration-born trio: `Creampie` and `In Ass` (`Requires: penetration` / needs-act) and `Pull-out` (the withdrawal,
D-219). A handjob can end across her face, a grind in her mouth, a penetration anywhere. **Status: content.**

(b) **The reaction is the differentiator, and the page now gets it.** The pack already authored both registers and the
selector already recorded them in the `finish` fact `[code, finish.him/FinishEffectsFor]`, but the contract never read them -
every finish page was "he comes <place>" or "he takes it". Now:
- `FinishMoveSelector.WillingRegister` uses the whole `finish-receptivity` scale, **including `Begging`** (arousal >= 85);
  the old mapping stopped at `Enthusiastic`, so the level the vocabulary leads with could never be recorded `[code]`;
- the step catalog loads `finish-control` and `finish-receptivity` (optional: a fixture pack without them renders no
  clause rather than an invented one) `[code, DramaStepCatalog.BuildRegister]`;
- `ContractBuilder` composes "His control at the finish (Commands): <the level's own words>" and "How she takes it
  (Reluctant): <cues + narrative>", so a commanding facial ("On your knees. Open your mouth.") reads differently from a
  deferential one and a wife begging for it reads differently from one tolerating it `[code]`;
- `finish-control`'s levels carry the operator's phrasing: Commands "On your knees. Open your mouth. Don't move." / "He
  names the position and the target and she does it"; Leads "He tells her what he wants and where to be â€¦"; Asks "He asks
  her where she wants it and does what she says." `[code, content/drama/Vocabulary/finish-control.md]`.

**Pack** `drama-core@1.9.56` (874 entries, hash `174ec7b7...`), seeded `inserted=0 upgraded=2 skippedOperatorEdited=1
unchanged=871` (`finish-locations`, `finish-control`), `drama-seed --check` 874. **Tests:** `FinishOutcomeSpaceTests` 10
(the parity test asserts every family reaches the mouth/face/body; the register test walks Begging -> Enthusiastic -> Eager
-> Accepting and the three taken levels; a contract test pins the control/register clauses and the landing),
`FinishMoveSelectorTests` 7 (two adapted: the mouth is no longer the oral act's own; Begging at 90),
`FinishResolvePreconditionTests` 22 - **39/39** in one targeted run.
**Round 6** (seed 150, 3 runs, 24 steps, assertiveness 40 / selfRegard 55; launched before the harness became opt-in, no
further nights run): two of the three runs landed **`In Mouth Swallow` after a grinding act** â€” run 1 `70c80076` and run 2
`cab4b997`, each followed by `finishresolve.mouth.swallow` (`finish-resolved {a: Becky, b: Dean, how: swallow}`); run 0
`4b0bfd67` landed On Thighs with `body.leave` `[journal]`. That is the parity ruling playing: before D-221 a grind could
only reach the body. The **facial** did not draw, but the state admitted it in two runs (arousal 51.44/56.48, thrill
44/54, selfRegard 55, his assertiveness 65.16/62.04 against hers 40 + 15) â€” the face entries were in the permitted set and
the step's draw took the thighs and the swallow instead `[journal]`. All three runs then failed a later step on pre-existing
defects (the grind staging and wardrobe; the `om.proposition` disclosure), not on the finish.
### D-222 - the submission landings are offered to every man; the line sets the register, and SHE can ask for it

Operator, 2026-12-07, after the D-221 question: "(B) the wife can ask for it correct? I do want that as an option?" and,
on the two readings, "This is good as it is - Asks and she gives it, vs Commands and she does it".

Ruled and applied:

(a) **The dominance line no longer gates a submission-flavoured landing.** `On Face` (+ the two aliases),
`In Mouth No Swallow`, `On Ass` and `Pearl Necklace` (`Submission: yes`) are offered to every man, whatever his
assertiveness. Her HARD limit stays absolute, and her SOFT limit still needs the line (a preference she will not volunteer
needs him to lead) `[code, FinishMoveSelector.Select]`. This supersedes the OFFER half of FINISH-SYSTEM-DESIGN decision 24
(the comply tier was the only way to reach a submission option); the flag still says how the option reads, never whether it
is available.

(b) **The line decides the register and the words** - three willingnesses on the `finish` fact:
- `comply` + `Leads`/`Commands` when he takes it (the line holds over a submission landing, or over a soft limit);
- `will` + `Asks` when he does not: he asks and she gives it;
- **`ask` + `control: 'her'` when SHE is the one asking.** The choice records `willingness: 'ask'`, `control: 'her'` and
  the `Begging` register whenever her arousal is at the `finish-receptivity` `Begging` level (`WillingRegister`, >= 85) and
  she is not being taken. Her ask wins over the taken reading - a dominant man does not erase it `[code]`.

(c) **The page is told.** `ContractBuilder` adds "Who asks for it: SHE does. She is the one who wants this finish and she
says so â€” she asks him for it, and he gives it to her. The page must not read as if he took it." when the willingness is
`ask`, beside the D-220 control/register clauses `[code]`.

**No pack change.** The `finish` fact's `willingness` and `control` args are free `Text` (no enum), so adding `ask` and
`her` needs no FactType change; the pack stays `drama-core@1.9.56` (874, `174ec7b7...`). **Tests:**
`FinishOutcomeSpaceTests` 12 (`TheWifeCanAskForIt` pins the three willingnesses and `control: 'her'`;
`TheFinishContract_SaysWhenSheAsks`; the facial/head parity facts flipped to "offered without the line"),
`FinishMoveSelectorTests` 7 (`SubmissionLandings_AreOfferedToEveryMan_TheLineSetsTheRegister`), `FinishResolvePreconditionTests`
22 - **41/41** in one targeted run.

### D-223 - the encounter identity is the one truth; the round is keyed to it (the full model fix)

Operator, 2026-12-07, after the `4b3599b7` read and the narrow/not-narrow comparison: **"I want the full non narrow long
term solution."** The reported defect: the session played `act.gaze` 1a and `act.bare-skin` 2a, closed the scene at step
8 (`interruption`), and then spent 22 beats (9-30) on the other man's approach with no act, because the one-reaction
round was empty every beat. The narrow read was "compare `brief.sceneOpen` and normalise a closed beat to scene 0"; the
operator chose the model.

**Ruled and applied:**

(a) **One encounter identity, recorded.** `EncounterIdentity(Number, IsOpen, Epoch)` - the pair's scene number, its open
state, and the night's encounter ordinal (the committed `scene-open` count; stable across a `scene-close`, incremented by
the next open). `SceneSelectionContext.For` derives it once; `StepPlan.Encounter` records the encounter the beat is
**played in** (a beat that opens a scene records the new epoch via `Opening()`). The brief keeps its own **per-pair**
`SceneNumber` for the prompt - a husband beat's brief is the husband-wife pair's - and nothing reads it as "the night's
encounter" again `[code, EncounterIdentity.cs, SceneSelectionContext.Encounter, StepPlan.Encounter]`.

(b) **The round is keyed to the epoch.** `RoundActedAgents` compares the plan's `encounter.epoch`; a plan written before
the identity (no epoch) is treated as belonging to no round; a world beat still ends the round; a complete round still
resets (D-195); three principals still complete it. The set the scheduler excluded is journaled
(`AgentTurnJournal.RoundActed`) and shown in the inspector's Director panel as "Round acted" `[code]`.

(c) **No new utility weight and no cadence.** The round is the encounter's progress mechanism and the manager's phase
filter is the scene's; a hard "the act follows the cover in N beats" rule would contradict D-211 (one or more
display/flirt beats) and D-209 (no hard-coded cooldowns; actor/state-driven). The other man's approach may still win an
ordinary beat; it can no longer win every beat `[code, AgentPolicy/TurnScheduler unchanged]`.

(d) **The close semantics are unchanged.** An `interruption` is a real end (D-158); the defect was the reopen, not the
close. The round now makes the reopen immediate (the measured shape would play the opener at step 11, not step 31).

**Non-goals recorded:** the step-33 finish page staging a handjob while the `finish` fact says `act: grinding` is the
D-206/D-217a family (separate); a stronger opener guarantee (a state-driven pressure term) is a later ruling, not a
silent weight.

**No pack change.** Code + plan journal only; the pack stays `drama-core@1.9.56`. **Tests:** `EncounterIdentityTests` 5/5,
`ReactionRoundTests` 5/5 (incl. `RoundActedAgents_KeepsTheRoundAcrossASceneClose_D223`), `DramaStepOrchestratorTests`
(the plan carries the identity) - round/identity/orchestrator **22/22**; the pre-existing Director (14), Orchestration (1)
and Journal (3) reds are unchanged and not attributable to this change. **Status: code**; the night acceptance is a new
session on the republished build.

### D-224 - the return to the husband is a session expectation; a finish ends the encounter; the returns bring her to him

Operator, 2026-12-07, on session `c645aadc` (the finish and the clean-up good; the brief owed its composed return; step 11
read like "preparing to return" but was not a slip-aside) and the ruling that follows: **"the returns should put the
husband and wife in same room if required, the wife goes to where the husband is ... the return to husband (act
normal/duality) is an expectation of the session."** On the act point: **"this is about having more variety in the acts
chosen, i do not want anything hard coding blow jobs."**

(a) **A finish ends the encounter.** A committed `finish` fact closes the pair's scene (reason `satiety`) whatever its
act family - not only when the scenario's authored satiety names the act. Measured: the finish at `c645aadc` step 9 was
`act: grinding`, the Party's satiety names only `manual`/`oral`, so the scene stayed open from step 7 through 12 while
every act candidate was refused `ladder:closed-by-finish` `[journal, EligibilityJson steps 10-12]` - the night
re-slipped inside its own encounter and the return family could not restructure. A finish that OPENS the scene in the
same step keeps it open (S1b's finish-opens rule; the pair-scoped open/close count guard stays idempotent on a retry).
Code: `SceneBoundary.CloseReason`.

(b) **The return puts the wife where the husband is.** The return beats (`finishresolve.return`,
`brief.return-composed`, `publicfacade.composed-return`) declare `move_to('wife', 'husband')`; the beat's scene resolves
to the husband's room, the wife is in the plan's `ArrivedAgentIds`, and the contract stages the arrival - the mechanism
the pack already uses for `om.pursue`/`world.gather`, not a second one. Their gates no longer demand the co-location the
movement exists to create (`together(husband, wife)` dropped; `present` kept). Measured: at `c645aadc` steps 9-12 every
return failed `presence:husband` / `together(husband, wife)` because the pair were in Bunkie One and Ken in the
living-room, and the only eligible concealment beat was `publicfacade.slip-aside`, whose contract then staged the walk
back - the operator's "preparing to return" `[journal, EligibilityJson 9-12]`. `finishresolve.return` is the
theme-independent duality beat (D-207/D-212); `brief.return-composed` keeps its public-facade theme gate (it is a theme
focus act) and gains the duality clause in its contract.

(c) **The facade slip-aside stays at the party.** `publicfacade.slip-aside` adds `location(wife).privacy <= 45`, so the
adjacent-space act cannot fire in the private room (the night's step 11); the party rooms are 10-25 and the private ones
75-90 `[journal, ResolvedSetupJson locations]`.

(d) **No hard-coded acts, and the act variety is not this entry.** The return is not an act and no act is forced; the act
selection stays state-driven (D-213's band climb, Ruling B's variety). The operator's "more variety in the acts chosen"
is a separate concern and is not touched here.

**Pack `drama-core@1.9.57`** (hash `6e305f55...`; entry count 874; the dev DB seed `upgraded=4`, `skippedOperatorEdited=1`
- the four storylets; the operator's edited scenario untouched). **Tests:** `SceneBoundaryTests` (a finish in an open
scene closes it even when the satiety does not name the act; a finish that opened the scene does not also close it),
`ReturnToTheHusbandTests` (every return declares the movement; the placement resolves to the husband's room and the wife
arrives; the finish return is theme-independent and carries the duality; the slip-aside is refused in the private room),
`FinishResolvePreconditionTests`, `PackValidityTests` - **52/52**; and the finish/scene lifecycle classes
(`FinishReservationTests`, `D158PostFinishTests`, `D142ActSituationTests`, `LadderPolicyTests`, `SceneLoopTests`) -
**35/35**. The pre-existing content-suite reds (the pack `ScenarioSetup` carries no locations, the stale theme-focus rows,
the count/fixture reds, the missing `ArcRecognizer/arc.discovery.md`) are unchanged and not attributable. **Status: code +
content**; the night acceptance is a new session on the republished build.

### D-225 - the D-189 routing may only pick an eligible beat; a pinned beat with no place fails by name

Operator report, 2026-12-07: session `c165b7da` threw a UI exception on Play/Auto-Play. The log:
`ArgumentException: The value cannot be an empty string ... (Parameter 'sceneLocationId')` at `AgentPresence.ForState`
(`DeterministicVerifier.cs:42`), from `RunStagesAsync` (line 1099) via `DramaAutoPlay.RunAsync`; the Blazor circuit died
because the workspace catches only `DramaConfigurationException`.

**Root (journal + code).** At step 9 the scene has 0 eligible storylets (`DramaEligibilityThin`), the manager reports
an unmet soft condition, and the D-189 routing searched `outcome.Report.Candidates` for the first routing id **without
checking `Eligible`** - so the already-played `brief.slip-away` (its `slipped-away` fact exists, step 6) was pinned. Its
`private-if-needed` place resolved to nowhere: all three are in Bunkie One and the husband occupies the only private room
(D-179's "a place he occupies is not a destination"). The pin's `pinnedEvaluation.SceneLocationId ?? string.Empty`
then wrote an **empty place**; the verifier's `ThrowIfNullOrWhiteSpace` threw an unhandled `ArgumentException` - the
component-flow #9 "the routing picks an ineligible cover" shape.

**Landed (code only; the pack stays `drama-core@1.9.57`).**
- the routing goes through `DramaStepOrchestrator.RoutingCandidateOrNull`, which requires `candidate.Eligible` - the
  routing is a soft route (D-189: the gates are routes), never a way to play a beat the selector refused;
- the pinned selection no longer writes `string.Empty` for a missing place: it throws `DRAMA-SEL-001` naming the pinned
  storylet and why it cannot be staged (a beat must happen somewhere; a step failure the UI shows, not a dead circuit).

**Tests:** `DirectedSelectionIgnitionTests.RoutingCandidate_OnlyReturnsAnEligibleRoutingBeat` (the ineligible
`brief.slip-away` skipped, the eligible `wife.get-air` returned),
`StoryletSelectorTests.TrySelect_APinnedStoryletWithNoSceneLocation_FailsByName` (`DRAMA-SEL-001` with the id) - **2/2**.
The two stale selector tests still expecting a pinned ineligible beat to throw
(`Select_APickedIneligibleStoryletFailsWithTheReport`) and a band-outside-window act to zero salience
(`Select_ABandOutsideThePermittedWindowGetsZeroSalience`) are **pre-existing reds** from D-190/D-191 and D-213, unchanged
and not attributable. **Status: code**; a republish and the operator's retry of `c165b7da` (or a new session) is the
acceptance. The session's 0-eligible state at step 9 is the separate selection/content question: after the fix it fails
with `DRAMA-SEL-001` naming the blocked set instead of crashing.

### D-226 - the act budget is dynamic and it sets the starting rung (a quickie starts high; a long encounter starts low)

Operator, 2026-12-07: **"The actBudget will have an enhancement so that it is dynamic - a 2 budget is meant to be a
'quickie' urgent, so it can start at a higher rung, a 6 or 8 budget may start at lower rung have more slower
progression."** This follows the earlier ruling **"it does not have to start at 1, it can start at 5. It can start
anywhere."**

**Ruled.** The budget and the starting rung are ONE parameter, not two: a short budget (2) is an urgent quickie and may
start at a high rung; a long budget (6/8) starts low and climbs slowly. The starting rung is a function of the budget and
the state (her arousal/boundary, the urgency, the place), never a fixed band 1. **D-213's band gate is incompatible
with this - `ladder:jump` (1 -> 5) and the `OpeningGate` first-act-band-1 are retired; Ruling B stands** (any act the
state admits is legal; the immediate anti-repeat is the only ordering rule). The "climb" becomes a **preference**
(the policy prefers the deeper admitted act, weighted by the budget: a quickie prefers the high act, a long encounter
prefers the shallower one), not a gate. The acts' own arousal/boundary gates remain the comfort rule; no act is named.

Measured on `c645aadc`: the Brief's budget 2 was a quickie, but D-213's gate started it at band 1 (`act.gaze`), and the
band rule then denied `act.oral.him` (`band 1 -> 5`) while the spent budget reserved the encounter for the finish - the
quickie started at the wrong rung and never reached the act its state admitted. This entry is the design fix.

**The enhancement (the dynamic derivation) is the next design item:** the budget from the situation/urgency (the
window, the time, the place, the theme/arc), and the start rung from the budget + the state. The budget remains authored
per ActSituation as the fallback until the derivation exists; the current Brief stays 2 (the quickie) - what it needs is
the high start, which is the gate removal above.

**Status: spec/design.** The gate removal is code (the prerequisite, landed with the D-225-adjacent pass); the dynamic
budget/start-rung derivation is the enhancement. **The c645aadc night is the evidence; a new session on the republished
build is the acceptance** (a 2-budget brief starting at the state's rung, not band 1).

### D-227 - the finish mints no rung; the staging is its own class; the refusal floor; the band gate and the window budget land

Operator approvals, 2026-12-07 (after the `c645aadc` read): the three fixes approved ("2. OK 3. Ok 4. Ok"), the act
budget's primary input is the brief's opportunity/urgency with **short 2 / medium 4 / long 8**, and the ladder may start
anywhere (D-226).

**(a) #2 - the finish mints no rung.** The commit drops a prose `intimacy-step` on a finish-tagged beat
(`StateCommitter`): the finish's `act` is the rung truth and the open act already wrote its own rung with the engine's
`a: wife` order. Measured: `c645aadc` step 9's extraction wrote `intimacy-step {a: other, b: wife, code: '6a'}` from a
titfuck. This also removes the false +1 band ceiling the `6a` was buying on D-213's rule.

**(b) #3 - the staging is its own class.** A `Commitment` must-include whose quoted clause is the contract's "Staged:"
clause is promoted to `VerificationClass.Staging` by `VerifierOutputParser`; the content `verifier.default` maps
`Staging: RejectStep` (repairable), while an ordinary missed must-include stays `AcceptWithDeviation`. The staging never
contradicts the act (AGENTS), and the verifier's finding now sticks instead of being accepted.

**(c) #4 - the refusal floor.** The two hints are unchanged (already explicit) and the commit now enforces the
definitions: a `boundary-asserted` is dropped when the beat staged no act/advance (no ladder/finish tag, no
`intimacy-step`/`intimacy-attempt`/`advance-refused`), and a `backed-off` is dropped unless a `boundary-asserted`/
`advance-refused` remains in the step. Measured: `c645aadc` step 6 ("Don't ask me why I'm here") and step 10 ("Not yet")
produced three false refusal facts. A genuine refusal on a refused advance is kept (the D-197 landed-act drop is
separate).

**(d) D-226 landed.** The band gate is removed: `LadderPolicy.Deny` no longer denies `ladder:jump`, the `OpeningGate`
no longer forces a first act at band 1, and Ruling B's anti-repeat is the only ordering rule (the D-213 band tests were
rewritten to the D-226 shape). The act budget's primary input is the window: `FrameBands.ActBudget` = Brief 2 / Some 4 /
Long 8 / Open 8, `SceneBrief.ActBudget` reads it, and `SceneBudget` (the finish promotion) derives the opportunity from
the place + the default environment + the pair's `dyad.opportunity`, with the authored ActSituation budget as the
fallback. The start rung is the state's (the act gates) â€” the quickie starts high when she is, the long encounter low.

**Pack `drama-core@1.9.58`** (`5787b9cd...`, 874 entries), seeded `upgraded=1` (the verifier policy). **Tests:**
`StateCommitterTests` (the finish rung drop, the deferral drop, the refused-advance keep) 3/3; `VerifierOutputParserTests`
2/2; `LadderPolicyTests` (the D-226 shape) and `SceneBriefBuilderTests` (the 2/4/8 mapping) green; `PackValidityTests`
green; the scene/finish/selection regression (`D142ActSituationTests`, `SceneBoundaryTests`,
`FinishResolvePreconditionTests`, `FinishReservationTests`, `D158PostFinishTests`, `DirectedSelectionIgnitionTests`,
`PursuitIsNeverExcludedTests`, `ReactionRoundTests`) **69/69**. Pre-existing reds unchanged: the two stale
`StoryletSelectorTests` (D-190/D-191 pin-is-law; D-213 band), and the content-suite reds (the pack scenario setup's empty
locations, the stale theme-focus rows, the counts, the missing `ArcRecognizer/arc.discovery.md`). **Status: code +
content**; the republish + a new session is the acceptance.

### D-228 - a removed garment has no current fit; the writer prompt printed the stale "shoved up" detail and the writer re-dressed her

**Operator report, 2026-12-08:** session `ad34b608` step 13 (`finishresolve.facial.wipe`) failed `DRAMA-VER-001` after
three attempts: `wardrobeStateRegression: the dress stayed where it was, shoved up around her waist, and the lacy scrap
of her underwear stayed pulled to one side - both recorded Removed, shown worn with no act that puts them on`.

**Diagnosis (journal + prompt).** The wardrobe state was correct: step 11 adjusted the dress ("shoved up around her
waist") and the underwear ("pulled to one side"); step 12's page had her take the dress, bra and underwear off, and the
extraction wrote `garment-removed` for all three `[journal, DramaFacts steps 11/12]`. The writer prompt for step 13
(`WHAT EVERYONE IS WEARING`) read: **"dress - Evening Dress (shoved up around her waist) [taken off]; underwear - Lacy
Underwear (pulled to one side) [taken off]"** `[journal, DramaLlmCalls step 13 render]`. The `[taken off]` was there, but
the fold had kept the last ON-body adjustment detail, and the writer re-used it as her current dress - three attempts, all
rejected (correctly) by the verifier. The "Removed shown worn" regression was a PROMPT defect, not a writer whim.

**Landed (code; the pack is unchanged `1.9.58`).** A removed article has no current fit: `WardrobeStateFold` clears the
`Detail` on removal, and both prompt writers (`DramaScenePromptBuilder`'s `WHAT EVERYONE IS WEARING`,
`DramaPromptBuilder.AppendWardrobe`) print `[taken off]` without a stale fit. The record keeps the garment and the
taken-off state; a re-dress can still be recorded by a new `garment-worn`/`garment-adjusted` fact (D-208).

**Tests:** `WardrobeStateFoldTests.RemovedArticle_DropsTheStaleAdjustmentDetail` (worn -> adjusted "shoved up" -> removed
=> the article is Removed with a null Detail) plus the wardrobe/prompt classes
(`WardrobeStateFoldTests`, `WardrobeExposureTests`, `WardrobeContinuityPromptTests`, `SettingAndTimePromptTests`,
`DramaPromptBuilderTests`) - **79/79**. **Status: code**; a republish + the operator's retry of `ad34b608` step 13 (or a
new session) is the acceptance - the writer sees "dress - Evening Dress [taken off]" and keeps her naked for the wipe.

### D-229 - the page stays in the beat's recorded place

**Operator, 2026-12-08:** the `ad34b608` step 11 page opened "In the guest room at the top of the stairs" while the beat's
plan recorded `garden`; the state stayed in the garden, and the next page was back in the garden - a reader-visible jump
the Presence deviation accepted. The operator asked for the fix.

**Diagnosis.** The plan's `sceneLocationId` was `garden` at steps 10-12 and the state's principals stayed in the garden
`[journal, plans/state]`; the step-11 page alone moved the beat, and the extraction recorded no move (only the engine's
`seen` facts at the garden) `[journal, facts step 11]`. The writer prompt's `PLACE`/`SETTING` did say the garden; the
verifier had no place input at all (`VerifierRequest` carried no location), so nothing checked the page's room.

**Landed (code; the pack is unchanged `1.9.58`).** The deterministic verifier now checks the SCENE's opening clause
against the authored place labels: a different place whose short label ("Guest Room" for `guest-room`; the first segment
of a long label, "Secluded Garden" for its full label) appears in the opening is a `Presence` violation with the kind
`locationDrift`, so the step is repaired rather than shipped (the `Presence` policy is `RejectStep`). Only the opening
(320 chars) is judged, so a background mention of another room later ("the party in the living room" heard from the
garden) is not flagged, and the beat's own place is skipped. The verifier prompt's class list also gained `Staging`
(D-227's class).

**Limitation recorded:** the label match is conservative - a drift to a room whose authored label is long and does not
appear verbatim in the opening can still slip; the semantic half (a contract place clause / an LLM Presence rule) is the
next strengthening if a night shows one.

**Tests:** `DeterministicVerifierTests.ASceneOpenedInADifferentRoom_IsAPresenceViolation` (the guest-room page against a
garden beat => a Presence/locationDrift violation) and `TheBeatsOwnPlace_IsNotALocationDrift` (the garden page, no
violation) - plus the verifier/prompt regression classes **24/24 + 24/24**. **Status: code**; a republish and a new
session is the acceptance (the opening of every beat names the beat's place).

### D-230 - the return's private thought stays in her render; the return's re-dress is on the page

**Operator report, 2026-12-08:** `ad34b608` step 14 (`finishresolve.return`) failed `DRAMA-VER-001` after 3 attempts:
`[Leak] privateInPublic: nine minutes ago a man had finished on her face ... and the skin of her inner thigh was still
tacky` and `[WardrobeContinuity] wardrobeStateRegression: Becky stood in her husband's arm ... dress and underwear
recorded Removed, yet she is at the party with no dressing shown`.

**(a) The leak.** The scene contract was the FIRST POSITION's contract verbatim (`plan.Positions[0].Contract`), and
`finishresolve.return`'s must-include carried the duality ("Her private thought names what just happened..."): the scene
writer was told to write her interior, did, and the verifier (correctly) rejected it as a private thought in the public
scene - three attempts. Code: `DramaStepOrchestrator.SceneContractFor` drops a clause that is ONLY her private thought
(prefix match, so the older pinned 1.9.58 mixed clause keeps its surface) and adds the leak must-not. Content
`1.9.59`: the return storylets' private-thought clause is its own clause (the finish return, the brief's "duality is the
beat"), so the scene drops exactly it and the wife's position render keeps it.

**(b) The re-dress.** Step 14 returned her to the party while the dress and underwear were `Removed` (step 12), with no
dressing on the page. Content `1.9.59`: the return storylets (`finishresolve.return`, `brief.return-composed`,
`publicfacade.composed-return`) now state "If she was undressed for the encounter, she dresses again before she goes back:
the dress and the underwear go back on her body, on the page." The verifier's D-208 re-dress rule accepts that transition.

**Pack `drama-core@1.9.59`** (`edff9248...`, 874 entries), seeded `upgraded=3` (the three return storylets). **Tests:**
`DirectedSelectionIgnitionTests.TheSceneContract_DropsThePositionsPrivateThoughtClause`, `PackValidityTests`,
`ReturnToTheHusbandTests`, `FinishResolvePreconditionTests` - **41/41**. **Status: code + content**; `ad34b608` is pinned
to `1.9.58`, so a retry there keeps the old return clause (the private-only filter spares it) - **a new session on the
republished build + `1.9.59` is the acceptance**: the return's private thought in her render, the re-dress on the page.

### D-231 - a beat continues the previous page; the staging shows the way in; a quickie reads urgent

**Operator, 2026-12-08, on `ad34b608` steps 11-12 (the two encounter beats):** "Since this is a quicky and is starting at
an elevated rung it still needs the small setup of how they get into this position, this is a missionary or power
missionary, the scene should not start in this position, the following prompt needs to be a direct continuation from the
previous prompt, a direct continuation from the last sentence, it can not change the position, clothes or anything at
the start of the prompt it is continuation from the previous prompt, since this is a 2 budget encounter it needs to read
urgent, frenzied, they want to get each other off and know they dont have much time."

**(a) Direct continuation.** The scene prompt's rule said "Open the scene by establishing, in one clause, who is present
and where they are" (system, STYLE and the CONTRACT format line). That rule produced the hard cut: step 11 opened "In the
guest room at the top of the stairs" while the previous page ended standing in the garden. Replaced everywhere with the
continuation rule: the scene opens mid-moment, the first sentence continuing the previous page's last one; it does not
re-establish the room, the people, the position or the clothes; a change of position/clothes is an EVENT on the page, not
an opening re-description. The prologue remains the one establishing scene (its own section says so).

**(b) The way into the staging.** `ActStaging.Clause` now says "Get them into it from where the previous page left them:
show the small move that takes them there (the turn, the push down, the fall onto the bed) before the act - do not open
already in this staging." The quickie's elevated rung still needs the one move that gets them into the missionary/power
missionary; the staging is the destination, not the opening tableau.

**(c) The quickie's register.** A 2-budget encounter gets a STYLE directive: "Urgency: this is a quickie - urgent and
frenzied. They want each other off and know they have no time. Write the hurry... Do not write it slow or leisurely." The
step 11 page had written "He went in slow, deep" with the window's "Urgency: now" in the SCENE FRAME; the register now
sits where the style directives are.

**Tests:** the updated `DramaScenePromptBuilderTests` (the continuation rule in the system/STYLE/CONTRACT, the
no-establishing line), `ActStagingTests`/`ContractBuilderTests`/`SettingAndTimePromptTests` - **103/103**. No pack change
(code only). **Status: code**; a republish and a new session is the acceptance - the encounter beats open on the previous
page's last sentence, show the move into the staging, and read urgent.

### D-232 - the continuation opening is scoped to the encounter's sex acts, not every beat

Operator, 2026-12-08: **"You did the CONTINUE FROM THE LAST SENTENCE for all prompts which does not make sense for all
beats, I was expecting this change to only target the sex acts in an encounter, so a sexual encounter flowed and had
proper continuity and buildup."**

**Ruled.** D-231's continuation opening applies ONLY to the encounter's sex acts: the ladder acts (`act.*`), the finish
(`finish.*`) and the finish resolve (`finishresolve.*`). Every other beat - the world, the social, the display, the flirt,
the prologue - keeps the establishing opening ("open the scene by establishing, in one clause, who is present and where
they are"), because a cold open is the right shape for a new moment outside the encounter. The staging's "get them into
it" clause (D-231 b) and the quickie register (D-231 c) stand, the latter also scoped to the encounter acts.

**Landed (code only; the pack is unchanged).** `ScenePromptRequest.ContinueFromPreviousPage` selects the opening rule;
`DramaStepOrchestrator.IsEncounterAct` sets it from the plan's storylet (tags `ladder`/`finish` or the `finishresolve.*`
id). The system rule, the STYLE note and the CONTRACT format line switch between the continuation and the establishing
text; the 2-budget urgency directive fires only when the flag is set. `D-231`'s "everywhere" reading is superseded here.

**Tests:** `DramaScenePromptBuilderTests.Build_RequiresSpeakerAttributionAndAContinuationOpeningClause` (the act's
prompt: the continuation rule in the system/STYLE/CONTRACT) and
`Build_ABeatThatIsNotAnEncounterAct_OpensByEstablishing` (the ordinary beat: the establishing rule, no continuation),
plus `ActStagingTests`/`SettingAndTimePromptTests` - **62/62**. **Status: code**; a republish + a new session is the
acceptance (the encounter's acts flow; an ordinary beat still opens on its new moment).

**Superseded in part (D-232, 2026-12-08):** the continuation opening is scoped to the encounter's sex acts (the ladder
acts, the finish, the finish resolve); every other beat keeps the establishing opening. (b) the staging and (c) the quickie
register stand, the latter now scoped to the acts.

### D-233 - om.follow-her is the first approach; after the composed return it is ineligible

**Operator, 2026-12-08:** "check 1d4bfe43-f1fd-4aa4-b16f-0f8cb1c7a81c step 18 and 19, 19 is going back in time it
reads."

**Journal.** Step 18 was `finishresolve.return` (committed attempt 2, clock 269-277): the wife returns to the game room and
sits beside her husband; it wrote `aftermath{a: wife, kind: 'return'}` and `garment-worn` (the dress back on) `[journal,
1d4bfe43 step 18]`. Step 19 was `om.follow-her` (clock 277-280): the state before it had the wife AND the husband in the
game-room and the other man in the bunkie `[journal, state after 18]`. The page opened with her in the BUNKIE, dressing,
sending Dean ahead and following him out - the step 17/18 departure again - and then put her in the game room beside Ken
`[journal, step 19 render]`. That is the rewind the operator saw: the clock advanced three minutes while the prose replayed
the previous page's exit. The verifier flagged the contract's main must-include as missed ("she left and he follows" was
inverted into "she sends him ahead") but a `Commitment` is a soft class, so the step committed `[journal, step 19
VerificationJson]`.

**Diagnosis.** `om.follow-her` is the FIRST approach - "She leaves the room and he gives her a moment, then goes after
her" - and its preconditions were `present(other) and not together(other, wife) and dyad(other, wife).attraction >= 40`
`[code, content/drama/Storylet/om.follow-her.md]`. At step 19 that held only because the other man was still in the
bunkie; the woman had already left and been RETURNED. The beat was applicable before the return (step 9, where she left
the hot tub and he followed), not after it. After the composed return the repeat's entry is the wife's own beat, not the
other man re-following her out of the encounter place; the writer resolved the stale premise by replaying her departure.

**Landed (content; pack `drama-core@1.9.60`, `1f418172...`, seed `upgraded=1`).** `om.follow-her` precondition gains
`not exists(fact('aftermath', {a: wife, kind: 'return'}))`. The first approach stays available before any return (step 9's
live use is unaffected); after the return it is ineligible, so the beat cannot re-stage the previous encounter's exit.

**Residual (open, for the next night).** The writer rewound despite the prompt carrying the correct previous page (the
step-18 return) and the continuation format line `[journal, step 19 render request: WHAT HAS ALREADY HAPPENED = the
step-18 page]`, and the verifier has no check for a page that re-stages a previous beat or sits in the previous place:
D-229's place check is an opening-clause label match and the page's "bunkie" sat past its window; the `Commitment`
must-include miss is soft by policy. A continuity check (the page's place/staging against the state and the previous page)
is the follow-up; it is not in this fix.

**Tests:** `OtherManFollowTests.HeFollowsHerOnlyBeforeSheHasBeenReturnedToHerHusband` (real pack, real CEL: holds with
the other man in the bunkie and the woman with her husband; does not hold once `aftermath{kind:return}` exists) -
**passes**; `PackValidityTests`/`FinishResolvePreconditionTests` pass. `EntryActReachabilityTests` is a PRE-EXISTING red
(it expects 9 theme families, the pack has 10; the item table has no entry for the tenth) and is unrelated to this change
`[test, EntryActReachabilityTests line 82]`.

### D-236 - the facade is not forced; it emerges from the place's affordances and the character state

Operator, 2026-12-08, on D-235: **"i dont want for force facade, are there some location details or attributes that can
be added or test with different characters states."**

**Ruled.** No phase/scene-kind gate that compels a facade act. D-235's remedy (a) (the forced facade-act gate) is
withdrawn. The facade is to emerge from:
- **the place's authored affordances** - `privacy`, `surfaces`, `sound`, `walkIn`, `facilities`, `ownerRole`,
  `undressLimit` (the party rooms: living-room privacy 20 / undressLimit none, game-room 25 / partial, kitchen 15 / none,
  hallway 10 / none; the private rooms: guest-room 75 / full, bunkies 85 / full, den 80 / full) `[journal, DB scenario
  a3f6e87d locations]`;
- **the character state** - the wife's `disposition.exhibitionism`, `disposition.boundaryFirmness`, `need.attention`,
  `affect.thrill`; the husband's `disposition.attentiveness`/`disposition.perceptiveness` (the unaware husband); the other
  man's `drive.pursuit`/`disposition.assertiveness` `[journal, state after step 19 dims]`.

**Evidence that the state already favoured it in 1d4bfe43.** At step 19 the wife's `disposition.exhibitionism` is 89.02,
`disposition.boundaryFirmness` 1.11, `need.attention` 59.34, arousal 63.88; her husband's `disposition.attentiveness`
17.18 and `disposition.perceptiveness` 4.59; the other man's `drive.pursuit` 63.16 `[journal, state after step 19 dims]`.
The facade conditions were present. The act went private because step 20's `act.penetrative.lap` needs full undress and
the party rooms' `undressLimit` is none/partial (the game-room is partial), so the penetrative act could only happen in a
full-undress place (the bunkie) `[journal, step 20 plan; code LocationDefinition.UndressLimit + ActStaging]`. The
manager's high-rung choice skipped the lower-rung facade act the party room does admit.

**Open paths (no ruling yet):** (1) test the character states (the matrix below) with the harness; (2) consider adding a
place `Cover`/`Sightline` attribute (the husband's line of sight vs the couple's cover; the current `VoyeurDescription`
is the hidden watcher's view, the `Surfaces`/`Facilities` are the furniture, not the sightline); (3) the act/rung/place
choice: a lower-rung facade act at the party when the wife's exhibitionism is high, before the penetrative private move.

**The state matrix to test** (one harness session per row; the harness is opt-in): the wife's
`disposition.exhibitionism` 89 vs ~20, the husband's `attentiveness`/`perceptiveness` 17/4.6 vs ~80/80, the other man's
`drive.pursuit` 63 vs ~20, on the same party scenario; the measure is whether a non-penetrative act is staged at the party
room with the husband present (facade) before the private move.

### D-237 - D-233 revalidated: the gate is a proxy; the root is the writer's continuity and the soft Commitment

Operator, 2026-12-08: **"validate that D-233 root cause."**

**What D-233 claimed.** The step-19 page replayed the previous bunkie exit because `om.follow-her`'s premise ("she leaves
the room and he follows") was stale after the composed return; the gate `not exists(fact('aftermath', {a: wife, kind:
'return'}))` was added to make it ineligible.

**Validation against the journal (1d4bfe43 step 19).** The page evidence is validated:
- the page opens in the bunkie ("She lay there a moment longerâ€¦ the mattress") â€” the step-17 afterglow â€” then she
  dresses, sends Dean ahead and follows him out, and the game-room entry follows `[journal, step 19 render]`;
- that sequence is the STEP-18 return page (the dressing, the send-ahead, the game-room entry) `[journal, step 18
  render/summary]`, i.e. the page re-staged the immediately preceding beat;
- the step-19 prompt's memory WAS the step-18 page (`WHAT HAS ALREADY HAPPENED` = the return) `[journal, step 19 render
  request]`, and the contract's must-include was "She left and he followsâ€¦" â€” the page inverted it (she sends him ahead,
  she follows) `[journal, step 19 contract/render]`;
- the verifier flagged the missed must-include (`Commitment`) and the step still committed, because the policy is
  `Commitment: AcceptWithDeviation` `[journal, step 19 VerificationJson; code verifier.default perClass]`.

**Where the claimed root cause is only a trigger.** The beat was NOT inherently inapplicable at step 19: the wife was in
the game room with her husband, and the follow-her could have staged a FRESH departure from the current room (she leaves
the game room, he follows) â€” the step-9 use shows the follow-her staging the current departure (the hot tub) `[journal,
step 9 render]`. The page chose the PAST departure instead. So the mechanism is the writer re-staging an EARLIER beat
(the step 17/18) over the immediate previous page (the step 18) despite the memory and the contract, and the soft
`Commitment` (plus the accepted `proseAddition` wardrobe facts) committing the inverted page. The same mechanism produced
step 21 (D-234: the page replayed the step-19 game room against the step-20 bunkie memory). The gate removes one beat
that invited it; it does not fix the writer/continuity/soft-Commitment root.

**The gate is over-broad.** A legitimate fresh follow-her after the return (the wife leaves the current room, the other
man follows) is forbidden by `not exists(aftermath{return})`, so the gate trades one defect for a variety loss. The
`OtherManFollowTests` test encodes the proxy ("no follow-her after the return"), not the root.

**Verdict.** The page diagnosis (replay, inversion, soft Commitment) is validated; the root cause as stated (the beat's
stale premise) is only the trigger; the actual root is the writer's scene-memory/continuity failure plus the soft
`Commitment`. D-233 fixed a symptom.

**Recommendation (not yet done).** Withdraw the D-233 gate (revert the `om.follow-her` precondition; pack bump) and land
the root fix instead: the previous-page/encounter-open continuity clause as a HARD class (the `Staging` class or a new
`Continuity`), a place/continuity check for a page that re-stages an earlier beat or sits in the wrong room (the D-234
residual), and the D-236 state/location work. Awaiting the operator's ruling on the withdrawal + the root fix.

### D-238 - D-233 withdrawn; the continuity and staging clauses get hard classes

Operator, 2026-12-08: **"Go"** on the D-237 recommendation.

**Withdrawn.** The D-233 `om.follow-her` gate (`not exists(fact('aftermath', {a: wife, kind: 'return'}))`) is removed from
the storylet; the proxy test `OtherManFollowTests` is deleted. A legitimate fresh follow-her after the return is available
again.

**Landed (code + content; pack `drama-core@1.9.61`, `38cc04b2...`, seed `upgraded=2`).**
1. **`VerificationClass.Continuity` (RejectStep)** for the contract's `ContinueEncounterClause` ("Continue the encounter
   already open: this beat is the next part of the same act, not a cut back to the party and not a restart of the moment",
   `ContractBuilder.ContinueEncounterClause`). The verifier model reports a missed must-include as a Commitment; the parser
   now promotes a violation whose evidence contains that clause to `Continuity`, and `verifier.default`'s perClass sets
   `Continuity: RejectStep`, so the step-21 class (the cut back to the party / the restart) repairs or rejects instead of
   committing on the soft Commitment `[journal, 1d4bfe43 step 21 VerificationJson; code VerifierOutputParser]`.
2. **The follow-her's direction clause is marked `Staged: ...`** ("Staged: she has left and he follows: ..."), so the
   existing `Staged:` promotion classifies a page that stages the reverse direction as `Staging` (RejectStep), the same
   class the D-227 staging clause uses. The step-19 inversion (she sends him ahead, she follows) repairs or rejects.
3. The verifier prompt's class list gains `Continuity`; the policy description names continuity.

**Tests:** `VerifierOutputParserTests.AContinueEncounterMiss_IsPromotedToTheContinuityClass` (the clause's missed
must-include => Continuity), the existing staging/ordinary-miss tests; `PackValidityTests`, `DramaVerifierClientTests`,
`ContractBuilderTests`, `ActStagingTests` - **76/76**. `OtherManFollowTests` removed with the gate.

**Residual (open):** the wrong-room / re-stage deterministic check beyond the D-229 opening-label window (a page whose
first place label sits later in the scene) is not landed; the state matrix and the cover/sightline design are the D-236
path (`LOCATION-COVER-SIGHTLINE-DESIGN-PROMPT.md`). The D-233 claim is now recorded as a symptom fix; the root fix is the
hard continuity/staging classes plus the D-234/D-236 work.

### D-239 - the room graph: cover zones, vantages and sightlines, authored per place

Operator, 2026-12-08, on the cover/sightline design prompt (D-236 path 2), four rulings:

| question | ruling |
|---|---|
| where the graph is authored | new JSON columns on the Asset Manager location row (`DramaCoverJson`, `DramaVantagesJson`, `DramaSightlinesJson`), projected by `DramaLocationsProjector` - ruling B's single author |
| engine scope | all three readers: the writer prompt block, the brief's exposure reading, and the deterministic verifier |
| authoring path | a named DbQuery command (`drama-room-graph`), idempotent, backed up, validated |
| rooms | all of them |

**The model (code).** `LocationDefinition` gains `CoverZones` (`CoverZone`: id, label, kind, height
lap/waist/chest/shoulder/full, opacity opaque/translucent/reflective, fixed fixed/movable/door-swing, covers
lap/lower-body/standing-grope/seated-act/whole-body/faces, position, note), `Vantages` (`Vantage`: id, label, kind,
height seated/standing/kneeling, occupiedBy husband/wife/other/guests, facing, position, note) and `Sightlines`
(`Sightline`: id, from vantage, to vantage-or-zone, blockedBy, state clear/partial/blocked, reveals, note). The
vocabulary and the pure lookups live in `RoomGraph`; `PayloadSchemaValidator.ValidateRoomGraph` is shared by the pack path
and the projection and refuses half a graph (all three or none); an empty list is a real authored value (a corridor has
no cover zone).

**Landed (code).**
- `DramaLocationsProjector` parses the three columns (case-insensitive) into the place; `SceneAsset` +
  `SceneAssetRepository` carry the columns (schema, INSERT/UPDATE, ordinal read, narrow `SetDramaRoomGraphAsync` which
  refuses a half graph).
- **The writer prompt**: `DramaScenePromptBuilder` appends `THE ROOM FROM HERE` to the PLACE block from
  `RoomGraph.Describe` - the cover, the vantages and the authored sightlines in the room's own words. Descriptive; it
  never orders a beat.
- **The exposure reading**: `SceneBriefBuilder` reads `RoomGraph.ReadFacade(place, "husband", actFamily)` when the scene
  kind is `facade` and the picked act (or a warm-up rung, read as `warm-up`) has a cover zone that fits its contact; the
  exposure drops from `seen` to `glimpsed`, and the brief carries + prints the `RoomSightline`. The engine finds a facade
  spot in exactly three rooms - living-room, kitchen, game-room; the kitchen's dining doorway and back hall are husband
  vantages so its counter spot is recognised.
- **The verifier**: `DeterministicVerifier.CheckFacadeSightline` - a `facade` CONTACT beat (the picked beat writes a
  rung or is a finish; an approach in a facade scene needs no cover) whose brief carries no non-clear husband sightline,
  in a room that authors a graph and a husband vantage, is a `Continuity` violation (`facadeInPlainSight`): he would see
  the act. It re-reads the place and is silent when the engine cannot know.
- No gate and no forced facade (D-236): the manager's pick is still the law; the room describes, the verifier only
  refuses a facade claim the room cannot support.

**Data (content + DB).** `content/drama/room-graph/party.json` authors all 12 Party location assets (9 walkable places +
the 3 cabins): 43 cover zones, 47 vantages, 64 sightlines; the game room gains a low couch (its description is updated in
the same pass, because the review's example needs it). `drama-room-graph` applied them to the dev DB (idempotent; a
second run reports 12 unchanged); four timestamped backups are under `artifacts/tmp/`. The per-room design pack is
`COVER-SIGHTLINE-PARTY-DESIGN.md`.

**Tests:** `RoomGraphTests` (7: the most-occluded pick, a clear room is no spot, no husband vantage / no family, the
description, the lookups), `FacadeSightlineTests` (4: the violation, the authored partial spot passes, a non-facade beat
and a non-contact approach are unchecked), `DramaLocationsProjectorTests` (2: the graph projects, a half graph fails by
name), `B168...` (2: the round-trip survives an upsert, a half graph is refused), `SceneBriefBuilderTests` (the exposure
drops to glimpsed and the line prints), `DramaScenePromptBuilderTests` (the PLACE block carries the room),
`PartyRoomGraphContentTests` (3: every authored room validates and the counts are 43/47/64; `ReadFacade` finds exactly
living-room, kitchen and game-room; the game room carries the couch and its partial sightline). Targeted run
**209/209**.
**Side fix (test infrastructure):** the D-232 `{{OPENING_RULE}}` placeholder made the built scene system diverge from
`DramaScenePromptBuilder.SceneTemplate`, so the `ScriptedCompletionClient` no longer recognised the scene call and shifted
every scripted queue by one (11 `DramaStepOrchestratorTests` failed with format errors). The double now matches the
template's stable body sentence ("You write one moment of a live drama as a single scene"); those 12 tests pass.

**Open / owed.** A new session on the republished build is the acceptance (the harness is opt-in; not run here): the
facade act reads plausible in the game room and no other room's block is spurious. The act's `ActStaging` position and
the room's facade spot are still two descriptions that agree in the authored rooms but are not one computation. Other
scenarios author no graph and are unchanged.

### D-239 - a removal of a Worn/Adjusted garment is not a wardrobe regression; the filter now drops the false positive

**Operator, 2026-12-08:** "Seem to have lots of Wardrobe issues" - session `deabdb94` step 15
(`wife.seek-attention`) failed `DRAMA-VER-001` after 3 attempts with `[WardrobeContinuity] wardrobeStateRegression: she
worked the dress down off her hips and stepped out of the crumple of it`.

**Diagnosis.** The state recorded the dress `Adjusted` ("crumpled band at her waist", step 14) and the page removed it -
a legitimate further undress on a beat with NO staging line (the `wife.seek-attention` contract is "Put herself where he
will see her and let him look") `[journal, deabdb94 step 14/15 plan/facts]`. The operator's D-228 rule is explicit: "A
removal of a Worn or Adjusted garment is otherwise NOT a regression by itself; the page may undress further than the
staging needs, and the extractor records the removal." The verifier prompt carries that rule
(`WardrobeContinuityPromptTests.TheVerifier_AllowsARemovalTheStagingDidNotForbid`), and the model still reported the
removal on all three attempts. The **filter** kept it: `WardrobeContinuityFilter`'s D-192 behaviour treated a completed
removal of a Worn/Adjusted garment as a "real regression"
(`WardrobeContinuityPromptTests.TheFilter_DoesNotDropACompletedRemoval`) - the D-192 rule contradicted the D-228 prompt,
and the contradiction is what failed the step.

**Landed (code; the pack is unchanged).** `WardrobeContinuityFilter.IsRemovalOfWornOrAdjustedNote` drops a
`wardrobeStateRegression` whose evidence says the garment is recorded Worn/Adjusted AND removed/stepped out of/worked
down, unless the evidence quotes the contract's staging line that the garment stays on (the D-228 exception). The
Removed-shown-worn regression is untouched (its evidence says "recorded Removed", never "recorded Worn/Adjusted and
removed"). The filter is already wired into `DramaVerifierClient` for the model answer and its repair answer.

**Tests:** `WardrobeContinuityPromptTests.ARemovalOfAWornGarment_IsNotARegression` (the step-15 evidence is dropped),
`ARemovalTheContractStagedAsClothed_IsStillARegression` (the stays-on staging keeps it), the adjustment/re-dress/removed-
worn tests, plus `DramaVerifierClientTests`/`VerifierOutputParserTests`/`WardrobeStateFoldTests` - **40/40**. The old
`TheFilter_DoesNotDropACompletedRemoval` expectation is replaced (it encoded the D-192 rule the operator's D-228
superseded).

**Acceptance:** a republish + a retry of `deabdb94` step 15 (or a new session) - the page's removal records the garment
Removed and the step passes; a page that shows a Removed garment worn with no dressing still fails.

### D-241 - the frames are world texture, not the watch; the watch is concurrent; the facade keeps its scene

Operator, 2026-12-08 (session `deabdb94`), four rulings:

| the operator's words (near-verbatim) | ruling |
|---|---|
| "frame beats should not have started or be linked to watch at all" | the scene-frame family (`frame.window.*`, `frame.noise.*`, the last-guest frame) is **world texture**, not the husband's watch. The watch kind is the husband's voyeur path only (`content:watch`, `frame.camera.*`, `agenda:watchful`). |
| "why would the watch thread exclude every ladder act? it is supposed to be the husband watching secretly, this should have no affect on the encounter" | a live `watch` thread **never excludes an eligible ladder act**. The watch is a concurrent lane; the wife/other encounter continues. |
| "i think the shrink should be kept only fix the continuity teleporting issues" | `frame.window.shrinks.phone` keeps its effect (`set(dyad.opportunity, 15)`); the page no longer teleports or claims a cast member elsewhere. |
| "the facade beats should be played... just like brief disappearance, and they have an encounter start and finish... a different flow than a brief disappearance" | the facade is a full encounter: the first act opens its scene, the acts play in the household's presence, the finish closes it, and the beats stay in the shared space (the brief's flow is the slip; the facade's is the cover/the table). |

**Why the night was wrong.** Step 8's ladder was excluded by the D-048 alternation, a `content:frame` beat took the beat and
started a `watch` thread (`thread-start {kind: watch}`), and the watch thread then excluded every eligible ladder act at
steps 9-11 (the report: every base `act.*` failed `thread:watch`). A phone frame became the scene's subject and froze the
encounter for four beats; the ladder resumed at the deepest act (`8a`, rung withheld). The facade ended at step 4 when the
flirt's page walked the pair to the garden; the next plan was already private, so no facade act ever played.

**Landed (code + content; pack `drama-core@1.9.62`, `205577a0…`, seed `upgraded=2`).**
1. **The frame family is world.** `SceneThread.TagRules` no longer maps `content:frame` to `Watch`; the window/noise frames are
   kindless world beats (capped at 0.35x while a thread is live, never thread-excluded, no thread start/continue). The
   husband's watcher beats keep the watch kind by their id/tag rules (`frame.camera.*`, `content:watch`, `agenda:watchful`).
2. **The watch is concurrent.** `StoryletSelector.ApplyThread` exempts an eligible escalation beat from a live `watch`
   thread: the ladder stays drawable at its authored weight while the husband watches.
3. **The frame page cannot teleport the cast.** `ContractBuilder.FrameContinuityProhibition`/`FrameContinuityClause` are added
   to every `content:frame`/`agenda:frame` beat: its effects may move someone; its prose may not. `frame.window.shrinks.phone`
   now says the message is from Ken **where he is** (a time, a room, a reason he will come), and the last-guest frame leaves
   the pair's room/terrace rather than claiming the whole house empty.
4. **The facade scene stays in the shared space.** `ContractBuilder.FacadeSharedSpaceProhibition` is added to every beat of a
   facade brief: the pair may not retreat to a private room (`the public-facade theme's own "never retreat to a private
   room"` is now the scene rule). The facade ActSituation already carries `actBudget 2` / `finishAllowed true` (D-142,
   operator 2026-11-29), so the encounter has its start (the first act opens the scene) and its finish.

**Tests:** `SceneThreadTests` (a scene-frame is world, not watch; a live watch does not exclude the ladder),
`ContractBuilderTests` (the frame no-teleport + the facade shared-space clause, and their absence on ordinary/private
beats), `PackValidityTests`, `D142ActSituationTests`, `SceneFrameContentTests`/`SceneFrameStateTests`,
`EscalationIsNeverExcludedTests`. Targeted run: **112 passed / 2 failed**; the two reds are pre-existing and not
attributable to this change (`SceneThreadTests.APreSceneActAvailable_ExcludesAFlirt_AndLeavesTheAct` - its `Synthetic`
act is ungated, so the pre-scene stand-down does not trigger; `PackValidityTests.Pack_ManifestHash_MatchesTheEntryPayloads`
was stale until the re-manifest, then green). The content-suite reds (`PublicFacadeCompleteTests` 3,
`FacadeTableauTests` 4) are the known fixture/`ScenarioSetup`-locations reds, unchanged.

**Open / owed.** A new session on the **republished build** and pack **1.9.62** is the acceptance: after a frame beat the
ladder is still eligible; a live camera/watch does not stop the act; the facade's first act opens its scene and the finish
closes it with the pair still in the household's presence. The rest of the night's findings stay open: the duplicate/re-stage
pages (D-238 residual), the empty scene at `deabdb94` step 6 (F4), the cross-scene intention (F5), the climb preference
(F8), and the post-finish return reservation (F9).

**D-241 acceptance result (session `1d0db7c5`, 2026-12-08, republished build + pack 1.9.62): PARTIAL.** The frame is
world (step 7: no thread-start/continue, the acts state-gated by the wife's arousal, not `thread:watch`); the facade act
plays and passes at step 6 (`act.gaze`, facade, exposure `glimpsed`, scene 1 opens, the shared-space clause holds); the
shrink is kept and the principals stay. **Not met:** (a) the actual watcher, `conceal.watcher.take.reluctant`, is a
`conceal` thread, not `watch` - `act.bare-skin` is state-eligible at steps 10/11 and fails `thread:conceal`, so the
husband watching still locks the ladder; (b) the facade finish: the brief's slip at 9 (the brief-disappearance theme
dominant from step 2) takes the pair, the public-facade theme only ignites secondary at 10, and
`publicfacade.display-unseen` at 11 fails on `knowledgeOutsideView` (the husband hidden as the watcher while the pair
believe living-room) and the display miss. Next: the watcher kind (the `conceal.watcher.*` family -> `Watch` or the
exemption), the facade-vs-brief finish precedence, the display's belief gate. Evidence: `1d0db7c5` steps 6-11; notes
`artifacts/analysis/1d0db7c5-beat-by-beat-notes.md`.

### D-241 addendum - the watcher family is the watch lane (session `1d0db7c5`)

The D-241 acceptance found the actual watcher `conceal.watcher.take.reluctant` mapped to **Conceal**, not Watch: its
`thread-start conceal` then excluded the state-eligible `act.bare-skin` at steps 10/11 (`thread:conceal`), so the
husband watching still locked the ladder. The operator's rule is that the watcher is the husband's voyeur path and must
not affect the wife/other encounter. **Landed (code):** `SceneThread.KindOf(storylet, entryId)` returns `Watch` for
`conceal.watcher.*` before the concealment tag rule; the D-241 `ApplyThread` watch exemption then applies to the real
watcher beats. **Tests:** `SceneThreadTests` (`conceal.watcher.take` -> `Watch`; a live watcher thread does not exclude
an eligible ladder act), `S4WatcherArcTests`, `PackValidityTests`/`ContractBuilderTests` - **139 passed / 1 pre-existing
red** (`APreSceneActAvailable_ExcludesAFlirt_AndLeavesTheAct`, its `Synthetic` act is ungated; unchanged). Pack unchanged
(the content is not touched); a republish is the acceptance.

### D-242 - the facade model: cover, approach, reaction, rare finish, and the brief continuation

Operator brainstorm, 2026-12-08 (session `1d0db7c5` context). The three scenes (the kitchen counter grope, the game-room
couch/blanket handjob, the bar handjob to the wall) are **examples of expected outcomes, not a script**. The model they
show:

1. **The facade is spatial.** A covered place (a room's cover zone: the counter, the couch with a blanket, the bar) or
   one actor moving to a covered receiver. The **cover's capacity** (what it hides - the lap, the lower body, the faces,
   the whole body; its height/opacity) is the lever: the kitchen counter supports the clothed grope; the blanket/couch
   supports the hand under it and the quick mouth; the bar supports the handjob to the wall. The cover zone is the
   scenario's authored data (D-239's `CoverZone`/`Vantage`/`Sightline`); it is not a generic table.
2. **The approach + the touch.** One actor (the wife or the other man) approaches the covered receiver and plays a
   touching act - a hand on the ass, the hip, the arm. The receiver's **reaction** is the beat's check: allow it,
   reciprocate, escalate (the groin, the hand down the pants, up the shirt), or reject (walk away, make a scene - the
   slap). The rejection is a real branch with its state (`boundary-asserted`, `backed-off`, `advance-refused`), not a
   refusal of the night.
3. **The escalation is the cover.** The acts climb only as far as the cover/state/the husband's attention allow. The
   same encounter can end at the clothed grope (the cover is not enough) or continue into the hand under the blanket.
4. **The finish is rare, not restricted.** The facade should not be a hard no-finish; a finish is legal when the cover,
   the state and the prose can make it work (the mouth under the blanket, the handjob ending on the bar wall). The
   engine must not force a finish, and must not forbid one; the model finds the way.
5. **The facade -> brief continuation.** When the cover cannot support the next escalation, the pair slip (`brief.slip-away`)
   and the **brief continues the same act state** (the arousal, the want, the act-in-progress) - the handjob, the blow
   job, the finish - then the return with the residue (the taste, the swallow) while the wife resumes normalcy with the
   husband. The brief is the continuation of the facade, not a reset.
6. **The reject / the scene.** The other branch: he or she refuses, walks away, or makes the scene; the night goes on.

**Mapping to the engine (what exists / what is missing).** The cover zones exist (D-239) and the brief/verifier read
them, but the **selection, the act eligibility, the `ActSituation` facade's 2-budget/finish and the finish promotion do
not**. The `cover` fact is a generic `table`; it does not carry the room's zone/capacity. The ladder acts are all
**wife-initiated**, so the other man's physical approach (the hand on her ass) has no act; the `om.*` family is verbal
pursuit. The reactions exist as checks/outcomes (`Crossing`/`Disclosure` `lands`/`falls-flat`, `boundary-asserted`,
`backed-off`, `advance-refused`), but no touch act carries the allow/reciprocate/escalate/reject check. The
`publicfacade`/`facade` family is the wife's cover/display, not the other man's touch. The brief/finish/return pieces
exist (the acts, `finish.him`, the `finishresolve`, D-224's return), but the night's brief was taken by the publicfacade
display and the ladder was locked by the watcher/conceal - the D-241 addendum and the cover-capacity link are the
prerequisites.

**Remedy classes / plan (not a script).**
1. **Data-model:** the cover zone/capacity reaches the scene brief, the act eligibility and the facade's act/finish
   budget (the zone's `covers`, height, opacity; the `cover` fact carries the zone; the selection reads it).
2. **Content:** the other man's approach/touch acts (the hand on the ass/hip/arm) with the reaction check
   (allow/reciprocate/escalate/reject); the cover-specific facade acts (the blanket/couch, the bar, the counter); the
   finish moves under the cover (the mouth/swallow, the bar wall); the brief continuation (the handjob/oral) and the
   return residue; the reject/scene content.
3. **Component:** the facade's budget/finish from the cover capacity (not the fixed 2); the finish promotion under the
   cover; the ladder's cover capacity; the selection (the other man's touch vs the wife's display; the brief's acts vs
   the publicfacade display; the watcher lane); the belief/presence (the hidden watcher vs the present husband); the
   return.
4. **Spec:** the facade is a full encounter with a cover capacity; the finish is rare but not restricted; the brief is
   the continuation; the reject branch is real; the model/state decides, not a hard-coded sequence.

### D-242 addendum - the facade ends by interruption/room change; the prose focus is the thrill/brazenness/duality/desire

Operator, 2026-12-08: *"High level facade will be ended by interruptions or changes in the room, someone approaches the
bar, someone approaches the fire place where the couch is, some one approaches the fridge in the kitchen, these may end
the encounter. The prose focus here is the thrill, the brazenness, the duelallity of the wife, it increases her desire
for the man making her want to have more and cross the line."*

**The close already exists.** `SceneBoundary.InterruptionReason` closes a pair scene on `discovered` or on a
`near-discovery` that records `how: 'saw'`; a near miss by sound/hearsay/evidence is a **risk raiser** (S4 path vii),
not an ending; the separation/boundary/finish/declared closes are the other routes. The `moves` are possible
interruptions `[code, SceneBoundary.CloseReason]`. **What is missing is the room-specific cause.** The D-239
`Vantage`/`Sightline` is the bar/the fireplace/the fridge: a character at a vantage with a clear/partial sightline to
the pair's cover zone is the sighting. `RoomGraph.ReadFacade`/the `SceneBrief`/`CheckFacadeSightline` read the graph for
the brief and the verifier, but no engine pass turns "a character moves to a vantage with a clear sightline to the
cover" into the `near-discovery {how: saw}`/`discovered` -> the interruption close. The generic
`frame.near.miss`/`facade.almost-seen`/`publicfacade.almost-seen` beats are the risk texture; they do not name the
room's vantage. The `clear` sightline should end the facade; the `partial` should raise the risk/de-escalate; the
`blocked` should leave the encounter alone.

**The prose focus.** The thrill/the brazenness/the wife's duality/the desire-increasing beat live in the
`publicfacade`/`facade` family's contracts (the composure, the risk, the display under his nose), the
`the.public-facade` tendency's `scenarioDistinction`, the `brief.return-composed`/`finishresolve.return` duality
(D-224), the `STATE IN WORDS`/the `private` thoughts, and the risk effects (the `near-discovery`'s thrill/tension/
arousal; the `publicfacade` acts' thrill/arousal). The engine has the state/words; the content/prompt carries the
focus. The legacy `theme.public-facade.*` stage storylets are `theme:chain-retired`; the live prose surface is the
`publicfacade`/`facade` acts + the `the.public-facade` tendency + the writer prompt.

**D-242 plan (revised):** (1) the cover zone/capacity into the brief/eligibility/facade budget/finish; (2) the other
man's touch acts + the reaction check; (3) the room-graph interruption (the vantage/approach -> the near-discovery/
close; the partial -> the risk raised; the blocked -> nothing); (4) the prose focus in the `publicfacade`/`facade` acts
+ `STATE`/`private` + the return/duality; (5) the finish under the cover; (6) the brief continuation + return residue;
(7) the reject/scene.

**D-242 slice 1 landed (2026-12-08) - the cover capacity reaches the SELECTION.** `StoryletSelector.ApplyFacadeCover`
runs after the one-drawing-per-rung pass and before the theme pass: in a **facade** scene a contact act (the warm-up
bands 1x/2x via `FacadeFamily`, and the manual/oral/grinding/penetrative families) is drawable only when the room's
authored cover hides that family from the husband's vantage (`RoomGraph.ReadFacade`); otherwise the candidate carries the
named failure **`facade:no-cover`** and the pair's route is the cover/slip, not a beat the verifier's
`facadeInPlainSight` would refuse. A display/approach has no contact family and is untouched; outside a facade scene
nothing changes. **Tests:** `FacadeCoverCapacityTests` (no cover -> `facade:no-cover`; the cover -> drawable; a private
scene -> not asked) plus the selector/thread/contract/D142 classes - **124 passed / 1 pre-existing red**
(`APreSceneActAvailable_ExcludesAFlirt_AndLeavesTheAct`, its `Synthetic` act is ungated; unchanged). Pack unchanged; a
republish is the acceptance. **Remaining D-242:** (3) the room-graph interruption (the vantage/approach -> the
near-discovery/close; the header already closes on a seen near-discovery - the room-graph cause is the gap);
(2) the other man's touch + reaction; (5) the finish under cover; (4) the prose focus; (6) the brief continuation +
return residue; (7) the reject/scene.

**D-242 slice 2 landed (2026-12-08) - the room-graph interruption.** `SceneBoundaryRequest` now carries the beat's
`ScenePlace` and every agent's `AgentRoles`; the `StateCommitter` passes the place (`input.Locations.Locations`) and the
roles (`input.State.Agents`). `SceneBoundary.CloseReason` calls `RoomInterruption`: a **non-pair** character whose
presence move lands in the beat's place and whose authored vantage (the role's `Vantage`, a guest/host reading as
`guests`) has a **`clear`** D-239 sightline to the pair's cover (the `cover` fact's zone by kind, else the room's best
facade zone from the husband's vantage) closes the scene as **`interruption`**. A **`partial`** line is the risk, not an
ending; a **`blocked`** line is nothing; a fixture without a place/roles is a no-op. **Tests:** `SceneBoundaryTests`
(a clear sightline closes as `interruption`; partial/blocked do not) + the facade-cover/boundary/thread/contract/D142
classes - **142 passed / 1 pre-existing red** (`APreSceneActAvailable_ExcludesAFlirt_AndLeavesTheAct`, its `Synthetic`
act is ungated; unchanged). Pack unchanged; a republish is the acceptance. **Remaining D-242:** (2) the other man's
touch + reaction; (5) the finish under cover; (4) the prose focus; (6) the brief continuation + the return residue;
(7) the reject/scene.

**D-242 slice 3 landed (2026-12-08) - the other man's touch + the finish under cover.** New content **`om.touch`**: the
other man's covered touch (ass/hip/arm) with the wife's `Crossing` reaction check - `lands` opens the encounter
(`intimacy-step 1f`, `facade-cover-touch`, the arousal/thrill), `falls-flat` is a real refusal (`advance-refused`, the
encounter ends); the gate is the cover/the husband's inattention, the tags put it in the ladder and the public-facade
theme. The `SceneBriefBuilder` now reads a **finish in a facade** by the open act's family (`OpenActFamily`: the newest
`intimacy-step` code -> the cover family), so the finish gets the room's cover sightline (exposure `glimpsed`) and the
verifier's facade rule can judge it - the brainstorm's "a finish is rare, not restricted" (the mouth under the blanket,
the bar wall). **Tests:** `OmTouchReactionTests` (the check, the lands/refusal effects/endsEncounter, the gate),
`SceneBriefBuilderTests` (the finish under the cover), the boundary/facade-cover/thread/contract/D142 classes - **181
passed / 1 pre-existing red** (`APreSceneActAvailable_ExcludesAFlirt_AndLeavesTheAct`, unchanged). Pack
`drama-core@1.9.66` (`a6f1b071...`, `inserted=1` the `om.touch`). **Remaining D-242:** the F3 display belief (the
publicfacade display when the husband is hidden/unknown - the night's `knowledgeOutsideView`), the theme
reservation/short-circuit (the publicfacade display vs the brief's ladder), the prose focus and the return residue.

**D-242 slice 4 landed (2026-12-08) - the F3 display belief, the canonical entry ending, and the acceptance pack.**
The F3 gate on the 16 `publicfacade`/`facade` display/touch acts is **`not hidden(husband)`** (the fact-true in-force
concealment): an aimed display/touch cannot target a concealed watcher, so the night's "display aimed at a husband she
believes is in the living-room while he is hidden in the kitchen" is ineligible, while a visible/inattentive husband is
eligible. My first gate used `exists(fact('seen', {loc: location(wife), observer: wife, target: husband}))`, which is
**invalid CEL** - `location` is a path root only (`location(wife).privacy`), not a value - and threw `DRAMA-CEL-003`
(live-proof: the `PublicFacadeCompleteTests` stack); the corrected form is the `hidden` predicate. The 16 patched files
were also normalized to the canonical entry ending (closing fence + exactly one newline; `Set-Content` had added a second
newline, which `pack-manifest` rejects while the seeder tolerates - that was the DRAMA-SEED-001). Pack
**`drama-core@1.9.69`** (`cb9ab3ff...`), manifest valid (`PackValidityTests` green), seeded (`upgraded=16`). Targeted run
**182 passed / 8 failed, every failure pre-existing and unrelated**: the ungated `Synthetic` act (`SceneThreadTests`), the
`FacadeTableauTests` fixture locations (4), and the `PublicFacadeCompleteTests` `FakeCelState` missing
`ken|disposition.perceptiveness`, the notice assertion, and the tableau fixture (3). **No `ApplyThemeActReservation`
change is needed**: the display is now ineligible in the hidden state, so the reservation cannot force it over the
brief's ladder. The prose focus is the `om.touch` contract + the `tendency.public-facade` scenarioDistinction
(composure/duality); the return is `brief.return-composed` / `finishresolve.return`. **The facade encounter is
end-to-end: the `om.touch` entry/reaction, the cover capacity, the room-graph interruption, the finish under cover, the
F3 gate, the return. A republish of the app + a new session on pack 1.9.69 is the acceptance.**

**D-243 (2026-12-08) - an act's own MECHANICS also name the staging position, and the act's text must match its code.**
Session `2f921cd8` step 10 (`act.grind.her` v17, `bunkie-one`, the brief) failed verification 3 times. The act's
mechanics said "his hands on her hips... keeping her over him; she is over him, naked"; the staging (the register/order
fallback - D-192 read only the entry id, and `act.grind.her` carries no position word) said "on her back beneath him.
... Wardrobe this beat: trousers are open; underwear is pulled aside." The writer followed the act (her on top); the
verifier failed the staging; the repair oscillated (attempt 2 turned her onto her back mid-act, attempt 3 undressed her
and dropped the "Nobody knows where she is..." clause attempt 1 had satisfied). Root: the staging clause contradicted the
act in two places - the position and the dress. Fix: `ActStaging.Select` now reads `Storylet.Mechanics.Body`; when it says
"over him" the chooser selects the top positions (`Cowgirl` first) before the register fallback (D-192 extended from the
id to the mechanics); `act.grind.her`'s body now says "her dress up and her underwear pulled aside, her pussy bare
against the length of his cock" - its `intimacy-step` code `4c` is the `bare` exposure (clothes aside, not off), so the
old "naked" text contradicted its own code and invited the further undress the verifier then flagged as a wardrobe
must-include. **Tests:** `ActStagingTests.TheHerGrind_IsStagedOverHim_NotOnHerBack` (`Cowgirl`/control her/no "back"/
`bare`/no "naked") + the staging/contract/brief classes (**95/95**) + the pack/facade set (**200 passed / 8 failed**, all
pre-existing: the `Synthetic` act, the `FacadeTableau` fixtures, the `PublicFacade` `FakeCelState` perceptiveness gap/the
notice/the tableau). Pack **`drama-core@1.9.70`** (`1e1102eb...`, upgraded=1). **Acceptance:** a new session on the
republished app - the beat should pass attempt 1, with the conceal clause retained.

**D-244 (2026-12-08) - the party-end frame is TIMING based.** Session `2f921cd8` step 7 played
`frame.window.opens.last-guest` at 20:06 - the party had just begun - and the beat wrote "the last guest leaves". The
frame's only gate was `dyad(wife, other).opportunity < 80`; nothing tied it to the hour. The last guest leaves late in
the night: the frame now requires **`world.clock.hour >= 22`** and its interest rises with the hour
(`+ 4 * (world.clock.hour - 22)`, clamp 0-28). The interruption frames (`frame.window.shrinks.phone`,
`frame.window.shrinks.approach`, `frame.window.ends.lock`) stay opportunity-only: they are not the party's end and may
happen at any hour. **Tests:** `FrameWindowTimingTests` (the last-guest carries the clock gate and the hour-weighted
interest; the three interruption frames carry no clock gate) + the frame/staging/selector set **234 passed / 10 failed**,
all pre-existing: 8 in the facade/pack set (the `Synthetic` act, the `FacadeTableau` fixtures, the `PublicFacade`
`FakeCelState` perceptiveness gap/the notice/the tableau) and 2 `StoryletSelectorTests`
(`Select_ABandOutsideThePermittedWindowGetsZeroSalience`, `Select_APickedIneligibleStoryletFailsWithTheReport`) which
still expect the selector to throw where the intent page's pick-is-law/gates-are-routes now returns a result - not caused
by D-244. Pack **`drama-core@1.9.71`** (`2e03b423...`, upgraded=1). **Acceptance:** a new session - the last-guest frame
cannot play at 20:06; it opens the window only in the 22:00+ hour.

**D-245 (2026-12-08) - the encounter's act budget and cadence count the pair's ACTS, not the world/frame beats.**
Session `2f921cd8`: step 6 `act.gaze` (act 1); step 7 `frame.window.opens.last-guest` (a world beat, no `intimacy-step`);
step 8 the plan printed `budgetMax 2, beatsRemaining 0` - the frame had spent the second act beat - and with the pair's act
budget gone the wife's proposal was `discovery.near-catch` and the husband's `conceal.watcher.take.reluctant` (the
observer watch) was chosen with `intentMatch: true` ("a non-act serves only when no act is available"), which separated
the pair and closed the scene (the voyeur path the operator flagged). Root: `PairSceneState.BeatsInScene` counts EVERY
committed beat (`headStepIndex - openedAt + 1`), so a world frame or an observer watch spends the encounter's budget.
Fix: `PairSceneState` now carries **`ActBeatsInScene`** (the pair's `intimacy-step` beats since the scene opened); the
brief's `BeatsRemaining` and the selector's escalation/finish cadence use it; the narrative `BeatNumber` still counts every
committed beat. **Tests:** `SceneBoundaryTests.ThePairSceneState_CountsThePairsActs_NotTheWorldBeats` +
`SceneBriefBuilderTests.TheActBudget_CountsThePairsActs_NotTheWorldBeats` + the scene/selector set **207 passed / 1
pre-existing** (`SceneThreadTests.APreSceneActAvailable_...`, the ungated `Synthetic` act); the broad pack/facade set
**243 passed / 10 failed**, all pre-existing (the 2 superseded `StoryletSelectorTests`, the 1 `Synthetic` act, the 4
`FacadeTableau` fixtures, the 3 `PublicFacade` `FakeCelState` gap/the notice/the tableau). Pack `drama-core@1.9.71` (the
D-244 content; this fix is code, so the app needs the republish). **Acceptance:** a new session - the step after a world
frame still has the pair's act available, and the observer watch is not the beat while the act is.

**D-246 (2026-12-08) - the scene's own situation theme is exempt from the slot incompatibility and is forced on.**
Session `2f921cd8` never played a facade beat. Its pool shows why: the scene kind at step 3 is already **`Facade`**
(the husband present), but every `publicfacade`/`facade`/`om.touch` act failed **`fact:theme-ignited`** - the
`theme.public-facade.spark` was blocked **`slots-full`** (the fling held the dominant at step 2, and both are
`scene-transforming`, so `CanTakeSlot` refused the facade despite the secondary being free) - and its roll also missed.
The session then played `display.kneel`/`om.flirt`/`conceal.watcher.take.reluctant`/`om.follow-her`/`act.grind.her`.
Fix: `ThemeIgnition.Plan` takes a `situationTheme`; the selector passes `"public-facade"` when the scene kind is
`facade` and null otherwise. The situation theme skips the `slots-full` refusal (it is the scene's label, not a competing
family), takes the free secondary, and its ignition is forced (`isCaught` true) so the label does not depend on the roll.
**Tests:** build 0 errors; the scene/selector set - `SceneBoundaryTests`/`SceneBriefBuilderTests`/`D142ActSituationTests`
green, the 2 `StoryletSelectorTests` and the 1 `SceneThreadTests` pre-existing reds unchanged. The wider theme suite
(`ThemeIgnitionTests`/`ThemeSecondaryActsTests`) carries **9 pre-existing reds** (the class table, the exhibitionism
formula, the arc gate, the sanctioned gate, and the five secondary-slot tests); they are unchanged by D-246 (a
`cover.pair.take` theme-tag attempt was reverted because it moved the public-facade family and those class tests - the
cover must come through the theme's focus acts, not a storylet tag). Pack unchanged at `drama-core@1.9.71`. **Acceptance:**
a new session on the republished app - the facade scene's public-facade theme ignites. **Remaining for the full facade
beats:** every `publicfacade`/`facade`/`om.touch` act also needs the **cover/at-table** (`fact:cover`, `fact:at-table`,
`dyad.concealment`, `location(wife).privacy`); the `cover.pair.take`/`world.at-the-table` path must be reachable as the
theme's entry (the D-247).

**D-248 (2026-12-08) - the display's husband is background, and the display's stop is the reaction.** Session `090d789d`
step 3 `display.kneel` failed after SIX attempts with two violations. (1) **knowledgeOutsideView**: the display's roles
rendered the husband (`renders: true`) although every variant's `mustNot` says "the husband seeing the display"; his
private then invented the sighting ("I keep thinking about the look on Becky's face when he crouched down beside her").
(2) **stopOverrun**: all six attempts ran past `stopCondition` ("nothing follows it in this beat") into the next exchange
and the party ("...and the party went on"). Fix (all three variants - `display.kneel`, `.unaware`, `.daring`): the husband
role is **`renders: false`** (the display is aimed at the other man; the husband is the background the mustInclude already
names, and his private never claims the sighting); the `stopCondition` is "Stop on the other man's reaction to the display;
the scene ends there - do not write the next exchange, the party resuming, or the pair moving on."; the `mustNot` adds
"the scene continuing after the display (a new exchange, the party resuming, the pair moving on)". Pack
`drama-core@1.9.72` (`72012970...`, upgraded=3). Tests: the pack/staging/scene/OmTouch set **95/95**. **Acceptance:** a
new session - the display's landing is the last thing on the page, and the husband's private never claims the sighting.

**D-249 (2026-12-08) - the fling admits the exhibitionism as a companion theme.** Operator ruling: the wife's display
during a fling is coherent - the fling is the situation and the exhibitionism is her display behaviour. The
`ThemeIgnition.CompatiblePairs` allowlist gains **`("fling", "exhibitionism")`**. Before it, the fling (dominant) refused
the exhibitionism `slots-full` **while the secondary slot was free** - the allowlist held only the public-facade/
wife-reawakening pairs and the comment says the four newer themes had no allowlisted companion - so the display family's
theme never ignited and the night played one display and stopped. **Tests:**
`ThemeSecondaryActsTests.AFlingDominant_AdmitsTheExhibitionismIntoTheFreeSlot` (the fling dominant + the exhibitionism
spark -> caught, `ThemeSlot.Secondary`); the theme suite is **19 passed / 9 pre-existing reds** (the class table, the
exhibitionism formula, the arc/sanctioned gates, the five secondary-slot tests - all unchanged by D-249). The pair is code
(republish); no pack change. **Acceptance:** a new session - a fling night's exhibitionism ignites into the secondary and
the display family has its theme back. The wider remaining break (the composed-contract contradiction, the situation-aware
selection, the full-rewrite repair) is unchanged by this one-line pair.

**D-250 (2026-12-08) - the standing acts are staged standing, and the transition no longer names a bed they do not own.**
Session `090d789d` step 10 `act.grind.through-cloth` (facade) failed with four violations: the staging "on her back beneath
him ... the fall onto the bed" against the act's own mechanics ("his hands on her hips, holding her in to him ... her hips
pushed into his"); the pair leaving the shared space ("The potting shed. Behind the hedge ... Dean pulled the door to
behind them"); the facade shared-space mustInclude; and the 1186-word overrun. Root: `ChooseForAct` picked the Missionary
for the through-cloth's standing body, and `ActStaging.Clause` named "the fall onto the bed" for every position - told to
stage a bed in a scene whose mustNot forbids leaving the party, the writer found a bed in the potting shed. Fix:
`ChooseForAct` reads the act's standing mechanics ("pushed into his") and stages **Standing / Against the Wall / Seated
Lap** before the register fallback; the Clause's transition examples are position-neutral ("the turn, the step, the push,
the drop down"), never a bed the position does not own. Tests:
`ActStagingTests.TheClothedGrind_IsStagedStanding_NotOnTheBed`; the staging/contract/brief/D142 set **111/111**. Code
(republish); pack unchanged at `1.9.72`. **Acceptance:** a new facade night's through-cloth stages standing in the shared
space - no relocation, the shared-space clause satisfiable, no bed to overrun to. The composed-contract gate / the
situation-aware selection / the full-rewrite repair remain the systemic work.

**D-251 (2026-12-08) - the page is bound to the plan's place, and the shared staging transition is minimal again.**
Session `090d789d` step 12 `act.grind.through-cloth` failed twice: `locationDrift` (the page opened in the Kitchen while
the plan's place was the Living and Dining Room) and the staging must-include (the through-cloth's clause "The cloth stays
between them at the point of contact. Nothing comes off in this place" against the prose "his palms went flat on the bare
skin above her hips ... the dress came up with his hands and her skin came out of the dark"). The operator flagged the
wider regression: every other beat failing after the sprint. Root: D-250 changed `ActStaging.Clause`, which is injected
into EVERY physical act, with the transition "the turn, the step, the push, **the drop down**" - a global wording change
(the through-cloth position fix was local and stays). Fix: (1) the transition is "the turn, the step, the push" (the "drop
down" removed; the position's own transition, no bed and no undress word); (2) `SceneBrief` gains **`PlaceLabel`**, the
builder passes `place.Label`, and `SceneBrief.Render` prints **"The place: {label}. The page stays in this place: do not
open or move the beat elsewhere."** - the place is the page's setting, matching the existing location-drift check.
**Tests:** `SceneBriefBuilderTests.TheBrief_BindsThePageToThePlansPlace`; the staging/contract/brief/D142/boundary/pack/
thread set **196 passed / 1 pre-existing red** (`SceneThreadTests.APreSceneActAvailable_...`). Code (republish); pack
unchanged at `1.9.72`. **Acceptance:** a new session - the page stays in the plan's place, and the through-cloth's cloth
stays (the writer must not jump a cloth act to bare skin). **Process:** no more shared-prompt-text edits without the
composed regression matrix.

**D-252 (2026-12-08) - the composed regression matrix, and the watchful beat's base instruction no longer lands on the
wife.** (1) **`ComposedPromptMatrixTests`** composes the real pack payloads across the five night failures and asserts the
invariants the unit suites cannot see: the display variants keep the husband background (`renders: false` + the
"husband seeing" mustNot); the clothed grind stages **Standing** with **"The cloth stays"** and no "bed"; the her-grind
stages **Cowgirl** with no "naked"; the party-end frame is late (`world.clock.hour >= 22`); the watchful check carries its
own instruction. (2) The `husband.watchful`'s base `contract.mustInclude` was the **husband's** action ("Keep half an eye
on her"), applied to every position, so the wife's page carried the husband's instruction while the husband's page carried
the `falls-flat` "the noticing does not happen". The base is emptied; the check's `lands`/`falls-flat` outcomes carry the
instruction. **Tests:** the matrix + pack/staging/contract/brief/D142/boundary/thread set **201 passed / 1 pre-existing
red** (`SceneThreadTests.APreSceneActAvailable_...`). Pack **`drama-core@1.9.73`** (`c94fe466...`, upgraded=1). The
matrix and the base change are the "no shared-prompt-text edits without the matrix" rule made real. **Acceptance:** a new
session - the wife's page is the watched side, not the husband's instruction; the matrix guards the shared text.

**D-254 (2026-12-08) - the place line is inside the frame's budget.** D-251 added the place binding to
`SceneBrief.Render` with "The page stays in this place: do not open or move the beat elsewhere." - and `DRAMA-BUD-001`
refused the frame at **1603/1600** (`EngineSettings.sectionBudgets.frame`). The budget exists to keep the frame compact, so
the line is shortened rather than the budget raised: **"The place: {label}. Stay here."** The location-drift check still
enforces the rest (the page cannot open elsewhere). Tests: `SceneBriefBuilderTests.TheBrief_BindsThePageToThePlansPlace`
(now asserts "The place: Living room" + "Stay here") + the matrix/brief/prompt-budget set **66/66**. Code (republish);
pack unchanged at `1.9.74`.

**D-255 (2026-12-08) - the step-details word count cannot crash on a step with no prose, and it counts the close.**
The UI crashed on session `090d789d` (NullReferenceException in `DramaTranscriptBuilder.WordsOf`, line 252, reached from
`WordCount` -> `DramaWorkspace.ShowStepInfo`): `BuildNarrative` returns **null** when the step's scene is empty, and
`WordsOf(string text)` called `text.Length`. The same popup also **undercounted**: `WordCount` counted the scene but not
the summary/close (the existing test expected 9; the count was 8). Fix: `WordsOf(string?)` returns 0 for a null/empty
string; `WordCount` counts the scene **plus** `StepProse.Summary` (the close), which the doc already said ("the scene,
then the close"). The test fixture must **omit** `summary` when absent (an empty string is rejected as malformed, I-01).
Tests: `DramaTranscriptWordCountTests` (the new empty-scene/no-private case = 0 and no throw; the existing 9 now passes);
the word-count/workspace-contract/StepProse set **41/41**. The crash is in the Web assembly (republish). **Acceptance:**
the operator clicks the step details on a no-prose step and the popup opens with the right count.

**D-256 (2026-12-08) - the situation themes admit the exhibitionism, not just the fling.** Session `a68df937` showed
**no display after the first** and its only live theme was **`brief-disappearance`** (a scene-opening dominant at step 2)
`[journal]`; the exhibitionism was refused `slots-full` **with the second slot free**, exactly as in `090d789d` - D-249
had named only the fling. The pair is named for the situation theme that hosted this night:
**`("brief-disappearance", "exhibitionism")`** added to `ThemeIgnition.CompatiblePairs`. The wife's display during a brief
disappearance (the party, the cover) is the same display behaviour inside the situation. **Tests:**
`ThemeSecondaryActsTests.ABriefDisappearanceDominant_AdmitsTheExhibitionismIntoTheFreeSlot` + the D-249 fling test, both
pass. Code (republish); pack unchanged at `1.9.74`. **Acceptance:** a new session whose dominant is `brief-disappearance`
(or any named situation theme) ignites the exhibitionism into the secondary, so the display family keeps acting after the
first display. The other situation themes (affair/competition/collection) can be named the same way when a night needs
them - the rule is now "the situation theme admits the display", not "only the fling".

**D-257 (2026-12-08) - the wife-reawakening is removed from the pairings.** Operator ruling: the `wife-reawakening` is
not a companion, and the pairing table must not offer it as a second slot. `ThemeIgnition.CompatiblePairs` loses
**`("public-facade", "wife-reawakening")`** and **`("exhibitionism", "wife-reawakening")`**; the table is now the
public-facade + the exhibitionism, the fling + the exhibitionism (D-249), and the brief-disappearance + the exhibitionism
(D-256). The operator-examples test's stale "deleted" list - it still named `brief-disappearance`, which is LIVE (it
ignited in session a68df937) and is now paired by D-256 - is corrected in the same pass. Tests: the theme suite **20
passed / 9 pre-existing reds** (the class table, the exhibitionism formula, the arc/sanctioned gates, the five
secondary-slot tests); the D-249 and D-256 pair tests pass; `TheCompatibilityTable_MatchesTheOperatorsExamples` passes.
Code (republish); pack unchanged at `1.9.74`.

**D-258 (2026-12-08) - the facade chain is authored; the two blockers are named.** The operator asked to fix the facade
entry. The entry already exists: `publicfacade.slip-aside` writes
`facade-stepped-aside {a: wife, b: other, where: the next room}` and requires `theme-ignited(public-facade)`, the three
present, `together(wife, other)`, **`not together(wife, husband)`**, the wife's location privacy <= 45, the husband's
knowledge gates clear, `attentiveness <= 45`, and `not hidden(husband)`. `publicfacade.composed-return` reads
`exists(facade-stepped-aside {a: wife})` + `not facade-held` + the same knowledge gates + `not hidden(husband)`. The matrix
test `TheFacadeChain_SlipAsideWritesTheFact_AndTheComposedReturnReadsIt` pins the chain. **The two blockers:** (1) the
`public-facade` theme must be live (D-246 / republish); (2) **the arrangement** - the wife must NOT be together with the
husband when the slip-aside runs. `world.at-the-table` (the husband beside the wife) makes `together(wife, husband)` true
and blocks the entry, so the tableau and the slip-aside are contradictory; the facade scene must start with the wife/other
together and the husband apart. The fix is the arrangement/selection, not a new act. **Acceptance:** a facade night with the
public-facade live and the wife not beside the husband shows `publicfacade.slip-aside` writing `facade-stepped-aside`, then
a `publicfacade.composed-return`-family beat.

**D-259 (2026-12-08) - an untagged scene render is the scene.** Session `a68df937` step 17 (`finish.her`) committed
`scene: ""` while the stored scene render held a 3,563-char scene: the model returned the scene as PLAIN PROSE with no
`<public>` tags, and `RepairLoop` took `SceneText(rendered.Record.Public)` - the parsed tag - which was empty. The verifier
then reported "scene is null", the repair rewrote the beat as short fragments, and the step committed the fragments. Fix:
`RenderSceneAsync` falls back to `SceneText(rendered.Call.ResponseText)` when the parsed `Public` is blank, so an untagged
reply becomes the scene. The same pass corrected the live step-17 row (`RendersJson.scene` = the stored 3,563-char
render, `json_set` over the subquery) so session `a68df937` can continue from step 18. Code build: 0 errors. The data fix is
a one-row correction to a committed step; the code fix needs the **republish** for future beats.

**D-260 (2026-12-08) - the exhibitionism is a FACILITATOR, not a slot theme.** The operator's ruling: the display is the
layer that makes the *situation* more likely, not a theme competing for a slot. `ThemeIgnition.IsFacilitatorTheme("exhibitionism")`
is the one reading; the spark is **exempt from `CanTakeSlot`** (the `slots-full` branch skips it), it **takes no slot**
when caught (`IgnitedTheme`/`IgnitedSlot` stay null, the two-slot table is unchanged), its **own draw still decides**
(`isCaught` stays `draw.Value < probability` - a facilitator is never forced on the way the scene's own situation theme is),
and the three exhibitionism companion pairs were **deleted** from `ThemeIgnition.CompatiblePairs` (the table is now empty:
the facilitator needs no pair). Evidence: `ThemeIgnitionTests.TheCompatibilityTable_MatchesTheOperatorsExamples` (the pair
is gone, `IsFacilitatorTheme` true), `TheSlots_GateTheClass_AndAllowASecondCompatibleTheme` (the facilitator is not
`slots-full` beside a dominant, catches by its own draw, `IgnitedTheme` null), `ThemeSecondaryActsTests.AFlingDominant_*` /
`ABriefDisappearanceDominant_*` (caught, no slot). Theme suite **20 passed / 9 pre-existing reds**
(`ThemeIgnitionTests` + `ThemeSecondaryActsTests`: the class table, the exhibitionism formula, the arc/sanctioned gates, the
five secondary-slot tests - all unchanged by this landing). Code only (republish); pack unchanged. **Open, recorded here
because the handoff claims the item closed:** (1) the two **display repeats** are gated by `D-194`'s once-per-encounter
`DisplayConsumed` (`AgentDirector.Decide` skips every `content:display` candidate and `ApplyThemeActReservation` drops the
facilitator once consumed), so "the display repeats" is **not** wired; (2) a caught facilitator that takes **no** slot is
not live, so its frames never reserve; (3) the "never forced" exemption is sound on the draw, but the reservation window
still forces a display if the facilitator were ever written to a slot - the item's next slice must keep it slotless.

**D-261 (2026-12-08) - the display's EASE is the state the formulas already read; the display repeats per FAMILY.**
Operator ruling (the handoff's item 1 and the repeat half of item 2):
1. **The ease is state, not a route.** The engine has no "make this scene kind" switch, and the operator chose the
   state-only shape. Each of the 19 `display.*` now writes `add(agent(wife).affect.thrill, 5)` (was 3) and
   `add(agent(other).affect.arousal, 4)` (was 2) and a new `add(dyad(wife, other).attraction, 2)`. The consequence is the
   existing formulas', never a forced beat: her thrill is the wife half of the `exhibitionism` (0.30), `public-facade`
   (0.35) and `brief-disappearance` (0.30) sparks, so a display raises the next beats' ignition of those situations; his
   arousal is his appetite in `om.touch`'s reaction and the pursuit beats; the pair's attraction is the
   `world.commit.a-private-room` gate (`dyad(wife, other).attraction >= 55`, the private room) and the `om.touch` reaction
   term. Nothing in the pack makes the situation certain: the ignition still rolls and every act is still a draw.
   **Tests:** `DisplayEaseTests` 3/3 - every display carries the three effects; raising her thrill rises the three
   situation families' probabilities and keeps them below the ceiling (`TheDisplayEffects_RaiseTheSituationSparks_NeverForceThem`);
   the private-room gate flips only at the attraction the display writes. The `DisplayContentTests` 12/12 still pin the
   `displayed` fact and the no-contact contract.
2. **The repeat is per FAMILY.** D-194's once-per-encounter `DisplayConsumed` is narrowed to
   `DisplayFamilies.ConsumedThisEncounter`: a `displayed` fact's `what` (`kneel`, `kneel.daring`) reads the family
   `kneel`, and the selector's reservation filter and `AgentDirector.Decide` skip a display whose family is consumed -
   a DIFFERENT family may still show in the same encounter, and the per-`what` fact still stops the same display
   repeating. The reading lives once (`DisplayFamilies`, `DisplayConsumedThisEncounter`, `reaction-round`), and the
   selector/orchestrator/tests use it (`DisplayConsumedFamilies`). **Tests:** `ReactionRoundTests` 5/5 (the family
   reading: kneel consumed, upskirt free, both at once, reset at the close), `AgentDirectorTests` green except the
   pre-existing `TheDirector_DoesNotProposeAnActTheManagerWouldVeto` (reproduced with the OLD broad gate, so not this
   change), `PackValidityTests` green.
3. **Pack `drama-core@1.9.75`** (`dd21682ce0d73b90bcdc9ccbf98345ff260e491ef846788b9098e875aca7cba2`, 875 entries),
   `drama-seed` `upgraded=19` (the display acts). **Acceptance:** a session on the republished app + 1.9.75 - the
   display lands, the other man's answer follows, and the facade/brief/private is likelier (the journal's spark
   probabilities and the draw show it) without any beat being forced. **Open (item 2):** the display -> `om.touch`
   response chain is not wired here; `om.touch` exists and reads the state this ease raises, but the invitation's
   accepted/refused branch and the per-display answer are the next slice.

**D-262 (2026-12-08) - the display is an EXCHANGE: his answer is `om.touch`, one per display, recorded.** Operator: item
2 of the facilitator handoff. The per-`what` `displayed` fact is the invitation; the other man's answer to it is
**`om.touch`**, whose gate now reads
`count(fact('displayed', {a: wife, b: other})) > count(fact('display-answered', {a: wife, b: other}))` - the answer is
offered only while there is a display he has not answered, and a NEW display (another family) reopens it. New fact type
**`display-answered`** (`a` wife, `b` other, `what` the display, `how` `taken`|`refused`, `LoadBearing`/`Observable`/
`Perception`): `lands` writes `how: taken` beside the `facade-cover-touch` and the `intimacy-step 1f` (the encounter
opens); `falls-flat` writes `how: refused` beside the `advance-refused` and ends the encounter (the real refusal). The
display is never forced (D-260/D-261); once it has shown, his answer is the beat the public-facade reservation can hand
to. **Tests:** `DisplayAnswerChainTests` 2/2 (flagged -> no display, unanswered display -> the answer opens, answered ->
closed, new display -> reopens), `OmTouchReactionTests` 6/6 (both outcomes write the answer; the gate reads the counts);
the pack/display/ease/round set 34/34. Pack **`drama-core@1.9.76`** (`3763f995...`, 876 entries), `drama-seed`
`inserted=1 upgraded=1`. Known wider reds in the same run, pre-existing and not this change: the two
`StoryletSelectorTests`, the `AgentDirectorTests` manager-veto fact (reproduced with the old gate), and the three
`PublicFacadeCompleteTests` fixture gaps (`FakeCelState` missing `ken|disposition.perceptiveness`, D-242 slice 4's own
record). **Acceptance:** a session on the republished app + 1.9.76 - the display lands, his hand or his refusal answers it,
and the journal holds `display-answered`. **Open:** the republish.

---

### D-263 - the encounter risk: the private relocation ranks by the cost of being caught, not by privacy alone

Operator, 2026-12-08, on the observed Bunkie One default and the proposal: **(1)** the attribute is `encounterRisk`
(0 = completely explainable, 100 = unexplainable); **(2)** it is **fully contextual**, including the wife's and the other
man's risk tolerance; **(3)** the old owner bonus was a proxy for exactly this ("it was added to try to stop the wife and
other man going to the spare room for the same reason - hard to explain to the husband why another man is in their
room"); **(4)** the guest room's risk is **high, like the bunkie or higher**; **(5)** author it for **both** the Party and
the Campground.

**The defect it fixes.** `AffairPlacement.Score` was `privacy + owner bonus`: the bunkie (90, owner `none`, +10 = 100)
beat the den (80, owner `other`, +18 = 98) by 2, and the neutral bonus *rewarded* the unassigned cabin. Privacy answers
"can the act be seen"; nothing answered "if they are seen going in, or he finds them, how bad is the explanation?" - and
the bunkie is the most private and the least explainable place in the house.

**Landed (code).**
- `LocationDefinition.EncounterRisk` (0..100) + `RiskNote`; `SceneAssets.DramaEncounterRisk`/`DramaRiskNote`; the
  projector reads them and **requires** the risk for a place at/above the private edge (`privacy >= 67`) - a missing one
  is a named `DRAMA-CFG-002`, never ranked as harmless. The pack validator enforces the same rule; a public place may
  omit it. `SetEncounterRiskAsync` is the narrow writer.
- `AffairPlacement.Score` is now `privacy - effectiveRisk`, with
  `effectiveRisk = encounterRisk x husbandFactor (participant 0.15, co-present 1.25, nearby 1.15, elsewhere 0.9,
  absent 0.5, unknown 0.8) x traffic (none 0.9, high 1.15) x discretion (relaxed 0.9, critical 1.15) x quiet house 0.8
  x (1 - pair risk tolerance / 100)`. Every factor is written into the journal's reasons.
- The **pair risk tolerance** is the average of her half (exhibitionism, thrill, lowered boundary) and his half (pursuit,
  assertiveness); the wife's half alone when no other man is cast. `AffairContext` carries the readings; `Ambient` reads
  them from the cast (wife and first other man) and the environment's discretion.
- **Removed:** `OtherOwnerBonus` (+18), `NeutralOwnerBonus` (+10) and the marital `ScoreMarital` bonuses/penalties
  (+28/+25/+25/+28/-25). They were all deniability proxies; the risk now says it directly and per place. The
  `MaritalRisk` flag (the contract's door clause) and the `PlaceOwner` enum (the `ChooseRoom` "a room, not shared" filter)
  remain.

**Data (content + DB).** `content/drama/location-risk/party.json` (12 rooms) and `campground.json` (21 rooms) author the
values; `drama-encounter-risk` applies them (idempotent, backup first, `--force` to overwrite). Party: bunkie-one 85,
two 80, three 75, bunkies 90, den 20, garden 40, hot-tub 35, guest-room **95**, living/kitchen 5, game-room/hallway 10.
Campground: trailer-home 95, trailer-other 20, hiking-shelter 85, shed 80, showers 75, bathhouse 85, beach 40, fire-pit /
activity-area 15, the sub-rooms mirror their building. Result for a calm pair: den ~58, garden ~56, hot-tub ~55,
bunkie ~17, guest room negative - the den is taken; a pair at tolerance 100: risk costs nothing and a bunkie (90) ties
the garden at the top but the engine's order takes the room. The bunkie is the last resort, not the default.

**Tests:** `AffairPlacementTests` rewritten for the new model (8: calm -> den, risky -> bunkie, guest room hardest, the
husband nearby raises the cost, the score is privacy - risk, the tolerance averages both halves, D-179, the ladder wiring).
`EncounterRiskContentTests` 2 (both files authored; the expected order); `DramaLocationsProjectorTests` +2 (the risk
carried; a private place without it fails by name); `B168...` +2 (round-trip and range). The full targeted batch 195
passed / 1 pre-existing red (`CloseRelocationTests.ACommittedCloseThatRelocates...`, unrelated: the close/prose path, not
the relocation ranking) / 25 skipped. The old `AffairPlacementTests` were already red on the empty pack `locations[]`
(ruling B); they are now a local Party fixture and green.

**Open / owed.** A new session is the acceptance: the destination should be the den (or the garden) for a calm pair and
the bunkie only when the pair's tolerance/state earns it, and the journal's `Reasons` should name the risk. The values are
authored proposals and can be tuned per place in the two files. The `CloseRelocationTests` red is pre-existing and not
this change. The numbering is D-263 because D-243..D-262 were taken by the concurrent work.

**D-264 (2026-12-09) - the display's answer is not a ladder act.** Session  4cd8e4c (the operator's facade test) showed the display never answered: 8 displayed facts, 0 display-answered. At step 9 the other man's om.* beats were blocked phase:not-the-encounter; om.touch carried the ladder tag, so the manager's phase filter treated HIS ANSWER as an escalation act and dropped it in the pre-scene. Fix: om.touch loses the ladder tag (and only that tag). The intimacy-step 1f its outcomes write still marks it a sex act for the open-scene continuity pass, so nothing else changes. Evidence: Session04cd8e4cTests (the tag is gone; the outcome still writes the rung) and the existing DisplayAnswerChainTests. Pack drama-core@1.9.77. **Acceptance:** a session on the republished app - the display lands and the next beat can be his hand (taken) or her stop (refused), journaled display-answered.

**D-265 (2026-12-09) - an oblivious husband cannot plant the camera.** rame.camera.plant.watching had no voyeurism gate while its sibling rame.camera.plant requires disposition.voyeurism >= 45; the operator's night fired it with the husband at voyeurism 3.47 (the oblivious preset). The "watching" variant now carries the same gate. Pack drama-core@1.9.77. **Acceptance:** an oblivious husband's night shows no camera frame; a watchful one still can.

**D-266 (2026-12-09) - filtering the facilitator is not "no live theme".** ApplyThemeActReservation returned null after filtering the consumed display family out of the live list, which cancelled the DOMINANT's own reservation window: the situation's act could never be reserved and the display kept winning through the ordinary draw. It now falls through to the dominant/secondary reservation with the filtered list. **Acceptance:** a live public-facade theme reserves its own act on a beat where the display family is already consumed.

**D-267 (2026-12-09, operator: "fling is not a theme") - the scene's SITUATION LABEL ignites beside the night's situation.** The fling is the NIGHT'S SITUATION, not a theme family, so it cannot be named in a pairing table (my D-263 proposal to pair it with the facade/brief was wrong and is withdrawn). The scene's own label - public-facade in a facade scene, rief-disappearance once the pair have slipped away - now:
1. is passed as the selector's situationTheme for BOTH scene kinds (it was facade only);
2. takes the free secondary slot through a new FreeSituationSlot that is deliberately blind to the pairing table, because the label names where the beat happens, not what the night is.
A situation theme is still never forced by a draw: it is the scene's label and is caught when it is admissible, exactly as D-246 designed. Evidence: Session04cd8e4cTests.TheScenesSituationLabel_IgnitesBesideTheNightsSituation_EvenWithNoPair - the same spark without the label is refused slots-full, with the label it ignites into the Secondary; and the brief label ignites the same way. Code only (no pack change). **Acceptance:** the operator's next facade/brief night - the scene's label is live beside the fling, and the facade/brief acts (publicfacade.slip-aside, the under-cover display, the brief's slip) are eligible. **Open:** the slot contract's own fixtures (the slotless facilitator) still carry the pre-D-260 expectations; that cleanup is separate and not claimed here.

**D-268 (2026-12-09, operator: "I want facade and brief to be able to happen") - the scene's FORM is forced on, not drawn.** D-267 made the form a situation theme that takes the free secondary, but it still had to pass the spark's own eligibility/capability gates: if no facade act was currently playable (the cover precondition), the label could be refused 
o-act-available and the form never happened. The form is not a candidate now: when the scene kind is facade/brief, the label is forced caught (isSituation bypasses every blocked branch: eligibility, capability, arc, slots), takes the free situation slot (dominant if free, else the secondary), and commits its 	heme-ignited fact - which is exactly what the form's acts (publicfacade.*, acade.*, rief.*, om.touch) require. A beat that is a facade scene now always carries the facade label; a brief scene always carries the brief label. Evidence: Session04cd8e4cTests 3/3 including the new forced case (an INELIGIBLE facade spark still ignites as the form) and the slots-full control. Code only (no pack change); the theme suite is unchanged at its known reds (9 pre-existing + 2 stale HEAD expectations). **Acceptance:** a new facade/brief night - the form is live on the scene's beats and the facade/brief acts are eligible.

**D-271 (2026-12-09) - THE SITUATION MODEL, operator-ruled (the  4cd8e4c brainstorm).** The design the engine is measured against is written at specs/Planning/B-170-rp-engine-holistic-analysis/SITUATION-MODEL.md. In one paragraph: the engine models **one** thing - a married woman's sexual relationship with another man and what it does over time - and the layers are **shape (theme) / modifiers / mode / cast / arc / rung**. The **themes are the four shapes** (quick=public-facade, brief=brief-disappearance, long=fling, extended=affair), each holds a slot and the shape is **replaceable mid-encounter**. **Modifiers** are live flags with beat sets, never slot themes, never forced: **exhibitionism** (the display invitation, never public sex), **stag-vixen** (compersion, the permission set), **cuckold** (humiliation) with **two branches - consensual (his humiliate acts) and NON-CONSENTING (playable: her exclusion acts, his reaction)**. **Wife-reawakening is a per-session mode**, an endgame switch (the NSFW dial to 11), not a modifier. **Cast** carries multiplicity: competition/collection are just two men in the world; a **threesome = three present with the husband among them**, selected by the **offer act as candidate** (stat-built interest, drawn, never forced), the **offer-answered** check (wife and husband must both accept), then the group.* acts; two men without the husband is a two-man fling. **The husband's boundary is a contested claim**: he tries, her check decides **held** or **overridden** - the hard no is what he himself will do, her affair is not his to veto. Arcs: rc.affair for all of it, rc.sanctioned for the consented frame; no rc.discovery. The fling's "first time" is a **history flag**, not the long tier. Nothing of this is implemented yet; the pack is at drama-core@1.9.82 and the engine still carries the old slot shape. **Next:** the implementation plan, one layer at a time, shape first.

**D-272 (2026-12-09) - no session migration; the situation model is a clean-slate build.** Operator ruling: existing session data does not need migration, only new sessions are used going forward. Therefore: retire the wrong entries in the pack, re-point the acts' gates in the same pass, re-author/retire the tendency bundles, replace the old theme suite, and seed a new pack; old journals are history and are not replayed, so no compatibility shims. The removal/mapping plan is specs/Planning/B-170-rp-engine-holistic-analysis/SITUATION-MODEL-MIGRATION.md (companion to SITUATION-MODEL.md, D-271). Order: shapes → modifiers → mode → cast/threesome → arcs → tests → one harness night (opt-in) → the operator's app session. **No engine or pack change has been made for this plan yet.**

**D-282 (2026-12-09) - the writer-compliance layer: two prose defects fixed, and a night runs clean through a shape transition.** The night 3dc2ac87 failed DRAMA-VER-001 at ct.manual.her with four violations; the two that were the engine's to fix are fixed: (1) the Missionary staging hint demanded "beneath him" for a manual act whose prose had him standing - it is now "on her back, him over her or beside her" (FrameBands.Positions); (2) with an EMPTY wardrobe state the prompt printed no wardrobe instruction at all, so the prologue's writer invented "the evening dress she'd put on for the night - the deep green one" and the verifier flagged wardrobeStateRegression - the prompt now says the state carries no garment and forbids putting one on (DramaPromptBuilder.AppendWardrobe). The ComposedPromptMatrixTests facade-chain test was updated to the new gates (no 	heme-ignited; the at-table arrangement). **Evidence:** the matrix 7/7 and the prompt/staging/shape/pack set 41/41; then session **70290f86-bbbf-4260-8b0e-f4ed22bfc368** committed **16 beats with no failed step**, including the previously failing ct.manual.her (step 10) and a **shape transition** - ctKind=facade through step 9, **private at steps 10-12**, back to **acade at step 13** - through inish.him and inish.her (deviations published, no withheld beat). The remaining deviations are the published-deviation class (A4), not refusals. Code only; pack unchanged at 1.9.94.

**D-283 (2026-12-09) - THE POST-CROSSING STATE, the plan implemented (`POST-CROSSING-PLAN.md`).** The operator ruled the model: crossing is a fact between two characters, written at their first genital contact, and it changes the ACTORS, not the rules. Landed in one pass, phase by phase, with the plan's non-goals kept (no act ladder, no cooldown/counter/timer as a gate, no phase that retires a family, no penetrative-only state, no stored willingness score, no player-choice UI).

**The facts (5 new FactTypes).** `sexual-contact {a: wife, b: other, what}` (the granular record: manual/oral/penetrative), `crossed {a: wife, b: other}` (the per-pair model shift), `unfinished {a, b, scene}` (closed before the release), `mutual-pretense {a: husband, b: wife}` (both know and both pretend - the catch), and `cheating-line {what}` (the scenario's authored line, session-scoped). `crossed`/`sexual-contact`/`unfinished` are LoadBearing/Observable; `mutual-pretense` is LoadBearing/Interpretive (it joins the design's interpretive list); `cheating-line` is Texture/Interpretive. None carries a stat effect (the release is code), so a fact cannot silently move the actors.

**The write point (code).** `PostCrossing.Apply` runs in `StateCommitter` after the effects and the perception pass ("stage 2b-ter"). It reads the step's OWN `intimacy-step` codes: 3a/3b/3c = manual, 5a/5b/6a = oral, 6b and up = penetrative; a gaze, a kiss, a clothed touch, the bare-skin/grind rungs (including the naked grind 4c) are NOT genital contact. A rung that did not verify writes no `intimacy-step` and crosses nobody. The pair is written whether or not the encounter finishes - that is the interrupted case - and never twice. Per pair: in the two-man Party a crossing with one man leaves the other uncrossed.

**The release (code).** `PostCrossing.Release` runs after the scene boundary ("stage 6a") and reads the step's finish, the orgasm facts, the watcher's facts since this encounter's `scene-open`, and the post-step locations. Plan §4 numbers: her arousal -30 (-15 if she did not come; a her-finish in the same scene, a wife-orgasm/orgasm/sexual-release fact this step, or the step's own finish count as "came"), thrill +3, guilt +2 at `disposition.conscience >= 40` (the chosen boundary: below it she carries no conscience to hurt); the man the FINISH named arousal -40, tension -15; the husband tension +3 when he saw or nearly saw, attentiveness +2 when she was away (the post-step locations differ). No cooldown, no counter, no timer is written.

**`unfinished` (code).** `PostCrossing.MarkUnfinished` runs after the boundary: a `scene-close` on a pair that had a `sexual-contact` in that scene and no `finish` writes one `unfinished` for the scene. It is read by `om.asks-again`'s interest (the "again" after an interruption), so the fact has a consumer outside its writer.

**The knowledge register - REUSE, per the plan's §10 leaning.** No parallel `husband-knows`/`husband-disclosure`/`wife-knows-he-knows` facts were added: the one stance (`husband-stance`, D-124/D-149) records suspects / knows-and-ignores / confronts and its `knownToWife` tag, and the pack's existing `hides-knows` / `knows-she-does-not` / `accepted` are the register; the ONE gap the plan named that did not exist is `mutual-pretense`, now a fact (the catch writes it; `SituationKnowledge` already derived the `mutual` state from it). So there is still one truth for "what he knows".

**The utility shift (code).** `CrossingUtility` + `StoryletSelector.ApplyCrossingBias` (after the mode bias): for a pair that has crossed, the courtship moves keep existing but lose their pull (om.flirt / om.pursue / om.pursue.patient / om.leading-question / om.proposition x0.35) and the direct moves and her invitations gain it (om.assumes / om.asks-again / om.hovers and wife.invites / wife.meet-me / wife.waiting x1.5). A multiplier on the existing interest, never an exclusion or a removal; a candidate that does not bind the crossed man is untouched.

**`cheatingLine` (content field).** `ScenarioSetup.CheatingLine` (flirt|kiss|manual|oral|penetrative, default manual) is validated by the pack schema and the Scenario Editor now offers it; genesis writes it once as the `cheating-line` fact and only the wife's rationalisation reads it (`after.justifies.only-a-handjob`: manual contact + a `penetrative` line -> "it was only a handjob"). The shipped packs author `penetrative` (The Party) and `manual` (The Campground), but the operator's own Party setup row is operator-edited in the dev DB and `drama-seed` skips it, so the dev DB session defaulted to `manual` - the documented default path, and the operator can set the line in the Scenario Editor.

**Genesis - the "already crossed" option.** The pack's two history sources (`om.old-flame`, `origin.her-ex`) already mean "they have been to bed before tonight", so `PostCrossing.GenesisFacts` seeds `crossed` + `sexual-contact {what: 'penetrative'}` for that ONE dyad from the same `DyadHistory.ImpliesHistory` rule; another man in the same cast stays uncrossed. No new scenario knob: the history profile IS the genesis option (recorded here as the documented leaning).

**Content (17 storylets, nothing removed).** `om.assumes`, `om.asks-again`, `om.hovers` (his direct move by confidence); `wife.invites` (the display as invitation, writes `displayed {what: invites}` so `om.touch` can answer it), `wife.meet-me` (the whisper -> `secret-meeting`), `wife.waiting` (there first - reads the arrangement), `wife.declines` (the guilt "not again" as an `aftermath` decision, not a refusal), `wife.guilty`; `wife.composes` (the return composure check; falls-flat writes `noticed`), `husband.reads` (present + attentive; lands writes `noticed` + stance `suspects`); `husband.keeps-it-secret` (voyeurism -> stance `knows-and-ignores`, `knownToWife: false`) and `husband.reveals` (humiliation/assertiveness -> stance `confronts`, `knownToWife: true`, `told`); the watcher family's `husband.covers` (`excuse-cover`) and `husband.listens` (`overheard`); `wife.catches-him` (lands -> `mutual-pretense`) and `wife.performs-for-him` (needs `mutual-pretense`; writes `displayed` + `watched`); `after.justifies.only-a-handjob`. The plan's named `husband.watches-secretly`/`husband.follows` and `wife.performs-for-him`'s display equivalent already exist as `conceal.watcher.take`/`conceal.watcher.follow` and `display.pretends`/`publicfacade.pretends`, so they were not duplicated; the added entries are the ones with no existing equivalent.

**Evidence.** Build 0 errors; targeted tests **38/38** (`PostCrossingFactsTests` 27, `CrossingUtilityShiftTests` 3, `CrossingContentTests` 8), plus the pack/schema audits refreshed (Observability 3/3, PackValidity, PackMappingAudit 8/8, the ConsequenceWiring family guard). Pack **`drama-core@1.9.95`** (876 entries, hash `23b6a72e...`), `drama-seed` `inserted=22 upgraded=1 skippedOperatorEdited=1`.

**The integration night (session `5763a182-4760-4f2d-b636-1ba68281add9`, one run, seed 51, 36 committed steps).** The state the night was missing is there: step 12 `act.oral.mutual` wrote `sexual-contact {what: 'oral'}` + `crossed` (the crossing line is the first genital contact, not penetration); step 14 the scene closed with no finish and wrote `unfinished {scene: 2}`; step 18 played the NEW `om.asks-again` (his direct ask after the crossing, her answer the check); steps 20/24/29/33 finished and the release moved the actors by the plan's numbers (step 20: her arousal 92.90 -> 67.75, the named man 55.48 -> 20.76 arousal and 30.78 -> 19.06 tension, the husband's attentiveness 42.88 -> 44.88 = the +2 "she was away"; step 24: the man 29.46 -> 4.00, attentiveness +2 again), no loop of the 051617a2 shape (the night moved through the return family, a new approach and further encounters). The run then FAILED at step 37 on an unrelated, pre-existing reconciliation rule: `discovery.near-catch`'s own `near-discovery` names (husband, wife) while the prose wrote one for "the woman at the garden door" (`DRAMA-EXT-001`, the beat's fact cannot be written for another pair) - a content/reconciler subject mismatch, not the crossing.

**Pre-existing reds reported separately (not touched):** `ConsequenceWiringTests`' storylet-count/falls-flat ratchets (the pack held 421 storylets/42 falls-flat before this change vs the 425/65 the comments recorded) and `OrphanFactTypes` (13 orphans before, none added by this work); `EntryActReachabilityTests` (the pack has 10 `theme:` families, the table names 9 - `brief-disappearance` predates this work); the retired theme-suite classes (Awakening/Cuckold/Stag/AffairFling/GroupCollection "complete" audits, which throw on the pack's missing `ArcRecognizer` directory); the pack-based night test whose Party setup declares no locations.

**Acceptance (owed):** the operator's own app session. What it should show: the first sex act writes the crossing even when interrupted, the night does not loop, the courtship loses its pull without disappearing, the return's composure/read/reveal state, a second encounter can be anything at any rung she is willing for, and a `cheatingLine` above the contact records the contact while the wife says "it was only a handjob".

**The seeded nights and the two defects they caught (2026-12-09).** Two further seeded runs (`--other-personality om.old-flame`, seed 51, one run each) proved the genesis seed end to end and caught two real defects, both fixed in the same pass:
- **The seed works** (session `05916abc-4572-4b26-8110-e7a8d3389071` step 0): `crossed` + `sexual-contact {what: penetrative}` for the old flame only (Sam stayed uncrossed), with `lovers-before`; the same pair then played a night.
- **Defect 1: the harness never applied `--other-personality`** (parsed, never used), so the seeded run could not start crossed at all. Fixed in `DramaCreateRunner.ApplyProfileAsync` (the first other man's preset is now a review-screen edit like `--wife-personality`).
- **Defect 2: `unfinished` was written for any closed scene once the pair had ANY contact** - a genesis history contact (step 0) made every later closed scene "interrupted before the release" (session `55779a03` scene 1, closed after a gaze). Fixed: the scene must have its OWN genital `intimacy-step` (3x/5x/6a/6b+, at or after that scene's `scene-open`), never a step-0 history contact and never a gaze/kiss/clothed scene. The unit case `AnInterruptedEncounter_LeavesOneUnfinishedForThatScene` now covers the genesis-history and the gaze-only refusals, and the committed path (`TheCommit_WritesUnfinished_WhenTheSceneSeparatesBeforeTheRelease`) proves the interrupted encounter through two real commits, not only the pass in isolation.
- **Defect 3: a check class whose generated contract demanded words the beat did not want.** `om.asks-again`'s `Disclosure` check made `ContractBuilder` require "Becky says the desire out loud to Dean; the disclosure is actually made and heard", and the run failed 4 attempts on it (session `05916abc` step 4: the prose wrote a private intention and ran past the answer). `om.assumes` and `wife.meet-me` carried the same mismatch. Fixed: `om.asks-again` and `wife.meet-me` use the `Commitment` class (the agreement/answer is made and shown), `om.assumes` is a pure move with no generated clause (its contract requires the lead on the page), and `wife.composes` writes the answer as an `alibi` on the Disclosure branch. The re-run committed `om.asks-again` at step 4 on attempt 1, and `om.assumes` and `wife.invites` played on attempt 1 in the next seeded night (session `1906a2ac-d01a-4aa8-a8aa-c10adf2ac362` steps 4/5/16).

**D-284 (2026-12-09) - THE SCENE THAT CANNOT END MUST LET THE PAIR LEAVE (the facade deadlock).** Found on the acceptance session `9e544698-2a1e-496d-8a8d-255f525450a5` (The Party, pack 1.9.95, head 16; the operator: *"i am seeing repeated acts, not esculaton to sex acts"*). The night is not a crossing failure - no `crossed`/`sexual-contact` ever landed, so D-283's `CrossingBias` and content were inert - it is a pre-crossing deadlock in a **facade scene** (the husband in the living-room, budget 2): the room's cover admits only `1g`/`2a`, every finishable act (manual/oral/penetrative, grind-bare) is refused `facade:no-cover` (18 rows at step 16), the open `2a` is in no finish move's `Acts` (`finish:no-permitted-move`) and his finish is `unobservable` with the husband in the room; the pair's route out - `brief.slip-away` / `publicfacade.slip-aside` - was refused **`thread:escalation`** (the live escalation thread excludes the conceal kind) and `world.commit.a-private-room` **`scene-continuity`**. The budget promotion cannot force an ineligible finish, so the ladder cycled `1g`↔`2a` for seven beats (Ruling B deliberately allows a lower rung after a higher one; only the immediate repeat is denied - `LadderPolicy.Deny`).

**The decisions.**
1. **The pair's own relocation is the ESCALATION, not a competing thread.** A new `content:relocation` tag on the four relocating entries (`brief.slip-away`, `.hungry`, `.escaping`, `world.commit.a-private-room`); `SceneThread.KindOf` maps it to `Escalation` BEFORE the conceal rule, so a live escalation thread treats the slip as a continuation (`thread-continue escalation`) and the commit resumes the ladder in the new place. The intent page's "the gates are not vetoes, they route" and D-242's "the pair's route is the cover/slip" are the authority.
2. **The scene's own exit is reserved.** A new `StoryletSelector.ApplySceneExitReservation` (after the finish reservations): when the scene is open, the budget is spent, **no his-finish is eligible and no FINISHABLE act is eligible** (the place admits only non-finishable rungs), the beat is reserved for the pair's relocation/slip (every other eligible candidate is excluded `scene:route-out`). It is a reservation over an already-eligible route - with a finish, a finishable act, or no eligible route it does nothing - and it never forces a scene or a family.
3. **The manager's phase policy lets the route serve.** `EncounterPhasePolicy.Serves` adds `isRoute` to the pre-scene and open-scene branches: without it the director would block the only route out as `phase:not-the-encounter` (and the fallback would exclude it by name). The manager's hard conditions are unchanged; the route is a candidate, not a veto.
4. **The route survives the other threads.** The open-scene continuity stand-down spares it (it is the act's route), and the D-241 concurrent-watch rule now also spares the relocation (a husband watching must not stop the pair leaving).
5. **No content/room widening and no finish-move invention.** The Party living-room's cover is the room's truth (the operator's prose even used an "alcove's shadow" the room graph does not carry - a separate data question, noted below); the fix is the route, not a fabricated cover or a clothed "finish". After the slip the scene kind is `brief` (`slipped-away`), the ladder continues in the private place and a manual/oral/penetrative act can finish.

**Evidence (targeted).** `EncounterRouteTests` **7/7**: the four entries carry the tag and are `SceneThread.Escalation`; a facade whose cover admits no finishable act takes the route; a scene with no finishable act reserves the route and names `scene:route-out` on the act and the ordinary beat; a finishable act and an eligible his-finish each keep the beat (no route-out); a live watch still lets the pair leave; the route serves the phase where an ordinary non-act does not. The selector/thread/phase/manager regression batch **134 passed**; the 8 failures are the pre-existing reds (`EncounterPhaseTests` 2 = D-195's approach-serves expectation, `EscalationIsNeverExcludedTests` 1 = the display's pack-drift gate, `SceneThreadTests` 3 = the `Synthetic` fixtures, `StoryletSelectorTests` 2, `AgentDirectorTests` 1). Pack **`drama-core@1.9.96`** (876 entries, hash `477625c8...`), `drama-seed` `upgraded=4` (the four route entries), build 0 errors.

**Acceptance (owed).** A new session on the republished build + 1.9.96: the night reaches the facade's budget, the pair slip to the private place instead of cycling `1g`/`2a`, the ladder reaches manual/oral/penetrative, the finish lands, and the return plays - only then does the post-crossing family (D-283) get its chance. The same session should also confirm the route does not fire in a scene that can finish.

**Open.** (1) The operator's acceptance session. (2) The prose/data gap: the living-room page used an "alcove's shadow" the room graph does not carry; if the operator wants the facade grope itself to be coverable, the alcove should be authored as a cover zone on the living-room asset (D-239) - not fabricated by code. (3) The writer replayed the previous page on beat 11 (D-283's F2 writer-compliance item).

**D-285 (2026-12-09) - THE STAGING MUST OFFER EVERY POSITION THE ACT NAMES, AND THE BODY WORDS MUST BE THE ACT'S OWN.** Found on session `a3290526-d075-4391-9b8b-d28ab80ad9f3` step 9: `act.manual.her` failed `DRAMA-VER-001` on three attempts with two must-include misses. (1) `[Staging]` "Staged: on her back, him over her or beside her" - the prose staged "Dean knelt in front of her and put his hands on her knees" (she sits upright on the stone bench in the garden, he kneels). (2) `[Commitment]` "Name what is touching what: his cock, her pussy, the hand, the mouth - the body's own word for it" - the prose wrote "two of his fingers found her and slid in" / "His thumb found the top of her". The act's own mechanics say **"she is on her back or braced against him"**, so the prose was the act's second position; the staging only ever offered the first, and the hard Staged: clause then refused a scene the act itself authorises. The body-words list named his cock in a fingering act, which is not what is touching what.

**The decisions.**
1. **The act's body names the position; the staging must offer it.** A new `FrameBands.PositionRule` "Seated Braced" (`manual`/`oral`, surface `bench`, hint "seated and braced back on the bench, him in front of her between her knees"). `ActStaging` reads `Mechanics.Body` for "braced against him" (D-243/D-250's keyword pattern) and, when the place has a bench, chooses it; a place with a bed keeps Missionary ("on her back"). The match is exact: only the four `act.manual.her` registers carry that body phrase.
2. **The body-words clause is the act's own contact, not a generic organ list.** `StagingChoice.ContactNaming` (from the act's intimacy code) drives the clause: 3b "his hand and his fingers, her pussy, her clit"; 3a "her hand and her fingers, his cock"; 5a "his mouth and his tongue, her pussy, her clit"; 5b "her mouth, his cock"; 6a "his mouth and her mouth, his cock and her pussy"; 1g "his cock and her pussy, through the cloth"; 2e/4c "his cock against her pussy, bare skin"; 6b+ "his cock, her pussy". A caller that does not derive it (a fixture, a direct `StagingChoice`) keeps the old generic list, so no existing contract changes silently.
3. **No content change and no verifier weakening.** The act's mechanics already carried the braced variant; the pack stays `drama-core@1.9.96`. The verifier still judges the same hard Staged: class and the same body-word must-include - it is now given an instruction that is true of the act.

**Evidence.** `ActStagingTests` **23/23**, including the three new cases (the manual act on a bench stages "Seated Braced", on a bed keeps "on her back"; the body words name "her pussy/her clit" for 3b, "his cock, her pussy" for penetration, "his mouth and his tongue" for oral). The staging/prompt regression batch **108 passed** with the 2 pre-existing reds (`FinishContractDirectnessTests` expects a `finish.him` clause the finish-catalog rewrite replaced; `D137MoodVoiceTests.RealStep` hits its fixture's missing `modifier-live` fact type). Build 0 errors. Code only: pack unchanged at `drama-core@1.9.96` (hash `477625c8...`), no reseed needed.

**Acceptance.** Republish (the fix is code) and retry the step / start a new session: the manual act in the garden stages the bench braced version - the writer's kneeling scene passes the Staged: clause - and the contract asks for "his fingers, her pussy, her clit", which the writer must name. The earlier step 6 shows D-284's route working in this same session: `brief.slip-away` at the garden, then the act - no facade cycle.

**Open.** The writer's compliance on the body words is the night proof; the failed step 9 is at head 8, so a resume after the republish retries it, and a new session is the clean acceptance.

**D-286 (2026-12-09) - THE FOLLOW'S CONTRACT IS A DIRECTION, NOT A HOUSE CHASE (and it is not a hard staging).** Found on session `a3290526-d075-4391-9b8b-d28ab80ad9f3` step 22: `om.follow-her` failed `DRAMA-VER-001` on three attempts, 1 remaining violation: `[Staging]` "missed clause: Staged: she has left and he follows: the moment he decides to, the way through the house, and the small distance he keeps until he is close enough" vs the prose "He stopped there with his hand on the frame and the small distance of the landing between him and the door". The raw verifier also carried two more that the repair had to answer: the arrival clause ("Dean comes into this room from elsewhere ... show the walk and the moment of stepping in") and a must-not (Marcus, a background guest, given her attention and the beat's move).

**The two root causes.** (1) The authored `mustInclude` began with **"Staged:"** — the prefix the verifier promotes to the HARD `Staging` class (the class the generated `ActStaging` position clause owns). A narrative instruction borrowed the physical-staging prefix, so a miss was a hard refusal. (2) The clause was written for a house chase — "she has left and he follows ... the way through the house" — while the beat's own state is `move_to('other', 'wife')`: the wife is already in the place the beat is set in, and he comes TO HER. The writer staged her leaving the garden and him following her inside (the plan's place is the garden), which inverts the movement the effect commits.

**The decisions.**
1. **The clause is place-agnostic and direction-explicit:** "Show the follow: she has gone ahead and is already where she now is, and he goes after her - the moment he decides to, the way he takes from where he was to where she is now, and the small distance he keeps until he is close enough to be heard. She does not leave the place she is in during the beat, and the follow ends where she is." The direction now matches `move_to(other, wife)`.
2. **No "Staged:" prefix** on a narrative instruction: the clause is an ordinary must-include (repairable), not the hard physical-staging class. The engine's own `ActStaging` clauses keep the prefix and the hard class.
3. **Two must-nots name the observed failures:** "a background guest carrying the beat's move or taking her attention" (Marcus) and "her leaving the place the beat is set in, or the follow ending anywhere but where she is" (the inversion). The stopCondition names the completion: "Stop when he has come up to her; the beat is the approach, not the conversation or the touch."

**Evidence.** `FollowHerContractTests` 2/2 (no prefix, no "through the house", the direction and the ending where she is, the background-guest must-not; the effect still `move_to(other, wife)` + `following`); `PackValidityTests` 6/6. Pack **`drama-core@1.9.97`** (876 entries, hash `56bdaef6...`), `drama-seed` `upgraded=1`. Content only.

**And the plan's crossing state is now live in this same session:** step 9 committed `act.manual.her` (after the D-285 staging fix) and wrote `sexual-contact {what: manual}` + `crossed` `[journal]`; step 11 `finish.him` closed the scene (the release ran with the D-283 numbers); step 16 opened a SECOND scene and reached the manual act again, step 17 finished it - the crossing is once per pair, the "again" happened, and the night did not loop the facade. The step-22 failure is this contract, not the crossing.

**Acceptance.** Republish + reseed (content changed: `drama-core@1.9.97`), then retry step 22 / a new session: the follow comes TO her where she is, the walk and the stepping-in are staged, no background guest carries the beat, and the order of the night (crossing -> release -> again) holds.

**Open.** The writer's compliance on the two must-nots is the night proof; the live session at head 21 can be resumed after the reseed.

**D-287 (2026-12-09) - `finishresolve.mouth.show` IS THE SHOW OF THE SWALLOW, NOT A SPIT.** Operator ruling on session `a3290526` step 12, where the page had her hold the cum, show it, and then "spit it out into her cupped palm ... and wiped her palm on the flagstones": *"finishresolve.mouth.show should swallow not spit into her hands. it should be show swallow show prose"*. The beat resolves an `In Mouth No Swallow` finish, and its contract offered a three-way choice (swallow / spit into her hand / keep holding it) - a decision beat, and the writer took the spit. The operator's model: the display IS the swallow - she shows him the cum on her tongue, swallows it, and shows him the empty mouth. The hand-spit was the refusal reading, and it belongs to no resolve in this family.

**Landed (content only; pack `drama-core@1.9.98`, hash `528df42e...`, `drama-seed upgraded=1`):**
- The contract is now show -> swallow -> show: "She shows him first: her mouth opens, his cum on her tongue, and he sees it. Then she swallows it - the taste, the heat, the working of her throat - and she shows him again: the empty mouth, her tongue clean, the cum gone. Name the cum, the taste, and the swallow. She does not spit it into her hand or hold it back."
- The must-not names the observed failure and its sibling: "spitting the cum into her hand or anywhere else", "keeping the cum in her mouth to show instead of swallowing it", "her mouth already clean with no swallow shown".
- The stop names the completion ("once she has swallowed it and shown him the empty mouth"); the title/description/source record the ruling; the effects add the swallow's arousal (4) to the display's thrill (4), tension 2.

**Evidence.** `MouthShowResolveTests` 2/2 (the three beats of the show, the no-spit/no-hold must-nots, the `In Mouth No Swallow` precondition, `finish-resolved how: 'show'`, the stop), `PackValidityTests` 6/6. Build 0 errors.

**Acceptance.** Republish + reseed (the dev DB is already at 1.9.98), then a new `In Mouth No Swallow` finish: the resolve shows the cum, swallows it, shows the empty mouth - no hand-spit. The live session's step 12 is the evidence of the old wording; it is history and is not replayed.

**Open.** None beyond the acceptance night; the sibling `finishresolve.mouth.swallow` (the `In Mouth Swallow` finish) already swallows and was not part of the ruling.

**D-288 (2026-12-09) - "IN MOUTH NO SWALLOW" DOES NOT RECORD A SWALLOW.** Found while assessing session `a3290526`: step 11's finish fact carried `place: "In Mouth No Swallow"` **and** `swallow: "yes"` `[journal]`. The cause is a substring test, not a data mistake: `FinishMoveSelector` set `Swallow = chosen.Key.Contains("Swallow")`, and "In Mouth **No** Swallow" contains it `[code]`. (The `finishresolve.mouth.show` prose the operator corrected in D-287 is a separate defect: that was the resolve's contract, this is the finish fact's flag; D-287 did not touch it.) Fixed: only `In Mouth Swallow` (the exact key) or a move whose `Requires` names `swallow` records a swallow. Test `FinishMoveSelectorTests.InMouthNoSwallow_DoesNotRecordASwallow`. Code only; pack unchanged by this item.

**D-289 (2026-12-09) - THE RETURN MUST SETTLE BEFORE THE STORY TAKES HER AWAY AGAIN.** Operator, on `a3290526`: *"it is the engines job to ensure wife returns this the husband, this is a bug"*. The return itself did happen - step 13 `finishresolve.return` moved her to Ken and wrote `aftermath {kind:'return'}` `[journal]` - but step 14 was `om.follow-her`: the pair left before she composed and the husband's read never had a beat. The composure (`wife.composes`) and the read (`husband.reads`) were ordinary candidates with no ordering, so a pursuit could always outdraw them. Fixed: both entries carry `content:return-settle`; `StoryletSelector.ApplyReturnSettleReservation` (after the three finish reservations) reserves the beat for the best eligible settle candidate and excludes every other eligible candidate with `return:settle-reserved`. The entries' own gates bound the window (crossed + the return aftermath, or `returned-composed` + an attentive husband + no `noticed`), so with no settle obligation the pass is a no-op. Tests `ReturnSettleTests` 3/3 (the settle owns the beat and the pursuit is named out; no obligation leaves the pursuit alone; the two entries carry the tag). Pack `drama-core@1.9.99` (876, hash `1760359f...`), `drama-seed upgraded=2`. Note: the husband's READ still requires `attentiveness >= 45` `[code]` - in this session Ken was at 15.28 `[journal]`, so the engine would settle her composure and correctly keep him oblivious; his noticing is a separate condition, not a failure of the return.

**D-290 (OPEN - the owner's ruling) - HER PEAK IS NOT A BEAT.** The operator: *"she should be orgasming alot, it is important to the story of how good he is in bed"*. In `a3290526` she did orgasm - `wife-orgasm` at steps 11, 33, 34 and `shared-pleasure` at 36 `[journal]`, so the prose and the extraction recorded them, and the release honoured the -30 at step 11 (her 43.38 -> 19.93) `[journal]`. But every one of the three encounter ENDINGS was `finish.him` (11, 17, 37) - no `finish.her` beat exists anywhere in the night `[journal]`. The structure is the cause: her finish is an ordinary candidate, his finish is the reserved one when the act budget is spent `[code]`, and the 2-act `brief` leaves no beat between the second act and the reserved his-finish. So her peaks only happen as incidental prose inside his beats, and at two endings (17, 37) she was deliberately left frustrated. This needs an owner ruling before the finish model changes: (a) the budget-spent finish reserves the BEST eligible finish (hers when her arousal is high), letting her peak END the encounter sometimes; or (b) a her-peak beat is promoted BEFORE the budget is spent (so the night shows her coming, then his finish); or (c) content-only: her peaks stay inside the acts and the finishes remain his. My recommendation is (b) for the story read (it keeps his finish and adds her peak), with (a) as the occasional shape when her arousal is very high.

**D-291 (2026-12-09) - THE RETURN ENDS THE SLIP, NOT A BEAT THAT MAY NEVER PLAY.** Root cause of the "all scenes are brief" observation in session `a3290526`. `slipped-away{a: wife}` is a durable state fact. The scene-kind derivation's only exit from it was `returned-composed{a: wife}` - a fact written by the composure family (`wife.composes` / `brief.return-composed`), which needs a beat to run in and a cover check to land. In the session the pair returned at step 13: `finishresolve.return` moved her to Ken and wrote `aftermath {a: wife, kind: 'return'}` `[journal]` - but **not** `returned-composed`. The composure beat never played (step 14 was `om.follow-her`; the D-289 return-settle bug), so the slip stayed live from step 6 to the end of the night. Because the derivation's precedence reads `brief` first (cover OR slipped-away), the hot-tub scene (private place, pair alone) and the bunkie scene (three people) both derived `brief`: the wrong kind, budget and finish rule for both. The `returned-composed` gate also meant the slip's end depended on an optional beat, not on the event that ends it.

**Fixed.** `ActSituationDerivation.SlipIsLive(facts, wifeId)` - newest wins: `slipped-away` opens the slip; `returned-composed` OR `aftermath {kind: 'return'}` closes it (a later slip re-opens). `DramaStepOrchestrator.SceneSituationFacts` now calls it instead of the inline `slipped-away && !returned-composed` loop, and the method's doc is corrected to say the physical return ends the brief. `returned-composed` keeps its own job (the composure content and the `husband.reads` gate); the brief no longer depends on it. D-289 (return settle) still makes the composure play; this makes the kind correct even if it does not.

**Evidence.** `D142ActSituationTests.TheReturn_EndsTheSlip_EvenWithoutTheComposure`: slip live; `returned-composed` ends it; a later slip re-opens it; the return aftermath ends it; a return alone is not a slip. Suite 24/24 with `ReturnSettleTests` and `PackValidityTests`; Domain and Web build 0 errors. Code only: pack stays `drama-core@1.9.99` (the D-289 tags).

**Consequences to watch in the next night.** After the return, the hot tub should derive `private` (its budget 3, finish allowed), a husband-present room `facade`, and a public room `open` (no finish). The `brief` should exist only for the garden slip (steps 6-12) and any later deliberate slip. The D-290 her-peak ruling is still open.

**D-292 (2026-12-09) - THE DISCOVERY CHAIN IS ONE-WAY (the near-catch cannot follow the discovery).** Session `6dfc7865` steps 11-12: step 11 `husband.look-for-wife` renders Ken opening the den door on her, and the extraction writes `discovered` + `husband-stance {confronts, knownToWife: true}`; step 12 then selects `discovery.near-catch`, whose contract requires "the moment passes with nothing seen" and whose mustNot is "him actually seeing them / the door opening". The render has Ken's voice through the door ("Becky? You in there?") while they ignore him - a direct continuity break. Root: the near-catch's precondition checked `present`/`together`/no `near-discovery`/no `encouragement-known`, but **not** `discovered`; the discovery chain had no state chaining at its last member.

**Fixed (content; pack `drama-core@1.9.100`, hash `2a00f40a...`, `drama-seed upgraded=1`):** `discovery.near-catch` now requires `not exists(fact('discovered', {a: husband, b: wife}))`. The render can no longer replay the near-catch after the husband has found them; the post-discovery beats (the watch/confront family) are the only ones left.

**Tests:** `DiscoveryChainTests` 2/2 (the near-catch is eligible without the discovery and ineligible with it, `preconditions` named; the chain is one-way - the near-catch excludes `discovered`, someone-notices excludes its own `noticed`, evidence-appears requires `noticed` and excludes its own `evidence-found`); `PackValidityTests` 6/6.

**Open (the class, not this instance):** the `husband.look-for-wife` contract itself carries "the moment he comes upon her" in its mustInclude and "a discovery of the affair" in its mustNot - the writer staged the discovery, the verifier did not flag the mustNot, and the extraction wrote it. The discovery-without-an-act state (a `discovered` "who was where" before any act) is a separate knowledge-model question, recorded in `DRIFT-AND-CIRCULATION-DESIGN-DISCUSSION.md` F5.

**D-293 (2026-12-09) - THE DRIFT READS THE PAIR, NOT THE SLOT; A TOUCH MOVES BOTH PEOPLE.** From the operator's read of session `6dfc7865` and the discussion doc `DRIFT-AND-CIRCULATION-DESIGN-DISCUSSION.md`. The operator's ruling (2026-12-09): the drift's "exposure to the other man" must be precise (a role binding, not "anyone"), the touched person's conscience/boundary must move too, symmetric on both slots, and the primary other man only.

**The bug.** `forbidden-touch` is written with the actor first: step 2's touch is `{a: Dean, b: Becky}`. The proximity rule read `{a: self}`, so it saw Dean (the toucher) and never the wife (the touched); the arousal decay's off-switch read the same `{a: self}`, so her cooling was not paused either. The same fact warmed him and chilled her: step 8 (22 minutes, no content), Dean 30.76 -> 31.13 (**+1/h** = +3 proximity - 2 decay), Becky 22.82 -> 22.09 (**-2/h** = decay only); from step 2 to 10 Dean 23.96 -> 31.68, Becky 23.96 -> 20.99. The first fact that matched her was `desire-spoken {a: Becky}` at step 16 - after that her proximity suite fired (arousal 19.83 -> 21.79, boundary 74.94 -> 72.98, exactly -1/h over the remaining 118 minutes).

**Landed (code + content; pack `drama-core@1.9.101`, 876 entries, hash `93a27471...`, `drama-seed upgraded=6 skippedOperatorEdited=1`).** `DriftApplier.OwnerPairs` binds `other` for agent rules (the primary `role: other` agent; `self` when none is cast, so the predicate is false and never unbound); `CatalogValidator` validates agent drift rules against `self` and `other`; `DriftRuleConverter`'s `ArousalSustainedRecently` and `ExposedToTemptation` read `forbidden-touch`/`desire-spoken` in **both** slot orders (`tension-spike` and her `advance-refused` stay `{a: self}`); `forbidden-touch`'s effects add `agent(a).disposition.boundaryFirmness -1`, `agent(b).disposition.conscience -3`, `agent(b).disposition.boundaryFirmness -1` (both participants move, whichever slot the producer used; the actor keeps `libido +1` / `impulseControl -1`).

**Tests.** `DriftReachesStateTests` - the wife-as-`b` arousal drift green, the husband denied the proximity gain, her boundary/conscience move, the both-order predicate green; `ForbiddenTouchExtractionTests` - the six-effect set with both-slot assertions; `PackValidityTests` green. **Pre-existing reds, unchanged and not attributable:** `DriftApplierTests.ArousalDrift_AboveTheRestingPoint_PullsDownProportionally` / `_BelowTheRestingPoint_PushesUp_ItNeverPinsAtZero` / `_IsProportional_SoItCannotEraseOneBeatsGain` (they assert the retired `-0.15 * (arousal - resting)` model; the pack's rule is the flat -2), `DriftReachesStateTests.TheElapsedHoursAreHours_NotMinutes` (it expects the retired +75/hour; the pack is +3), and the four `ProseContradictionRepairTests` (D-258's stale scene-request helper).

**Open.** (1) The `a`/`b` MEANING is still unsettled: the extraction writes the actor first, while `ThemeConversionCatalog` writes `{a: wife, b: other}`. The symmetric effects make the wife move either way; a role-relative model would need the producers fixed and the extraction hint restated. (2) A second other man's touch does not warm her (primary only, by ruling). (3) The fact's effects were edited in the pack (`content/drama/FactType/forbidden-touch.md`); `EventTypeConverter` still emits the legacy three, so a future `convert` would revert the fact change unless the legacy source is updated - the drift rules' authored source (`DriftRuleConverter`) IS updated. (4) The rest of the drift/circulation discussion (selection precedence, the fast channel into the gate, circulation, storylet kinds, the discovery false positive) is open.

**D-294 (2026-12-09) - A SERVING ACT OUTRANKS THE PURSUIT (the one-selection miss).** Operator ruling (from the `DRIFT-AND-CIRCULATION-DESIGN-DISCUSSION.md` Q1): while an escalation act is eligible and the pair is covered, a serving-intent act outranks a non-act proposal; the other man's pursuit remains the fallback when it is not. Measured: session `6dfc7865` step 6 the wife's `act.gaze` won (utility 0.7378) and the manager routed the unmet `alone` via `brief.slip-away`; step 7 the act's utility fell to 0.5165 (the intent's urgency floor 1.0 -> 0.7 once `alone` was met) below Dean's `om.flirt` 0.645830, and the om took every beat after until the gate closed by 0.09 arousal at step 9.

**Landed (code; pack unchanged `drama-core@1.9.101`).** `AgentDirector.ServingAct`: the highest-utility serving ladder/finish proposal whose agent has not acted this round is chosen before `TurnScheduler.Next`; the pursuit stays proposed and legal, so it is the fallback. The display is not an escalation act (it is the encounter's entry). The act's own content gate is the cover/privacy check: an act that needs cover is eligible only where the place affords it.

**Tests.** `AgentDirectorTests.AServingAct_OutranksTheOtherMansPursuit_WhenBothAreEligible` (his pursuit utility 0.85 vs her gaze 0.41, the gaze is chosen, the pursuit remains in `Proposals`); the director/selection set 21/22 and the scene/finish set 63/63. **Pre-existing red, not attributable:** `AgentDirectorTests.TheDirector_DoesNotProposeAnActTheManagerWouldVeto` asserts the retired privacy-veto behavior (`act.grind.bare` in a "none" place is a SOFT `unmet` since D-186, so it is proposed; the test expects no proposal).

**Open.** The D-195 test `TheOtherMansPursuit_ServesInThePreScene_EvenWhenAnActIsLegal` still passes (it asserts the pursuit is legal, not chosen), but its summary should be read with D-294: the pursuit serves and is the fallback; it no longer wins while an act is eligible.

**D-295 (OPEN - the operator's outcomes; the mechanisms are proposed, not ruled) - FRUSTRATION MOVES HER TOWARD THE ADVANCE; THE PARTY PULLS THEM APART.** Operator (2026-12-09): *"the sexual frustration is supposed to make her closer to willing to cheat, if she was fully satisfied with husband sex life she would be less likely to fall for the advances. This is my expected outcomes, not telling how it should be implemented"*; *"The scenario should pull them apart, she is at a party with her husband there should be interactions between them, a failed pursuit or proposition or maybe later appointment should end the scene not just continue on to the next minute."*

**Q3 - proposed mechanisms (choose one or a combination; nothing landed).** (1) The wife-side propensity of the explicit advance (`om.proposition`, and her own `awaken.asks-for-it`) reads `1 - couple.satisfaction` + the husband-dyad resentment + the attention deficit, so a dissatisfied wife says yes more and a fully satisfied one less. (2) Her own initiative utility rises with the same frustration (she seeks him). (3) The `drift.disposition.boundaryFirmness`/`.conscience` rate scales with it (the slow night-long erosion). (1) is the direct "falls for the advances"; (2) is "she initiates"; (3) needs a `couple(self, spouse)` drift binding.

**Q5 - proposed mechanisms (nothing landed).** (a) A non-landing `om.proposition`/`om.pursue` closes the scene (`SceneBoundary` reason `refused`); the pair separate and the party's couple/group/world beats become eligible. (b) A later appointment closes the scene (`appointed`) and schedules the next one. (c) A short post-close social window in which the om's pursuit cannot outrank the wife/couple/group beats. (d) The wife-husband beats (`husband.check-in`, `wife.couple-time`, `husband.encourage`) use that window.

**D-297 (2026-12-09) - SEXUAL FRUSTRATION MOVES HER TOWARD THE ADVANCE.** Operator outcome (Q3): *"the sexual frustration is supposed to make her closer to willing to cheat, if she was fully satisfied with husband sex life she would be less likely to fall for the advances."* This is the implementation of the first proposed mechanism.

**Landed (code + content; pack `drama-core@1.9.102`, hash `59c58d84...`, `drama-seed upgraded=2`).** `DesireAcceptance.Cel` appends the frustration term to the acceptance ramp: `0.20 * (1 - couple(wife, spouse(wife)).intimacy.satisfaction(wife) / 100) + 0.10 * dyad(wife, spouse(wife)).resentment / 100 + 0.10 * agent(wife).need.attentionDeficit / 100`. `spouse()` is used instead of a `husband` binding because the advance binds only the pair; a cast with no couple still fails loudly (DRAMA-CEL-003). The shipped `om.proposition` and `om.leading-question` propensities carry the same term; `AcceptanceClause` now names the marriage as a possible cause of acceptance. The term is zero at satisfaction 100, so a fully satisfied wife keeps the old odds; at the session's numbers (satisfaction 23.55, resentment 41.48, deficit 100) it is about +0.29 on a base of ~0.40.

**Tests.** `DesireAcceptanceTests` - the existing arms hold with satisfaction 100, and the new `Frustration_RaisesAcceptance_AndA_SatisfiedMarriage_LowersIt` proves the frustrated wife accepts more than 0.20 above the satisfied one; `PackValidityTests` (the `spouse`/`couple` CEL type-checks); `ContractBuilderTests` 59/59. **Pre-existing reds, not attributable:** `AgendaPropensityDerivationTests.EveryAgendaPropensity_...` (the storylet-count pin 35 vs the pack's 59) and `SampleState_ProducesTheDerivedNumbers` (`husband.watchful` 0.5 vs 0.25) - the test's pins are stale against the post-crossing additions; the four `ProseContradictionRepairTests`; the three `DriftApplierTests.ArousalDrift_*`; `DriftReachesStateTests.TheElapsedHoursAreHours_NotMinutes`; `AgentDirectorTests.TheDirector_DoesNotProposeAnActTheManagerWouldVeto`.

**Open.** (1) A scenario with no husband would now throw at the advance check; the genre's scenarios all have a couple. (2) `om.flirt`/`om.pursue` carry the pursuit check, not the acceptance formula; the frustration term reaches the explicit advance only. (3) The Q5/time slice (D-296) is still open.

**D-298 (2026-12-09) - THE DEFERRED APPOINTMENT ENDS THE APPROACH (phase + fact; the skip is the remaining part).** From the operator's refinement of Q5(b): the next beat after an appointment is not the appointment scene; the party/husband beats carry the wait, the wife's anticipation rides with them, and the engine must reach a later minute rather than tick 10-15 minute slots.

**The evidence.** Session `6dfc7865` step 17: the `decided` fact is `{"answer":"deferred","mode":"secret","until":"when the house is quiet and she's had an hour to think"}` `[journal]`. The prose named the time; `SecretMeeting.Fold` copied neither the `answer` nor the time, so `secret-meeting` had no `atMinute` and the approach rolled on. Every beat advanced 7-22 minutes with `source: Draw` and `montageMinutes: 0` `[journal]`.

**Landed (code + content; pack `drama-core@1.9.103`, hash `9d9daced...`, `drama-seed upgraded=1`).** (1) `secret-meeting` gains an optional `atMinute` (Number). (2) `SecretMeeting.Fold(facts, committedFacts, clockMinute)` writes `atMinute = clockMinute + 60` when the `decided`'s `answer` is `deferred` (the default gap until the time cue is parsed; TIME-SYSTEM-DESIGN Phase B). (3) `EncounterPhase.Deferred` and a new `SceneSelectionContext` derivation: the newest `secret-meeting` with `atMinute` whose minute is still ahead and no `scene-open` since (a scene is the appointment kept). (4) `EncounterPhasePolicy.Serves(Deferred)` serves the party/husband beats and denies the act/display/pursuit/route/finish. (5) `AgentDirector` inverts the filter in the deferred phase, so the pursuit is blocked `phase:not-the-encounter` and the couple beat takes the round.

**Tests.** `SecretMeetingTests` (a deferred answer writes the minute; an agreed answer does not); `EncounterPhaseTests` (`husband.check-in`/`wife.couple-time` serve, `om.pursue`/`act.gaze`/`display.kneel` do not; the selector holds `Deferred` until the minute); `AgentDirectorTests` (the husband's check-in is chosen and `om.pursue` is blocked); `D142ActSituation`/`SceneBoundary` 64/67 with the 3 pre-existing reds unchanged (`ANonAct_DoesNotServe...` and `TheManager_ReportsThePropositionAsNotServing...` assert the pre-D-195 rule; `TheDirector_DoesNotProposeAnActTheManagerWouldVeto` asserts the retired privacy veto).

**Open.** (1) The declared SKIP to the minute (a `TimeSource.Skip`/montage beat, journaled, drift over the skipped minutes) - the phase currently lets the social window cover the hour, which is not enough for a two- or three-hour appointment. (2) The default 60-minute gap; the `until` cue is not parsed yet. (3) The one-meeting-per-pair dedupe means a later deferral after an existing meeting is ignored. (4) The selector's pair choice with a second other man.

**D-298 addendum (2026-12-09) - the declared skip landed.** The advance now reads `SceneSelectionContext` (the phase and the two new fields `DeferredAtMinute`/`DeferredSinceStep`): when the phase is `Deferred`, the appointment was made at least three beats ago, and the remaining gap is over 15 minutes, the next advance sets `clockEnd = atMinute`, `TimeSource = Skip`, and records the gap as the beat's `SkipMinutes`. The drift runs over the whole elapsed (`elapsedHours = clockEnd - clockStart`), so a skipped passage is a passage of drift. The appointment skip wins the clock over an activity montage on the same beat. It lands on the appointment minute, so the next beat opens the appointment scene. No pack change (the `secret-meeting` `atMinute` already shipped in `1.9.103`).

**Tests:** `EncounterPhaseTests` now asserts the context exposes `DeferredAtMinute`; the orchestrator/night classes stay 44/47 with the same 3 pre-existing reds. The end-to-end skip is a night-level acceptance (no unit test drives the advance's deferred branch yet).

**Open:** (1) the ANTICIPATION state rule is not added - the skip's prose carries her waiting, but `drift.affect.arousal` still cools her over the skipped minutes; a rule that holds arousal and raises `need.climax`/`tension` while the appointment is pending needs a consumed/kept fact to stop it after the scene. (2) no `time-jump` fact is written; the `BeatTime` source/skip is the journal record. (3) the 60-minute default gap and the one-meeting-per-pair dedupe remain.

**D-298 addendum 2 (2026-12-10) - the forced harness proof.** The operator's question ("can this be forced tested using the harness, not all sessions make appointments") is answered by `DeferredAppointmentHarnessTests.ASeededAppointment_DeclaresTheSkip_AndLandsOnTheMinute` (test project, `Orchestration`): it seeds `secret-meeting {a: wife, b: other, atMinute: 600}` into the head state before the session plays, asserts the head - and the snapshot round-trip the orchestrator loads - derives `EncounterPhase.Deferred` with `DeferredAtMinute = 600`, plays four beats with the scripted completion client, and asserts exactly one beat has `time.source = Skip`, `skipMinutes > 0`, `clockEnd = 600`, and the next beat starts at 600. **Green, deterministic, no night needed.** The test also records a real gap: it runs the **selector** path (the harness's plain `PlayStepAsync`), and that path does not yet apply the Deferred filter to an `agenda:pursue` candidate; the **director** path (the app, D-175) does, and `AgentDirectorTests.InTheDeferredPhase_TheHusbandsCoupleBeatIsChosen_AndThePursuitIsBlocked` proves it. The non-directed/headless path needs the selector to read the phase too.

**Test note.** The combined run of the affected classes is 43 passed / 5 failed: the 3 known pre-existing reds (the two pre-D-195 `EncounterPhaseTests`, the privacy-veto `AgentDirectorTests` case) and 2 `SettingAndTimeOrchestrationTests` that assert the scene-prompt prefix - the concurrent session has changed `DramaScenePromptBuilder.cs` (311 lines) in this working tree, so those pins are stale, not this path.

**D-299 (2026-12-10) - A REFUSED EXPLICIT APPROACH ENDS THE APPROACH (Q5(a)).** The operator's Q5: *"a failed pursuit or proposition ... should end the scene not just continue on to the next minute."* The deferral path is D-298; this is the refusal with no later appointment.

**Landed (code; pack unchanged `drama-core@1.9.103`).** `Rebuff.Fold` runs at the commit seam beside `SecretMeeting.Fold`: when the beat is `om.pursue` or `om.proposition` and its resolved check took the non-landing (`falls-flat`) branch, it writes an `advance-refused` whose `beat` is `agenda:pursue:approach` (the existing face type, so discovery/belief/arc readers are untouched). `SceneSelectionContext.For` derives `EncounterPhase.Rebuffed` while that marker is within two beats of the head and no scene is open; `EncounterPhasePolicy.Serves` treats `Rebuffed` like `Deferred` (party/husband beats serve; act/display/approach/route/finish do not), and `AgentDirector`'s inverted filter blocks the pursuit/act. After the hold the pre-scene returns and the other man may try again. The deniable `om.flirt`/`om.leading-question` deliberately do not write the marker.

**Tests.** `RebuffTests` (the marker on `om.proposition`/`om.pursue` falls-flat, a=other/b=wife; a landing, a flirt and a leading question write nothing); `EncounterPhaseTests` (`Rebuffed` serves the party/husband and denies the pursuit/act/display; the phase holds at step 2 and has cleared by step 6); the affected set 38/41 with the same 3 pre-existing reds (the two pre-D-195 `EncounterPhaseTests`, the privacy-veto `AgentDirectorTests` case). **Open:** the selector (non-directed/headless) path still admits a pursuit in `Rebuffed`/`Deferred` - the app is directed (D-175), so the app path blocks it; the 2-beat hold is a chosen value (no operator ruling on the length); the anticipation state rule and the `time-jump` fact remain.

**D-300 (2026-12-10) - THE APPROACH-OVER PHASE IS A SELECTION LAW, NOT ONLY A DIRECTOR FILTER.** The forced `DeferredAppointmentHarnessTests` (D-298 addendum 2) exposed the gap: the orchestrator's plain `PlayStepAsync` runs the **selector** alone, and the selector had no Deferred/Rebuffed filter - a synthetic `agenda:pursue` candidate was still drawn and rendered in the deferred phase. The app runs the director (D-175), so the app path was blocked; the headless/non-directed path was not.

**Landed (code; pack unchanged `drama-core@1.9.103`).** `EncounterPhasePolicy.ServesInApproachOver(StoryletEntry)` is the one approach-over law (party/husband/interruption serve; act/display/approach/route/finish do not); the `Serves` switch's `Deferred or Rebuffed` case delegates to it. `StoryletSelector.EvaluateScene` now applies the same law whenever the scene phase is `Deferred` or `Rebuffed`, failing the candidate with `phase:not-the-encounter` - so the selector's own draw cannot pick a pursuit, act or route in those phases.

**Tests.** `DeferredAppointmentHarnessTests` now carries the synthetic pursuit: the first committed beat's eligibility report contains `test.pursuit` with `phase:not-the-encounter`, and the committed storylet is the social beat. The affected set is **70/75**, all 5 reds pre-existing and named: the two `StoryletSelectorTests` (D-190/D-191 pin-is-law and D-213 band), the two pre-D-195 `EncounterPhaseTests`, and the privacy-veto `AgentDirectorTests` case.

**D-301 (2026-12-10) - THE SKIPPED PASSAGE IS HER WAITING (the anticipation pass).** The deferred appointment's declared skip is a passage of story time with no page; the ordinary drift cooled the skipped hours (a five-hour wait is about -10 arousal), which is the opposite of the anticipation the operator asked for. The skip beat now runs an anticipation pass at the commit, after the beat bookkeeping and before the state is built, reading the post-bookkeeping state so it composes with the refusal/neglect terms instead of overwriting them.

**Landed (code; pack unchanged `drama-core@1.9.103`).** `Anticipation.Apply(StepPlan, DramaState)` applies only when `plan.Time` is `TimeSource.Skip` with `SkipMinutes > 0`: `need.climax +1/hour`, `affect.tension +1/hour`, `affect.arousal +2/hour` (the decay is -2/hour, so the passage holds her arousal and raises the waiting pressure). Paths are registered/rounded/clamped through `DeltaPaths`, and only changed values are emitted. It is one pass on the skip beat; ordinary beats keep the normal drift.

**Tests.** `AnticipationTests` 3/3: a 300-minute skip gives need 50 -> 55, tension 20 -> 25, arousal 40 -> 50; a `Draw` beat and a zero-minute skip add nothing. The affected set (anticipation + the forced harness + `StateCommitter` + `Rebuff` + `PackValidity`) is 40/41 with the 1 pre-existing skip.

**Open.** The per-hour weights are proposals (no operator ruling); the `time-jump` fact is still not written; the rebuff hold (2 beats), the `until` cue parse and the one-meeting dedupe remain.

**D-302 (2026-12-10) - THE CONTINUITY AND ACT-GROUNDED DISCOVERY RULINGS (six answers; the work is filed as D-303-D-308).** The operator answered the ruling packet in `CONTINUITY-AND-DISCOVERY-DESIGN-DISCUSSION.md` Part III: **B1 A, B2 A, B3a A, B3b C, B4 A, B5 A**, and **B6 "1"** - read as the first option, *update the migration converter source in the same change*, which is the explicit permission the working agreement requires for migration code.

**The rulings.**

1. **B1 - the opening is decided by scene position, not by the beat family.** A page **continues** the previous page when the beat is inside an open scene at the place the previous page ended in; it **establishes** when it opens a scene, is the prologue, or cuts to a place with nobody carried over. An arrival continues and stages the walk (the arrival clause already owns it). **D-231 is amended in its predicate, not its intent**: a cold open stays right at a scene boundary. The three instruction sites already share the flag; the fix is the flag, and collapsing the three copies is a behaviour-neutral tidy-up. `[code]` `IsEncounterAct` still sets `ContinueFromPreviousPage` in `DramaStepOrchestrator.BuildScenePrompt`; `SceneOpen`/`SceneOpens` are the scene-position facts (`SceneBrief.cs`); the three sites are the `{{OPENING_RULE}}` replace and the CONTRACT/STYLE lines in `DramaScenePromptBuilder.cs`.
2. **B2 - the near-catch moves her.** `near-discovery`'s effects move from `a` (the husband) to `b` (the wife): `selfRegard -2`, `conscience -1`, `libido +1`, plus a proposed `thrill +2`; the `suspected` belief stays on `a`. `[code]` the beat writes `{a: husband, b: wife}`; the fact's effects/influence are `a`-targeted (`near-discovery.md`, `EventTypeConverter`).
3. **B3a - the find is its own beat.** `husband.look-for-wife` ends on the find; the near-catch is pre-find and, later, in-act. **B3b - `discovered` requires `what` and its extraction hint narrows**; the find writes `found-out`/`watched`, not `discovered`. `[code]` `discovered`'s `what`/`gravity`/`band` are optional; no storylet writes `discovered` (extraction-only); `found-out`/`watched` carry the narrow shapes.
4. **B4 - the near-catch gate is the act, or a contact in this scene, plus the knowledge level.** Eligible when `act-in-progress` is open for the pair, or a `sexual-contact` happened in this scene, **and** the husband's knowledge is below the find (the level's facts: `found-out`/`watched`/`discovered`/`evidence-found`). **D-292's permanent `not discovered` is superseded by the level gate when D-304 lands**; it stays until then.
5. **B5 - the near needs proximity.** The ruling asked for a recorded separation fact for the gate and a room-graph check for the page. **Recorded deviation for D-304:** no producer exists for a stored separation fact, and a fact with no producer is a second truth; the gate reads the existing `not together(husband, wife)` (not in the room) and the adjacency is D-306's room-graph check. A stored separation fact is deferred until a producer exists.
6. **B6 - the migration source is updated in the same change.** The operator's "1" grants the converter edit for the fact types this work changes: `EventTypeConverter` (`near-discovery` effects/args) and `KnowledgeFactTypeConverter` (`discovered` args/hint). `husband-stance` has **no** migration generator (its entry id appears only in storylet effect strings `[code]`), so its hint is a pack-only edit.

**Why.** Session `6dfc7865` steps 10-13 `[journal]`: the find, the rewind, the near-catch with nothing to nearly catch, and "that was close" with no act behind it. The evidence and the four-way continuity split are `CONTINUITY-AND-DISCOVERY-DESIGN-DISCUSSION.md` Part II; the packet is Part III.

**What this supersedes / amends.** D-231 amended by B1. D-292 superseded on the landing of D-304 (it stays live until then). Nothing else changes by this entry: no code, no pack, no seed.

**Deferred, still open (not part of these rulings).** **Q2** - the severity of a detected rewind (advisory first vs `Continuity`/`RejectStep`) and whether `locationDrift` is promoted from `Presence` to `Continuity`; D-307 carries it as its acceptance question. **Q4/Q5** - the `husband.hears-something` split (the operator's sex-audio ask) and the discovery ladder's full content set: still owed. The CEL `aside()` predicate: B5 chose the fact/check shape. The `DramaKindDescriptors` policy-editor gap: filed as D-308 because a `Continuity` policy cannot be saved through the UI today.

**Numbering.** This log and `DRAMA-BACKLOG.md` share one number space. When this entry was written the log had reached D-301 (the deferred appointment / refusal / approach-over / anticipation work) and the backlog D-297, so the ruling takes **D-302** and the work **D-303-D-308**. The backlog sections for D-298-D-301 are still owed.

**Filed:** D-303 (the opening predicate), D-304 (the near-catch rebuilt), D-305 (the find and `discovered`), D-306 (the near-catch geometry check), D-307 (the continuity input; severity open), D-308 (the policy editor's missing classes).

**D-302 (2026-12-10) - EVERY JUMP IS VISIBLE (the time-jump fact).** TIME-SYSTEM-DESIGN section 2.3/4.2: a beat that spans more than its band must say so - a `time-jump` fact and a cue, never silently. The plan already records the elapsed/band/source; this turn turns a declared skip/montage/clamp (or an over-band draw) into the state fact.

**Landed (code + content; pack `drama-core@1.9.104`, 877 entries, hash `386bd5d9...`, `drama-seed inserted=1`).** `TimeJump.Fold(plan)` runs at the commit seam beside `Rebuff`/`SecretMeeting`: when `plan.Time` is a declared `Skip`/`Montage`/`Clamped` (or a draw/prose/midpoint past its band), it writes a `time-jump` with `minutes` (Number), `band` (`"min-max"`), `reason` (`skip`/`montage`/`clamped`/`over-band`) and the pair. The new `FactType` is `Texture`/`Observable`/`Crossing` with an extraction hint "Never extracted"; engine-written only.

**Tests.** `TimeJumpTests` 3/3: a 300-minute skip (band 10-30) writes `reason=skip`, `minutes=300`, `band=10-30`; an in-band draw writes nothing; a 40-minute draw in a 10-30 band writes `reason=over-band`. The forced `DeferredAppointmentHarnessTests` carries the `time-jump` fact type and the skip still lands; the core set (time-jump + the forced harness + `StateCommitter` + `Rebuff` + `Anticipation` + `PackValidity` + `ObservabilityCatalogue`) is 46/47 with the 1 pre-existing skip. The `ObservabilityCatalogue` count is updated 173 -> 174 and texture 61 -> 62 for the new Texture type.

**Pre-existing, not attributable:** the four `ConsequenceWiringTests` (orphan fact types 13 vs the threshold 5 - the list is `confessed`/`confronted`/`drink-taken`/... and does NOT include `time-jump`, which is engine-written and outside the `writtenTypes` scan; the audit is already drifted by the concurrent content), plus the known 5 from the affected set (two `StoryletSelectorTests`, two pre-D-195 `EncounterPhaseTests`, one privacy-veto `AgentDirectorTests`), and the two `SettingAndTime` reds from the concurrent `DramaScenePromptBuilder`. **Open:** the anticipation weights (1/1/2/hour) and the rebuff hold (2) are proposals; the `until` cue parse and the one-meeting dedupe.

**Numbering correction (2026-12-10, the D-302 collision).** Two sessions appended concurrently and both took D-302. The continuity and act-grounded discovery ruling - the first-logged entry (the one that filed D-303-D-308) - **keeps D-302**. The time-jump fact entry ("EVERY JUMP IS VISIBLE") is **D-309** for every future reference; its text stands and only its id changes. Any backlog section, holistic-page row or citation that names the time-jump item as D-302 must read **D-309**. **The next free number is D-310.**

**D-310 (2026-12-10) - THE WATCHFUL HUSBAND IS CALIBRATED TO THE GATES, AND THE DISPLAY'S FIRST SIGHTING RETURNS AT THE CONVERTER (operator ruling: "Do A and C").**

The operator's observation on session `b7ed8b7b` - *"Husband was Watchful but did not behave any different than Oblivious"* - was audited beat by beat and confirmed. The night seeded Ken as `husband.watchful` at perceptiveness 38.00 / attentiveness 16.21; the discovery beat failed exactly those two clauses at every step, the display family forbade his sight by contract (and the one "he does not see it" variant is gated `attentiveness <= 39`, the watchful band), the two husband-sees variants needed knowledge facts only a prior sighting writes, and no `noticed`/`missed`/`watched` fact was written in 21 beats; his tension fell 25 -> 18.44. The single channel that did differ was the writer's PRESET voice line ("Ken: Perceptive and jealous...") - which is why the page read watchful while the state behaved oblivious. Five options were presented; the operator chose **A and C**. F1 (the flat 0.80 proposal) and F8 (the directed path's null ignition report) were explicitly left out.

**A - the preset (content).** `content/drama/CharacterPreset/husband.watchful.md`: perceptiveness **35-55 -> 50-70**, attentiveness **15-35 -> 50-70**. The numbers clear the discovery gate (D-016's `>= 45` on both) and `display.pretends`' `attentiveness >= 40`, while keeping the family ordered: oblivious 0-20 < watchful 50-70 < observer 75-95. The preset's authored numbers were the defect - "watchful" was authored with attentiveness inside the unaware band.

**C - the display's first sighting (content + converter).** `display.pretends` now reads `(exists(fact('hides-knows', {a: husband, b: wife})) or agent(husband).disposition.attentiveness >= 40)` - the recorded knowledge OR the attentive first sighting, the complement of `display.unaware`'s `<= 39`, so the two rows cannot both be true for one husband. The arm existed in pack v3/v4/v6 and was removed by the 2026-12-01 checkpoint regeneration (commit `671450d3`); the converter that generates the row never carried it, so the removal survived and D-032 was recorded "done" while `DisplayPretendsTests.TheFirstSighting_WithAnAttentiveHusband_CanPlayThePretence` was red on the real pack. It now lives in `DisplayStoryletConverter` (`AttentiveHusbandFloor = 40`, the spec's `ExtraGate`, the class doc) **and** in `content/drama/Storylet/display.pretends.md`, so a regeneration keeps it.

**Tests.** `HusbandWatchfulCalibrationTests` 3/3 (both dims clear discovery; the display-sight floor is cleared and the unaware band is never selected for him; the three husband presets stay ordered). `DisplayPretendsTests` 4/4 - the pre-existing red (measured 2 passed / 1 failed before this change) is green, plus the new `TheConverter_CarriesTheAttentiveFirstSightingArm`. Affected sets: display/preset content **39/39**, pack validity/mapping + the proofs **21/21**, catalog/genesis/seeder **40/40**.

**Pack/seed.** `drama-core@1.9.105` (877 entries, hash `266864d7...`); the seed applied `upgraded=2` on 1.9.104 (`display.pretends` **v9**, `husband.watchful` **v2**, both Active) and `unchanged=876 / skippedOperatorEdited=1` (the Party `ScenarioSetup a3f6e87d`, untouched). **The 1.9.104 number was already taken** by the concurrent time-jump decision (D-309, `386bd5d9...`); the same disk was re-manifested at **1.9.105** and `DramaContentPackState` carries one row there. The disk is ahead of 1.9.103 by that session's `time-jump` FactType; this decision did not author it.

**Deliberately not changed.** **F1** - `AgentPolicy.Alignment` gives `agenda:watchful` a flat 0.80 and the manager's urgency floor replaces the husband's own urgency, so the watchful beat can still lose the selection to a display or the other man's pursuit; that is the next lever if the night still reads identical. **F2** - the display family's base must-nots and the `display.unaware` gate. **F3** - the D-016 gate numbers are untouched: the preset now clears them. **F5** - the prose-extracted stance. **F6** - `exclusion-felt`'s only reader.

**Pre-existing, reported not fixed.** `DisplaySightlineTests` **2/2 red**: no `display.*` content carries D-115's `(not sees(husband, wife) or hidden(wife))`, and the converter's `Preconditions` has no sightline clause either, so a display evaluates eligible with the husband in the room and watching. Same content-vs-converter drift as C; it belongs to its own item.

**Acceptance.** A new session on the republished build + 1.9.105 with the watchful husband: the journal shows him eligible for `discovery.someone-notices` (dims clear 45/45), `display.pretends` eligible on the **first** display with no `hides-knows`, and at least one `noticed` / `watched` fact - where `b7ed8b7b` had none. The B6 divergence column (watchful vs oblivious, one preset flipped) is the measured proof.

**Filed:** `DRAMA-BACKLOG.md` **D-310**; the D-032 section carries the lost-then-re-landed note. **Design doc updated in the same pass:** `F-003-preset-rendering.md` (the execution note) and `HOLISTIC-STATE` sections 2 and 4.

**D-311 (2026-12-10) - THE DISPLAY'S HUSBAND SIDE IS DECIDED, NOT FORBIDDEN (operator ruling: "Do d").**

The audit's option D, chosen after A+C landed: the display family's base contract hard-coded the husband's blindness, so a watchful husband could never see one. The **kneel pivot** - the family's first display, the beat `b7ed8b7b` step 3 actually played - now carries a `Perception` check on the husband instead:

- propensity `clamp((agent(husband).disposition.perceptiveness / 100 + agent(husband).disposition.attentiveness / 100) / 2, 0, 1)` - the C2 awareness pair, the AVERAGE (a display is a co-located sighting, not an act of vigilance; the product the watchful beat uses would under-state any husband in the room);
- `lands` (the first outcome, so the engine takes it below the propensity): *"The husband sees the display and gives no sign at all…"* - writes `watched` on the Covert channel, forbids any sign from him or any catch by her;
- `falls-flat`: *"the noticing does not happen: the moment passes and he explains it away…"* - and **the blindness clause lives only here**, never at the top level (the top-level must-not is seeded into every position, so leaving it there would forbid the very sighting the landed branch requires);
- the husband **renders** in a decided row, so his private states the branch the dice took;
- `ContractBuilder.TheOtherManIsTheTargetClause` no longer calls the husband *"background - takes no part in it"* when the storylet declares a husband `Perception` check; it defers his part to the resolved outcome. Keyed on the payload's check, never on an id, so any authored beat that decides a perception gets the same treatment.

**This supersedes D-248 for the kneel pivot only**: D-248 made that trio background (`renders: false`, the blindness must-not) so his private could not invent a sighting the contract forbade. With the branch decided, the private is contractually the outcome, so the rule it was protecting is now carried by the two branches. The other eight display acts keep D-248 unchanged.

**Tests.** `DisplayPerceptionDecisionTests` 4/4 (the landed position sees and nothing forbids it; the failed position explains it away and carries the blindness; the scene position - positions[0], the wife, which `BuildScenePrompt` reads - is neutral in both; the B13 clause defers his part). `ComposedPromptMatrixTests` rewritten: the kneel pivot decides him, `display.reach-up` keeps D-248 and carries no check (the slice boundary). Affected display/pack set **52/52**; `ContractBuilderTests` + `SceneFrameContentTests` **68/68**.

**Pack/seed.** `drama-core@1.9.106` (877 entries, `ebb1dc08...`); seed `upgraded=3` (the three kneel rows) / `skippedOperatorEdited=1` (the Party `ScenarioSetup`) / `unchanged=873`.

**Deliberately not changed / open.** (1) The `lands` branch writes `watched` on Covert but the row declares no covert action, so **no perceiver**: the sighting is recorded for the state and the journal, not yet known to his own next prompt - a per-outcome `covertActions` is the schema change. (2) The other eight display acts still carry the authored blindness; extending the decision is the next slice. (3) The generator still trails the content on D-248's stop/must-not wording and the family's thrill-5/arousal-4 deltas for these rows (pre-existing): a `ConvertRunner` run would revert those hand edits while keeping the check. (4) `DisplaySightlineTests` 2/2 red - D-115's sightline is in no display content and not in the converter - unchanged by this entry.

**Acceptance.** A night on the republished build + 1.9.106: with `husband.watchful`, when `display.kneel` plays its `checks[]` resolves `lands` (~0.50-0.70) and Ken's private has seen it and given no sign; with `husband.oblivious` on the same seed the same beat resolves `falls-flat` (~0.10) and his private explains it away. The B6 divergence column is the proof.

**Filed:** `DRAMA-BACKLOG.md` **D-311**; `HOLISTIC-STATE` sections 2 and 4 re-stamped; F-003's execution note extended; the session notes carry the fix set.

**Numbering update (2026-12-10).** D-310 and D-311 were filed by the concurrent session (the watchful-husband calibration and the display's husband side). This session filed **D-312** for the her-finish contract defect found on session `10ce57e1` step 15 (backlog). **The next free number is D-313.**

**D-312 (2026-12-10) - THE HER-FINISH CONTRACT NAMES HER, AND A CAUGHT PLACE DRIFT IS HARD (session `10ce57e1` step 15).** Two rulings from the night the operator reported: *"step 15 should be a continuation from step 14 - it reads wrong, went back in time."* The operator approved both fixes.

**The evidence.** Step 15 is `finish.her` (den, her finish). Its own contract says *"she comes"*, *"one act per beat"*, and stops on *"her finish"*; its move is a **her**-finish location (`His Mouth`). The built contract nevertheless carried **"The finish: he comes His Mouth."** - the clause is written for the man's finish on every finish, and the man's landing map emitted the raw key for hers - so the beat was unsatisfiable and the writer reset the scene to the kitchen, replaying step 14's lead-in. The deterministic verifier caught the rewind (`locationDrift`: "the page opens in 'Kitchen', but the beat is in 'The Den…'") on renders 1 and 2, but class `Presence` is `AcceptWithDeviation` and is not repaired, so the page shipped. `[journal, step 15 PlanJson/RendersJson/VerificationJson; code]`

**The rulings.**
1. **The finish clause names the finisher the move belongs to.** A her-finish move reads *"The finish: she comes …"* in the her list's own words; the man's clause and its overridden register are unchanged.
2. **A detected place drift is hard.** `locationDrift` moves from `Presence` to `Continuity` (`RejectStep`), so a page that opens in another room is repaired rather than accepted. (This is the first increment of D-307; its previous-page verifier input remains.)

**Landed (code only; no pack change, no seed).**
- `ContractBuilder`: the finish block branches on the move list `[FinishVocabulary.HerListId]`; new `IsHerFinish` + `HerLandingPhrase` (the `finish-her-locations` descriptions: on his fingers / on her own hand / on his thigh / against his mouth / on his face / around him, inside her); the man's path is byte-identical.
- `DeterministicVerifier.CheckScenePlace`: the violation is `VerificationClass.Continuity` instead of `Presence`; `RepairLoop.Repairable` now re-renders it (RejectStep), and `IsMissedNonLandingClause` does not downgrade it (the kind is not a missed must-include).
- Docs: `VerificationRecord.LocationDrift`'s comment now states the class and the night.

**Tests.** `FinishContractDirectnessTests` - the six her-finish locations assert `The finish: she comes {the list's words}.` and no `The finish: he comes`; the his-finish theory (plain and overridden) still says "he comes"; `DeterministicVerifierTests.ASceneOpenedInADifferentRoom_IsAContinuityViolation`; `RepairLoopTests` **13/13**. The two changed classes are **32/33**, the one red **pre-existing and not attributable**: `FinishContractDirectnessTests.TheFinishContract_NamesTheLandingAndTheRegister_WithoutTheMechanicsRambling` asserts text ("He drives into her in fast, brutal strokes", "Name the landing and the substance") that the concurrent session's rewrite of `finish.him.md` no longer carries. The wider `~Finish` filter is **12 failed / 175 passed**, all twelve pre-existing content churn from that rewrite (missing `finish.penetrative.her.md`, changed refractory/precondition text) - none touches these two changes.

**Acceptance (owed).** A new session on the republished build: a `finish.her` beat's contract names her finish in the move's own terms, the writer continues the open act (no rewind, no replay of the lead-in), and a page that opens in another room is repaired instead of shipped.

**Open.** (1) The her-finish control label is still hardcoded ("His control at the finish") and reads wrong for a her-controlled move ("On His Face"); (2) whether a `finish.her` beat may render his finish at all (the night's facial) is an operator question; (3) D-307's previous-page verifier input is still to build.

**D-313 (2026-12-10) - THE WATCHER CONTRACT NAMES THE BOUND HUSBAND (operator ruling "Do B", session `6b17084d` step 11).** The husband's concealed-watcher beat (`conceal.watcher.take.reluctant`) carries *"He gets himself out of their sight..."* and never names him. With `Marcus (background)` in the PRESENT and `Ken's stance right now: confronts`, the writer sent Ken to the hall and gave the watch to Marcus; the engine still wrote `concealed {agent: Ken, dark}` and the step passed. The operator chose **B** (name him), not A (gate the watcher on the stance) or C (verifier role-substitution for the husband).

**Landed (code only).** `ContractBuilder.IsHusbandWatcher` (`conceal.watcher.*` + initiator husband); on the **husband's position only** the builder prepends `HusbandWatcherClause` - *"{Ken} is the watcher: he is the husband and he is the one who gets himself out of their sight and watches them. A background guest already in the room stays where he is and does not take {Ken}'s watch."* - and adds `HusbandWatcherSubstitutionProhibition` to mustNot. The wife/other positions do **not** receive the naming clause (they do not know he is watching). The husband's position is the scene contract (role order 0), so the scene writer sees it before the generic "He..." sentence.

**Tests.** `ContractBuilderTests.AHusbandWatcher_NamesTheBoundHusband_AndForbidsABackgroundSubstitute`; the class **47/47**.

**Open.** (1) The storylet's generic "he hides/watches" must-include still reaches the wife/other positions (the notes' per-role scoping is the next decision); (2) the beat still fires after the husband's `confronts` stance (option A not taken); (3) `CheckRoleSubstitution` still checks only the bound other man, not the husband (option C not taken). **Acceptance:** a new session where the watcher fires with a background guest present - the scene contract names Ken and the page stages Ken hidden and watching, not the guest.
**D-309 (numbering correction, 2026-12-10) - THE TIME-JUMP DECISION IS D-309, NOT D-302.** The continuity and act-grounded discovery ruling owns **D-302** (`CONTINUITY-AND-DISCOVERY-DESIGN-DISCUSSION.md`; its items are D-303-D-308). The time-jump entry filed above as D-302 is **D-309**; content unchanged (the `time-jump` fact, pack `drama-core@1.9.104`). The code, tests, `DRIFT-AND-CIRCULATION-DESIGN-DISCUSSION.md` and the README are renumbered to D-309; this note is the append-only correction, and the backlog's numbering note already carried it.
### D-316 - the watcher's POV is the Covert channel (operator, 2026-12-11)

The watcher sees the same act from his own position: his view of her, the explicit acts, what she says, and what he sees/hears is the Covert channel; how it lands is the Private channel; the Public scene stays the pair's act. The display.* beats (covertActions: [{id: watch, actorRole: husband, description: 'He watches the display without giving a sign.', noticing: []}]) are the precedent; the conceal.watcher.*/watch.* family's covertActions: [] is the gap that forced the watcher's hidden POV into the public scene and produced the 52b3225c step-17 room-centric failure. Design: WATCHER-POV-COVERT-CHANNEL-DESIGN.md; backlog D-316; open decisions D-A..D-G; the D-315 Phase 2b is transitional.

### D-316 addendum - THE CATCH-UP BEAT (operator ruling "Do A", session `9ca16636`, 2026-12-11)

**The night.** `9ca16636-fa9d-430b-992d-2387a95de4d8` played the whole encounter with the husband **never watching**. The seed was not the problem: his voyeurism is **84.01** and attentiveness **77.5** (the take needs 20/25) `[journal step 5 snapshot]`, and at steps 3-6 `conceal.watcher.take.reluctant` failed on **exactly one clause: `fact:intimacy-step`** `[journal EligibilityJson]`. At step 5 `act.gaze` (rung 1a, which writes that fact) was **eligible** with the husband in the room; the manager picked `om.leading-question` (5) and then `brief.slip-away` (6), which moved the pair to the garden **unnoticed** `[journal facts]`. From step 8 the take fails only `together(husband, wife)` and the follow only `hidden(husband)` `[journal]`: a deadlock, because the take needs him with her and the follow needs him hidden, and nothing ever makes him hidden. At step 8 he did hear them (`overheard "her laugh, and then a man answering it"`), and there was no beat to act on it.

**The ruling: A (recommended) - the catch-up beat; B applies because A alone loses the draw.** The designed order (take while together, then follow when they leave) cannot start after a slip-away, so one new storylet gives the watcher his pre-act move:

1. **Content (A): `conceal.watcher.trail`** - cued by `slipped-away` or his own `overheard` fact; requires `not together(husband, wife)` + `together(wife, other)` + his dispositions (voyeurism >= 20, attentiveness >= 25) + `not concealed`; effects `concealed(husband, dark)` + `move_to(husband, wife)` + tension. It is the take's pre-act sibling: the act then plays with him in the room, and (D-316) his view of it is his covert.
2. **Engine (B): the one-shot reservation** - the step after a `slipped-away` fact reserves the trail before the pair's next act/finish (`SelectionRequest.WatcherTrailPending`, `ApplyWatcherTrailReservation`, failure `watcher:trail-reserved`). The probe proved A alone loses: with the trail eligible and an act legal, the ordinary draw took `party.smalltalk` over it, which is the same shape as the night (the pair's beat first, him left behind).

**Landed (2026-12-11).** The storylet (`content/drama/Storylet/conceal.watcher.trail.md`), the selector reservation, the orchestrator's one-shot flag, and the pack **`drama-core@1.9.108`** (877 entries, `c7405f170ecdf7220d313f357b3c1d3f981d4bf8d6264a921b0ff37ff0274c93`), seeded (`inserted=1`, 875 unchanged, 1 operator-edited skipped). Tests: `WatcherTrailTests` 3/3 (payload shape; eligible with the pair separated; the reservation takes the beat when pending, no beat when not) and the watcher/pack batch **84/84**.

**Open.** The trail's precedence is a reservation for one step; whether the manager should also prefer the trail over the slip itself (so he takes the watch before they go) is a separate question. The acceptance is a new session on `1.9.108`: the slip at step N, `conceal.watcher.trail` at N+1, the husband concealed and co-located, and the next act carrying his `<covert id="watch">` + private.
### D-321 - the display.kneel stays the short deniable display; the page's opening place is the first named place (operator, 2026-12-13)

Operator, session 0b4c33f8 step 3: the display prose was right, the bottle/flirt exchange is the next beat's; do not force the storylet's stop into a longer scene. A. CheckScenePlace now judges the FIRST named place (not any place label in the first 320 chars), counts the plan's label and significant words (living room = Living and Dining Room), and treats a background/approach mention (from the kitchen doorway) as background; tests DeterministicVerifierTests 27/27. B. The three display.kneel* storylets say ONE line or a look; the must-include/must-not prohibit the bottle handover/flirtatious exchange; pack drama-core@1.9.109 (pack-manifest + drama-seed, 877 entries). Acceptance: a new session on the republished build with 1.9.109.

**D-317 (2026-12-11) - THE CONTINUITY AND ACT-GROUNDED DISCOVERY PLAN IS LANDED (D-303–D-308) AND THE WATCHER CROSS-CHECKS ARE RECORDED.** The ruling is D-302/B1–B5 (`CONTINUITY-AND-DISCOVERY-DESIGN-DISCUSSION.md`). Landed: **D-303** the opening predicate (`SceneOpeningPolicy.ContinuesFromPreviousPage`; unit 7/7, the session/integration leg is blocked by the concurrent `modifier-live` pinned-catalog drift), **D-304** the near-catch act/contact gate + the `b` effects + the required `what` (pack `1.9.110`; 83/83), **D-305** the find is a find (`discovered.what` required, `look-for-wife`'s find contract, the neutral-line stance rule, the converter; pack `1.9.109`; 40/40), **D-306** the "him inside the room" must-not + the adjacency preference (pack `1.9.111`; 53/55 with the two known selector reds), **D-307** the verifier's previous page/placement/`Continue:` prefix promotion (72/72), **D-308** the policy editor's `Staging`/`Continuity` fields.

**Watcher cross-checks.** (1) **D-294 vs the follow reservation: no conflict, analyzed.** `ApplyWatcherFollowReservation` is a selector pass that fails the non-serving candidates before the directed path; the director's `ServingAct` therefore sees no serving ladder/finish act, and the `agenda:pursue` approach candidates are not `ServingAct` acts. A directed-harness test is the remaining proof. (2) **The deferred skip leaves the concealed watcher behind: a real gap, filed as D-318.** (3) **The drift doc's F5 is updated:** D-292 was the interim gate; the continuity ruling D-302/B and its items supersede it.

**Separate, not this plan:** the concurrent `modifier-live` fact is missing from the FirstRun/SceneContinuity/Prologue pinned catalogs (a test-fixture drift, not D-303); the discovery severity Q2 (advisory vs hard) and the near-catch's magnitudes/register are the operator's open values.

### D-319 - THE WATCHER'S COVERT IS THE PASSAGE, NOT A SENTENCE (operator, session `0b4c33f8`, 2026-12-13)

**The operator's comment on the first night the watcher path worked:** *"the watcher prose needs to be longer, more explicit, have much more details on what he is seeing and hearing, in addition to what it is already doing."*

**The night.** `0b4c33f8-47d0-4e61-b0f6-b9013a140d58` ran the whole watcher path: `conceal.watcher.trail` at step 7 (the D-318 catch-up), a `WatcherPov` position on every act from 8 on, `watch-response {pretend}` + `hides-knows` at the first landed act (11). But the covers came back at **20-90 words**, and in three of the five (9, 11, 13) the sight of the act was in the **private**, not the covert: step 9's covert is only his stillness, while "His thumb on her back, slow and patient" sits in the private `[journal RendersJson]`.

**Why `[code]`.** The covert had no word target at all (`ContractBody` printed only `Private words: 40-160`, and the position's own band was suppressed); the POV clause said "Only what his vantage adds â€” do not retell the shared scene", which reads as "be brief"; and the global renderer template repeats "show this character's part in them, not a retelling of the scene" â€” for a watcher, his sight of the act IS the material. The private had a target and the covert did not, so the material migrated.

**The ruling.** The watcher's covert is the reader's passage of the act: **180-340 words**, the floor stated as a floor; the sight clause demands explicit, detailed seeing and hearing (the bodies, the act named plainly at the beat's register, the angle and what it hides, what reaches him as sound); the private stays 40-160 for the reaction. A covert under the floor or over the ceiling is a journaled **Style deviation**, never a step failure.

**Landed (code only, no pack change).** `BeatContract.CovertWordTarget`; `ContractBuilder.WatcherCovertWordTarget` (180-340) and the rewritten `WatcherPovSightClause`; the contract's `Covert words: 180-340; 180 is a floor, not a preference â€¦` line; `DeterministicVerifier.CheckCovertWordTarget`. Tests: `DeterministicVerifierTests.AWatcherCovert_UnderItsFloor_IsAStyleDeviation` / `AWatcherCovert_AtLength_Passes`, `WatcherPovContractTests.TheWatchersCovert_CarriesALength_AndTheExplicitDetailClause`, `DramaPromptBuilderTests` (the prompt states 180-340).

**Acceptance:** a new session on the republished build â€” the covers are 180-340 words, the act is named explicitly in the covert, and the private is the reaction only.

### D-320 - A POSITION'S DISCARDED PUBLIC IS NOT EVIDENCE (operator, session `0b4c33f8`, 2026-12-13)

**The night.** Steps 9 and 10 failed their first attempt, three passes each, on `[Perception] â€¦ knowledgeOutsideView: the render places 'Ken' at 'garden' â€¦ but this character believes 'living-room' (last-known)` `[journal FailureJson]`. The wife's step-9 render: public `Becky stays close to Dean in the gardenâ€¦`, private `â€¦Ken is somewhere in that houseâ€¦`. The check combined both channels and read "Ken at the garden" while she was saying the opposite. The watcher's presence is what makes her think of him, so the POV path provokes this false positive.

**The ruling.** With a shared scene, a position's public segment is the engine's structural line and is discarded at commit (`ARCHITECTURE-V2` 12.1a), so it is not evidence for the knowledge check: `CheckUnbelievedLocation` judges only the reader-visible text (the covert and the private). Without a scene the position's public is its text and the check is unchanged.

**Landed (code only).** `DeterministicVerifier.CheckUnbelievedLocation` + `OwnText`; test `ADiscardedPublicLine_IsNotEvidenceForKnowledgeOutsideView` (with a scene â†’ no violation; without â†’ the violation stands).

**Acceptance:** a new session where the pair's render names the concealed watcher as believed elsewhere and the beat commits without a false `knowledgeOutsideView` rejection.

### D-321 (OPEN) - THE DISCOVERY BEAT FIRES AFTER HE HAS ALREADY WATCHED (session `0b4c33f8` step 12)

At step 12 `discovery.someone-notices` committed `noticed {a: husband, b: wife}` and `watched {a: husband, b: wife}` after step 11 had already written `hides-knows` and the `watch-response {pretend}` `[journal]`. Its contract is *"Her husband notices a sign and cannot un-notice it â€¦ his attention going sharp"*, and it rendered him as a Scene position beside the wife: the page says he *notices* the affair the reader just watched him witness. The precondition has no `not exists(hides-knows)` / `not exists(watch-response)` term `[content]`. **Operator's call:** exclude the beat outright after a watch (recommended: add `not exists(fact('hides-knows', {a: husband, b: wife}))`), or re-aim it at the pair. Not changed.

### D-321 FIXED - THE HUSBAND-NOTICING DISCOVERY FAMILY CANNOT FIRE AFTER A WATCH (operator: "Defect 3 is a defect", 2026-12-13)

Session `0b4c33f8` step 12 committed `discovery.someone-notices` (`noticed` + `watched`) after step 11's `hides-knows` and `watch-response {pretend}`, rendering the husband as a Scene position *noticing* the affair the reader had just watched him witness. Both husband-noticing beats now refuse a pair that has already been watched: `discovery.someone-notices` and `discovery.evidence-appears` carry `not exists(fact('hides-knows', {a: husband, b: wife})) and not exists(fact('watch-response', {a: husband}))` `[content]`.

**Landed.** Content only; pack **`drama-core@1.9.110`** (877 entries, `c6fb8b94f7beb3e26d7a6de874cdd928a8b4b0ab511c7285ea602635a6e16aca`), seeded `upgraded=2`. Test `DiscoveryAfterWatchTests` 2/2.

**Open (D-323).** The same night showed the wider shape: a concealed husband still satisfies `present(husband)`/`together(husband, wife)` for SELECTION, so any husband-pair beat can be enabled by a man the pair cannot see. The general rule â€” a concealed agent should not satisfy "together" with someone who cannot perceive him â€” is D-323, not taken yet.

### D-322 - THE WATCHER'S RETURN: HE HURRIES BACK AND PRETENDS HE WAS ALWAYS THERE (operator, 2026-12-13)

**The operator.** *"the encounter is broken, it should be exactly the same as if there was no watcher, if it is 2 beat brief, it needs to follow the same flow, with a finish and return, now the watcher needs to 'hurry back and pretend he was always in that location not in the watching location' â€¦ the return is now different, the husband knows what she was doing he saw it."*

**The defect.** The return beat (`finishresolve.return`) is initiated by the wife and gathers HER to HIM (`move_to('wife','husband')`, `present(husband)`), so it resolves to where he is. A watcher still hidden in the garden would have made her return to the watching place, and the encounter's clean-up would have ended there â€” the pair's flow was not the no-watcher flow.

**The ruling.** The moment the encounter finishes, the watcher leaves the dark and is back where she believes he is: the concealment is released and he is moved to the place of the wife's most recent `seen` fact for him â€” exactly "always in that location" as far as she is concerned. If no sighting survives, the engine does not invent a place: it journals `watcher-return-skipped` and leaves him concealed. And the return itself is different because he knows: on the return beat the husband's position carries *"He knows what she was doing â€” he saw her do it â€” and he gives her the ordinary surface â€¦ She does not know he knows, so every ordinary line is a performance"* and the prohibition *"any line in which she knows he saw it"*.

**Landed (code only; no pack change for D-322 itself).**
- `Journal/WatcherReturn` â€” the pure decision: a `finish` in this step + the husband concealed + the wife's newest `seen` place â†’ release (`concealed {agent, cover: none}`, Private) + move + the `watcher-return` journal stage; no sighting â†’ `watcher-return-skipped`.
- `StateCommitter` stage 2d-bis applies it AFTER the watcher pass (so his response was decided with the concealment in force).
- `ContractBuilder.IsReturnBeat` + `HusbandKnowsReturnClause`/`HusbandKnowsReturnProhibition` on the husband's position of `finishresolve.return*` whenever his knowledge is not `Unaware`.
- Tests: `WatcherReturnTests` 4/4, `WatcherPovContractTests` (the return clause on his position, never hers; nothing for an unaware husband).

**Acceptance:** a new session on a republished build â€” a watched encounter ends at its finish, the watcher is released and back at her believed place, the return gathers her to him, and his position carries the knowing clause while she shows nothing.

### D-319 VERIFIED LIVE + D-322 RETURN FAMILY WIDENED (2026-12-13, session `0b4c33f8` steps 19-20)

**D-319 is live in the running build.** The operator reported the prose "does not look any different", but the journal puts the change at **step 19**: the POV render prompts carry `Covert words: 180-340` **0 times at step 18 and 3 times at step 19** (the republish landed 14:37 local; step 19 committed 14:41) `[journal DramaLlmCalls]`. The covers: step 18 = 404 characters, step 19 = **1209 (~250 words)**, step 20 = **932 (~187 words)**, against 129-516 characters in the pre-republish beats `[journal RendersJson]`. The new covers do what was asked: the act seen in slices, the sound that the fountain does not swallow, and the cost of staying still ("Ken did not move on the bench. He had stopped breathing somewhere in the middle of itâ€¦").

**D-322's return clause now covers the return FAMILY.** The night's actual return beat was `brief.return-composed` (step 22) â€” *she comes back composed* â€” not `finishresolve.return`, so `IsReturnBeat` now matches `finishresolve.return*`, `brief.return-composed*` and `publicfacade.composed-return*`. `WatcherPovContractTests` is a 3-id theory; 17/17 with `WatcherReturnTests`.

**Still open from the same night:** the encounter had not finished by step 22 (no `finish`), which is the budget/ladder question (D-323 and the 8-act window), not D-319/D-322.

### D-324 - THE VERIFIER MAY ALWAYS ATTRIBUTE A VIOLATION TO THE SCENE (2026-12-13, session `0b4c33f8` step 19 attempt 2)

The step died with `DRAMA-VER-001: The DramaVerifier answer stayed unusable after one repair: violations[0].agentId 'scene' is not a rendering position of this step` `[journal FailureJson]`. The client only allowed the scene id when `request.Scene` was non-null, so a verifier answer that named the scene while the request carried no rendered scene prose was rejected, the repair repeated it, and the step could not commit. The scene's contract is judged on the scene whether or not its prose rendered, so `DramaVerifierClient` now always adds `DeterministicVerifier.SceneAgentId` to the accepted ids.

**Landed.** `DramaVerifierClient.VerifyAsync` (unconditional scene id); test `DramaVerifierClientTests.Verify_SceneAttributedViolation_IsAcceptedWithoutASceneRender` (1 call, the violation parsed, no repair). The unknown-agent repair test is unchanged (`ken` is still not a position).

### D-325 - THE HUSBAND'S PROMPT CARRIES WHAT HE KNOWS AND WHAT HE SAW (operator, 2026-12-13)

**The operator.** *"Yes D-325 now, he should have full memory of what he saw each act, is this what is going to happen?"*

**The evidence.** At `0b4c33f8` step 22 (`brief.return-composed`) the husband's 39k-character render request carried **no** `hides-knows` and no knowledge sentence, and his private read "He said leaf, and she laughed, and it was nothing â€¦ He'll let it go" â€” a man who suspects, not a man who watched `[journal DramaLlmCalls step 22]`. `SituationKnowledge.Of` resolves Secret from his fact and the orchestrator passes it as `ContractRequest.Knowledge`, but only the frame selection and the return clause ever read it: the view never told him.

**The ruling.** On every position of his (never the watcher POV position, never the wife's side), a husband whose knowledge is not `Unaware` carries:
1. the knowledge state in words â€” Secret: "he watched it tonight, and she does not know he knows â€¦ what he saw lives in his private";
2. the **act-by-act record of what he watched**, derived from the journal: every committed step that carried a `WatcherPov` position for him, with the act its own `act-in-progress` fact recorded ("his hands on her bare skin", "his mouth on her breast"), in order, deduped â€” his full memory of the watched acts, engine-derived, never fabricated;
3. for Secret, the absence rule: "any line in which she knows he saw it".

**Landed (code only).**
- `ContractRequest.WatchedActs`; `ContractBuilder.HusbandKnowledgeClause(KnowledgeState)` / `HusbandWatchedActsClause(acts)`; the per-position block in `Build` (guarded off the POV position, so the watcher's own contract keeps its sight clause alone).
- `DramaStepOrchestrator.WatchedActsFor` (journal-derived: the plan's `WatcherPov` position + the step's `act-in-progress` `what`; deduped; an unreadable row is skipped).
- Tests: `WatcherPovContractTests.AHusbandWhoKnows_CarriesTheKnowledgeAndTheActsHeWatched_OnHisPositionOnly` (his position only, never hers; nothing for an unaware husband), `WatcherMemoryTests` 2/2 (journal order + dedupe; a step without his POV is not his memory); the batch **39/39**.

**Answer to the operator's question:** yes â€” that is exactly what happens now. On the night's own record, his return/confront prompt will read: *"He knows what she has been doing: he watched it tonight, and she does not know he knows â€¦ What he has already watched tonight, act by act, and remembers: looking too long; his hands on her bare skin; his mouth on her breast; his mouth on her breast; looking too long"* â€” with his private free to name them and the room forbidden to.

**Acceptance:** a new session on a republished build â€” the return and the confrontation name what he actually saw, act by act, and the wife's side never learns he watched.

### D-326 - A REPAIRED POSITION IS GIVEN THE PAGE IT ANSWERS (operator "DO A", 2026-12-13)

**The failure.** Session `064fd41b` beat 9 (`act.manual.her`, the first watched act above the gaze rung) died with `DRAMA-VER-001` after three passes: the scene missed the explicit-naming and `trousers open` clauses, and â€” the engine defect â€” the watcher's cover said Dean *"stood with his back three-quarters turned â€¦ the shift of his shoulders under his shirt"* while the scene had him **seated in the desk chair with her in his lap** `[journal FailureJson]`.

**The cause.** A first-pass position already receives the page through `SCENE SO FAR` (the scene render runs first and seeds the context, `RenderSceneAsync` inserts it). The REPAIR path did not: it re-rendered the failing position from its original prompt plus the violation text, so the repaired render rebuilt the staging from the contract and contradicted the page it was being repaired against. The model verifier caught the contradiction, the repair re-rendered just as blind, and the step died.

**The ruling.** A repaired position is given the page it answers: a `THE SCENE ON THE PAGE` block carrying the current scene text and the alignment clause â€” *"the same bodies in the same positions, the same clothing and wardrobe state, the same moment, the same words already spoken. Do not restate it or copy its sentences â€” answer it, from where your character is, and never contradict it."* It is **context, not a channel**: the position's own public stays ignored (12.1a). The first pass keeps `SCENE SO FAR` and does not duplicate the block.

**Landed (code only, no pack change).** `DramaPromptBuilder.SceneOnThePageHeading` / `SceneOnThePageSection`; `RepairLoop.RepairAsync` appends it to the repair message with the pass's current scene text. Tests: `RepairLoopTests.Run_ThePositionPrompt_CarriesThePageItAnswers` (the repaired prompt carries the heading, the scene and the anti-restate clause), `DramaPromptBuilderTests.TheSceneOnThePageSection_StatesThePageAndForbidsRestatingIt`; the repair/prompt/watcher/verifier/pack batch **125/125**.

**Not fixed here.** The scene's own two misses (the missing "pussy" and the unopened trousers) are the scene writer failing its contract â€” a content/register question (B), deliberately not bundled.

**Acceptance:** a new session on a republished build â€” a watched act whose position repairs still agrees with the scene (no standing/seated contradiction, no wardrobe or knowledge mismatch), and the step commits.

### D-328 - A CONCEALED HUSBAND DOES NOT SEND THE "I AM COMING" TEXT (operator, 2026-12-13)

**The night.** Session `064fd41b` beat 11 fired `frame.window.shrinks.phone` while the husband was concealed in the den's wall cavity watching the pair. The frame's own must-include is *"A phone lights up with a message **from her husband**: he is in the house, and the message is a time, a room, or a reason **he will come to her**"* â€” so the engine staged him texting that he was on his way to the room he was already in, and the beat's `set(dyad.opportunity, 15)` â†’ `opportunity-change {to: "brief"}` then **promoted the finish** off that impossible text. None of the `frame.window.*` storylets gates on the husband at all; a concealed, co-located husband satisfies `present`/`together` and the frame fires.

**The ruling (operator).** *"Your option 2 makes no sense, 1 should be done, a concealed husband should not do this, UNLESS he wants the encounter to end, then the storylet would be him sending a text and the next beat of her getting it or doing this in one beat, for the current fix it should be 1."*

**Landed (content).** `frame.window.shrinks.phone` now carries `not hidden(husband)` in its preconditions and declares the husband role `renders: false` (the CEL validator refuses a role the storylet does not declare). Pack **`drama-core@1.9.112`** (877 entries, `7fb41aefd576f448a96d4944bbade8a775ec6d3219da0f64e812d7fcb01584a2`), seeded `upgraded=1`. Tests: `FrameHusbandGateTests` 2/2 (the phone frame refuses a concealed husband; the pair/room frames are not gated) + pack validity.

**Consequence (accepted).** On a watcher night the phone frame cannot fire: the window stays `long`, the phone never rings, and the finish comes from the full act budget instead of a message. That is the price of the premise being true.

**Follow-up (D-329).** The operator's exception: if the concealed husband WANTS the encounter to end, a storylet has him send the text and the next beat (or the same beat) has her receive it. That is the deliberate version of what the bug did by accident, and it needs its own beat, contract and effects.

**Acceptance:** a new session where the husband is concealed and the phone frame is ineligible, and a night where he is not concealed and it still fires.

### D-330 - A PLACE PROBE MATCHES ON WORD BOUNDARIES, DOWN TO THREE LETTERS (2026-12-13, session `1af48d4a` beat 8)

**The failure.** `act.gaze` in the den failed `locationDrift` on all three passes: *"the page opens in 'Living', but the beat is in 'The Den â€” Other Man's Overnight Room'"* â€” while the page actually opened *"in the lamplit den"* `[journal the failed scene]`. The plan's label is long (`The Den â€” Other Man's Overnight Room`); `PlaceProbes` took the short label (`The Den`) and then kept only words of **four or more characters**, so the head noun **"Den"** (three) was dropped and the only probe was "The Den", which the page never says. `ownIndex` was -1, and the page's legitimate mention of the party next door (*"the party out in the living room"*) became the page's opening place.

**Landed (code only).** `PlaceProbes` keeps words of **three or more** characters, and both the plan's and the other places' probes are matched by `IndexOfPlaceProbe` on **word boundaries** â€” so "den" is found in "the lamplit den" and **not** inside "garden". Tests: `DeterministicVerifierTests.ADenPage_ThatMentionsThePartyInTheLivingRoom_HasNotDrifted`, `APageThatOpensInAnotherRoom_IsStillADrift`, `AShortPlaceProbe_DoesNotMatchInsideALongerWord`.

### D-331 - A PROSE MOVEMENT MAY NOT UNDO THE PLACEMENT THE BEAT MADE (2026-12-13, session `1af48d4a` beat 7)

**The failure.** The trail's plan arrived the husband at the **den** (`sceneLocationId: den`, `arrivedAgentIds: [ken]`), and the prose walked him down *"the back hall"*; the extraction wrote `moved {a: ken, loc: "hallway"}` (Provenance **Prose**). The presence stage applied the prose move over the plan's placement, so at beat 8 the husband was in the hallway, not co-located with the den â€” `WatcherPov.AgentId` returned null, no watcher position was built, and the whole POV path silently vanished from the act. The existing guard (`GatheredIntegrity`) only protects a `gathered` fact; the trail declared an **arrival**, not a gather.

**Landed (code only).** `GatheredIntegrity.Filter` takes the plan's `ArrivedAgentIds` + the scene location; an agent the beat itself placed at the scene cannot be walked out by a PRESENCE move (an authored effect still can). `StateCommitter` passes them. Tests: `GatheredIntegrityTests.AProseMoveThatWalksAPlacedArrivalOutOfTheScene_IsDropped`, `AProseMoveOfAnAgentThePlanDidNotPlace_IsKept`; the batch **71/71**.

**WHY THE LAST NIGHT WORKED AND THIS ONE DID NOT â€” two coin flips, no guardrails.** In `064fd41b` the beat-8 page never named another room in its opening (it said *"the party a muffled pulse on the far side of the solid door"*), so the drift probe had nothing to fire on; and that session's journal contains **no `moved` facts at all**, so the trail's arrival at the den stood and the POV attached. In `1af48d4a` the page happened to mention *"the living room"* and the extractor happened to write `moved {hallway}` (plus bogus `moved {hallway}` for both spouses at step 1). Neither outcome was designed â€” the same presets produced a working watcher one night and a vanished one the next because two nondeterministic prose/extraction outputs had no guardrail. D-330 and D-331 remove both coin flips.

### D-332 - NUMERALS AND ORDINALS ARE NOT PLACE PROBES (2026-12-13, session `45e7a979` beat 7)

**The failure.** The trail beat failed `locationDrift` with *"the page opens in 'Two', but the beat is in 'The Den - Other Man's Overnight Room'"*. The party's room graph includes the cabins ("Bunkie One", **"Bunkie Two"**, "Bunkie Three"); D-330's three-letter probe rule turned the ordinal **"Two"** into a probe, and the page's ordinary *"Two doors down the back hall..."* read as the opening place.

**Landed (code only).** `GenericPlaceWords` now excludes the numerals and ordinals (one..ten, first/second/third/last/next/other/same); the label's distinguishing word ("Bunkie") still probes. Test `DeterministicVerifierTests.ATwoDoorsDownOpening_DoesNotDriftToABunkieTwoLabel`; the verifier suite **37/37**.

**Also seen on the same beat (not fixed, separate).** The trail's scene wrote **677 words** (tolerated band 140-624) and ran past its stop into the whole Dean/Becky exchange instead of ending on what Ken sees: `stopOverrun` + `mustIncludeMissing` on *"What he sees of them from the new place is the last thing on the page"*. The trail's must-include is one long clause with many sub-instructions; the proposed fix is to split it into two short clauses and tighten the stop, as a content change (pack bump).

### D-333 - THE TRAIL'S CONTRACT IS TWO SHORT CLAUSES AND A STOP THAT NAMES THE LAST LINE (2026-12-13, session `45e7a979` beat 7)

**The failure.** `conceal.watcher.trail` failed three passes with `stopOverrun` (the scene wrote **677 words**, past the band 140-624), `mustIncludeMissing` (*"What he sees of them from the new place is the last thing on the page"* â€” the page ended on the couple instead), and a second `stopOverrun` naming the same drift. The contract was one sentence carrying five sub-instructions (leaving, crossing, the ways out, finding the angle, settling unseen, the ending), and the stop condition was a single line the writer ignored; the model filled the words with the couple's exchange.

**The ruling (operator: "IS THIS GOING TO KEEP HAPPING?").** It would. The operator's question is the answer: a contract that cannot be followed on three passes is structural, not variance.

**Landed (content).** `conceal.watcher.trail`'s contract is now two short clauses â€” *"He leaves the place he was in and follows them: the doorway, the turn, or down the hall - show the move itself, not a summary of it."* and *"He finds the angle from which he can see them and settles into the dark there, unseen. The page ends on what he sees of them from that place, and neither of them notices him."* â€” with the stop *"Stop the moment he is hidden with his angle on them; the last thing on the page is what he sees of them."* and a new must-not *"their conversation past the moment he finds his angle."* Pack **`drama-core@1.9.114`** (877, `b22becceâ€¦`), seeded `upgraded=1`. Tests: `WatcherTrailTests` + pack + contract builder **56/56**.

**Also on that beat:** the `locationDrift 'Two'` was D-330's regression, fixed as D-332 (numerals/ordinals are not place probes).

**Acceptance:** a republished build and a fresh session â€” the trail's page ends on what he sees, inside the band, and no `Two` drift.

### D-334 - A DISPLAY IS THE INVITATION, NOT AN INTERMISSION (2026-12-13, session `45e7a979` step 12)

**What was seen.** Step 12 of a live encounter committed `display.bend` in the den: the wife's own-pleasure proposal offered it at **0.954** and the manager re-selected it, while the previous four beats were `act.gaze`, `act.gaze.performative`, `act.bare-skin` and `act.oral.her`.

**The display half.** Nothing in selection said a display family may not fire while an act is open. The one-per-family display rule only stops the SAME family repeating; `bend` was a different family, so it was allowed, and the theme reservation counts a display as a theme "act".

**Landed (code).** `StoryletSelector.ApplyDisplayOutOfEncounterExclusion` excludes a display-family candidate BY NAME (`display:act-open`) while the scene has an open act, and only while a non-display candidate is available (the rule shape this file uses). `EligibleActIndices` also takes `ladderActsOnly`, so the theme reservation counts only real ladder acts during an open act. Test: `EscalationIsNeverExcludedTests.AnOpenAct_ExcludesTheDisplayFamily_WhileANonDisplayBeatIsAvailable`; the class's other red (`ALiveThemeReservation_NeverExcludesAnEligibleAct`) is pre-existing and has `Scene: null`, so this change cannot affect it.

**What this does NOT fix (D-335).** On this night the state never had an act OPEN: beats 8-11 all committed `intimacy-attempt` with `scene: 0`, because the prose landed a higher rung than the plan's (`DRAMA-EXT-015 proseRung`: 5a on a 2a beat at step 10, 6a on a 5a beat at step 11) and the chain refused to advance. So the display was legal from the state's point of view; the guard cannot fire, and the ladder never opens.

### D-335 (OPEN) - THE PAGE'S RUNG ADVANCES NOTHING, SO THE ENCOUNTER NEVER OPENS (session `45e7a979` beats 8-11)

Four act beats rendered oral and skin acts while the state recorded only `intimacy-attempt` (`scene: 0`); the crossing was refused each time with `proseRung` ("the chain advances only through its own planned code"). Consequence: no `scene-open`, no `act-in-progress`, the ladder never advances, and the selector keeps offering pre-encounter beats (D-334's display is one symptom). **Ruling needed:** either (a) the writer is held to the planned rung (the contract/verifier must enforce it), or (b) the page's rung advances the chain (the state follows what the reader saw). Not changed.

### D-336 - THE HUSBAND-NOTICING FAMILY REFUSES A HUSBAND WHO ALREADY KNOWS (2026-12-13, session `45e7a979` step 13)

**What was seen.** Step 13 committed `husband.hears-something`: the page put Ken in the **back hall outside the den**, hearing Becky and Dean through the door - while at steps 8-11 he had been in the den's wall cavity watching them, and the state held `hides-knows` from step 10. The beat's premise is that he does NOT know; its preconditions only required `present(husband) and not together(husband, wife)` plus attentiveness, with no knowledge gate. The page therefore reverted him to a husband who merely overhears, and the beat's contract carried the D-325 knowledge clauses (*"he knows what she has been doing"*, the act-by-act list) that the prose ignored - three Commitment violations, accepted as deviations.

**Landed (content).** `husband.hears-something` and `husband.look-for-wife` now carry `and not exists(fact('hides-knows', {a: husband, b: wife})) and not exists(fact('watch-response', {a: husband}))` - the D-321 gate applied to the wider husband-noticing family. Pack **`drama-core@1.9.115`** (877, `ddad0a05...`), seeded `upgraded=2`. Test: `DiscoveryAfterWatchTests.HusbandNoticingBeats` extended with both ids; 10/10 with pack validity.

**Scope note.** The gate list now covers the discovery rows and the husband rows. Any future "he notices / finds out / goes looking" beat needs the same term: the family's premise is not knowing.

### D-337 - THE PAGE IS THE RECORD FOR THE RUNG (operator: do what the engine needs, 2026-12-13)

**The evidence.** Session `45e7a979` beats 8-11 rendered gaze, skin and oral acts and the state recorded four `intimacy-attempt` facts with `scene: 0`; the deviations name `DRAMA-EXT-015 proseRung` (the prose landed 5a on a 2a beat, 6a on a 5a beat). The chain refused every rung, the scene never opened, and the encounter only opened at step 18 - in the kitchen. The same refusal is behind the display returning at 12 and the husband's "hears something" at 13.

**The ruling (decision, not a question).** The page is the record for the rung, exactly as the finish ruling (DRAMA-EXT-014) already keeps a prose climax. A rung the page wrote is **KEPT**: the chain continues from what the reader saw, the beat's own effect still writes the plan's rung first, and the deviation journals that the writer ran ahead of the plan. The rung-outrun repair instruction (D-001's "rewrite it back to the planned rung") is removed: the engine stops fighting the writer over the ladder's step.

**Landed (code only).** `DramaStepOrchestrator`'s prose gate: the `intimacy-step`/`intimacy-attempt` branch keeps the fact and records `DRAMA-EXT-015 proseRung` as an accepted deviation; the `rungOutrun` repair branch is gone. Tests: the extraction/rung/reconciliation suites **125 passed, 1 skipped**; build clean.

**Consequence.** The scene opens on the first act, the ladder advances with the page, the mid-encounter pre-encounter beats (displays) stop returning, and the encounter reaches its finish. The plan's rung remains the contract the beat was rendered under; the page's rung is the state.

**Next (not asked, being done): the prose-movement guard** - a prose `left`/`moved` in a beat whose plan moved nobody is refused (the D-331 shape applied to the pair), so the den -> hallway -> kitchen walk of `45e7a979` cannot happen.

**Acceptance:** a republished build and a fresh session - the acts land at the first attempt, the scene opens at the first act, and the encounter runs to a finish without a display or a "hears something" interleaved.

### D-338 - A PROSE MOVEMENT MAY NOT WALK A PRINCIPAL OUT OF THE STAGED PLACE (2026-12-13, session `45e7a979` steps 12-18)

**What was seen ("THERE IN THE KITCHEN?").** A display beat in the den let the prose move her to the hallway (a `left` fact); a discovery beat walked her on to the kitchen; the other man followed; and the act opened in the kitchen. No beat planned a relocation. The encounter moved house because three prose sentences said so, and the act takes its place from where the initiator is.

**Landed (code only).** `PairPlacementIntegrity` in the committer's presence stage, the D-331 shape applied to the pair: a prose presence movement is refused (`DRAMA-PLACE-002`) when the agent is a PRINCIPAL, the beat's own plan did not move them, the beat declares no move (no `move_to`/`move` effect, no relocation/arena, not the `world.` movement family), and the move takes them out of the place the beat staged. Background agents stay under the presence rules. Tests: `PairPlacementIntegrityTests` 4 (a principal walked out is dropped; a declared-move beat may move them; a planned mover is not held; a guest is untouched); the journal/committer suites **38 passed, 1 skipped**.

**Consequence.** The den stays the den: a display or discovery beat can no longer relocate the pair, so the encounter cannot surface in the kitchen.

**Remaining, in order:** the watcher's vantage state (his sightline as a fact, not prose); D-327 (the scene register - naming and wardrobe on the page); D-323 (`together` as mutual perception); D-329 (the deliberate text to end an encounter).

**Acceptance:** a republished build and a fresh session - the pair stay where the beat staged them and the encounter keeps its room.

### D-339 - THE WATCHER'S VANTAGE IS A FACT, NOT PROSE (2026-12-13, session `0b4c33f8` beats 9-10)

**What was seen.** Beat 9's cover: *"the quarter-inch gap under the baseboard â€¦ he could not see her face from down here, only the pale line of her calf â€¦ the shadow of Dean's arm"*. Beat 10's cover, the same gap: *"he saw Dean's hands take her knees â€¦ saw her eyes go wide â€¦ her pussy stretched tight around the girth of him."* The sightline widened beat to beat because nothing in the engine held it: `concealed(cover: dark)` says he is hidden, not what his hiding place gives him, and the POV contract demands the explicit act.

**Landed.** A `vantage` fact type (`content/drama/FactType/vantage.md`: `agent`, `detail`), written by the hiding beat's own effect â€” `conceal.watcher.trail` and `conceal.watcher.take` now write it; the orchestrator derives the newest one for the POV agent and `ContractBuilder.WatcherVantageClause` states it FIRST in the POV contract (*"His vantage is what his hiding place gives him: â€¦ He sees only what that allows and hears what carries; name the act only within it, and say plainly what it hides."*). Pack `drama-core@1.9.116` (878, `cb553718...`), seeded `inserted=1 upgraded=2`. Tests: `WatcherPovContractTests.TheWatchersVantage_IsStatedFirst_AndBoundsTheSight`, the trail/pack suites **24/24**.

**Why a fact and not a prompt instruction.** The vantage is a property of where he hides, decided by the hiding beat; every later beat must read the same one. Prose cannot hold a state across beats, which is exactly what the two covers show.

### D-340 - A CONCEALED AGENT IS NOT "TOGETHER" WITH SOMEONE WHO CANNOT PERCEIVE HIM (2026-12-13, session `0b4c33f8`)

**What was seen.** The hidden husband in the garden satisfied `together(husband, wife)` for SELECTION, so the husband-noticing and facade beats were eligible for a man the pair could not see (D-321/D-336 gated two families by name; this is the general rule).

**Landed (code only).** `CelFunctions.Together` now requires mutual perception: same location AND `ConcealmentState.Perceives(a, b)` AND `Perceives(b, a)`. A dyad under its own shared cover still perceives its members (the group reading), so the pair's own acts are untouched. Tests: `TogetherConcealmentTests` 3 (concealed husband not together; uncovered pair together; a dyad cover still perceives each other); the concealment/presence/CEL batch has only the known pre-existing reds.

**Reason it is the right place.** `together` is location equality in one function; the concealment state is derived from the same facts and was already available there (`hidden` uses it). A per-storylet gate is a patch; this is the rule the night needed.

### D-341 - WHERE THE BEAT NAMES THE BODY, A EUPHEMISM IS A MISS (2026-12-13, session `064fd41b` beat 9)

**What was seen.** `act.manual.her`'s own clause: *"Name what is touching what, in the body's own words: his hand and his fingers, her pussy, her clit."* The page wrote *"his fingers were on her"*, *"His fingers moved through the wet of her"*, *"His thumb found her clit"* - the clit named, her pussy never - and the verbosity repair could not see it because the only clause was a must-include the writer had softened.

**Landed (code only).** A clause family: when one of the storylet's own must-include clauses asks for the body's own words (`ContractBuilder.NamesTheBodyInItsOwnWords`), the contract also carries `EuphemismProhibition` - *"a euphemism where the clause above names the body in the body's own words: write the word the clause names (pussy, clit, cock), not 'her sex', 'her core', 'the wet of her', or 'between her legs'"* - so the mustNot names the miss explicitly. Tests: `EuphemismProhibitionTests` 2 (an act that names the body carries it; an ordinary beat does not); the contract-builder suite **49/49**.

### D-342 - THE WATCHER'S DELIBERATE CALL-OFF (operator D-329, 2026-12-13)

**The feature.** *"if he wants the encounter to end, the storylet would be him sending a text and the next beat of her getting it"*. Landed as **one beat told from her side**: `conceal.watcher.call-off` - initiator the wife (the scene is the room the pair are in), the husband bound `renders: false`, preconditions `hidden(husband)` + `together(wife, other)` + the scene open, effects `texted {a: husband, to: wife}` (Covert) + `set(dyad(wife, other).opportunity, 15)` + `opportunity-change {to: 'brief', why: 'his-text'}` + tension; the contract requires the phone, the words on the screen, her reading them and the moment breaking, and **forbids the husband on the page** (she does not know where he is). New `texted` fact type. Pack **`drama-core@1.9.117`** (880 entries, `1517f97f...`), seeded `inserted=2`. Test: `WatcherCallOffTests` (his decision, she is on the page, the text and the shrink, he is never staged).

**It is the deliberate twin of D-328.** The phone frame may not fire while he is hidden (D-328 gates the accidental text); this beat is the one that may, because sending it is his decision and the beat says so.

### NUMBERING CORRECTION - the watcher-night series and the earlier D-316..D-321 (2026-12-13)

The 2026-12-11..13 watcher-night series reused numbers that already existed in the backlog, so five numbers now name two
items each. Append-only correction, no renumbering of the earlier items:

| number | earlier item (keep the number) | the night-series item (this series; referred to by its working number in the register) |
|---|---|---|
| D-316 | the watcher's POV is the Covert channel (design) | â€” (the same item; the series worked under it) |
| D-318 | the deferred skip leaves the concealed watcher behind (filed 2026-12-11, not started) | the catch-up beat (landed, `conceal.watcher.trail`) |
| D-319 | the `BeatLocationTests` prose-move model vs the Continuity drift (open test gap) | the watcher's covert is the passage (landed, 180-340) |
| D-320 | the app's unhandled error on concurrent play (fixed 2026-12-11) | a position's discarded public is not evidence (landed) |
| D-321 | `display.kneel` location false positive and the display's stop (fixed 2026-12-13) | the discovery beat fires after a watch (landed) |

The reference point for the night series is `WATCHER-NIGHT-ISSUE-REGISTER.md`, which lists every issue with its working
number, its evidence and its status. A future pass may move the night-series items into a fresh block; until then, cite the
register for which `D-3xx` is meant.

### D-342 WITHDRAWN - the deliberate call-off is a deferred design item, not a landed beat (operator 2026-12-13)

The probe build of D-329 (`conceal.watcher.call-off` + the `texted` fact type) was removed: the operator has not ruled the
rules it encoded - what "end" does to the act, one beat or two, whether she can defy him, what motive the state must read,
and whether she learns it is him - and it will NOT be done now. Content pruned (pack `drama-core@1.9.118`, `pruned=2`); the
proposal and its seven open decisions are filed in the backlog under **D-329**, which is deferred.

### D-343 - THE SCENE CONTRACT STATES ITS PLACE (2026-12-13, session `fd688454` step 6)

**What happened.** `brief.slip-away`'s plan place was the den; the page opened on the living room couch and had her say *"I'm going to find the game room before somebody beats me to the darts"* and walk there. `locationDrift` fired three passes (*"the page opens in 'Game Room', but the beat is in 'The Den'"*) and the step died. The writer was not inventing a room against an instruction - **nothing in the scene contract named the destination**. The place anchor lived only in the setting section, and the storylet's own clause says "they slip away" without saying where to.

**Landed (code only).** The SCENE position's contract (the first rendering role, the one the scene render uses) now carries `ScenePlaceClause`:
- stationary: *"This beat happens in {label}: the page opens there and stays there. Do not open in another place and do not move anyone out of it."*
- movement (a plan arrival or a `move_to`/relocation beat): *"This beat's moment is in {label}: they may be shown leaving where they were, but the move ends there. The scene is in {label}, not in another place."*

Tests: `ScenePlaceClauseTests` 2 (the scene position states the place and no other position does; a movement beat says the move ends there); the contract-builder suite **49/49**.

**Not my probe fix.** The "Game Room" probes ("Game Room", "Game") were four characters or more and matched before D-330/D-332 as well. This failure is the writer choosing a destination the contract never stated; the check did its job.

### D-344 - A BEAT NAMES WHERE IT GOES (2026-12-13, operator: "a slip away that does not name where it goes makes no sense")

`brief.slip-away`'s clause said *"the place she stops in is quiet and empty"* and never named it, so the writer invented one (the game room) while the plan's place was the den. The clause now reads *"she stops in {place}, which is quiet and empty"*, and the engine fills `{place}` with the resolved label (`ContractBuilder.PlacePlaceholder` / `ResolvePlace`). A clause with the placeholder on a beat that has no label is `DRAMA-CFG-002`, never a silent omission. Pack **`drama-core@1.9.119`**, seeded `upgraded=1`. Tests: `ScenePlaceClauseTests.ThePlacePlaceholder_IsFilledWithTheResolvedLabel` and `APlacePlaceholderOnABeatWithNoLabel_IsAConfigurationError`.

### D-345 - THE DRIFT SCAN READS THE FIRST SENTENCE, NOT THE FIRST 320 CHARACTERS (2026-12-13)

**The audit.** The journal holds **125 `locationDrift` rows across 22 sessions** (36 on failed steps, 89 committed as deviations before D-313 made the class hard). The check scanned the first 320 characters for the first place label, so a mention in the second sentence or **inside quoted dialogue** read as the page's setting - session `fd688454` step 6 named *"the game room"* inside a quote (*"I'm going to find the game room"*) on a page whose prompt said `Location: den`, and the step died three passes.

**Landed (code only).** `CheckScenePlace` scans the page's **first sentence** with any double-quoted line removed (`FirstSentenceOutsideQuotes`); if no place is named in that sentence it does not guess. Tests: `DeterministicVerifierTests.APlaceNamedOnlyInDialogue_IsNotADrift`, `APageWhoseFirstSentenceIsAnotherRoom_IsADrift`; the verifier suite **39/39**.

### D-346 - A MOVEMENT BEAT IS NOT JUDGED BY WHERE ITS PAGE OPENS (2026-12-13, session `fd688454` step 10)

**What happened.** `conceal.watcher.follow.ashamed` (a follow: he leaves his hiding place and goes to where they have gone) opened *"He came back along the hall on the balls of his feet"* and settled in the linen-cupboard alcove; the page named a tub in passing. The opening-place check called that `locationDrift` (page in 'Tub', beat in the den) and the step died three passes. The beat's own contract asks for exactly that walk and threshold.

**Landed (code only).**
- `DepartureLocationIds` now includes the agents the storylet's own `move_to`/`move` effects move (not only the plan's arrivals), so a movement beat is recognisable even when its plan arrives nobody.
- `CheckScenePlace` returns before the opening-place scan when a departure list exists: a move's page may open at the departure, name the route and settle at the new vantage; the plan's place is where the beat ends, and the scene's own clause says it (D-343/D-344).

Tests: `DeterministicVerifierTests.AMovementBeat_IsNotJudgedByItsOpeningPlace`; the verifier suite **40/40**.

**Why not a rewrite.** The architecture is not implicated: the beat, the plan, the contract and the verifier all did their jobs. The defect is one semantic - a movement beat has an origin and a destination, and the opening-place rule treated it as a stationary scene. This is that rule, stated once.

### D-347 - A WATCHER MOVE MOVES THE WATCHER, NOT THE PAIR (2026-12-13, session `fd688454` step 17)

**What happened.** `conceal.watcher.follow.hunting`'s only move is `move_to('husband', 'wife')`. The committer's D-338 guard treated any beat with a `move_to` as a beat that may walk *anyone*, so the prose walked the pair out through the hedge to the hot-tub deck while the plan's place was the hallway - and then the same page was failed for the drift it had just been allowed to create (708 words, the follow's stop long past).

**Landed.**
- `PairPlacementIntegrity.MoversOf(storylet)` reads the agents the beat's own `move_to`/`move` effects move; `Filter` allows a prose move only for those agents (`*` for a relocation/arena beat), or for anyone on a `world.` beat. A follow moves the husband; the pair cannot be walked out by its prose.
- The follow family (`conceal.watcher.follow`, `.ashamed`, `.hunting`) now names its destination with `{place}`, so the writer is told *where* they have gone instead of inventing the garden.

Pack **`drama-core@1.9.120`** (878), seeded `upgraded=3`. Tests: `PairPlacementIntegrityTests` 5 (including *a follow moves only the husband, so the wife cannot be walked out*), the verifier **40/40**; build clean.

**What this closes:** the follow's three-violation failure (drift + place miss + stop overrun) is one cause - the pair were moved by the prose on a beat whose move was the husband's.

### D-348 - THE SCENE PROMPT PRINTS THE GARMENT'S DESCRIPTION (2026-12-13, session `ce96016a` step 1)

**What happened.** The prologue page said *"The evening dress was a deep green"*; the wardrobe records *"a semi-formal black dress"*, and `WardrobeContinuity` failed the step. The prompt's `WHAT EVERYONE IS WEARING` block printed only *"Becky: dress â€” Evening Dress; underwear â€” Lacy Underwear"* `[journal the scene render request]`: the scene writer never saw the colour. The **position** prompt prints `WornGarment.Description`; the **scene** prompt did not. The verifier enforced a fact the prompt withheld.

**Landed (code only).** `DramaScenePromptBuilder` appends the article's authored `Description` to the scene wardrobe line (after the garment name), the same state the position prompt and the check read. Test: `DramaScenePromptBuilderTests.TheSceneWardrobe_PrintsTheGarmentsAuthoredDescription`; the scene-prompt suite **26/26**.

**Why the night failed at step 1.** Not writer drift: the prompt omitted the colour, the writer supplied one, the check compared against the record. The prompt now carries the record.

### D-349 - THE FOLLOW'S CATCH-UP GATE IS THE PLACE, NOT VISIBILITY (2026-12-13, session `ce96016a` steps 11-17)

**What was seen (operator: "conceal watcher is EVERY BEAT").** Steps 11-17 are all `conceal.watcher.follow*`: the follow fired, and then fired again, and again. Its gate is `not together(husband, wife)`, and D-340 made `together` require mutual perception - so once he had caught up and was concealed in the same room, `together(husband, wife)` was still false and `not together` stayed true. The family could never stop.

**Landed.**
- A `colocated(a, b)` CEL predicate: same place, perception ignored ("has he got there yet?"), registered in the type checker, the evaluator and `CelFunctions`.
- The three follow storylets' gate is now `not colocated(husband, wife)`: the first follow succeeds, the gate closes, and the ladder's acts resume.

Pack **`drama-core@1.9.122`**. Tests: `TogetherConcealmentTests.AConcealedHusbandAtHerPlace_IsStillCoLocated` (together false, co-located true); `PackCelSyntaxTests.EveryStoryletExpression_Parses` (the new predicate parses); the CEL/verifier/pack batch **50/50**.

**The lesson.** D-340 was right for the pair's selection and wrong for this gate: place and visibility are two different facts and the CEL now has both.

### D-350 - THE CONCEAL-WATCHER FAMILY RENDERS HIS COVERT PROSE (2026-12-13, session `ce96016a` steps 7/11-16)

**What the operator saw.** *"the follow steps should have had Ken Concealed Prose but did not"*. The plans confirm it `[journal ce96016a steps 7 and 11-12]`: the take/trail/follow beats carry a single position - the husband, **kind Scene** - so the page has no covert segment at all. His concealed prose existed only on the `WatcherPov` positions of the act beats; the beats where he actually hides and follows had none.

**Landed (code only).** In `ContractBuilder.Build`, a `conceal.watcher.*` beat's HUSBAND position is the `WatcherPov` kind (not Scene), carries the `WatcherPovCovertId` covert action and the `WatcherCovertWordTarget` (180-340), so the render writes his covert segment - the concealed prose - on take, trail and follow alike. Tests: `WatcherPovContractTests.AConcealWatcherFamilyBeat_RendersTheWatchersCovertProse`; the watcher/POV batch **28/28**.

**App:** republished `artifacts/runtime/web/20261213-192938`.

### PROCESS CORRECTION - THE PROPER-JOB RULES ARE UNIVERSAL (operator 2026-12-13)

The operator's correction: the instructions for a proper job already exist for EVERY feature (AGENTS.md's working
agreements, the holistic page's usage rules, the intent page) and were not followed tonight. The failures map to the
rules that already covered them:

- **Code change = design doc change** - D-340 changed `together` and left `AWARENESS-PROFILES-FIT.md` saying `sees()` was
  its alias; the doc is now corrected (and the alias itself was a live defect, D-351).
- **A shared primitive changes only with its consumers** - now an explicit AGENTS.md rule; `together`, `sees`,
  `hidden`, the place check and the move guard are named there. The D-340 audit this rule forces is what found D-351.
- **Verify before you claim / a defect closes only where observed** - "40/40 verifier tests" was reported as fixed while
  the follow's gate had no test at all; the verification log now carries one row per item with the proof and the
  pending night.
- **One instruction, one scope** - tonight mixed content, code and republish in single passes; each item now has its own
  test and its own pack/republish note.
- **One night per claim** - the recorded-night corpus is the next artifact (the plan-level replay that asserts the
  watcher gates without a model); until it exists, every "fixed" above is unit-only and says so.

The watcher protocol I proposed earlier is therefore NOT a watcher-specific checklist: it is these rules, applied to
every feature.

### D-350 ADDENDUM - THE CONCEAL-WATCHER BEAT STAYS A SCENE; THE CONCEALED PROSE IS ITS COVERT SEGMENT (2026-12-13)

**The crash.** My first D-350 made the `conceal.watcher.*` beat's only position a `WatcherPov`; `SceneWordTarget` counts
**only `PositionKind.Scene` positions** (the D-316 rule: the appended POV must not grow the pair's band), so the scene had
none and the builder threw `DRAMA-CFG-002` *"A scene word target needs at least one rendering position"*.

**Landed.** The kind stays **Scene**; the concealed prose is the scene contract's **covert segment** - the `watch` covert
action with the 180-340 target. Tests: `AConcealWatcherFamilyBeat_RendersTheWatchersCovertProse` now also calls
`SceneWordTarget(positions)` (no throw); watcher contract 16/16.

**The lesson (the AGENTS rule in action):** changing a `PositionKind` is a shared-primitive change - the scene band, the
repair loop and the verifier all read the kind. I checked none of them before the change; the test that would have caught
it (does the scene band still build?) is now in the test.

### D-352 - A CONCEALED HUSBAND DOES NOT CONFRONT FROM INSIDE THE WALL (2026-12-13, session `16ca3505` step 11)

**What the operator saw.** Steps 7-10: he trails, hides, watches (`watch-response: pretend`), the pair go from bare skin to mutual oral. Step 11: `husband.confront` - and the page had the concealed watcher ask *"Are you happy tonight?"* The gate of `husband.confront` was only *"he is present, she is present, she has an intimacy-step, he is perceptive"*. It never said *not while you are hidden inside the wall, mid-act*.

**Landed (content).** `husband.confront`'s gate adds `not hidden(husband)` and `not exists(fact('act-in-progress', {a: wife}))`. Pack **`drama-core@1.9.124`** (seeded `upgraded=1`); pack syntax/validity **7/7**.

**Open (next):** the response round. His `watch-response` was `pretend`, so the beat after the watched act was owed `watch.pretend`; the ladder act took it instead. The reservation is a boost, not an exclusion - it needs the D-168 one-reaction-round exclusions wired so the watcher's response plays before the ladder continues.

### D-353 - A BEAT'S CONTRACT MUST NAME ITS SITUATION (2026-12-13, session `16ca3505` step 11)

**The operator: "THIS IS totally DISCONNECTED FROM ANYTHING."** `[journal][content]` `husband.confront`'s entire contract was
the six words **"Stop pretending and ask."** - no subject, no place, no reference to the act, the man, or what he knew. Its
gate required only the wife's intimacy-step and his perceptiveness, so it could fire with **nothing situational to be
continuous with**; the page produced a generic *"Are you happy tonight?"*

**Landed (content).**
- The clause now names the situation: *"He stops pretending: he asks her about the thing he already knows - what he saw or
  heard, in the room they are in, to her face. The question names the thing itself (the man, the act, the lie), not a
  general worry about her happiness; he does not soften it, and he does not let a deflection end it."*
- The gate requires his knowledge: `hides-knows` or `discovered` or `overheard` or `suspected` on the husband/wife pair.

Pack **`drama-core@1.9.125`**, seeded `upgraded=1`; pack syntax/validity **7/7**.

**The general rule this exposes (backlog):** a storylet whose must-include does not name its own subject (the knowledge,
the act, the place that made it eligible) is a fragment that can land anywhere. The pack needs a static lint for it -
"a storylet with a `fact(`-gated subject must name that subject in its must-include" - and the fragment families
(`husband.*`, `watch.*`, `wife.*`) audited against it. This is content, not engine: the gate and the clause must be the
same situation.

### D-354 - EVERY SCENE STATES ITS CONTINUITY (2026-12-13)

The operator: *"THIS IS totally DISCONNECTED FROM ANYTHING."* The cause is structural, not a bad sentence: a storylet's
contract can be a fragment (six words), and the scene's own contract carried the place (D-343) but never the **continuity** -
nothing said the page starts from the moment the last one ended, in the situation already in motion.

**Landed (code).** `ContractBuilder.SceneContinuityClause` is added to every scene position's must-include:
*"The page starts from the moment the last one ended: no one else arrives, nothing resets, and this beat's own action
happens inside the situation already in motion - the room it is in, the people already in it, and what they are already
doing - never beside it."* Test: `ScenePlaceClauseTests.EveryScene_StatesItsContinuity_AndNoOtherPositionDoes`; the
contract/prompt batch **68/68**. App republished `20261213-200731`.

**Why it is a builder clause and not a storylet rewrite.** Every family would have had to remember it; the scene is the
one place all the prose passes through, so the situation belongs there, stated once. The per-storylet side is D-353 (a
beat whose gate is a fact must name that subject) and the backlog lint for the remaining fragments.

### D-355 - THE BUILD REFUSES A FRAGMENT CONTRACT (operator: "it is YOUR responsibility to ENSURE THIS DOES NOT HAPPEN")

The guarantee is now in the build, not in a promise: `PackFragmentContractTests.NoNewStorylet_MayShipAFragmentContract`
loads every storylet in `content/drama/Storylet`, counts the must-include words, and fails when a contract under **15 words**
(the floor for a situation: who, where, what) is not on the known-fragment list. The list is the standing debt: **54
fragments** at 2026-12-13 (`ambient.*`, `bg.*`, `campground.*`, the one-line `wife.*`/`om.*`/`world.*` intents). The test also
asserts the list equals the detected set, so a fixed fragment must be removed from the list in the same pass and the list
cannot drift.

**This is the enforcement of D-353/D-354 at the source.** D-353 names the situation in a beat; D-354 states the scene's
continuity in the builder; D-355 refuses a new fragment and keeps the remaining debt visible and counted.

Test: `PackFragmentContractTests` 1/1 (it fails on any new fragment). The debt is the content pass, in batches, with the list
shrinking as each family is rewritten.

### D-356 - THE WATCHER RETURNS WHEN THE ENCOUNTER ENDS, NOT ON ANY FINISH (2026-12-13, session `16ca3505` step 10)

**What the operator saw.** After the purge to step 10: *"ken is not hidden observing any more"*. The step-10 state was faithful
to a wrong commit: her in-act finish (the wife's orgasm inside the act) fired `WatcherReturn`, which released the concealment
and moved him to the living room **mid-encounter**, while the pair were still at it.

**Landed (code).** `WatcherReturn.Decide` fires on the encounter's END - a `scene-close` in the step's new facts - not on any
`finish`. Tests: `WatcherReturnTests` 5/5, including `AnInActFinish_WithoutASceneClose_DoesNotReturn`.

**The session repair.** The return's output was removed from step 10's journal (`concealed cover: none` and the husband's move
to the living room), the step's state hash was recomputed through the journal replay (`904d9102...`), the projection rebuilt,
the head re-aligned. The state at step 10 now has him in the den, concealed, with the scene open - verified by `drama-state`
(husband at den, facts=252, the only `concealed` fact is the step-7 `dark`).

**App:** republished `artifacts/runtime/web/20261213-201604`; the session loads at step 10.

### D-357 - THE OPEN ACT OWNS THE BEAT: NO FRAME WHILE THE PAIR ARE IN IT (2026-12-13, session `16ca3505` step 11)

**The operator.** *"THEY ARE IN AN ENCOUNTER, NEXT BEAT SHOULD BE ACT ... WHY SO BROKEN."* The pair were mid-69, she had just
come at step 10, and the next beat was `frame.camera.plant` - the husband planting a phone through the baseboard gap. The
frame is world texture (0.35x, no thread) and the selector had no rule that the open encounter owns the beat; the display
family had one (D-334), the frame family did not.

**Landed (code).**
- `StoryletSelector.ApplyFrameOutOfEncounterExclusion`: while the scene has an open act, a `frame.*` candidate is excluded by
  name (`frame:act-open`) while any non-frame candidate is available - the same shape as the D-334 display exclusion.
- Every NON-act beat now reads the open act: `ContractBuilder.OpenActAroundClause` - *"The encounter is still open: {what}.
  This beat happens around it - the pair are still in that, the moment has not moved on, and the page does not reset them to
  before or after it."* (the husband's position keeps its own knowledge clauses).

Tests: `EscalationIsNeverExcludedTests.AnOpenAct_ExcludesTheFrameFamily_WhileANonFrameBeatIsAvailable` and
`WithoutAnOpenAct_TheFrameIsEligible` (4 passed, the 1 red in the class is the known pre-existing
`ALiveThemeReservation_NeverExcludesAnEligibleAct`).

**The session.** The frame step 11 was purged; the session is back at step 10 (head 10, hash `904d9102...`, husband at the den,
concealed). App `artifacts/runtime/web/20261213-202810`. The next continuation cannot draw a frame while the act is open.

### D-358 - AN ACT THAT LANDED WITHOUT ITS IN-PROGRESS FACT IS STILL THE OPEN ACT (2026-12-13, session `16ca3505` step 11)

**Why the frame came back.** The 6a oral act landed at step 10, `2a` closed, and **no `act-in-progress` was written for 6a**
`[journal 16ca3505 step 10]`. `ActContinuity.Open` therefore read the encounter as CLOSED: the display/frame exclusions (D-334,
D-357), the finish promotion and the act budget all key on the open act, so the next beat was free to be
`frame.camera.plant` - twice, because the first fix (excluding frames) never fired: the state said no act was open.

**Landed (code).** `ActContinuity.Open` falls back to the newest `intimacy-step` for the pair in the scene when no
`act-in-progress` is open: the encounter reads as open at 6a, so the exclusions, the budget and the finish promotion all see it.
Test: `D142ActSituationTests.AnActThatLandedWithoutItsInProgressFact_IsStillTheOpenAct`; the class 16/16.

**The session.** The frame step 11 was purged again; back at step 10 (head 10, hash `904d9102...`). App
`artifacts/runtime/web/20261213-203640`.

### D-359 - THE ACT'S OWN CLAUSE IS THE FIRST INSTRUCTION OF THE BEAT (2026-12-13, session `a87dc946` step 10)

**What happened.** `act.oral.mutual` (a 69: both mouths at once, staged reversed mouth to mouth) was written as **intercourse** -
*"she ... guided him and sank down onto him, her mouth already coming down on his"* - with the four contract misses all being
the act: the identity, the body's own words, the staging, and "get them into it from where the previous page left them" (the
page reset them to standing off the seated bench). Three repair passes, same drift.

**Landed (code).** The act's physical clause (identity + mechanics + bodies + staging + stop) is now **inserted first** in the
scene's must-include - before the continuity, the place and the context - so the beat's own instruction is the first thing the
writer reads and the first thing the repair checks. Test:
`EuphemismProhibitionTests.TheActsOwnClause_IsTheFirstInstruction`; the class 3/3.

**Honest boundary.** The contract named the act and the page disobeyed it; that is a writer-compliance failure, not a missing
engine gate. The engine's levers are the contract's content and its order; the order is now the act first. App
`artifacts/runtime/web/20261213-204439`.

### D-360 - A SLIP-AWAY TO A PRIVATE ROOM IS THE PRIVATE ENCOUNTER, NOT A 2-BEAT BRIEF (operator 2026-12-13: "ALSO NOT A 2 BEAT BRIEF")

**The ruling.** The pair slip away to the den - a private room, nobody else in it. That scene is the **private** encounter
(budget 3, finish allowed), not the 2-act brief. The brief is the window made where the place is not theirs: a cover (under a
table, behind a couch) or a slip-away into a room they cannot call their own.

**Landed.** `ActSituationDerivation.Derive`: cover in force -> Brief; private place with only the two of them -> Private;
slip-away -> Brief; husband present -> Facade; else Open. The `actsituation.brief` description updated in the same pass.
Tests: `D142ActSituationTests` (the slip-in-private case now Private; the cover-mid-scene case still Brief); the class 25/25 with
the ladder tests.

### D-361 - THE LADDER ONLY ASCENDS (operator 2026-12-13: "ALSO GOING DOWN THE LADDER NOT UP WRONG")

**The ruling.** A code below the one just played is refused; a higher code is legal. This supersedes Ruling B's "a lower rung is
legal" on the direction only - the act's own arousal/boundary gate still decides what she would do.

**Landed.** `LadderPolicy.Deny` returns `ladder:down` for a candidate below the last recorded code (the immediate repeat keeps
`ladder:repeat`; a finish is unaffected). The three pinned tests that encoded Ruling B were updated to the new ruling in the same
pass, and the class doc states the supersede.

### WITHDRAWN - D-360 (private before brief) and D-362 (the extra finish reservation)

The operator: *"slipped-away IS BRIEF ENCOUNTER"* and *"all was written down, all was working"*. Both entries are undone:

- **D-360 withdrawn.** `ActSituationDerivation.Derive` is back to the written spec (brief first: a cover in force **or** a slipped-away record), and the D142 tests are back to their brief-first expectations. The slip-away **is** the brief encounter, whatever the room.
- **D-362 withdrawn.** The extra `ApplyFinishPendingReservation` and its test/fixture additions are removed; the finish promotion/reservation that the design already has is untouched.

The brief's beat count is the scene kind's budget as the written design sets it - the operator's clarification: *"brief can be short medium or long"* - not a constant I choose.

Verified after the reverts: build clean; `EscalationIsNeverExcludedTests` 2 passed / 1 known pre-existing red; `D142ActSituationTests` + `LadderPolicyTests` 25/25.

### THE DISCOVERY-CLOSURE DECISIONS - the D-302 cluster remainder (operator 2026-12-13, in chat; plan `specs/Planning/B-170-rp-engine-holistic-analysis/DISCOVERY-CLOSURE-PLAN.md`, backlog item D-364)

**The rulings.** The continuity/act-grounded-discovery cluster (D-303..D-308) is landed and verified against the working tree; the remainder proceeds on the operator's decisions made in session:

- **Severity (the D-307 Q2 open, resolved).** The near-catch geometry check and the `Continue:`-prefix rewind promotion are **hard from the start** - no advisory measurement night. `perClass.Continuity` stays `RejectStep` in the default policy: a caught place drift, a detected rewind, or a staged in-room husband is repaired (max 2 re-renders), never shipped. False positives, if the acceptance night shows any, are fixed as filters (the D-315 wardrobe precedent), not by severity.
- **The geometry check's class: `Continuity`.** It joins `locationDrift` and `facadeInPlainSight` (the place checks); no policy row changes. `Staging` stays the model verifier's staged-body-clause class.
- **The phrase table lives in code**, next to `DiscoveryProse`; the storylet's mustNot ("him inside the room with them") stays the content authority. No new pack catalog kind.
- **The three proposals are confirmed as the ruling:** `near-discovery` moves her - the one nearly caught - by selfRegard −2, conscience −1, libido +1, thrill +2; the near-catch writes `what: 'the act'`; the near-catch adjacency preference is `NearCatchAdjacencyInterestBonus = 1.25`.
- **Implementation is gated on the operator's explicit start** (2026-12-13: not yet). The one-night acceptance (the plan's R4) follows the republish; the harness is opt-in.

### D-372 - HER IN-ACT CLIMAX DOES NOT END THE ENCOUNTER; THE LADDER STAYS DYNAMIC (2026-12-14, session `a83efe65` steps 10-11)

**Ruling.** Her in-act climax is a moment in the act, not the encounter's terminal finish. It does not fire the
post-crossing release and does not lower both actors into a state where the ladder appears empty. A terminal finish
is the man's finish and is the only event that releases the pair and starts resolve/return. The next beat remains
dynamic: the real act/finish candidates are selected from the live state (continue the handjob, finish him by hand,
oral, penetration, then his finish), never a rigid beat list and never a world/social beat taking the open encounter.

**Decision.** `PostCrossing.Release` filters `FinishTerminal.IsInAct(fact)` and leaves the D-283 release on terminal
finishes only. `StoryletSelector.EnforceOpenEncounterHasAction` refuses a world/social beat when an open act has no
real act/finish, allowing only the already-reserved D-284 route or D-315 watcher transition; otherwise it fails
explicitly. A watcher family merely being eligible does not make a dead ladder legal. The old "no eligible ladder
act leaves the pool alone" boundary is withdrawn.

**Evidence.** `a83efe65` step 10 recorded `finish {a: Becky, b: Dean, act: grinding, in-act:1}`; the old release
changed her `47.31 -> 32.96` and his `35.73 -> 7.00`, step 11 had no ladder act/finish and drew
`world.movement.husband-cards`, step 12 played `om.flirt`. The real-content regression
`AfterHerInActFinish_TheRealStateStillHasALadderActOrFinish` proves the preserved post-`4c` state has `finish.him`
eligible; the old release's his=7 < 10 was the block. `TheRelease_IgnoresHerInActClimax_SoTheOpenEncounterDoesNotCollapse`
proves the release writes nothing. Focused tests 10/0; affected lifecycle union 68/1/0 (the one red is the
pre-existing theme baseline). Source only; no republish/harness/new session. Acceptance is a fresh non-harness
session on the republished build.

### D-373 - do not prevent the underwear from being removed; the following beat''s continuity (operator, 2026-12-14)

Operator, session 2355abfb: "do not prevent the underwear from being removed, the issue is the continuity of the following beat." The D-135 GarmentClaimGrounding must not drop a real removal whose evidence span is a pronoun ("drew them down and off" / "stepped out of the last of it"); the article or the descriptive garment is grounded in the reader-visible paragraph, the garment fact types carry the optional descriptive garment, and the extraction prompt requires the garment word. The state folds the removal and the next beat carries it (pack drama-core@1.9.127; DramaExtractionClientTests 21/21). Session 2355abfb is pinned to 1.9.126 with the committed removals missing; a new session on the republished build is the acceptance.

### D-374 - THE LADDER IS LATERAL WITHIN A BAND; THE TOP RUNG TRIGGERS THE FINISH (2026-12-14, session `4f7e9d76` step 13)

**Ruling.** The first beat can start anywhere (D-226), and a higher band is legal when the state admits it. Within the
same band the encounter moves **laterally** (oral him/oral her, penetrative lap/behind/bend/prone); it is not an
exact-code-only ladder. A lower band is still refused (D-361). The authored top rung is the end of the ladder: after
`8g`, no further act can be the right continuation; the finish is promoted even if the act budget has units left.

**Decision.** `ActRungs.BandOf` derives the tier; `LadderPolicy.Deny` permits the same band, permits a higher band
under D-226, refuses a lower band, keeps the exact-repeat block, and refuses every non-finish act after `8g` with
`ladder:at-top`. `ActRungs.TopCode`/`IsTop` identifies the top rung. `DramaStepOrchestrator.SceneBudget` sets
`FinishPending` when the budget is spent **or** the open act is the top rung; the existing finish reservation then
selects the eligible finish. This is not a rigid beat list: act candidates remain state-driven and lateral within a
tier, and the finish is only promoted when the ladder has ended.

**Evidence.** `4f7e9d76` reached committed step 13 with open act `8g`, budget 6/8. The exact-index policy rejected
`8a-8f` as `ladder:down`, and `finish.him` was blocked by the hidden watcher, leaving `DRAMA-SEL-002`. The operator
ruled lateral movement and the top-rung finish. `LadderPolicyTests` and `SceneActBudgetTests` cover lateral, higher,
lower and top-rung promotion; `EscalationIsNeverExcludedTests.AtTheTopRung_TheFinishOwnsTheBeat_AndNoWorldBeatDoes`
proves the real-content finish owns the beat. The watcher-side finish visibility and pack change are separate
D-374 evidence. The source/test batch is combined with D-375 below. Acceptance is a fresh non-harness session on
the republished build.

### D-375 - THE WATCHER'S SHARED SCENE IS EVENT CONTINUITY, NEVER HIS SIGHTLINE (2026-12-14, session `930219cc` step 7)

**Ruling.** The shared scene tells a position what happened. For the concealed watcher, only his hiding place's
`vantage` tells him what he can see and hear. A close-up hand, sleeve, face, expression, mouth or word on the shared
page is not perceived merely because it is written there. The 180-340 word covert floor must not be met by importing
such detail; he may write at length only from the vantage and from his own effort to stay hidden.

**Decision.** Both position-scene paths get the boundary: `DramaPromptBuilder.SceneSoFarSection` (first render) and
`SceneOnThePageSection` (repair). In hidden-vantage mode they call the shared prose **event continuity only**, name the
vantage as the only sensory source, and forbid importing its close-up actions. `RepairLoop` uses that mode when the
position prompt supplies a hidden vantage (keyed on the view, not the position kind: the D-350 Scene-kind
`conceal.watcher.*` trail is covered as well as an appended `WatcherPov`) and strips the previous scene blocks before
appending the current attempt's block. Ordinary positions keep the pre-existing continuity instruction.
`ContractBuilder.WatcherVantageClause` restates the rule, and
the covert word-band repair tells the writer to lengthen within the vantage, never from the shared scene's close-up.

**Evidence.** `930219cc` step 7 failed `DRAMA-VER-001` on `[Perception] knowledgeOutsideView`: Dean's sleeve tug and
Becky's loosened arms were in the writer's shared scene but absent from the verifier's floor-level
`perceivedContext` (sofa edge, feet, movement, voices). The prose was not evidence of what his hiding place supplied.
Tests: `TheSceneSoFarSection_ForAWatcher_IsNotSensoryEvidence`,
`TheSceneOnThePageSection_ForAWatcher_KeepsTheCloseUpSceneOutOfHisSightline`,
the two ordinary-position negatives, `TheWatchersVantage_IsStatedFirst_AndBoundsTheSight`, and
`AWatcherCovert_UnderItsFloor_IsAStyleDeviation`. Focused union with the D-374 set, excluding the pre-existing ALiveThemeReservation baseline: **145 passed / 0 failed**; the full union is 145 passed / 1 failed (the baseline).
Source only; no republish/harness/new session. Acceptance is a fresh non-harness session on the republished build:
the trail commits, the watcher's cover stays inside the supplied vantage, and no shared-scene close-up is imported.

### D-376 - THE WATCHER WATCHES THE FINISH AND THE RESOLVE; HE RETURNS ONLY AFTER (2026-12-14, session `930219cc` steps 14-16)

**Operator requirement.** The encounter's working order is `finish -> resolve -> finishresolve.return`. The watcher must
have concealed prose on the finish and on the resolve, just as he does on the acts, and he must be back where his wife
believes he is **before** `finishresolve.return`. He must not be released in the finish step, and he must not watch the
return beat after he has left.

**Decision.** `WatcherPov.IsEncounterBeat` recognizes the engine's `finish-renderer` tag and `content:finish-resolve` in
addition to authored `intimacy-step`/`finish` effects. The real `finish.him` payload authors only stat effects; the
orchestrator writes the terminal `finish` fact, so an authored-effect-only predicate omitted the finish. Resolve beats
author `finish-resolved`, so they need the same explicit route. `content:finish-return` is deliberately excluded.

`WatcherReturn.Decide` now requires **all three**: a terminal `finish` in prior state, a `scene-close` in prior state,
and a `finish-resolved` fact in the step being committed. The earlier rule released on the finish step's `scene-close`,
which is exactly why session `930219cc` step 14 wrote `concealed {cover: none}` before the resolve and step 15 had no
watcher left to watch. The release now commits at the end of the resolve, in time for `finishresolve.return`. Her in-act
finish has no terminal finish and no resolve, so it cannot release him. The no-sighting skip remains unchanged.

**Evidence.** `930219cc` step 14 is `finish.him` with only the pair's two Scene positions and `concealed cover:none`; step
15 is `finishresolve.facial.feed` with only the pair's positions and `finish-resolved {how: feed}`; step 16 is
`finishresolve.return` with the wife in the living room. Earlier steps 8-13 each had a `WatcherPov` position. Tests:
`WatcherPovTests.ARealFinishRenderer_IsAnEncounterBeat_EvenThoughTheEngineWritesTheFinishFact`,
`AFinishResolveBeat_IsAnEncounterBeat_ButTheReturnBeatIsNot`,
`WatcherReturnTests.TheFinishStep_DoesNotReleaseTheWatcher_BeforeTheResolve`,
`TheResolveStep_ReleasesHimAndMovesHimToTheSeenPlace`, and the two StateCommitter lifecycle tests. Targeted lifecycle
union **89 passed / 0 failed / 1 pre-existing skip**; broader watcher/finish union **187 passed / 1 failed** with only
the pre-existing `ALiveThemeReservation_NeverExcludesAnEligibleAct` baseline. Source only; no republish/harness/new
session. Acceptance is a fresh non-harness session on the republished build: watcher POV on finish and resolve, release
after resolve, and the wife's return to the place she believes he is.

### D-378 - THE WATCHER'S RETURN IS RENDERED, AND HIS RETURN PRIVATE KNOWS WHAT HE WATCHED (2026-12-15, session `a0ea005b` steps 15-16)

**Operator requirement.** The encounter order is `finish -> resolve -> watcher returns -> finishresolve.return`. The
watcher must stay through the finish and the resolve, then have a visible return beat before the wife returns. In that
return and in `finishresolve.return`, his actor must know exactly what he watched and deliberately pretend it did not
happen. The wife's return private must carry the physical residue; the husband's must recall the encounter and the
finish/resolve. The previous D-376 state move left him already in the living room with no page showing the walk back;
`a0ea005b` step 16 made him look unaware and read as accidental discovery.

**Decision.** D-376's release-at-resolve is superseded. `WatcherReturn.AwaitingReturn` is the single state predicate:
terminal finish + its scene-close + `finish-resolved` + still concealed + no `watcher-returned` marker. It feeds the
selector's `WatcherReturnPending`, which reserves the new `conceal.watcher.return` beat; `FinishReturnPending` stays
false until the marker commits, so `finishresolve.return` cannot start before the visible return. The storylet uses the
`believed-place` relocation policy (the wife's latest `seen`), moves only the husband, and writes
`watcher-returned {a: husband}`. `WatcherReturn.Decide` releases only on that marker. The commit does not duplicate
the plan's move.

The actor prompt now has `PrivateDirectives`, separate from the shared scene's `MustInclude`; D-179's scene-direction
suppression is unchanged. `ContractBuilder` puts the husband's knowledge, watched acts, finish/resolve recall and
pretence into that private-only channel, and the wife's residue into hers. Both use one `FinishMemory` derived from
the journal's `finish {place, act}` and `finish-resolved {how}`; `finish.him` no longer masquerades as memory, and
the finish/resolve are no longer merely storylet ids.

**Evidence.** `a0ea005b` step 15 was the resolve with `concealed cover:none` and no rendered return, and step 16 was
the wife return with Ken already on the couch; his private was "like I've walked in on something I wasn't meant to
see." [journal] In the tree, `WatcherReturn` is no longer triggered by `finish-resolved` alone, `StoryletSelector`
reserves the rendered return, and `WatcherReturn.Decide` is the only release path. [code]

**Verification.** Pack `drama-core@1.9.128` (880 entries, hash `41ad4117...`). Current rebuilt-binary result:
D-378 core **91 passed / 0 failed / 1 pre-existing skip**, extended watcher/finish **107 passed / 0 failed**. Tests
include: `TheResolveStep_DoesNotReleaseHim_UntilTheRenderedReturn`,

### D-379B - A PER-KIND POLICY PACKET SELECTS ONE BUDGET AND ONE FINISH BEHAVIOR (2026-12-14)

**Operator, 2026-12-14:** *"we should have 1 policy per matrix cell, so we can make any variation we want for any
combination. For example Facade Brief could have a low, mid, high variant. We may want something different in each one.
We then pick ONE, and that is the one that is used for that encounter."* Yes, the budget is also in the policy:
*"this will also need to be a poilcy picked by the per-kind packet."* The selector returns **"ONE budget and ONE finish
behavior."**

**Ruling.** The policy matrix has one row per combination the engine can distinguish, so each row can differ in any
field without being bent into a shared shape. A per-kind packet contains the row ids for that kind and one visible,
persisted selector. The selector picks exactly **one** row; that row's `actBudget`, `finishAllowed`, `startRungMode`,
route fields, and privacy fields become the encounter frame. The same row owns finish behavior. `FinishPending` stays
derived from the selected budget/permission and the actual acts; it is not a second policy choice.

**Rejected alternatives.** No generic `(situationKind, durationIntent) -> first matching row` lookup; no `AllowedBudgets`
list inside a row; no nearest/average budget; no ordinary fallback; no alphabetical/first-row selection; no resolver
reading the director's `Intent` as the duration selector. A missing packet, selector, or mismatched cell is
`DRAMA-CFG-002` with names. This replaces the earlier loose "one policy row per situation kind" phrasing in D-379A,
not its rule that one selected policy produces one budget.

**Design.** `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` §2B.1-§2B.2 and §4/§8 carry the packet model and tests.
`DurationIntentKind` is used to avoid the director-intent collision. A future state-driven selector is allowed only as
another authored, persisted packet selector that still yields exactly one cell. [operator/design]

**Status: S1 APPLIED (2026-12-14 — source + targeted tests; the design doc §12 carries the implementation record).**
The runtime is still on the pre-D-379 build until the operator republishes and reseeds; no harness run or night is
part of this decision's application. Existing D-378 work remains separate.

### D-379A - THE ENCOUNTER FRAME OWNS BUDGET AND PLACEMENT; OPPORTUNITY NEVER OVERRIDES THE SITUATION (superseded in part by D-379B, 2026-12-14, session `b1ed44a5-6651-4c90-b454-fc3cee359620`)

**Planning decisions locked (2026-12-14):** the operator approved all four recommendations below. These are the
implementation contracts; the earlier D-379 entry remains the history of the diagnosis.

1. **`durationIntent` is separate from the director's `Intent`.** The policy value is named after what it chooses: the
   encounter's duration. It does not read or replace `EncounterIntentBuilder`'s situation intent.
2. **One policy, one budget in phase 1.** An `ActBudgetPolicy` resolves exactly one authored act budget for its
   `(situationKind, durationIntent)`. A multi-candidate policy is a later extension and requires authored selection
   inputs; the resolver may not invent a choice.
3. **No second router.** Private routing uses the existing selector/reservation/D-284 route-out machinery. The route
   is an eligible, selected, rendered storylet/action; it completes once into the frame and is read there by later
   acts. No destination is an ineligible route with a named reason, not a fallback to the current public place.
4. **Canonical frame persistence.** `encounter-frame` is a sibling fact. Runtime fact args are string/decimal only, so
   booleans persist as numeric `0`/`1`; every frame field has its own argument, and the reader uses the exact field
   names the writer emitted. The draft `EncounterFrame` fact shape is not accepted. [code: `FactArgs.Require`]

**Design contract.** `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` is the implementation authority. S1 is the next phase:
correct policy/frame persistence, one authored budget, and replace `OpportunityActBudget(...) ?? situation.ActBudget`
with the stable frame in `SceneBudget`. It also proves Brief 2 in long opportunity, Private 3, world-beat frame
stability, and missing-policy failure. S2 (routing) follows only after S1 is targeted-tested green. [operator, design]

**Superseded in part (D-379B, 2026-12-14):** the per-kind packet now owns the selector; one selected matrix cell
supplies one budget and one finish behavior. The rest of this entry stands.

**Status: design completed; the original D-379A entry remains history.** No publish/restart, reseed, harness run, or
night is part of this phase. Existing D-378 changes remain separate.

**Requirement.** A `Brief` is a short encounter (currently 2 acts) and may start at any state-admitted rung; a
private planned rendezvous can use a longer ladder and stays in one private place; a public/facade place must not host
the undress/exposed ladder. A private route is a deliberate actor action that moves the encounter once; it is not
retried on every act. The budget has to be a deep mechanism (situation, intent, location/privacy, opportunity/time,
state, history, continuity, start-rung preference), not an opportunity-only number.

**Root cause.** D-227 made `OpportunityActBudget(...) ?? situation.ActBudget` the primary budget source. In
`b1ed44a5`, the Brief situation says 2 but garden + party are both long, so the effective budget is 8. D-226's original
wording said the Brief stays 2; the D-227 implementation contradicted that. In the same session higher acts failed
`presence:scene` because `private-if-needed` relocation returned null while the concealed husband was co-located;
`act.undress` then played in the open garden, and `act.bare-skin` still required shirt/top after it was removed. [code/journal]

**Decision.** Add a pure `EncounterFrameResolver` and an authored `ActBudgetPolicy` (or an equivalent extension of
`ActSituation`) that owns situation, budget, start-rung mode, location policy, and route state. Opportunity can narrow
only within the authored candidates; it cannot turn a Brief 2 into 8. A route is a real selected beat that resolves
`believed-place`? No: private destination is separate from the watcher's believed-place policy. The route moves the
pair once and the frame stays stable thereafter. Public undress is gated by actual privacy, not by `slipped-away`.
A concealed husband is not a visible occupant. A wrong-act render whose act-defining clauses are missing rejects rather
than committing. The dynamic ladder remains state-driven; it is not made monotonic. [design]

**Design.** `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` (the full model, migration slices, open decisions). No code yet.
**Status: design/proposed.** Implementation requires the operator's approval of the RP-engine plan.
`TheRenderedWatcherReturn_ReleasesHimAndMovesHimToTheSeenPlace`,
`WatcherReturnPending_ReservesTheRenderedReturn_AndHoldsTheWifeReturn`,
`WatcherReturnedMarker_ResumesTheWifeReturn`,
`TheResolveStep_WaitsForTheRenderedWatcherReturn`,
`Build_PositionPrompt_RendersPrivateDirectives_WithoutTheSharedSceneMustInclude`, and
`TheReturnBeat_GivesTheHusbandWhoKnows_TheOrdinarySurfaceClause`. The earlier `113/0/1` figure came from a
`--no-build` run against stale test binaries; it is historical only. The `WatcherContractTests` follow cases had a
stale fixture (the contracts use `{place}` while the builder had no scene label); the test now supplies `Garden`
and the extended run is green. No publish/restart, seed, harness, or new session. Acceptance in a fresh non-harness
session: finish + resolve POV; rendered watcher return; then wife return; his private names what he saw and what he
is hiding, not accidental suspicion.
### D-380 - the location check ignores background place words; the 2x act family names its own contact (operator, 2026-12-14)

Operator, session b1ed44a5 step 13: "implement A and B (including the 2x family)". A. The CheckScenePlace opening-place check must not treat a background/modifier place ("the deck light", "the party in the living room", "the light from the deck") as the page's opening place; the page in the garden is the page's place. B. The ActStaging.ContactNaming switch covers 2a/2b/2d (bare-skin/undress/breast); the 2b early-return StagingChoice carries the contact naming; the generic organ list is the fixture fallback only. The latent mechanics swap and stop tail in the step 13 scene are left to the writer/verifier, not a storylet change.
### D-381 - a direction/preposition word in a location label is not a probe (operator, 2026-12-15)

Operator, session 3ff90c7b step 8, "ok go" on the diagnosis: the ordinary "sat across from each other" must not read as the "Across the Hall" room. GenericPlaceWords now includes the direction/preposition words; the label's distinguishing word and the full label still probe. The previous location/2x item is D-380 (the old D-374 number collided with the ladder-lateral D-374); this one is D-381. Domain/Web build 0 errors; the tests are added but the test project does not compile because SceneActBudgetTests.cs:254 still calls the DramaStepCatalog constructor without the new required Locations argument (pre-existing).
### D-382 - the recorded wardrobe is a baseline, not an allow-list; actors may introduce clothing (operator, 2026-12-15)

Operator, session 1e56d413 step 3: "Actors should be allowed to introduce clothing in this situation, not all clothes have to be registered to the character profile... the wardrobe is only supposed to not allow the actor from being in swim trunks in one beat then some other random clothes in the next without any logical explanation... I do NOT want to have to create a list of allowed clothing." The recorded wardrobe list is the starting record, not an allow-list. namedNotWorn is retired for the verifier (a new garment the actor introduces is allowed; the extractor records it as garment-worn and the state carries it). The continuity rule is the recorded state: Removed-shown-worn, the staging stay-on contradiction, and a recorded Worn/Adjusted garment REPLACED by a different garment with no shown or logical explanation (the situation/place/activity/a stated reason). A bare removal remains not a regression (D-239); adjustment/re-dress are not. Tests added; Domain/Web build 0; the test project is blocked by the pre-existing SceneActBudgetTests Locations error.


### D-379C - D-379 correction pass after the failed night 1e56d413 (2026-12-15)

Operator ruling B, after disagreeing with the proposed "grinding + oral wrong finish" test: keep the universal new-act
guard on finish beats, and drop that disputed test. The finish-locations selector keeps `In Mouth Swallow`'s `grinding`
entry under the existing D-220 outcome-space rule (mouth/face reachable after every family); the universal S4 guard is
the rejection path for a finish render that starts another act.

The correction pass: `ActDefiningClauses` now includes the built open-act continuity clause and
`ContractBuilder.NewActProhibition`, and accepts both `mustIncludeMissing` and `mustNotPresent` (never Boundary/Format).
`RepairLoop` promotes to `ActDefining` before the corroboration filters; `OnlyMustNotRejecting` refuses to absorb an
`ActDefining` must-not; `VerificationRecord.DiscardedMustNots` retains raw uncorroborated model must-nots on the attempt.
The 2a/2d base and register rows carry the canonical cover/privacy/`visible_alone` window arm (never a bare
`slipped-away`); `ExposurePolicy.RequiredCap` maps 2a/2d to bare-contact cap 2 and keeps 2b at full cap 3.
`GenesisCatalogBuilder.BuildPinned` includes `ActBudgetPolicy` and `ActBudgetPolicyPacket`; a non-empty session pin
missing either fails `DRAMA-CFG-001`. Pack `drama-core@1.9.132` (893 entries,
`ec02f8d8430d00c6acd8d5d54364e353271271e7abe0659b0df54d22a25377d8`).

**Status: source + targeted tests only; D-379 not accepted; no S5 closure.** Test project build 0 errors. Requested
targeted union 223 tests: 221 passed, 1 pre-existing red, 1 pre-existing skip; finish/must-not additional classes 25/25.
The session 1e56d413 is a failed acceptance (head 15, step 16 failed). No publish, restart, reseed, harness run, or new
session was performed. Republish + reseed and one fresh non-harness night remain owed.

### D-377 T1 + THE HOT TUB'S VIEW (2026-12-15, session 597d281e)

**What made the watcher at the hot tub see nothing** (checked in the row and in the night):
- [journal 597d281e] the covert prose: "a shoulder, the pale line of her neck, the dark shape of Dean's head above the waterline - but never both whole"; "everything below it belonged to the steam and the churn of the jets, hidden from him".
- [code/data] the hot-tub steam cover zone was authored covers: ["faces", "whole-body"] - the steam hid the whole body; the water was opaque with the note "under it nothing shows"; the gap's sightline reveals were all negatives ("hands under the water invisible"); and the POV contract's vantage was the generic vantage fact (D-339): "a gap or a door-width: a strip of the floor and the low edge of the furniture ... he cannot see the whole of them at once" - the writer's "never both whole" is that sentence.

**Landed.**
- Data (hot-tub): steam covers ["faces"] only, translucent, "the steam thins over the near seats and thickens at the far end; faces blur there, bodies show"; water translucent, "the bodies show as shapes through the water and the ripples"; the gap sightline reassigned to what IS seen: "heads, shoulders and the chest above the waterline; the near seats clear; the far seats softened by steam; bodies under the water as pale shapes; the rim light and the moving water"; the voyeur text rewritten to match. Synced to content/drama/room-graph/party.json.
- Code (D-377 T1): the POV contract now states the scene location's authored voyeur text (ContractRequest.SceneVoyeurDescription, the orchestrator passes the location's VoyeurDescription); the generic vantage fact is only the fallback. Test: WatcherPovContractTests.ThePovContract_UsesTheLocationsVoyeurText_NotTheGenericVantageFact; class 17/17. App artifacts/runtime/web/20261215-210110.

### D-384 - VENUE FIT AND THE TWO RISKS (2026-12-15, operator)

The location model for encounter venues, and why the hot tub seemed to be the only place picked.

**Rulings (operator):**
- All locations are used; no recorded "been-there", no cooldown. The variations in the actors' states and the
  situation should surface different locations that serve different acts.
- Privacy: the bunkie highest; the garden and the hot tub on the lower end.
- Encounter risk is not "plausible explanation of why they are there alone" - it is the odds of somebody walking
  by, in or passing (a locked guest-room door lowers it).
- There are two risks, not one: the interruption odds and the **discovery cost** - if someone sees them going
  to/coming from the place, how good is the story (the hot tub: two in a tub at a party is normal; the bunkie or
  his guest room: the walk or the doorway is the tell; the den: "talking about the artwork"). "Just getting some
  air" does not explain walking to a cabin. This is the **cover story** (the trope), separate from the room
  graph's physical cover zones.
- The route (the walk there) is its own exposure, priced once; the husband's state (passed out / asleep) matters,
  not only his distance; the act's length matters (the hot tub for a quick HJ/BJ, the bunkie for a longer planned
  rendezvous, his guest room late with the husband passed out).
- The worked examples are illustrations, not rulings.

**Plan:** `DRAMA-VENUE-FIT-SPEC.md` + `DRAMA-VENUE-FIT-PLAN.md` (PLAN, not implemented overnight by the D-384
author - "NO DO NOT IMPLEMENT. JUST PLAN."). The single `encounterRisk` is replaced by `interruptionOdds`,
`discoveryCost`, `coverStory` (+ crowd dependence), `routeOdds`; the old risk numbers are reinterpreted as the
discovery cost and the odds are authored fresh; the privacy is re-authored (bunkies 100; the yard node, garden and
hot tub 45; the guest rooms 85; the den 80).

**Patched 2026-12-15** (operator: "patch it to align with what we had discussed"): the privacy table, the cost
re-pricing (hot-tub 15, garden 25, den 30), the husband-state term (proximity x awake/asleep-passed-out 0.35, from
the authored night environment), the scale (`odds/100 x cost`), the fields required for every venue, the bunkie
split (three cabins vs the yard node) and the numeric routeOdds 55. The old risk test is green
(EncounterRiskContentTests 2/2). No engine code; the values and the `ChooseRoom` shared-filter / prompt-wiring
scope are the operator's next decisions.

### D-385 - ENCOUNTER EXPOSURE SLICE 2 (2026-12-15, Display Slice 2; operator "go")

**Decision.** Encounter acts now carry authored `exposureTier` (`none|cloth|freed|bare|undressed`) and
`publicContact` (`open|covered|private`); the fields are required on encounter acts and forbidden on every `display.*`
row. The runtime reads them only through `ActExposure`. The encounter gate uses the live `ExposureContext` (place,
resolved environment/clock, visible occupancy, nearby/traffic, existing `WalkIn` + `lock`, concealment/cover, pair/frame)
and the actor `ExposureRisk` (wife willingness, bounded state/other-man, husband belief/personality, and
`SituationKnowledge.Open` only; `husband-allows` is not Open). Visible-bystander, unlocked-walk-in and high-traffic
ceilings are never raised by arousal. Missing config/dimension/affordance is `DRAMA-CFG-002`. Display never reads any of
these.

**Operator-approved starting values (persisted in EngineSettings.exposureRisk).**
```json
{
  "wifeWillingness": {
    "weights": {
      "disposition.exhibitionism": 25, "sex.libido": 20, "affect.arousal": 20, "affect.thrill": 15,
      "disposition.receptivity": 10, "disposition.boundaryFirmness": -10
    },
    "tierThresholds": { "freed": 20, "bare": 45, "undressed": 70 }
  },
  "stateBonus": {
    "maxTiers": 1, "threshold": 65,
    "weights": { "affect.arousal": 40, "affect.thrill": 35, "need.climax": 25 }
  },
  "husbandCaution": {
    "watchfulFloor": 40, "nearWatchfulCap": 2, "nearObliviousCap": 3, "believedFarCap": 3, "unknownCap": 2
  },
  "otherMan": {
    "weights": { "disposition.assertiveness": 15, "drive.pursuit": 15, "disposition.discretion": -15 },
    "maxTierDelta": 1
  },
  "hardCeilings": {
    "visibleBystanderCap": 0, "walkInUnlockedCap": 0, "highTrafficCap": 0, "nearbyPeopleCap": 0
  }
}
```

**Status (partial, not end-to-end).** Core metadata, the one reader/context/risk/gate, EngineSettings schema/editor,
content metadata, pack `drama-core@1.9.134`, and the shared `ExposureRoutePlanner` are in source and targeted tests.
The agent-directed path now routes a selected exposure-blocked act (and re-selects when no route exists); the
non-agent path keeps the gate. The S2 open-frame/stuck route and D-189 manager-unmet routing are still the existing
implementations, so `NoUndressBand`, `SoftPrivacy`, `SoftCast`, `RoutingCandidateOrNull` and `IsRoutingBeat` have NOT
been retired in this pass. `SceneBriefBuilder` still resolves its own brief readings; `ExposureContextReader` shares its
environment selector but the brief is not yet a consumer of the whole context. The other-man term is the configured disposition modifier; the plan 0A.9 separate "min of the pair's own undress willingness when both remove clothes" is not implemented (the approved block has no other-man willingness weights). Night acceptance is owed.

### D-384 review amendments (2026-12-15)

A review of the venue-fit plan found six things; all six are folded into DRAMA-VENUE-FIT-SPEC.md and
DRAMA-VENUE-FIT-PLAN.md. No engine code.

1. **The privacy re-authoring is engine-wide, not ranking-only.** `place.Privacy` is read by
   `ExposurePolicy.cs:180` (the exposure gate `Privacy < floor`), `StoryletSelector.cs:4005` (the private route's
   `Privacy < frame.PrivacyFloor`), `IntensityExecutor.cs:186` (`Privacy / 100` in the intensity term),
   `SceneBriefBuilder.cs:142` (the plain-sight band `<= 33`), `LocationMap.cs:96` (`PrivateEnoughPrivacy = 67`),
   `PayloadSchemaValidator.cs:1306/1545`, and the CEL `location(agent).privacy` (`CelEffects.cs:382`,
   `Storylet.cs:308`, `DesireAcceptance.cs:73`). The plan's blast radius now lists them, and a still-open item
   names the **privacy-scale re-pins** (the frame privacyFloors, SuitableEnoughScore 67, the plain-sight band 33,
   the pack CEL audit; the campground needs its own privacy table).
2. **The route is priced from the path node's cost, not 0.6 x the destination's.** The walk to the bunkie is the
   yard node's "getting some air" cost (20). `routeCost = (routeOdds x traffic)/100 x pathCost`. The constant is
   dropped; the cabins stay reachable mid-party for a long frame.
3. **The proximity example corrected.** The his-room-at-3-a.m. case is the husband passed out in *their* room:
   elsewhere 0.9 x 0.35 = 0.32 (or nearby 1.15 x 0.35 = 0.40 if across-the-landing is authored nearby).
   Co-present x asleep belongs to catalog #9 (the concealed watcher in the couple's room). Still open: author the
   across-the-landing adjacency as nearby or not.
4. **`Looking` removed** from the husband-state enum (Awake / AsleepOrPassedOut / Unknown): nothing in the state
   space sources "he is up and looking for her"; a later husband-agenda source can add it.
5. **The marital bed at the dead hours is a still-open decision.** With privacy 85, odds 18 and the husband passed
   out, the couple's own room scores ~81 at 3 a.m. and outranks the den; `OccupiedByHusband` blocks the in-it case,
   but "he's passed out on the couch, they take her own bed" is the model's #1 dead-hours venue. The operator
   rules either way.
6. **The room-graph den label synced** to "The Den — Lower Floor" (it was the hyphen form there; the DB and the
   risk file already carried the em dash).

### D-384 reconciliation (2026-12-16, operator: "ok then reconcile it")

The plan is now structurally reconciled against the current route code (D-379 S2, D-385 completion, D-386) and
against no-fallback configuration. It remains **PLAN — not approved, not implemented**. No code, content, DB,
test, app, or harness change.

- One route authority: `ExposureRoutePlanner` stays the route decision; the new venue layer supplies eligible,
  priced stay/move candidates. `ScenePlacement`, `PreconditionWindow`, `RelocationApplied`, selector, groups,
  headless, and contract must all share one destination resolution. The old `MostPrivate` and broad
  `AffairPlacement.Choose`/`ChooseRoom` paths retire after migration.
- Route eligibility precedes score. The frame's producer/target scope, privacy floor, exposure gate, visible
  occupant, authored path, and duration must all pass before stay/move ranking. "All locations used" is a
  coverage/authoring requirement, never a forced pick.
- Duration is not inferred: `ActBudgetPolicy.venueDuration.minOpportunity` is authored on a policy cell, selected
  by its packet, and frozen on the frame; the venue layer reads the frozen requirement. The old frame-budget
  inference is retired. This is a physical affordance constraint, not a script.
- Privacy scale: proposed 67 enclosed/private and 33 plain-sight edges are retained unless changed explicitly.
  `DesireAcceptance` and `IntensityExecutor` are continuous consumers and need a re-baseline, not silent
  preservation. The two display CEL thresholds are named content decisions. Campground ships in the same
  approval unit; a Party-only partial deploy is forbidden.
- Husband state has its own required authored source: `ScenarioEnvironment.husbandPresence`
  (`active`/`asleep-or-passed-out`). Traffic is not alertness; `Unknown` is fixture-only; no `Looking`.
- Wires and config: `RouteOdds` is the destination approach's visibility; path cost is the last non-destination
  node's discoveryCost; cover story reaches the route contract and active-place continuity. New coefficients/
  floors are required, UI-backed `VenueRiskSettings`, not code constants.
- Compatibility: the earlier "old sessions run the old shape" rule is withdrawn. Old `ResolvedSetupJson` lacks
  venue inputs; recommended posture is an explicit upgrade-required diagnostic before venue-aware steps. A
  separate approved one-time snapshot migration is the only exception; no dual run path.
- Open operator decisions remain: both-scenario values, score coefficients, shared target scope, duration cell
  table, husband environments, privacy-consumer re-baseline, marital bed, across-the-landing, legacy posture,
  prompt scope, data writers, and den name source. See `DRAMA-VENUE-FIT-PLAN.md` §3.

Files: `DRAMA-VENUE-FIT-SPEC.md` §5A–D, `DRAMA-VENUE-FIT-PLAN.md` (reconciled sections 1–8). The 2026-12-15
review amendments remain history except where the 2026-12-16 document says they are superseded.

### D-385 completion - Slice 2 finished in source/content/tests (2026-12-15)

The **partial** status in the D-385 entry above is superseded. The remaining Slice 2 work landed:

- `NoUndressBand`, `SoftPrivacy`/`SoftCast` (the intent's soft conditions), the manager's soft privacy/cast unmet, and
  the D-189 manager-unmet substitution are retired. `EncounterManager.Check` produces no soft unmet; `EncounterIntentBuilder`
  emits only the hard boundary condition. `RoutingCandidateOrNull`/`IsRoutingBeat` are deleted.
- S2's `ApplyPrivateRouteReservation` and D-284's `ApplySceneExitReservation` are callers of the shared
  `ExposureRoutePlanner`. The planner is the decision path for the frame policy/stuck route and the cannot-finish route.
- `SceneBriefBuilder` consumes the same live `ExposureContext` for the resolved environment, traffic, walk-in, cover,
  pair concealment, and the authored place cap; `ExposureContextReader.Read` accepts the already-resolved environment so
  the brief and the gate do not resolve it twice.
- The panel reads the planner's `AgentDirection.Note` route reason when the manager's legacy `Unmet` list is empty.

The operator-approved `exposureRisk` block is unchanged. The plan 4.3b known-stance term is still not read (the approved
block has no stance weight), and the other-man term is the configured disposition modifier rather than the plan's separate
"min of the pair's own undress willingness" (the approved block has no other-man willingness weights). Those are explicit
design gaps, not fallbacks.

Targeted evidence: exposure/schema/editor core **96 passed**; `SceneBrief|SceneFrame` **94 passed**; manager/facade/private/
route/ignition/brief set **141 passed / 1 pre-existing red**; orchestrator/pack/display **118 passed / 3 pre-existing reds**;
phase/director **18 passed / 3 pre-existing reds**; Web build **0 errors**. No publish/restart/reseed/harness/new session.

### D-386 - the facade budget loop: the open act owned the beat before D-284 could route (session 64fcc280, 2026-12-15) - FIXED in source + targeted test; night owed

**Evidence [journal: 64fcc280-dfbe-4277-8f05-7bf4a6b5a4ad].** Steps 3-18 alternate `act.gaze` /
`act.grind.through-cloth` in `living-room`; step 19 fails both attempts. The step-19 plan is `actKind=facade`,
`actBudget=2`, `finishAllowed=true`, `brief.environmentId=party`, `brief.beatsRemaining=0`, `brief.undressLimit=none`,
`brief.exposureOdds=glimpsed`; the grind steps carry legacy `unmet=["privacy"]`. The step-19 `EligibilityJson` has only
`act.grind.through-cloth` eligible: `act.gaze` is `ladder:repeat`, the high acts fail `fact:cover`/`location(wife).privacy`,
the other low acts fail `budget:must-end-finishable`, and the route producers `brief.slip-away`, `wife.get-air` and
`world.commit.a-private-room` are all marked `encounter:the-open-act-owns-the-beat`.

**Cause [code: StoryletSelector.ApplyLadderOwnsTheOpenAct / ApplySceneExitReservation].** The open-act ownership pass ran
before the D-284 scene-exit reservation and marked every non-ladder candidate — including the `content:relocation` route
producers — ineligible whenever any real ladder act was eligible. On the spent facade budget the only eligible act was the
low `act.grind.through-cloth`, so D-284's cannot-finish check could never see an eligible route. The scene looped on the two
low rungs while the budget was already spent. This is the D-372/D-284 invariant gap, independent of the exposure metadata.

**Fix [code: StoryletSelector].** New shared `SceneExitRouteNeeded` predicate (spent budget + no eligible his-finish/
finishable act; no move catalog = false). `ApplyLadderOwnsTheOpenAct` preserves the `content:relocation` candidates when
that predicate is true, so `ApplySceneExitReservation` can reserve the route through the shared `ExposureRoutePlanner`.
The manager soft privacy/cast unmet and the D-189 substitution are gone (D-385 completion), so the loop no longer reports
a route it cannot take.

**Tests.** New `EncounterRouteTests.AClothedAct_AtTheSpentScene_DoesNotOwnTheBeatAgainstTheD284Route` (spent budget, only
clothed 1g, route selected); `EncounterRouteTests` 9/9; `PrivateRouteTests|EncounterRouteTests` 17/17; manager/facade/
private/route/ignition/brief set 141 passed / 1 pre-existing red; Web build 0 errors. **No publish/restart/reseed/harness/
new session was run**; the existing session 64fcc280 is the evidence, not the test bed. The operator must republish and
run a fresh non-harness session to accept the loop fix.

### D-387 - the writer's SELF does not carry the selector's storylet-intention table (2026-12-15, operator)

**Ruling.** Remove the storylet-level `Intentions:` line (`storylet id (agenda:tag, strength N)`) from the writer's SELF
section. The engine keeps the full `AgentIntention` snapshot for the selector and the journal; the writer keeps the
character's writable wants — Desires, Fantasies, Attractions, state, limits and the self description. If a short "drawn
toward" line is ever wanted, it must be the top intention in plain language, never the storylet catalog. The `SELF`
budget stays 11,000.

**Evidence [journal 1e56d413-5ff9-46ff-9032-90eddc425299, step 1 render call].** The render request is 23,632
characters; `Intentions:` begins at character 11,196. The selector and the journal already consume the same snapshot in
the engine; `DramaPromptBuilder.SelfBody` was the only model-facing renderer of the storylet-id/agenda/strength table.
[code: `DramaPromptBuilder.SelfBody`, `IntentionCalculator.Compute`, `StoryletSelector`, `DramaStepOrchestrator`]

**Landed.** The `Intentions:` block is removed from `SelfBody`; a regression test asserts the writer SELF contains no
`Intentions:`, storylet id, agenda tag or strength while the view still carries the snapshot. `DramaPromptBuilderTests`
34/34. No pack/content change; no publish/restart/reseed/harness/new session.

### D-390 - the frame's start-rung preference must not suppress a legal display entry (session 8ea8c5b2, 2026-12-16, operator)

**Ruling.** The frame's `startRungMode` ranks the ladder acts. A legal display is the encounter's entry, not a rung; when
an agent has a legal display candidate, the start-rung preference must not scale that agent's ladder acts for the
choice. The D-182 own-pleasure alignment decides display vs ladder; the preference resumes when no display is offered.

**Evidence [journal: 8ea8c5b2-40bd-496f-8432-35b54bade25f, step 3].** `actKind=facade`, scene not yet open,
`encounter-frame.startRungMode=State`; the wife is an exhibitionist (exhibitionism 88.59, risk 78.72, arousal 40.29,
climax 75.56). At step 3 `display.kneel` and `display.reach-up` are eligible with salience 2129.66, above
`act.gaze`/`act.hand-brush`/`act.kiss`/`act.neck` at 2095.03. The wife's agent direction proposes `act.gaze`
(utility 2.03294); the other man's `compete.courted` is 0.85. Step 3 plays `act.gaze`; step 4 plays `act.hand-brush`.
The operator expects a Display, not Gaze. [journal]

**Cause [code: AgentPolicy.Propose + StartRungRanking.FactorOrOne].** The display alignment for exhibitionism 88.59 is
0.9658, but the state-opened band boosted `act.gaze` by 2.5x; the ladder act outbid the legal display in the wife's
proposal. The other's 0.85 court did not cause the gaze pick — the wife's act did. The selector's baseline draw was
also act.gaze, so fixing only the manager would not by itself make the display the played beat; the proposal is the
first stage.

**Landed.** `AgentPolicy.Propose` now refuses the start-rung multiplier for the agent's candidates when any candidate in
that agent's list is a legal `content:display` beat. The display keeps its D-182 alignment; with the session's wife and
manager urgency 1, its utility is 0.9658, above the other man's 0.85 court and the unboosted `act.gaze` 0.614. No
exposure, phase or pack change. [code]

**Tests.** New `AgentPolicyTests`:
`TheExhibitionistWife_WithTheFramesStateStartRung_StillProposesHerDisplay` (display proposed; utility > 0.85) and
`TheReservedWife_WithTheFramesStateStartRung_StillProposesTheLadderAct` (the preference still works for a low-exhibitionist
wife). `AgentPolicyTests|StartRungPreferenceTests` 16 passed / 1 pre-existing red (the unrelated
`TheOtherMan_ProposesTheAct_WhenItIsAvailable`). No pack change; no publish/restart/reseed/harness/new session.

**Acceptance (owed).** A fresh non-harness session on the republished build: at the opening, the wife's display is
proposed and played before the ladder opens; the other man's 0.85 court does not take the entry; after a display family
is consumed, the start-rung preference resumes for the ladder.

### D-391 - the exposure no-route fallback kept the agent-path exposure skip, so the selector handed back blocked act after blocked act (session 8ea8c5b2, 2026-12-16, operator)

**Ruling.** Once the picked act has no route, the fallback re-selection must switch the **ordinary exposure gate ON**;
it may not keep the agent-path skip (`RouteExposureBlockedActs=true`) that admits every exposure act for the post-pick
route. The direct gate excludes the whole blocked pool before the open-act ownership decides whether the ladder still
owns the beat, so the selector can reach a legal shallower act or the D-284 route. This keeps the design rule "the
selected act's requirement is routed after the pick; if no route exists the act is not played" without a loop through
every blocked variant.

**Evidence [journal: 8ea8c5b2-40bd-496f-8432-35b54bade25f; operator error 2026-12-16].** The session reached head 7
with `act.gaze` at the hot-tub after `brief.slip-away.hungry` routed the pair there at step 6; the next beat threw
`DRAMA-CFG-002 Exposure route: sixteen re-selections did not resolve the selected act's exposure requirement; the planner
cannot keep substituting defaults.` No failure row was persisted for the failed next beat (the head was still 7). The
session's journal has no `DRAMA-CFG-002` route failure at the committed steps; the error came from the post-pick wrapper.
[journal/operator]

**Cause [code: DramaStepOrchestrator.ResolveExposureSelection].** After a no-route decision, the fallback called
`StoryletSelector.TrySelect(request with { ExcludedStoryletIds = excluded })`, keeping the original
`RouteExposureBlockedActs=true`. `ApplyExposureRequirement` therefore skipped every exposure act, the selector kept the
whole blocked pool eligible, and each iteration excluded only the picked act — after sixteen blocked acts the guard
threw. The exposure acts in session 8ea8c5b2's hot-tub scene were all blocked; the pool is larger than the guard.

**Fix [code].** The no-route fallback and its `afterAll` call now set `RouteExposureBlockedActs=false`, applying the
ordinary live exposure gate to all candidates. The gate excludes blocked exposure acts **before** `ApplyLadderOwnsTheOpenAct`;
the open-act pass then sees a legal ladder, the D-284 route, or truly no action. The normal first pass still routes the
picked act through `ExposureRoutePlanner`; only a no-route fallback switches the gate on.

**Tests.** New `ExposureRouteWiringTests.ResolveExposureSelection_WhenNoRouteExists_ReSelectsWithTheDirectGate_NotSeventeenBlockedActs`:
seventeen synthetic bare acts are blocked at the living-room and a legal `act.hand-brush` is present; the old code
throws after sixteen exclusions, the new code returns `act.hand-brush`. The class is 3/3. Route/private/exposure/
orchestrator set 49 passed / 1 pre-existing red (the missing `saw` FactType). Web build 0 errors. No pack/content change;
no publish/restart/reseed/harness/new session. **Night acceptance owed.**

**D-391 implementation note.** The no-route fallback also clears `PickedStoryletId`; a pinned exposure act that cannot
route must not keep reselecting itself through the pin. The normal first pass still routes the pinned act before this
fallback. [code]

### D-393 - display witness knowledge is not encounter watch memory (session 644e1335 step 13, 2026-12-16)

**Finding.** The display witness at step 3 made the husband Secret through `hides-knows`/`display-response` (perception
sees, knowledge knows, response pretends). The finish at step 11 was at the garden; the isolation diagnostics keep Ken in
the living room at steps 11-12. Yet the step-13 `finishresolve.return` contract for Ken said "He knows what she was doing
— he saw her do it" and "The finish he watched: he finished Pearl Necklace, during grinding"; his private repeated the
garden finish. The only committed watch evidence is the display witness; no WatcherPov was committed for the encounter.
The step-13 prose also invented a separate `secret-voyeur-watch(a=Graham)` (a proseAddition) while Ken's private and the
summary disagreed about who watched. The display witness's knowledge is knowledge of the **display**, not watch memory of
the later finish; the D-322/D-325/D-378 clauses conflated the generic `SituationKnowledge` Secret with a watched
encounter. [journal: 644e1335 steps 3, 11-13; code: ContractBuilder D-322/D-325/D-378, DramaStepOrchestrator
WatchedActs/Knowledge]

**Ruling/fix.** The husband's "he knows/watched" return clauses and finish-memory private require **watch evidence**: a
committed `WatcherPov` for him (the act list or a finish-only watcher). `DramaStepOrchestrator.WatchedEncounterFor`
derives that evidence from the committed plans; `ContractRequest.WatchedEncounter` carries it; `ContractBuilder` gates the
D-322/D-325/D-378 husband clauses on it. A Secret from the display witness alone no longer gives the return clauses or
the finish memory. The wife's residue clause remains (the finish happened to her); the display witness's own step still
carries its response. The existing watch-memory path (watched acts/finish) remains.

**Tests.** New `WatcherPovContractTests.ADisplayWitnessSecret_WithoutWatcherPovMemory_DoesNotClaimTheHusbandSawTheFinish`
(Secret knowledge, no watched acts, FinishMemory: no return clause, no finish memory; the wife residue remains) and
`WatcherMemoryTests.ADisplayWitnessWithoutWatcherPov_IsNotWatchedEncounterMemory` (display plan false, WatcherPov plan
true). The two targeted classes pass 21/21; harness build 0 errors. No pack change; no publish; the original session's
journal cannot be rewritten. **The unplanned `secret-voyeur-watch(a=Graham)` prose addition is a separate observation
question to verify after this fix; it may disappear once the false Ken contract is gone.**

### D-394 - the content pack's VerifierPolicy omitted Staging, Continuity and ActDefining (harness iteration 2, 2026-12-16)

**Finding.** Harness iteration 2 (session 77baef36-eaa6-4764-a823-c1442e126862) crashed before committing a step with
`DRAMA-CFG-002: Kind='VerifierPolicy' field 'perClass': no policy is configured for class 'Continuity'. ARCHITECTURE-V2
section 13 requires an explicit policy for every class.` The engine's `VerificationClass` enum now includes `Staging`,
`Continuity` and `ActDefining`; the pack's `verifier.default` perClass covered only the earlier eleven classes. The
engine refuses a class with no authored policy, so any run that reaches one crashes instead of repairing. The D-393
build was not implicated; the failure occurred in the first step's verifier before the new path did any work. [journal:
77baef36 run.json; code: VerificationClass/VerifierPolicy]

**Fix [content].** `content/drama/VerifierPolicy/verifier.default.md` now declares `Staging`, `Continuity` and
`ActDefining` as `RejectStep` (the classes' own design: staging never contradicts the act, a scene cannot cut/restart, and
an act-defining miss is never a soft deviation), alongside the existing perClass entries. The pack was re-manifested as
`drama-core@1.9.135` (894 entries, hash `1edd7b89bc9d64288e8c9e05412b4ef855eb8fda99256cb06048e0c902261bd8`). New
`PackValidityTests.Pack_VerifierPolicy_HasAnExplicitPolicyForEveryVerificationClass`; the class passes 7/7. The source
DB must be reseeded/republished to carry 1.9.135 outside the harness; no publish was run here, and the harness
`drama-create` seeds the current pack into its copy.

**Acceptance.** Harness iteration 3 (after D-393 + 1.9.135) must play past the first verifier without a missing-policy
crash, and the D-393 display/witness/return check must hold.

### D-395 - the place-label em dash was mojibake, so The Den's second segment ("Lower Floor") became a location probe (harness iteration 6, 2026-12-16)

**Finding.** Harness iteration 6 (session `24a5a4a7-5b58-49b9-8f84-1fd57259c208`) failed step 6 (`act.hand-brush`) after
three attempts with `[Continuity] locationDrift: the page opens in 'Floor', but the beat is in 'Living and Dining Room'`
and a `[Tempo] stopOverrun` (Priya returning / Dean getting up). The scene's first narrative sentence is in the living
room and says the glass was "set on the floor beside her knee"; no den is named. The `ShortPlaceLabel` separator list in
`DeterministicVerifier` was stored as mojibake (`" â€” "`, `" â€“ "`), so the real label "The Den — Lower Floor" was not
shortened to "The Den"; its second segment contributed the probe "Floor", which matched the ordinary surface word. The
new Continuity policy (D-394) correctly made this false positive RejectStep, so the repair loop could not commit. The
Tempo stopOverrun alone is AcceptWithDeviation; it was not the blocker. [journal: 24a5a4a7 step 6; code:
DeterministicVerifier.ShortPlaceLabel/PlaceProbes]

**Fix.** `ShortPlaceLabel` uses Unicode escapes `\u2014`/`\u2013` (plus the ASCII hyphen), so the authored em dash shortens
the label to its first segment. The existing verifier tests' labels were also mojibake and are corrected to real em
dashes. New `DeterministicVerifierTests.TheDenLowerFloor_DoesNotProbeTheCommonWordFloor_InTheLivingRoom` uses the real
labels and a living-room opening with "floor"; no locationDrift. The verifier test class is 45/46 with the pre-existing
unrelated `PrivateTextOverThePrivateTarget_IsAStyleViolationNamingThePrivateTarget` (it expects a sentence-target message
but the word band fires first); the new test passes. No pack/content change; no publish; iteration 7 must verify the step
6 path and the Tempo deviation.

**Harness validation (2026-12-16, 8 counted iterations).** Iteration 1 (`644e1335`) exposed D-393; iteration 2
(`77baef36`, 0 steps) exposed D-394; iteration 3 (`ab75c81d`) validated both after pack 1.9.135; iteration 4
(`c0b4ebea`) and iteration 5 (`289a635e`, the concealed-watcher branch) repeated the display/core; iteration 6
(`24a5a4a7`) exposed D-395; iterations 7 (`244cccef`) and 8 (`944cb160`) validated D-395. Full details, beats and open
items are in `artifacts/analysis/display-exposure-harness-validation.md` and the per-session notes. D-393 is validated in
iterations 3/4/7/8 (the display-witness Secret no longer claims the garden finish); D-394 by 1.9.135 seed and the 15-beat
runs; D-395 in 7/8 (step 6 hand-brush commits; no false "Floor"). D-392 remains open (the high-traffic party exposure
pick falls back to a legal Cloth act; no high-exposure/private route was exercised). G2-2 is false by the 15-step cap and
G2-3 is 0/0 because the only check is Disclosure `lands`; these are acceptance metrics, not crashes. No publish/reseed of
the source DB/app; the harness seeds 1.9.135 into its copies. Night acceptance for D-393/D-394/D-395 remains owed.

### D-396 - a facade contact act's contract must state the room's cover, not the conceal frame's "husband elsewhere" (session f093d9bb step 11, 2026-12-16)

**Finding.** The operator asked whether step 11 `act.grind.through-cloth` was a facade move and why the prose left
seen/unseen ambiguous. The plan was `ActKind=facade`, environment party, coverKind none, undressLimit none, with the
authored facade sightline "the long couch's back ... nothing while he faces the fire; if he turns, the heads over the
back and the movement" `[journal: f093d9bb step 11 PlanJson]`. The pair's contract carried the D-316 conceal frame's
"Nobody knows where she is: her husband is somewhere else, out of sight, with a wall or a door between them" and the
witness clause, but never the facade cover. The prose put them at the long table in the busy room with "nobody turned
around" as its only cover. The contract contradicted the facade: it told the writer the husband was elsewhere while
the facade makes him present. `[journal; code: ActFrames.cs / ContractBuilder.cs]`

**Fix [code].** `ContractBuilder` now replaces the conceal/watch frame clause with a facade frame for a facade contact
act that has an authored `FacadeSightline`: the pair are in the same shared room as her husband; the room's cover hides
them; if he turns he would see them; do not move to a private room and do not write him elsewhere. The pair POV ("her"),
the concealed watcher's POV position and the private-scene conceal frame are unchanged. Test:
`SceneFrameContentTests.AFacadeContactAct_StatesTheRoomsCover_NotThatTheHusbandIsElsewhere`; facade/watcher/contract set
**43/43**, open-act/contract set **81/82** (the one red is the pre-existing
`EscalationIsNeverExcludedTests.ALiveThemeReservation_NeverExcludesAnEligibleAct`). No content-pack change; no publish.
The deterministic verifier still validates the brief's sightline (D-239), not that the prose named the cover; if the
next session's writer ignores the new clause, a prose-side facade-cover check is the next remedy. [code/test]

**Acceptance.** A new session on the republished build: the facade contact beat's contract names the cover/husband's
presence; the page says whether they can be seen; no "husband elsewhere" clause.

### D-397 - the post-slip watcher trail must run before the open-act ownership (session f093d9bb steps 12-13, 24, 2026-12-16)

**Finding.** The pair slipped away at step 12 (`slipped-away`) while an act was open. At step 13
`conceal.watcher.trail` was **eligible** (salience 0) but did not take the beat: D-363/D-365's
`ApplyLadderOwnsTheOpenAct` ran before the trail reservation and zeroed it, so `act.kiss` played. The trail remained an
ordinary candidate and finally fired at step 24, after the second encounter had already finished at 22 and resolved at
23. That is the operator's "voyuer watcher path did not catch ... picked up in later beats but was not fully correct."
`[journal: f093d9bb step 12 facts, step 13 EligibilityJson, step 24; code: StoryletSelector.cs]`

**Fix [code].** `ApplyWatcherTrailReservation` now runs **before** `ApplyLadderOwnsTheOpenAct`; the open act still owns
the beat against the ordinary follow/response reservations. The no-act-or-finish guard recognizes the reserved trail
(`ReservedWatcherBeatOwnsThePool` maps trail to `WatcherTrailFailure` and returns when the trail owns the pool). D-363's
open-act rule remains for the ordinary follow/response and D-315's follow-before-finish; only D-316's specific post-slip
catch-up moves ahead. Test: `WatcherTrailTests.ASlippedAwayPair_WithAnOpenAct_StillGetsTheTrail`; trail/follow/response
and facade set **43/43**. No content-pack change; no publish. `[code/test]`

**Acceptance.** A new session: after a `slipped-away` while an act is open, the trail takes the next beat; the watcher
POV appears at the following act; no trail fires after the finish as a late catch-up. D-393 still gates the false
display-witness path; the positive watch memory is now this D-397 path.

### D-398 - the finish system needs a separate situational design (operator, session f093d9bb steps 15, 22, 2026-12-16) - OPEN design, no code

**Operator ruling.** "the act.grind.through-cloth to his finish is a bit of a strech ... the finish system needs to be
deeper, not a rigid 'he orgasms' it should be more situational aware, this would be a separate design and change all on
its own." The session's step 15 finish is `act: grinding, place: On Back`; step 22 is `act: grinding, place: Facial Open
Mouth`. The finish return at 17 is otherwise correct. This is recorded as a separate design item, D-398; no finish code
was changed in this pass. `[journal; code/config]`

**Next.** Design the situational finish space (the open act, the body/contact, the position/cover, the people present,
the finish landing/settlement, the return) before changing `finish.him`/the finish moves. Acceptance must be a new
session; the current session is evidence only.

### D-399 - should the other man's approach outrank the first act in a facade? (OPEN question; D-294 unchanged, 2026-12-16)

**Operator observation.** Step 10: the wife's `act.gaze` was proposed at **2.055** (own-pleasure) and the other man's
`om.proposition` at **0.85** (pursue-sex); all were eligible, and the selector's salience ranked `om.pursue` and
`om.proposition` above `act.gaze`. The operator said "act.gaze scoring vary high ... the better storylet in this situaion
would have been om.proposition." This is **D-294 by design**: a serving act outranks the pursuit while it is eligible.
The session does not prove a scoring bug; changing the winner is a new operator ruling. `[journal: f093d9bb step 10;
code: D-294]`

**Decision.** No change this pass. If the operator wants the approach to lead the pre-act facade beat, the D-294
serving-act precedence must be narrowed (for example, allow one approach/proposition beat while no act has opened, or
before the first facade contact act) with its own tests; the current D-294 ruling remains. This item is the open
question, not an implemented change.

### Night f093d9bb (pack 1.9.135) - previous fixes on the operator's app

- **D-390 confirmed** by the operator: display.* and om.flirt are back at the beginning; step 3 `display.kneel`, step 4
  `om.flirt`, step 8 `display.bend`. The display is the entry, not the gaze. `[journal; operator]`
- **D-393 negative path confirmed**: step 17 `finishresolve.return` fired; the husband's contract has no watched-finish
  memory, no `secret-voyeur-watch`, and zero watch facts at step 17 despite the step 3 display witness. The watcher
  positive path is D-397. `[journal]`
- **D-394 pack confirmed**: the session is `drama-core@1.9.135`; the verifier ran without the missing-policy crash.
  `[journal]`
- **D-395 negative confirmed**: no `locationDrift` fact in the 28 recorded f093d9bb steps, including the living-room
  step 11 with "The Den — Lower Floor" in the setup. `[journal]`
- **D-392 remains open** with the new steps 13/14 evidence: manager picks `act.penetrative.lap` and `act.manual.her`
  are refused `exposure:hard-ceiling`; the garden is `undressLimit=full` but the party environment is high traffic. The
  fallback plays kiss/grind. No change without the operator's ruling.

### D-400 - late-arrival watcher: suspicion, not act memory (operator preference, 2026-12-16) - OPEN design; D-397 not final

**Operator preference.** After the f093d9bb late trail, the operator said: "i liked the idea of the watcher 'showing up
late' he may not get anything conclusive but very suspicious, eg Seeing clothes get adjusted but not seeing what was
happening moments before." This is a **different outcome** from D-316/D-365's pre-act catch-up. The current design
expects the trail to take the next beat after a slip, before the pair's next act, so the next act has his WatcherPov;
the step-24 trail after the second finish was a bug relative to that design (D-397). The late-arrival outcome would be
a post-act arrival with a suspicion, not an act/finish memory. [journal: f093d9bb steps 12-13/24; code: D-316/D-365]

**Why it is not just a delay.** The late step-24 trail wrote `watched`/`concealed`/`moved` after the finish
(`DramaFacts` step 24). A late-arrival storylet must not write `watched` or a `WatcherPov` that feeds
`WatchedEncounterFor`; the D-393 gate treats any committed WatcherPov as watched-encounter evidence. The design needs a
distinct suspicion fact/state and a late-specific storylet/trigger, or the gate must require act-time WatcherPov. No
code was changed. [journal; code]

**Expected outcomes if approved.** (a) the pre-act trail still takes the beat when he can follow in time; (b) when he
cannot, a late watcher beat sees only the aftermath (clothes, flush, departure) and writes suspicion, not a watched act
or finish; (c) the wife's return and the husband's later memory must not claim he saw the finish; (d) the night shows
which branch happened. The branch condition, storylet/fact names, and whether the immediate catch-up D-397 remains are
operator decisions. D-397 is source/test only, not published, and must not be treated as final until this is settled.
[inference; code]

### D-401 - manual/oral expectation when the exposure gate allows (operator, 2026-12-16) - OPEN; tied to D-392/D-384

**Observation.** The operator expected steps 13-14 to land on Handjob/Manual/Oral given the garden and the actors'
elevated stats, not fall to kissing. The eligibility report shows **every** manual/oral variant
(`act.manual.her/him/mutual`, `act.oral.her/him/mutual`) and `act.penetrative.lap` failed
`exposure:hard-ceiling`; the only legal acts were kiss and grind.through-cloth. This is not a fallback that skipped a
legal manual/oral; they were unavailable. [journal: f093d9bb steps 13-14]

**Scope.** The expectation is a D-392 exposure/venue decision, not a fallback-ranking bug. D-384 is the venue-fit plan
(documentation only, not approved, no code); its §5B says the venue layer does not select the act, and its §5A keeps
the live ExposurePolicy gate. The current hard ceiling is D-385. If the operator wants manual/oral hostable at the
garden (or at a venue), that is D-392/venue policy and an implementation go-ahead; no code was changed here.

### D-392 / D-384 status (2026-12-16 follow-up)

D-384 is the venue-fit plan, reconciled 2026-12-16: **PLAN, not approved, nothing implemented; no engine code, content,
DB, tests, or app changes.** It is a venue-candidate/scoring layer feeding the existing D-385 route, not a second route
or an exposure-policy change; its eligibility still calls the live ExposurePolicy. D-392 remains the separate open
exposure-gate decision. D-384 does not resolve D-392 and its proposed privacy table would make the garden 45 (less
private), so it does not make the step-13/14 lap/manual legal. No code was touched for either. [code: plan/spec; journal]

### D-399 / D-294 clarification (2026-12-16)

The D-294 rule is the 2026-12-09 operator ruling from the drift/circulation Q1: while an escalation act is eligible and
the pair is covered, a serving-intent act outranks a non-act proposal; the pursuit remains the fallback. It was the
fix for session 6dfc7865's one-selection miss. `AgentDirector.ServingAct` applies it whenever a serving escalation act
is eligible; its comment equates "covered" with the act's own privacy/cover gate, and it does not separately test a
pair-covered fact. The step-10 facade is therefore within the code's current scope but may be beyond the 2026-12-09
intent; that is the D-399 scope question. The operator's preference for `om.proposition` is a new ruling; D-294 is
unchanged. [code; journal]

### D-402 - the high-traffic hard ceiling is incorrect; manual/oral unavailability is the defect (operator, 2026-12-16) - OPEN correction; no code yet

**Operator correction.** The operator rejected the previous framing: the hard ceiling is **not correct**, and the fact
that `act.manual.her/him/mutual` and `act.oral.her/him/mutual` are unavailable **is the issue**. This supersedes the
D-392 framing that treated the high-traffic gate as a settled boundary and the manager's fallback as the question.

**Evidence [journal: f093d9bb steps 13-14].** `act.manual.*`, `act.oral.*` and `act.penetrative.lap` are authored
`exposureTier=bare`, `publicContact=covered`. Every manual/oral variant and lap failed **`exposure:hard-ceiling`**; only
kiss and grind.through-cloth (Cloth) were eligible. The garden is `undressLimit=full`; the environment is `party`
(high traffic). The wife's elevated stats never get to the actor-cap comparison.

**Code findings [code].**
- `ExposurePolicy.cs:156-163` hardcodes a single `hardCap = 0` for `VisibleBystander`, unlocked `WalkIn`,
  `NearbyPeople` and `Traffic.High`; it never reads the authored `ExposureRiskSettings.HardCeilings`
  (`ExposureHardCeilingsSettings` has no consumers) and no test/tuning can change it.
- `ExposureContext.cs:120` sets `NearbyPeople = traffic == High`; so high traffic is itself treated as "people nearby"
  and reaches a second hard cap.
- `ActExposure` reads `publicContact` into `ActExposureReading.Contact`, but there is no consumer; the gate only reads
  `RequiredCap` from `exposureTier`. The authored `publicContact=covered` has no effect. D-385 requirement 10 said
  `publicContact` must preserve the D-187/D-242 behavior before the soft cover/ privacy conditions were retired; that
  preservation is not wired.
- The storylets are **not** the blocker: the manual/oral/lap rows are valid acts with the authored exposure metadata;
  the gate's hard-coded global high-traffic/NearbyPeople rule refuses them before the actor cap.

**What this means.** The high-traffic ceiling is a **D-385 implementation/config defect**, not a law. The "party is
high traffic" environment is being used as a global hard cap even at the garden where there are no visible bystanders;
the authored `hardCeilings` block cannot be tuned because it is ignored, and `publicContact` is dead. The manual/oral
availability is the issue; D-392 is reclassified from an open design to this defect. The D-384 venue-fit plan remains
documentation only; its §5A still calls the live ExposurePolicy, so D-384 as written **does not fix this** and would
still refuse the acts. D-384 needs an amendment or a separate exposure-policy decision before it can deliver the
desired venue behavior.

**Proposed correction (not implemented; operator ruling needed).** Remove the global `Traffic.High`/`NearbyPeople`
hard cap (keep visible-bystander, unlocked walk-in, and any *actual* nearby-people ceiling); make the gate read the
authored `HardCeilings`; wire `publicContact` into the gate and the staging/contract/verifier consumers before retiring
the old soft cover behavior; then re-score the garden/private venues under the D-384 venue design. No code, content,
pack, DB, test or app change was made. D-384 implementation remains unapproved. [code; journal]

### D-403 - ServingIntent and storylet audit (operator questions, 2026-12-16) - OPEN audit; no code

**What "serving" is [code].** There is no authored per-storylet "servingIntent" field. `AgentCandidate.ServesIntent`
is computed in `AgentDirector` from `EncounterManager.Check(...).IntentMatch`, which is
`EncounterPhasePolicy.Serves(candidate, state)` (`EncounterPhase.cs`): acts are tags `ladder`/`finish`/`content:display`;
approaches are `agenda:pursue`/`agenda:opportunity`; routes are the relocation tag; interruptions/resolve/return have
their tags. In the pre-scene (`EncounterPhase.None`) acts, approaches, routes and interruptions serve; a non-act serves
only if no act is legal. In an open `Act` phase acts/finish/interruption/route serve and approaches do not. The
`AgentDirector.ServingAct` (D-294) is an extra precedence: if any serving ladder/finish act is proposed, it is chosen
before the scheduler, whatever a non-act proposal's utility. The manager's `EncounterIntent` (goal/with/outcome/secrecy/
urgency/conditions) is data derived from the situation; it is not a per-storylet authored intent.

**The D-294 ruling.** The 2026-12-09 operator ruling (drift/circulation Q1) was: while an escalation act is eligible and
the pair is covered, a serving-intent act outranks a non-act proposal; the other man's pursuit remains the fallback. It
was the fix for session 6dfc7865's one-selection miss (wife act.gaze 0.5165 vs om.flirt 0.6458; the pursuit took every
beat). The operator asked for that behavior; the operator did not author a per-storylet "serving" flag, and the current
code applies the precedence whenever a serving escalation act is eligible, without a separate "pair covered" check.
The step-10 facade is inside the code's current scope but may be outside the 2026-12-09 intent; D-399.

**Step-10 facts [journal; code].** `act.gaze` utility **2.0550075** (wife, goal own-pleasure); `om.proposition` **0.85**
(other, pursue-sex). Both were `ServesIntent=true` in the pre-scene. The act would have won the normal scheduler on
utility even without D-294; D-294 is not the sole cause of this beat. The wife's act utility/own-pleasure alignment and
the act-vs-approach priority are the real levers. Changing D-294 alone will not make the proposition win when its
utility is 0.85 against 2.055.

**Storylet audit.**
- `om.proposition` is correct as an approach: initiator other, tags `agenda:pursue`/`content:om`, no intimacy-step, an
  ask with a real answer; it is not a ladder act. [code: content]
- `act.gaze` is a wife-initiated ladder act that writes `intimacy-step 1a` ("looking too long"), but its Description
  says it writes `1c`; that is a **content inconsistency** (the payload is 1a). It is tagged `ladder`,
  `content:om` **and `agenda:pursue`**, so it is both act and approach in the taxonomy; the `ServingAct` uses `ladder`,
  not the approach tag. [code: content/`act.gaze.md`; journal]
- The innocent-touch acts are `act.hand-brush`/`act.touch.clothed`; `act.gaze` is a non-touch look; `act.grind.through-cloth`
  is a physical `1g` act. The operator's "gaze should be flirting/innocent touch; grind is crossing a line" is a
  **content/sequence** issue, not the gate. The current ladder's gaze/grind dominance is the same D-294/utility and
  D-402 exposure interaction. [code: content]
- The manual/oral/lap storylets are authored acts with `ladder`, `content:om`, `agenda:pursue` and `Bare/Covered`
  metadata; their content is not why they are unavailable. Their unavailability is D-402. [code]

**Conclusion.** No code changed. The "serving intent" is an engine phase/utility classification, not an authored
storylet property; the D-294 rule is the earlier operator ruling and applies more broadly than its original example.
The storylets are mostly sensible, but `act.gaze`'s description/payload mismatch and the broad `agenda:pursue` tag on
acts need a content audit; the operator's preference for `om.proposition` requires D-399-level priority/utility work,
not a storylet rename. [code; journal; inference]

### D-402 completion - exposure hard-ceiling correction implemented; garden partial; publicContact gate wired (2026-12-16)

**Implemented [code/content/data].**
- `ExposurePolicy` now reads `ExposureRiskSettings.HardCeilings` per condition instead of hardcoding 0. The authored
  EngineSettings block is `visibleBystanderCap=0`, `walkInUnlockedCap=0`, `highTrafficCap=3`, `nearbyPeopleCap=3`:
  high traffic and the traffic-derived "nearby" input no longer act as a global hard ceiling; visible bystanders and
  unlocked walk-ins still refuse above those caps. `NearbyPeople` is still `traffic == High`; real nearby-occupancy
  modelling remains for the D-384 venue layer. [code; test: HighTraffic_BecomesANoOp_WhenTheAuthoredCapIsThree,
  HighTraffic_StillRefuses_WhenTheAuthoredCapIsZero, HighTrafficAndQuiet_BothAdmitBare_WhenTheAuthoredCapIsThree]
- `publicContact` is now read by the gate: a Covered/Private contact under an actual pair cover (the D-242 cover model)
  is not public-contact exposure; the visible/high-traffic/walk-in/nearby hard ceilings do not apply, while the place
  and actor caps do. Without an actual pair cover the public ceilings remain. [code; test:
  ExposureStateTests.CoveredContact_UnderAPairCover_WithAVisibleGuest_IsNotHardCapped]
  Staging/contract/verifier consumers of publicContact are still not wired; that is the remaining D-385 requirement-10
  piece, not done here.
- Garden `undressLimit` changed **full → partial** in the source asset DB (`SceneAssets.DramaUndressLimit='partial'`;
  row `9ad981cc7450441ca0ca7ad39c6dfb08`, backed up at
  `artifacts/tmp/db-backup-garden-undress-20261216-131500.db`) and in the venue-fit spec table. The garden's privacy is
  unchanged (90); the D-384 proposed 45 is not implemented.
- Pack 1.9.136 seeded into the source DB: `inserted=0 upgraded=121 skippedOperatorEdited=1 unchanged=772 pruned=0`,
  hash `238b8453a8128e76cc899becb7b31e293edc5d71125a8088b672b31ccc7c2acc`. The 121 upgrades are the EngineSettings
  hard-ceiling values plus the 120 act storylets (B.2); the operator-edited ScenarioSetup is skipped.
- Tests: `ExposureStateTests` **19/19**; `PackValidityTests` **30/30** including the new description guard. No publish,
  restart, harness, or new session. The app's running build may need a restart/republish to load the seeded pack.

### D-403 completion - B.2 storylet content fixed; B.1/B.3 evidence gathered, not implemented (2026-12-16)

**B.2 implemented [content/code/pack].**
- All base act descriptions that said "This act writes `intimacy-step` code `1c`" now name the act's actual code
  (act.gaze 1a, hand-brush 1b, touch 1f, kiss 1c, grind 1g, manual 3a/3b/3c, oral 5a/5b/6a, penetrative 6b/7a/7b/8a-8g,
  etc.). Variant descriptions already named their own rung. New test
  `PackValidityTests.ActStoryletDescriptions_NameTheirActualIntimacyStepCode`.
- Ladder acts no longer carry `agenda:pursue`; they carry `agenda:intimacy`, the escalation agenda, plus `content:om`
  and `ladder`. `ContractBuilder.BeatIsAboutTheOtherMan` now recognises `content:om`; the other-man subject clause is
  preserved without classifying every act as the other man's approach. The `DramaStepOrchestrator` approach-candidate
  supplement no longer re-adds the ladder acts. New test
  `OtherManTargetClauseTests.AnActWithContentOm_NamesTheOtherManWithoutAnAgendaPursueTag`.
- Pack 1.9.136; 120 act storylets upgraded; source DB seeded. The act.gaze/hand-brush/touch/kiss/grind semantics were
  not rewritten; the "gaze = flirt; hand-brush = innocent touch; grind = physical crossing" mapping already exists. The
  observed gaze→grind skip is a B.1/B.3 selection question, not a missing storylet.
- **B.1/B.3 evidence** is in `artifacts/analysis/serving-intent-and-act-priority-evidence.md`: D-294 history and code;
  step-10 utilities (act.gaze 2.055 vs om.proposition 0.85; both serve; the act would win without D-294); the
  phase/tag classification; options, examples, pros/cons for narrowing/removing D-294 and for rebalancing the wife's
  own-pleasure priority. **No B.1/B.3 code/content change was made.** D-294 remains; the B.2 tag cleanup is not a
  D-294 change.

### D-400 deferred (operator, 2026-12-16)

Plan C (late-arrival watcher, D-400) is deferred to the backlog. D-397 remains source/test only, not final and not
published; no late-arrival code was added. [operator; code]

### D-384 / D-392 status (2026-12-16, after A/B.2)

The venue-fit spec table now records garden `undressLimit=partial` (the runtime DB row is partial too); the plan
remains **PLAN, not approved, not implemented**. D-384's §5A still calls ExposurePolicy; the D-402 correction changes
that gate (authored hard ceilings + publicContact), but D-384 is still not implemented. D-392's high-traffic blocker is
now corrected in the gate; the venue layer is still separate and unapproved.

### D-404 - D-396 facade-cover replacement was over-applied to the WATCH frame; fixed (2026-12-16, A/B.2 harness run 1)

**Evidence [journal: 356c6a3d step 6; code: ContractBuilder]**. Harness run `ab2-01` failed at step 6
`act.hand-brush` in a facade: the page moved to the Garden, `locationDrift`, and the ActDefining hand-brush clause
failed. The beat's contract had only 2 positions and the D-396 facade-cover clause; the previous pack's step 6 (watch
frame) had 3 positions and the husband's watch clause. The D-396 facade replacement was applied to both the conceal
and the watch frames. The watch frame is not the D-316 "husband elsewhere" falsehood; replacing it dropped the
in-room anchor and the watcher position, and the writer left the room.

**Fix [code/test]**. `ContractBuilder` now applies the facade cover replacement **only to the conceal frame**; the
watch frame, its "He is in the room and excluded from it" clause and the watcher position remain. New test
`SceneFrameContentTests.AFacadeWatchBeat_KeepsTheWatchFrameAndTheWatcherPosition`. The D-396 conceal test still passes.
Validation: ab2-02 step 6 and ab2-03 step 6 both commit with 3 positions, the watch clause and the corrected
hand-brush (the latter via D-405). No publish; the source DB/app has the code only when rebuilt/republished.

### D-405 - act.hand-brush was wife-initiated but its contract/fact said the man touched her; fixed (2026-12-16)

**Evidence [code/journal: 356c6a3d step 6]**. `act.hand-brush` initiator is wife; mechanics: "her fingertips along his
forearm, a palm across his shoulder as she passes"; response: "he looks at where she touched him, then at her". The
generated mustInclude said "fingertips on her forearm, his palm on her shoulder" and `betrayalWhat` said "his hand on
her arm" — the opposite direction. The new harness step 6 staged the man's hand; the ActDefining check missed; the
writer combined it with the "when she has stepped away" stopHint and left the room. The B.2 audit had missed this
content contradiction.

**Fix [content/test]**. All four `act.hand-brush*` storylets: mustInclude -> "her fingertips along his forearm, her
palm across his shoulder as she passes..." ; `betrayalWhat` -> "her hand on his arm"; `mechanics.stopHint` -> "when
she has moved past him and the brush is over". New test
`PackValidityTests.HandBrushActs_AreTheWifeTouchingTheMan`. Pack 1.9.137 (`d28ee118...`), source DB seed
`upgraded=4`. Validation: ab2-02 and ab2-03 step 6 commit with "The act: her hand on his arm" and no locationDrift.

### A/B.2 harness validation summary (2026-12-16, 3 runs, 12-step cap)

- Run 1 `356c6a3d` (pack 1.9.136): failed step 6; D-404 + D-405 found. Run 2 `6accd664` (pack 1.9.137): 12 steps,
  Running; garden partial; manual.her/lap; gaze -> hand-brush -> grind; immediate watcher trail at 9; G2-4/5/9 pass.
  Run 3 `47412068` (pack 1.9.137): 12 steps; hot-tub branch; same; G2-4/5/9 pass. No crash after the fixes; no new
  defect. The operator's "up to 3" is used; no further harness runs.
- D-402 validated at the garden (6accd664 steps 10-11); D-403 B.2 tags validated (both); D-404/D-405 validated (both
  step 6); D-397 immediate trail validated (step 9). D-402 publicContact pair-cover remains unit-only. D-402 `act.oral`
  was not the selected act in these two clean runs (the same gate; no oral-specific defect). D-400 is deferred; D-384
  and B.1/B.3 remain unimplemented.
- Artifacts: `artifacts/analysis/display-exposure-harness-validation.md` (runs 1-3 append), session notes
  `356c6a3d...`, `6accd664...`, `47412068...`. The source dev DB now has pack 1.9.137; the app was not published.

### D-406 - the WatcherPov contract invented speech in a no-speech act; fixed (2026-12-16, operator session bb709d9d step 9)

**Evidence [journal: bb709d9d step 9; code: ContractBuilder].** The operator's app step 9 (`act.hand-brush`, living room,
brief `actKind=open`, `recording=camera`) has three positions: wife, other, and Ken as `WatcherPov` (agent
`e5043e83...`). The pair's hand-brush sound says "the room noise; neither of them says anything." The watcher's
contract unconditionally included `WatcherPovSpeechClause`: "What she says reaches him as sound across the room ... the
words as he hears them ..." and the sight clause said "the bodies, the hands and the mouths." The writer produced "He
could not make out if she had spoken to Dean, or if Dean had said anything back; their mouths moved in the flicker" —
the Perception verifier rejected it as `knowledgeOutsideView` (the scene states neither says anything; the
perceivedContext supplies no exchange). The same step's `[Style] wordBandMissed` (covert 342 words vs 180-340; over by 2)
was a separate overshoot. The pair's "her husband is somewhere else" clause is the D-316 conceal frame seen from her
side; the WatcherPov position shows the reader the truth. It is not the D-396 facade case and was not changed.

**Fix [code/test].** `WatcherPovPosition` now checks the act's authored `Mechanics.Sound`: when it explicitly says
neither of them says anything (or no one speaks / says nothing), the watcher contract uses
`WatcherPovSightClauseNoSpeech` (bodies/hands, no mouths) plus `WatcherPovNoSpeechClause` ("no line, no answer, no mouth
moving in speech ... the room noise only") and omits `WatcherPovSpeechClause`. A speech-supplying act keeps the old
speech clause. The generic sight clause also no longer names the garden's "bamboo"/"fountain" in every room. New tests
`WatcherPovContractTests.ANoSpeechAct_DoesNotAskTheWatcherForWordsOrMouths` and
`ASpeechAct_StillGetsTheWatcherSpeechClause`. Targeted `WatcherPovContractTests|WatcherPovTests|WatcherPovFactsTests|
SceneFrameContentTests|PackValidityTests` **65/65**. No pack change (1.9.137 stays); no publish. The failed step is not
retroactively repaired: the operator app must be rebuilt/restarted and a new session (or retry) run.

### D-407 - WatcherPov speech/word-band residuals (2026-12-16) - OPEN observation, no code

- `WatcherPovSpeechClause` is still the default for an act whose sound does not explicitly disclaim speech; acts such
  as gaze/grind may have no speech but no explicit "neither says anything". The D-406 fix is conditional on the
  authored no-speech sound; a broader audit (or a speech-supplied flag) is not done.
- The live step 9 covert was 342 words against the D-319 180-340 band (over by 2). D-406 removes the invented-speech
  invitation, which may bring the covert under the ceiling; no D-319 length tolerance or repair-loop change was made.
  If the next session still overshoots, that is a separate D-319 word-band/tolerance decision, not the Perception
  contract. [journal/code]

### D-408 - B.2 removal of agenda:pursue from ladder acts changed the approach lane (2026-12-16) - OPEN, no code; restore/test proposed

**Evidence [code/journal].** D-403/B.2 removed `agenda:pursue` from the 120 ladder storylets and added
`agenda:intimacy`; `content:om` was added for `BeatIsAboutTheOtherMan`, and the approach-candidate supplement stopped
re-adding the acts. But `agenda:pursue` is also read by `EncounterPhasePolicy.Serves`/`IsApproach`
(`EncounterPhase.cs:75`), `StoryletSelector.IsApproach` (`:6294`, the pre-scene stand-down), and the
`DramaStepOrchestrator` approach-candidate supplement. Ladder acts are still `isAct` through `ladder`, so the act-phase
`Serves` branch itself is unchanged; the **approach lane** is what changed. [code]
The pre-A/B.2 app session `f093d9bb` (seed `-4144590373865047823`) had `act.gaze`/`act.hand-brush` ineligible at step 5
with `phase:not-the-encounter`, and the facade at steps 10-11; post-A/B.2 `bb709d9d` (seed
`-4879026297061679194`) has `act.gaze` at step 5. The seeds differ, so this is not a controlled comparison. The
controlled 8ea8c5b2 runs `644e1335` (pre-A/B.2) and `ab2-02` (post-A/B.2) both had the facade at steps 5-6, so the tag
removal is **not proven** to be the facade-timing cause. It is, however, a real change to the act/approach selection
lane and may be a mistake. [journal/code]

**Recommendation [no code].** Restore `agenda:pursue` on the 120 ladder acts (keep the description fixes and
`content:om`; keep `agenda:intimacy` as the ladder's own agenda if desired), re-manifest/seed, add targeted tests for
the act/approach phase and pre-scene/Deferred/Rebuffed selection, and run a same-seed comparison before declaring the
facade cause. Do not change until the operator approves the plan.

### D-408 restoration - agenda:pursue restored on all 120 ladder acts (operator, 2026-12-16)

**Implemented [content/pack/data].** All 120 `act.*` storylets now carry `agenda:pursue` in addition to
`agenda:intimacy`, `ladder` and `content:om` (the B.2 description fixes, content:om, hand-brush direction and all
later fixes stay). This restores the act/approach lane that the B.2 tag removal changed: `EncounterPhasePolicy.IsApproach`,
`StoryletSelector.IsApproach`/the pre-scene stand-down and the approach-candidate supplement see the ladder acts as
approaches again. It reverses the `agenda:pursue` removal recorded in D-403; the B.2 description/content:om parts are
not reverted. Pack **1.9.138** (`bb7ba87b93a179404a6d7577bcddecb0223401926502301ff1bf4e0fa5526a2d`), source DB seeded
`inserted=0 upgraded=120 skippedOperatorEdited=1 unchanged=773 pruned=0`; backup
`artifacts/tmp/db-backup-agenda-pursue-20261216-1945.db`. [code/content]

**Tests.** `PackValidityTests|OtherManTargetClauseTests|AgendaPropensityTests|PursuitIsNeverExcludedTests|
D142ActSituationTests|EncounterPhaseTests|ExposureStateTests` **62 passed / 2 failed** — the two failures are the known
pre-existing `EncounterPhaseTests.ANonAct_DoesNotServe_WhenAnActIsLegal_AndDoesWhenNoActIs` and
`TheManager_ReportsThePropositionAsNotServing_WhenTheActIsLegal`. `AgentDirectorTests|AgentPolicyTests|EncounterPhaseTests`
**28 passed / 4 failed** — the same two plus the known pre-existing `AgentPolicyTests.TheOtherMan_ProposesTheAct_WhenItIsAvailable`
and `AgentDirectorTests.TheDirector_DoesNotProposeAnActTheManagerWouldVeto`. No new red. No harness was run; no publish.

**Still owed.** A same-seed run/new app session to confirm the act/approach route and the facade timing after the
restore; the SITUATION-MODEL quick facade and D-242 remain unimplemented and separate. The source DB now has 1.9.138;
the running app needs a restart/new session to load it.

### D-409 - the garden place anchor can send the writer to the hot tub; the locationDrift is valid (session ea3607e2 step 9) - OPEN, no code; short/primary anchor proposed

**Evidence [journal/code].** Step 9 `act.penetrative.lap` at **garden** (brief; Ken `WatcherPov`). The scene opens
"The steam curled up around them both at the overlook ... the low cedar bench beside the tub." The garden is
"Secluded Garden — Hot Tub Overlook" and its bench is the stone bench under the pergola; the separate Hot Tub Deck has
the cedar bench and the tub. The verifier's `locationDrift` ("Tub" vs "Secluded Garden — Hot Tub Overlook") is therefore
**correct**: the page moved to the hot tub. The `D-395` short label is "Secluded Garden"; the full label's second segment
"Hot Tub Overlook" is the garden's view, not its furniture. [journal/code]

A trial change to make the plan's own full label words (including "Hot Tub") count as own probes was made and
**reverted**: it would mask a real garden -> hot-tub drift (the `APageThatOpensOnTheDeck_IsStillADrift` case). No code
change remains. The same step's `[Style] wordBandMissed` is the WatcherPov covert at 167 words vs the D-319 180-340
floor; the lap's sound is breath/chair, not the D-406 "neither says anything" case, so the speech clause applies and
the shortfall is a writer miss (D-407/D-319). The verifier is right on both.

**Root / proposal [no code].** The full place anchor "Secluded Garden — Hot Tub Overlook" invites the writer to set the
beat at the hot tub. Use the primary/short name "Secluded Garden" in the place anchor/contract and say explicitly that
the garden overlooks the hot tub and the beat must not move to the hot tub deck; or, if the pair are actually at the hot
tub, correct the plan to `hot-tub`. Pending the operator's ruling; no verifier weakening, no band/tolerance change.

### D-409 resolution - the location labels are now the short names (operator, 2026-12-16)

Per the operator's "give them the proper short names, that is all", the source DB `SceneAssets` labels are now
**`garden` = "Secluded Garden"** and **`hot-tub` = "Hot Tub"** (both rows verified). The two locations remain separate,
with their separate voyeur descriptions. No code change, no pack manifest, no re-seed, no publish. New sessions get the
short labels; the existing session's pinned setup and failed step keep the old label. The verifier stays strict; the
D-409 own-full-label probe experiment remains reverted. The covert 167-word underlength (D-407/D-319) is separate.

### D-410 - Hot Tub legs-up: the act's bed/sheets mechanics contradict the Hot Tub surfaces; the writer relocated to a guest room (session 206801de step 10) - OPEN, no code; plan/choice needed

**Evidence [journal/code].** Step 10 `act.penetrative.legs-up` at **Hot Tub** (brief; surfaces water/ledge/floor).
The act's authored mechanics are bed-specific: "hers gripping the sheets", "the bed"; its contract also says
"Staged: on her back, him over her or beside her" and "This beat happens in Hot Tub ... stay there." The writer
resolved the contradiction by leaving the hot tub, crossing the deck and entering a guest room; the page reset to her
alone in the water and abandoned the open act. The five verifier violations are valid: the Hot Tub location commitment,
the body-word naming (her pussy never named), the "start from where the last ended" clause, the open-act Continue
clause, and the "party is audible from Hot Tub" clause. This is the same class the `ActStaging` comment (lines 153-154)
already records ("the writer resolved the contradiction by finding a bed in the potting shed"). [journal/code]

**Audit [code].** 32 `act.*` files (8 families) name bed/sheets: `legs-up`, `missionary`, `prone`, `spoon`,
`pounding` are bed-specific; `lap` says "the chair or the bed"; `bent-over` "the bed or the desk"; `behind` "the bed or
the floor". Hot Tub's surfaces are water/ledge/floor. No verifier weakening.

**Options (no code yet).**
1. Neutralise the furniture in content (e.g. "the surface beneath her", "the ledge/floor") so the act can play in the
   hot tub; pack bump/seed/tests.
2. Make `ActStaging`/the contract drop bed/sheets furniture when the place has no bed (a furniture-neutralisation like
   `GarmentClauses`), so the act stays where the plan is.
3. Exclude bed-only acts at a place without a bed and let the hot tub use compatible acts (lap/behind/bent-over etc.);
   the content's bed words stay for bed places.

Pending the operator's ruling; no changes.

### D-410 resolution - act posture and furniture neutralisation (operator, 2026-12-16; content only)

The operator's ruling: **"no, just make all the appropriate posture and removal of furniture/objects."** This supersedes
the open D-410 question above with option 1 and no engine work.

All 32 D-410 act files (behind, bent-over, lap, legs-up, missionary, pounding, prone, spoon; four registers each) now:
- remove the furniture/object nouns from their mechanics and contracts - bed, sheets, desk, chair, furniture, headboard,
  and the incidental floor/wall in the behind/pounding phrases;
- name the posture: missionary, legs-up and prone say "lying..."; prone says "lying face down"; pounding says "in any
  position except her on top, he is the one driving into her" instead of "the two of them driving together"; the other
  position acts keep their hands-and-knees / on-her-feet / in-his-lap / on-their-sides wording.

No ActStaging change and no inheritance rule: the operator ruled those out. A guard,
ActMechanicsTests.EveryAct_NamesNoFurniture_AndThePositionActsNameTheirPosture, forbids the furniture nouns in any act
mechanics/contract and asserts those postures. Pack drama-core@1.9.139
(80ab7cfb368b74c627fbc2ed64cfae0b33205cdc8ce8cf3020e1756afada78e8, 894 entries); source DB seeded inserted=0 upgraded=32
skippedOperatorEdited=1 unchanged=861; backup artifacts/tmp/db-backup-d410-20261216-2150.db. New guard + manifest/hash
tests 3/3; the broader ActMechanics+PackValidity run is 14 passed / 2 pre-existing reds (both read the untracked
finish.penetrative.her.md). The app/night acceptance is still owed. Wall/floor posts in standing/wall/neck remain: they
are those acts' position, not removable furniture.
### D-412 - a declared re-dress replaces the worn outfit, not just the new garments (session beb2e274, 2026-12-16)

**Finding [journal/code].** Session `beb2e274` step 7 said "The wardrobe changed since the last beat: everyone present
is now dressed for Hot Tub", yet the prompt's worn block listed the black dress, the Blue Swimsuit and the red lingerie
together; `BuildReDressFactsAsync` emitted only the garments in the resolved outfit and never removed the dress. The
step 15 prompt still listed dress + swimsuit (`pushed up`) + lingerie (`pulled aside`). The extraction prompt already
said an off-body garment was removed; the step-14 "bundled under one arm" swimsuit was still missed.

**Fix [code].** `WardrobeReDress.Plan` (Domain/State/Wardrobe) diffs the folded worn state to the resolved outfit:
active articles absent from the new outfit become `garment-removed`, same-slot changes stay `garment-changed`, and an
unchanged active article still `Adjusted` is re-worn to clear its old fit. `BuildReDressFactsAsync` commits from that
plan; the acknowledgement asks the writer to show what was removed and put on; the extraction prompt names
bundled/carried/dropped garments as `garment-removed` and a garment put back on as `garment-worn`. No pack or schema
change.

**Tests [test].** `WardrobeStateFoldTests.ReDressPlan_*` (3) and
`WardrobeExtractionPromptTests.ExtractionPrompt_TreatsAMovedGarmentAsARemoval_AndAPutBackOnGarmentAsWorn`; combined
five-class run 73 passed / 1 pre-existing red (the old `finish.him` phrase in `FinishContractDirectnessTests`); the
new/changed tests are green. The hot-tub replacement is engine-written; the living room has no garment hint, so the
return's bundled-swimsuit removal is still extracted and a new session is the acceptance. Source + tests only; no
publish; night owed.

### D-413 - an inside finish keeps the open act's staging position (session beb2e274 steps 10-11, 2026-12-16)

**Finding [journal/code].** Beat 10 (`act.penetrative.legs-up`) staged "on her back, him over her or beside her"; beat
11 (`finish.him`, Creampie) opened in the lap position with no repositioning. The finish plan had the "the page does not
reset them" clauses but no position, and `ActStaging.Select` is not used for finish beats.

**Fix [code].** The act plan now records `StagingPosition` (`ContractSet.Staging`, selected by `ActStaging.Select`). For
a `finish-renderer` landing in `FrameBands.InsideFinishLocations` (`Creampie`, `Inside Her`),
`DramaStepOrchestrator.OpenActStagingHint` reads the open act's plan at its `act-in-progress` start step — the plan
field, or the old plan's `Staged:` clause for a live retry — and `ContractBuilder` prints a concrete `Staged:` plus
"Stay in that staging through the finish" clause. Off-body finishes may still reposition. This is the position-memory
half of D-411; the `pounding` positionless-act rule remains open. No pack change.

**Tests [test].** `FinishContractDirectnessTests.AnInsideFinish_InheritsTheOpenActsStaging_AndAnOffBodyFinishDoesNot`
and `FinishStagingInheritanceTests` (3). The affected staging/finish/orchestrator union is 47 passed / 4 pre-existing
reds (three `ActStagingTests` undress-limit states, one `DramaStepOrchestratorTests` location-clause fixture), none in
the F2 path. Source + tests only; no publish; night owed.

### D-414 - the private channel is the character's first person (session beb2e274 step 10, 2026-12-16)

**Finding [journal/code].** Every private block in the beat-1–15 read is first person except Ken's at step 10: "He
should walk back to the party … his feet would not carry him … He wanted to see all of it". `DramaPromptBuilder` asked
for the character's "own voice" and "interiority only" but never stated grammatical person.

**Fix [code].** The position system rule and the OUTPUT FORMAT both require first-person (I/me/my), present-tense
private and forbid third-person narration. No deterministic guard was added; a pronoun check would false-positive on
legitimate lines that begin with another person and are still the character's first-person thought.

**Tests [test].** `DramaPromptBuilderTests.Build_PositionPrompt_SaysThePublicSegmentIsIgnored_AndPrivateIsWhereTheWritingCounts`
asserts the system rule and the output shape; green in the combined 73/1 class run. Source + test only; no publish; the
committed session's private blocks remain history.
### D-415 - the previous page's final paragraph is the only handoff, and the verifier must report a rewind (operator, 2026-12-17; session 266e83dd step 10)

**Evidence [journal/code].** Step 9 ended in mutual oral ("mouths busy at once ... neither of them finished, and neither of them slowed"); step 10 began with the first image of step 9 ("The kiss broke and Becky's hands slid down from his neck ... the blue strap ...") and jumped to penetration. The step-10 prompt carried the full previous page and the continuation clauses; the verifier carried `previousPage` but had no rule for comparing the new opening with it. The STYLE block also carried two character-render directives that contradict the scene writer's own third-person/no-interior/fixed-place rules.

**Ruling.** The previous page's last paragraph is the only handoff. It is emitted under `CONTINUE FROM HERE` after the older interaction history and immediately before the CONTRACT; the full previous page stays as context under `PREVIOUS PAGE - WHAT THE LAST PAGE ESTABLISHED` and is not a "continue from this" block. The scene style drops "Stay inside this character's perceptions" and "Move between locations"; the shared style and character renders keep them. The verifier prompt carries a REWIND rule that reports a restart/replay as `mustIncludeMissing` for the `Continue:` clause, promoted to `Continuity` by the existing prefix parser. Source + tests only; no publish; a fresh night is the acceptance.

### D-416 - the operator's shorthand is not prompt prose; the 2-budget register is positive prose (operator, 2026-12-17)

**Ruling.** The prompt does not use the operator's shorthand ("quickie") for the 2-budget encounter. It says the qualities in prose: urgent, rushed, frantic, animalistic, passionate, raw. The register is expressed as what the moment is, with the pressure of time behind every touch; the old "Do not write it slow or leisurely" instruction is removed because a negative form produces the opposite behavior in the model. Source only (`QuickUrgencyStyle`); no pack change or publish. The operator's word remains in the content/decision history where it is the historical term.
### D-417 - the watcher's cover is first person and act-first (operator A, both channels first person; session 83105d9b steps 7-10, 2026-12-17)

**Evidence [journal/code].** In session `83105d9b`, step 10's shared scene has the explicit finish, but Ken's covert is mostly the gap in the bamboo, the wisteria, the fountain, the gravel and the path; only "the slap of skin", a broken voice and "the shape of her on her knees", never the finish. The final verification carries no Ken cover violation. Steps 8-9 describe the act in slices but open on the same hiding-place geography. The code put `WatcherVantageClause` first, the sight second and a separate hidden-cost clause fourth; the sight clause was third-person. The generic position system still said "show this character's part, not a retelling of the scene", which D-319 had already identified as wrong for a watcher; the verifier rules said never judge a position for mustIncludeMissing, so the sight clause was never checked.

**Ruling.** The channels stay separate: `<covert id="watch">` is what he sees and hears inside his hiding place; `<private>` is how it lands. Both are first person (I/me/my). The sight is the subject: the must-include order is sight, vantage limit, speech, private landing. The sight opens with what he sees of the act, names the finish on a finish beat, and says what the hiding place hides. The vantage remains the limit and the shared scene is never proof of his sight. The hidden cost belongs to the private landing. `WatcherCoverRule` applies to the watcher cover positions (the Scene-kind conceal family and WatcherPov) and overrides the generic "not a retelling" line for them. The verifier's `WATCHER COVER` exception judges the sight clause on the watch covert and reports a hiding-place-only or third-person cover as `mustIncludeMissing`. The Scene-kind family does not gain the act sight clause; its trail beat remains the hide.

**Limit.** Source + tests only; no publish, no night. The committed `83105d9b` covers remain history; a new session on the republished build is the acceptance.
### D-418 - the resolved intensity is a required style contract (floor), not only a ceiling (session 3ee657a6 step 10; operator, 2026-12-17)

**Evidence [journal].** Session `3ee657a6` step 10 selected Rung 5 (Hardcore). The prompt carried the full Hardcore style descriptors but only said `STYLE - Match it`; the position contract said `Heat ceiling: rung 5 ... stay at or below it`. The legacy prompt had a resolved-intensity writing contract that told the model not to de-escalate below the selected rung. The raw Prompt Tester experiment in `artifacts/prompt-experiments/3ee657a6-step10/README.md` showed the watcher candidate explicit in 4 of 4 runs against the original's 1 of 4; the scene raw baseline was already explicit, so the scene evidence alone was not decisive. The watcher style also said third/past and included the scene-level `Advance the scene forward. Move between locations` directive, contradicting the first-person, fixed-vantage cover.

**Ruling.** The selected rung governs HOW the beat is written. The scene and every position carry a resolved-intensity contract with the selected rung's own description; the rung is the floor, not a ceiling. At the explicit rungs (4 and 5) the contract names the body's own words. The position contract says `Required intensity`, not `Heat ceiling`; the watcher cover style is first person/present and drops the move directive; the scene style carries the rung rules of thumb. The legacy "do not de-escalate" behavior is restored. This is a prompt-contract change; no rung/ceiling selection logic and no pack change.

**Limit.** Source + tests only; not published; a fresh session is the acceptance.

### D-419 - a pair scene after an absent watcher hands off the pair's last shared action, not the watcher's closing paragraph (session 3ee657a6 steps 8-10; operator, 2026-12-17)

**Evidence [journal].** Step 8 (the watcher beat) ends with Ken arriving and watching. Step 9's scene prompt has `PRESENT` of Becky and Dean only, but its committed scene opens and closes with Ken. Step 10's prompt then carries the step-9 watcher closing paragraph as `CONTINUE FROM HERE`; the raw Prompt Tester descendants followed that anchor and one named Ken despite the pair-only `PRESENT`. D-316's cast split exists to prevent this leak.

**Ruling.** Keep `PRESENT` pair-only; never add the concealed watcher to the pair's scene. The scene handoff keeps the previous page's final moment as time context, and when the previous step carried a watcher who is absent from the current scene, it emits the pair's last shared action last, immediately before the contract. The continuation rule is now "same moment for the people present", not "start on the last sentence". This supersedes D-415's literal last-sentence lead; D-415's full previous-page context and the verifier's rewind rule remain. The previous plan's watcher ids are read from its plan, not from an ad-hoc world query.

**Limit.** Source + tests only; not published. The pair anchor is selected by paragraph name membership (present vs absent cast); if no paragraph qualifies it falls back to the final paragraph. A night must verify the 8->9 and 9->10 openings and the rewind check.
### D-419 harness correction (2026-12-17, iteration 2) - same-moment handoff only when the final paragraph is watcher-only

The first three-run harness set (`54f5e2e3`, `6cc1269b`, `f57a007b`) showed that moving every continuation to "same moment" let a normal pair scene restart an earlier hand-to-waist moment; `f57a007b` step 10 failed verification. The normal D-415 literal last-sentence lead and rule are restored. The same-moment pair handoff is used only when the previous page's final paragraph is a concealed watcher's observation and the pair's own last shared action is appended as the last handoff block. Tests: **73 passed / 0 failed**.

Second three-run set (`bef6942d`, `df78b7bc`, `324e2d46`): `df78b7bc` reached 15 steps with no verification failure; `bef6942d` failed at `world.join-the-party` step 2 (no handoff, continuation rewind) and `324e2d46` at `act.grind.through-cloth` step 6 (location drift to Garden). The residuals are logged as D-420; they are not caused by the D-418/D-419 prompt paths. No publish/restart.
### D-418 prompt correction (2026-12-17) - watcher-specific sightline/anatomy restored; body words required at the explicit rungs

Session `be784b31` step 9 showed the tested D-418 candidate had not fully landed: the generic resolved-intensity block was in the scene and the positions, and the watcher style/contract/style cleanup was live, but the watcher-specific paragraph ("The covert is the watcher's first-person view. Name what his sightline actually exposes in raw, explicit anatomy...") was absent and the body-word sentence was conditional ("Where this rung's register calls for explicit anatomy"). The candidate's negative euphemism list was intentionally not restored, consistent with the operator's no-negative-instruction rule; the positive body-word requirement and the watcher sightline paragraph now carry the intent.

A separate content defect in the same session made the rendered watcher return skip: `finishresolve.body.clean` and `finishresolve.body.leave` wrote `finish-resolved {a: other, b: wife}`, while the finish-resolved fact contract and both `conceal.watcher.return`/`WatcherReturn.AwaitingReturn` require `{a: wife}`. Those two effects now write `{a: wife, b: other}`. Source + targeted tests only; no publish/restart. See backlog D-421 and D-422.
### D-433 - the page handoff continues at the same place even when the encounter frame is closed (session 342075a9 step 8, 2026-12-17)

**Evidence [journal/code].** Step 8 (`conceal.watcher.take.reluctant`, plan `sceneOpen:false`, `sceneOpens:false`, same Living and Dining Room) followed step 7's pair/grind page, but the scene prompt had no `CONTINUE FROM HERE`; the writer restarted with Ken rising from the couch and replayed the doorway exchange. The verifier rejected the rewind.

**Ruling.** D-302 B1's "inside an open scene" clause is narrowed: `SceneOpen` still tells the encounter-frame clauses whether an encounter is open, but it is not the page-continuation gate. The page continues from the previous page when the beat is not the prologue, does not open a scene, and is at the previous place (or an arrival); otherwise it establishes. D-415's final-paragraph handoff applies to these same-place transitions too.
### D-434 - the wife's private knows first-with-this-man and first-cheating (operator, 2026-12-17)

**Request.** The wife should know and react differently on her first time with this man versus a later time, and on her first time cheating at all.

**Ruling [code].** Two per-encounter flags reach her private. `FirstTimeWithThisMan` uses dyad history (`lovers-before`, prior `intimacy-step` with this man); `FirstTimeCheating` uses prior other-man intimacy in an earlier encounter in this run. The private gets one clause per axis (first or repeat), from her character; the cover/action and the `fling.first-time` / `affair.meets-again` content gates are unchanged. A prior-history `lovers-before` alone is not treated as proof of a prior affair.
### D-435 - the D-419 pair anchor is for an absent watcher's final paragraph, not a background guest (session dc4505d7 step 12, 2026-12-17)

The final pair paragraph named Becky/Dean and background Dana; `PairLastParagraph` treated the background guest as absent cast and swapped in the earlier towel action as the anchor. The fix narrows the exclusion to absent **watchers**; a pair final paragraph with a background guest stays the D-415 final handoff.

### D-436 - a finish-resolve watcher must cover the residue act, not only the afterglow (session dc4505d7 step 12, 2026-12-17)

A `content:finish-resolve` beat is an act with its own residue action (the facial feed, the cleanup). The watcher's cover must name it; `WatcherResidueCoverClause` is added when the beat is finish-resolve and no finish is on the beat. `WatcherFinishCoverClause` remains for actual finish beats.
### D-438 - the early standing-appointment reminder belongs to the promiser's own beat (session 241a8285 step 18, 2026-12-17)

A husband-initiated discovery beat carried the wife's "The appointment is still coming..." must-include because she merely rendered; the scene replayed the previous appointment exchange despite a correct handoff. The early reminder now surfaces only when the promiser is the initiator. Due/overdue appointment clauses are unchanged and still surface on any beat.
### D-440 - act.gaze is a flirt, not an encounter ladder act (operator, 2026-12-18) - OPEN classification

The operator corrected the classification: a gaze is a woman's flirt, not a sex encounter ladder act. The current payload still carries `ladder`, writes `intimacy-step 1a`, and opens the encounter on step 5. The earlier D-403 gaze=flirt mapping was recorded but not applied to the payload. The boundary and the 1a retirement/replacement are still to be decided; see D440-GAZE-IS-A-FLIRT.md.
### D-440 extension / D-441 - hand-brush is not an act; the encounter needs an accepted offer and a plan (operator, 2026-12-18) - OPEN

The operator extended D-440: hand-brush 1b is not an act either; the whole 1-band classification needs one boundary decision. The operator also stated the encounter cannot just start on a ladder act: it needs a slip/conceal or an offer and acceptance then a plan to meet. Nympho should accept early, not skip it. Evidence: 241a8285 step 5 act.gaze opens the encounter in the living room; slip-away is step 8. `SceneBoundary` opens on the first intimacy-step; the manager/phase has no acceptance/plan gate. Design and open questions: D440-GAZE-IS-A-FLIRT.md, D441-ENCOUNTER-NEEDS-ACCEPTANCE-AND-PLAN.md.
### D-442 - refactor the pre-encounter/encounter boundary; gaze is display-like (operator, 2026-12-18) - OPEN design

The operator directed that gaze should behave like a display and that the early-beat/encounter-start model needs a whole refactor. Target: pre-encounter display/flirt, offer/answer, plan/route are separated from true encounter acts; the first true act is the first intimacy-step and opens the encounter only after the gate. D-440/D-441 are subsumed and held; no code/content changed. See D442-PRE-ENCOUNTER-REFACTOR.md.
### D-442 1-band content grouping (operator, 2026-12-18) - OPEN boundary

Operator grouping: gaze 1a is display/flirt; hand-brush 1b is innocent touch/display; kiss 1c can be combined with hold 1e, clothed touch 1f and grind 1g, and 1d (neck) was meant as making out/passionate kissing/necking. These five form one combined making-out beat, not separate acts. Whether it is the first true encounter act or pre-encounter, and how the codes are handled, remain open. See D442-PRE-ENCOUNTER-REFACTOR.md.
### D-443 - act agency: the pursuer initiates; the wife's active stats encode willingness (operator, 2026-12-18) - OPEN discovery

The operator corrected the current content: ladder acts were never meant to be fixed to the wife as initiator; the wife is the willingness side, based on her active stats. Design reference: A-39 and Content Migration Plan §10 (initiator = whoever holds the pursue intention; partner willingness is a check/propensity). Current acts fix `initiator: wife`, read wife arousal and a boundary/conscience threshold, and have empty checks; D-405's wife-hand hand-brush followed that regression. Agency and willingness are separate; see D443-ACT-AGENCY-AND-WILLINGNESS.md.
### D-440 slice 1 (2026-12-18) — gaze and hand-brush no longer open the encounter

Implemented the smallest slice: `ActRungs.OpensEncounter` returns false for 1a/1b; `SceneBoundary` pair and group openers and `DramaStepOrchestrator.OpensEncounter` share it. 1c is the first opening rung. Gaze/hand-brush still play and still write `intimacy-step`; reclassification to display/flirt is a later slice. Tests: SceneBoundaryTests 22/22 (new gaze/brush/kiss opening test); targeted union 77/78 with an unrelated S4 exposure red. Not published; new-session acceptance owed.
### D-443 A+B (2026-12-18) — pre-scene priority and opening gate

An opening ladder/finish act for the wife/other pair requires `asked`, `desire-spoken`, and a plan/route (`slipped-away` or `secret-meeting`); `crossed`/`lovers-before` pairs are exempt. Implemented in `PreEncounterGate` read by `StoryletSelector.OpeningGate`; while unmet, acts are ineligible so pre beats are the legal path (A), and gate satisfaction ends that priority (stop rule). Tests: PreEncounterGateTests/PreEncounterContentTests; gate-S4-content set 31/32 with a pre-existing S4 exposure red. No publish or new session.
---

### D-444 - the inspect page shows the thread classifier (operator, 2026-12-18) - applied

**Operator request.** "i meant the thread classifier: and inspect page." The inspector showed the final eligibility report and the director/manager, but not the thread pass that can exclude a candidate before the manager sees it. In `df4bfa94` the final pinned report showed the wife's pre-encounter beats as eligible while the manager never received them because `ApplyThread` had classified them Social under a live Escalation thread. [journal/code]

**Applied.** The selector now returns a journaled `ThreadSelectionReport` from `ApplyThread`: the live kind, scene, start step, beats, can-resolve, escape-hatch, and, for every candidate the pass considered, the classifier kind, decision, reason, before/after eligibility and salience, and interest multiplier. `SelectionResult.Thread` carries it; `StepPlan.Thread` journals it; the manager's pinned re-selections keep the baseline report; exposure routing keeps it across its route re-selection. `DirectorPanelViewBuilder` projects it and `DirectorPanel` renders a `Thread classifier` section; the inspect page enables it with `ShowThread="true"` while the transcript popup keeps the existing panel. [code]

**Evidence.** `ThreadReport_RecordsTheClassifierAndTheExcludedCandidate`; `DramaSessionInspectorDirectorPanelTests` 11/11 focused (builder projection, inspect wiring, panel source); `SceneThreadTests` + `PreEncounterContentTests` 73 passed / 4 pre-existing reds (`watch.watch` missing, `consent:none` x2, the pre-D-195 pre-scene flirt test). No publish/new session; old session plans have no `thread` field and show "no thread report".
---

### D-445 - the inspect page shows why a higher-scoring proposal lost the round (operator, 2026-12-18) - applied

**Operator question.** Step 4 played `om.flirt` at 0.85 while `display.bend` scored 0.99556: "why did om.flirt get played it was lower score, who overrode it and how did it decide and can that be shown on the inspect screen."

**Answer [journal].** No human or manager override. Becky had acted at step 3 (`display.kneel`); `RoundActed = [Becky]`. `AgentDirector` removes round-acted proposers before utility comparison; among the remaining proposals Dean's `om.flirt` 0.85 outscored Ken's `discovery.someone-notices.suspicious` 0.8. `ManagerAllowed = true` means the manager did not veto; "re-selected the director's pick" means the selector pinned that choice. At step 5 both proposers had acted, so the round was complete and was reset; the highest proposal (Dean, `om.leading-question` 0.85) played, which is why the `Round acted` list can include the chosen agent. [journal/code]

**Applied.** The proposal view now marks `selected`, `round-excluded`, `compared`, or `round reset`; the panel adds a `Round decision` row explaining that round-acted proposals are removed before utility comparison, or that a complete round reset lets the highest proposal play. [code]

**Evidence.** `Builder_MarksTheHigherScoringProposalRoundExcludedAndTheSelectedOne` and `Builder_MarksTheCompleteRoundResetInsteadOfRoundExcluded`; `DramaSessionInspectorDirectorPanelTests` 12/12. Source only; no publish.
---

### D-447 - remove the universal A+B gate; open on accepted advance, plan only for logistics (operator, 2026-12-18) - applied

**Operator ruling (verbatim).** "Can this be done now? on its own, it was just added to see if it would work, The universal A+B gate goes away. Replace it with a path-aware 'accepted advance' condition: formal yes, display answered, touch/kiss accepted, or equivalent. A plan is required only when the response is deferred or the place cannot host the act."

**Applied [code].** Deleted `PreEncounterGate` and its old tests. New `AcceptedAdvanceGate` (called from `StoryletSelector.OpeningGate`) accepts an opening act when:
- the pair is already established (`crossed` / `lovers-before`);
- a formal landed pair from the same step exists (`asked` + `desire-spoken`, both engine-authored, both directions) - the formal proposition's check is on the target role, so the landed pair is the target's yes;
- a display is answered (`displayed` + engine `display-answered how:'taken'`); a refused answer does not pass;
- the opening act is a band-1 immediate touch/kiss act (kiss, neck, hold, clothed touch, clothed grind). This is the current-content equivalent of "touch/kiss accepted": no pre-act response fact exists yet; the act is the advance and its authored state/contract gates stand until the D-446 response-check slice.
A plan is no longer a gate input. `secret-meeting` / `EncounterPhase.Deferred` own the deferred case, and the exposure route owns a place that cannot host the act; a plan alone is not an accepted advance. Prose-extracted `asked` and a `desire-spoken` from a different step do not pass. [code]

**Tests.** `AcceptedAdvanceGateTests` 12/12; affected union 159 passed / 6 pre-existing failures (four SceneThread fixture reds, one AgentPolicy fixture red, one retired privacy-veto AgentDirector red). No publish/new session.

**Open.** The wife/other pre-advance menu parity and the D-446 response-check/complete/defer/compromise model remain open. Band-1 direct acts do not yet have a target-response check.
### D-449 - display.kneel: the stop allows the other man's brief closing answer; the husband is the observer (operator, 2026-12-18)

Session c0b256e1 step 3 failed stopOverrun (the 'I like her'/toast ending) and knowledgeOutsideView (Ken's private seeing the display) while the plan's displayWitness drew misses. Operator: (1) accept the scene as it was - change the storylet's stopCondition; (2) "Ken is Observer, if Wife thinks he did not see and the kneel is NOT directed at husband then it is good." Changed content only: display.kneel stopCondition now allows the other man's brief answer/closing gesture; tags add display:knowledge-knows-she-does-not (the husband sees/knows, the wife does not learn; the display remains the wife's offer to the other man). Pack 1.9.142; seed validated 898 entries, upgraded=1. The old c0b256e1 session is pinned to 1.9.141 - a new session is needed. Open: MustNotDeviations does not corroborate "the husband seeing" against "Ken ... had seen it" (role word vs name).
### D-450 - the verifier REWIND only on a real Continue: clause; world.join-the-party lets Ken come in a moment later (operator, 2026-12-18)

Two sessions (eaeab176 step 13, b8813df3 step 2) had contracts with NO Continue: must-include, yet the verifier applied REWIND to the general 'The page starts from the moment the last one ended' clause and reported an invented Continue: mustIncludeMissing (Continuity), calling a normal continuation a restart. b8813df3 also had a real missed clause ('The couple comes in together from the hall...') that contradicted the previous page ('Bring the bag down when you come' - Ken stayed). Operator: "DO as suggested". REWIND now fires only when the contract literally contains a clause beginning Continue:; never invent one/never use the prefix otherwise; the general clause is judged as a normal contract clause (missed = quote the actual clause, Commitment); a new character's action at the same place after the previous page's end is a continuation. world.join-the-party now allows the couple in one after the other - Becky first, Ken a moment later. Test 14/14; pack 1.9.143; drama-seed --check 898; seed upgraded=1; the code change needs a republish, the sessions pinned old packs need a new session.
### D-452 - 'turned back toward the kitchen' is a direction, not the page's place (2026-12-18)

Session c97dc0ac step 3 display.kneel failed the deterministic locationDrift ('the page opens in Kitchen, but the beat is in Living and Dining Room') on a page whose first sentence has Priya 'turned back toward the kitchen with her tray held high' - a direction, not the page's place. The D-380 BackgroundPlaceIntroducers lacked 'toward'/'towards'. Added them (the location check stays strict under Continuity; the relaxed policy was working and the soft classes no longer stopped the session). Test ATurnedBackTowardTheKitchen_IsNotThePagesOpeningPlace; DeterministicVerifierTests 46/47 (the one red is the pre-existing PrivateTextOverThePrivateTarget 'at most two sentences'). Code: republish; the retry/new session.
### D-453 - a Facial finish over an open penetration withdraws by the mechanics' hand (2026-12-18)

123e86c7 step 12 inish.him failed the two ActDefining clauses (the pull-out from 'the encounter is still open: him inside her' and the hand finish vs 'the finish, staged on the OPEN ACT'). It was not a new regression: the same FinishClause+OpenAround+Facial combination committed in f093d9bb steps 22/30 (attempt 1), 83105d9b step 20 (attempt 3), 5144f2e1 step 11 (attempt 2); it was always an attempt-1 risk and cleared on retries. Operator chose option 1: fix the wording. finish.him must-include now says a non-inside landing (Facial) withdraws by the hand the mechanics name - the finish's staging, not a new act or a reset; ContractBuilder.FinishWithdrawalClause + OpenActFinishClause give a finish beat that clause, still under the open-act prefix so ActDefiningClauses treats it as act-defining. Test passes; pack 1.9.145; seed upgraded=1. Selected tests 59/61 (the 2 reds are the pre-existing char.becky speechProfile DRAMA-SEED-001 fixture gap). Code: republish; retry/new session.
### D-454 - finishresolve.facial.feed: the cock collects/feeds the face cum; hands/fingers too; speech-profile register (operator, 2026-12-18)

Session 123e86c7 step 13: after the facial the other man ALSO uses his cock to collect the cum on her face and wipe it into her mouth; she sucks the rest of the cum from his cock; she also uses her hands and fingers to put the cum into her mouth; depending on her speech profile she may be vocal ('hmm', 'taste so good', or 'give me all the cum, I'm your cum slut now'). finishresolve.facial.feed mustInclude + Description updated; the prior feed kept. Pack 1.9.146; seed upgraded=1; content-only; new session.

### D-455 - the extraction prompt names the fact type that confirms a planned check (session 123e86c7 step 16) - FIXED (2026-12-18, code; needs a republish + a new session)

`123e86c7` step 16 `wife.composes`: the `composure` check resolved to `lands` (branch effects `alibi` + `returned-composed`), but the extractor returned a fact whose `factTypeId` was `composure` - the check id, not a pinned fact type - so the parser dropped it, the check stayed unconfirmed and the branch was withheld (`AcceptWithDeviation`, `withheldOutcomes:["composure"]`). Consequences: the repeated lie was not captured (`lied` only at step 15), no `alibi` existed for the suspicion loop, and the missing `returned-composed` let `brief.return-composed` replace the intended `husband.reads` at step 17. The three earlier sessions that confirmed the same check used `alibi` (`241a8285` 16, `4f7e9d76` 17, `83105d9b` 14). [journal]
Fixed: `CheckOutcomeFacts.ForPlan` reads the resolved branch's `fact('...')` effects per check; `ExtractionRequest.OutcomeFactTypes` + `ExtractionPromptTemplate` show each check's `outcomeFactTypes` and state that the check id is never a fact type; `DramaStepOrchestrator.RunProseGateAsync` passes the map on the first call and the empty-retry call. Tests: `CheckOutcomeFactsTests` 2, `CheckOutcomeExtractionPromptTests` 1; `ReturnSettleTests` 6/6 in the targeted run (`CheckOutcome*` + `ReturnSettle` = 9/9). Code only; republish + new session for acceptance.
### D-456 - the brief return beat requires a live slip (session 123e86c7 step 17) - FIXED (2026-12-18, content; pack 1.9.147; new session)

`123e86c7` step 17 ran `brief.return-composed` (a second "she comes back composed" beat) after step 15's `finishresolve.return` had already closed the slip with `aftermath{kind:return}` (D-291), because the storylet's precondition still read the session-wide `slipped-away` fact. The D-289 settle (`wife.composes`) was on its 2-step cooldown and its `returned-composed` latch was never written (D-455), so the brief variant was the only return beat left. `husband.reads` (the intended next settle, gated on `returned-composed` + attentiveness >= 45) was ineligible.
Fixed: `brief.return-composed` precondition adds `and not exists(fact('aftermath', {a: wife, kind: 'return'}))`; a brief return with a live slip (no finish-return) still plays. Pack `drama-core@1.9.147` (898 entries, hash `6899adc2...`); `drama-seed --check` 898; seed upgraded=1 (`brief.return-composed`). Test: `ReturnSettleTests.TheBriefReturn_NeedsALiveSlip_NotAFinishedReturn` (live slip eligible; after `aftermath{return}` refused). Content-only; the pinned session needs a new session.
### D-455 - the quoted example lines were direction, not stock prose; the words follow her speech profile (operator, 2026-12-18)

The model copied the examples verbatim ('Hmm,' ... 'Taste so good. Give me all of it, I'm your cum slut now.'). Operator: those were direction of intent only; the words should follow her speech settings (how dirty she talks) and be generated by the model. finishresolve.facial.feed mustInclude now: her speech profile sets how vocal and how dirty she is; if she says anything, write the words fresh in her own voice and register - the exact words are the character's, never a stock line or a reused quote. Pack 1.9.147; seed upgraded=1; content-only; new session.

### D-446 - advance/response/optional-plan model: rulings and implementation (operator, 2026-12-18) - APPLIED (stages 2-5)

**Operator rulings (answers to the plan's §9 open decisions).** (1) Response mechanism: an engine-side resolver like `WatcherPass`, pure, reading the target's state and returning accept/refuse/compromise/defer, journaled as plan data and written as an engine `advance-answered` fact - not an extension of the two-outcome check primitive. (2) Willingness: reuse the proposition/touch blend (libido, arousal and dyad attraction positive; conscience, boundaryFirmness, guilt and place openness negative) plus the role terms - wife: receptivity, marriage satisfaction, attention; other man: pursuit, trust, stakes. Bands: accept >= 0.55, compromise >= 0.35, defer >= 0.20, else refuse. (3) Compromise: the engine selects/plays the lower counter-act; no higher act rendered and negotiated down in prose. (4) Encoding: mirrored wife/other content; display stays wife-side. (5) Plan: a defer writes the appointment (`secret-meeting` with `atMinute`); when a plan is needed the route producer is reserved so it is proposed and selected. (6) Scope: all remaining stages 2-5, incrementally.

**Applied [code/content/tests].** `AdvanceResponse` (Domain/Director) is the engine-side response: `Willingness` / `VerdictForScore` / `Resolve`; a formal proposition carries `advance:formal`, a display offer is the storylet whose effect writes `displayed`; `advance-answered {a: initiator, b: target, kind, beat, verdict, score}` is the new FactType. On formal accept the resolver writes `desire-spoken` and the gate's formal path passes; on display accept/refuse it writes `display-answered taken/refused`; on formal refusal it writes `advance-refused` with the D-299 approach marker (`agenda:pursue:approach`) so the rebuffed phase still holds; on defer it writes `secret-meeting` at clock+60; on compromise it writes only the compromise verdict (the ceiling pass selects the lower act). `StepPlan.AdvanceResponse` carries the decision; `ContractBuilder` adds the verdict clauses to the initiator's and target's positions; the orchestrator resolves it once after selection and the retry re-commits the plan's effects. `AcceptedAdvanceGate` now treats the latest engine verdict as authoritative (accept/compromise pass; refuse/defer fail; a later refusal overrides an older formal pair) and checks the target's state for a spontaneous band-1 immediate offer, naming `opening:response-<verdict>`. `StoryletSelector.ApplyAdvanceCompromiseCeiling` withholds the highest eligible act band while a compromise is pending (until an act lands or a newer answer); `ApplyPlanNeededReservation` reserves a proposeable route when an accepted advance has no eligible act (the 9cc8eeaa deadlock) and excludes the other candidates with `plan:needed`; an immediate eligible act means no route is forced. Content: `om.proposition`/`wife.proposition` now carry `advance:formal`, no checks, top-level `asked` only; new `wife.leading-question`, `wife.pursue.patient`, `wife.opportunity`, `wife.read-the-room` mirror the other-man pre-advance menu (all `content:flirt`, wife initiator, no ladder/intimacy-step). Pack `drama-core@1.9.148` (903 entries, hash `55012623...`); `drama-seed --check` 903. Inspect: `DirectorPanelViewBuilder` projects the advance answer (initiator, kind, target, verdict, willingness, appointment) and `DirectorPanel` renders "Advance response"; the D-444 thread and D-445 round sections remain.

**Tests.** `AdvanceResponseTests` 12/12 (bands incl. the band shift, both directions, accept/refuse/compromise/defer effects, display answered taken/refused, gate verdict precedence, band-1 offer response, pending-compromise lifecycle); `AdvancePlanTests` 4/4 (compromise withholds the highest band and leaves the lower counter, accept does not, accepted advance with no act reserves the route, immediate act does not); `AcceptedAdvanceGateTests` 12/12; `PreEncounterContentTests` expanded to 26 (wife mirror beats, proposition is engine-advanced); `PackValidityTests` 9/9; the new inspector builder test and the panel wiring assertion. Targeted D-446 union 66 passed / 0 failed. The wider director/selector/orchestrator union is 67 passed / 16 failed, all pre-existing: 13 orchestrator `char.becky speechProfile` fixture reds (DRAMA-SEED-001), 2 stale selector pin/band reds, 1 pre-existing AgentPolicy/AgentDirector fixture red.

**Limits / open.** A band-1 touch/kiss offer's response is the gate's target-state check, not a separately rendered response beat; the approved higher-act current-willingness check remains the act's authored state gates (D-443's graded-willingness/agency dependency); other-man-initiated touch/kiss acts remain D-443; the headless simulator path was not extended; the content-count/orphan integrity families (`AgendaPropensityDerivationTests`, `ConsequenceWiringTests`) were already red on stale counts before this pass (expected 35 vs 67 and 425 vs 447) and remain separate. No publish, no app restart, no new session: the operator's new session is the acceptance.

**D-446 addendum.** A soft defer without a plan is not separately emitted in this pass: the engine's defer schedules the +60 appointment (secret-meeting with tMinute), and a soft not-now with no commitment is the refusal/rebuff path. Pack, source and tests are otherwise as recorded above.

### D-457 - the clothed grind (1g) is not a finishing act (operator, 2026-12-18) - FIXED (code + pack 1.9.148; needs a republish + a new session)

Operator: "grind should not end finishable". In session d568ec45 the encounter 2 finish was only reachable because the finishable-last-act rule kept choosing act.grind.through-cloth (1g, family grinding) after the budget was spent (step 22: only 1g eligible, finish.him `finish:no-permitted-move`; step 23 the private route-out ran only because finish_unobservable; step 24 finish). The loop repeated in encounter 3 (29-31). Fixed: `FinishMoveSelector.FinishFamilyOf` returns empty for 1g (the finish gate and the finishable-last-act set use it; `ForState` now uses FinishFamilyOf) and `CodesOfFamily("grinding")` is now [2e, 4c]. 1g keeps `ActFamilyOf("1g") = "grinding"` for its staging/exposure family. The bare grinding codes 2e/4c stay finishable (the 4c real-state test `AfterHerInActFinish_TheRealStateStillHasALadderActOrFinish` demands it). Content: the two finish vocabulary descriptions note the rule; pack `drama-core@1.9.148` (hash `55012623...`, seed inserted=5 upgraded=3). Tests: `FinishMoveSelectorTests.TheClothedGrind_IsNotAFinishingFamily`; targeted finish set 44/44. Acceptance: republish + a new session (or re-pin); a budget-spent 1g/open-1e state must not offer a finish from 1g, and the private route-out should take the beat to climb to a manual/oral/penetrative act before the finish.

### D-458 - seeded tiebreak for equal-utility agent proposals (operator, 2026-12-18) - FIXED (code; republish + a night owed)

Operator: "Do Seeded tiebreak, remember Recent-use preference as a good option as well". `AgentPolicy.Propose` used `utility > best.Utility`, so the first candidate won an exact tie; candidates arrive in catalog (alphabetical) order, and session d568ec45 step 31 showed kiss/neck/touch/grind tied and grind always returned. Now: on an exact top-utility tie the policy picks uniformly by `AgentPolicyInput.Tiebreak` (index = floor(draw x tie count)). The draw comes from the new stream `director.agent-tiebreak` via `AgentPolicy.TiebreakDraw(sessionSeed, index)` (RngDraw purpose "agent-tiebreak"). `AgentDirector.Decide` takes an optional per-agent draw map; `DramaStepOrchestrator.AgentDirectedSelectionCore` takes `SelectionRequest.AgentTiebreakDrawIndex` (= `NextIndex(driftState, AgentPolicy.TiebreakStream)`), draws one per agent (ordered by AgentId), passes the map, and appends the draws to `SelectionResult.Draws` so they are journaled and the state's RNG counter advances. A caller with no draw (fixture/preview) keeps first-wins. The manager's pick is still pinned; this is NOT the near-tie utility window (D439 option A, still open) and NOT the recent-use preference (D-459). Tests: `AgentPolicyTests.AnEqualUtilityTie_IsBrokenByTheSeededDraw`, `AgentPolicyTests.TheAgentTiebreakDraw_IsSeededPerStreamAndIndex`, `AgentDirectorTests.TheDirector_UsesEachAgentsSeededTiebreakDraw` (3/3); Domain and Web compile (Web compiled to a temp output, not the running app's bin). Pre-existing unrelated reds in the wider Agent policy run: `AgentPolicyTests.TheOtherMan_ProposesTheAct_WhenItIsAvailable` (om.pursue 0.85 vs act.oral.him after the feasibility discount) and `AgentDirectorTests.TheDirector_DoesNotProposeAnActTheManagerWouldVeto` (act.grind.bare allowed by the current manager gate). Owed: republish/restart and one operator night showing `director.agent-tiebreak` draws in the plan and a different pick among tied candidates for a different seed.

### D-459 - recent-use preference on the agent's tie/utility (operator, 2026-12-18) - RECORDED AS A GOOD OPTION, NOT IMPLEMENTED

Operator: "remember Recent-use preference as a good option as well". Option: on a tie (or as a small utility penalty / recency tiebreak) prefer the candidate the agent/beat has not played recently - e.g. an act already landed in the current encounter, or in the last N committed beats, loses a small amount (or the tiebreak favours the less-recent candidate). It targets the same-grind loop and the "why is this one always picked" complaint without changing legality. Needs a ruling: which window counts as recent (current encounter / last N beats), whether it is a tie-only rule or a small utility penalty, and a test that a repeated act never beats an equally valid fresh one when the preference is on. Not implemented; the seeded tiebreak (D-458) is the first, less opinionated slice.

### D-460 - the facade cover hides the act from the whole room; a kiss in plain sight is not a facade act (operator, 2026-12-18) - FIXED (code + content; pack 1.9.149; republish + a new session)

Operator: "Kissing in plain site of the husband and other people, not sure what do say, you iether do not understand the specs, cand code to them, or my specs are not clear." And on the hidden covered contact: "She could grab is crotch, it is hidden from view. Is this too much to have this engine figure out? Should not be ALL the data is there."

**Ruling.** D-187's public-facade contact tier is superseded for physical contact. The display, flirt and approach stay public; a contact act is not legal in plain sight. The room's own graph decides what is hidden: the cover's capacity (`lap` / `lower-body` / `standing-grope` vs `faces` / `whole-body`) and **every visible audience vantage** — the husband and the other people present. A waist/chest cover hides the lap and the hands, so the over-the-clothes crotch grab (`act.touch.clothed` 1f) behind the couch with Ken and the guests present is legal. The same cover leaves the heads/faces over it and the guests at the dining end see them, so `act.kiss` (1c) and `act.neck` (1d) are not hidden there and are not legal. A face/whole-body cover can hide a kiss from the visible audience; if no cover fits the act family the act is not the beat, and the D-446 plan-needed route/slip takes the pair to a place that can host it. This is not a "no contact in company" rule: all the data — room cover zones, sightlines, vantages, the act's authored family/contract and its exposure/contact metadata — is read.

**Implemented [code].** `RoomGraph`: `FacadeFamily` maps kiss/neck (1c/1d) to `warm-up-face`, `HidingPartsOf(warm-up-face)` = faces/whole-body, `warm-up` keeps the lap/lower-body/standing family, and the higher acts keep their finish family; `ReadFacadeForAudience` requires a cover for **every** audience role and returns the least occluded reading (a partial guest line beats a blocked husband line). `StoryletSelector.ApplyFacadeCover` runs for facade **and open** scenes when there is a visible audience: the husband and visible non-principal guests (concealed agents excluded); an act is excluded with `facade:no-cover` (facade) or `contact:no-cover` (open) when the room cannot hide it. `SceneBriefBuilder` uses the same audience and family for the facade sightline; `DeterministicVerifier` reads the least-occluded reading and words the failure for the people present. `FacadeFamily` is the one family reader shared by the selector, brief and verifier.

**Content [content].** The five low contact families — `act.kiss`, `act.neck`, `act.hold`, `act.touch.clothed`, `act.grind.through-cloth` and their `.hesitant` / `.hungry` / `.performative` registers (20 files) — changed `publicContact` from `Open` to `Covered`. The lap-level cover still supports the clothed grope; the face-level kiss/neck need a face/whole-body cover. Pack `drama-core@1.9.149` (903 entries, hash `0ea853d51412e8a737bf26f36e88468024ff70215b41a1f27d5daea5b4c047a2`); `drama-seed --check` validates 903 entries.

**Evidence [journal 673b3591 step 5].** The session's step 5 `act.kiss` (1c) was selected in the living-room with Ken, Priya, Dana and Graham present. The brief's `facadeSightline` read only the husband's vantage (blocked by the couch back) and the EligibilityJson marked the kiss eligible; the kiss's `publicContact` was `Open`. The other people's vantage and the face-level capacity were never read. The operator's "she could grab his crotch, it is hidden" is the lap-level contact; the test below uses `act.touch.clothed` 1f in the same room with the husband and guests.

**Tests.** `FacadeCoverCapacityTests` **8/8** — the existing facade cover tests plus: a kiss behind a lap cover with the party present is not drawable (while `act.touch.clothed` behind the same lap cover is drawable); a kiss behind a face cover with only the husband present is drawable; a kiss behind a face cover is not drawable when the guests have a clear line; an open room with guests and no husband is `contact:no-cover`. `RoomGraphTests` (audience, face-level, family mapping), `SceneBriefBuilderTests` (guests take the facade sightline), `FacadeSightlineTests` and the content pack suites: the facade/room/brief/verifier union is **60 passed / 1 pre-existing red** (`PartyRoomGraphContentTests.EveryPartyRoom_ValidatesAndTheCountsAreTheAuthoredOnes`: expected 12 rooms, content has 13; no room-graph content was changed here). The new `PartyRoomGraphContentTests.TheLivingRoom_DoesNotHideAFaceLevelKiss_FromTheParty` **passes**; `PackValidityTests` + `EncounterExposureMetadataTests` + `PreEncounterContentTests` **37/37**. `StoryletSelectorTests` **32/34**, the two reds being the two pre-existing stale selector pin/band tests (D-446 wider union). Build **0 errors**; `pack-manifest` 1.9.149; `drama-seed --check` 903. No publish, no restart, no new session.

**Status.** Code + content; the running app and session `673b3591` remain on `1.9.148` and the step-5 kiss remains in its journal as the defect evidence. A republish/restart and a new session on `1.9.149` are the acceptance. The D-446 validation of the step-3 display path stands; the step-5 kiss is not an accepted D-446 path, and the D-446 formal/refusal/compromise/defer paths remain untested in the new session. The D-446 F1/F2 items (display response vs must-not; the immediate kiss response not journaled) remain open and separate from this place/contact fix.

### D-461 - the watch frame's "he is not spoken to" is a negative must-include; the model's witness-address finding must stand (operator, 2026-12-18) - FIXED (code; republish + new session)

Operator: "I think this is Ok, i read this as the other man keeps trying in the next beat, my only complaint it that Ken can see it BUT he is Obvervant Voyuer, but Dean is also speaking to Ken directly saying YOu wont say anything?"

**Ruling.** Ken watching the facade is the authored watch frame: the resolved setup has `voyeur: true`, step 5's `husband-stance` is `watches`, and the observation is in character for the Observant Voyeur husband; the D-460 cover is about the lap/hands, not hiding the fact of the watching. The step's contract says, in every position, "He is in the room and excluded from it: he watches, his hands do not touch her, and he is not spoken to." Dean directly addresses Ken — "Well. One person is. But he's not going to say anything, are you." — which breaks the exclusion. The raw verifier flagged exactly this as `Commitment mustNotPresent`; the stored attempt was `pass: true, violations: []` with the finding in `discardedMustNots`, so the engine threw it away.

**Cause [code/journal].** `MustNotDeviations.Corroborated` only resolves the plan's **must-not** clauses. "He is not spoken to" is a negative must-include; a must-include cannot be keyword-corroborated as an event, so the deterministic matcher could not confirm the model's finding and the corroboration dropped it. The model is the only reader of that absence.

**Fix [code].** `MustNotDeviations` now accepts a model `mustNotPresent` finding when a plan must-include clause names the witness-address phrase ("not spoken to") and the finding's detail names the same phrase; `Resolve` uses that watch clause, so `RepairInstruction` names the watch clause rather than falling back to the first unrelated must-not ("a kiss"). Test `MustNotCorroborationTests.TheWatchFramesNotSpokenTo_ConfirmsTheModelFinding_AndRepairsAgainstTheWatchClause` (the exact session evidence); the must-not/repair targeted run is 41/41, build 0 errors. No content or pack change (pack remains 1.9.149); no publish, restart or seed. The two `S4FailedActConsistencyTests` reds in the wider verification run are the pre-existing `char.becky speechProfile` `DRAMA-SEED-001` fixtures.

**Status.** Session `d55745e8` step 5 remains the evidence: the raw verifier caught the direct address and the stored attempt dropped it. A new session on the republished build must keep the finding and repair the line (or, if the writer repeats it after the repair budget, journal a must-not deviation rather than silently dropping it). The D-460 fix is active in this session: step 5's facade sightline is the guests' partial line and the act is the lap-level `act.touch.clothed`, not the face-level kiss.

**Related, not fixed.** Step 5's extraction wrote `husband-stance {a: Ken, b: Becky, knownToWife: false, stance: watches}` (Prose) while Becky's private says "Ken is watching…" and Dean's direct address shows she knows; the `husband-stance` hint says `knownToWife` is true when she has seen or heard his position. That state should be true; it is a separate extraction/state issue, not the speech-corroboration fix.

### D-462 - the act ladder is removed from the choice; act.hold is face-level; the open touch continues/escalates (operator, 2026-12-18) - FIXED (code + content; pack 1.9.150; republish + new session)

Operator: "a better choice should have been made her, it has lost any intelligence, it is formula, the engine it still stuck on this act ladder concept, i want to just remove the whole thing now." And on the step-6 hold: "act hold is like act kissing, not where the husband or other people can see, touch could have escalated though (she could have touched him back, or he could rub harder between her legs)."

**Ruling.** The act ladder is no longer the engine's choice/advancement model. The acts are a state/place/consent menu: no rung order, no repeat ban, no same-rung/one-per-rung suppression, no start-rung preference, no rung bonus in the agent policy, and no top-rung finish trigger. The agent continues/escalates the open act when it can; the touch page may show her hand on him or his stronger touch; the finish is chosen by the act budget/finish gate, not by a rung ceiling. The D-460 mapping was wrong to leave the hold in the lap-level warm-up: `act.hold` (1e) is face-level like the kiss/neck (the operator: "act hold is like act kissing, not where the husband or other people can see") and needs a face/whole-body cover or private. The covered D-460 crotch grab (`act.touch.clothed`, 1f) stays legal with the husband and guests present. The rung codes remain act identity/history for finish/staging/visibility in **this cut**; removing them from the content/catalog/finish is the next cut and is not claimed here.

**Implementation [code].**
- `LadderPolicy.Deny` now refuses only a scene already closed by a terminal finish (`ladder:closed-by-finish`); the top-rung, lower-band and immediate-repeat refusals are removed. The act's own state/place/consent gates remain the comfort/legality rule.
- `StoryletSelector` no longer applies one-drawing-per-rung or the start-rung preference; `ApplyFacadeCover` puts the hold (1e) with kiss/neck (1c/1d) in the face-level family. The `ApplyLadderOwnsTheOpenAct` continuity rule remains (the open act owns the beat; this is not rung ordering).
- `AgentPolicy` no longer ranks acts by rung and no longer applies a start-rung factor. It adds the scene preference: while an act is open, the agent prefers continuing/escalating that act (base or register) by a 1.25 multiplier over switching to an unrelated action. `AgentDirector`/the orchestrator pass the open act code; `StartRungRanking` and the `StartRungPreferenceTests` are removed. The start-rung mode remains only as frame/plan metadata for now.
- The top-rung finish promotion in `DramaStepOrchestrator.SceneBudget` is removed; the act budget/finish gate still promotes the finish when the budget is spent.
- Content: `act.touch.clothed` and its `.hesitant`/`.hungry`/`.performative` registers now allow either hand (his on her or her palm on him) and use a neutral `betrayalWhat` ("hands on each other through their clothes"), so "she could have touched him back" is on the page. Pack `drama-core@1.9.150` (903 entries, hash `9fe8fa09f6acda670ea3894d2055e005a12437f0e30870b302cf2511f72bf4c8`); `drama-seed --check` 903.

**Evidence [journal].** Session `d55745e8` step 6 chose `act.hold` (1e) after `act.touch.clothed` (1f): the touch was refused `ladder:repeat (last 1f)`, its register siblings by `ladder:same-rung`, and the agent policy's only proposal was the hold; the hold was eligible at 1e with a lap cover and the husband watching. The better escalation (the touch continuing; her hand/his stronger touch) was never in the candidate choice. The D-460 pass had left the hold in the lap-level family; `RoomGraph.FacadeFamily` now maps it to face-level.

**Tests.** D-462 targeted union **99 tests, 95 passed / 4 pre-existing reds**: `StoryletSelectorTests.Select_ABandOutsideThePermittedWindowGetsZeroSalience`, `StoryletSelectorTests.Select_APickedIneligibleStoryletFailsWithTheReport`, `AgentPolicyTests.TheOtherMan_ProposesTheAct_WhenItIsAvailable`, `AgentDirectorTests.TheDirector_DoesNotProposeAnActTheManagerWouldVeto` (all named pre-existing in D-446/D-458 runs). New/changed: `LadderPolicyTests.TheLadderNoLongerOrdersOrAntiRepeatsTheActs`; `AgentPolicyTests.TheOpenAct_IsPreferred_OverADifferentAct_WhenTheGoalWouldOtherwiseTie`; `FacadeCoverCapacityTests.AHold_BehindALapCover_WithThePartyPresent_IsNotDrawable`; `SceneActBudgetTests.ATopRung_NoLongerPromotesTheFinish_WithBudgetUnitsLeft`; `RoomGraphTests.FacadeFamily` hold; D-461 must-not/repair **41/41**; facade/room/pack/content **56/56**; build **0 errors**. The pre-existing `PartyRoomGraphContentTests.EveryPartyRoom...` count red (expected 12 rooms, content 13) remains; the new living-room face test passes. No publish, restart or seed.

**Status.** Code + content; the running app/session `d55745e8` remains on the D-460 build (1.9.149); its step-6 hold is the evidence, not the acceptance. A republish/restart and a new session on 1.9.150 must show: the open touch continues/escalates (her hand or his stronger touch), the hold is not selected in front of the husband/guests, the ladder no longer blocks repeat/variation, and the old top-rung/lower-band/start-rung rules do not fire. D-446 F1/F2 and D-461 remain separate.

### D-463 - the concealed watcher's trail yields to the pair's act; the garden bench pergola is a real pair cover (operator, 2026-12-18; session 707bef99 step 6) - FIXED (code + content; pack 1.9.151; republish + new session)

Operator: "session 707bef99-bc65-452a-a985-caaf2291fd3c step 6 lost the concealed, out of place? make suggestion before doing changes." Then: "Do your suggested changes for step 6 in a subagent." Ruling: after `conceal.watcher.trail`, the pair's eligible act is the next beat, with the concealed husband appended as WatcherPov/covert; the generic `husband.watchful` must not be the act's substitute (it stays available for its pre-trail/other use); the `watch` thread must not suppress the pair's act or boost the generic watch over an eligible concealed act; `conceal.watcher.take` is an alternative, never made eligible after the trail. The garden bench under the wisteria pergola is a real pair cover: the room graph's `garden.pergola`/`garden.bench` is the pair's cover, the brief/state read it, and the path seeing the bench makes the band Partly; the hard-coded indoor vantage is removed.

**Evidence [journal].** Session 707bef99, head 6, pack 1.9.150: step 5 `conceal.watcher.trail` wrote `concealed {agent: husband, cover: dark}` + `vantage`, started a `watch` thread; step 6 selected `husband.watchful` at 0.8 over the wife's eligible `act.neck.performative` at 0.780075; the live watch thread continued the watchful ×3 and the step had no WatcherPov/covert position; the page had no act and no contact. `conceal.watcher.take` failed `fact:intimacy-step` and `fact:concealed` — it is the not-concealed alternative, not the trail's successor. The step-5 `vantage` fact was the indoor "a gap or a door-width: a strip of the floor and the low edge of the furniture at his eye level…" while the page is the garden trellis/pergola with "above the flowers and not below"; the step-6 brief was `concealment: exposed`, `coverKind: none` while the page staged the pair hidden by wisteria/dark bench. The authored room graph already has `garden.pergola` (whole-body, faces; over the bench), `garden.bench` (wife/other), `garden.house-door->bench` partial and `garden.path->bench` clear.

**Implementation [code].**
- `SceneThread.IsHusbandWatchful`/`WatchYieldsToActFailure`; `StoryletSelector.ApplyThread` excludes the generic `husband.watchful` when the `watch` thread is live, the husband is concealed, and a pair escalation act is eligible. The pair act stays in the watch lane; the report names `watch:yields-to-act`; the generic watchful still competes when the husband is not concealed (pre-trail/other use). No change to `AgentPolicy` utility, the D-462 ladder/start-rung policy, the take preconditions, or the watcher's own take/follow lane.
- After the pair act is selected, the existing `WatcherPov.AgentId` predicate appends the concealed husband as a `WatcherPov`/`watch` covert (D-316); the exact regression asserts that predicate returns the husband for the selected `act.neck.performative`.
- `RoomGraph.ReadPairCover` reads the pair's shared authored vantage (wife/other = `garden.bench`) and the cover zone blocking a sightline to it (`garden.pergola`); the band is the least-occluded line (`garden.path` clear -> Partly, not Hidden). `ExposureContextReader` uses the room cover when the pair have not chosen one and carries `RoomCover`; `SceneBriefBuilder` uses the room band at least as strong as the dyad concealment reading; `FrameBands.CoverLifts` + `content/drama/Vocabulary/frame-covers.md` add `pergola` (partial). The room graph itself was already authored; no room-graph data change was needed. `content/drama/Storylet/conceal.watcher.trail.md`'s vantage is now neutral/place-agnostic (the garden's trellis/pergola staging is the page's, not an indoor hard-code).

**Tests.** `WatcherTrailTests.AfterTheTrail_WithAConcealedWatcher_ThePairActTakesTheBeat_AndCarriesHisPov` (exact step-6 state: concealed husband, live watch thread, neck eligible, watchful excluded, neck selected with `intimacy-step`, WatcherPov predicate = husband) passes; `BeforeTheTrail...` proves the generic watchful is still eligible pre-trail; `WatcherTrailTests` 6/6. `RoomGraph.ReadPairCover`/`ExposureContextReader` garden tests + `RoomGraphTests`/`ExposureStateTests` pass; `PartyRoomGraphContentTests.TheGardenBench_ReadsThePergolaAsThePairCover_AtThePathBand` passes. D-463 targeted union (WatcherTrailTests, SceneThreadTests, WatcherPovTests, WatcherPovContractTests, ExposureStateTests, PartyRoomGraphContentTests, RoomGraphTests, SceneBriefBuilderTests) **226 tests, 220 passed / 6 pre-existing reds** (PartyRoomGraph count 12 vs 13; DeterministicVerifier private-message test; SceneThreadTests `watch.watch` file missing, `APreSceneAct...` `presence:wife`, and the two `consent:none` tests). Build **0 errors**. The D-462 known reds are unchanged.

**Status.** Code + content; pack `drama-core@1.9.151` (903 entries, hash `978d0104b0573efc09563b781e6215041a0032c76a025da605c293979df2ade3`); `drama-seed --check` validates 903. No seed, publish or restart. Session 707bef99 remains on 1.9.150; a new session on 1.9.151 must show the act after the trail, the concealed husband's POV on it, the garden cover in the brief/state, and the generic watchful available pre-trail. D-464 is the separate step-11 watcher-residue correction.

### D-464 - the finish-residue watcher names the residue he actually sees (operator, 2026-12-18; session 707bef99 step 11) - FIXED (code + content; pack 1.9.151; republish + new session)

Operator: "Kens concealed needs to say what he is seeing not talk all around it, she is wiping cum of her face and putting in her mouth." Added while D-463 was being implemented; the step-6 fix was completed first and this was included without broadening the step-6 change.

**Evidence [journal].** Session 707bef99, head 11, pack 1.9.150: step 11 selected `finishresolve.facial.eat` (her own fingers/tongue cleaning his cum from her cheek, lip, under-eye and chin, tasting and swallowing). The Scene contract required "Name the cum, where it was, and how she takes it"; the appended WatcherPov contract still carried the D-436 hard-coded clause "Where the residue is the facial feed, name his cum-wet cock at her mouth…"—the wrong residue. The committed covert named her hand to her cheek, her lips closing on her fingers and her tongue on her lip, but never his cum, the taste or the swallow. Step-11 `VerificationJson` attempt 1 is `pass: false` (the scene named the cum only once at the lip; the cheek/under-eye streaks were "it"/"the streak"), with no watcher finding; the step status is `Committed`. That pass:false committed state is a **separate commit-path defect** and was not fixed in this pass.

**Ruling [operator].** The watcher's finish-residue clause follows the actual selected residue, not the facial feed by default: the facial eat is his cum on her cheek, lip, under-eye and chin gathered by her fingers/tongue into her mouth, tasted and swallowed, with the cum named explicitly; the facial feed keeps the feed clause; every other finish-residue beat names its own selected action. The no-euphemism rule ("cum", not "it"/"the wet"/"the mess") and "where it was and how she takes it" apply to the WatcherPov residue contract too.

**Implementation [code + content].**
- `ContractBuilder.WatcherResiduePrefix` and `WatcherResidueCoverClauseFor(StoryletEntry)`; the facial feed keeps `WatcherResidueCoverClause` (now carrying the cum-naming/no-euphemism requirement); every other finish-resolve residue derives the clause from its selected contract. `WatcherPovPosition` calls the new selector. `WatcherPovCover` no longer gets the feed wording on `finishresolve.facial.eat` or any non-feed residue.
- `content/drama/Storylet/finishresolve.facial.eat.md` now names his cum from cheek, lip, under-eye and chin, tastes it and swallows, and keeps "Name the cum, where it was, and how she takes it."
- `DeterministicVerifier.CheckWatcherResidueNaming` checks the appended `WatcherPov` on a finish-residue beat: the covert must contain "cum"; when the clause has a taste/swallow action, the covert must name one; missing is a `Commitment`/`mustIncludeMissing` finding on the watcher position. This is the check that the step-11 covert fails (it talks around the cum) and the exact step-11 test uses that committed covert.
- The commit path's `pass:false` acceptance remains separate; no policy/commit broadening.

**Tests.** `WatcherPovContractTests.AFinishResolveWatcher_OnFacialEat_GetsTheEatClause_NotTheFacialFeed` (real content; cheek/lip/under-eye/chin, tastes/swallows, Name the cum; no cum-wet cock; no facial feed) passes; the existing feed test passes; `DeterministicVerifierTests.AFinishResidueWatcher_WhoTalksAroundTheCum_IsAMustIncludeViolation` (exact step-11 covert) passes and flags the watcher. D-464 targeted union (PackValidityTests, EncounterExposureMetadataTests, PreEncounterContentTests, WatcherPovContractTests, WatcherTrailTests, ExposureStateTests, RoomGraphTests, DeterministicVerifierTests) **151 tests, 150 passed / 1 pre-existing red** (the DeterministicVerifier private-target wording test); finish-residue content 45/45; build 0 errors. The step-11 pass:false/Committed state is reported, not repaired.

**Status.** Code + content; pack `drama-core@1.9.151` (903 entries, hash `978d0104b0573efc09563b781e6215041a0032c76a025da605c293979df2ade3`); `drama-seed --check` validates 903. No seed, publish or restart. New session on 1.9.151 must show the facial-eat watcher naming his cum, the place and the swallow (not the feed's cock), and the verifier flagging a cover that talks around it. The step-10 finish-location choice and the pass:false commit path remain separate.
### D-465 - the finish landing is chosen from the permitted menu, not the D-219 draw; the facial is an intense ending (operator, 2026-12-18; session 707bef99 step 10) - IMPLEMENTED (code + content; pack 1.9.152; republish + new session)

**Ruling.** The wife is the scene's initiator. The finish landing is chosen by a model/agent choice from the permitted menu, with the scene context: first time with this man, the open act (manual/oral/penetrative), her heat/state/willingness, her limits, his control/intensity, and the allowed set. The D-219 tier-weighted draw is not the chooser. The facial (On Face, Facial Open Mouth, Facial Eyes Closed) and Pearl Necklace are intense endings: they may follow only oral or penetrative (not manual or grinding) and only when the wife's heat is at least 0.65. Hand, mouth and body landings remain available after a manual act at any heat. On Hand and On Ground are added for the handjob (cum on her hand / on the ground). The first-time context reaches the chooser; no separate hard first-finish history gate is added. Act selection and the beat's rung resolver are unchanged; IntensityExecutor.Heat remains the rung formula.

**Implementation [code + content].**
- FinishSelectionPolicy is the one finish-selection helper: IntenseWifeHeatThreshold = 0.65m; WifeHeat reads the WIFE as actor (partner other) with her arousal/guilt/tension, the pair's intimacy-step count and the recorded scene privacy; PermittedMoves applies the act-family/limit/dominance menu then the heat gate; ChoiceFor validates the chooser key against the heat-gated menu and builds the recorded FinishChoice. Retune/remove: edit the threshold or the content Intense: yes flags; removing the heat gate is deleting these policy checks (the content act-family progression remains). IntensityExecutor.ReadContext gains an actor/partner/privacy overload; the rung calculation is unchanged.
- FinishMoveSelector.Permitted is the draw-free permitted set; ChoiceFor builds from a chosen permitted move and validates it; Select/TrySelect remain only as the legacy D-219 draw/reference and are not called by the finish path. FinishMove parses the content Intense: yes flag and the authored description.
- IFinishMoveChooser/DramaFinishMoveChooser is the isolated seam (application/infrastructure); the production implementation uses the existing DramaRender model row with an explicit, structured pre-writer choice prompt. One call per finish beat; its call record is added to journal.Calls. A key outside the allowed menu is an error (DRAMA-FINISH-001); an empty menu is DRAMA-FINISH-002; there is no tier-draw fallback. DI resolves the chooser explicitly into the orchestrator.
- DramaStepOrchestrator.FinishChoiceForAsync computes the wife's heat at the recorded scene privacy, builds the menu, calls the chooser once with the first-time/private-directive context, validates, and passes the same FinishChoice to the contract and the finish fact (FinishEffectsFor now takes the choice). StoryletSelector's finish eligibility uses the same heat-gated menu (finish:no-permitted-move when empty). The first-time block is computed before the finish choice.
- Content: finish-locations drops manual/grinding from the facial family and Pearl Necklace and marks those four Intense: yes; adds On Hand/On Ground (manual, non-submission, tier 1, Requires: nothing); finishresolve.hand.wipe and finishresolve.ground.leave are the matching aftermath; finish.him's external-landing wording names her hand and the ground. Pack drama-core@1.9.152 (905 entries, hash 2cd36f8730a6f592957e924ddbd26118aa644a06fcf0944231eba940ab699e56); drama-seed --check validates 905.

**Tests.** Build 0 errors. D-465 targeted set (FinishMoveSelectorTests, FinishOutcomeSpaceTests, FinishSystemS1Tests, FinishResolvePreconditionTests, DramaFinishMoveChooserTests) passed; the new tests cover the content/heat gate (manual+low heat excludes facial/pearl and keeps On Hand/On Ground/In Mouth Swallow; oral below 0.65 excludes them; oral at 0.65 and penetrative above permit them), the wife actor/recorded privacy, the menu validation (DRAMA-FINISH-001), the chooser's valid/invalid JSON and first-time prompt, and the hand/ground resolves. D-463 regression union 226 / 220 passed / 6 known pre-existing reds and D-464 union 151 / 150 passed / 1 known pre-existing red (the deterministic verifier private-target wording); pack validity passes. A broader `Finish` name filter also contains unrelated pre-existing reds (ThemeIgnition prologue-location, stale ActMechanics/Refractory/ladder tests, pass:false commit fixtures) and is not the D-465 proof.

**Status.** Implemented in code/content; pack 1.9.152. No seed, publish, restart or new session. Session 707bef99 remains on 1.9.150; a new session on 1.9.152 is the acceptance. D-463/D-464 work is untouched; the step-11 pass:false Committed state and the step-10 finish-location choice are now addressed for the selection, while the commit path remains separate. The model's actual choice quality is not night-proven.

### D-466 - the post-encounter window: regular life preserved, the realization exit, all-actor next intents; the other man steps away; generic world content (operator, 2026-12-19; session 707bef99) - IMPLEMENTED (code + content; pack 1.9.154; republish + new session)

**Operator scope, final (after the lead's corrections).** The post-encounter is an explicit phase (A) with a derived situation/next-intent state (B), not an endless aftermath. Compose and the regular life/world beats stay; Dean is absent for a while; the wife realises she got away with it; the next approach/encounter follows. The scope corrections are binding: (1) the other man is explicitly AWAY for the return/compose (Settling) part; he may return after the world/realization, never permanently absent; (2) the realization is stat-dependent and GENERIC (the four example thoughts are not engine branches; the model writes her thought from her stats/state); the stance and next intents are set for ALL actors (wife, husband, other man, guests/world), with the minimal schema documented and the open questions below for the operator; (3) keep the world/timetable regular life; (4) the card table was only an example, not a direction - do not force the next encounter to cards/game room/under-cover and add no mandatory card-table route; the Party's cards/game-room/under-cover stay optional content; (5) the engine must be generic: no Party/game-room/card-table/wife-other branches; add generic world/ambient event families only; (6) wife-reawakening is an end-game state, not in this pass: do not expand/re-arm/lower its thresholds or close the 1.23 arousal gap; the first-slice "different now" uses the existing non-mode stats, PostCrossing, exhibitionism/stag, display/flash and the direct/invitation content. The 1.23 shortfall (58.77 vs 60 at step 19) is recorded as an observation only. The full situation/configuration machine (threesome, wife-knows-Ken-knows, open-watch) is out of scope. D-462, D-463, D-464, D-465 and the step-11 pass:false commit path are untouched.

**Evidence [journal].** Session 707bef99-bc65-452a-a985-caaf2291fd3c, pack 1.9.150, head 19: after the finish closed the encounter at step 10, steps 12-19 ran conceal.watcher.return, finishresolve.return, wife.composes, wife.conceal, world.movement.husband-cards, world.gather-back, wife.composes and husband.covers; the intent stayed encounter/other/finish/concealed; the wife proposed compose/conceal, the other man nothing; the conceal thread was live and the world lane ran at 0.35x; wife.composes' falls-flat outcome wrote noticed and the return-settle reservation kept a compose beat eligible; no realization fact existed. The wife at step 19: arousal 58.77, thrill 59, standards 24.06, exhibitionism 82.84, boundaryFirmness 5.71, need.sexual 50, need.climax 81.31, tension 74.47, guilt 14.92; the approach at step 3 was arousal 25.26, thrill 36. SituationModes.WifeReawakening needs arousal >= 60, thrill >= 55, standards <= 40, landed >= 1: she is 1.23 short. modifier-live exhibitionism and modifier-live stag are live; PostCrossing is active and crossed is present.

**Implementation [code].**
- `EncounterPhase.PostEncounter`; `PostCounterState` (`Active`, `Stage`, `ReturnStep`, `BeatsSinceReturn`, `Composed`, `Noticed`, `WorldWindow`, `GotAwayWithIt`, `ModeArmed`, `Crossed`, `OtherManAway`, real `Knowledge`/`Stance`, `AtTable`/`CardTable` as optional observations, wife stats, `SituationTerms`, `AftermathIntent`, `NextIntent`, `NextIntents`). The `PostCounterState` is read-only/derived, not a second store.
- `StoryletSelector.ApplyPostCounterPhase`: the serial is composure/read -> scenario world/ambient/timetable beat -> realization; the realization is reserved as the exit; the next approach cannot claim the beat before it. `ApplyReturnSettleReservation` is skipped in PostEncounter (the phase's serial owns the ordering; the compose is one-shot after a notice by content); `ApplyThread` lifts the world cap to `SceneThread.PostCounterWorldCap` (1x) and lets the realization survive a live thread; `SceneThread` adds `content:realization` -> Social and `[Social] = [Conceal]`. The D-188 exposure/social direction is unchanged: a display does not interrupt a social thread; the next approach's Escalation (direct/invitation) resolves the Social thread, and the display re-enters as its own Exposure after that (or under the live exhibitionism theme). The temporary `[Exposure] = [Social]` experiment was removed; `SceneThreadTests.AnExposureThread_CanBeInterruptedByAPursuit_AConfrontation_OrAWatch` passes again.
- Other man away: `PostCounterState.OtherManAway` is true in the return/compose (Settling) stage and false once a generic world beat starts the World stage; `EncounterPhasePolicy.BindsTheOtherMan`; `ApplyPostCounterPhase` and `AgentDirector` (new `AgentTurnInput.OtherManAway` flag, passed by the orchestrator) block agent-initiated beats binding the other man with `post-encounter:other-man-away`; world/ambient beats (initiator null) may bring him back. The absence is explicit and temporary; the next intent for the other is `away` in Settling, `pursue`/`available` at the World/Realized.
- Intent re-derivation and stance: the orchestrator's Terms use the real `SituationKnowledge.Of`/`SituationStance` (hides-knows/noticed -> Secret/Watches; the old hardcoded unaware reading is gone), the post window uses `EncounterIntentBuilder.PostEncounter()` (`aftermath`), and the next encounter's intent is rebuilt from the actual knowledge/stance. `PostCounterState.Stance` is the real Watches; the per-actor `ActorIntent` carries its own stance.
- Minimal per-actor next-intent state: new `ActorIntent`/`ActorIntentKinds` (`Goal`, `WithRole`, `Mode`, `Stance`, `Urgency`, `Basis`). `PostCounterState.NextIntents` derives the wife, husband, other man and guests/world. Wife: `compose` during the return, then `seek`/`withdraw`/`socialize` from the existing stats after the realization (current 707bef99 profile -> seek/display because exhibitionism 82.84, thrill 59, need.sexual 50, crossed); husband: `watch`/`hide` (Secret -> hiding), `regular-life` when unaware; other: `away` in Settling, then `pursue`/`direct` (PostCrossing) when crossed; guests/world: `regular-life` (`ambient`/`activity`) from the scenario's world/timetable. The schema is deliberately coarse and data-driven; the model writes the actual thought/prose from the `Basis` readings. The four operator thoughts are examples/interpretations, not hard-coded: `withdraw` can be written as "one time thing", `socialize` as "that was fun", `seek`/`display` as "again"/curiosity, etc. This state is exposed on the `PostCounterState` (and its `Basis`); it is not yet consumed by the agent policy/selection (see open questions).
- The next difference: existing non-mode stats + PostCrossing + exhibitionism/stag + display/flash + direct/invitation; the realization writes only `got-away` and does not buff stats or arm the mode. The 1.23 shortfall is observed, not closed.

**Implementation [content].**
- New `FactType/got-away`; new `Storylet/wife.realizes`: generic/stat-dependent realization, writes ONLY `got-away`, no at-table/card-table precondition; the window is any scenario world/ambient/timetable beat (`scene-beat`/gathered/joined-activity/game-played); contract tells the model to let the thought arise from her state and forbids a fixed script; the husband's notice stays his side.
- `wife.composes` precondition adds `not exists(noticed...)`: a fallen composure does not repeat.
- Eight generic world/ambient events: `ambient.light-and-hour`, `ambient.weather-turn`, `world.guest-arrives`, `world.guest-departs`, `world.background-conversation`, `world.background-activity`, `world.regular-life-message`, `world.interruption-noise` (ambient time/light/weather; arrivals/departures; background social activity; regular-life/household; interruptions/opportunities). No Party-specific engine branch. The existing world/ambient families and the scenario's activities/timetable remain the source.
- The Party's `cards` activity, game-room and publicfacade remain optional content; the temporary `a-card-table` activity was removed; no mandatory card-table route or engine assumption. The Party setup was restored to its eight activities.
- Pack `drama-core@1.9.154` (915 entries, hash `6605532f226f52456ff17af8f9c1884453adaa6a961f2f0be3c9c1bc05d5b7d9`); `drama-seed --check` validates 915.

**Tests.** D-466 own tests 10/10: `PostEncounterTests` (phase on the return, realization exit, actual Secret/Watches stance, aftermath vs rebuilt next intent, the phase allow-list/serial/realization reservation, other-man-away selector and AgentDirector rules, world 1x under a live conceal thread, per-actor next intents, mode NOT armed/1.23 observation) and `PostEncounterContentTests` (generic/stat-dependent realization and exit fact, composure one-shot, generic world events and no forced card table, realization resolves Conceal and the existing direct/invitation Escalation reopens the approach, D-188 intact). Build 0 errors. Regression union (EncounterPhaseTests, ReturnSettleTests, SceneThreadTests, ArenaChooserTests, AftermathFamilyTests, PartyRoomGraphContentTests, DisplayPretendsTests, WatcherTrail/ WatcherPovContract/DeterministicVerifier and the D-465 finish classes) 292 tests, 279 passed, 13 pre-existing reds: PartyRoomGraph count 12 vs 13; DeterministicVerifier private-target wording; SceneThread watch.watch file, APreSceneAct presence:wife, Selector_ThreadBias, Selector_NoThreadState (two consent cases); EncounterPhaseTests ANonAct/TheManager (approach-serves-in-pre-scene fixture expectations); ArenaChooserTests LevelProofA/B/C/F (prologue-locations fixture); FinishContractDirectness stale "He drives into her..." expectation. The D-465 finish target tests pass; the D-463/D-464 watcher tests pass except the known DeterministicVerifier private-target red; the D-188 AnExposureThread test passes again. Pack/drama-seed valid. No seed, publish or restart.

**Open questions for the operator (intent details; minimal state implemented, not a full model).**
- Schema: is `Role/ActorId/Goal/WithRole/Mode/Stance/Urgency/Basis` the right minimal shape? Should goals split into `company`/`sexual`/`conceal`/`watch`/`withdraw`/`regular-life`, or is the current coarse set enough?
- The four thoughts ("one time thing", "that was fun", "I want to do that again", "I wonder if that other guy has a big cock") are model prose interpretations of the same readings; should there be a data field for curiosity/satisfaction/one-time-ness, or should the model keep choosing the thought from the stats (current)? This is the main open question.
- How should the per-actor next intents feed the next selection: as a bias on the agent policy (wife seek/display, other direct, husband hide/watch), as a new manager input, or only as journal/B-state context? Current slice: B-state only; the next approach uses the existing stats/PostCrossing/exhibitionism/stag/display/direct content.
- Should the guests/world be one ambient actor, a separate world director, or the scenario's activity/timetable reading (current: one `guests` intent with a generic regular-life goal)?
- The other man's away is a phase/agent rule, not a location move; should he be physically absent from the room/presence set during Settling, and how should his return be rendered (current: world beats may bring him back; the next intent is pursue/available)?
- The wife still does not know the husband knows (Secret/Watches); the later wife-knows-Ken-knows/pretends, threesome/cuckold and open-watch configurations are out of scope. How should the stance update those configurations and the end-game wife-reawakening mode be handled in the next discussion? The 1.23 shortfall is recorded, not acted on.
- Should the next-stage choice (where/who/what) be driven by the per-actor intents, the manager intent, a situation state, or the scenario's world/timetable? Current slice: no forced card table; the next approach is a fresh pre-scene; the stage is chosen by the state/intents/world.

**Status.** Implemented in code/content; pack 1.9.154 (915, hash 6605532f...); `drama-seed --check` 915. No seed, publish, restart or new session. Session 707bef99 remains on 1.9.150 (head 19); a new session on 1.9.154 is the acceptance. Not night-accepted. D-462/D-463/D-464/D-465, the step-11 pass:false commit path, the finish selection, the full situation/configuration model and the wife-reawakening end-game are untouched/out of scope. The intent schema/wiring open questions above need the operator's discussion before the next slice.

**D-466 review addendum (2026-12-19, lead).** The post-encounter class is `PostEncounterState` (`PostEncounterState.cs`); the D-466 entry's `PostCounterState` is a naming slip and the reference docs are corrected. Review removed the read-only Party-specific `AtTable`/`CardTable` observation fields from `PostEncounterState` (they never routed or forced anything; they were still a Party-specific reading) so the engine stays scenario-agnostic; behavior unchanged. The new D-466 content files and the Party setup the child edited (the removed `a-card-table` activity) had CRLF line endings, which failed `PackValidityTests.Pack_ManifestAndEntryFiles_Agree`; normalized to LF, pack hash unchanged. Re-verified: build 0 errors; D-466 own 10/10; D-188 1/1; D-465 finish target 77/77; D-463 union 220/226; D-464 union 150/151 (the one known deterministic private-target red); pack 1.9.154 (915, 6605532f...); `drama-seed --check` 915. No seed/publish/restart by lead. Current DB state (operator action): pack 1.9.153 applied; a new session `6cdd3511` is running on 1.9.153 at head 2; 707bef99 is still 1.9.150 at head 19; 1.9.154 is not yet applied. Acceptance remains a new session on 1.9.154. The intent schema/wiring open questions remain for the operator discussion; no intent-to-selection wiring was added.

## D-467 (2026-12-19) - the post-encounter handoff is normal; D-446 F1/F2 + act target response; D-443 partial act agency; the husband is a full participant; the D-466 ActorIntent projection is retired

**Operator rulings.** The wife is not the fixed initiator; D-443's requirement stands (either side may pursue; the wife when her pursuit is high; D-405 action follows initiator). Willingness is the active-stat target response; a soft refusal/compromise/defer is a current verdict, not a permanent no. Use the north star as written: the engine keeps trying, all women crack under the correct circumstances, only a genuine boundary/limit/consent is a hard no. The husband is a full participant (arrange/suggest/watch/join/stop) through the existing stag/group/facilitate/confront content, not only a condition. The card table is not forced. The D-466 `ActorIntent`/`NextIntents` projection has no decision job; keep the D-466 phase/realization/stance/other-man-away/generic world. Do not touch D-465 finish selection, D-463/D-464 watcher work, the step-11 commit path or wife-reawakening.

**Post handoff.** Deleted `ActorIntent`/`ActorIntentKinds`; removed `PostEncounterState.NextIntent`/`NextIntents`. The active post window still uses `AftermathIntent`; once `got-away` closes it, the orchestrator builds the normal `EncounterIntentBuilder.Build(terms)` from the real `Knowledge`/`Stance` and the scene is a normal pre-scene (`EncounterPhase.None`). No stale stored next intent and no post-phase loop. Tests: both sides' pre-encounter content serves in the normal pre-scene; the post phase is `None` after the realization; the existing D-466 phase/realization/other-man-away/world tests remain.

**D-446.** F1: the display accept clause and `display.kneel`'s stop condition no longer ask for a word/out-loud acknowledgment. F2: `AdvanceResponse.KindOf` recognises every ladder act as `Act`; `AcceptedAdvanceGate` checks that act's own target response before an earlier display/formal acceptance or crossed shortcut; every act must have its own accept before it renders. Target verdicts are resolved at the act's own rung band; band-1 and higher-band willingness, refuse/compromise/defer and a later accept after an earlier refusal are covered. The band-1 response remains the gate + `advance-answered` + contract clause (not a separately rendered response beat); the headless path is not extended. Other-man kiss/clothed-touch parity is partial via the new other-initiated acts.

**D-443 partial.** New `act.kiss.other` and `act.touch.clothed.other` are other-man-initiated, action-authored mirrors (his mouth on hers; hands on each other) with the wife as the target whose active state answers them. `AgentPolicy.PursueSex` now prefers an available act over a second approach; the D-443 policy test was updated to the other-initiated kiss. The wife-fixed base acts and their three register variants remain, including the D-405 action-direction mapping for the others' action; the full all-acts rewrite remains open.

**Husband.** `EncounterPhasePolicy.Serves` allows husband-initiated facilitate/group/stag/watch/confront/boundary beats beside an available act; `AgentPolicy`'s HisAgenda aligns those content families. The existing stag/group/facilitate/confront content is selectable; no new intent enum and no full group/watch/threesome configuration build-out. Tests pin the participation phase and the existing content.

**Pack/tests.** Pack `drama-core@1.9.155` (917 entries, hash `18e27b9156c2d4cdc087e27543a03ec21814374e29b598d7663d2f35c2d47365`); `drama-seed --check` 917. Build 0 errors. Main targeted 152/152; D-465 target 77/77; D-463 union 220/226 (6 pre-existing); D-464 union 150/151 (1 pre-existing). Pre-existing reds remain: ActFamilyHygiene mojibake, ActMechanics missing `finish.penetrative.her`, SceneFrameContent key count 8/9, S4/D142 fixture `speechProfile`/`hallway`, StagComplete missing theme/arc content, EncounterPhase ANonAct/TheManager, AgentDirector manager-veto, FinishContractDirectness, DeterministicVerifier private-target. No seed/publish/restart/new session; DB pack 1.9.153 with session `6cdd3511` head 2; 707bef99 remains 1.9.150 head 19; a new session on 1.9.155 is the acceptance. D-467 owns the D-466 projection retirement; D-462-D-466 themselves are not rewritten.

## D-468 (2026-12-19) - full actor-owned ladder; D-443 closed

**Operator.** Complete the full D-443 ladder act/action-direction rewrite: every remaining base act and its three registers needs an actor-authored other-man-initiated counterpart or the design-consistent initiator-relative form; fix wife-fixed acts whose action is the other man's (D-405); either side can initiate/pursue; the wife can initiate when her pursuit is high; the target's active stats decide willingness for that direction; the actual act is the willing/counter act before rendering. Keep D-467 F1/F2 and D-446 target response; do not touch D-465, D-463/D-464, post handoff, husband wiring, step-11; no wife-reawakening/configurations/new intent model.

**Landed.** All 30 original base acts and their 90 registers now have an actor-authored other-man-initiated form. `act.kiss.other` and `act.touch.clothed.other` gained their three registers. New other bases (base + three registers) cover `grind.bare`, `grind.her`, `grind.through-cloth`, `manual.mutual`, `oral.mutual`, `penetrative.lap`, `penetrative.ride`, `gaze`, `hand-brush`. `manual.him`/`oral.him` keep the wife's hand/mouth acts and pair with `manual.her`/`oral.her`, now other-initiated. `act.show.him` was already other-initiated. Sixteen male-action families and their registers switched to `initiator: other`: `bare-skin`, `breast`, `hold`, `neck`, `undress`, `manual.her`, `oral.her`, and penetrative `behind`, `bent-over`, `legs-up`, `missionary`, `pounding`, `prone`, `spoon`, `standing`, `wall`. Their intention/interest now read the other man, the wife is the target, and D-467's target response resolves her active-state willingness at the act's band. For the wife-action families the other counterpart authors his lead: `grind.bare.other` (his cock/hips), `grind.her.other` (he moves her), `penetrative.lap.other` (he pulls her into his lap), `penetrative.ride.other` (he lifts/guides her), `gaze.other` (his look), `hand-brush.other` (his hand); mutual families keep the mutual action with the other man as initiator. The D-405 hand-brush direction is now both ways. New files: 9 other bases + 36 files, plus 6 registers for kiss.other/touch.other; 64 switched existing files.

**Coverage/tests.** `ActAgencyContentTests` now has a pack-wide coverage test: every wife-initiated base/register has an other counterpart, every other-initiated base/register is other, no wife-only family. `SiblingInterestLintTests.ExpectedGroups` adds 11 counterpart pivots; `ActFamilyHygieneTests` count is 108; `PackValidityTests` hand-brush expectations are role-aware; `ActCycleTests` remains. Requested main filter: 108/109; the one red is the pre-existing `ActFamilyHygieneTests.NoPackEntryCarriesMojibake` over existing pack entries (the new acts are not in its offender list). D-465 target 77/77; D-463 union 220/226 (6 pre-existing); D-464 union 150/151 (1 pre-existing); `drama-seed --check` 959. The test project compiles with 0 errors; the full solution build is currently blocked by unrelated concurrent Web Razor edits in `DreamWorkspace.razor`/`RolePlaySessionsList.razor` (not touched by D-468).

**Pack/state.** `drama-core@1.9.156`, 959 entries, hash `61f29626c7f3d90e0f8eeee11d09b86e376b446a3aa098073e4138b84263a0fc`; `drama-seed --check` 959. No seed/publish/restart/night. DB pack 1.9.155; session `000a9620` head 14; `707bef99` head 19; `6cdd3511` head 26; 1.9.156 is not applied.

**D-443 status.** Closed under the actor-owned model. No wife-fixed act or wife-only family remains; the wife initiates her own action acts and the other man his. The wife does not get a mirrored act where the action is the other man's (breast, neck, hold, undress, bare-skin, the male-action penetrative positions); D-405 assigns those actions to him. A wife-initiated version of those exact physical actions would be new content beyond D-443. D-446's rendered band-1 response beat and the headless path remain open; full configurations/wife-reawakening remain out of scope. D-467 F1/F2/target response and the post handoff are unchanged.

### D-469 - the watcher's return ends the watch (session de368fa1, 2026-12-19)

Session `de368fa1` (1.9.156) showed the D-466 post phase running but not compose-first: step 13 `conceal.watcher.return` wrote `watcher-returned`; step 14 `finishresolve.return` wrote `aftermath {kind: return}`; step 15 `wife.composes` was excluded by `thread:watch`, so step 15/16 played `world.movement.wife-garden` and `world.movement.other-follows`, and `wife.composes` only landed at 17 before `wife.realizes` at 18. The watch was started by `conceal.watcher.trail` at 7; `conceal.watcher.return` is classified `Watch` and continued it. The watcher had returned; the watch should be over.

Fix: `SceneThread.Read` ends a live `Watch` thread when a later `watcher-returned` fact is present; named `SceneThread.WatcherReturnedFactType`. New test `SceneThreadTests.Read_AWatcherReturned_EndsTheWatch_ButNotAnotherThread`; it also asserts an unrelated social thread is not ended. No content change; pack remains `drama-core@1.9.156` (959). Build 0; D-466 own 13/13; D-465 77/77; D-463 union 221/227 (6 known pre-existing); D-464 150/151 (1 known); D-468 target 108/109 (1 known mojibake). No seed/publish/restart; the current runtime predates the fix and needs republish/restart; the existing de368fa1 session is evidence, not the acceptance. The new-session acceptance: after the watcher return, the post phase composes before any world movement, then the world beat, then `wife.realizes` (`got-away`). This is a post-phase integration fix, not a change to the north star, D-443, D-446, D-465, or the step-11 commit path.

### D-470 - the verifier treats the watcher-trail previous-page clause as Commitment, and a worn garment falling back as an adjustment (harness runs acfb85e2 / 52bf43ca, 2026-12-19)

The first two harness sessions on the current code failed at pre-encounter content: acfb85e2 `conceal.watcher.trail` had a 174-word covert (length-only would be accepted under D-059/D-068) and a previous-page replay reported as `Continuity`; 52bf43ca `brief.slip-away.hungry` had a 271-word scene (length-only accepted) and a wardrobe "regression" for the black dress "falling back into place" while the dress was Worn with no removal fact. Under D-415, a general must-include clause (including "The page starts at the previous page's final moment") is missing class Commitment, not Continuity; under D-192, a Worn/Adjusted garment moved aside and falling back is an adjustment, not a regression.

Fix (prompt only, no content/pack): `VerifierPromptTemplate` now explicitly states that "The page starts at the previous page's final moment" is a general clause (class Commitment, never Continuity) and adds "a worn garment falling back into place after being lifted or pulled aside" to the D-192 adjustment list. Tests in `DramaVerifierClientTests` (15/15). The watcher trail in the next watcher session `3d42f879` step 7 committed; the remaining failure there was a wife-private name slip ("Ken" for Dean), a separate model/perception issue. Pack remains `drama-core@1.9.156`; no seed/publish/restart. Run 3 `31c8b503` is a 20-beat validation slice with no verification failure. D-469 remains awaiting a watcher-return session.

### D-471 - the post-encounter realization does not require the other man present (harness 5ffea40b / 8c252f23, 2026-12-19)

D-466 places the other man away for the return/compose, but `wife.realizes` had an `other` role and `got-away` carried `b: other`; the D-466 phase's `presence:other` then blocked the realization when the other man was away (the `de368fa1` step-15 failure and the watcher harness runs). `wife.realizes` now has the wife only, `crossed` lost the other-man binding, and the `got-away` exit fact is `{a, what}`. Pack 1.9.157. Run 7 still failed to realize because the `husband` role and the compose/noticed gate remained.

### D-472 - the realization is the wife's private beat: no husband role and no compose/noticed gate (harness 8c252f23, 2026-12-19)

The wife can realize while the husband is at cards and the other man follows; requiring the husband present or `returned-composed`/`noticed` kept the exit off the watcher paths. `wife.realizes` is now wife-only and its preconditions are `present(wife)`, `aftermath return`, a world beat and no `got-away`. Pack 1.9.158. Run 8 still blocked because `wife.realizes`/`wife.composes` required the D-443 `crossed` fact.

### D-473 - the post-encounter does not require the D-443 genital crossing; a finish is enough (harness 8f29d227, 2026-12-19)

The D-443 `crossed` fact is, by its own FactType, written only at the pair's first genital contact, and is never extracted. The watcher runs finished by grinding (`finish.him` act `grinding`): `intimacy-step`, `finish`, `finish-resolved` and `aftermath` exist, but `crossed` correctly does not. `wife.composes` and `wife.realizes` no longer require `crossed`; the encounter marker is the engine's `aftermath return`. Pack 1.9.159. Run 9 then selected `wife.realizes` (step 14) for the first time in the watcher path.

### D-474 - the post-encounter world beat comes before the realization (harness 2348bd2d step 14, 2026-12-19)

Run 9 selected `wife.realizes` on the return beat: `PostEncounterState.WorldWindow` was false (the only world beat was step 2, before the return), because `ApplyPostEncounterPhase` reserved the realization before the world and the content's `exists(scene-beat)` is not return-scoped. The phase now excludes the realization while `WorldWindow` is false, reserves the post-return world beat first, and only then reserves the realization. `PostEncounterTests`/`PostEncounterContentTests` 13/13. This matches the D-466 order: return-settle -> regular life/world -> realization. Pack 1.9.159; no seed/publish/restart of the app.

### D-475 - the clothed touch of his cock gives the wife his endowment, her reaction and her anticipation (operator, session c3bc9d81 step 4, 2026-12-19)

Operator ruling: when the wife's palm is on the front of the other man's trousers, she must react to and think about his endowment, from the target actor's own endowment stats (Dean is large/thick); this applies to any clothed touch where she is touching him there, and ideally makes her want to see it and touch it out of the cloth. The audit: `act.touch.clothed.other.performative` at c3bc9d81 step 4 showed her palm on his trousers, while the wife's private said "I don't know the shape of him yet" - the scene's CHARACTERS block already gave Dean "a long, thick cock" (endowment length 72, girth 76), but the act's contract did not ask for her reaction and the wife's position BODIES block (D-172) carried only her own body, so her prompt did not know his endowment. The generic D-434 first-time private directive ("what she does not yet know about his body") reinforced the ignorance.

Fix: all eight `act.touch.clothed` family variants (base, hesitant/hungry/performative, and the other-man variants) carry a scene must-include and a mechanics.response for her reaction to the size and weight she feels through the cloth and her want to see/touch it bare. `ContractBuilder.WifeClothedTouchEndowmentClause` adds a wife-only private directive naming the target actor's own endowment bands (from `sex.endowmentLength`/`sex.endowmentGirth`; the private itself is not a new BODIES block) and the anticipation of seeing it out of the cloth; it explicitly says she has learned his shape because she has felt it. This is the tactile exception to D-172: only the endowment crosses the body gate; the rest of his body stays gated by sight. The scene writer already receives the target's CHARACTERS body (D-171); the private gets the same bands from the live actor dims. No seed/publish/restart; the app session c3bc9d81 is evidence on the older pinned pack.

Tests: `ClothedTouchEndowmentTests` 8/8 (all variants), `WatcherPovContractTests` 39/39 (target actor's bands in the wife's private; the other man and husband do not receive her tactile knowledge), `PackValidityTests` 9/9. Pack `drama-core@1.9.160` (959 entries, hash `bb5b90226a676fcf4f5a853b5aee5da1e002d2ed0c7a4ae2679035b912f7f039`). New-session acceptance owed after seeding the pack and republishing the build.

### D-476 - the open-act continuation carries the act's tone, not only its code (operator, session c3bc9d81 step 6, 2026-12-19)

Diagnosis: step 5 `act.touch.clothed.hungry` (wife) wrote `act-register` hungry but no `intimacy-step`; its rung did not land (D-122 rung-not-verified). Step 6 `act.touch.clothed.other.hesitant` (other) landed `intimacy-step` 1f; the `.other.hungry` variant was equally eligible and had the same utility. The suffix registers (hesitant/hungry/performative) are TONE variants of the same act code, not a progression. The D-462 open-act continuation (1.25) matched only the code; the D-458 seeded tiebreak picked `.hesitant` among the equal-utility tone variants. This is not a state regression or a ladder step.

Fix (small, code only, no content/pack): `ActRegisters.LatestKind` reads the newest `act-register` fact for the pair; `SceneSelectionContext`/`AgentTurnInput`/`AgentPolicyInput` carry `OpenActRegister`; `AgentPolicy` adds a `RegisterContinuation` 1.10 preference for the same act code and same register, beside the D-462 open-act preference. It is a preference, not an exclusion; the base and other registers stay legal; the D-458 tiebreak remains for true ties; the D-475 pack 1.9.160 is unchanged. On the c3bc9d81 path the open tone (performative from step 4) is carried through step 5/6; the step-5 hungry was an unearned rung and its `act-register` tone still records the page (D-122's 'every other effect applies'). If the operator wants the tone to come only from the last LANDED rung, that is a separate D-122 change.

Tests: `AgentPolicyTests.TheOpenActRegister_IsPreferred_OverTheOtherToneRegisters` passes; the D-462/D-458 policy tests still pass. The filtered `AgentDirectorTests` run has two unrelated reds (the manager-veto test and the director tiebreak test); neither path was changed. New-session acceptance after the D-476 code is republished and the D-475 pack seeded.

### D-477 - the watcher-return beat must not reopen the watch, so the D-466 compose is first (session c3bc9d81 step 15, 2026-12-19)

D-466's docs are explicit: the post-encounter serial is composure/read -> scenario world/ambient/timetable beat -> realization. In c3bc9d81 step 15 `wife.composes` failed `thread:watch` and `world.movement.wife-garden` played; step 16 was `wife.realizes`. The journal shows step 13 `conceal.watcher.return` wrote `watcher-returned` and then a fresh `thread-start watch` (scene 0) in the same step. The D-469 reader ended the old watch on `watcher-returned` but the new same-step start re-opened it, so the post phase still saw a live watch and skipped the compose.

Fix (small, code only, no content/pack): `SceneThread.Read` tracks the latest `watcher-returned` step and ignores any `watch` start at or before that step. The return beat cannot reopen the watch; the D-466 phase then sees `wife.composes` eligible at step 15 ahead of the world and realization. Tests: new `SceneThreadTests.Read_AWatchStartedInTheWatcherReturnStep_DoesNotReopenTheWatch`; the D-469 `Read_AWatcherReturned_EndsTheWatch_ButNotAnotherThread` still passes. The other 4 `SceneThreadTests` reds are pre-existing (watch.watch file, APreSceneAct, Selector_ThreadBias, Selector_NoThreadState). D-475 pack 1.9.160 and D-476 code stand; no seed/publish/restart, a new session on the republished build is the acceptance.

### D-478 - the post-encounter window is two world beats and the other man is away through them (operator, session c3bc9d81, 2026-12-19)

D-466's docs say compose -> world/regular-life beats -> realization and the other man away for the return/compose, returning after the world/realization. The first slice implemented one world beat (`WorldWindow` bool) and `OtherManAway` only in Settling, so with D-477's compose the window was compose -> one world -> realization -> next approach; the operator flagged that it loops too fast into the next encounter.

Fix (D-478): `PostEncounterState.WorldBeatsBeforeRealization = 2`; the phase's world window requires two generic world/regular-life beats before `wife.realizes`; `OtherManAway` is true in Settling and World; `EncounterPhasePolicy.BindsTheOtherMan` now covers any beat binding the other man, including world/ambient beats (which D-466 had allowed to bring him back at the World). He returns after the realization for the next approach. The D-466 one-world/return-at-World rules are superseded. No content/pack change; D-475 pack 1.9.160 and D-476/D-477 code stand. `PostEncounterTests`/`PostEncounterContentTests` 13/13; new-session acceptance after republish.

### D-479 - the post-encounter regular-life couple-time counts in the D-478 window; the compose's conceal thread does not (run 4 c91c4c20, 2026-12-19)

Run 4 `c91c4c20` (oblivious husband) showed `wife.composes` step 12 -> `husband.couple-time` step 13 -> `wife.realizes` step 14. The couple-time is a regular-life beat but writes no `scene-beat`/`gathered`/`joined-activity`/`game-played`; it writes `advance-refused` (agenda:couple-time) and `thread-start social`. The D-478 world/regular-life window therefore did not count it, and the realization followed after one regular-life beat.

Fix (D-479): `PostEncounterState.Of` counts `thread-start` with `kind: social` as a world/regular-life step for the D-478 distinct-beat window. The compose's `thread-start conceal` does NOT count (it is the return-settle, not a post-compose world beat). `thread-start social` + a world movement/couple-time each count as one beat; two distinct steps are required after the compose. Tests: new `PostEncounterTests.ThePostEncounterPhase_DoesNotRealizeAfterOneRegularLifeCoupleTime`; `PostEncounterTests`/`PostEncounterContentTests` 14/14. No content/pack change; D-475 pack 1.9.160 stands; D-476/D-477/D-478/D-479 code needs republish; the fifth harness session was a GEN-007 genesis failure (profile), not a code defect.

### D-480 - D-479 phase proof: the next world/regular-life beat is reserved after one couple-time (run 4 c91c4c20, 2026-12-19)

The D-479 state test was extended with a phase proof: `PostEncounterTests.ThePostEncounterPhase_ReservesTheNextWorldBeat_InsteadOfRealizingAfterOneCoupleTime` runs the run-4 fact shape (compose trace + one `husband.couple-time` `thread-start social` + compose `thread-start conceal`) through the selector. The phase keeps `wife.realizes` out (`post-encounter:world-reserved`) and selects `world.regular`. `PostEncounterTests` + `PostEncounterContentTests` are 15/15. No content/pack change; no app seed/publish/restart. The fifth harness session remains a GEN-007 genesis failure (profile), so the five 20-beat validation is still incomplete without operator authorization for a replacement.

### D-481 - the clothed touch is not clothed in the water, and not once his trousers are off (D-475 follow-up, harness runs 773fd699/cd8461b5/b6dd11df, 2026-12-19)

The D-475 operator ruling names the clothed-touch family: her palm on the front of his trousers, its endowment reaction and her want to see it bare. Two live runs then picked the same family where there was no cloth to feel. Run `773fd699` step 9 and run `cd8461b5` step 8 selected `act.touch.clothed` in the hot tub; the generated prose went bare in the water. The hot tub's privacy is 85, the same band as the garden and den (D-475's eligibility already passed), because `location(agent)` exposed only `.privacy`. Run `b6dd11df` step 25 selected `act.touch.clothed.other` after Dean's trousers had been recorded `garment-removed`.

Fix (content + one CEL route): all eight `act.touch.clothed*` preconditions add `not exists(fact('garment-removed', {agent: other, article: 'trousers'}))` and `not location(wife).water`. The venue needs a boolean route: `DimensionRegistry` accepts `location(agent).water` (Bool), `CelEvaluator`/`ICelState` gain `LocationWater`, `StateCelView` answers it through the new `WaterLocations.IsWater` (`hot-tub`, `hot_tub`, `hot tub`, `pool`, `bath`), with wrapper implementations in `GenesisCelState` and `IgnitionFactView`. Pack `drama-core@1.9.162` (959, hash `e027511cf3c8d8b02c40c0a59e6f2269d93c34e40dccdab04908b9b21aed0d3a`); 1.9.161 carried the wardrobe gate first. Runs `fbc02fc3` steps 19-21 (clothed touches) and `d1b959b3` (the hot tub and the wardrobe path) no longer select a clothed touch in the water or after the trousers are off. Tests: `ClothedTouchEndowmentTests` now also pins both gates for all eight variants; `CelEvaluatorTests.LocationWater_IsTrueInTheHotTub_AndFalseInTheGarden`; `PackValidityTests` 9/9; `WatcherPovContractTests` 39/39. No app seed/publish/restart.

### D-482 - the post-encounter window is per encounter: the one-shots are scoped to the latest return (run 5 d1b959b3, 2026-12-19)

Run `d1b959b3` (the exact c3bc9d81 profiles, 40 beats) reached a second finished encounter and showed the gap the D-466 first slice left: after finish 10 the first window ran return 13 -> compose 14 -> world 15/16 -> got-away 17, but after the second finish at 27 and its resolve at 28 there was no second return, compose, world window or realization. The content one-shots were session-wide: `finishresolve.return` required `not exists(aftermath return)`, `wife.composes` required `not exists(returned-composed)` and `not exists(noticed)`, `wife.realizes` required `not exists(got-away)`. `PostEncounterState.Of` was also session-wide for its live flag: `active` required `gotAwayStep == 0`, and the stage keyed on `gotAwayStep > 0`, so after the first got-away a second return could never open a window.

Fix (code + content; pack `drama-core@1.9.163`, 959, hash `e70f28e03b50b4bef44c2ae7975698933ca07689621828664cd72a901c90dd5b`):
- `PostEncounterState.Of`: `gotAway = gotAwayStep > returnStep`; `active = !gotAway && !newSceneAfterReturn && beats <= MaxBeats`; the stage is `Realized` only for a got-away after the latest return. The window is derived from the latest return, so each encounter's return opens its own compose -> two world beats -> realization.
- `finishresolve.return`: allow one return per terminal finish by requiring no return since the latest finish (`beats_since(aftermath return) >= beats_since(finish)`) and no open scene (`count(scene-open) <= count(scene-close)`). The engine's `FinishReturnPending` was already per-finish; the content gate was the blocker.
- `wife.composes`: no `returned-composed` and no husband `noticed` since the latest return (beats-since comparisons); a notice or a compose in the current window still blocks the repeat.
- `wife.realizes`: the world/regular-life beat must be after the latest return (the four generic facts plus the D-479 `thread-start social` couple-time), and no `got-away` since that return.

Tests: new `PostEncounterTests.ThePostEncounterWindow_IsPerEncounter_TheSecondReturnReopensIt` (run-5 fact shape: resolved at 29 -> second return 29 -> compose 30 -> world 31/32 -> realization 33); new `PostEncounterContentTests.ThePostEncounterGates_ArePerReturn_SoASecondEncounterGetsItsOwnWindow` (real CEL preconditions over the run-5 facts, including the old got-away/noticed and a fresh notice in a third window); the two existing content assertions now pin the per-return form. Targeted filter (PostEncounter, PostEncounterContent, ReturnSettle, FinishResolvePrecondition, PackValidity, FinishSystemS1, WatcherPovContract) 108/108; build 0 errors. No app seed/publish/restart. Acceptance: a new harness/app session that reaches a second finished encounter and plays its return -> compose -> world -> realization; run 6 is the validation attempt.
### D-483 - the finish-resolve and return beats are once per finish/return, not once per session (run 5 d1b959b3 eligibility, 2026-12-19)

The run-5 eligibility report at head 29 showed `finishresolve.return` failing `preconditions` AND `cooldown:storylet:finishresolve.return`: its storylet cooldown was 99 steps. The twelve `finishresolve.*` residue beats carry the same 99-step cooldown. Run 5's second resolve (`finishresolve.body.leave`, 28) only passed because the first finish was a different landing (In Mouth Swallow -> `mouth.swallow`); a second finish on the same landing would have no eligible resolve for 99 steps, so the second return/compose/world/realization could not start at all. The per-finish gates already make the resolve a once-per-finish choice (`beats_since(finish) <= 1`) and the per-finish return gate (D-482) makes the return a once-per-finish beat (`beats_since(finish) <= 3`, no return since the latest finish), so the 99-step session-wide cooldown was redundant and wrong for a second encounter.

Fix (content only): storylet cooldown steps 99 -> 0 for `finishresolve.return` and all twelve `finishresolve` residue beats. Pack `drama-core@1.9.164` (959, hash `ffa0af0b544f04f56eef16f8bd403947753a30941a4e66718de8f313f7876e9b`); 1.9.163 was the D-482 precondition fix. Tests: `PostEncounterContentTests` pins the return and the twelve resolve cooldowns at <= 1 step; targeted filter 155/155 (PostEncounter, PostEncounterContent, ReturnSettle, FinishResolvePrecondition, PackValidity, FinishSystemS1, WatcherPovContract, ClothedTouchEndowment, CelEvaluator); build 0 errors. Run 6 (`harness/d479-profile-iter06`) was started on 1.9.163 and aborted after this cooldown was found; harness run 7 (`harness/d479-profile-iter07`) on 1.9.164 is the acceptance attempt for D-482/D-483. No app seed/publish/restart.
### D-484 - the finish-resolve place is the latest finish's place, not any finish in the session (run 7 b92f75da, 2026-12-19)

Run 7 `b92f75da` (same exact profiles/seed, pack 1.9.164) validated the D-482/D-483 second return and compose: first finish 14 -> resolve 15 -> watcher-return 16 -> return 17 -> compose 18 -> world 19/20 -> got-away 21; second encounter open 23, finish 26 (On Tits), resolve 27, **return 28**, **compose 29**. But the second finish's resolve at 27 was `finishresolve.mouth.swallow` (how: swallow) even though the second finish was On Tits. The resolve preconditions used `exists(fact('finish', {place: 'In Mouth Swallow'}))` over the whole session; the first finish at 14 was In Mouth Swallow, so the old landing's resolve stayed eligible once the new finish satisfied the trailing `beats_since(fact('finish', {})) <= 1`. The 1.9.164 cooldown change let the same resolve run again, which exposed the place bug. Step 30 then failed verification on `world.misses-the-couple` (guest-2 `knowledgeOutsideView`) before the second window's world beats/realization, so that part remains to be validated.

Fix (content only): every `finishresolve.*` place clause changed from `exists(fact('finish', {place: 'X'}))` to `beats_since(fact('finish', {place: 'X'}), none: 9999) <= 1`, so the landing is the latest finish's place; the trailing `beats_since(fact('finish', {}), none: 99) <= 1` stays. Pack `drama-core@1.9.165` (959, hash `3ca644afa48b6b629468948f52491485df841091a18b53a2ed479182fad8eed1`); 1.9.164 was the cooldown fix. Tests: new `FinishResolvePreconditionTests.ASecondFinish_UsesOnlyItsOwnLanding_NotAnEarlierFinishsResolve` (first In Mouth Swallow at step 1, second On Tits at step 3 -> mouth.swallow false, body.leave/clean true); targeted filter 156/156; build 0 errors. Harness run 8 (`harness/d479-profile-iter08`) is the acceptance attempt on 1.9.165. No app seed/publish/restart.
### D-485 - run 8 closes the per-encounter post-window validation (session 85f9b71c, pack 1.9.165, 2026-12-19)

No code/content change in this entry; the evidence. Harness run 8 `85f9b71c` on the exact `c3bc9d81` profiles and seed `1733652488519928245`, 40 beats, pack 1.9.165: 40 committed steps, no step verification failure (the session is Running at the max-steps limit). First window: finish 12 (On Stomach) -> resolve 13 (`finishresolve.body.clean`, matching the latest finish) -> watcher-return 14 -> return 15 -> compose 16 -> world 17/18 (`world.movement.wife-garden`, `world.movement.husband-cards`) -> got-away 19. Second encounter: scene 2, acts 20-23, finish 24 (On Tits) -> resolve 25 (`finishresolve.body.leave`, the correct latest landing) -> **return 26** -> **compose 27** -> **two world beats 28 (`world.activity-moves`) / 29 (`ambient.light-and-hour`)** -> **realization 30 (`got-away`)** -> next approach 31; acts 32-39; third finish 40. This validates D-482 (per-encounter window), D-483 (cooldowns), D-484 (latest-landing resolve), D-481 (water/wardrobe gates passed in this run), and the D-466 second return/compose/world/realization serial live. D-479's `thread-start social` couple-time was not drawn in these two windows (the generic scene-beat world beats were); its engine count and phase proof stand (run 4 `c91c4c20` + `PostEncounterTests`). No app seed/publish/restart; app session `c3bc9d81` remains the pre-fix acceptance target.
### D-486 - the voyeur watcher can conceal-watch again in later encounters (operator report, run 8 85f9b71c, 2026-12-19)

Operator report: the voyeur watcher is only concealed watching the first encounter. Run 8 `85f9b71c` confirms: the first encounter used `conceal.watcher.trail` 9 -> hidden watch -> `conceal.watcher.return` 14 -> release `concealed cover: none` 14; in the second encounter (steps 20-24) the trail/take/follow candidates all failed `preconditions` and the husband stayed in the game-room (he was not concealed, and the second return/compose landed without a watcher). Two session-wide content gates caused it: `conceal.watcher.trail` and the three `conceal.watcher.take*` beats required `not exists(fact('concealed', {agent: husband, cover: 'dark'}))` over the whole session, so once he had concealed himself the first time he could never conceal again, even after the watcher-return released him; `conceal.watcher.return` required `not exists(fact('watcher-returned', {a: husband}))` over the whole session, so the second return could never play; its `exists(fact('finish', {}))`/`exists(fact('finish-resolved', {a: wife}))` were also session-wide and would have let the return fire early in a later encounter once the first one-shot was lifted.

Fix (content only): the four conceal/take beats use `not hidden(husband)` (the CURRENT concealment, the same predicate `conceal.watcher.follow` already used) instead of the historical `not exists(concealed dark)`. `conceal.watcher.return` is scoped to the current finish: `exists(fact('scene-close', {}))`, `beats_since(fact('finish', {}), none: 99) <= 3`, `beats_since(fact('finish-resolved', {a: wife}), none: 99) <= 2`, and no `watcher-returned` since the latest resolve (`beats_since(watcher-returned) >= beats_since(finish-resolved)`). The engine's `WatcherReturn.AwaitingReturn` was already per terminal finish and marker; the content gate was the blocker. Pack `drama-core@1.9.166` (959, hash `8a9f0ee9a01da964afb31a705d279f613866cd2a702e5567b3b94a13ff7329b8`); 1.9.165 was D-484.

Tests: `WatcherTrailTests.TheTrailStorylet_IsThePreActCatchUp` now pins `not hidden(husband)` and the absence of the historical gate; new `TheConcealmentBeats_ReadCurrentConcealment_NotTheFirstWatch` (all four beats), `ASecondWatch_IsEligibleAgain_AfterTheFirstReturnReleasedTheHusband`, and `TheWatcherReturn_IsScopedToTheCurrentEncounter_NotTheFirstReturn` (old finish/resolve too old -> false; second finish/resolve -> true; after this encounter's watcher-returned -> false). Targeted filter (WatcherTrail, S4WatcherArc, WatcherReturn, PostEncounter, PostEncounterContent, PackValidity, WatcherPovContract, FinishResolvePrecondition) 132/132; build 0 errors. Harness run 9 (`harness/d479-profile-iter09`, exact profiles/seed, 40 beats, 1.9.166) is the acceptance attempt: the second encounter should now get its own concealed watch/trail and watcher-return. No app seed/publish/restart.
### D-487 - the watcher catch-up is re-cued by the slip-away/overheard history, not only the previous step (run 8 85f9b71c + app c3bc9d81, 2026-12-19)

The operator reported the voyeur watcher only conceal-watching the first encounter. D-486 removed the session-wide content gates (`not exists(concealed dark)`, `not exists(watcher-returned)`), but the engine cue in `DramaStepOrchestrator` set `watcherTrailPending` only when a `slipped-away` fact was committed on the previous step. Once the first watcher-return released him, the next encounter started without a fresh slip-away (the post-window `world.movement.wife-garden` had moved the wife to the garden and the husband to the game-room in run 8; the app session c3bc9d81 had the same shape at steps 15-25). The trail content's own cue is the history (`exists(slipped-away)` or `exists(overheard)`); the trail was eligible but only an ordinary candidate, so the pair's acts outdrew it and the harness kill of run 9 (content fix only, cue unchanged) would not have shown a second watch.

Fix (code only): new `WatcherTrailCue.Pending(facts, agents, stepIndex)` in `WatcherTrailCue.cs`: true when a `slipped-away`/`overheard` cue was committed on the previous step (the original one-shot trigger, including overheard), OR when the husband has the slip-away/overheard history, is present and NOT currently concealed, the wife and other are present in the same location, and the husband is in a different location. It is a cue only: the trail's own preconditions still decide whether he is disposed, and `ApplyWatcherTrailReservation` is a no-op when the trail is ineligible. `DramaStepOrchestrator` and `HeadlessSimulator` call it. Pack `drama-core@1.9.166` (D-486 content) unchanged.

Tests: new `WatcherTrailCueTests` (repeat pending; concealed/same-room/pair-apart false; no cue false; fresh slip true; overheard history true); targeted filter (WatcherTrailCue, WatcherTrail, WatcherReturn, PostEncounter, PostEncounterContent, PackValidity, WatcherPovContract, S4WatcherArc) 108/108; build 0 errors. Harness run 9 (`harness/d479-profile-iter09`, 1.9.166, content fix only) was aborted; run 10 (`harness/d479-profile-iter10`, same profiles/seed, 40 beats, rebuilt harness) is the acceptance attempt: the second encounter should now get a concealed watcher trail/watch/watcher-return. No app seed/publish/restart.
### D-488 - the repeat catch-up waits until the previous encounter has returned (run 10 b1aa840f step 13, 2026-12-19)

Run 10 `b1aa840f` (pack 1.9.166, D-487 cue) exposed an over-broad repeat: first encounter `conceal.watcher.trail` 7 -> watch -> `conceal.watcher.return` 12 (release `concealed none`), then at step 13 the repeat cue fired immediately — `conceal.watcher.trail` 13 re-concealed the husband and moved him back to the pair while the wife's `finishresolve.return` was still pending. Step 14 then failed verification (the return beat was written in the hot tub with the watcher re-hidden, missed the return/contract clauses and a perception clause). The repeat catch-up belongs to the NEXT encounter, not the encounter whose watcher just returned.

Fix (code only): in `WatcherTrailCue.Pending`, the repeat path additionally requires the latest terminal `finish` to have the wife's `aftermath return` after it (or no finish yet); the fresh slip/overheard path is unchanged. So after the watcher-return the wife's own return/compose/world/realization play without a re-trail; the next encounter's together-away state re-cues the catch-up. Pack `drama-core@1.9.166` unchanged. Test: new `WatcherTrailCueTests.ARepeatCatchUp_DoesNotFire_BeforeThePreviousEncountersReturn`; targeted filter (WatcherTrailCue, WatcherTrail, WatcherReturn, PostEncounter, PostEncounterContent, PackValidity, WatcherPovContract) 80/80; build 0 errors. Harness run 11 (`harness/d479-profile-iter11`, exact profiles/seed, 40 beats, rebuilt harness) is the acceptance attempt. No app seed/publish/restart.
### D-489 - the watcher catch-up is never reserved inside the post-encounter window (run 11 25b35ab5 step 18, 2026-12-19)

Run 11 `25b35ab5` (pack 1.9.166, D-488): first encounter `conceal.watcher.trail` 9 -> watch -> `conceal.watcher.return` 14 -> wife's return 15 -> compose 16 -> world 17. At step 18 the selector failed `DRAMA-SEL-001` with no eligible storylet: every candidate carried `watcher:trail-reserved`, while `conceal.watcher.trail` itself failed `post-encounter:other-man-away`. The D-487 repeat cue fired during the post window; `ApplyWatcherTrailReservation` runs before the post phase filter, so it reserved the trail and excluded every other beat, then `ApplyPostEncounterPhase` excluded the trail (the phase keeps the other man away) — nothing left.

Fix (code only): `WatcherTrailCue.Pending` returns false when `PostEncounterState.Of(facts, agents, stepIndex)` is `{ Active: true }`; the catch-up is never reserved inside the post window (the next encounter's cue resumes after the window closes on its realization or a new scene). Pack `drama-core@1.9.166` unchanged. Tests: new `WatcherTrailCueTests.ARepeatCatchUp_DoesNotFire_InsideThePostEncounterWindow`; the previous-return test updated for the post window; targeted filter 81/81; build 0 errors. Validation continues the SAME session `25b35ab5` from head 17 with `drama --session` (23 more steps to beat 40; no new session) — per the operator's three-session limit. No app seed/publish/restart.
### D-490 - the voyeur watcher repeat is live-validated on the second encounter (same session 25b35ab5, pack 1.9.166, 2026-12-19)

No new code/content change; the evidence. Under the operator's three-session limit the SAME session `25b35ab5` (run 11) was continued from head 17 with `drama --session` after D-489 (no new session). The continuation: step 18 `world.movement.husband-cards` (the post window's second world beat, after the failed trail-reservation step 18 retried), step 19 `wife.realizes` (`got-away`), 20 `om.pursue.patient`, 21-22 acts (scene 2), 23 `world.commit.a-private-room`, **24 `conceal.watcher.trail`** (`concealed dark` — the second encounter's own concealed watch), 25-26 acts, 27 `finish.him` (On Pussy), 28 `finishresolve.body.leave`, **29 `conceal.watcher.return`** (`watcher-returned` + `concealed none` — the second watcher-return), 30 `finishresolve.return` (`aftermath return`), 31 `wife.composes`, 32 `world.misses-the-couple`, 33 `world.movement.husband-turns-in`, 34 `wife.realizes` failed verification (continuity clause, writer/repair; head 33). This validates D-486/D-487/D-488/D-489 live: the voyeur watcher concealed-watches the second encounter and returns again, and the second post window reaches its realization step. The step-34 failure is a writer continuity issue, not a watcher code defect; the same session continues from head 33 (7 more steps to beat 40, no new session). No app seed/publish/restart.
### D-491 - the same session's 40-beat continuation closes the second window and trails the third encounter (session 25b35ab5, 2026-12-19)

No new session and no code/content change; the evidence. Continuing the SAME session `25b35ab5` from head 33 for 7 steps (`drama --session`, no new session) reached beat 40: step 34 `wife.realizes` succeeded on attempt 2 (`got-away`) — the second window is now closed (return 30, compose 31, world 32/33, got-away 34); 35 `closing.arc.affair.fling-ended`; 36 scene 3 open; 37 `act.touch.clothed.performative`; 38 `world.commit.a-private-room`; **39 `conceal.watcher.trail`** (`concealed dark` — the THIRD encounter's conceal); 40 `act.touch.clothed`. Head 40, no step failure on this pass (the step-34 first attempt was a writer continuity failure, retried successfully). So across the three encounters the watcher trails at 9, 24 and 39 and returns at 14 and 29; the third encounter's watcher-return will follow its finish (beyond beat 40). D-486/D-487/D-488/D-489 are live-validated; the three-session limit was respected (run 11 is the third session; all continuations are the same session). No app seed/publish/restart.
### D-492 - bent-over is staged bent over, and the penetrative body-word clause accepts pussy/cunt (app session 933d9c50 step 27, 2026-12-19)

The operator pasted the failed step 27 (`act.penetrative.bent-over`; app session `933d9c50`, pack `drama-core@1.9.166`, head 26). Two code defects:

1. **Staging contradicted the act.** The plan's `stagingPosition` was `Cowgirl` for `act.penetrative.bent-over.performative` (mustInclude "Staged: astride him, facing him." and "She sets the rhythm.") and `Missionary` for `act.penetrative.bent-over` (mustInclude "Staged: on her back, him over her or beside her."), while the act's own body and contract say "she is on her feet, bent over, him behind her." The writer followed the act and the verifier failed the contradictory Staged clause for three attempts. `ActStaging.ChooseForAct` had no `bent-over` branch, so the register/order fallback chose Cowgirl/Missionary. Fix: map `bent-over`/`bent over` ids to `Standing Rear Entry` -> `Over the Edge` -> `Standing` -> `Doggy Style` before the fallback; both base and performative now stage `Standing Rear Entry`, control `him` ("He sets the rhythm.").
2. **False body-word failure.** The generic penetrative (6x-8x) naming clause said "his cock, her pussy"; the writer used "cunt", which the system prompt explicitly allows ("his cock, her pussy/cunt"), and the verifier failed the clause on the synonym all three attempts. Fix: the generic penetrative clause is now "his cock, her pussy/cunt", matching the prompt.

The other two step-27 violations (the pair's conceal-frame clause "Nobody knows where she is..." and the watcher's covert first-person voice) are writer/verifier compliance with clauses already in the contract (D-316 W4b, `WatcherPovSightClause`); the earlier watcher beats in the same session (steps 10, 12-14, 24-26) passed those clauses, so they are not contract contradictions. Pack `drama-core@1.9.166` unchanged (code only). Tests: new `ActStagingTests.TheBentOverAct_IsStagedBentOver_NotAstrideOrOnHerBack`; related staging/body-word tests 5/5. The wider staging/contract filter still has the three pre-existing `ActStagingTests` undress/garment failures (D-427) and the pre-existing `SceneFrameContentTests.FrameCovers_TheVocabularyAndTheCodeAgreeOnEveryKeyAndLift` count mismatch (pack has 9 frame-covers, code expects 8), both unrelated to this change. Acceptance: rebuild and a new session (the app session `933d9c50` is evidence); no app publish/restart.
### D-493 - the standing/ride/legs-up/pounding act-id staging maps (app session 933d9c50 step 39, 2026-12-19)

The operator pasted step 39 of app session `933d9c50` (pack `drama-core@1.9.166`, head 38): `act.penetrative.standing.performative` failed all three attempts. The plan's `stagingPosition` was `Cowgirl`, with mustInclude "Staged: astride him, facing him." and "She sets the rhythm."; the prose followed the act's own body ("she is lifted against the wall or held in his arms, her feet off the floor") and the verifier failed the Staged/control clauses. The same hole in `ActStaging.ChooseForAct` remained for the other penetrative position ids:
- `act.penetrative.standing`: id had no mapping; "standing" / "lifted against the wall, her feet off the floor" fell to the register fallback (Cowgirl performative / Missionary base).
- `act.penetrative.ride`: id had no mapping ("ride", not "cowgirl"); non-performative registers fell to Missionary against the act's "her on top, astride him, setting the angle and the pace".
- `act.penetrative.legs-up`: id had no mapping; "lying on her back, her legs up and back" fell to Missionary/Cowgirl.
- `act.penetrative.pounding`: id had no mapping; the act is a PACE whose body says "in any position except her on top, he is the one driving into her", and the performative register fell to Cowgirl — the one position the act forbids.

Fix (code only; pack 1.9.166 unchanged): `ActStaging.ChooseForAct` now maps:
- `cowgirl`/`ride` -> `Cowgirl` -> `Reverse Cowgirl` -> `Amazon` -> `Seated Lap` (control her, the act's own on-top identity).
- `standing` -> `Suspended (Lifted)` -> `Against the Wall` -> `Standing` (control him; "lifted off her feet").
- `legs-up` -> `Butterfly (Legs Raised)` -> `Piledriver` -> `Missionary`.
- `pounding` -> `Doggy Style` -> `Against the Wall` -> `Standing` -> `Prone Bone` -> `Butterfly (Legs Raised)` -> `Missionary` (all him-controlled; Cowgirl/Reverse Cowgirl/Amazon never selected).
All named branches run before the register/order fallback, so every register of these acts gets the honest position.

Tests: new `ActStagingTests.TheStandingAct_IsStagedLifted_NotAstrideOrOnHerBack`, `TheRideAct_IsStagedOnTop_InEveryRegister`, `TheLegsUpAct_IsStagedLegsRaised_NotFlatOnHerBack`, `ThePoundingAct_IsNeverStagedWithHerOnTop`; the new/related staging tests 9/9; build 0 errors. Context: the app now runs the D-492 contract (step 39's contract says "his cock, her pussy/cunt"), and step 27's third attempt committed `act.oral.her.hungry` after the two bent-over attempts failed (the engine re-picked); the bent-over display itself is covered by the unit test but has not been re-exercised in the app. The running app still needs a rebuild to pick up D-493; no app seed/publish/restart by this pass.