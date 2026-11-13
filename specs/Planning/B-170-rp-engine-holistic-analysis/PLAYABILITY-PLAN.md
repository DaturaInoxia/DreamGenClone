# PLAYABILITY PLAN — what the engine still needs

**Status:** agreed plan, not implemented. Operator constraints are recorded with each item.
**Created:** 2026-11-07. Supersedes nothing; sits beside `CONTEXT-AND-MEMORY.md`.

## 0. THE BLOCKER, added 2026-11-07 — the scene render

Everything above is necessary and none of it is sufficient. The engine renders **every position independently**, so one
beat becomes N contradictory accounts of the same moment — observed in session `48ec6fe8`, where Becky's step-1 render
has Ken opening the guest-room window and Ken's render of the same beat has the window still stuck. The characters never
share a scene, so they never interact, and the prose reads as parallel monologues.

The design gap was that Public had no designated writer. **ARCHITECTURE-V2 12.1a now fixes it:** the scene render is the
only writer of Public, produced once from the `BeatContract`; a position writes Covert and Private only, after the
scene, with the scene text in its view.

**This supersedes the ordering of items 1-7 below in one respect:** no further content or memory work will produce a
story until this is implemented. It is the next thing to build.

**Progress 2026-11-07:** the scene prompt builder exists (DramaScenePromptBuilder, compiles, writes a\n<public>-only contract-driven prompt with the premise, place, present cast and voices). NOT YET DONE: the scene\ncall in the orchestrator, positions restricted to covert/private, the position view carrying the scene text, and the\ntest. The builder is inert until that wiring exists.
## The outcome model (operator, 2026-11-07)

The rewrite exists to make outcomes **emergent**. The legacy themes are latent possibilities, not a
picklist and not a script. Any of these may happen, and so may none of them:

- the wife cheats behind the husband's back — once, or many times
- the intensity varies inside that: groping at one end, sex / anal / facials at the other
- Brief Disappearance
- Public Facade
- Stag & Vixen threesome
- Exhibitionism (flashing the other man to seduce him)
- Threesome with spontaneous exclusion
- The wife's Reawakening
- any variation or combination of the above

**What that forbids:** a scenario goal that names an ending. `"Spontaneous innocent flirtation leads
to intense physical encounters"` is an authored destination and would steer every run the same way.

**What that requires:** the engine expresses *possibility* (tendencies, rungs, arcs observing) and
never *destination*. The outcome is whatever the run produces.

## What happens to Goals and Conflicts

**Goals — do NOT put outcomes here.** Two options:
- **(A) Authoring notes only.** Left in the catalog as intent, never entering a prompt. Simplest, and
  honest about the fact that the engine must not steer.
- **(B) Rewritten outcome-neutral.** e.g. *"A small party among friends; the night may go anywhere."*
  Only worth doing if a prompt will carry it, and the premise section already carries the situation.

**Recommendation: (A).** The Goals field is the author's note, not the engine's instruction.

**Conflicts — this is where the value is.** A Conflict is a *standing situational pressure*, not an
outcome. For The Party the honest ones are:

- they are staying the night in a house that is not theirs, with guests who are not leaving
- the husband is distracted / tired / working the room
- there is one other man paying the wife attention
- the marriage has a temperature right now, and it may be warm or cold
- private space is limited and doors do not lock

Each is a pressure the director can use, and none of them decides where the night goes.

## Can the system handle this today?

**The mechanism: yes.** A theme becomes a `TendencyBundle` (A-39) — a *nudge*, not a script; arcs
observe and never steer (A-38); the rung ladder expresses intensity without naming acts. Bundles
combine, which is exactly the "variations or combinations" requirement.

**The content: no.** The catalog has **3 of 17** legacy themes converted:

| converted | missing (14) |
| --- | --- |
| `tendency.brief-disappearance` | wife's reawakening |
| `tendency.ntr-open-world` | exhibitionism / flashing |
| `tendency.public-facade` | stag & vixen threesome |
| | threesome with spontaneous exclusion |
| | …and the rest of the legacy set |

