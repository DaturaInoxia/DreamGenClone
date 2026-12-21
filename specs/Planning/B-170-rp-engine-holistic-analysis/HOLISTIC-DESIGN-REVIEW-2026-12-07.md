# HOLISTIC DESIGN REVIEW â€” 2026-12-07

**Status: operator-authorized design review.** This is not a backlog item and not a patch list. It is the holistic
assessment of the operator's expected outcomes against the design, the data and the implemented components, with the
refactor proposed. The operator's frame (2026-12-07, verbatim): *"this process of validation of my expected outcomes,
against the design and what data and components are implemented is a holistic approach, you are allowed to question
the design and make suggestions on how it can be changed, you are allowed to create or modify storylets, not everything
is a bug fix or patch, you may suggest changes to the data model to support my expected outcomes ... if the director,
manager, selector design and implementation does not fully support the expected outcomes do not try to force all the
existing data, packs, character stats, genesis, formulas can be considered for change and design refactoring."*

## The expected outcomes (the north star for this review)

The arc (flash â†’ his flirt â†’ facade grope â†’ brief blow job â†’ composed return â†’ repeat/escalate â†’ penetration/facial);
the husband Ken oblivious, with the voyeur path (`conceal.watcher.take`) reserved for a husband who knows and enjoys
watching, and the camera a niche remote path; the finish outcome space (inside/creampie, the body, the mouth, the
face with its own resolves, the pull-out only from a penetration); the duality of the return (the ordinary surface
over the residue); no sex loop; no hardcoded cooldowns; everything actor/stat driven; the display/flirt/facade counts
and the sex-act explicitness **escalating as a trend, not a rung check-off**; session continuity throughout.

## What the design already supports

The state gates on the acts (arousal/boundary), the banded warm-up (1a..8g), the finish as the encounter's end, the
scene boundary (separation/interruption/satiety), the belief/fact model with pretence, the finish-locations
vocabulary (16 moves) and its resolves (11, including the three facial resolves), the per-agent policy with a
scheduler, the theme ignition/reservation, and the deterministic + LLM verifier chain. Recent rounds proved the bands
can climb (`1a â†’ 1b â†’ 2a â†’ 3b`) and the finish's page can follow the open act `[journal]`.

## The gaps (the model cannot express the outcome)

1. **The location/cover model is too thin for the facade.** A location is a privacy scalar plus walk-in/audibility/
   exposure bands `[code]`. The operator's example â€” the Game Room's couch facing away from the pool table, the heads
   visible but not the hands â€” cannot be expressed: there is no geometry, no cover zone, no vantage, no partial line
   of sight. The facade relies on the writer inventing the staging and the verifier judging it; the model cannot say
   *the husband sees the heads but not the hands*.
2. **The husband's knowledge is a side effect, not a state.** `husband-stance`, `noticed`, `knows-she-does-not`,
   `hides-knows`, `watched`, `recorded`, `discovered` are facts produced by beats `[code]`; the preset gives the
   attentiveness/perceptiveness/voyeurism dims, but there is no first-class knowledge model (who knows what, what he
   pretends not to know, what the wife believes he knows). The oblivious/voyeur distinction is enforced beat-by-beat
   by gates (D-214/D-216) instead of being a state the director reads.
3. **The sex-act escalation and the finish outcome space.** The bands work, but the encounter is modelled as the act
   sequence plus one finish renderer. The operator's outcome space â€” inside (creampie), the body (tits/ass/stomach/
   pussy outside/pearl), the mouth, the face with its own resolves â€” is a menu of outcomes, not a single top event.
   `Pull-out` is modelled as an "external finish" that manual/grinding acts can take `[code]`, which is why a grind
   "pulled out". The facial's special resolves exist but stayed dormant.
4. **The sex loop and the cooldowns.** Themes carry a fixed `CooldownBeats = 4`; storylets carry declared cooldowns
   `[code]`. The night's repetition comes from the theme focus and the same state draw, not only from the acts. This
   is the legacy loop the engine exists to remove.
5. **The flow and the return.** The finish-resolved owner was wrong (fixed in D-217), but the design still allows a
   closing/ending offer between the clean and the return (round 4: `closing.arc.discovery.confronted` at 9,
   `closing.arc.sanctioned.open` at 11), and the return is one resolve among many rather than the reserved next beat.
   The step-13 duality is the right page; the model should make *finish â†’ clean-up â†’ return/duality* the invariant.
