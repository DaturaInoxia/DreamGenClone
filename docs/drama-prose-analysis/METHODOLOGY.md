# Drama Prose Analysis — Methodology

**Version:** 1.0 (2026-11-28) — see [Changelog](#changelog) at the bottom.

## Purpose

Analyze the **prose** produced by the Drama engine (B-170) the way a human reader/player would experience it.
The unit of analysis is a **Drama session** (`DramaSessions.SessionId`): an independent short story consisting of
a prologue/opening (step 1, Kind `Opening`) followed by played steps (Kind `Moment`), each with narrative prose
(`DramaSteps.RendersJson.scene`) plus each principal character's internal thoughts (`positions[].private`) and
covert lines (`positions[].covert`).

**In scope:** the story on the page — accuracy, continuity, style, tone, coherence, emotional effect.
**Out of scope:** the code, prompts, or engine mechanics that produced it. (Engine bugs may be *flagged as
suspicions* with the evidence, but the finding is always about the prose the reader sees.)

## Content context

The story worlds are real-life interactions centered on a husband and wife — relationship dynamics, adult
choices and consequences, erotica-spectrum fiction meant to engage the reader emotionally and erotically.
Analysis treats the material as fiction craft: desire, tension, escalation, consent-in-fiction, and payoff are
legitimate craft dimensions to grade.

## Working protocol (per analysis session) — v2.0 MULTI-PASS

1. User supplies a Drama session id.
2. Extract the full transcript: `powershell -ExecutionPolicy RemoteSigned -File helpers/drama-prose.ps1 -SessionId <id>`
   (writes to `artifacts/tmp/prose-analysis/<id>.md`; optional `-FromStep`/`-ToStep`).
3. Analyze **one step at a time**. After each step analysis: persist notes, report, **stop**, and wait for the
   user to instruct the next step. Never analyze ahead.
4. **Multi-pass per step (v2.0 — every step gets all five passes before grading):**
   - **Pass 1 — cold read:** the fresh-reader experience. Anything the reader must ask about ("what is X?") is
     recorded as a candidate finding (see the *What-is-this? test* below).
   - **Pass 2 — continuity sweep, itemized:** against the ledger, check **every** tracked item: each principal's
     location at step start/end, clothing, drinks/objects in hand, time of day and elapsed time, and **every open
     intention/promise** (see the *Intention tracker* below). Missing or contradicted items are findings — a
     broken promise marked by the prose is a beat; unmarked, it is a continuity error.
   - **Pass 3 — language audit:** every metaphor, nickname, and figure is tested for unaided meaning; every
     repeated construction is counted. No interpretive charity (v1.2).
   - **Pass 4 — template check:** is the step serving a scene template (farce near-miss, knowing confrontation,
     breather) at the character's expense? Is any conversation filler that occupies a character without grounding
     or marked purpose?
   - **Pass 5 — consolidate:** grades, findings with quotes, ledger updates, threads.
5. Every issue cites **evidence**: step number + quoted words. Never invent or paraphrase into existence.
6. Every ~10 steps (and at session end) write an **Arc Checkpoint**; at session end, a final **Arc Verdict**.

### Intention tracker (v2.0)

Every stated intention/promise is a first-class ledger row (`status=open`). Each new step checks ALL open
intentions before grading: `fulfilled` / `broken-and-marked` (prose acknowledges the break — a legitimate beat) /
`broken-unmarked` (automatic finding, hits Continuity and Character). Examples from this session: Ken's
reconnaissance report, Becky's yes-vow, the 2 a.m. appointment, and Ken's "I'll be right behind you" (broken
unmarked in s10 — caught only after operator review; the miss that prompted this protocol change).

### What-is-this? test (v2.0)

Any named thing, figure, or conversation topic that a fresh reader must ask about ("what is the hedge round?",
"what is the bend?", "how does an open window mean anything?") is a finding — regardless of how literary it
sounds. If the analyst can only explain it by constructing context the prose didn't deliver, the construction is
the finding. Three instances before this rule existed: hedge round (L026), window (L049), the bend (L056).

## Where things live

| Artifact | Location |
|---|---|
| This methodology (living doc) | `docs/drama-prose-analysis/METHODOLOGY.md` |
| Per-session analysis notes (persistent, cumulative) | `docs/drama-prose-analysis/sessions/<sessionId>/notes.md` |
| Raw prose dumps (working files, git-ignored) | `artifacts/tmp/prose-analysis/<sessionId>.md` |
| Transcript extractor helper | `helpers/drama-prose.ps1` |
| SQL probe queries | `DreamGenClone.DbQuery/queries/prose-*.sql` |
| Structured scores/ledger (this session's tracking DB) | session SQL DB, tables `pa_*` |

The notes file is the durable record; the `pa_*` tables mirror it for querying. If they ever disagree, the
notes file wins.

## Per-step note format (appended to `notes.md`)

```
## Step <N> - <Kind> - <date>
**One-line summary:** ...
**Scores:** Continuity x/10 - Accuracy x/10 - Character x/10 - Style x/10 - Tone x/10 -
Coherence x/10 - Engagement x/10  (Step avg: x.x)
**What worked:** ...
**Issues:** (each with quoted evidence)
1. ...
**Reader's experience:** the moment-to-moment feel, where attention drifted, what pulled forward.
**Ledger updates:** new facts, changed facts, promise/hook added or resolved.
```

## Grading rubric (each 1–10)

Anchors: 9–10 excellent, publishable; 7–8 solid, small blemishes; 5–6 uneven, noticeable problems;
3–4 poor, pulls the reader out; 1–2 broken.

1. **Continuity** — facts, positions, clothing, time of day, who is present, objects, promises, and prior
   events are remembered and honored. No contradiction with any earlier step.
2. **Accuracy / internal consistency** — within the step: logic of blocking and action, cause-and-effect,
   no teleporting, no impossible simultaneity, no unexplained knowledge (a character acting on something
   they never learned).
3. **Character voice & motivation** — each principal speaks and acts like the established person; internal
   thoughts match behavior; wives/husbands/others stay distinct; growth is earned, not asserted.
4. **Style** — sentence craft, variety, dialogue naturalness, POV discipline (head-hopping?), tense
   consistency, and **repetition**: recycled constructions, verbal tics, over-repeated words or beat shapes
   across steps ("the same joke twice", "another slow nod").
5. **Tone** — consistent with the declared writing style (e.g. `style.sultry`) and with the scene's emotional
   register; tonal whiplash or drifting register is flagged.
6. **Coherence & forward motion** — the step advances the story; no non-sequitur, no standing still, no gap
   where a needed transition was skipped; steps connect ("this follows from that").
7. **Engagement (tension / arousal / emotion)** — does it make the reader *feel* something: tension, desire,
   dread, warmth? Erotica-spectrum criteria: does escalation build believably, does anticipation get its due,
   do payoffs land, is the reader pulled to the next step?

## Cross-step checks (rolling)

- **Continuity Ledger** — durable facts (who, where, wearing what, promises, secrets, times). Updated every step.
- **Open Threads** — hooks planted but not yet paid off; tracked with the step that introduced them.
- **Repetition watch** — tics and recycled constructions tracked across steps; called out with counts.
- **Pacing curve** — a running sense of tempo across the arc (all build / no release; repeated beat shapes;
  the story looping on the same situation).

## Interpretation notes (fixed by operator, 2026-11-28)

- Each Drama session is an independent short story; sessions are never compared for continuity with each other.
- A played session is expected to be **coherent as a whole, beginning to end**: no self-contradiction, the past
  influencing the future, 20–50 steps sustained.
- Sessions lean erotica-spectrum; engagement grading explicitly includes tension and arousal as intended effects.
- Feedback must be honest and critical, not polite. Praise only what earns it.

### Character-preset rendering rules (added 2026-11-29, from operator feedback on Ken/"Oblivious")

- **Oblivious is a perception filter, not a null.** Render it by what the character attends to *instead* of the
  signal — never by asserting "nothing looked wrong." If the scene forces the character's attention onto the
  signal, render the explain-away (the machinery of denial) in front of the reader; the profile trait is that the
  explain-away always wins, never that perception never happens.
- **Do not blend incompatible presets in one character.** E.g. oblivious (never perceives) + watchful/yielding
  (watches and permits) produces a character who reads as *performing* not-knowing — deliberate ignoring — which
  the operator identifies as out of reality. If a story needs a husband who watches and permits, that is a
  different preset; render one coherent filter per character per session.
- **A voyeur-husband cannot be oblivious to flirtation.** The kink makes him hyperaware of exactly those signals;
  render oblivious-voyeur as attention without suspicion (notices everything, files it under "she's having fun").
- **No interpretive charity (added v1.2, operator challenge on s9's window metaphor):** the analyst grades what a
  fresh reader receives, unaided. If a metaphor, nickname, or figure only means something after the analyst
  constructs the mapping, the construction is itself the finding — the figure failed. Test every praised line by
  the operator's standard: "does this make sense?" If not, say so and grade the cost. (Origin: the hedge-round
  nickname, L026, generalized by the window metaphor, L049.)
- **A discovery is one event (added v1.2, operator: "he just left the room... then asks why she's flushed"):** if
  the evidence was fully on stage in scene N, scene N+1 cannot treat lighter evidence as the character's
  awakening. A later confrontation must be marked as a test or a mercy-collapse, and the earlier scene's
  blindness must be rendered as a choice, not a null. Do not split one knowing into two scene templates
  (farce near-miss + knowing confrontation) at the character's expense.

## Changelog

- **1.0 (2026-11-28):** initial version. Rubric of 7 dimensions, per-step protocol, extractor helper
  (`helpers/drama-prose.ps1`), notes layout, ledger/threads/pacing rolling checks.
- **1.1 (2026-11-29):** added Character-preset rendering rules from operator feedback (Ken/"Oblivious"):
  oblivious = perception filter rendered via attention/explain-away, never a null assertion; no blending of
  incompatible presets (oblivious + watchful/yielding reads as deliberate ignoring); voyeur-husband cannot be
  oblivious to flirtation — attention without suspicion.
- **1.2 (2026-11-29):** added the **No interpretive charity** rule after the operator challenged the s9 window
  metaphor and the original analysis was found to have constructed the line's meaning for the engine. The analyst
  grades unaided reader reception; a figure that needs the analyst to build its meaning is itself a finding.
- **2.0 (2026-11-29):** operator directive: "do more passes or make it more detailed — you are missing clear
  things." Protocol upgraded to **five-pass analysis** (cold read / itemized continuity sweep / language audit /
  template check / consolidation) for every step. Added the **Intention tracker** (stated promises are ledger
  rows; every step checks all open ones; broken-unmarked is always a finding — prompted by Ken's "I'll be right
  behind you" (s9) broken unmarked in s10, which the original single-pass analysis missed), the **What-is-this?
  test** (any reference a fresh reader must ask about is a finding: hedge round, window, the bend), and the
  **filler rule** (conversation that occupies a character without grounding or marked purpose is a finding).