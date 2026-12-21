# D-316 — the watcher's POV in the Covert channel: implementation handoff

**Status: review + handoff, 2026-12-11, no code.** This document reviews
`WATCHER-POV-COVERT-CHANNEL-DESIGN.md` (the operator's design, recorded 2026-12-11) against the code and the
`52b3225c` journal, and turns it into an ordered work plan. Tags: `[code]` (read in the implementation), `[content]`
(read in `content/drama`), `[journal]` (queried from the session DB), `[spec]` (a design document), `[inference]`
(unverified — never cite as evidence).

**Read with:** `WATCHER-POV-COVERT-CHANNEL-DESIGN.md` (the decision), `WATCHER-HUSBAND-PATH-PLAN.md` (the D-315
plan this extends), `ARCHITECTURE-V2.md` §12.1/§12.1a (the channels).

**The one-line goal.** On a beat where the concealed husband is watching the pair's act, the reader gets **three
layers**: the pair's act as the **Public** scene, **his view of it** in `<covert id="watch">`, and **how it lands** in
`<private>` — and the pair never perceive him.

## Lifecycle correction (2026-12-13) — the watcher return is after the close

The return is downstream of the boundary. In `StateCommitter` the Stage 6a-prelude runs **after**
`SceneBoundary.Apply` has appended `scene-close`; the previous 2d-bis pass ran before it and therefore could never
satisfy `WatcherReturn.SceneCloseFactType`. The Stage 6a release reads the pre-return locations so the husband's move
to his alibi cannot be misread as the pair's separation. An in-act finish no longer closes the scene (the boundary
requires a terminal finish), so it cannot trigger a return either. The watcher acceptance is: pair private → hidden
vantage → budgeted acts with covert POV → terminal finish → resolve → husband back at the wife's believed place →
the wife returns to him. Tests: the two `StateCommitterTests.AClosedEncounter_*` cases and the shared lifecycle
cases; targeted union **78 passed / 0 failed / 1 pre-existing skip**.

**Open-act ownership correction (2026-12-14, D-365).** Session `6064da8e` showed the watcher's own catch-up replacing the
pair's acts: step 9 committed `conceal.watcher.follow` while an act was eligible, and the manager proposed the follow
around the selector's zero-salience suppression. The shared rule is now `StoryletSelector.ApplyLadderOwnsTheOpenAct`
before the D-315/D-316 reservations, plus `AgentDirector` drawable-only candidates (`Eligible && Salience > 0`). A
watcher catch-up remains eligible in the journal but is not drawable while a real ladder act is; the designed
follow-before-finish ordering survives when no real act is available. `StateCommitter.Absorb` now applies authored
`move_to`s before prose integrity, so the trail's declared arrival cannot be overwritten by prose movement.
Targeted lifecycle union: **84 passed / 1 pre-existing failure / 1 skip**; build **0 errors**. The night acceptance
still owes the actual sequence: trail to declared vantage → acts with covert POV → terminal finish → resolve →
watcher release at scene-close → wife return.

---

## 0.0 Status (2026-12-11, implementer)

**W1-W8, W6b, W7 and W12 are IMPLEMENTED; the targeted D-316 batch is 223/223; the acceptance night is not run.**

| item | state |
|---|---|
| W1 the predicate (`Director/WatcherPov.cs`) | **done**, `WatcherPovTests` 9 |
| W2 `PositionKind` + `ScenePositionsOf` + band/cast/dimension notes | **done**, `WatcherPovContractTests` + `ContractBuilderTests` |
| W8/D-317 visible cast (`ActSituationDerivation.Facts`/`PairAlone`) | **done**, `WatcherVisibilityTests` 4 |
| W3 the append (+ precedence) | **done**, `WatcherPovContractTests` 7 |
| W4b the conceal frame wins while he is concealed | **done**, contract test |
| W5 `IncludeMustInclude` + per-contract `PrivateWordTarget` (40-160) | **done**, `DramaPromptBuilderTests` |
| W6 the orchestrator wiring (D-J limit included) | **done** |
| W6b an act never moves the pair | **done** |
| W7 the POV writes no fact (`WatcherPovFacts`) | **done**, `WatcherPovFactsTests` 3 |
| W12 `hides-knows` at commit / narrowed reservation / `watch.watch` retired | **done**, pack `1.9.107` (876) |
| W11 the acceptance night | **in progress** — the app was republished at 13:10 local and **is running**: pack `1.9.107` is applied (`DramaContentPackState`, 875 unchanged + 1 operator-edited skipped) and the new session `9ca16636-fa9d-430b-992d-2387a95de4d8` (created 18:12Z) plans carry the `kind` field, so the running binary has D-316. The session is at step 4 (`om.flirt`); the watch route has not started, so the oracle is not yet readable. |

**Pre-existing reds, not caused by D-316** (reported separately per `AGENTS.md`): `SceneThreadTests` 3 and
`BeatLocationTests` 3, both reproduced from the uncommitted `StoryletSelector`/verifier work already in the tree at
the start of the session (HEAD passes the `BeatLocationTests` pair; this work does not touch their code paths).

---

## 0. The headline of this review

The design is **smaller than it reads**, and its one real blocker is **ruled** (§0.2 — and not the way this review first
proposed):

1. **Most of the plumbing already ships.** The channel format, the per-position covert/private render record, the
   position prompt's covert instruction, the verifier's covert checks, the scene-once payload, and the reader
   transcript with styled covert/private segments are all implemented (`§2`). D-E of the design doc is **done**.
2. **The core change is not in the verifier.** The design doc's D-F says the verifier's scene-vs-position contract
   split is "the core code change". It is not: the verifier already holds the **scene** to `Plans[0].Contract`
   (`DeterministicVerifier.cs:252`), the scene prompt is built from the same position (`DramaStepOrchestrator.cs:2780`),
   and the `ContractBuilder` appends the watcher position **last** (`ContractBuilder.cs:908-915`). The scene contract is
   therefore the pair's **by construction**. What the verifier *does* need is the opposite direction: the scene's
   **staging cast must exclude the watcher** so the pair's scene may not name him (`§3` G5).
3. **The core change is in the plan/contract**: a watcher **position** must exist on the act beat at all. Today it
   does not — and it *cannot* be created by adding a `husband` role to the act content (`§4`). It must be an
   engine-appended position.
4. **The reachability blocker — and its corrected fix (§0.2).** The act beat currently relocates the pair away from
   him on most beats, and the `conceal.watcher.follow` reservation then guarantees the follow (not the act) is the
   next beat — `52b3225c` alternates act/follow/follow/act for exactly this reason (`§9`). The operator's ruling is
   **not** a watcher-conditional gate (that would be "the engine knows he is watching"): the act simply **does not
   move the pair**, a general rule (W6b). The POV is then live on every act he is present for, and no part of the
   pair's plan depends on him.

**The model is in `§0.2`; the decisions are in `§10`.** D-I is ruled (no cap in slice 1); D-H's H1 is **superseded**
by §0.2; D-F/D-J are this review's recommendations, adopted by the work items. Two points still need a one-line
confirmation: **P1** (does the first act of an encounter still move them in?) and **P2** (D-317 must come with this,
because a concealed husband currently flips the pair's scene kind).

**Line numbers** in this document are as of the review. The working tree is being edited concurrently (`DramaStepOrchestrator.cs`
grew during the review), so anchor on the named function or constant, not on the number.

### 0.1 Rulings (operator, 2026-12-11)

| id | ruling |
|---|---|
| **D-I** | **no covert length cap in slice 1** — the contract clause and the verbatim-mirror check are the guard. Re-open if a night shows the covert becoming a second scene. (§8) |
| **slice 1 scope** | **the POV position only** (W1-W7, W6b, W10). The scene-kind reading (D-K) is filed as **D-317** — but see §0.2: the no-difference rule makes it a prerequisite (open point P2). |
| D-F | engine-appended `PositionKind.WatcherPov` — this review's recommendation, adopted by the work items below (content roles are rejected in §4). Needs no further ruling unless the operator disagrees. |
| D-J | an operator-controlled husband gets no POV position in slice 1 — recorded as a known limit, not a defect. |
| ~~D-H~~ | ~~H1, the relocation yields to the watcher~~ — **SUPERSEDED by §0.2.** A watcher-conditional relocation gate is exactly the "the engine knows he is watching" behaviour the operator rejects. Replaced by **W6b** (the act does not move the pair, a general rule). |
| **P2** | **ruled 2026-12-11: W8/D-317 is folded into this slice** — the pair's scene kind and `PairAlone` read the visible cast. |
| **P4** | **ruled 2026-12-11: raise the watcher's private target** — a separate `PrivateWordTarget` on `BeatContract` for `PositionKind.WatcherPov` (proposed 40-160), so "how it lands" has room; the cast keeps 20-80. |
| **P5** | **ruled 2026-12-11: no fluff** — his sight is the act's covert, his reaction is the act's private. `watch.watch` is retired (it is the POV again); `watch.pretend` loses its state monopoly (the knowledge fact moves to the commit); `watch.join`/`watch.confront` stay (they change the world) and only they may reserve the next beat. See §0.4. |

### 0.2 The corrected model: an `act.*` beat is watcher-independent `[operator, 2026-12-11]`

> "they should not be moving, the wife and other actors, even the engine and lets should Not know he is watching, this
> in the intended design for a act.* there should be no difference wheather there is a watcher or not (it should not
> know or try to move them to be private area) as far as they know they are fully private, should be same as if husband
> is Oblivious (not watching) not there, the actors 'think' he is somewhere else"

This supersedes this review's H1 and W4. The act beat's plan is **computed exactly as it would be with no watcher at
all** — and the watcher adds **one rendering position** and nothing else.

1. **No difference.** Same place, same frame, same scene kind, same contracts, same word band, same cast, same
   movement, same everything — with or without him. No watcher-conditional branch may exist anywhere on the pair's
   side. (The single intended difference is that his covert/private render exists at all.)
2. **The pair do not move.** The act does not relocate them; the engine must not "try to move them to be private
   area". A **general** act rule, not a watcher-conditional one — W6b. (The move to a room already has its own beat:
   `world.commit.a-private-room`.)
