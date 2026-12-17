# The watcher's POV — the Covert channel (design detail and discussion)

**Status: operator-directed design, recorded 2026-12-11, no code.** This document persists a design decision the
operator made after the `52b3225c` step-17 failure, so it can become a targeted update rather than being lost in the
session. Tags: `[operator]` (the operator's words/decision), `[journal]` (a session/fact), `[code]` (read in the
implementation), `[spec]` (a design document), `[inference]` (unverified).

**Operator's decision, near-verbatim:**

> "hmm but i think i do want the same scene from his POV, i mean his view of her with the explicit acts what she is
> saying and how it lands with him, what do you think?"

and, on the channel:

> "this covert channel was the intended spot for the watcher, there is not covert actions in the game"

So: **the watcher sees the same act from his own position, and that view is the Covert channel; his reaction is the
Private channel.** The Public scene stays the pair's act.

---

## 1. The channel model this uses `[spec]`

`ARCHITECTURE-V2.md` §12.1 — *Channels and perception*:

| channel | who perceives it |
|---|---|
| **Public** | agents present at the location, subject to line-of-sight |
| **Covert** | the covert action's participants **plus observers whose noticing check succeeded** |
| **Private** | the author only |

§12.1a — *Who writes Public*: the **scene render** is the only Public writer per beat; a rendering **position** writes
**Covert and Private only**; the scene is rendered first, and each position's render sees the public scene as part of its
view; the reader transcript is the scene plus every position's covert and private segments `[spec]`.

The render format is `<public>`, `<covert id="…">`, `<private>`; the channel format is architect-owned configuration
(`channelFormat: { publicTag, covertTag, privateTag }`), with **no hidden tag** `[spec, DATA-MODEL]`. "Hidden/concealed"
is either the **Covert** channel or the **concealment state** (exposed/partly/hidden), not a fourth channel.

The render records: `RenderOutput { AgentId, Public, Covert: {ActionId, Text}[], Private, Raw }`; a position render
(`PositionProse`) keeps `covert: { actionId, text }[]` and `private` `[spec, DATA-MODEL]`.

---

## 2. The existing precedent — the display beats already do this `[code, content]`

`display.knows-she-does-not` and `display.pretends` declare the watcher's hidden watching as a covert action:

```json
"covertActions": [{"id":"watch","actorRole":"husband",
  "description":"He watches the display without giving a sign.","noticing":[]}]
```

Their contract is written for the channel: the scene carries the wife's display; the husband's covert is his hidden
watching; the must-nots include "the wife catching him watching", "any line that tells her he is watching or that he
knows"; the must-include is "he watches, he knows, and she never learns it in this beat. Every line is written from
inside her ignorance." `[code, content]`

That is the model the operator is asking for:
**scene = the act, the watcher's covert = his POV of it, the watcher's private = what it does to him.**

---

## 3. The gap that produced the `52b3225c` step-17 failure `[journal, code]`

The whole `conceal.watcher.*` family and the four `watch.*` beats declare **`covertActions: []`**:

- `conceal.watcher.take`, `conceal.watcher.take.reluctant`, `conceal.watcher.take.predatory`,
- `conceal.watcher.follow`, `conceal.watcher.follow.ashamed`, `conceal.watcher.follow.hunting`,
- `watch.watch`, `watch.pretend`, `watch.join`, `watch.confront`.

So the watcher's hidden prose has no assigned channel. It is forced into the **public scene**, and the contracts become
scene-level must-includes. The measured failure: session `52b3225c` step 17, `conceal.watcher.follow` in the
Secluded Garden, failed `DRAMA-VER-001` with

- `locationDrift`: the page opens in "The Den" but the beat is in "Secluded Garden — Hot Tub Overlook";
- `mustIncludeMissing`: "He follows them … moving through the house **to the room** they have gone into …";
- `mustIncludeMissing`: "Ken comes into **this room** from elsewhere in the house …".

The page itself followed him correctly ("He had come out of the utility room … and out through the garden door"); the
contract was room-centric because it was trying to express a **hidden POV movement as a scene clause**. The Phase 2b
patch (place-agnostic follow clauses + `DepartureLocationIds`) makes the old surface tolerable; the design below removes
the need for that surface.

---

## 4. The design (the decision to implement)

For an act beat where the concealed watcher is live, the plan renders **the pair's act as the Public scene** and **the
husband as a watcher position** carrying:

