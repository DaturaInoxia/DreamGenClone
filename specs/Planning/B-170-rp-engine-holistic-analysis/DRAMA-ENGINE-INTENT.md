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
own visible-audience rule, not by the encounter's exposure cap. The frame's start-rung preference ranks the ladder acts;
it never suppresses a legal display entry for the agent who has one — the display is the seduction, not a rung.

## Encounter exposure is authored and live

An encounter act's clothing requirement is authored on the act (`exposureTier`/`publicContact`), never inferred at
runtime from its intensity, ladder code or family. What she will do is her stated willingness and state, bounded by the
husband she believes is near/far/unknown and the personality she knows — not by secret facts — and by the live place:
its undress cap, visible occupancy, unlocked walk-in and traffic. Those hard ceilings are never raised by arousal. The
act's requirement is met where the pair are, or the shared planner offers the one named route to a destination that can
host it; if no route exists the act is not played. Display remains outside this contract.

## The writer gets wants, not the selector's table

The storylet-level `AgentIntention` list (storylet id + agenda tag + strength) is the selector's internal scoring input.
The selector and the journal keep the full snapshot; the writer's SELF does not print the storylet catalog. The writer
gets the character's writable wants — Desires, Fantasies, Attractions, state, limits and the self description. The
writer does not choose the beat; the manager does. A short "drawn toward" line, if it is ever wanted, must be the top
intention in plain language, never the storylet-id/agenda/strength table.

## The warm-up ladder — the heart of the design

A loyal, low-desire wife is **not** ready for penetrative sex. She may allow a grope, a grind, a handjob. **That act
raises her desire and lowers her resistance; the next rung opens.** Oral follows, then more, then the finish.

- the acts are the ladder; **each act changes her stats so the next is possible**;
- a low-drive wife gives the handjob **unenthusiastically** — the register carries the reluctance, never a refusal;
- the acts' preconditions (the arousal gate) are **her state**, so the ladder is the mechanism that opens them;
- **the state must be able to move**: a cold wife can be warmed across the night to a participating encounter.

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
permissions. An encounter may stop at any rung; the next starts from the pair's history. **The ladder is a guideline,
not a mandatory order.**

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