6. **The verifier and the content.** The `Commitment` class commits beats whose pages miss their must-includes (the
   watch's self-explanation, the camera's actor, the concealment) `[journal]`; the acts' staging can contradict their
   page (the grind's "on her back" vs "riding"). The storylet library is rich (the cover/facade/finish families) but
   the model does not bind it to a geometry or a knowledge state.
7. **The dimensions, genesis and formulas.** The flat arousal seed (D-007, 25) keeps the uninhibited wife "cold" until
   the acts warm her; the husband's attentiveness (0.97)/voyeurism (13.81) are preset draws the beats then fight; the
   ejaculation intensity is set after the finish instead of routing it; the wife's limits/dominance are not what
   selects the submission finishes.

## The refactor proposal (priority)

1. **The location/cover model** â€” named cover zones with a facing, vantage points, and what each vantage can and cannot
   see; the facade reads the zone (table/couch/counter) and the pair's placement. The prose gets a geometry; the
   husband's unawareness becomes a property of the room. Data-model + storylets + prose.
   **Landed 2026-12-08 (D-239).** `LocationDefinition.CoverZones/Vantages/Sightlines` authored on the Asset Manager row
   (new JSON columns), projected like the affordances; `RoomGraph` reads the best facade spot from a husband vantage; the
   PLACE prompt prints `THE ROOM FROM HERE`; a facade beat's exposure drops `seen`â†’`glimpsed` when the room offers a
   covered spot; `CheckFacadeSightline` (Continuity) refuses a facade claim the room records no cover for. No gate, no
   forced facade. All 12 Party assets authored (`content/drama/room-graph/party.json`, 43/47/64) and applied to the dev
   DB. **Open:** a new session (the prose effect); `ActStaging` and the room's spot are two descriptions, not one
   computation.
2. **The husband knowledge state** â€” oblivious â†’ suspects â†’ knows-and-hides â†’ knows-and-allows, plus the voyeur's
   physical/camera paths, fed by the ability and the discovery beats and read by the selector/director; the wife's
   knowledge of his knowledge modelled.
3. **The finish outcome space** â€” the landing chosen from the act + the man's pull-out decision + the state
   (intensity, dominance, the wife's limits): the non-penetrative acts route to the body/mouth/face families; the
   `Pull-out` is a penetration-only outcome; the facial keeps its special resolves.
   **Landed 2026-12-07 (D-219).** `Pull-out` is `Acts: penetrative | Requires: penetration`; the landing is a
   tier-weighted draw over the state-permitted moves (the act family, her limits, the dominance line and the pre-finish
   ejaculation intensity decide the offer; the draw picks the landing), so the body/mouth/face families all play; the
   facial is offered on the pre-finish `sex.ejaculationIntensity â‰¥ 30`, never the `memory.lastFinishIntensity` the finish
   writes; each family reaches its own resolve. Tests: `FinishOutcomeSpaceTests`, `FinishResolvePreconditionTests`
   (all 16 landings covered), the adapted `FinishMoveSelectorTests`. Pack `drama-core@1.9.55`. **Open:** a penetrative
   finish still cannot land on her mouth or her face (the mouth/face entries list `Acts: manual, oral`).
4. **No hardcoded cooldowns / state-driven variety** â€” the theme is a weight on the draw, not the driver (the intent
   page's line 65); the repetition is broken by the actors' state (satiety, recovery, the needs) and the scene/return
   progression; the acts' repetition is addressed at the state, not a timer.
5. **The flow invariant** â€” finish â†’ clean-up â†’ return/duality; the closing is scheduled by the timeline or an
   explicit operator take, never a basin landing early; the discovery/sanctioned closings require the husband's
   knowledge state.
6. **The verifier/staging** â€” the must-include/must-not are blocking for the scene position; the staging derives from
   the act, not a separate line; new storylets authored against the new models.
7. **The dimensions/genesis/formulas** â€” the arousal seeded from the preset/scene heat; the husband's dims from the
   preset with the knowledge state; the ejaculation intensity routed to the finish; the wife's limits/dominance to
   the submission moves; the formulas reviewed for the actor/stat rule.

## The acceptance

Each item is a design change with a test per decision, a new session on the republished build, the docs re-stamped
(DECISIONS, backlog, this review, the holistic state). The old sessions stay evidence. The first item is the
location/cover model: the facade is the arc's third beat and every later outcome depends on what the room can hide.

## The evidence

Sessions `09608e39` (the watcher arc/the oblivious husband), `ed4685f6` (the couple-time intruder, the same finish,
the penetration page), the round 1-4 harness runs (the climb, the finish page, the early closing), the stories'
journal facts named in the decisions D-204..D-217.