| channel | content |
|---|---|
| **Public (scene)** | the act as now — her body, the explicit act, what she says, the room, the sounds as the room hears them |
| **Covert (`<covert id="watch">`, husband)** | **his view of the same act**: what he sees of her, the acts as they are in his sightline, what she says as it reaches him, the angle, the darkness, the effort of not being seen. Selective — only what his vantage adds; not a mirror of the public scene. |
| **Private (`<private>`, husband)** | **how it lands**: arousal, jealousy, shame, the thought he cannot put down, the resolve or the failure of it. |

The watcher position's contract should require:

1. the covert shows **what he sees and hears from where he is** — the explicit acts and her words as they reach him;
2. the private shows **how it lands** — the interior response;
3. the pair **never perceive him** in this beat (`noticing: []`; the existing must-nots: "the wife catching him
   watching", "any line that tells her he is watching or that he knows");
4. the public scene stays the pair's act; the watcher's covert never writes Public.

The **movement and the approach** stay on the watcher's own beats (`conceal.watcher.take` / `follow`), which carry the
same `watch` covert action; the **response/decision** stays on the `watch.*` beats (`watch.watch`, `pretend`, `join`,
`confront`), gated on the S4 `watch-response`. The **act beat's watcher position** is the POV of the act; it is not a
second act and it does not spend an act.

---

## 5. Discussion / open decisions

**D-A — which act beats bind the watcher position?**
- Every `act.*` beat while a concealed watcher is live (the `watch` thread / the `concealed` fact / the husband's
  line-of-sight), or only a chosen subset (the acts the watcher can see, the rungs the operator wants the POV on)?
- Recommendation: the acts the watcher can see (the `ConcealmentState.Perceives`/the line-of-sight), so the POV is the
  watcher's actual view, not an omniscient one.

**D-B — the act's watcher position vs the `watch.*` response beat.**
- The act carries his **view**; the `watch.*` carries his **choice** (watch on / pretend / join / confront). Keep both;
  the `watch.*` contract should then render his covert/private for the **response**, not re-render the act's POV.
- Open: does the `watch.watch` beat become the "he keeps watching" response, while the act's watcher position carries the
  sight? Recommendation: yes; the `watch.watch` is the decision to keep watching, the act's covert is what he sees.

**D-C — the follow's public scene.**
- With the POV in the watcher's covert, the `conceal.watcher.follow`'s **public scene** is the pair's place; the follow's
  movement/sight is the watcher's covert. The Phase 2b place-agnostic clauses move to the covert contract; the
  `DepartureLocationIds` check applies only to the scene (the pair's place) and no longer to the watcher's walk.
- The follow's room/garden wording is then the **covert** wording, not the public scene's.

**D-D — perception and facts.**
- `noticing: []` means the pair never see/hear him; the `watch-response` remains the S4 decision; the facts the watcher's
  POV writes (if any) are the watcher's own perceptions, not the pair's knowledge. The `covertLeakCheck` must keep his
  POV out of the public scene; the `CheckAbsentAgents`/the `staged` rules must allow the hidden watcher in his own
  covert but not in the pair's public.
- Open: does the act's watcher position write any fact (a `watched`/`secret-voyeur-watch`), or is the `WatcherPass`'s
  `watch-response` the only fact?

**D-E — the reader/UI.**
- The reader transcript = the scene's public + the husband's covert + his private, in order (§12.1a). The UI styles the
  private; the covert is the "hidden" block the reader gets and the characters do not. The word budgets: the covert and
  private are **position** budgets, not scene budgets `[spec]`.

**D-F — the scene contract ownership.**
- The deterministic verifier checks the **scene** against the first position's contract today (the step-17 failures are
  `agentId: scene`). With a watcher position, the scene's contract must be the **pair's** (the act), and the watcher's
  must-includes (his sight, the private) must be checked on **his position**, not the scene. The `ContractBuilder`'s
  scene-contract rule needs a watcher-aware split: the act's scene contract from the pair's positions; the watcher's
  clauses on his own contract. This is the core code change.

**D-G — the watcher's presence.**
- The act's watcher position is the husband when he is concealed and has line-of-sight (`ConcealmentState.Perceives`),
  the `watch` thread is live, and he is not a participant. If he is a participant, the act's normal positions apply; if he
  is elsewhere, no watcher position. The `SceneThread`/the `WatcherPass`/the `Affordance` stay as they are.

---

## 6. Target updates (the "targeted update" list)

**Content**
- Add the `watch` covert action to the act beats the watcher can see (or to the watcher-aware act variants), and to
  `conceal.watcher.take/follow*` and `watch.*`; use the display beats' shape:
  `{"id":"watch","actorRole":"husband","description":"He watches … without giving a sign.","noticing":[]}`.
- The watcher position's contract: the covert (his view: the acts, what she says, what he sees/hears) + the private
  (how it lands); the must-nots for the pair's unawareness.
- The scene's contract: the act's own must-includes; no watcher room/follow clauses.

**Code**
- `ContractBuilder`: the scene contract from the pair's positions; the watcher position's contract with the
  covert/private obligations; keep `IsHusbandWatcher` naming; the arrival/relocation clauses for the scene vs the
  watcher separately.
- The renderer/prompt: the position render emits `<covert id="watch">` + `<private>`; the `covertActions` drive the
  segment ids; the scene render remains public-only.
- `DeterministicVerifier`: the covert/private checks per position; the scene's must-include from the pair's contract;
  the `covertLeakCheck`; the `CheckAbsentAgents`/the `staged`; the location check on the scene only; the
  `DepartureLocationIds` still useful for the scene's movement (a pair relocation), not the watcher's walk.
- The `WatcherPass`/the S4: unchanged as the `watch-response` decision; the `watch.*` contracts become the response's
  covert/private.
- `StepProse`/the reader transcript: the scene public + each position's covert + private; the private styled; the
  transcript ordering.
- The extraction: the watcher's POV does not write the pair's knowledge; any watcher facts are the watcher's own.

**Docs/tests**
- The `S4WatcherArcTests` (the `watch.*` render only the watcher; the pair bound but no contract) become the POV tests;
  the `DeterministicVerifierTests` for the scene-vs-position contract split; the `display` beats are the fixture
  precedent; the `52b3225c` step-17 page is the regression.
- The acceptance: a night where the act's scene is the pair's, the watcher's covert is his view (the explicit acts, what
  she says, what he sees/hears), the private is the landing, the pair never notice, and the reader gets all three.