3. **They believe they are private.** The `conceal` frame stays *verbatim*: "her husband is somewhere else, out of
   sight … write it from her side". That is her belief and it is correct that she holds it; the engine never tells
   them otherwise, and the *scene* never learns he is there. W4 (a `concealed-watch` frame) is **withdrawn** — it
   would make the act different when he watches.
4. **The engine does not act on him.** The pair's plan may not read his concealment or his presence. What §3 G5
   listed as a leak-prevention nicety is now **the correctness rule**: his existence must add no word to the scene
   band, no line to the dimension notes, no name to the staging cast (`PositionKind` marker, W2).
5. **His position is read-only to the scene.** The watcher position renders after the pair's; the pair's scene,
   contract and place are byte-identical to the no-watcher plan. The reader gets his covert/private; the scene does
   not.

**What this changes in the work items:** W4 is dropped; W6a (the H1 gate) is replaced by **W6b** (the act doesn't
relocate the pair — general); the predicate (§6) is unchanged; the scene-side exclusion (W2) is promoted from hygiene
to requirement; and the acceptance's oracle is now "the plan is identical with and without him, plus his position"
(§11).

### 0.4 The response beats after the POV — what is fluff and what is not `[operator, 2026-12-11]`

The operator's objection: "unless `watch` is the full explicit act all over again it is just fluff". Correct — and
the four beats are not one kind. What each actually does `[content]`:

| beat | its scene is | its state is | after the POV |
|---|---|---|---|
| `watch.watch` | his view of the act, again ("show what he sees from where he is") | arousal +2, tension +1 — **and the commit already applied the verdict's own +3/+1** (`WatcherPass.Decide`) | **pure duplicate → retire** |
| `watch.pretend` | he returns composed and says nothing | the ONLY writer of `hides-knows` (his knowledge becomes Secret) + tension/selfRegard | the scene is real *story* (his composure), but its state monopoly is the problem → see §0.4.1 |
| `watch.join` | he steps in | ends his concealment, writes `noticed(wife←husband)` and `consensual-contact` — a **cast/consent change** | **not fluff — keep** |
| `watch.confront` | the confrontation | ends his concealment, writes `discovered` (Public) and a `finish` — **the encounter changes** | **not fluff — keep** |

**The rule that follows:** only a beat that changes the world may take a beat. So the response reservation (D2) is
narrowed to **`join`/`confront` only**; `watch`/`pretend` never reserve and never render (the act carries the sight and
the reaction). `oblivious` stays what it is — a recorded verdict with no beat.

