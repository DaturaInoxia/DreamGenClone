# The Drama Engine — the intent (the north star)

**Status: canonical, operator-ruled 2026-12-05.** This is the one statement of what the engine is for. Every design,
every fix, every prompt, every agent call is measured against it. Where the code, a design doc or a night disagrees with
this page, **the page is right and the code/docs are wrong.** It is added to every agent's context on every call.

---

## What this is

A **NSFW erotica engine** in the NTR / cheating-wife / cuckold genre. The **erotic encounter is the goal** — the
success function of a session. The emotional engine (the marriage, the knowledge, the guilt, the reclaim) is the fuel
and the texture; it is never a substitute for the encounter.

## The people drive

The **characters and their state** decide what is possible. A persona is causal: a different wife/husband/other man
must produce a different night, and a drastically different persona a drastically different night.

Every principal has: a persona (personality, sexual self, the five stats, desires, limits, kinks), a state (affect,
arousal, guilt, thrill, tension), a knowledge (what they know/believe/suspect/conceal), relationships, a wardrobe, and
intentions. The wife's **willingness** is her state, not a switch.

## The display is for the other man

A display is the wife's seduction of the **other man**; it is not an encounter intimacy act and never enters the
encounter exposure policy or route. The husband may be absent or nearby. His proximity, perception, knowledge and
response are separate axes, decided by his own state; he may miss it, explain it away, pretend, thrill, not care, or
decide to confront or join later. Her risk and thrill read only her **believed** proximity and the husband she knows —
never his hidden knowledge, private stance or hidden location. Explicit nudity in a display is bounded by the display's
own visible-audience rule, not by the encounter's exposure cap. The frame's start-rung mode is legacy plan metadata
(D-462 removed its ranking); it never suppresses a legal display entry for the agent who has one — the display is the
seduction, not an act.

## Encounter exposure is authored and live

An encounter act's clothing requirement is authored on the act (`exposureTier`/`publicContact`), never inferred at
runtime from its intensity, ladder code or family. What she will do is her stated willingness and state, bounded by the
husband she believes is near/far/unknown and the personality she knows — not by secret facts — and by the live place:
its undress cap, visible occupancy, unlocked walk-in and traffic. Those hard ceilings are never raised by arousal. The
act's requirement is met where the pair are, or the shared planner offers the one named route to a destination that can
host it; if no route exists the act is not played. Display remains outside this contract.
The **public tier is the display, the flirt and the approach**; contact is hidden by the room's own cover from every
person present, not only the husband. The cover's capacity decides what it hides: a lap/waist cover supports the
over-the-clothes grope, while the kiss, neck and hold are face-level and need a face/whole-body cover or the private brief.
A kiss or hold in plain sight of the husband and the other people is not a facade act. (D-460, corrected by D-462 for the
hold.)

The room's **real cover counts for the pair** (D-463): the garden bench under the wisteria pergola is a pair cover read from
the room graph's own `garden.pergola`/`garden.bench`, not only a cover fact the pair chose; the path still sees the bench, so
the band is partly, not hidden. The concealed watcher's cover names the residue he actually sees (D-464): on the facial eat
it is his cum on her cheek, lip, under-eye and chin, gathered by her fingers and tongue, tasted and swallowed — not the
facial feed's cock, and not "it"/"the wet"/"the mess".

## The writer gets wants, not the selector's table

The storylet-level `AgentIntention` list (storylet id + agenda tag + strength) is the selector's internal scoring input.
The selector and the journal keep the full snapshot; the writer's SELF does not print the storylet catalog. The writer
gets the character's writable wants — Desires, Fantasies, Attractions, state, limits and the self description. The
writer does not choose the beat; the manager does. A short "drawn toward" line, if it is ever wanted, must be the top
intention in plain language, never the storylet-id/agenda/strength table.

## The acts are the menu — the state opens them

A loyal, low-desire wife is **not** ready for penetrative sex. She may allow a grope, a grind, a handjob. **That act
raises her desire and lowers her resistance; more becomes possible.** Oral follows, then more, then the finish.

- **D-462 (2026-12-18): the act ladder is removed as the choice/advancement model.** The acts are a menu, not a rung
  sequence; no act is ordered, anti-repeated, suppressed as a same-rung sibling or preferred for a higher code;
- **each act changes her stats so more is possible**; the acts' preconditions (the arousal gate) are **her state**, and
  the state/place/consent gates are the mechanism that opens them;