---

## 7. Relationship to the D-315 watcher plan

- **D1-a** (the follow reserved at the relocation) stays.
- **D2** (the `watch-response`/`watch.*` reservation) stays.
- **D3** (the discovery guards) stays.
- **Phase 2b** (the place-agnostic follow + `DepartureLocationIds`) becomes a **transitional** fix: with the watcher's
  POV in the covert, the follow's public scene is the pair's, and the follow's hidden movement is the watcher's covert
  text, not a scene must-include. The Phase 2b clauses move to the covert contract.
- The `52b3225c` step-17 failure is the regression that motivates the design; the step's retry after the code change is
  the acceptance.

## 8. Evidence index

- `ARCHITECTURE-V2.md` §12.1/§12.1a (the channels, the single public writer, the position covert/private).
- `DATA-MODEL.md` (`RenderOutput`/`PositionProse`, `channelFormat`, the DB `Channel` values).
- `SCENE-FRAMING-DESIGN.md` §D.5 (the hidden watcher), §D.8 (the watcher leak).
- `content/drama/Storylet/display.knows-she-does-not.md`, `display.pretends.md` (the `watch` covert precedent).
- `content/drama/Storylet/conceal.watcher.*`, `watch.*` (`covertActions: []`, the gap).
- Session `52b3225c-be75-49f0-9ce1-96b22f26efd5` step 17 (the failure) and steps 12-16 (the take/follows/act).
- `DramaStepOrchestrator`/`RepairLoop`/`ContractBuilder`/`DeterministicVerifier`/`WatcherPass` (the current surfaces).

---

## 9. D-417 addendum (2026-12-17, session 83105d9b steps 8-10) - first person and act-first

The channel split in this document stands: the covert is his view, the private is how it lands. What changed:

- the watcher's covert and private are both **first person** (I/me/my);
- for an appended `WatcherPov` position the must-include order is **sight first, vantage second as the limit, speech,
  private landing**; the sight names the act at the beat's register and the finish on a finish beat;
- the hidden-cost requirement moved into the private landing (the separate hidden clause is gone);
- the generic "a position must not retell the scene" rule is explicitly overridden for a watcher cover by
  `DramaPromptBuilder.WatcherCoverRule`;
- the verifier judges the watcher sight clause on the covert - the one position must-include it judges - and reports a
  hiding-place-only or third-person cover as `mustIncludeMissing`;
- the Scene-kind `conceal.watcher.*` family gets the first-person cover only; its trail beat stays the hide.