And three arc recognisers (`affair`, `discovery`, `sanctioned`), which cannot cover the shapes the
operator listed.

## The plan, in order

**DONE (1-4, and 5 partial, 2026-11-07).** Suites green: drama 804, architecture 44. Each item is consumed by a prompt and\nproven by a named test: Build_CarriesTheRoomsOwnDescriptionAndTheOtherPlaces,\nBuild_CarriesTheScenarioPremiseNotJustTheRoom, Build_OpeningPeriod_OnlyTheFirstStepsCarryTheIntroduction.\n\n1. **Location descriptions.** The catalog has no `LocationDefinition` entries at all — locations are
   bare slugs. Author a prose paragraph per place (including off-stage ones), so the model knows what
   a room is like and where a character could go. Everything after this depends on places existing.
2. **`SCENARIO` prompt section.** Premise, world description, timeframe and tone from the `Scenario`
   payload — plot and `Goals` deliberately excluded. Plus the list of places with their descriptions.
   *Data already exists in `Scenarios.PayloadJson` and is read by nothing.*
3. **Opening period.** The first few beats carry an "establish these people and this house" direction,
   as the legacy's `ScenarioGuidanceSlot` did for three turns. Without it every session starts
   mid-scene with no introduction.
4. **Movement.** Beats that relocate characters, now that there are described places. Requires the
   CEL to express "move X to where Y is" (`agent(x).location`), which it cannot today.
5. **Memory tiers.** PARTIAL: trimming is done (`Build_OverlongHistory_TrimsTheOldestAndStillBuilds`) - the history keeps the newest lines, reserves room for its dropped-entries marker, and the step no longer aborts with DRAMA-BUD-001. STILL TO DO: the character's own recent text as prose (needs the previous renders carried into the view), and the three summary tiers with configurable thresholds. Remaining: the character's own recent text; three
   tiers with configurable thresholds (`CONTEXT-AND-MEMORY.md`).
6. **The remaining tendency bundles and the missing arc recognisers.** Content work, once 1-5 make a
   session playable enough to see whether a bundle behaves as a nudge rather than a script.

   **Deduplication rule (operator, 2026-11-07):** the legacy library holds version families of the
   same theme. Convert **one per family, the highest version** � done with care, not mechanically.
   The 17 legacy themes resolve to **9 distinct** ones:

   | family | take |
   | --- | --- |
   | Exhibitionism, V2, V3 | **V3** |
   | Infidelity with Brief Disappearance, V2, V3 | **V3** |
   | Infidelity with Public Discovery | as-is (single) |
   | Infidelity with Public Facade V3, V4 | **V4** |
   | Infidelity: Public Facade & Exhibition | as-is � a *combination*, not a duplicate |
   | NTR Open World | as-is (single) |
   | Spontaneous Threesome Exclusion V2, V3, V4 | **V4** |
   | Threesome with Spontaneous Exclusion (no version) | duplicate of the above � drop in favour of **V4** |
   | Stag & Vixen Threesome | as-is (single) |
   | The Wife's Reawakening | as-is (single) |

   **Care, not just the V number:** a higher version supersedes its own family, but a *combination*
   theme ("Public Facade & Exhibition") is a distinct possibility, and a theme with no version sibling
   ("Public Discovery", "NTR Open World") must be kept even though it has no V. Compare the family
   members' actual mappings before dropping any � a V3 that dropped a concept the V1 had is not
   automatically the better one to keep.
7. **A long-session test.** Twenty-plus beats; assert the history stays in budget, the oldest entries
   roll into memory, the newest are present, and the step commits.

## Order rationale

1-4 make a session *coherent* (people, places, introductions, movement). 5 makes it *remember*. 6 makes
it *varied*. Doing 6 first would add outcomes to a session that cannot yet introduce itself.
