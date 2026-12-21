# Continuity and act-grounded discovery — a design discussion

**Status: RULED AND LANDED (2026-12-11).** D-302/B1–B5 is the ruling; its items D-303–D-308 are landed: D-303 (the
opening predicate, code+unit), D-304 (the near-catch act gate, content, pack `1.9.110`), D-305 (the find's fact shape,
content+converter, pack `1.9.109`), D-306 (the separation/adjacency, content+code, pack `1.9.111`), D-307 (the verifier's
previous page and the `Continue:` continuity promotion, code), D-308 (the policy editor's classes, code). A night is the
acceptance for the remaining: the near-catch with an act, the find's fact shape in extraction, and the verifier's
continuity policy (Q2: advisory vs hard, still the operator's decision).

This document records the operator's report on session
`6dfc7865-a455-45a4-b839-76ccaefa0c35` (steps 10–13), the prose evidence, the continuity machinery that exists, the
gap, and the design options. It is the follow-up to `DRIFT-AND-CIRCULATION-DESIGN-DISCUSSION.md` and the concrete case
behind its F5.

**Part II added (2026-12-09) — the deeper pass.** Still discussion only. Part II corrects five statements in Part I
against the code, splits "continuity" into the four problems it actually is, shows that the step-12 rewind was
**overdetermined by the prompt** rather than a writer lapse, names the spatial vocabulary "near" needs and does not have,
restates the discovery chain as a knowledge ladder over fact types that already exist, and turns the open questions into
ruling-ready options. Nothing is decided, nothing is implemented.

**Operator's report (2026-12-09):** *"step 11: Ken has opened the door found his wife, step 12 he is gone mid way through
'Becky, you in there?' they ignore him … there is no continuity check for renders? So when there is continuity it is just
luck? husband.look-for-wife was fine it ended where it was supposed to. discovery.near-catch instructions tell it he never
finds her, so what is he near catching? … the husband.hears-something should be because in a previous beat the wife and
husband are actually having sex … it is like this whole session each actor thinks they are having sex and an affair but
nothing has actually happened, beat 12 Wife says 'that was close' why? they have not done anything other than be alone in
a room."*

**Anchors.** `DRAMA-ENGINE-INTENT.md` (the state decides; no scripts); `DECISIONS.md` D-283/D-291/D-292;
`DRIFT-AND-CIRCULATION-DESIGN-DISCUSSION.md`; the discovery/`husband.*` content; `ContractBuilder` (the frame continuity
rule); `ActContinuity`; the verifier classes.

---

## 1. The four pages, read in full

**10 — `husband.hears-something` (living room).** Ken at the table; *"a voice came through the gap of the back hall …
a woman's laugh, low and short and bright, and it came from behind the shut door at the end of the hall"* `[journal,
step 10]`. Priya: *"That's the den. Somebody's got the den. Dean's got the den."* Ken stays; the door stays shut; he
dances. End state: Ken in the living room, the den door **shut**, a suspicion (a laugh and a voice).

**11 — `husband.look-for-wife` (den).** Ken searches the kitchen, the game room, the back hall; the door is **shut**;
voices/laugh behind it; *"Ken put his hand on the knob and turned it. It was not locked. The door swung in on the den …
on his wife seated on the arm of that sofa with her dress fallen open at the chest … and Dean leaning back against the
desk."* The room goes quiet; *"Ken," Becky said … "Evening," Dean said … "I was looking for my wife," Ken said. He stood
in the doorway with his hand still on the door … "You've found her. Shut the door, Ken. You're letting the cold in."*
`[journal, step 11]`. End state: **Ken in the den doorway, the door open, the find, both have seen him, the dialogue
happened.** This is the beat doing what it was written to do.

**12 — `discovery.near-catch` (den).** Opens: *"In the den … Becky stood at the foot of the sleeper sofa and Dean had
not gone back to the desk."* Ken is not in the room. The pair talk about *"this room with the door locked"* — *"I didn't
lock it. You did."* Then a footstep, the knob, *"Becky?" Ken's voice came through the wood. "You in there?"*, the latch,
the door a quarter inch, *"Must've been the wind,"* and he leaves. *"That was close," Becky said. "That was very close,"
Dean said.* `[journal, step 12]`. End state: the pair alone, the door shut/locked, Ken outside and gone.

**13 — `ambient.music` (game room).** Marcus, the party, the music changes. The den and Ken's state are not carried;
the party rolls on `[journal, step 13]`.

## 2. The continuity violations, sentence by sentence

1. **Position.** 11: *"He stood in the doorway with his hand still on the door."* 12: Ken is absent from the den, then
   outside the closed door in the hall. He moved from the doorway to the hall with no action.
2. **The door.** 11: *"It was not locked. The door swung in."* 12: the door is **locked** and **shut** — *"this room with
   the door locked"*, *"I didn't lock it. You did."*, the voice *"through the wood"*, the latch, the door a quarter inch.
   The door relocked and reclosed between pages; no one did it.
3. **Sight.** 11: he sees her (the dress open) and speaks. 12: *"nothing seen"*; *"You in there?"* as if he never
   opened it.
4. **The dialogue.** 11's *"You've found her. Shut the door, Ken"* is erased; 12's opening conversation treats Ken as
   never having entered.
5. **The near-catch is the same moment as 11, replayed with the opposite outcome.** 11: the hand on the knob, the door
   in, the find. 12: the hand on the knob, the footstep, the voice, the door a quarter inch, nothing seen.
6. **The follow-up loses it.** 13 is elsewhere; the den's aftermath and Ken's state are not carried.

## 3. What continuity machinery exists, and what it does not cover

**Exists** `[code]`:

| mechanism | what it checks/does | covers the break? |
|---|---|---|
| `locationDrift` (`Presence`) | the page's place is the plan's place | **no** — step 12 is in the den; the door/hall is inside its space |
| `WardrobeContinuity` | the garments match the recorded state | no |
| `ActContinuity` | while an act is open, the page continues/escalates that act | no — no act was open |
| `FrameContinuityProhibition` / `FrameContinuityClause` | a `content:frame`/`agenda:frame` beat may change pressure/noise/visibility, **not where anyone is** | **no** — `discovery.near-catch` is not tagged as a frame beat |
| the scene memory in the render prompt | the last beats are shown as history | a hint only; the writer may ignore it |
| the verifier classes | Style, Tempo, Format, Leak, Boundary, WardrobeContinuity | **no narrative-continuity class** |

**Does not exist:** a check that the rendered page **opens where the previous page ended** — positions, the door,
the last line, what was just said. There is no `Continuity` verification, and the frame rule that would have caught the
rewind is scoped to frame beats only. So yes: for most beats, continuity is the writer's memory, not an invariant. The
engine already knows how to state the rule; it applies it to one family.

## 4. `husband.look-for-wife` was fine; the near-catch is the wrong next beat

The look-for-wife's end is correct and is where the beat is supposed to end: the doorway, the door open, the find, the
exchange. The problem is `discovery.near-catch` — its instructions say *"he almost walks in on them … the moment passes
with nothing seen"*, i.e. **he has not found her**. That is a **pre-find** beat. After 11's find it is incoherent: *what
is he near-catching?* He is in the doorway. Its preconditions `[content]` only read:

```
present(wife) and present(other) and present(husband) and together(wife, other)
and not exists(near-discovery {a: husband, b: wife, how: 'heard'})
and not exists(encouragement-known {a: husband, b: wife})
```

— nothing about the find, the door, or the act. The sequence is **inverted**: the near-catch belongs **before** the
find, not after it. D-292's `not discovered` gate (pack `1.9.100`) blocked the replay but is too broad: a later scene can
have a near-catch, and a discovery does not make the near impossible. The right gate is the **current find / act**, not a
permanent discovery flag.

## 5. The affair the state does not contain

Step 12's *"both of them know how close it was"* and Becky's *"that was close"* are only true if the pair were **doing
something** to be caught at. They were alone in a room, talking, a dress open. The state has **no `intimacy-step`, no
`crossed`, no `sexual-contact`, no act** `[journal]`. The near-catch's contract assumes the act; the preconditions only
require the pair's presence.

The same gap in `husband.hears-something` `[content]`:

- preconditions: `present(husband) and not together(husband, wife) and attentiveness >= 25` — **no act, no sex sound**;
- it writes `overheard {what: "her laugh, and then a man answering it"}` — a **suspicion** beat, fine as suspicion;
- there is **no act-grounded variant** — no headboard, no orgasm, no sex through the wall. The chain can only ever be
  "he suspects the laugh"; the near-catch and the discovery then treat the laugh as the affair.

So the whole session reads as an affair because **the content's contracts say so**, not because the state does. Each
actor (the husband's suspicion, the wife's "close", the discovery facts) is narrating an act the state never recorded.
That is the deepest defect behind both the continuity break and the "everyone thinks they had an affair" reading.

## 6. The design options

**A. Continuity as a checked invariant (render/verifier).**
- a **universal continuation clause** on every beat, not only acts and frames: *"Open at the exact state where the
  previous page ended — who is where, the door, the last line. Do not reset, re-approach or replay what already
  happened."*
- a **`Continuity` verification class**: the previous page's last paragraph, the committed positions and the scene
  state in the verifier's context; a rewind is a **rejection/repair**, not an accepted deviation.
- **generalize the frame rule**: no beat's prose may move or re-place anyone the plan/state has placed; only the beat's
  own effects may move. The frame family is the proof of concept; it should be the rule for every beat.

**B. The discovery chain is grounded in the act.**
- **suspicion tier** (pre-act): `noticed`, `hears-something` (the laugh, the voice) — allowed; the husband can be wrong;
- **act-grounded tier**: the near-catch, the discovery, the "that was close" require something actually happening — an
  `act-in-progress`/`intimacy-step`/`crossed`/the finish, or a genuine compromising act;
- **`husband.hears-something` sex-audio variant**: the headboard, the orgasm through the wall/door, gated on the act —
  the husband's suspicion earned by the affair, not by a laugh;
- **one-way sequence**: suspicion → near → find/discovery. The near after the find is impossible; the gate is on the
  **current encounter/find/act**, not a permanent flag (D-292 is superseded by this design).

**C. A beat may narrate a suspicion; it may not decide the affair.**
No beat's contract may state the affair as fact unless the state contains it. The discovery/`discovered`/`husband-stance`
facts must be grounded in the act or in a genuine compromising act; a suspicion fact (`noticed`, `overheard`) stays a
suspicion.

## 7. Implications for the content and the code

- `husband.look-for-wife`: keep as the find/search; it is the intended end of the search.
- `discovery.near-catch`: move it **before** the find; gate it on the find/act (not a permanent discovery flag); rewrite
  its "nothing seen" premise so it is a near-catch **of the act**, not of a conversation.
- `husband.hears-something`: add the act-grounded variant (the sex audio); keep the laugh as suspicion.
- `discovery.someone-notices`/`evidence-appears`: decide whether they are pre-act suspicion or post-act evidence; their
  current preconditions read presence, not the act.
- `discovered`/`husband-stance` extraction: the step 11 page is a find (a compromising scene), not the affair; the
  `discovered` fact is the over-read. The extraction must distinguish the find from the affair.
- D-292: supersede the permanent `not discovered` gate with the act/find-scoped gate; the near-catch can recur in a
  later encounter.
- the render/verifier: add the continuation clause + the `Continuity` class; generalize the frame rule.

## 8. Open questions for the ruling

1. Is the **find** (step 11) the same beat as the **near-catch**, or are they two beats — and which one comes first?
2. What **severity** is a continuity break — reject/repair (like the hard staging class) or an accepted deviation? The
   operator's line ("breaking continuity for one beat ruins the whole session") argues for a hard check.
3. What is the **act evidence** the near-catch/discovery must read — `act-in-progress`, `intimacy-step`, `crossed`,
   the `finish`, or a scene-level "act happened" flag?
4. The **`husband.hears-something` variants**: one beat with an act-gated branch, or two beats (the laugh vs the sex
   audio)?
5. The **discovery chain's tiers**: which entries are suspicion and which are act-grounded; the `someone-notices`/
   `evidence-appears` placement.
6. **D-292's replacement**: the near-catch gate scoped to the current encounter, allowing a later near-catch.

## 9. Acceptance

- **A:** a page that opens behind the previous page's end (a rewind) is rejected; a night where the near-catch follows
  the find cannot pass verification.
- **B:** a near-catch/discovery/"that was close" cannot play without an act in the scene; the husband's suspicion has an
  act-grounded variant; the chain is one-way.
- **C:** the discovery facts are grounded in the act or a genuine compromising act; a suspicion stays a suspicion.

## 10. References

- `6dfc7865-a455-45a4-b839-76ccaefa0c35` — the session (head 25, pack `drama-core@1.9.99` at the time).
- the four pages: steps 10 (hears), 11 (look-for-wife), 12 (near-catch), 13 (ambient).
- `content/drama/Storylet/husband.look-for-wife.md`, `discovery.near-catch.md`, `husband.hears-something.md`,
  `discovery.someone-notices.md`, `discovery.evidence-appears.md`.
- `ContractBuilder` (`FrameContinuityProhibition`/`FrameContinuityClause`, the act continuity clause), `ActContinuity`,
  the verifier's class list.
- `DRIFT-AND-CIRCULATION-DESIGN-DISCUSSION.md` F5; `DECISIONS.md` D-292 (the interim gate); `POST-CROSSING-PLAN.md`.

---

# Part II — the deeper pass (2026-12-09)

**The short answer to "is there a continuity check for renders?"** *No — not for the thing that broke.* There are five
partial checks — the act-continuation promotion, the facade sightline, the opening place label, the garment state, and
the frame-clause prohibition — and none of them owns "this page opens where the last one ended" (§11.1–§11.2), while
there is one prompt
instruction that orders the opposite of continuity for exactly the beats involved (§13). Continuity across ordinary pages
is the writer's memory plus the SCENE MEMORY block; nothing verifies it. Where continuity does hold, it holds because the
beat happened to be an act or a frame.

---

## 11. Five corrections to Part I

**11.1 "There is no continuity class" is no longer true — the gap is the metric, not the class.**
`VerificationClass.Continuity` exists, and the seeded policy makes it `RejectStep` `[code, VerificationRecord.cs:42; content/drama/
VerifierPolicy/verifier.default.md perClass]`. It is reached by exactly two paths today: the parser promotes a
`mustIncludeMissing` whose evidence quotes `ContractBuilder.ContinueEncounterClause` from `Commitment` to `Continuity`
`[code, VerifierOutputParser.cs:183-192]`, and the deterministic `CheckFacadeSightline` writes it for a facade act staged in
plain sight `[code, DeterministicVerifier.cs:1081-1129]`. Both are *act/facade* continuity. The class, the severity and
the repair path already exist; what does not exist is a clause or a check that means *"this page opens where the last one
ended"*. Part I §3's table row ("no narrative-continuity class") was accurate before D-238/D-239 and is stale now; the row
should read "a class exists, and only the act and the facade can reach it".

**11.2 The one place-level check is place-level, opening-only, and advisory in practice.** `CheckScenePlace` scans the
first 320 characters of the scene for *another* authored location label `[code, DeterministicVerifier.cs:1017-1053]`. It
cannot see a person change rooms mid-page, a doorway, a prop's state, or a position inside a room; and it emits class
`Presence` `[code, VerificationRecord.cs:199]`, which the seeded policy sets to `AcceptWithDeviation`
`[code, verifier.default.md perClass]`. `RepairLoop.Repairable` only re-renders a `RejectStep` class or a length/stop
shape `[code, RepairLoop.cs:1000-1003]`, so a `locationDrift` is journaled and the page ships. The comment beside the kind
says "so the step is repaired rather than shipped" `[code, VerificationRecord.cs:195-197]`; under the current policy that
comment is false. This is a defect in the continuity machinery itself — the closest thing the engine has to *"the page
stayed where the state is"* never asks the writer to stay.

**11.3 `present()` does not mean "in this room" — the near-catch never required the husband to be near.** `present(x)` is
"on stage" (`LocationId is not null`), and `together(a, b)` is same-location `[code, CelFunctions.cs:128-131, 257-258]`.
The near-catch's gate is `present(wife) and present(other) and present(husband) and together(wife, other)` `[code,
discovery.near-catch.md]` — satisfied with the husband in any room of the house. Part I §4 reads the beat as a pre-find
beat played after the find; the sharper statement is that **the beat has no *near* in it**: nothing in its gate says he is
at the door, one room away, or even on the same floor. The writer supplied the proximity, the door and the relocking — all
prose, none state. The near-catch can therefore be *legal* and *unstageable* at the same time, and the writer's invented
geometry is the symptom of that, not a memory lapse.

**11.4 The near-catch moves the wrong person.** The beat writes `near-discovery {a: husband, b: wife, how: 'heard'}`
`[code, discovery.near-catch.md]`, and `near-discovery`'s own effects are `selfRegard -2`, `conscience -1`, `libido +1`
plus a `suspected` belief, all on `a` `[code, near-discovery.md, effects/influence]` — the hint defines `a` as "the person
who nearly found out". So the beat that is *her* risk lowers *his* self-regard and raises *his* libido; her "that was
close" has no state underneath it anywhere. Part I §5 says every actor narrates an affair the state does not contain; at
the effect level the near-catch is the mirror image — it pays the wrong actor. Both halves of the session's reading have
a mechanical cause.

**11.5 `discovered` cannot tell the find from the affair.** `what`, `gravity` and `band` are all optional on `discovered`
`[code, discovered.md]`, so "he found them alone in a room" and "he learned she is having an affair" are one fact with no
payload to separate them, and every consumer reads the strongest available meaning. `husband-stance`'s extraction hint
asks for a stance only when "he says something about the advance" `[code, husband-stance.md]`; at step 11 he said "I was
looking for my wife" `[Part I §1, journal]`. `confronts` is the extractor's over-read, not the storylet's. Two independent
over-reads — one fact-type shape, one hint — manufacture the "everyone knows about the affair" reading. Correcting the
storylets alone cannot fix it.
   Also: the precondition block quoted in Part I §4 is the **pre-1.9.100** text. The pack now carries
   `not exists(fact('discovered', …))` `[code, discovery.near-catch.md]` (D-292). The quote should be re-stamped where it
   is used as evidence.

---

## 12. Continuity is four problems, and only one of them is a render problem

Part I treats "continuity" as one invariant. It is four, with different evidence, different owners and different
severities. Naming them separately is what makes the design decidable.

| | problem | what it is | what can prove it | owner today | severity |
|---|---|---|---|---|---|
| **C1** | **narrative rewind** | the page opens before the previous page's end: someone is where they were not, a door has changed state, a line that was just said is unanswered | the previous page's tail **plus** the committed positions | the writer's memory; SCENE MEMORY is in the scene prompt and **never in the verifier** | hard where the prose can write the state |
| **C2** | **state contradiction** | the page places, undresses or conceals someone against the committed facts | facts + snapshot | `locationDrift` (advisory), `WardrobeContinuity` (hard), `roleOffStage`/`presenceRejected` (deviations) | mixed — the class should follow what the prose can commit |
| **C3** | **causal overreach** | the page narrates an act/affair the state does not hold, and the extraction then writes it | the act record vs the facts written | extraction hints + `mustNot` + the fact-type shape; no verifier class can judge "the affair did not happen" because there is no "affair" state to contradict | **not a verifier problem at all** |
| **C4** | **premise incoherence** | the *selected beat's* own premise is false of the previous page or the state (the near-catch after the find) | the plan + the previous page | nobody: selection reads the state but not the previous page; the contract is written before the page exists | cannot be fixed after the pick — the pick is the law |

**The law that sets the severities: the prose writes the state.** A prose-originated presence fact is committed, and the
world model only refuses an unreachable place `[code, PresenceRejected / Extraction]`. D-234's record is the clean case:
step 21's page moved the pair to the guest room and "the extraction wrote `moved` to the guest room and the state followed
the prose" `[journal, D-234 in DRAMA-BACKLOG.md]`. So a C1/C2 break is *not cosmetic*: rejected, it costs a re-render;
committed, it becomes the state the next plan is built from. A dialogue erasure, by contrast, has no state to corrupt —
the journal holds no dialogue — so it can only ever be advisory unless the last line becomes state, which the design
should not do (state minimalism: the prose owns the door and the last line; the engine owns who is where and what
happened).

C3 and C4 are the two that actually produced the session the operator reported:

- **C3** produced "that was close", the erased find, and `discovered`/`confronts` — through two fact types and two hints
  (§11.4, §11.5), not through a page.
- **C4** produced the near-catch being *selected* at all (§11.3). No render check can repair a beat whose premise the
  previous page already falsified; the check can only fail the beat, which is worse for the operator than the rewind.

That ordering matters for the plan: **B (act-grounded content) and C (extraction/fact shape) are prior to A (the hard
check), not parallel to it** — see §16.

---

## 13. The rewind was overdetermined: three instructions, one wrong predicate

Part I reads step 12 as the writer forgetting. The prompt is more interesting than that. The same beat carries three
instructions, and the one that says *re-establish* is the only one that uses the word "open".

| where | what it says | what it orders |
|---|---|---|
| **SCENE FRAME** (the brief, `SceneBrief.Render`, `SceneOpen`) | "This encounter is already open: this beat is the next part of the same act, not a cut back to the party and not a restart of the moment. **Continue from what just happened**" `[code, SceneBrief.cs:330-332]` | continue |
| **WHAT HAS ALREADY HAPPENED** (the previous page) | "**continue from this** — do not re-describe what it already establishes; do not open in the same way" `[code, DramaScenePromptBuilder.cs:188-190]` | continue |
| **the opening rule** (system), **CONTRACT format line**, **STYLE attribution line** | "Open the scene by **establishing, in one clause, who is present and where they are**" — repeated three times `[code, DramaScenePromptBuilder.cs:169-171, 591-594, 952-956]` | re-establish |

Two of three say continue; the third says *establish*, and it is the most operationally explicit sentence in the prompt —
it is the one that names the first clause the writer must produce. The step-12 page opens "In the den … Becky stood at the
foot of the sleeper sofa" `[Part I §1, journal]`: a re-establish, exactly as ordered. The rewind is the prompt working.

**Addendum (2026-12-17, D-415, session `266e83dd` steps 9-10).** The table above records the 2026-12-08 prompt. The
current prompt is not that shape: the previous page is `PREVIOUS PAGE - WHAT THE LAST PAGE ESTABLISHED` (context only,
with no "continue from this" over the whole page), and its final paragraph is repeated under `CONTINUE FROM HERE`
after the older `INTERACTION HISTORY` and immediately before the CONTRACT. The SCENE STYLE drops the two
character-render directives "Stay inside this character's perceptions" and "Move between locations"; the shared style
and character renders keep them. The verifier now has an explicit REWIND rule that reports a replay as a missed
`Continue:` clause (`Continuity`). The same session's step 10 had replayed step 9's opening and shipped because the
verifier prompt carried `previousPage` with no rule to use it.

**The predicate is wrong, and the right one is already in the brief.** D-231 wired `ScenePromptRequest.
ContinueFromPreviousPage` to `IsEncounterAct` — the beat's *family* (tags `ladder`/`finish`, id `finishresolve.*`)
`[code, DramaStepOrchestrator.cs:2755-2757, 3132-3144]`. But the distinction that actually matters is the beat's *scene
position*, which `SceneBrief` already carries and prints: `SceneOpen` (the pair's scene is open now, this beat is inside
it) versus `SceneOpens` (this beat opens a scene) `[code, SceneBrief.cs:197-199, 302-345]`. The orchestrator already
switches the history on `SceneOpens` for a different reason `[code, DramaStepOrchestrator.cs:1616]`. So the two facts the
rule needs exist and are in use one function away from where they are ignored.

The resulting rule is one sentence:

> **Continue the previous page when the beat is inside an open scene, at the place the previous page ended in; establish
> when it opens a scene, when it is the prologue, or when it cuts to a place with nobody carried over from the previous
> page.**

The one case that needs care is the **arrival**: a beat that moves someone into its place is a continuation with a walk,
not a cut — the arrival clause already stages the walk `[code, ContractBuilder.cs:746-764]`, so it belongs on the
continue side. A world beat that simply cuts to another room (step 13) is the establish side.

That rule reproduces every case the operator cares about, and it is *narrower* than "a universal continuation clause":

| transition | rule | correct? |
|---|---|---|
| 11 → 12 (den, same scene) | continue | yes — and the observed page violates it |
| 12 → 13 (`ambient.music`, the game room) | establish (a cut, nobody carried) | yes — the cut is legitimate |
| a beat that walks someone into its place | continue, and stage the arrival | yes — `ContractBuilder.ArrivalClause` already owns the walk |
| an act that opens a scene | establish (scene opens) | yes — today it is told to *continue*, the mirror error; the history path already keys on the same flag |
| the prologue | establish | yes |
| any non-act beat inside the encounter | continue | yes — this is the D-231 gap |

D-231's *intent* survives (a cold open is right at a scene boundary, and "no cold open in the middle of an encounter" is
kept); its *proxy* does not. The proxy fails in exactly two places: a non-act beat inside an open scene (step 12, told to
establish when it must continue) and an act that opens a scene (told to continue when it must establish; the history path
at `DramaStepOrchestrator.cs:1616` already keys on `SceneOpens` for the same reason). This is an operator-level amendment
to a ruled change, so it is question Q7, not an implementation note.

**Two mechanical findings about enforcing it.**

1. **A must-include is not enforced today.** The seeded deterministic policy runs with `mustIncludeTermCheck: false`
   `[code, verifier.default.md deterministic]`, so the only enforcement of a must-include is the model's own reading, and
   the promotion to `Continuity` is a full-sentence match on one constant `[code, VerifierOutputParser.cs:188-192]`.
   A new continuation clause pasted into every contract would therefore be *advisory*, exactly like the frame clause. If
   it should be enforced, it needs a stable prefix marker (the `Staged:` precedent promotes by prefix
   `[code, VerifierOutputParser.cs:177-181]`), and the parser promotes by prefix, not by sentence.
2. **The verifier cannot see the previous page.** `VerifierRequest` carries the contract, the render, the perceived
   context, the checks and the wardrobe — nothing else `[code, IDramaVerifierClient.cs:27-39; VerifierPromptTemplate.cs:
   116-157]`. The previous page already exists and is already fetched for the writer (`SceneMemory`, the newest prior
   committed step's scene plus summary `[code, DramaStepOrchestrator.cs:4059-4082]`), so this is plumbing, not a new
   subsystem: add `PreviousPage` (the tail) and `Placement` (who is where, the open act) to `VerifierRequest`, and ask one
   question — *does this page's opening contradict the previous page's end?* One yes/no, not a narrative audit.
   A `Continuity` rejection is repairable in a way a premise failure is not: the repair message re-sends the **original
   prompt**, which carries SCENE MEMORY `[code, VerifierFeedback.cs:32-40]`, so the writer sees the page it must continue.

**Resist modelling the door.** The temptation is to add a door fact so the check can compare it. The state should not
grow a door: it is prose-owned geometry, it changes with every page, and a fact per door would be a second story to keep
true. The check should compare the *page* with the *page* (C1) and with the *committed placement* (C2), and leave props
to the prose.

---

## 14. "Near" needs a spatial vocabulary the engine does not have

The near-catch is a **geometry** beat: he is on the far side of a door, one room away, in the hall, on the stairs. The
engine's spatial language is `present`, `together`, `alone`, `unobservable`, `sees`, `hidden` `[code, CelTypeChecker.cs:
19-25]`, and none of them expresses *one room away* or *behind that door*. `present` is "on stage" and `together` is
same-location (§11.3), so "near" today is a word in the title, not a state.

The data and the precedent for it already exist:

- `LocationMap.Adjacent(locationId)` is the scenario's authored adjacency (W-8) `[code, LocationMap.cs:9-13, 86-88]`,
  and `AffairPlacement` already reads it to ask whether the husband is one room from the place `[code,
  AffairPlacement.cs:265-266]`.
- The room graph carries door vantages and `blocked`/`partial`/`clear` sightlines with covers
  `[code, content/drama/room-graph/party.json]`, and `CheckFacadeSightline` already reads it at verify time
  `[code, DeterministicVerifier.cs:1081-1129]`.
- The content already has a recorded-separation precedent: `publicfacade.slip-aside` writes
  `facade-stepped-aside {a: wife, b: other, where: 'the next room'}` `[code, publicfacade.slip-aside.md, effects]`.

Three ways to give the near-catch its near, with their costs:

| | mechanism | cost | what it can do |
|---|---|---|---|
| **(i)** | a **recorded separation fact** the beat reads (`aside(wife, husband)` / the existing `facade-stepped-aside` shape) | content only; someone must write the fact, and a beat that invents it is the same problem one layer down | gates **selection** and gives the page a state to honour — the correct place for the gate |
| **(ii)** | a new **CEL predicate** `aside(a, b)` over `LocationMap.Adjacent` | `ICelState` has no adjacency `[code, CelEvaluator.cs:13-77]`, so: interface, evaluator, type checker, plain-language editor, converter, docs — a language change for one beat family | gates selection in the language every author uses; the most honest long-term shape if more than one family needs "near" |
| **(iii)** | a **verifier geometry check** like `CheckFacadeSightline` | no gating power (it runs after the pick) | catches the page that stages a near-catch across the house; cannot stop the beat being chosen |

The shape the evidence points at is **(i) for the gate and (iii) for the page** — the separation is state the content can
read, and the geometry is the room's truth, which is exactly the split `facade` already uses. **(ii)** only earns its
price if a second family needs "near"; nothing in this discussion does.

Note the asymmetry this exposes: the *facade* family got the room graph and a hard check because the operator measured a
facade act in plain sight (§D-239). The *discovery* family has the same geometry problem and no check at all. That is the
cheapest real win in this document — the machinery is written, proven and pointed at one family.

---

## 15. The discovery chain is a knowledge ladder over facts that already exist

Part I §6-B proposes two tiers. The pack already contains the whole ladder; the chain is simply not *using* it. Six
levels, each an existing fact type, each with the evidence it is allowed to claim:

| level | fact (existing) | what it may claim | evidence required | who writes it today |
|---|---|---|---|---|
| 0 **sign** | `noticed {a, b}`, `overheard {a, by, what}` | a sign or a sound; **no act needed** | a visible sign / an audible sound | `discovery.someone-notices`, `husband.hears-something` |
| 1 **suspicion** | `suspected {a, b, how}` | a specific suspicion he acts on | `how` ∈ saw / heard / told / found-evidence / cover-failure / excuse | **nobody in the chain** — the near-catch writes `near-discovery` instead |
| 2 **near** | `near-discovery {a, b, how}`; `nearly-seen {a, b, by, what}` | the moment *nearly* exposed **something** | something compromising to nearly expose | `discovery.near-catch`; the facade focus act |
| 3 **find** | `found-out {a, b, c, what}`, `watched {a, b}`; `seen` (engine) | he learns they were together / he saw something intimate | the scene | `husband.look-for-wife` renders the find, but the extraction writes level 4 instead — that is the defect |
| 4 **discovery** | `discovered {a, b, what, gravity, band}`, `evidence-found` | he learns a specific hidden fact | a source **and** a `what` | `discovery.evidence-appears`; the extraction |
| 5 **stance** | `husband-stance`, `hides-knows`, `knows-she-does-not`, `mutual-pretense` | what he does about it | a level ≥ 3 | the post-discovery family |

Three consequences, and they are the design:

1. **The find is level 3, not level 4.** `husband.look-for-wife`'s page is a find, and the fact that fits it is
   `found-out {c: other, what: '…'}` ("one of the two men clearly learns about the other in her presence"
   `[code, found-out.md, extractionHint]`) or `watched` for the covert sighting. `discovered` is the affair-level fact;
   using it for the find is what makes the session read as an affair before one happens. This is a content+extraction fix,
   **not a new fact family** — the pack has the narrow fact and the hint already.
2. **A near needs something to nearly catch.** Level 2's evidence requirement is the act (or a compromising scene). Two
   gates, two different jobs, and both are needed:
   - **knowledge level** answers *"may he still be surprised?"* — the near-catch is incoherent after a find in the same
     run of the story (D-292's permanent exclusion is the degenerate form of this: level ≥ 3 blocks a level-2 beat);
   - **scene intimacy** answers *"is there anything to nearly catch right now?"* — `act-in-progress` open for the pair
     `[code, ActContinuity.Open]`, or a `sexual-contact` since the scene's `scene-open` `[code, D-283; the fact exists]`,
     or a recorded compromising state (`facade-stepped-aside`, `alone`, `hidden`).
   The near-catch should read **both**: intimacy for the scene, level for the story. A later encounter may hold a
   near-catch again — level 3 does not forbid it — because the level only says he knows something happened once, not that
   he knows what is happening now.
3. **Level 1 is missing and it is the level the NTR engine wants.** "He suspects, and he is wrong" is the engine's
   appetite: the laugh through the wall, the door that was shut, the wife who is flushed for no reason. Today the chain
   jumps sign → near → discovery and never writes `suspected {how}`. The level exists, the hint exists, the `near-discovery`
   influence already writes a `suspected` *belief* `[code, near-discovery.md]` — but no beat writes the fact. Adding a
   level-1 beat (or making `hears-something` land at level 1) is cheap and gives the husband a wrong suspicion the story
   can later confirm or refute.

**The two content edits this implies, in the chain's own terms:**

- **`near-discovery` needs a `what`.** `nearly-seen` already makes `what` mandatory `[code, nearly-seen.md]`; that is the
  shape to copy. Without it, "that was close" has no referent and the fact cannot be told apart from a bump in the night.
  Option: the effect names the open act (`what: act-in-progress.what`) so the near is literally *of* what is happening.
- **`near-discovery`'s effect owner is wrong (§11.4).** Either the effects move `b` (the one nearly caught) or the pair.
  This is a story question, not a mechanism question — see Q10.

**`husband.hears-something` — two beats, not one branched beat.** The current beat writes `overheard {what: 'her laugh,
and then a man answering it'}` `[code, husband.hears-something.md]` — a sign, correctly. The act-grounded variant is a
different beat, not a branch: a branch is the resolved outcome of a check, not an alternative premise — the storylet is
selected on its own preconditions and its effects belong to the entry, while the branch only appends the outcome's
playable clause `[code, Storylet.Effects, BeatContract.ResolvedOutcomes]`. So:
`husband.hears-something` stays the laugh (level 0), and a second beat (the headboard / the muffled rhythm / her voice
through the wall) is gated on `exists(fact('act-in-progress', {a: wife, b: other}))` and writes `suspected {how: 'heard'}`
— a level-1 suspicion **of the act**, which is what makes the discovery chain feel earned. Two beats also keeps the
`preconditions` readable and the cooldown/pacing separate, which a single beat with an act-branch could not do.

---

## 16. Sequencing: the hard check before the premise fix fails the session

A hard `Continuity` class on C1/C2 is only safe after C4 is fixed, and Part I's §7 lists A and B as if they were
independent. They are not.

- A rejected page is re-rendered with the policy's **two** repairs (`maxRepairs: 2` `[code, verifier.default.md]`); after
  that a `RejectStep` class fails the step. The repair can fix a page whose *premise is satisfiable* (it gets the original
  prompt, memory included `[code, VerifierFeedback.cs:32-40]`). It cannot fix a page whose premise is false: the
  near-catch's contract orders "nothing seen" while the previous page had him in the doorway, so every rewrite is a
  rewind or a contradiction. The engine's own history is exactly this shape: D-285's must-include burned three attempts
  on a clause the prose could not satisfy; D-234's cut-back committed only because `Commitment` was soft. Making the
  class hard without fixing the premise converts a silent continuity break into a **failed night** — worse for the
  operator than the rewind, and it will look like the fix caused it.
- A `must-include` continuity clause is also **exempted on a non-landing branch**: `EffectiveAction` downgrades a
  `mustIncludeMissing` to `AcceptWithDeviation` when the class resolves only to non-landing branches
  `[code, RepairLoop.cs:1301-1312]`. `ContinueEncounterClause` is added only on the landed branch for this reason
  `[code, ContractBuilder.cs:727-734]`. A universal clause must make the same choice deliberately, or it silently
  disappears from exactly the beats whose check did not land.

So the order the evidence supports is: **C (extraction/fact shape) and B (act-grounded content) first or in the same
pass, then A**; and A's first increment should be the *predicate* fix (§13, which removes the conflict and needs no
check to help), then the C1 verifier input, then the C2 severity change. C1 before C2 because the C1 check is new and
local; C2 touches a class that other kinds share, and promoting `locationDrift` to `Continuity` changes the severity of
a check that fires in normal play.

---

## 17. The questions, ruling-ready

Part I §8's six, plus the four this pass found. Each is a choice, not a mechanism, and each names what the choice costs.

**Q1 — the find and the near-catch are two beats, and the near-catch is pre-find.** Options: (a) the find is its own
beat (`found-out`/`watched`), the near-catch is pre-find and, later, in-act (recommended); (b) one beat, two outcomes —
rejected, because a storylet's contract and effects are per-entry, so "near" and "find" would need two entries anyway;
(c) both, ordered by knowledge level (this is (a) with the level as the mechanism). *Cost of (a):* the post-find
replacement is the watch/confront family, which the pack has (D-283's `husband.reads`, `husband.reveals`,
`husband.keeps-it-secret`).

**Q2 — severity: hard where the prose writes the state, advisory where it does not.** (a) C1/C2 hard, dialogue/props
advisory (recommended); (b) all hard; (c) all advisory (status quo). The sub-question this pass adds: should
`locationDrift` be promoted from `Presence` to `Continuity` so the existing check stops being advisory (§11.2)?
*Cost of (a):* a re-render on a genuine rewind, and a failed step when the premise is unsatisfiable — which is why §16's
order matters.

**Q3 — the act evidence: name the predicate, not the tier.** The cleanest for the in-act near-catch is
`exists(fact('act-in-progress', {a: wife, b: other}))` — the record D-142 already keeps, scene-scoped, with `what`. For the
after-the-act near-catch, a `sexual-contact {a, b}` since this scene's `scene-open` (D-283's record). For a compromising
non-act scene, a recorded separation/privacy fact (`facade-stepped-aside`, `alone`, `hidden`). Options: (a) act-in-progress
only — narrow and honest, but the near-catch would then compete with the act beats for the same open scene; (b)
act-in-progress **or** sexual-contact since scene-open (recommended) — covers the "that was close" after the act, which is
the operator's page; (c) "a sexual act happened in this story" — too broad, it is the D-292 permanent flag again. *Cost of
(b):* the fact must exist by the time the beat is selected, so the near-catch cannot precede the first contact in the
scene *unless* it reads a compromising non-act state.

