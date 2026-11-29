# F-001 - Unbridged state changes under physical escalation

Prose session: 9373e52d-d2b5-401d-b92d-3adc81f1d747 | Steps: 6, 7, 8, 10 (clustered in the consummation steps) | Status: routed

## Prose evidence (quotes, step numbers)

ARC CHECKPOINT 1, ranked systemic finding 1: "Unbridged state changes under physical escalation — characters,
objects, and locations teleport at scene seams (s6 location, s7 bags, s7 garments, s8 hour). Clustered in the sex
steps; the engine's state handling degrades exactly when bodies move fast."

1. **s6 — location teleport.** Step 6 notes, issue 2 (MAJOR): "'Under the pergola in the walled garden' with a
   ticking fountain, a bench, wisteria, a bamboo screen, and hot-tub steam: none of it exists in this session's
   garden (s2/s3/s5 established patio, string bulbs, lawn, hedge, shed light, field). No transit is narrated; the
   characters teleport mid-scene. The bamboo-and-steam furniture matches the scenario's hot-tub-deck catalog
   entry — the step appears to have been rendered from a *different location context* than the story has been
   following. This is the session's worst spatial break."
2. **s6 — seam contradiction.** Step 6 notes, issue 1 (MAJOR): "s5 ended: 'the kitchen door swung and the noise
   took them back in' — both of them re-entered the house. s6 opens: 'Dean had not gone back inside,' with Becky
   already outside beside him. The two statements cannot both be true."
3. **s7 — bags teleport.** Step 7 notes, issue 1 (MAJOR): "'I've got a room with my bag in it,' says Becky, and
   the narration doubles down: 'the bed was made and their bags sat at the foot of it.' The bags were established
   ON THE STAIRS in s1 ('the bags on the stairs and the coats heaped on the newel post') and confirmed there in s2
   ('Bags are on the stairs. We're not going anywhere.'). Nobody ever carried them up on-page." Step 8 then makes
   it canonical: "Ken looks 'at the bags at the foot of the bed' — the engine has reconfirmed its own teleport."
4. **s7 — garment contradiction.** Step 7 notes, issue 4: "s1 put her in a blouse; s7 unbuttons 'the front of her
   dress.' Within s7, the dress pools at her feet and then 'his shirt came away over his head, and hers came
   after' — a shirt she never wore."
5. **s8 — the unnarrated hour.** Step 8 notes, issue 1 (MAJOR): "Ken: 'It's quarter past nine.' s7 ended ~8:15
   with two people freshly undressed and Dean *looking* at her; s8 opens 'his hand still raised where it had
   brushed her hip' — continuous-feeling. An hour cannot have passed inside a continuous scene; an act cannot have
   happened inside it either. Either the story's first sex act occurred in an unnarrated gap (then the opening is
   miswritten — aftermath is not 'hand still raised'), or the clock is wrong again… The reader cannot tell whether
   the betrayal was consummated."