**§0.4.1 — the knowledge fact must move, and it must not flip their scene.** `hides-knows` currently exists only
because `watch.pretend` writes it. If it is never written, the engine thinks he still does not know (his later scenes,
stances and the D-163 knowledge coupling all read it). So the watched act's commit must write it when the verdict is
`watch`/`pretend` ("he knows and conceals it"). **But** writing it flips `SituationKnowledge` to `Secret` →
`SituationStance` to `Watches` → `ActFrames.Select` returns the **`watch` frame** ("he is in the room and excluded from
it: he watches…") — i.e. their scene would be told he is watching, a watcher-conditional difference. So two changes
travel with it:
- **W4b (new):** while he is **concealed**, the pair's frame is the `conceal` frame **regardless of the derived
  knowledge state**. His knowledge is his; their scene is their belief. (A genuinely open/mutual arrangement is not a
  concealed watcher — he is not hidden, and the ordinary frames apply.)
- **W3 precedence:** when the POV is live, the appended position is the **POV** kind (with the covert); the old
  open-watcher append (`frame == watch`) must never win for a concealed agent. Otherwise the fact that he now knows
  would silently downgrade his position to the open-watcher contract, which has no covert at all.


### 0.6 The catch-up beat (D-318, operator "Do A", 2026-12-11)

The first live night (`9ca16636`) never started the watch: the pair slipped away unnoticed at step 6 before any act,
and from then on the take failed only `together(husband, wife)` while the follow failed only `hidden(husband)` — a
deadlock, because nothing ever makes him hidden. The seed was fine (voyeurism 84.01 / attentiveness 77.5; at steps 3-6
the take failed on `fact:intimacy-step` alone). So one new storylet gives the watcher his pre-act move,
**`conceal.watcher.trail`** (cued by `slipped-away` or his own `overheard`; effects `concealed(husband, dark)` +
`move_to(husband, wife)` + tension), with the one-shot **`WatcherTrailPending`** reservation for the step after a slip
(the probe proved the trail otherwise loses the draw to a party beat). Pack `drama-core@1.9.108`. Full record:
`DRAMA-BACKLOG.md` D-318, `DECISIONS.md` (the D-316 addendum), `artifacts/analysis/9ca16636-beat-by-beat-notes.md`.

### 0.5 The belief model — the engine already has it `[operator, 2026-12-11]`

> "the actors have a 'belief of where others are this may not be actually where they are"

**Confirmed, and already built** `[code]`:

- `BelievedPresenceBuilder` (`Rendering/BelievedPresence.cs`) derives, per observer and per beat, exactly one of
  **sight** (target at the scene and not concealed from the observer ⇒ believed = actual, 100), **last-known** (the
  most recent committed `seen` fact's location, confidence `100 - 15×beats`, decaying to 0), or **unknown** (no
  location at all). Its own doc says it "can never fall back to the truth".
- `SightingWriter` never writes a `seen` fact for a concealed target (`SightingWriter.cs:121`), so while he is behind
  the curtain his wife's belief about him does not update: it stays her last sighting and fades.
- Every position's view carries that table (`ViewBuilder.cs:413`), so her prompt already says, in effect, "Ken is
  where you last saw him — or you do not know".

**What follows from the belief model (and what it settles):**

1. **The `conceal` frame is right, and now for the stronger reason.** "Her husband is somewhere else … write it from
   her side" is *her belief*, and the state agrees with it. W4 (a "he is watching" frame) stays withdrawn — it would
   tell her something she does not believe.
2. **The engine's own reading must agree with their belief** (W8/D-317): if the scene kind and `PairAlone` count a
   concealed man as "present", the engine is reading the truth while they read their belief. The visible cast is the
   correct input — a hidden watcher is not an audience.
3. **The pair may name him as *away* — but not today, and for a different reason than this review first said.** The
   deterministic absent-name check is **off in the pack** (`verifier.default`: `"absentNameCheck": false`
   `[content]`; the converter's own note: "The absent-name check is off: it flags any mention of a character who is
   elsewhere"). So `CheckAbsentAgents` does **not** block the scene naming him. What does block it is the renderer
   template the position prompts carry: *"Name only the characters the LOCATION AND PRESENT AGENTS section lists as
   present. Anyone else is elsewhere: do not name them, do not have them act, and do not mention them even in
   dialogue"* (`DramaPromptBuilder` `:128`), plus the model verifier's Perception breach. Under the belief model a
   line like "Ken is in the study" is legitimate; it is currently forbidden by the prompt, not by the deterministic
   check. That is **P3** — whether to allow "believed elsewhere" mentions (a template refinement, not a guard
   change).
4. **The POV must not write the pair's belief.** His covert is his sighting; her belief is hers. No fact from his
   POV may move her belief about where he is (W7/D-D), and no line in his covert may tell her.
5. **His own belief is ordinary sight.** He is at the scene and they are not concealed from him (in the interesting
   case), so his table says "sight" of them — no special case.



---

## 1. The decision being implemented `[operator]`

> "hmm but i think i do want the same scene from his POV, i mean his view of her with the explicit acts what she is
> saying and how it lands with him, what do you think?"
> "this covert channel was the intended spot for the watcher, there is not covert actions in the game"

| channel | content | who writes it |
|---|---|---|
| **Public** (scene) | the pair's act: her body, the act, what she says, the room | the scene render (`Plans[0]`, the pair) |
| **Covert** (`<covert id="watch">`, husband) | **his view of the same act**: what he sees of her, the acts in his sightline, what she says as it reaches him, the angle, the darkness, the effort of not being seen. Selective — only what his vantage adds | the watcher position |
| **Private** (`<private>`, husband) | **how it lands**: arousal, jealousy, shame, the thought he cannot put down, the resolve or its failure | the watcher position |

---

## 2. What already exists (do not rebuild it)

| capability | where | state |
|---|---|---|
| the three channels, architect-owned tags | `ChannelParser` / `EngineSettings.ChannelFormat` (`channelFormat.publicTag/covertTag/privateTag`) | `[code]` shipped |
| a position's covert segments + private in the render record | `RenderRecord(AgentId, Public, Covert, Private, CallIds)`, `CovertSegment(ActionId, Text)` | `[code]` shipped |
| the step payload: scene once + each position's own covert/private/calls | `StepProse.From` / `PositionProse`, `RendersJson` (scene-once shape, legacy reader kept) | `[code]` shipped |
| the position prompt: "public is IGNORED, your material is `<covert>` and `<private>`", one covert segment per planned action, the allowed ids | `DramaPromptBuilder.RendererTemplate` (`:130-133`), `FormatBody` (`:1109-1153`) | `[code]` shipped |
| the verifier's covert checks | `DeterministicVerifier.CheckCovertChannels` (`:594-659`): `unknownCovertAction`, `covertActionMissing`, `covertInPublic`; `CheckPrivateLeak`, `CheckCrossPositionLeak`, `CheckPrivateWordCap` | `[code]` shipped |
| the scene's contract = the first plan position's | `DeterministicVerifier.cs:252` (`Plans[0].Contract`), `DramaStepOrchestrator.BuildScenePrompt` (`:2780`) | `[code]` shipped |
| the reader transcript: scene → each position (own public, covert styled, private styled) → summary | `DramaTranscriptBuilder.BuildSegments` (`:273-295`), `TranscriptEntryView.razor` (`:26-38`, `rw-transcript-covert` / `rw-transcript-private`) | `[code]` shipped — **D-E done** |
| covert facts and their perception | `FactChannels.Covert`, `ViewBuilder.CovertActors` / `Perceives` | `[code]` shipped |
| the precedent: a rendering husband + a `watch` covert action | `display.knows-she-does-not` / `display.pretends`: roles wife/other/husband all render, `covertActions: [{id:"watch", actorRole:"husband", noticing:[]}]`, effects `fact('watched', …, channel:'Covert')` | `[content]` |
| a watcher position builder (but for the OPEN watcher) | `ContractBuilder.WatcherPosition` (`:1884-1899`), `WatcherWordTarget` 80-150, `WatcherPovClause`, `WatcherNoPartClause/NoJoinClause`, appended at `:908-915` | `[code]` exists, gated on the `watch` frame |
| the S4 arc | `WatcherPass.Witnesses`/`Decide`, the `watch-response` fact at commit (`StateCommitter.cs:656-732`), the `watch.*` reservation (`StoryletSelector.ApplyWatchResponseReservation`) | `[code]` shipped (D-315) |

**Consequence:** the render, the prompt format, the parse, the verifier's covert rules, the journal payload and the
UI need **no change** for the POV. The work is to (a) make a watcher position exist on the act beat, (b) give it the
right contract, and (c) keep it out of the pair's scene-side lists.

---

## 3. The gap, in code terms

**G1 — no watcher position on an act beat.** The append is gated on `frame is { Id: "watch" }`
(`ContractBuilder.cs:910`), and that frame is only selected for an **open** watcher — knowledge `Open`/`Secret` and
stance `Watches` (`ActFrames.cs:72-80`, `Select` `:114-142`). The concealed watcher's knowledge is `Unaware`:
`SituationKnowledge.Of` returns `Unaware` unless `knows-she-does-not` / `hides-knows` / `mutual-pretense` / `accepted`
/ `encouragement-known` is committed (`SituationKnowledge.cs:54-78`), and `conceal.watcher.take*` writes none of them.
`[code]` Journal: in `52b3225c` the acts at steps 16/18/20/23 carry exactly two positions, wife and other; no husband
position `[journal]`.

**G2 — the conceal frame says he is elsewhere — and that is CORRECT (the operator's ruling, §0.2).** The same
`Unaware` knowledge selects the `conceal` frame: *"Nobody knows where she is: her husband is somewhere else, out of
sight, with a wall or a door between them, and the beat is what happens away from him. Write it from her side."*
(`ActFrames.cs:90-98`), and it landed on every act of `52b3225c` `[journal]`. This is **her belief**, and it is right
that she holds it. Do **not** replace it (§0.2.3): a "he is watching" frame would make the act different when a watcher
is present, which is the thing the operator forbids. The pair's side stays exactly as the no-watcher night.

**G3 — content cannot declare the covert action for him.** The act rows have no husband role (`act.oral.mutual`:
`roles: wife, other` `[content]`), and the catalog refuses a covert action whose `actorRole` is not a declared role
(`CatalogValidator.ValidateStoryletReferences`, `:762-773`) `[code]`.

**G4 — a `renders:false` husband role is worse than it looks.** Even if the validator were relaxed, the orchestrator
computes `husbandInTheAct` as *"the storylet declares a husband role"* (`DramaStepOrchestrator.cs:1334-1335`) →
`SceneStance.Participates` → every knowledge/frame derivation changes; `BoundAgentIds` (the rendered positions) would
include him, so `CheckAbsentAgents` would stop refusing the pair's scene naming him; and `CheckBoundRolesPresent`
would demand him at the scene on acts where he is away. `[code]` **Content roles are the wrong mechanism.**

**G5 — the scene-side lists would absorb him.** Two places read "the plan's positions" as "the scene's cast" and
would change the PAIR's prompt when he is appended:
- `ContractBuilder.SceneWordTarget` sums every position's word band (`:1020-1048`) → the scene's band grows by his
  80-150 words, on the one prompt that must stay the pair's.
- `DimensionBandLexicon.Notes(plan.Positions, …)` (`DramaStepOrchestrator.cs:2785`) → his arousal/tension would be
  described in the scene prompt.
`[code]` Both need an explicit "scene cast = positions minus watchers" filter.

**A third leak this review first assumed does NOT exist.** `RepairLoop` passes every rendered engine position as
`BoundAgentIds`, and `CheckAbsentAgents` treats those as visible — but the pack turns that check **off**
(`verifier.default`: `"absentNameCheck": false` `[content]`), so the pair's scene would not be blocked from naming
him by that path. The *prompt template* still tells the writer not to name absent characters (`:128`), which is the
real (and correct, for the pair) guard. Keeping the watcher out of `BoundAgentIds` is therefore **hygiene, not the
leak fix**; the word band and the dimension notes are the substantive part of W2.

**G6 — a position prompt carries no must-include.** `ContractBody` calls
`ContractBuilder.Render(contract, includeWordTarget: false, includeMustInclude: false)` (`DramaPromptBuilder.cs:1077-1079`,
D-179): the must-include is the scene's direction. So the POV instruction cannot ride on `WatcherPosition`'s existing
`MustInclude` — it would never reach his prompt. `[code]`

**G7 — there is no contract for him on the act beat.** `conceal.watcher.*` and `watch.*` are his own beats and their
contracts are about his take/follow/response, not about a POV of an act that is not his. `[code]`/`[content]`

---

## 4. The mechanism: an engine-appended watcher position

**Rejected: content roles** (G3/G4 — wide blast radius: stance, presence, absent-name, bound-present).

**Chosen: an engine-appended `PositionPlan`, last, with a watcher contract** — the same shape as the existing open
watcher (`ContractBuilder.WatcherPosition`), extended for the concealed case. This is exactly the design doc's
"the act's watcher position is the POV of the act; it is not a second act and it does not spend an act".

Shape:

```
PositionPlan(AgentId: husband, Control: Engine, Contract: <watcher POV contract>, Kind: PositionKind.WatcherPov)
```

- `PositionKind` is a new optional field on `PositionPlan` (`PlanRecords.cs:113`) — `Scene` (default, so every
  journaled plan reads as before) or `WatcherPov`. It is plan data, so a replay and the transcript read the same
  answer.
- The position is appended **after** the role positions, so `Plans[0]` stays the pair's and the scene contract, the
  scene prompt's contract, the transcript order and the reader's "the scene carries the beat" all stay as they are.
- Appended **only when the watcher is engine-controlled** (`WatcherControl == Engine`): an operator-controlled
  husband's text is public by design (`ARCHITECTURE-V2 §12.3`) and the verifier does not parse channels for an
  operator position (`DeterministicVerifier.cs:209-214`) — the POV channel cannot be produced for him. Open (D-J).
- It does **not** get: the finish clause, the group clauses, the arrival/relocation clauses, the `one-act`/`no
  orgasm` prohibitions, or the pair's must-nots. It gets the watcher's own contract (§5).
- The covert id is **`watch`** — the display precedent's id `[content]`, so `<covert id="watch">` reads the same in
  every family.

---

## 5. The watcher position's contract (draft)

> **D-417 (2026-12-17, session `83105d9b` steps 8-10) supersedes the draft's order:** the sight is first, the vantage is
> the limit after it, the hidden cost is in the private, and the watcher's covert and private are first person. The draft
> below is the 2026-12-11 starting point; see `DRAMA-BACKLOG.md` D-417 for the landed shape.

`ContractBuilder.WatcherPosition` already exists for the open watcher (`:1884-1899`) with
`[frame.Clause, WatcherPovClause, WatcherNoPartClause]` / `[WatcherNoJoinClause]` and the 80-150 band. The POV version
reuses the shape and changes the content:

**MustInclude** (rendered only when the prompt builder is told to include it — §7 W5):
1. *What he sees.* "This is what he sees from where he is: her body at that angle, the act as it happens in his
   sightline, the part of her the room hides from him. Only what his vantage adds — do not retell the scene, and do
   not write what he cannot see from there."
2. *What she says as it reaches him.* "What she says reaches him as sound across the room, not as a line spoken to
   him: the words as he hears them, what he can and cannot make out."
3. *The effort of not being seen.* "The cost of staying hidden: the angle he holds, the darkness, the stillness, the
   breath he does not take."
4. *How it lands (the private).* "The private carries how it lands — arousal, jealousy, shame, the thought he cannot
   put down. It is his body and his mind, not the room's."

**MustNot** (already rendered — `Render` always emits the must-not):
1. "the pair seeing or hearing him in this beat" (the existing concealment rule; the design's item 3).
2. "him touching either of them, speaking to them, or taking part in the act".
3. "any line in which she or the other man knows he is watching".

**Do NOT put "a discovery of the affair" on this contract.** Two reasons `[code]`: the clause would be dead weight
here (he *is* seeing it for the first time — that is the beat), and `DiscoveryProse` matches the UNQUALIFIED clause
exactly (`DiscoveryProse.cs:39-40`) and then looks for the writer's own sighting words ("stopped cold", "walked in
on") in the render; the watcher's covert is *all* sighting vocabulary, so a unit test or a no-scene path that checks
his contract would reject the correct render. The discovery that must not happen is the PAIR noticing him, and that is
MustNot 1 plus the scene's absent-name check. The *state* side (his covert must not mint a `discovered` fact) is W7.

**CovertActionIds** `["watch"]`; **NoticedActionIds** `[]`; **WordTarget** `WatcherWordTarget` (80-150);
**StopCondition** "His part ends when the beat ends."

The design's "not a mirror of the public scene" is **already enforceable**: `CheckCovertChannels` rejects a covert
segment that appears verbatim in the public text (`covertInPublic`, `:624-633`) `[code]`. That check is the
enforcement; a "do not retell the scene" must-not clause would be a second, lexical one — clause 1 of the
must-include already instructs the writer.

---

## 6. The watcher-live predicate (pure, new)

The design's D-G, written as one function so both the contract builder and the scene-side filters read the same
answer. Suggested home: `DreamGenClone.Domain/RolePlay/Drama/Director/WatcherPov.cs`.

```
string? WatcherPovAgentId(
    DramaState state, string sceneLocationId, StoryletEntry storylet,
    IReadOnlyDictionary<string,string> bindings, ConcealmentState concealment,
    IReadOnlyCollection<string> arrivedAgentIds)
```

True only when **all** of:
1. the cast has a husband role and his agent id is known (`DramaRoles.Husband`);
2. `concealment.IsConcealed(husband)` — he is hiding himself, not the pair under `cover`
   (`Concealment.IsConcealed`; a dyad `cover` hides both of them and grants no third party cover);
3. he is **at the beat's scene location** (the scene the pair's plan resolved — with W6b, an act inside an open
   encounter keeps the place they are already in, so this is normally true);
4. `concealment.Perceives(husband, wife)` **or** `Perceives(husband, other)` — he can see at least one participant
   (a pair under their own `cover` is not visible to him, which is the point of the two fact types);
5. the beat is an **encounter beat**: it writes an `intimacy-step` or a `finish` (the same evidence set
   `WatcherPass.EvidenceFactTypes` uses) — otherwise the POV is a watch of nothing;
6. he is **not** a rendering role of the beat (`storylet.Roles` has no rendering `husband`) — on
   `conceal.watcher.*`/`watch.*` he already owns the beat;
7. his cast control is engine (D-J).

Return `null` otherwise — never a guess, never a default.

---

## 7. The work items (ordered; each is independently testable)

### W1 — the predicate
`Director/WatcherPov.cs` + `WatcherPovTests` (a table over conditions 1-7: concealed/no, co-located/no, covered
pair, non-encounter beat, already-a-role, operator control). Pure, no I/O.

### W2 — `PositionPlan.Kind` + the scene-side exclusion (now the correctness rule, §0.2.4)
The pair's side must be **identical** with and without him. His presence may not add a word, a line or a name:
- `PlanRecords.cs:113`: `PositionKind Kind = PositionKind.Scene` on `PositionPlan` (default keeps every old plan and
  every old payload readable).
- `ContractBuilder.SceneWordTarget`/`SceneWordBand` (`:1020-1063`): sum only `Scene` positions; a plan with no
  scene position throws `DRAMA-CFG-002` (never a zero band).
- `RepairLoop` (`:340-365`): `BoundAgentIds` = rendered positions with `Kind == Scene` — **hygiene**, not the leak
  fix: the pack disables the absent-name check (`absentNameCheck: false`), so this only keeps the verifier's notion of
  "the scene's staged cast" honest for `CheckBoundRolesPresent` and for any future policy that re-enables it.
- `DramaStepOrchestrator.BuildScenePrompt` (`:2785`): `DimensionBandLexicon.Notes` over the scene positions only —
  **the substantive half**: his state must not be described to the pair's writer.
- Also audit `PresentAgents(... stagedAgentIds: plan.RoleBindings.Values)` (`:2759`): it already excludes him because he
  is not a role binding — assert that with a test rather than leaving it to the RoleBindings set.
- Tests: `ContractBuilderTests.TheSceneWordBand_DoesNotCountAWatcherPosition`,
  `DeterministicVerifierTests.APositionThatIsNotSceneCast_DoesNotExcuseNamingTheWatcher`,
  `DramaPromptBuilderTests.TheScenePrompt_IsIdenticalWithAndWithoutAConcealedWatcher` (same contract, same band, same
  cast — the no-difference test).

### W3 — the append (the only difference the watcher makes)
`ContractBuilder.Build` (`:908-915`): keep the existing open-watcher append; add a second branch for
`request.WatcherPovAgentId` (a **new** request field, distinct from `WatcherAgentId`, so the two paths can never
collide) that appends `WatcherPovPosition(request)` when the agent is not already a position.
**Precedence (P5/W12):** when the POV is live the appended position is the **POV** kind. The old append is gated on
`frame == watch`, and after W12 that frame can appear for a concealed agent whose knowledge just became `Secret` —
it must not win (it has no covert at all). The branch order is: POV first, open-watcher second.
Tests: `WatcherPovContractTests` (an act storylet + a watcher id → a third position, last, with the covert id and the
must-nots; no watch frame needed) + **`ThePairPositionsAreByteIdenticalWithAndWithoutTheWatcher`** — the pair's
contracts, the scene contract, the band and the place do not change when he is appended.

### W4 — WITHDRAWN (no frame change)
A `concealed-watch` frame would make the act different when he watches. The `conceal` frame stays verbatim; it is her
belief. Test (the guard): `ContractBuilderTests.AnActUnderAConcealedWatcher_CarriesTheSameFrameAsWithoutHim`.

### W4b — while he is concealed, their frame is `conceal` regardless of his knowledge
`ActFrames.Select` picks the **`watch` frame** for knowledge `Secret`/`Open` + stance `Watches` (`ActFrames.cs:72-80`,
`:114-142`) `[code]`. Once W12 makes the watched act record `hides-knows` (his knowledge becomes `Secret`), every later
act of the same watch would select the `watch` frame — *"he is in the room and excluded from it: he watches…"* — and
their scene would be told he is watching: a watcher-conditional difference, the exact defect §0.2 forbids.
Rule: **a concealed watcher's presence never upgrades the pair's frame**; the pair's scene stays `conceal` while he is
hidden, whatever he knows. A genuinely open/mutual arrangement is not this case (he is not concealed, the ordinary
frames apply).
Tests: `ContractBuilderTests.AnActAfterTheWatcherLearned_CarriesTheConcealFrameNotTheWatchFrame`.

### W5 — the POV must-include must reach his prompt, and his private target is raised (P4)
`RenderPromptRequest` (`DramaPromptBuilder.cs:63-78`) gains `bool IncludeMustInclude = false`;
`ContractBody` passes it to `ContractBuilder.Render`. `BuildRepairPositions` (`DramaStepOrchestrator.cs:2627`) sets it
true for `PositionKind.WatcherPov` only. No other position changes (D-179 stays for the cast).

**P4 (ruled):** `BeatContract` gains an optional `PrivateWordTarget` (default = the global `PrivateWordTarget`
20-80); the watcher POV contract sets **40-160**; `CheckPrivateWordCap` reads the contract's target instead of the
constant, and `ContractBody`'s "Private words" line prints the contract's. The cast keeps 20-80.
Tests: `DramaPromptBuilderTests.AWatcherPosition_IsGivenItsPovClauses_AndTheSceneIsNot` +
`ACastPosition_StillGetsNoMustInclude` + `DeterministicVerifierTests.AWatcherPositionsPrivateUpTo160Words_Passes`.

**The same must-include gap already exists for the OPEN watcher** `[code]`: `WatcherPosition`
(`ContractBuilder.cs:1884-1899`) builds its contract with `[frame.Clause, WatcherPovClause, WatcherNoPartClause]` as
must-include, and a position prompt never renders must-include (D-179) — so the existing `watch`-frame watcher renders
with only his must-nots and no "write it from his side" instruction. Fix it in the same pass (the same flag for both
watcher kinds); it is one line and it is the same bug.

### W6 — the orchestrator wiring
`DramaStepOrchestrator.cs:1323-1346`: compute the predicate once (the concealment state is already built nearby) and
pass `WatcherPovAgentId` + `WatcherPovControl` in the `ContractRequest` (`:1374-1429`). Journal nothing extra: the
position is in the plan. The computation must not feed anything else: no scene location, no frame, no brief, no kind.

### W6b — an `act.*` beat never moves the pair (the general rule, §0.2.2) — replaces the withdrawn W6a
The relocation block (`DramaStepOrchestrator.cs:1049-1080`) applies the storylet's declared relocation on every act. The
content mostly declares `private-if-needed` (76 of the act rows), which still walks them when the current place is
"not private enough": in `52b3225c` steps 16/18/20 walked the pair garden → den → garden mid-encounter `[journal]`,
while the same contracts say *"Continue the encounter already open: this beat is the next part of the same act, not a
cut back to the party and not a restart of the moment"* `[journal]` — the beat contradicts itself. The one row that
declares `private-room` is not an act at all: **`world.commit.a-private-room`**, the world beat that takes them to the
room. So the content already has its "move them somewhere private" beat; the acts are the part that should not move.

The rule:

> An `act.*` beat **never** relocates the pair and records no arrival: it happens where the pair already are. The move
> to a private room is the world/commitment beat (or the act's own `cover`), never the act itself.

Safe because every act already gates on the place being private enough, covered, or slipped away before it can be
selected (`act.oral.mutual`'s own precondition: `exists(cover) or exists(slipped-away) or location(wife).privacy >= 50`
`[content]`), so removing the move cannot make an act happen anywhere its own gates rejected — it only stops the
walk.

Implementation: the refusal shape the `CrossedAndRefused` branch already uses (`allowRelocation: false` +
`arrivedAgentIds = []` + `relocationApplied = false`), decided by the beat being an **act** — **not** by anything
about the watcher. That is what keeps the POV live without the engine knowing he is watching: the pair never leave
him because they never leave at all.
Tests: `ActRelocationTests.AnActNeverRelocatesThePair` (the scene keeps the pair's place, `arrivedAgentIds` empty,
`relocationApplied` false) + `TheCommitmentWorldBeat_StillRelocates` (`world.commit.a-private-room`) +
`ANonActBeat_StillRelocates` (a `brief.*`/`world.*` relocation is untouched) + the `52b3225c` shape as a fixture
(steps 16/18/20 keep one place).
**P1**: resolved by the evidence above — no `act.*` moves the pair, the move is the commitment beat. Say if you want
the opening act kept as an exception.

### W7 — the verifier and the prose gate
- No new covert check is needed (W2 covers the cast split; `CheckCovertChannels` covers the segment).
- The **prose gate** is the one new question: `BuildExtractionPositions` hands the extraction every position's
  covert+private (`DramaStepOrchestrator.cs:4383-4422`) `[code]`, so his covert is extraction input. The extractor
  could write `discovered`/`found-out` from it — a knowledge state change on an act beat whose contract has no such
  clause (the must-not family check reads `plan.Positions[0]`, the pair's, `FactReconciler` via
  `RunProseGateAsync`). Decide D-D: forbid it (recommended) by having the gate read the watcher position's contract
  for the knowledge/discovery fact families, or allow it (his discovery is real and flips the night to `Secret`).
- **A `channel: 'Covert'` fact from his POV would be perceived by nobody** `[code]`: `StateCommitter`'s covert
  perceivers are built from the STORYLET's `covertActions` plus successful noticing (`StateCommitter.cs:1431-1451`),
  and the engine-authored `watch` action is not in the storylet. So a Covert fact grounded in his covert text (the
  `display.*` precedent writes `watched` on Covert) becomes a silent black hole — it exists and no one, himself
  included, perceives it. Either forbid Covert facts on the watcher POV (consistent with D-D "no fact") or register
  the watcher covert action for perception. Do not ship it unnoticed.
- Tests: `FactReconcilerTests.AWatchedActsCovertGroundsNoDiscovery` (if D-D = forbid) and a
  `StateCommitterTests` case for the covert-perceiver registration (if D-D = allow).

### W8 — the scene kind: now a PREREQUISITE (was D-317)
`SceneSituationFacts` (`DramaStepOrchestrator.cs:3631-3689`) builds `present` from `AgentPresence.Present` without
looking at `Concealed` (`:3663-3669`), and `ActSituationDerivation.Derive` returns **facade** when `HusbandPresent`
(`ActSituationDerivation.cs:172-176`) `[code]`. So a concealed, co-located husband already makes the pair's act derive
**facade** (budget, finish flag, the shared-space prohibition, the facade vocabulary) — a watcher-conditional
difference in the pair's plan, i.e. exactly what §0.2 forbids. Fix: the scene-kind readings use the **visible** cast
(`Present && !Concealed`): a hidden watcher is not an audience.

That fix must also cover the **brief's own presence readings**, which are a second watcher-conditional input:
`pairAlone` is passed to `SceneBriefBuilder` and decides the concealment band when no state reading exists
(`SceneBriefBuilder.cs:106-110`: alone → `Hidden`, otherwise `Exposed`), so a hidden husband in the room changes the
band, the place limit and the exposure the brief prints. The same "visible cast" rule applies to `PairAlone` and to
the `SituationModifiers`/`SceneBrief` inputs that read it.

**The operator's scope ruling put this in D-317, but the no-difference rule makes it a prerequisite for D-316**: without
it, the pair's plan changes when he hides in the room. **P2** (§9) asks for the one-line confirmation to pull it into
slice 1. It moves no content and no pack.

### W9 — content (slice 2, not slice 1)
No content change is required for the POV itself, and §0.2 forbids any watcher-conditional content. Slice 2
candidates: decide whether `watch.*` keeps its public POV or gains a covert of its own (D-B), and (only if W6b's rule
needs it) whether the act rows' `relocation: private-room` declaration should be removed from the continuation acts
rather than refused in code — today W6b does it in code so 120 rows stay untouched.

### W10 — tests (the named set)
- `WatcherPovTests` (W1 + the W6b cases), `WatcherPovContractTests` (W3, including the pair-positions-identical test),
  the frame guard (W4), the prompt tests (W5), `ContractBuilderTests`/`DeterministicVerifierTests` (W2),
  `SceneSituationTests` (W8).
- The no-difference test is the spine: build the same act beat twice — with and without the concealed watcher — and
  assert the pair's positions, the scene contract, the scene band, the scene cast, the frame, the place and the
  arrivals are **equal**; only the appended position differs.
- The integration fixture: an act storylet + `concealed(husband)` + co-location → `ContractBuilder` → a third
  position with `CovertActionIds = ["watch"]`, the scene contract still the wife's; then a verifier pass where the
  scene names Ken → `absentAgentNamed` fires.
- The `52b3225c` step-17 page stays the regression for the **follow** contract (D-315 Phase 2b), not for the POV.

### W11 — the acceptance night
One session, not a replay (`52b3225c`'s steps are pinned). Preconditions and oracle in §11.

### W12 — the response re-scope (P5, §0.4)
The three pieces, in order:
1. **`hides-knows` at the watched act's commit.** In `StateCommitter`'s watcher pass (`:656-732`), after writing the
   `watch-response` fact, write `hides-knows {a: husband, b: wife}` (Private) when the verdict is `watch` or `pretend`
   — he knows and conceals it. `oblivious` writes nothing (he registered nothing), `confront`/`join` will write the
   discovery/contact in their own beats. This is what keeps the D-163 knowledge coupling honest without a beat.
2. **Narrow the reservation.** `ApplyWatchResponseReservation` (`StoryletSelector.cs:3543-3591`) reserves only
   `watch.join`/`watch.confront`. `SelectionRequest.WatchResponsePending` becomes the response id (or a set) so the
   selector can tell them apart; `watch`/`pretend` never reserve, so the pair's ladder never pauses for a reaction.
3. **Content:** retire `watch.watch` (its scene is the act's POV again, and its +2/+1 duplicates the verdict's own
   effects); keep `watch.pretend`, `watch.join`, `watch.confront`. `watch.pretend` is now optional story (his
   composure), no longer the owner of `hides-knows`, and it must not be reserved. Pack bump + reseed (`tmp/refresh-pack.ps1`).
Tests: `StateCommitterTests.AWatchedAct_RecordsThatTheHusbandHidesWhatHeKnows` (watch/pretend, not oblivious);
`WatcherResponseReservationTests` (a `confront` verdict reserves; a `watch` verdict does not);
`S4WatcherArcTests` updated to three beats (and the pack-validity check that `watch.watch` is gone).

---

## 8. The covert's length (D-I) — ruled: no cap in slice 1

The private channel is capped at 80 words (`ContractBuilder.PrivateWordTarget`, enforced by
`CheckPrivateWordCap`) `[code]`. The covert has **no cap** when a scene exists (the position's word band is skipped on
the scene path, `DeterministicVerifier.cs:349-371`). **Ruled 2026-12-11: keep it uncapped in slice 1.** The guards are
the contract's "only what his vantage adds — do not retell the scene" and the verifier's `covertInPublic` (a covert
segment that appears verbatim in the public text is a `Leak` violation).

Re-open condition (for the acceptance): if a night's covert reads as a second scene — long, and re-narrating the act
rather than his angle on it — add a covert target of 40-120 words with the private cap's shape (advisory floor, hard
ceiling, a `Style` violation naming the target). The design doc says only "the covert and private are **position**
budgets, not scene budgets"; the number is exactly what this ruling leaves open.

---

## 9. The reachability problem — and the operator's rule (W6b)

**The evidence.** `52b3225c` (the watch-route session) alternates:

| step | beat | scene place | his position |
|---|---|---|---|
| 14 | `conceal.watcher.follow` | den | husband only |
| 15 | `conceal.watcher.follow.ashamed` | den | husband only |
| 16 | `act.oral.mutual` | **garden** (relocated) | **absent** |
| 17 | `conceal.watcher.follow` | garden | husband only |
| 18 | `act.penetrative.lap` | **den** (relocated) | **absent** |
| 19 | `conceal.watcher.follow.ashamed` | den | husband only |
| 20 | `act.penetrative.legs-up` | **garden** (relocated) | **absent** |
| 21 | `conceal.watcher.follow` | garden | husband only |
| 22 | `conceal.watcher.follow` | garden | husband only |
| 23 | `act.bare-skin` | garden | **absent** |

`[journal]` (the `PlanJson`'s `sceneLocationId` and `positions` per step). The last row matters: at step 23 he **is**
co-located (the follows at 21/22 brought him to the garden), so its missing POV is the **mechanism gap alone** (G1) —
proof that the append is the first thing to build. Steps 16/18/20 are the **reachability** gap: the act moved the pair
away from him.

**Why.** The act declares `relocation: private-room` and takes the pair to the best private **room**; the scene is
the destination; he is not moved by anyone else's beat, so at plan time he is not at the scene location (condition 3
of §6 fails). Then the pair are separated, so at the next selection `conceal.watcher.follow` is eligible and
`ApplyWatcherFollowReservation` (`StoryletSelector.cs:3487-3535`) reserves it and **excludes every other candidate**
— the follow is *guaranteed*, not drawn. `[code]` `[journal]` So the loop is: act (away from him) → follow → act
(away again) → follow …

**The pair are also contradicting themselves.** The same act contracts carry *"Continue the encounter already open:
this beat is the next part of the same act, not a cut back to the party and not a restart of the moment"* while the
beat walks them to a different room `[journal]`. A mid-encounter move is the defect, independent of the watcher.

**The operator's rule (§0.2.2, W6b):** an `act.*` beat inside an open encounter **does not move the pair**, and the
engine does not try to take them somewhere private. No watcher condition anywhere in that decision — the pair's night
is identical with or without him, and they simply never leave the room he is in.

**Why this is the right fix and not H1.** H1 (this review's first proposal, now **withdrawn**) suppressed the
relocation *when a concealed watcher was in the place* — a watcher-conditional branch, i.e. the engine reacting to
him. The operator rejects exactly that: "even the engine … should Not know he is watching". W6b is a general act-chain
rule; the POV then follows for free.

**P1 — resolved by the content.** The "move them to a private room" beat already exists and is not an act:
`world.commit.a-private-room` declares `relocation: private-room`, while 76 act rows declare the weaker
`private-if-needed` `[content]`. And every act already gates on privacy/cover/slip before it can be selected, so the
move adds a walk, never a permission. W6b therefore says **no `act.*` ever relocates**; the exception to confirm is
the reverse one — whether the *opening* act should keep its move (recommended: no, the world beat owns it).

**P2 — D-317 must come with this.** A concealed, co-located husband currently flips the pair's scene kind from
`private` to `facade` (`ActSituationDerivation.Derive`, `HusbandPresent`, `:172-176`; `SceneSituationFacts` counts a
concealed agent as present, `:3663-3669`) `[code]`. That is a watcher-conditional difference in the pair's plan — the
no-difference rule forbids it, so the operator's "separate item" split (option 2) cannot survive D-316's acceptance
without it. W8 is therefore a prerequisite; the one-line confirmation is asked in P2.

**Considered and rejected** (for the record): H1 (the conditional relocation gate — rejected by §0.2); H2 (the plan
moves the watcher with the pair and his covert stages the walk — rejected: it changes the pair's plan *and* gives the
state a movement no scene shows); H3 (no change — rejected: the POV would appear on roughly one act in four, and the
act/follow churn stays).

---

## 10. Decisions

| id | question | state |
|---|---|---|
| **D-A** | which beats bind the watcher position | **recommend**: every encounter beat (writes `intimacy-step` or `finish`) where §6 holds — not every act beat, and not the `conceal.watcher.*`/`watch.*` beats (he owns those). |
| **D-B** | the act's POV vs the `watch.*` response | **RULED 2026-12-11 (P5): "no fluff"** — the act's covert is his sight, its private (40-160 words) is the reaction; `watch.watch` is retired, `watch.pretend` no longer owns `hides-knows`, and only `watch.join`/`watch.confront` (world changes) may reserve a beat. §0.4, W12. |
| **D-C** | the follow's public scene | **resolved by §0.2**: the follow stays the beat for a **non-act** separation (a `brief.slip-away`, a world move) and keeps its own scene; during an open encounter the pair never separate (W6b), so the follow is simply not eligible there. Nothing moves to the covert in slice 1. |
| **D-D** | perception and facts | **recommend**: the POV writes no fact; the `watch-response` (Backstory) and the `watch.*` effects stay the only watcher facts; the prose gate must not accept a `discovered`/`found-out` from his covert on an act beat (W7). His sight is prose, not state. |
| **D-E** | reader/UI | **DONE** — the transcript and the styles already render scene → covert → private (§2). Nothing to do. |
| **D-F** | the scene-contract ownership | **resolved**: `Plans[0]` stays the pair's; the verifier needs no split; the work is the **cast split** (`BoundAgentIds`, word band, dimension notes) — W2. |
| **D-G** | the watcher's presence | **resolved**: §6's predicate. |
| ~~D-H~~ | ~~the reachability~~ | **SUPERSEDED by §0.2**: no watcher-conditional relocation. The fix is W6b (an act inside an open encounter does not move the pair — a general rule). **P1**: does the OPENING act still relocate? |
| **D-I** | the covert segment's length budget | **RULED 2026-12-11: no cap in slice 1**; the contract clause + `covertInPublic` are the guard; re-open if a night shows a second scene (§8). |
| **D-J** | an operator-controlled husband | **recommend**: no POV position in slice 1 (his text is public by design; the channel parser does not run for an operator position). Record as a known limit. |
| **D-K** | the scene kind when he is concealed | **RULED 2026-12-11 (P2): folded into this slice** — W8 reads the visible cast (kind + `PairAlone`); D-317 becomes a pointer to W8, not a separate item. |

---

## 11. Verification and acceptance

**Targeted tests only** (`AGENTS.md`): the W1-W8 + W6b classes; no full suite.

**The acceptance night** (the operator's app; the harness only if asked, `--runs 1`):

*Preconditions* — the night must take the **watch route**: the husband present and disposed to watch, the pair's act
in his vicinity (not `brief.slip-away`; `slipped-away {how: unnoticed}` makes the watcher family ineligible — the
`06a67cfb` counter-example in `WATCHER-HUSBAND-PATH-PLAN.md` §9). A republished build (the changes are in `Domain` +
`Web`; **W12 changes the pack** — rebuild it and reseed before the night) and a **new** session.

*The oracle, per watched act beat (the no-difference check first):*
0. **the pair's side is the no-watcher side**: the same act beat built without him has the same positions, contracts,
   frame, place, arrivals, scene kind, word band and cast; the only difference is his appended position. The pair do
   **not** move between acts of the open encounter, and the scene reads as their private moment (the `conceal` frame's
   "her husband is somewhere else … write it from her side" **is present and unchanged**).
1. the plan carries **three** positions: wife, other, **husband (Kind = WatcherPov)**;
2. the scene's contract is the wife's (`Plans[0]`), untouched by his presence;
3. the husband's render carries `<covert id="watch">` (his view: the acts, her words as they reach him) and a
   `<private>` (how it lands, up to 160 words), and **does not repeat the scene's sentences** (no `covertInPublic`);
4. the scene stages only the pair — it does not show him present or watching (the positions are theirs, and the
   template's absent-character rule keeps him out);
5. at the commit, `WatcherPass` writes a `watch-response` for Ken (the act's `intimacy-step`/`finish` is his
   evidence) and, for a `watch`/`pretend` verdict, `hides-knows` (he now conceals what he knows);
6. **no fluff:** a `watch`/`pretend` verdict does **not** take the next beat — the pair's ladder continues; only a
   `join`/`confront` verdict does (W12);
7. the reader gets all three layers in order (scene → pair positions → Ken's covert → his private → summary).

*The regression*: `52b3225c` step 17 stays the reference for the follow contract (D-315 Phase 2b) and must still pass
on a fresh session. The session is **not** replayed (its steps are pinned).

---

## 12. Risks and blast radius

| # | risk | mitigation |
|---|---|---|
| 1 | one more LLM call per act beat, and a longer step | accepted (the POV is the feature); the scene's band must **not** grow (W2) |
| 2 | the covert becomes a second scene | the contract's "only what his vantage adds" + `covertInPublic`; the length cap is deliberately deferred (D-I ruling, §8) |
| 3 | the pair's plan differs when he watches (the defect §0.2 forbids) | W2 (cast/band/dimensions) + W8 (scene kind) + the no-difference test in W10; no frame, no relocation gate, no other watcher-conditional branch |
| 4 | the pair's scene naming him (the leak) | W2 (`BoundAgentIds` split) + a test |
| 5 | the scene kind flipping to facade because he is concealed | **W8 / D-317 — a prerequisite (P2)**, not optional: it is a watcher-conditional difference |
| 6 | a `discovered` fact written from his covert | W7 (D-D) |
| 7 | `LocationAgreement.Disagree` flagging him | he is co-located by the predicate, and the pair do not move (W6b), so he stays co-located |
| 8 | the `finish` beat's watcher position | `WatcherPosition` builds a self-contained contract, so the finish clause cannot reach him; add a test that a finish beat's watcher contract has no "he comes" clause |
| 9 | the repair loop re-rendering the watcher (cost, and the covert failing `covertInPublic` on a retry) | acceptable; the violation is quoted back like any other |
| 10 | pinned/edited sessions | none: the plan is data, old plans read `Kind = Scene` |

---

## 13. Evidence index

**Code**
- `DreamGenClone.Domain/RolePlay/Drama/Director/ContractBuilder.cs` — `Build` (:197), frame select (:230-251),
  covert ids (:790-798), watcher append (:908-915), `SceneWordTarget`/`SceneWordBand` (:1020-1063),
  `WatcherWordTarget`/`WatcherPosition` (:1868-1899), `IsHusbandWatcher` (:2704-2727), `IsActBeat` (:1655).
- `DreamGenClone.Domain/RolePlay/Drama/Director/ActFrames.cs` — `SituationStance` (:34-51), `All` (:68-108),
  `Select` (:114-142).
- `DreamGenClone.Domain/RolePlay/Drama/Director/SituationKnowledge.cs` (:54-78).
- `DreamGenClone.Domain/RolePlay/Drama/Director/ActSituationDerivation.cs` (:155-180).
- `DreamGenClone.Domain/RolePlay/Drama/Director/PlanRecords.cs` — `BeatContract` (:67), `PositionPlan` (:113),
  `StepPlan` (:131).
- `DreamGenClone.Domain/RolePlay/Drama/Journal/WatcherPass.cs` — `EvidenceFactTypes` (:112), `Witnesses` (:122),
  `Decide` (:191).
- `DreamGenClone.Domain/RolePlay/Drama/Journal/StateCommitter.cs` — the relocation stage (:244-259), the watcher
  pass (:656-732).
- `DreamGenClone.Domain/RolePlay/Drama/Verification/DeterministicVerifier.cs` — the scene contract (:252),
  `CheckAbsentAgents` (:854-909), `CheckCovertChannels` (:594-659), `CheckPrivateWordCap` (:668).
- `DreamGenClone.Domain/RolePlay/Drama/Rendering/StepProse.cs` (:31-113, `PositionProse` :445),
  `DramaTranscriptBuilder.cs` (:273-295), `TranscriptEntryView.razor` (:26-38).
- `DreamGenClone.Web/.../Orchestration/DramaStepOrchestrator.cs` — knowledge/stance/watcher id (:1323-1346),
  `ContractRequest` (:1374-1429), `LocationAgreement` (:1575-1592), `BuildScenePrompt` (:2726-2819), `PresentAgents`
  (:4136-4177), `BuildExtractionPositions` (:4383-4422), `SceneSituationFacts` (:3631-3689).
- `DreamGenClone.Web/.../Orchestration/RepairLoop.cs` — the verifier request (:340-382), `RenderAllAsync` (:579-631),
  `ScenePositions` (:639-674).
- `DreamGenClone.Web/.../Prompts/DramaPromptBuilder.cs` — the template (:99-138), `ContractBody` (:1060-1081),
  `FormatBody` (:1109-1153), `SceneSoFarSection` (:1005-1007).
- `DreamGenClone.Domain/RolePlay/Drama/Director/StoryletSelector.cs` — `ApplyWatcherFollowReservation` (:3487-3535),
  `ApplyWatchResponseReservation` (:3543-3591).
- `DreamGenClone.Domain/RolePlay/Drama/State/Concealment.cs` — `Perceives` (:105-113), `InForce` (:119-204).

**Content**
- `content/drama/Storylet/display.knows-she-does-not.md`, `display.pretends.md` — the rendering husband + `watch`
  covert precedent.
- `content/drama/Storylet/conceal.watcher.take*.md`, `conceal.watcher.follow*.md` — `covertActions: []`, the bound
  husband clause (D-313), the place-agnostic follow (D-315 Phase 2b).
- `content/drama/Storylet/watch.*.md` — the husband-only beats, the response gates, `covertActions: []`.
- `content/drama/Storylet/act.oral.mutual.md` — the act shape: wife + other render, no husband role, no covert.
- `content/drama/FactType/concealed.md` — "hidden alone", not sighted, not nameable.

**Journal**
- `52b3225c-be75-49f0-9ce1-96b22f26efd5` — steps 12-24. Step 17 attempt 1's failure text (the room-centric follow),
  the act beats' two positions and their places (§9's table), the conceal frame clause in the acts' must-include, the
  `watch.pretend` failure at 24.
- `6b17084d-1992-48a1-b919-d2b4b6d2c55f` — steps 11-14 (D-315's evidence).

**Spec**
- `ARCHITECTURE-V2.md` §12.1/§12.1a; `DATA-MODEL.md` (`RenderOutput`, `PositionProse`, `channelFormat`).
- `WATCHER-POV-COVERT-CHANNEL-DESIGN.md`; `WATCHER-HUSBAND-PATH-PLAN.md` §5-§10.
- `S4-ACCEPTANCE.md`, `SCENE-FRAMING-DESIGN.md` §D.5/D.8.

---

## 14. What this review corrects in the design doc

| design doc | correction |
|---|---|
| §5 **D-F**: "the deterministic verifier checks the scene against the first position's contract today … This is the core code change." | Half right: the verifier *does* use `Plans[0]` (`DeterministicVerifier.cs:252`), and the `ContractBuilder` appends the watcher last, so the scene contract stays the pair's **with no verifier change**. The real work is the **cast split** in the reverse direction (the scene's staging cast and word band must exclude the watcher) and the plan-side append. |
| §6 **Code / renderer, StepProse, transcript, extraction** | Already implemented: the position prompt writes covert/private, `RenderRecord`/`StepProse` carry them, the transcript and the UI style them, the extraction reads them. **D-E is done.** |
| §6 **Content: "Add the `watch` covert action to the act beats"** | Not possible: the act rows have no husband role and the catalog refuses a covert action for an undeclared role (`CatalogValidator.cs:762-773`); adding the role flips `husbandInTheAct` → `Participates` and the bound-present/absent-name checks. The `watch` covert id must be **engine-authored** on the appended position. |
| §4/§5 **D-C** ("the follow's public scene is the pair's place … the movement is the covert") | No longer on the table: the operator's ruling is that the pair never move mid-encounter (W6b), so there is no follow to fold in during an encounter, and the follow keeps its own scene for the non-act separations. |
| §5 **D-A** ("the acts the watcher can see") | Agreed in form, but the line-of-sight test alone left the POV unreachable only because the acts relocated. With W6b the pair stay put, so line-of-sight is the whole test. **Caution:** the predicate must never feed the pair's plan — it decides only whether his position is appended (§0.2). |
| §5 **D-D** ("do the facts the watcher's POV writes…?") | Sharper question: the extraction already receives his covert text and could write `discovered` from it on an act beat that has no such clause. That is the leak to close, not a hypothetical. |
| §4 "the pair never perceive him (`noticing: []`)" | `noticing: []` is the covert action's noticing list; the real enforcement is the scene's absent-name check (which needs the W2 split) plus the watcher position's "the pair never see or hear him" must-not. `DiscoveryProse` stays on the `conceal.watcher.*`/`watch.*` beats (his own beats, where the scene is his); it is deliberately **not** put on the act's watcher position (see §5 — his covert is all sighting vocabulary). |
| §3 "the whole `conceal.watcher.*` family and the four `watch.*` beats declare `covertActions: []`" | Confirmed `[content]`. But note the reason it *matters* is narrower than "no channel assigned": on `conceal.watcher.*`/`watch.*` the husband is the **only** rendering position, so his hidden beat is already the public scene and the pair never render. The gap is specifically the **act beat**, where he has no position at all. |

---

## 15. Assumption register (what this handoff assumes, and how it could be wrong)

Every row is something the plan takes as true without the code proving it. The ones marked **ASK** are worth a
one-line answer before or during implementation; the rest are either verified or are low-risk defaults that a night
can overturn.

| # | assumption | status | if wrong |
|---|---|---|---|
| A1 | the POV is a **rendering position** (his covert + private), not a scene-side device | **verified** by the operator's channel decision | — |
| A2 | the POV rides the **encounter beats** (writes `intimacy-step` or `finish`) | likely; the design doc says "act beats" | widen to any beat he can see (a display, a non-act intimacy), which adds the covert action to more families |
| A3 | the POV needs him **concealed**; an aware/open watcher keeps the existing `watch`-frame position and a public scene | likely | an aware watcher would also get a covert POV — a different clause, not a different mechanism |
| A4 | he must be **co-located** (no cross-room watching) | verified by the state model (no sightline beyond location) | would need a room-graph sightline input, which exists only for the facade check |
| A5 | a pair under their own **`cover`** is not visible to him ⇒ no POV | likely (the two fact types exist for exactly this) | if he should see "under the blanket", `ConcealmentState.Perceives` must change for watchers only — not recommended |
| A6 | "how it lands" fits the **private channel**: 2 sentences, 80 words | **RULED (P4): raised for the watcher** — a per-contract `PrivateWordTarget` (40-160) on the POV position; the cast keeps 20-80 | W5 |
| A7 | exactly **one** watcher; no second observer | out of scope | the position model generalises, the scene-side exclusions must too |
| A8 | his **`watch.*` response beat** between the pair's acts is his lane, not "the engine knowing" | **RULED (P5): no fluff** — only `join`/`confront` may take a beat; `watch` is retired and `pretend` never reserves (§0.4, W12) | W12 |
| A9 | the scene may not **name** him at all | **wrong as this review first wrote it**: the deterministic absent-name check is OFF in the pack (`absentNameCheck: false` `[content]`); what forbids a mention is the renderer template (`:128`, "do not mention them even in dialogue") and the model verifier | **ASK (P3)**: allow "Ken is in the study" (their belief) by refining the template, or keep the blanket ban |
| A10 | the POV writes **no fact**; the pair's knowledge stays `Unaware` and their scene keeps deriving `conceal` | recommended (W7/D-D) | a `discovered` from his covert flips the night to `Secret` and their scene changes — a difference |
| A11 | the scene kind and `PairAlone` must read the **visible** cast | required by §0.2 (W8/D-317) | not optional: without it a hidden man changes their plan |
| A12 | the watcher position's **must-include must reach its prompt** (one D-179 exception) | required (W5) | his POV instruction never lands; the covert would be guessed from "Cover or imply: watch" |
| A13 | the covert id is **`watch`** | verified (the `display.*` precedent) | renaming is a content+test change, nothing structural |
| A14 | `covertInPublic` will not flag a covert that **quotes her line** | low risk: the check compares the whole segment, not fragments | if a night shows a false positive, exempt quoted speech in the checker |
| A15 | the appended position must stay out of `BoundAgentIds`, the scene band and the dimension notes | required (W2) | a leak into the pair's scene |
| A16 | the POV changes **no** selection, budget, cadence or place | required by §0.2 (except A8's beat) | a watcher-conditional plan again |
| A17 | an **empty** private is tolerated for him (nothing to feel) | verified (`StepProse` allows it, the transcript skips it) | a hard failure on an empty private would make silent watchers unrenderable |
| A18 | the **finish** beat also gets the POV | likely (it is the payoff) | restrict to `ladder`-tagged acts only |
| A19 | **no content change** in slice 1 | verified (the act rows cannot carry the covert action — G3/G4) | slice 2 content only |
| A20 | an **operator-controlled** husband gets no POV position (D-J) | confirmed as a known limit | an operator's text is public by design; a covert would need a new operator channel |
| A21 | the OPEN watcher's `watch`-frame position already loses its must-include (same D-179 gap) | **verified defect** `[code]` (`ContractBuilder.WatcherPosition` + `ContractBody`) | not fixed: the open watcher keeps rendering with no "write it from his side" instruction — worth one line in W5 |
| A22 | a `channel: 'Covert'` fact grounded in his covert would be perceived by nobody (the storylet has no `watch` action) | **verified** `[code]` (`StateCommitter.cs:1431-1451`) | a silent fact; either forbid Covert facts from the POV (D-D) or register the action for perception (W7) |

**The open points, collected:** **P1** — resolved (no `act.*` moves the pair; the move is `world.commit.a-private-room`);
**P2** — ruled: W8/D-317 is folded into this slice; **P3** — may the scene name him as *believed elsewhere*? (the
renderer template forbids it; the deterministic check is off); **P4** — ruled: the watcher's private target is raised to
40-160; **P5** — ruled: no fluff (W12); **P6** — does the finish get the POV (A18)?

---

## 16. The next action

1. **Only P3 and P6 remain open** (both are refinements, neither blocks): may the pair's scene mention him as believed
   elsewhere? does the finish beat get the POV?
2. **Implement in order:** W1 → W2 → W8 → W3 → W4b → W5 → W6 → **W6b** → W7 → **W12**, each with its test, one at a
   time, `dotnet test` filtered to the changed class. W4 is withdrawn (its guard test stays).
3. Then the **acceptance night** on a republished build (the pack changes in W12 — reseed first; one session, the
   watch route, the §11 oracle — the no-difference check first).
4. If the night shows the covert becoming a second scene, open the D-I cap (§8). Log each landed item in the backlog
   (`D-316`) and re-stamp `HOLISTIC-STATE` §2/§4 in the same pass.

## 17. The shared scene is not the watcher's sightline (D-375, 2026-12-14)

D-370 established that the supplied hidden vantage is in-view; D-375 establishes the other half. The shared scene and
the scene-so-far blocks are **event continuity**, never sensory evidence for the concealed watcher. His `vantage` is
the only source of what he sees and hears. The first-render and repair blocks both say this now, keyed on the supplied vantage so the Scene-kind trail is covered, and the repair loop
strips the prior scene block before appending the current one. The 180-340 covert target cannot be met by importing
close-up hands, sleeves, faces, expressions, mouths or words that the vantage hides.

`930219cc` step 7 is the evidence: the writer read the sleeve tug and loosened arms from the shared scene, while the
verifier had only the floor-level strip and returned `knowledgeOutsideView`. The ordinary position prompt is
unchanged. Tests: `TheSceneSoFarSection_ForAWatcher_IsNotSensoryEvidence`,
`TheSceneOnThePageSection_ForAWatcher_KeepsTheCloseUpSceneOutOfHisSightline`, the ordinary-position negatives, and
the vantage/covert tests. Combined D-374/D-375 union **145/0** excluding the pre-existing ALiveThemeReservation baseline; full union 145/1. Acceptance is a fresh non-harness session on the
republished build.

## 18. The watcher watches the finish and the resolve (D-376, 2026-12-14)

`930219cc` steps 14-15 had no watcher position. `finish.him` authors only stat effects (the orchestrator writes the
terminal `finish`), and the resolve writes `finish-resolved`, so the old `IsEncounterBeat` (payload effects only)
missed both. Worse, `WatcherReturn` released on the finish step's `scene-close`, so by the time the resolve rendered he
was already back in the living room. This was a state/POV defect, not a writer miss.

The fix is two rules in one lifecycle:

- `WatcherPov.IsEncounterBeat` adds the `finish-renderer` tag and `content:finish-resolve`; `content:finish-return` is
  excluded. The watcher therefore gets the same covert/private position on finish and resolve as on the acts.
- `WatcherReturn.Decide` requires `finish-resolved` in the current step and terminal `finish` + `scene-close` in prior
  state. The finish step keeps him concealed; the resolve step releases/moves him; `finishresolve.return` is next.

Tests: `WatcherPovTests` (real renderer and resolve/return split), `WatcherReturnTests` (finish no-release, resolve
release, in-act, no-sighting), `StateCommitterTests` (finish keeps concealed; resolve releases/moves). Lifecycle
**89/0/1**; broader **187/1/1** with the known theme baseline. Acceptance is a fresh non-harness session on the
republished build: finish + resolve both carry his covert/private; he is back before the wife's return.

## 19. The rendered watcher return and the aware return private (D-378, 2026-12-15)

`a0ea005b` steps 15-16 exposed two separate gaps after D-376:

1. Release at `finish-resolved` was state only: the resolve wrote `concealed cover:none`, so the next page found Ken
   already in the living room. No beat showed the departure, the walk, the arrival, or composing himself.
2. The husband's return plan Had the knowledge clauses, but all nine render requests for step 16 omitted them.
   `DramaStepOrchestrator` intentionally sends no shared `MustInclude` to `PositionKind.Scene` (D-179), and his
   knowledge lived only in that list. His private therefore read as accidental discovery.

D-378 changes the lifecycle and the prompt boundary:

- `WatcherReturn.AwaitingReturn` requires terminal finish + same-step scene-close + resolve + still concealed, with no
  `watcher-returned`. `SceneSelectionContext.WatcherReturnPending` holds the wife's return until the rendered
  `conceal.watcher.return` owns and commits its beat.
- The new storylet uses `relocation: believed-place`, moves only the husband from the hidden place to the wife's
  latest sighting, writes `watcher-returned`, and is the sole release trigger. The commit does not duplicate the
  plan's move.
- `BeatContract.PrivateDirectives` is the actor-private channel. D-179 remains true for the shared scene action, but
  the husband receives his knowledge, watched acts, finish/resolve recall and pretence; the wife receives the same
  journal's finish/residue. `FinishMemory` (terminal finish place/act + resolve how) feeds both.
- The return private is 80-180 words / 3-6 sentences. The husband's contract explicitly forbids accidental-discovery
  framing: he already knows and is choosing the ordinary lie.

Proof: current rebuilt D-378 core **91/0/1** (pre-existing skip) plus extended watcher/finish **107/0/0**;
`ReturnSettleTests` pending-vs-marker ordering; `StateCommitterTests.TheResolveStep_WaitsForTheRenderedWatcherReturn`
and the no-sighting case; `WatcherPovContractTests`; `DramaPromptBuilderTests`. The earlier `113/0/1` was a stale
`--no-build` result. Pack `drama-core@1.9.128`, 880 entries, hash
`41ad4117...`. Acceptance is a fresh non-harness session on the republished build.

## Addendum (D-419, 2026-12-17) - pair scene after a concealed watcher

The D-316 cast split is unchanged: the scene `PRESENT`, the scene contract, the word band and the pair's side remain the pair's, with the watcher only as an appended `WatcherPov`. `SceneMemory` now carries the previous step's concealed watcher ids from its plan. When that watcher is absent from the current scene, the pair's handoff keeps the previous page's final moment as time context and places the pair's last shared action last, immediately before the contract; the continuation rule now opens at that same moment for the present cast instead of on the last sentence. This is to stop the step 8->9->10 watcher closing paragraph from becoming the pair's scene opening. Target tests: `DramaScenePromptBuilderTests.ThePairHandoff_AfterAnAbsentWatcher_AddsThePairActionLast`, `ThePairHandoff_IsNotAdded_WhenTheWatcherIsPresent`, and `WatcherMemoryTests.WatcherIdsFromPlan_CoversTheAppendedPovAndTheWatcherWatchScene`. No publish; a night is the acceptance; the pair-anchor paragraph selection is name-based and falls back to the final paragraph when no pair paragraph qualifies.
**D-419 harness correction (2026-12-17).** The same-moment continuation rule applies **only** to the handoff whose final paragraph is a watcher-only observation and which appends the pair's own last shared action. Every other continuation keeps D-415's literal last-sentence lead and rule. The harness showed that applying "same moment" globally let a normal pair scene restart an earlier moment; tests after the correction were 73 passed / 0 failed. See D-420 for the residual no-handoff/opening, empty-scene, location-drift and covert-floor harness findings.
**D-418 watcher prompt correction (session be784b31, 2026-12-17).** The watcher position's system prompt now carries the sightline-anatomy paragraph from the tested candidate at rungs 4/5: name what his sightline exposes in raw, explicit anatomy, say plainly what the hiding place reveals as well as hides, and include the finish on a finish beat. The generic resolved-intensity block alone made the watcher cover softer than the tested candidate. The candidate's euphemism blacklist was not restored (operator's no-negative-instruction rule). See D-422.
**D-423 watcher-trail start correction (session e34c84eb, 2026-12-17).** The trail scene had the correct D-415 handoff but replayed the pair's earlier approach. `conceal.watcher.trail` now requires the page to start at the previous final moment, with Ken's first new movement and the pair's earlier movement/exchange as history. This is a content contract fix, not a global continuation-rule change; targeted `WatcherTrailTests`: 4/0.
**D-424/D-425 watcher POV corrections (session d87df4c5, 2026-12-17).** `conceal.watcher.return` is not a watch-cover beat: it now carries no watch covert and uses the return private (80-180 words, D-378). Act watcher positions now receive the current staging clause: the shared scene supplies where each body is now and how the pose changed, then the hiding place limits what the cover may name. This lets the watcher track lap/water to legs-up/bench; the shared scene already bridged that pose change. A move to the deck is a separate place/surface relocation, not supplied by the watch POV change. The old D-375 event-continuity/close-up limit remains in force.
**D-429/D-430 finish coverage and private reaction (session 8adaf99c step 11, 2026-12-17).** On a finish beat the watcher cover now covers the whole beat from the orgasm and the request through the emission, not only the emission. The reaction remains the private channel: the landing clause now asks for this character's own reaction (disbelief, pride, compersion/"good for her", anger, shame, arousal, etc.) rather than an act report. The cover carries sight/hearing only.
**D-431 watcher cover handoff (session 8adaf99c steps 11-12, 2026-12-17).** The watcher position now receives the previous beat's watch-cover final paragraph as a continuation handoff, so his hidden POV carries across the finish and the post-finish scene instead of restarting "Through the gap". The shared scene opening is unchanged; this is position-cover continuity only.
**D-432 first-watch reaction (operator, 2026-12-17).** The watcher's private now switches between a first-time reaction and a repeat reaction. `FirstWatchedEncounter` is true while no prior WatcherPov exists in an earlier encounter; all beats of the first watched encounter stay first-time, and a later watched encounter is recognition. The cover remains pure sight/hearing; novelty appears only in his private, from his character. Per-run only.
## D-463/D-464 - the trail yields to the act; the room cover counts; the residue watcher names what he sees (2026-12-18)

**D-463 (session 707bef99 step 6).** The concealed watcher's trail (`conceal.watcher.trail`) is the pre-act sibling: after it writes `concealed` + `vantage` and starts the `watch` thread, the pair's eligible act is the next beat, and the existing `WatcherPov` predicate appends the concealed husband's `watch` covert (D-316). The live `watch` thread must not continue the generic `husband.watchful` in the act's place: `StoryletSelector.ApplyThread` excludes the generic watch when a live watch, a concealed husband and an eligible pair escalation act coincide (`SceneThread.WatchYieldsToActFailure`). The generic watch remains available pre-trail/other; the watcher's own take/follow lane is untouched; `conceal.watcher.take` is the not-concealed alternative and is not made eligible after the trail. The pair act is never suppressed by the watch lane.

**The room cover (D-463).** The garden bench's wisteria pergola is a real pair cover, not only the page's prose. `RoomGraph.ReadPairCover` reads the pair's shared authored vantage (`garden.bench`, wife/other) and the cover blocking a sightline to it (`garden.pergola`); the band is the least-occluded line (`garden.path->bench` clear -> Partly; house door and bamboo gap partial). `ExposureContextReader` uses that room cover when the pair have not chosen a cover, carries `RoomCover`, `SceneBriefBuilder` uses the room band at least as strong as the dyad concealment reading, and `FrameBands`/`frame-covers` add `pergola` as a partial cover kind. The trail's old indoor vantage detail is neutral: the hiding place and its cover are the page's place, not a hard-coded doorway/furniture. The garden remains private and is not a facade.

**D-464 (session 707bef99 step 11).** A finish-residue beat's watcher clause follows the selected residue. The facial feed keeps its feed clause (`name his cum-wet cock at her mouth…`); the facial eat names his cum on her cheek, lip, under-eye and chin, her fingers/tongue gathering it, her taste and swallow; every other residue uses its own selected action. The clause carries "Name the cum, where it was, and how she takes it" and the no-euphemism rule for the watcher too. `ContractBuilder.WatcherResidueCoverClauseFor` selects it; `DeterministicVerifier.CheckWatcherResidueNaming` checks the appended WatcherPov's covert for cum and (where the selected clause has a taste/swallow action) a taste/swallow word. The step-11 committed `pass:false` state (the verifier flagged the scene but the step still committed) is a separate commit-path defect; this change fixes the watcher contract/check, not the commit policy.