**Q4 — `husband.hears-something`: two beats (recommended).** One act-gated branch inside one storylet cannot change the
beat's premise or effects; two entries keep the laugh (level 0) and the sex-audio (level 1) separately readable, separately
paced, and separately cooldowned. *Cost:* one more entry and one more cooldown to author.

**Q5 — the ladder in §15 is the tier design.** (a) the six levels over the existing facts (recommended); (b) Part I's
two-tier split. The difference is level 1 (`suspected`) and level 3 (`found-out`/`watched`), both of which exist and are
unused by the chain. Placement: `discovery.someone-notices` = level 0/1 (a sign, `noticed`); `discovery.evidence-appears`
= level 4 (it needs a source; its precondition already requires `noticed` or `facade-held` `[code,
discovery.evidence-appears.md]`); the near-catch = level 2 with the §15(2) gate. *Cost:* two fact-type edits
(`near-discovery.what`, `discovered` mandatory payload) and one extraction hint (`husband-stance`).

**Q6 — D-292's replacement: two gates, not one flag.** Knowledge level ≥ 3 makes a level-2 beat incoherent; scene
intimacy makes "nothing to catch" incoherent. Keep `discovered` permanent as *knowledge* (he does not forget), drop the
permanent *ineligibility* (a later encounter may hold a near-catch). Options: (a) level + scene intimacy (recommended);
(b) keep D-292 and add the act gate (the later encounter can never hold a near-catch — a false loss); (c) the act gate
alone (a near-catch after a find would still be selectable if an act is open — the same defect at a higher level).
*Cost of (a):* the level has to be derived somewhere (a small function over the facts, the `BetrayalHistory.Of` shape).