(Plus s10's geometry error — the garden seen "through the wide window" that faces the drive — same family; folded
into this finding's trace, see §Mechanism 5.)

## Mechanism trace (code + spec citations, probes run)

Probes (all against `DreamGenClone.Web/data/dreamgenclone.dev.db` via DbQuery `sql` files in
`artifacts/tmp/ca-f001/`, session `9373e52d`):

- P1 `steps-overview.sql` — every step Committed at attempt 1; clock: s1 ends 16, s2 35, s3 55, s4 67, s5 84,
  s6 104, s7 122, s8 135, s9 159, s10 167 (minutes from 19:00).
- P2 `step-locations.sql` — recorded `sceneLocationId` per step: s1 hallway, s2–s5 living-room, s6 garden,
  s7 garden, s8 guest-room, s9 hallway, s10 living-room.
- P3 `plan-head.sql` — s6 plan: storylet `act.kiss`, sceneLocationId `garden`, bindings other+wife.
- P4 `party-locations.sql` / `garden-desc.sql` — authored ScenarioSetup (catalog `a3f6e87d` v1) describes
  `garden` as "Gravel, a lit path, a trellis that needs cutting back… A bench under the tree and the smoke of the
  firepit…" — no pergola, fountain, wisteria, bamboo, walls.
- P5 `step6-prompt-probe.sql` + `scene-place-sections.sql` — every s6 and s7 render prompt (scene and position
  calls) carries `PLACE … A walled garden behind the house: … wisteria-draped pergola, and a small fountain. A
  dense screen of bamboo separates it from the hot tub deck…`. No s1–s5 prompt carries any garden description.
- P6 `asset-node.sql` — the text comes from Asset Manager node "Secluded Garden — Hot Tub Overlook"
  (`SceneAssets` Id `9ad981cc…`, `DramaLocationId: garden`, `ScenarioLocationId: 7c08e220` — the legacy
  location id per CONTENT-S2.md's locations table), NarrativeDescription = the walled-garden prose.
- P7 `resolved-setup-probe.sql` — the session's pinned `DramaSessions.ResolvedSetupJson` contains "walled" and
  NOT "Gravel": the projector's substitution is what every render of this session read.
- P8 `s6-memory.sql` — s6's scene prompt memory block DOES carry s5's tail + close ("…the kitchen door swung and
  the noise took them back in. Then it closed: The kitchen door swung shut behind them…").
- P9 `verifier-results.sql` / `recon-78.sql` — s3 committed with a `sceneRelocation` Presence deviation
  ("the scene names Kitchen (kitchen) and never names the beat place (living-room)… the map and the page
  disagree", AcceptWithDeviation); s6 committed with a `proseRung` deviation (prose 1a vs planned 1c) and no
  location violation; s7 failed twice (tempoOverrun for compressing the garden→guest-room walk; ladderRungOutrun
  5a vs 2b) then committed with the rung deviation accepted; s8's committed verification still carries a
  Perception contradiction violation (refused) + `arrived` addition applied.
- P10 `facts-5-10.sql` — committed presence facts: s5 `moved` Becky/Dean → garden (evidence: "she went with Dean
  toward the back hall"), **no fact records their return inside**; s7 `led` + `moved` both → guest-room; s8
  `arrived` Ken → guest-room, then `left`/`moved` Becky → hallway/kitchen.
- P11 `fact-types.sql` — the session's 36 distinct fact types include presence (moved/arrived/left/led/gathered/
  stepped-out/following) and perception (seen/noticed) but **no object, prop, or garment type**.
- P12 `s8-eligibility.sql` — at s8 every `act.*` storylet is `eligible:false, failed:["alternation:escalation"]`
  (also `act.undress` cooldown); the only eligible candidates are `husband.confront` and `husband.watchful`.
- P13 code — `StoryletSelector.ApplyAlternation` (D-048, `AlternationRun = 3`): the last three committed beats
  all of one kind exclude that kind's candidates; `SceneThread.TagRules` kinds `om.claim` ("agenda:claim"),
  `act.kiss`/`act.undress` ("ladder") all as `escalation` — so s5+s6+s7 formed the run that blocked s8's acts.
- P14 `s2-prompt-probe.sql` — s2's render prompts contain no garden description at all (no "walled", "Gravel",
  "trellis"), confirming the s2 recon report's garden (patio, bulbs, hedge, shed) was model invention, not
  prompt-sourced.

Mechanism, per sub-finding (chain link named per ARCHITECTURE-V2 §7):

1. **s6 location furniture (the walled garden).** Chain link: *session-creation projection → render prompt →
   scene render.* `DramaLocationsProjector.Project`
   (DreamGenClone.Web/Application/RolePlay/Drama/DramaLocationsProjector.cs) builds each asset-backed
   LocationDefinition with the ASSET node's `NarrativeDescription` as its description (its doc comment: "asset-backed
   locations come from the Asset Manager"; ARCHITECTURE-V2 §16: "Locations from the scenario (+ B-168/B-169 nodes
   …)"). The linked asset node still carries the LEGACY scenario's garden prose ("walled garden… pergola…
   fountain… bamboo… hot tub deck"), which contradicts both the migrated authored setup's own garden description
   ("Gravel… bench… firepit") and everything the session's prose had established (patio/bulbs/hedge/shed —
   themselves invented at s2 because NO prompt ever described the garden). At s6 the beat (`act.kiss`) recorded
   `garden` (per §16.1 rule 2 the initiator's place — correct), the prompt's PLACE section printed the asset's
   description, and the render obeyed it. The verifier (§16.1 rule 5) checks only that CHARACTERS are at the
   recorded location; furniture continuity against established prose is checked nowhere, so the step passed.
2. **s5→s6 seam contradiction.** Chain link: *extraction → commit → head state → next selection.* s5's prose
   walked the pair OUT (extracted: `moved→garden` ×2) and then returned them ("the kitchen door swung and the
   noise took them back in") — the return produced no presence fact, so the head state ended s5 with the pair at
   `garden`. s6's selection correctly placed the beat where the initiator is (§16.1 rule 2). The s6 scene prompt
   carried the contradicting memory (P8) and the state's PLACE (garden); the writer resolved the conflict by flat
   negation ("Dean had not gone back inside"). The deterministic+LLM verifier has no "contradicts the previous
   close" check — that is exactly DRAMA-BACKLOG **D-076**'s OPEN remainder ("the brief's prose line and the
   `contradicts-close` check are OPEN", P0).
3. **s7 bags teleport.** Chain link: *render prompt → LLM render → verification/extraction.* S2 has no world
   objects at all — ARCHITECTURE-V2 §16 defers "world objects (location, holder, visibility, discoverability
   checks)" to S5; P11 shows no object fact type. The authored setup places the bags in the guest room ("two
   overnight bags open on the luggage rack"), s1's render invented both bags-upstairs and bags-on-the-stairs in
   the same step (self-contradiction, verifier blind), s7/s8 asserted the bed's foot. Nothing in the pipeline can
   disagree with a set-dressing claim: no state, no fact type, no must-not, no verifier class.
4. **s7 garment contradiction.** Same chain link as 3. No wardrobe/garment state exists (P11); s1's "blouse" and
   s7's "dress"/phantom shirt are each render-level inventions; the in-step contradiction (dress pools AND a shirt
   she never wore comes off) passed because no check references garments.
5. **s8 "unnarrated hour" + the act that never played.** Chain link: *clock advance + selection.* The engine's own
   data contradicts the prose analyzer's reading: s7 ended at minute 122 (21:02) and s8 spans 122→135 (21:15) —
   Ken's "quarter past nine" matches the engine clock EXACTLY (the ANCHOR section prints "It is 21:15"; the prose
   obeyed). **No hour was skipped.** What actually broke is twofold:
   (a) *The act was never given a beat.* At s8 the D-048 kind-run cap (P12, P13) excluded every escalation-kind
   candidate because s5 `om.claim` + s6 `act.kiss` + s7 `act.undress` count as three consecutive escalation beats
   — so the engine was FORCED to play a husband beat at the exact moment the pair stood undressed mid-encounter.
   The near-miss separated them permanently (Becky moved out at s8's end, P10), so the act never played in this
   session. This is DRAMA-BACKLOG **D-085**'s open rule ("The alternation must not block the payoff", P0) plus
   the D-001 class (state's rung stayed at 2b while the prose showed undressing — accepted deviation, so the
   chain state lags the page).
   (b) *The seam carries no gap marker.* The scene prompt's memory block gives the previous scene's tail + close
   but no elapsed time (§12.2 requires "gaps render as clock markers" for VIEW history windows; the scene memory
   block has no clock line — `DramaScenePromptBuilder.BuildSceneMemoryBody` appends none), and the ANCHOR prints
   only the beat's END time. A writer given "It is 21:15" and a close that "reads continuous" has no signal that
   13 minutes passed unnarrated — so it opened on the previous scene's final image.

## Root cause (one paragraph, exact link in the chain)

F-001 is not one defect but five seams in the same region of the chain, all sharing one structural property:
**between the render prompt and the reader, the only things the engine defends are character placement, the
contract's must-include/must-not lines, and the planned rung — objects, garments, set dressing, and the previous
step's final image are undefended.** Concretely: (1) the place description channel is fed by the Asset Manager
legacy prose that contradicts the authored setup and the session's established prose, with no consistency check
at projection time and no furniture-continuity check at verification time; (2) extraction's presence recall misses
passive-voice returns, and the verifier's contradicts-close check (D-076) is not built, so a state-vs-page
divergence survives the seam and the next render writes the reconciliation the reader experiences as a teleport;
(3)+(4) S2 has no object or wardrobe state at all (§16 defers world objects to S5), so bags and clothes are pure
render inventions that no stage can contradict; (5) the D-048 kind-run cap counts the other man's approach beats
and the ladder beats as one "escalation" kind and therefore forces a non-escalation beat exactly at the encounter's
peak (D-085's payoff-blocking class), while the scene memory's lack of a gap marker makes even the beats that DO
play read as seamless with the previous close.

## Classification (BUG / DESIGN GAP / CONTENT-CONFIG / BY DESIGN + citation)

Per sub-finding (P2 — one classification each):

- **F-001a (walled garden):** **CONTENT/CONFIG ISSUE** — the asset node's NarrativeDescription
  ("Secluded Garden — Hot Tub Overlook", `SceneAssets` `9ad981cc…`) contradicts the migrated authored setup; fix
  the data — **plus a DESIGN GAP** component: ARCHITECTURE-V2 §16.1/§12.3 are silent on reconciling the place
  description channel with the session's established set dressing, and nothing validates authored-vs-asset
  description conflicts at projection time (the asset-wins rule itself is documented in the projector's doc
  comment and consistent with §16's "+ B-168/B-169 nodes", so the override alone is BY DESIGN).
- **F-001b (s5→s6 seam):** **BUG / IMPLEMENTATION GAP** — relative to the accepted D-076 plan (P0): the
  `contradicts-close` check and the brief's prose line are its documented OPEN remainder; the extraction miss on
  the passive-voice return is a recall defect on the §16.1 rule 4 path (prose presence facts are authoritative —
  a return the prose shows must be extracted or explicitly presenceRejected).
- **F-001c (bags) and F-001d (garments):** **DESIGN GAP** — ARCHITECTURE-V2 §16 places world objects in S5; the
  spec's S2 scope genuinely has no object/wardrobe model, and nothing else (verifier §13, extraction §14) covers
  set-dressing continuity. Operator decides: accept the defect until S5, pull a minimal "carried objects /
  garments" fact type forward, or add a verifier class. Not a code bug against the current spec.
- **F-001e (unnarrated hour / the act never played):** partly a **prose-analyzer correction** (no hour was
  skipped; engine clock and "quarter past nine" agree), partly **D-085 open P0** (the alternation must not block
  the payoff — design decision owed by the operator), plus a small **DESIGN GAP** (scene memory gap marker; §12.2
  mandates clock markers for view gaps but is silent on the scene memory block).

## Blast radius (components, callers, spec sections, migrations, tests)

- **F-001a data fix:** `SceneAssets` row `9ad981cc…` (Asset Manager, guided editor only — not hand-edited) or the
  scenario's location link; affects every future Drama session that projects this asset (sessions pin the setup
  at creation, so the live session `9373e52d` keeps the old text — replay/pins unaffected). Optional guard would
  touch `DramaLocationsProjector.Project` (Web) + its tests in `DreamGenClone.Tests/RolePlay/Drama/`; no
  migrations; spec sections touched: §16, §12.3 (PLACE section contract).
- **F-001b:** `DreamGenClone.Domain/RolePlay/Drama/Verification/DeterministicVerifier` (new
  contradicts-close class), `SceneBriefBuilder` (brief prose line), orchestrator verification wiring; extraction
  presence-recall work in `DreamGenClone.Domain/RolePlay/Drama/Extraction/` + the extraction prompt; tests:
  verifier table tests, extraction contract fixtures; spec: §13 (new violation class), §14 (recall), §16.1 rule
  4; D-076 is the owning backlog item.
- **F-001c/d:** either new fact types + extraction schema (DATA-MODEL §3.2, §6.3) + verifier class, or an
  explicit operator acceptance; touches Domain (state/facts), the extraction prompt, verifier policy config;
  migrations: none (fact types are catalog data), tests: extraction contract tests.
- **F-001e:** `StoryletSelector.ApplyAlternation` / `SceneThread.TagRules` (exempting an in-scene encounter
  continuation is a D-085 design decision, NOT a code-first fix); `DramaScenePromptBuilder.BuildSceneMemoryBody`
  + `SceneMemory` (+ the orchestrator's `BuildSceneMemory`) for a gap marker; tests: selector tests
  (`SelectionVarietyTests`, `SceneLoopTests`), scene prompt builder tests; spec: §11.8/A-24, §12.2.

## Proposed fix / route (plan + file list | analysis doc + backlog item | data change)

Mixed routes, none executable without the operator's decision (per finding):

- **F-001a — CONTENT/CONFIG (recommended first, cheap and high-value):** correct the asset node's narrative
  description through the Asset Manager guided editor (align it with the authored setup's garden prose), or
  re-point the scenario's `garden` link; then re-run the projection for future sessions. **Plus one operator
  question for the DESIGN GAP:** should `DramaLocationsProjector` fail fast (DRAMA-CFG-002) when a linked asset's
  NarrativeDescription conflicts with the authored setup's description for the same place? If yes, I will present
  the guard plan separately (file: `DramaLocationsProjector.cs` + tests).
- **F-001b — route as BUG onto the existing D-076 (do not open a competing item):** implement its OPEN remainder
  (`contradicts-close` verifier class + the brief's previous-close line) and file the extraction recall miss
  (passive-voice return, "the noise took them back in") as evidence in D-076. Requires the engine-code approval
  gate before any code moves.
- **F-001c/d — DESIGN GAP → operator decision + backlog:** recommend a minimal S2 forward-pull of "carried
  objects/garments" as new fact types (extraction-declared, Observable) rather than waiting for full S5 world
  objects; until then, record the accepted risk. I will add a backlog item (next free B-###) if the operator
  agrees it is not already covered by the S5 plan.
- **F-001e — route the alternation question onto D-085 (open P0) as fresh evidence:** this session gives D-085 a
  clean reproduction (s5 om.claim + s6 act.kiss + s7 act.undress → s8 alternation block → the encounter dies
  unnarrated). The gap-marker idea (scene memory clock line) is a small, separable DESIGN GAP I can plan on
  request. The prose analyzer should also correct the s8 note's "hour" claim — I will append a cross-reference
  note to the prose session's notes per protocol (no rewrite of past analysis).

## Decision request (what the operator must approve or decide)

1. **F-001a data fix now?** Approve editing the Asset Manager's "Secluded Garden — Hot Tub Overlook" narrative
   description (or re-pointing the link) through the guided editor. And: add the projection-time
   authored-vs-asset description conflict guard (fail-fast), yes/no?
2. **F-001b:** approve implementing D-076's open remainder (`contradicts-close` check + brief prose line), with
   the s6 seam as its reproduction; extraction recall fix included or deferred?
3. **F-001c/d:** choose: (a) accept until S5, (b) pull a minimal carried-objects/garments fact type forward into
   S2 scope (spec change → ARCHITECTURE-V2 §25 authorization needed), (c) verifier-only mitigation (prompt-side
   must-not invented set dressing) — weakest option.
4. **F-001e:** rule on D-085's "alternation must not block the payoff" with this session as evidence (exempt
   in-scene encounter continuations from the kind-run cap, or count the whole seduction as one run?); approve the
   scene-memory gap marker as a separate small fix or drop it.

## Outcome

**Operator routing, 2026-11-29 (00:00; corrected 00:25 — Drama items live in `DRAMA-BACKLOG.md`, not the
project backlog):**

- **F-001a → DRAMA-BACKLOG — D-134** (`specs/Planning/B-170-rp-engine-holistic-analysis/DRAMA-BACKLOG.md`):
  "The place-description channel contradicts the authored setup and the session's established prose
  (asset-backed locations)" (open, P0). Carries the data fix (asset descriptions through the guided editor), the
  fail-fast authored-vs-asset conflict validation, and the §25 design-gap question (established set dressing).
  Not approved for immediate execution.
- **F-001c/d → DRAMA-BACKLOG — D-135** (same file): "Character Wardrobe: garment continuity as Drama session
  state (GARMENTS ONLY)" (open, P0). **Operator scope ruling: garments for characters only; bags and objects
  are OUT of scope** (world objects stay with S5/B-188). Reuses B-196's garment vocabulary; needs the §25 spec
  change first.
- **F-001e → RELATED TO EXISTING TIME WORK — no new item.** Operator: the time architecture already has its
  item/analysis. Cross-linked on **B-173** (Continuous world clock, `designed`, "Implemented by B-188") in the
  project backlog, whose Drama-side counterpart is **D-006** ("Beat duration is a storylet-duration draw, not
  read from the prose… Phase A landed; B–E open" — Phase B is the close's own time cue). The alternation half
  (the act never staged) stays on **D-085** in `DRAMA-BACKLOG.md` with this session as reproduction evidence.
- **F-001b — NO DECISION YET.** The D-076 remainder implementation (contradicts-close check + brief prose line,
  extraction recall) is still awaiting the operator's route.

Forward-only note: the prose session's notes carry the code-side cross-reference addendum (clock correction,
prompt-sourced walled garden, journaled state/page divergence) appended 2026-11-29.