- a low-drive wife gives the handjob **unenthusiastically** — the register carries the reluctance, never a refusal;
- **the state must be able to move**: a cold wife can be warmed across the night to a participating encounter;
- the same act can repeat, vary or escalate (her hand on him, his stronger touch); the agent continues the open act
  when it can. The rung codes that remain are act identity/history for finish/staging/visibility until their removal;
  they do not order the choice.

## The manager decides; the pick is the law

The director/manager chooses the beat from the situation's candidates and **the chosen beat is committed**. No lower
layer — the envelope, the coherence passes, the pacing, the rotation — may refuse or zero a picked beat. Those layers
exist to shape an ordinary draw among undecided beats; they are **weights and notes** for the draw, never gates on the
pick. The only hard no is the genuine **boundary/limit/consent**.

## The gates are not vetoes

The place, the privacy, the cast, the drive, the husband's awareness are **conditions to route around** (the cover, the
slip, the move), reported as unmet — not refusals. The engine must never report "rejected by X", "not in a private
space" or "no acts qualify". It routes.

## The escalation is the state

The acts available are a function of the pair's intimacy history, the arousal, the privacy, the place, the affect, the
permissions. An encounter may stop at any act; the next starts from the pair's history. **There is no mandatory ladder
order; the act ladder as a choice model was removed (D-462).**

## The encounter is the goal

A session must reach the encounter — the wife (uninhibited or warmed), the husband (unaware/aware/permitting), the
other man (willing) — then the acts → the finish (with the move/the facial) → the resolve (the cleanup/the reclaim) →
the return (the composed act normal). A session without the encounter is a **fail**, and the engine must not fail by
excuse.

## The situation is the unit

The engine stages **situations** (the exhibition, the under-his-nose/brief, the affair, the fling, the threesome, the
cuckold, the stag, the awakening, the competition, the collection), each defined by the terms (the cast, the knowledge,
the stance, the proximity, the duration, the visibility). The themes and arcs are at most the **label/the ending** —
never the driver. The manager derives its intent from the **situation + the state**, not from a theme/arc.

## The prose

The prose renders each beat under the contract, that character's view, with the verifier; the reader transcript is
omniscient but never fed raw to a character. The journal is the truth.

**The summary is a recap, not the story.** The close call writes a short omniscient summary of the beat; it is displayed
as its own actor line after the scene and the positions. The story is the scene and the positions: the summary never
continues the scene, advances the moment, or decides an outcome. It is optional and **not validated** — no extraction,
verifier, boundary or relocation check — and a failed or timed-out summary does not fail the beat.

## The one-line check for any change

> *Does this change make the wanted beat play (the manager's pick, the warm-up rung, the encounter), or does it add
> another way for the engine to silently refuse it?*
- **D-465 (2026-12-18): the finish landing is a chosen finish, not a tier lottery.** The wife initiates the scene; the man's finish lands where the permitted menu and her heat say. A handjob can land on her hand or in her mouth; a facial or pearl necklace is an intense ending and follows only oral/penetrative, with her heat at least 0.65. The engine offers the permitted menu, the model/agent chooses one key with the act, her state, her limits, his control and the first-time context in view, and the same choice reaches the page and the `finish` fact. No act-selection change and no hard first-finish history gate.

## D-466 (2026-12-19) - the post-encounter window is part of the evening, not an ending

The operator's intent: after an encounter the evening continues. The wife returns and composes, the regular life and the scenario's world/timetable beats play (Dean absent for a while), she realises she got away with it, and the initiator/accept/reject cycle resumes toward the next approach/encounter. The realization is an EXIT, not another aftermath loop; the next stage is chosen by the derived state/intents and the scenario's world, never forced to a card table/game room.

Implement this pass (D-466; D-478/D-482 scope corrections): other man explicitly away for the return/compose and the world/regular-life beats (D-478), temporary, returns after the realization; **each finished encounter gets its own post-encounter window (D-482)** — the next return opens the next compose -> world -> realization, and the earlier got-away is not a permanent exit; realization generic/stat-dependent (the four example thoughts are examples, not hard-coded branches; the model writes the thought from stats/state); stance + minimal derived next intents for wife, husband, other man and guests/world (schema/open questions still for operator discussion); generic world/ambient events only, no Party-specific engine. Wife-reawakening is an end-game state OUT of this pass: do not arm/re-arm/lower; the 1.23 arousal shortfall at 707bef99 step 19 is an observation only. The first-slice difference uses existing non-mode stats, PostCrossing, exhibitionism/stag, display/flash and direct/invitation content. Compose and regular-life are preserved. Full situation/configuration model (wife-knows/pretends, threesome/cuckold, open-watch) later.