**Q7 (new) — D-231's predicate is amended from beat family to scene position.** (a) continue inside an open scene at the
previous page's place (an arrival continues and stages the walk; a cut establishes), establish on a scene opening or the
prologue (recommended);
(b) keep the act-family proxy and add a universal continuation clause (a clause cannot out-argue an instruction that names
the opening's first clause — §13). *Cost of (a):* an operator-visible change to a ruled behaviour (D-231), and the three
instruction sites must be collapsed to one so they cannot drift again.

**Q8 (new) — `discovered` gains a mandatory `what` and `band`, or is reserved for the affair.** (a) mandatory:
`discovered` can no longer be written without saying what was learned (recommended); (b) reserve it: the find writes
`found-out`/`watched` and `discovered` stays the affair-only fact, its optional payload unchanged. Both fix the C3
over-read; (a) also fixes it for `evidence-found`-shaped usage and for `SituationKnowledge`. *Cost of (a):* a pack change,
a migration for any authored writer of `discovered`, and the extraction hint rewritten; (b) is content-only but leaves a
fact whose payload can still be omitted.

**Q9 (new) — the spatial language for "near".** (a) a recorded separation fact for the gate + a room-graph check for the
page (recommended, §14); (b) a CEL `aside()` predicate (the honest long-term shape if a second family needs it); (c) the
verifier check alone (no gating). *Cost of (a):* one fact and one beat's discipline; of (b) a language change across five
surfaces.

**Q10 (new) — who the near-catch moves.** (a) her — the one nearly caught (thrill up, conscience down, the risk that makes
her bolder); (b) the pair (both); (c) keep the husband (status quo). This is the operator's story call, not a mechanism
call: the near-catch is the beat that should make *her* reckless, and today it makes *him* more libidinous instead.

---

## 18. The smallest slices, and the test that would prove each

Not a plan — the shape of one, so the ruling can be sized. Each slice names the layer and the test that would prove it,
in the repository's own naming style.

| # | slice | layer | the test that would prove it |
|---|---|---|---|
| **S1** | the opening predicate (§13, Q7): `ContinueFromPreviousPage` = inside an open scene at the previous page's place; an arrival continues and stages the walk; the three instruction sites collapsed to one | code | `DramaScenePromptBuilderTests.ABeatInsideAnOpenScene_ContinuesThePreviousPage` + `ASceneOpeningBeat_StillEstablishes` + `APlaceCut_StillEstablishes` + `AnArrival_ContinuesAndStagesTheWalk` |
| **S2** | the verifier sees the previous page and the placement; a rewind is a `Continuity` violation (C1) | code + policy | `DramaVerifierClientTests.TheRequestCarriesThePreviousPage`; a scripted verifier fixture returning a rewind → `Continuity`, `RejectStep` |
| **S3** | the continuation clause gets a stable prefix and the parser promotes by prefix (the `Staged:` precedent), not by sentence | code | `VerifierOutputParserTests.AContinuationPrefix_IsPromotedToContinuity` |
| **S4** | `locationDrift` promoted to `Continuity` (or a `Continuity`-class kind), so the existing place check repairs instead of journaling (Q2) | code + policy | `DeterministicVerifierTests.APageThatOpensElsewhere_IsAContinuityViolation`; `RepairLoop` re-renders it |
| **S5** | the near-catch gate (Q3/Q6): knowledge level + scene intimacy; the separation fact (§14) | content (+ a level helper) | `DiscoveryChainTests.TheNearCatch_NeedsAnActInTheScene`; `…IsIneligibleAfterTheFind`; `…IsEligibleInALaterEncounter` |
| **S6** | the narrow facts (Q1/Q8/Q10): the find writes `found-out`/`watched`; `discovered` carries `what`; `near-discovery` carries `what` and moves `b`/the pair; `hears-something` split (Q4) | content + pack | `DiscoveryChainTests.TheFind_WritesTheFind_NotTheAffair`; `NearCatch_RecordsWhatItNearlyExposed`; `HearsSomething_TheLaughIsASuspicion_TheSexAudioIsActGrounded` |
| **S7** | the step-12 replay as a regression fixture: the state at the end of the find, the near-catch not selected (or rejected if it were) | test | `ContinuityRegressionTests.TheNearCatchCannotFollowTheFind` — two committed steps and the selection assertion, not a prose fixture |

S1 and S4 are the two that answer the operator's original question with the least new machinery; S5–S7 are what make the
session *read* as an affair instead of a found one. The order in §16 is C/B (S5–S6) before A (S2–S4), with S1 free to
land first because it removes a contradiction rather than adding a check.

---

## 19. What "fixed" would look like in the four pages

Same session, same four beats, with the design in place:

- **11 — `husband.look-for-wife`.** The find renders as the beat's end (doorway, door open, both see him, the exchange),
  and the extraction writes the **find**: `found-out {c: other, what}` (or `watched` for the covert reading) — not
  `discovered`, not `confronts`. The husband knows *she is with him in a room*; he does not know an affair.
- **12 — `discovery.near-catch`.** It is **not selected**: level 3 already (the find), and no act is open in the scene —
  two independent reasons. The beats that follow are the watch/read/reveal family, which is what a find is for. If a
  near-catch is ever selected, it is *of an act*, it is at the door the state actually gives it, and it moves **her**.
- **13 — `ambient.music`.** The cut is legitimate (a different place), the aftermath is carried by the state and the
  scene memory, and the den does not silently reset.
- **The "that was close".** It cannot be written without a `near-discovery.what` the state holds — the line becomes the
  page's rendering of a fact instead of a fact invented by the page.

And the operator's underlying question — *"so when there is continuity it is just luck?"* — becomes: continuity is
**checked** (C1 against the previous page, C2 against the placement, C4 against the pick), **paid for** (a rewind costs a
re-render), and **not the writer's job alone**. The luck moves from the prose to the contract.

---

## 20. References for Part II

- The code: `VerificationRecord.cs` (the class, the kinds, the class table), `verifier.default.md` (`perClass`,
  `deterministic`), `VerifierOutputParser.cs` (the two promotions), `DeterministicVerifier.cs` (`CheckScenePlace`,
  `CheckFacadeSightline`), `RepairLoop.cs` (`Repairable`, `EffectiveAction`, the outcomes), `VerifierFeedback.cs`,
  `VerifierPromptTemplate.cs`, `IDramaVerifierClient.cs` (`VerifierRequest`), `CelFunctions.cs` (`present`, `together`),
  `CelEvaluator.cs` (`ICelState`), `CelTypeChecker.cs` (the function set), `SceneBrief.cs` (`SceneOpen`/`SceneOpens`,
  the frame text), `DramaScenePromptBuilder.cs` (the three opening instructions, the memory block),
  `DramaStepOrchestrator.cs` (`IsEncounterAct`, `BuildSceneMemory`, the history exception), `ContractBuilder.cs`
  (`ContinueEncounterClause`, the frame clause), `ActContinuity.cs`, `LocationMap.cs`, `AffairPlacement.cs`.
- The content: `discovery.near-catch.md`, `husband.look-for-wife.md`, `husband.hears-something.md`,
  `discovery.someone-notices.md`, `discovery.evidence-appears.md`, `publicfacade.slip-aside.md`; the fact types
  `noticed`, `overheard`, `suspected`, `near-discovery`, `nearly-seen`, `found-out`, `watched`, `discovered`,
  `evidence-found`, `husband-stance`, `hides-knows`, `knows-she-does-not`, `mutual-pretense`; `room-graph/party.json`.
- The record: Part I of this document; `DRAMA-BACKLOG.md` D-234 (the prose wrote the state), D-238 (the `Continuity`
  class), D-239 (the facade sightline), D-285 (the must-include attempts on a staging clause), D-292 (the interim gate);
  `DECISIONS.md` D-283 (crossing), D-293 (the drift), D-294 (the serving act);
  `DRIFT-AND-CIRCULATION-DESIGN-DISCUSSION.md` §11.

---

# Part III — the ruling packet (2026-12-10)

**Purpose.** Part II ends in options; §18 is a list of slices that cannot be filed until someone chooses. This part is
the smallest set of rulings that lets §18 become backlog items. Six decisions, each with the evidence, three or four
valid answers, what each costs, and a recommendation. Answer by letter; the ruling goes into `DECISIONS.md` and the items
are filed against D-233's residual and D-234 (nothing is renumbered).

**How they interact.**

- **B1** (the opening predicate) is independent and can land alone.
- **B2** (who the near-catch moves) and **B4** (its gate) both edit the near-catch family; **B5** is a rider on B4.
- **B3** (the find vs the affair) is independent of B2/B4 but shares their pack pass.
- **B6** is a process choice that only matters if any fact payload changes — which B2, B3 and B4 all propose. It is the
  trap D-293 recorded for `forbidden-touch`: the fact lives in the pack, and the converter that generates it from the
  legacy source still emits the old shape, so the next `convert` reverts a pack-only edit.

---

## B1 — What decides whether a page continues or establishes? (Q7)

**The evidence.** D-231 ruled that a cold open is right for the world/social/display beats and that the sex acts continue.
The implementation chose the beat *family* (`IsEncounterAct`: tags `ladder`/`finish`, id `finishresolve.*`)
`[code, DramaStepOrchestrator.cs:3132-3144]`, and every non-act beat is ordered to *establish* in three places while the
SCENE FRAME and SCENE MEMORY order it to *continue* `[code, DramaScenePromptBuilder.cs:169-171, 591-594, 952-956]`. The
step-12 rewind is the establish instruction being obeyed.

| option | what it does | pros | cons |
|---|---|---|---|
| **A. Scene position** | continue inside an open scene at the previous page's place; establish on a scene opening, the prologue, or a cut to a place with nobody carried over; an arrival continues and stages the walk | keeps D-231's intent (a cold open at a boundary is right) and fixes both proxy failures (step 12, an act that opens a scene); the facts already exist in the brief (`SceneOpen`/`SceneOpens`); no verifier needed to remove the rewind | amends a ruled change, so it is an operator decision; the three instruction sites must collapse to one and the "same place" needs the previous page's place |
| **B. Keep the family, add a universal continuation clause** | no predicate change; every contract gains "continue from the previous page" | cheapest code change (one clause); nothing about D-231 moves | an instruction fighting an instruction — the clause cannot out-argue the sentence that names the page's first clause; must-include is not deterministically checked (`mustIncludeTermCheck: false`); the clause is exempted on non-landing branches |
| **C. Two rules (act family + same-place non-act)** | A for non-act beats, the family rule kept for acts | smallest apparent change | two sources of truth for the same question — the exact drift the repo's "one instruction, one scope" rule forbids |
| **D. Status quo** | the writer decides | nothing changes | the operator's report stands: continuity is luck |

**Recommendation: A.** It is the only option that removes the contradiction rather than adding a voice to it, and it is
already expressible from `SceneOpen`/`SceneOpens` and the previous plan's place. The amendment to D-231 is in the
predicate, not the intent: a cold open stays right at a scene boundary, which is what D-231 was protecting.

**Unlocks:** §18 S1. Removes the rewind at the source, before any check exists.

---

## B2 — Who does the near-catch move? (Q10)

**The evidence.** The beat writes `near-discovery {a: husband, b: wife, how: 'heard'}` `[code, discovery.near-catch.md]`,
and the fact's effects are `selfRegard -2`, `conscience -1`, `libido +1` on `a`, plus a `suspected` belief on `a`
`[code, near-discovery.md]` — `a` is "the person who nearly found out". Her risk moves him; she is untouched.

| option | effect | pros | cons |
|---|---|---|---|
| **A. Her (`b`)** | the same set (selfRegard −2, conscience −1, libido +1) on the wife, plus a thrill term (proposed +2) | "that was close" gains a state answer; the risk feeds the crossing economy (the warm-up ladder's own terms); the beat's drama lands on the character it is about | the husband's near-miss no longer costs him anything, which loses a little of the humiliation/compersion texture |
| **B. Both, symmetric** | both get conscience −1 / libido +1; he keeps selfRegard −2 | matches D-293's "a touch moves both people" precedent; one rule for all near-catches | her movement is diluted; `selfRegard −2` on a compersion-high husband reads wrong; he is often not even present |
| **C. Keep the husband (status quo)** | nothing changes | no pack change | the operator's page ("both of them know how close it was") has no state under it |
| **D. Her, heavier; him, lighter** | her full set + thrill; him tension +2 only | keeps both registers, asymmetric by role | two effect blocks to tune and defend; more than this beat needs |

**Recommendation: A**, with the exact magnitudes authored against the crossing economy (the proposed set is deliberately
the same shape as `forbidden-touch`'s, so near-misses compound toward the crossing rather than resetting). The
`suspected` belief stays on `a`: suspicion is his, the risk is hers.

**Rider (naming, not effects).** The session `5763a182` failure at step 37 was a `near-discovery` written for a pair the
beat did not bind `[journal, D-283 open item 2]`. Whatever this ruling, the beat's contract and its fact must name the
**same** pair; that is the reconciler's `DRAMA-EXT-001`, not a new rule.

---

## B3 — Is the find its own beat, and what does `discovered` carry? (Q1 + Q8)

**The evidence.** Step 11 renders the find and the extraction writes `discovered` + `husband-stance {confronts}`
`[Part I §4, journal]`. `discovered`'s `what`/`gravity`/`band` are optional `[code, discovered.md]`, so the find and the
affair are one fact. No storylet writes `discovered` — it is extraction-only `[code, grep of content/drama/Storylet]` —
and a claim missing a required arg discards that one fact with a journaled reason, it does not fail the extraction or the
step `[code, ExtractedFact.ReadFact]`.

**(a) The beat shape.**

| option | pros | cons |
|---|---|---|
| **A. Two beats: the find is `look-for-wife`'s end; the near-catch is pre-find and, later, in-act** | the sequence becomes one-way by construction; the post-find replacements already exist (`husband.reads`/`reveals`/`keeps-it-secret`) | the near-catch loses its "after the find" slot (which was never coherent anyway) |
| **B. One beat, two outcomes** | one entry | a branch is the outcome of a check, not an alternative premise — the storylet's gate and effects are per-entry, so it needs two entries regardless |
| **C. Leave the beat order to the gate (§B4)** | nothing extra to author | the session's beat order was itself the defect |

**(b) The fact shape.**

| option | pros | cons |
|---|---|---|
| **A. Reserve `discovered` for the affair; the find writes `found-out`/`watched`** | content+extraction only, no schema change; uses facts that exist with the right hints | `discovered`'s hint still says "who was where", so the over-read can recur unless the hint is tightened in the same pass |
| **B. Make `what` required on `discovered`** | the over-read becomes impossible to write | a pack change; an omitted `what` discards that fact (journaled, not fatal); the migration-source question (B6) |
| **C. Both** (narrow the hint **and** require `what`) | the root is closed at the schema and at the hint | both costs at once; but the pack pass is already happening for B2/B4 |

**Recommendation: (a) A + (b) C**, with **(b) A** as the fallback if the operator wants no schema movement this pass.
The cost of C collapses because B2 and B4 already require a pack pass; the one added risk is that the extractor has to
always supply `what`, and a miss costs the fact, not the step.

---

## B4 — What may the near-catch nearly catch, and how does D-292's flag become a level? (Q3 + Q6)

**The evidence.** The gate is presence only `[code, discovery.near-catch.md]`; D-292 added a permanent
`not exists(discovered)` because a later near-catch is legitimate but the after-the-find one is not. The act records
exist: `act-in-progress` (D-142, scene-scoped, with `what`) and `sexual-contact {a, b, what}` (D-283).

**(i) Something to catch.**

| option | pros | cons |
|---|---|---|
| **A. `act-in-progress` open for the pair** | exact and scene-scoped; the "near" is literally *of* the act; reads the record D-142 already keeps | the near-catch competes with the act beats in the same open scene; a narrow window |
| **B. A, or a `sexual-contact` since this scene's `scene-open`** | also covers the after-the-act "that was close" — the operator's page; both facts exist | two predicates to keep coherent; the pair must still be together and compromised for the after-the-act case |
| **C. Any `sexual-contact`/`crossed` in the story** | simplest | that is D-292's permanent flag rebuilt |
| **D. A compromising non-act state (`facade-stepped-aside`, `alone`, `hidden`)** | allows a near-catch of a conversation | this is what produced step 12 — the operator rejected it by name ("they have not done anything other than be alone in a room") |

**(ii) The one-way rule.**

| option | pros | cons |
|---|---|---|
| **A. Level + scene intimacy** | he cannot be surprised by what he already knows; a later encounter can still hold a near-catch | needs a small level helper over the facts (the `BetrayalHistory.Of` shape) |
| **B. Keep D-292 + the act gate** | no helper | a later encounter can never hold a near-catch — a permanent ineligibility that is not true to the fiction |
| **C. The act gate alone** | no helper | after a find, an open act makes the beat legal again — the rewind at a higher level |

**Recommendation: (i) B + (ii) A.** The act is the scene's evidence, the level is the story's. The near-catch can then
play in a later encounter without replaying a scene the husband already saw.

**Rider (B5).** (i) alone is still satisfied with the husband across the house — the gate says nothing about proximity.

---

## B5 — Does the near-catch also require proximity? (Q9 rider)

**The evidence.** `present()` is on stage and `together()` is same-room `[code, CelFunctions.cs:128-131, 257-258]`; there
is no `adjacent`/`aside` predicate `[code, CelTypeChecker.cs:19-25]`, though `LocationMap.Adjacent` and the room graph's
door vantages exist and `facade` already uses the graph in a hard check `[code, DeterministicVerifier.cs:1081-1129]`.

| option | pros | cons |
|---|---|---|
| **A. A recorded separation fact for the gate + a room-graph check for the page** | the separation is state the content can read; the geometry is the room's truth; reuses the facade pattern | one fact and one beat's discipline to author; the check runs after the pick |
| **B. A CEL `aside(a, b)` predicate over `LocationMap.Adjacent`** | the honest long-term shape if several families need "near" | a language change across five surfaces (interface, evaluator, checker, editor, converter) |
| **C. The verifier check alone** | cheapest code | no gating power — the beat is still selected across the house |
| **D. No requirement** | nothing to build | the writer invents the door again |

**Recommendation: A.** B only if a second family needs "near"; C is not sufficient alone and D repeats the defect.

---

## B6 — If a fact type changes, what happens to the migration source?

**The evidence.** The fact payloads are generated — `near-discovery`'s arg and `suspected` influence by
`EventTypeConverter` `[code, 372-397]`, `discovered`'s args by `KnowledgeFactTypeConverter` `[code, 65-67]` — so a
pack-only edit is reverted by the next `convert`. D-293 recorded exactly this trap for `forbidden-touch` (open item 3),
and the repository rule is that the converters are not edited unless the operator asks.

| option | pros | cons |
|---|---|---|
| **A. Update the converter source in the same change** | the pack and its source stay one truth; no revert trap | edits migration code, which the working agreement restricts to an explicit request |
| **B. Pack-only, with the divergence recorded in the item and D-293's list** | no converter edit | a future `convert` silently reverts the content change; the trap has already bitten once |
| **C. Avoid fact changes this pass** | no trap | B2/B3/B4 would be weakened to prose-only, i.e. the defect survives |

**Recommendation: A**, given the operator's explicit permission. It is the only option where the content change and its
generator cannot drift apart.

---

## The answer sheet

**Ruled 2026-12-10 (D-302).** The filed items are D-303-D-308.

| blocker | the ruling |
|---|---|
| **B1** opening predicate | **A** - scene position: continue inside an open scene at the previous page's place; establish on a scene opening, the prologue, or a cut; an arrival continues and stages the walk |
| **B2** who the near-catch moves | **A** - her; the `suspected` belief stays with him |
| **B3(a)/(b)** find as a beat / `discovered` | **A** - the find is its own beat; **C** - `discovered` requires `what` and its hint narrows |
| **B4(i)/(ii)** the gate / the level | **A** - `act-in-progress` or a `sexual-contact` in this scene; **A** - the knowledge level replaces D-292's permanent flag |
| **B5** proximity | **A**, with the recorded deviation: no stored separation fact (no producer); the gate reads `not together` and the adjacency is the room-graph reading |
| **B6** migration source | **A** - the converter source is updated in the same change (the operator's "1") |

The work: **D-303** (the opening predicate), **D-304** (the near-catch rebuilt), **D-305** (the find and `discovered`),
**D-306** (the near's separation and adjacency), **D-307** (the continuity input - gated on the still-open severity
question), **D-308** (the policy editor's two missing classes). The two deferred decisions are Q2 (severity) and Q4/Q5
(the `hears-something` split and the ladder's full content set).
