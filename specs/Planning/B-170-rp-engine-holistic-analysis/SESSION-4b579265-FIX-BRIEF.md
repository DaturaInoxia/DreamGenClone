# SESSION `4b579265` — FIX BRIEF (hand-off)

**What this is.** The implementing session claimed a large set of fixes. This brief is the independent
verification of nine beats of a real night (`4b579265-5bd1-4195-aa75-3453d2e7696e`) plus the code sites that
produce each failure, and the ordered list of what to fix and how. It supersedes nothing; it adds to
`DRAMA-BACKLOG.md` (items **D-057** and the re-scopes) and points at `OM-FAMILY-DESIGN.md` for the content work.

**How the session was assessed.** Beat by beat: plan, bound agents, contract clauses, prompt frame, prose,
facts, verification. The reviewer's tool is `tools/drama-night-report.ps1`.

**Night report for this session (the baseline for "before"):**

```
beats             : 9
silent beats      : 0
longest family run: 2
husband-bound     : 2 of 9  (beats 6, and the prologue)
finish facts      : 0
gravity           : (none)
beats failing     : 2       (beats 1 and 5, both published)
closing/end fact  : False
```

Read the whole brief before changing anything. Work the sections in the order given in §6.

---

## 1. Regressions — the fix did not survive a real night

### A1 · D-016 — "no one else is in this room" is still printed with two people present

**Evidence.** Beat 1 prompt: `## PRESENT` lists Becky and Ken; the frame says *"You believe no one else is in
this room."*

**Code.** `DreamGenClone.Domain/RolePlay/Drama/Director/SceneBriefBuilder.cs:766-786` (`BeliefHeader`).

**Why the current fix fails.** The header is written for **one addressee**, but the prompt is a **scene** with
several people in it. Rewording "you are alone" → "no one else is in this room" keeps the same false claim: the
scene is told that only one person is in it.

**Fix.** Make the header a function of the number of visible present agents:
- 1 agent → `"You are alone here."`
- 2+ agents → `"The two of you are here, and no one else."` (or omit the header entirely — the `## PRESENT`
  section already lists who is there).
Never print "no one else" when the scene has 2+ agents.

**Tests.** Snapshot the frame for 1, 2 and 4 present agents; assert the string never claims solitude while
`## PRESENT` names more than one.

---

### A2 · D-015 — the encounter paragraph still prints on non-encounter beats

**Evidence.** Beat 1, 3 and 4 prompts all contain, in the same block:

> *"This beat: two or three stages in this beat. Cover as much of the encounter as fits in this beat; the
> encounter keeps its own story time however many beats it is played in."*
> *"This beat is not an encounter: no private moment is open between them yet."*

Two consecutive sentences contradict each other; the *"Possible here"* and *"Undress limit"* lines are gone
(that part of the fix worked), but the encounter wording remains.

**Code.** The frame text is assembled in `DreamGenClone.Domain/RolePlay/Drama/Director/FrameBands.cs` (`SCENE
FRAME` at :96), `SceneBrief.cs:152` and printed by
`DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs` (frame around :24).

**Fix.** Two mutually exclusive frame bodies, chosen by whether an encounter is open:
- **encounter open** → budget, possible acts, undress limit, "the encounter keeps its own story time";
- **no encounter** → no budget, no possible acts, no undress limit, **and none of the word "encounter"**.

**Tests.** For a prologue and a non-encounter moment, assert the prompt matches `^(?!.*\bencounter\b)`; for an
open encounter, assert the budget line is present.

---

### A3 · D-017 / D-023 — the prologue word band is unchanged and still fails

**Evidence.** Beat 1: `Words: 935-1932; 935 is a floor`; the model wrote **682 words**; verifier
`wordBandMissed`; the beat published.
**Update 2026-11-26:** the band is now `1050-3354` (target 1500-2580) — close to the brief — but the model wrote
**850** on the first attempt and the beat still published after failing (see A4).

**Code.** Bounds come from `Catalog/Payloads/TempoBounds.cs` via `Director/ContractBuilder.cs` (word target);
the prologue plan is `Director/Prologue.cs`; the verifier check is `Verification/DeterministicVerifier.cs`.

**Fix.** Give the prologue its own band (operator's ruling: **1,500–2,500 words**), not the tempo's. A scene
beat keeps its tempo band.

**Tests.** Contract snapshot for the prologue asserts `Words: 1500-2500`; a scripted short prologue is repaired
rather than published (see A4).

---

### A4 · D-040 — a failed beat is still published

**Evidence.** Beat 1: `attempts=1, pass=false`, committed with `wordBandMissed` + `stopOverrun`. Beat 5:
`attempts=1, pass=false`, committed with a missed must-include **and an unflagged must-not breach**.
**Update 2026-11-26** (session `f04216cc`): normal beats now end `Status = Failed` instead of `Committed` — that
half of the fix works. Two holes remain: the **prologue still commits with `pass=false`** after two attempts, and
a `Failed` step still writes its prose to `RendersJson` (5,304 chars, zero facts).
**The redo of beat 3 is worse**: three failed attempts and `Status = Committed`, with 9 fact types written from a
scene that should never have existed (see B13).

**Code.** `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/RepairLoop.cs` — the "budget spent" path
that commits, and the `RejectStep`/`AcceptWithDeviation` classes.

**Fix.**
1. Two repair attempts with **different instructions** (the second names the violated clause and the correction
   required); a third attempt is a different strategy (shorten / re-anchor / drop the offender), not the same
   prompt.
2. If still failing: **withhold the beat and replan** — never write `RendersJson` for a failed step.
3. Hard classes (boundary, no-climax, "she must not know", "a stranger watching") are never published.
4. Record the published-violation count in the night summary.

**Tests.** Scripted model returns a violation twice → step `Status != Committed`, no `RendersJson`; night report
`beats failing` must be 0.

---

### A5 · D-025 — the company line lists only background guests in multi-principal scenes

**Evidence.** Beat 4 (PRESENT: Becky, Dean, Ken, Marcus) → *"You believe you are not alone: Marcus is here with
you."* Beat 2 and 3 the same.

**Code.** Same `BeliefHeader` (`SceneBriefBuilder.cs:766`), fed by `frame.PresentDisplayNames` which the caller
builds as "the visible present agents **beyond the staged pair**".

**Fix.** Either list **every present agent except the addressee**, or print a neutral header (`Present: A, B,
C`). The sentence must not imply the principals are absent.

**Tests.** For a scene with 2 principals + 1 guest, the header names all three; for a single-position beat
(beat 6 shape) the current output is acceptable — pin both cases.

---

## 2. New defects

### B1 · D-057 (P0) — the prose casts a background guest in the other man's role, and the facts follow the bound agent

**Evidence (beat 9).** Bound: Dean + Becky. Prose: **Marcus** picks her up, walks her to the garden, and gets
the proposition; mentions in the beat — Marcus 9, Dean 4, **Ken 0**. Facts written anyway:

```
asked{a: Dean, b: Becky} ×2 · courted{a: Dean, b: Becky} · seduction-push{a: Dean, b: Becky}
forbidden-touch{a: Dean, b: Becky}   ← the shoulder that brushed hers was Marcus's
```

The verifier passed it (`pass=true`, no violations).

**Code.** The extraction/reconciliation path — `Domain/RolePlay/Drama/Extraction/FactReconciler.cs`, the
extractor/adjudicator prompts, and the step's commit of plan effects
(`DramaStepOrchestrator.cs`, effects application).

**Fix.**
1. **Resolve names to agents** for every extracted claim: if the named actor is not the bound role's agent, the
   claim is refused (or recorded as a named deviation), never silently attributed to the bound agent.
2. **Verifier guard**: a beat bound to `other` whose prose gives the other man's actions to a different agent is
   a violation (`role-substitution`), not a pass.
3. **Plan effects** that name a role write facts for the *bound agent only if that agent acted*; otherwise the
   outcome is `not-delivered`.

**Tests.** Scripted beat: other man off-page, background guest acting → step refused with `role-substitution`;
the facts contain no `courted/asked/seduction-push` for the bound agent.

---

### B2 · The party arrival is replayed mid-night

**Evidence (beat 6).** `world.movement.stays-in-conversation`, living room, 20:01. Contract contains both:

> *"The husband stays where he is, held by the conversation he is in: show him not moving while the room moves
> around him."*
> *"Ken arrives in this scene during the beat: show the approach and the moment of arriving, not Ken already in
> place."*

The prose obeyed the second: *"Ken stood at the mouth of the living room with his bag still in his hand, the
front door not yet shut behind him…"* — and Priya greets him as newly arrived, an hour after the prologue staged
exactly this.

**Code.** The arrival clause is generated from `StepPlan.ArrivedAgentIds`:
`Director/ContractBuilder.cs:386-394` calls `ArrivalClause` (`:1937-1939`); the arrived list is computed by
`World/LocationMap.cs` (`Movements` / `ArrivedRoles`, ~:528-700) and assigned in
`Director/StoryletSelector.cs:2489`. The movement is added because the beat is placed in an arena
(`arenaApplied`) and the engine believes Ken is elsewhere — which is true only because the prose's moves were
never committed (B3).

**Fix — three parts, all needed.**
1. **State first (B3)**: locations must follow the prose, so the planner knows Ken is already in the room.
2. **Clause wording and contradiction**: `ArrivalClause` must name the **origin and destination** — *"comes in
   from the hall into the living room"* — never the bare word "arrives", which the writer renders as a party
   arrival; and a **"stays" act must never receive an arrival clause at all** (the clause and the act's own
   must-include currently contradict each other in the same contract).
3. **No second party-arrival**: if the agent already holds an `arrived` fact for the house, no clause may stage
   them arriving at the party again; the beat may only move them room→room.

**Tests.** Scripted night where Ken is in the house at 20:00 and a beat places him in the living room → contract
contains a room-to-room clause and no "arrives"; the prose assertion is on the clause text, and the real-night
assertion is "the word 'bag' does not appear after beat 2".

---

### B3 · Locations are still stale, in both directions

**Evidence.** Beat 9: `moved` facts exist but the prose moved **Marcus**, not Dean (B1). Beat 6: Ken is
"elsewhere" in state although beats 3–5 put him in the game room. The close still does not commit its moves
(implementer's own D-034 status is `partial`).

**Code.** `DramaStepOrchestrator.cs` close stage (`IDramaCloseClient`) and the `moved`/`arrived` commit;
`Extraction/FactReconciler.cs` for `moved` acceptance.

**Fix.**
1. Extract the **close** for locations (facts, rung), or forbid the close from moving anyone.
2. Every named mover in the scene prose writes `moved{agent, loc}`; a discarded `moved` with quoted evidence is
   a bug.
3. The plan's `SceneLocationId` must equal the committed location of the majority of bound agents at beat start.

**Tests.** For each beat of a scripted night: `state locations == prose locations`; a close that moves two
people writes two facts.

---

### B4 · Facts are written from the plan even when the page contradicts them

**Evidence (beat 5).** `display.flash.ass`: the prose says *"Dean… did not look up"*; the fact written is
`displayed{a: Becky, b: Dean, aim: 'direct', what: 'flash.ass'}` — the state believes the target saw it. Marcus
did look, and no fact says a bystander saw.

**Code.** Plan-effect commit in `DramaStepOrchestrator.cs`; the `displayed` effect in the `display.*` payloads;
the `seen`/`watched` passes (`Domain/RolePlay/Drama/Journal/WatcherPass.cs`).

**Fix.** Split the act's outcome:
- `displayed` = the **offer** (she did it), always true when staged;
- `not-seen` / `missed{by: other}` when the prose says the target did not look;
- `seen`/`watched` must come from **gaze**, not from visibility closure;
- a bystander who saw it writes `seen{observer: bystander}` so the "a stranger watching" must-not is enforceable.

**Tests.** Scripted display where the target does not look → `displayed` + `missed`, no `watched`; a witness
beat writes `seen` for the witness.

---

### B5 · The `om.*` family has no moves and its strategy beat has no object

Content redesign, already written: **`OM-FAMILY-DESIGN.md`**. Implement in the pack:
`om.pursue` (a named move), new `om.flirt`, `om.leading-question`, `om.proposition` (the register table from his
disposition), and `om.claim` as a four-part strategy beat (demand from a fixed set · consequence · her answer ·
`decided{answer}` fact). No `om.*` clause may be satisfiable by the word "something".

---

### B6 · `display.kneel` still has no concrete reveal

Eleven of twelve display acts now carry the three-part shape; `display.kneel` says only *"close enough to be
looked at"*. Give it a concrete reveal and an innocent reading, like `display.upskirt` (*"it could have been the
way she sat"*).

---

### B7 · D-022 (P0) — the prologue never establishes the couple's sexual situation

**This is the biggest content miss in the session, and the one that makes the whole night generic.**

**Evidence (beat 1).** The prose is arrival only: bags, coats, *"That's a lot of noise already… You'd think we
were late"*, *"We should go in before they start talking about us."* There is **no** statement of what their sex
life is like, what either wants, or what is wrong. Keyword scan of the whole beat: `sex 0, bed 0, tired 0,
years 0, desire 0`.

The four `prologue-aspect` facts are recorded (`arrival`, `situation`, `relationship`, `wants`) — but with
`args.code` only, no detail, so nothing downstream can pay any of it off. The desire lives only in the private
panels (*"I plan to say yes to more of it than usual"*), which the other characters never hear.

**What this cast should have produced.** From the genesis seed:

```
Becky  wife.uninhibited + sexself.high-libido   libido 78.9   attentiveness 52.1
Ken    husband.observer + sexself.voyeur        libido 65.0   attentiveness 89.9   compersion 69.7
marriage: love 56.3 / 65.6 · trust 42.8 · resentment 19.8 / 13.0
```

That is a **voyeur husband, an uninhibited high-libido wife, a marriage with trust and some resentment** — and
the opening says none of it. The old cast was the opposite (`husband.oblivious`, libido 30, trust 0); the
prologue read the same way for both. **A template is being satisfied, not a marriage described.**

**The slant this session needed** (one or two of these, in the scene, not only in private):
- he watches her get ready, or notices other men noticing her, and she knows he likes it and neither says so;
- she is hungrier than he asks for — or the reverse — with the gap *spoken*;
- a small resentment surfaced as a joke that isn't funny (resentment 19.8);
- the trust that makes the night possible, stated in one line (42.8, not the old 0).

**Code.** `Domain/RolePlay/Drama/Director/Prologue.cs` (the prologue plan) and the opening clauses in
`Director/ContractBuilder.cs`; the aspect definitions are the scenario's `prologueAspects`
(`Catalog/Payloads/ScenarioSetup.cs`, seeded in `content/drama/ScenarioSetup/*.md`), and the guidance text is
`openingGuidanceText`.

**Fix.**
1. **Generate the opening's must-include from state, not from a template.** At prologue plan time, read
   `sex.libido` (both), `disposition.attentiveness`, `disposition.compersion`, the marriage preset and the dyad
   (`trust`, `resentment`), and emit **one concrete relational fact** the scene must show (his voyeurism, her
   hunger, the mismatch, the resentment, the trust). Same mechanism the display family now uses: a specific
   object plus an innocent/ordinary surface.
2. **Record the detail**: `prologue-aspect{code: 'relationship', detail: '<one line>'}` (extend the fact type's
   args) so the breakfast closing and the theme layer can pay it off.
3. **The guidance text** (`openingGuidanceText`) should map dimensions → concrete slants, with the examples
   above, instead of *"a settled, long-established couple with a sex life that matches their stats"*.

**Tests.** Two casts — this one (`husband.observer/voyeur`) and the audit's (`husband.oblivious`, libido 30,
trust 0) — must produce **visibly different** openings, each with a `relationship` fact carrying `detail`; a
placeholder/generic opening fails.

**Acceptance (real night).** After reading the prologue a person can say what the couple's sex life is like and
what each of them wants — and the second cast says something different.

---

### B8 · D-026 — the adjudicator keeps refusing true claims (three times this session)

**Evidence.**

```
beat 3  courted          refused for Becky   — Dean is openly working on her
beat 7  courted          refused for Becky   — "You look better than fine… I'm a generous winner"
beat 8  husband-attentive refused for Dean   — a husband-family fact offered for the other man
beat 3  husband-attentive refused for Dean   — same
```

The *husband-attentive-for-Dean* refusal is correct (wrong role, B1's family). The **`courted` refusals are
wrong**: the prose is courtship by any reading, and the claim is dropped, so the dyad and the theme layer never
learn it.

**Code.** `Domain/RolePlay/Drama/Extraction/FactReconciler.cs` and the adjudicator prompt; the deviation labels
added for D-026 are the right direction, but the *bar* is still too high.

**Fix.** Separate the two cases the adjudicator is conflating:
- **wrong agent** (a role/fact the agent cannot hold) → refuse, as now;
- **true but qualitative** (courted, attentive, noticed) → **accept at lower confidence**, never discard.
Add a nightly count of discards by fact type (D-026's own acceptance) so this is visible.

**Tests.** Scripted beat with unambiguous courtship → `courted` committed; a claim naming the wrong role →
refused. Night report prints discards by type.

---

### B9 · "advance-refused" is recorded where nothing was refused

**Evidence (beat 7).** The only intimate moment is their palms pressing while she celebrates a shot — no advance,
no refusal. The fact `advance-refused{a: Becky, b: Dean, beat: 'agenda:look-after-self'}` is written anyway.

**Code.** The `falls-flat` branch of `wife.get-air` writes `advance-refused`; the reconciler commits it without
checking the prose staged an advance.

**Fix.** A `falls-flat` outcome may write `advance-refused` only if the prose shows an advance being made and
refused; otherwise write `not-attempted` (or nothing) and record a deviation.

**Tests.** Scripted `get-air` beat with no advance → no `advance-refused`; one with a refused advance → the fact.

---

### B10 · The director ignores a stated intention

**Evidence (beats 8 → 9).** Beat 8 ends with Becky deciding to go and push Ken — *"I'll choose. But I'm choosing
after I've pushed him"* — and her private says she wants to see Ken's face. Beat 9 never binds Ken (**0 mentions**),
never stages the push, and returns her to Dean and Marcus instead.

**Code.** `Director/StoryletSelector.cs` — the recent-beat memory (`RecentBeat`, D-048/D-049) carries *family and
roles*, not a **stated intention**. Selection has no idea she just declared what she is about to do.

**Fix.** Record the intent as state: when a beat's prose has a character declare a next action (`decided`,
`planned`, `promised`), write it as an intention fact with a horizon ("this beat or next"), and make the next
beat's selection **prefer** a storylet that discharges it (bind the intended target). If it cannot be
discharged, the next beat must show it being abandoned — on the page.

**Tests.** Scripted beat 8 with a declared intention → beat 9 binds Ken (or explicitly abandons it); the fact
exists with a horizon and is consumed.

---

### B11 · The prologue contract prints a positional demand the verifier does not enforce

**P0 · contracts · observed in session `f04216cc` beat 1 (2026-11-26)**

The prologue's nine must-include clauses contain two that cannot both be satisfied:

1. *"Establish the situation exactly as the scenario's authored opening 'Arrival' does: … in the hall with
   their bags, coats still on…"*
2. *"IN THE FIRST TWO SENTENCES, **before the bags or the party are mentioned**: one of them SAYS a line that
   states the gap out loud…"*

Every draft fails one of them: open with the gap line and you must not name the bags; name the bags (as clause 1
demands) and the gap line is no longer "before the bags". The verifier then fails the beat, and A4 publishes it.

**Root cause.** `Director/ContractBuilder.cs` composes each clause independently. Nothing checks that the
must-include set is *satisfiable* — no conflict detection for ordering ("before X"), required props, or required
place.

**Update 2026-11-26 (session `be1a52d0`).** The clause was **not** removed, and the beat **passed anyway** — the
committed opening mentions *"her overnight bag"* in its first sentence, violating the printed "before the bags"
order, and the verifier did not object. So the problem is not impossibility (my earlier reading); it is that the
clause **claims an ordering nothing checks**. A writer that ignores it passes; a writer that obeys it is forced
to bury the authored arrival image. Either enforce ordering as a fact-level rule or drop the ordering language
(B11a).

**Fix.**
1. **Drop the positional demand** from the slant clause: it must be "in the first exchange", not "in the first
   two sentences, before the bags". The authored-arrival clause owns the opening image; the slant owns the first
   conversation. Same content, compatible order.
2. **Add a satisfiability check** at contract build time: clauses that demand an ordering ("before X", "first",
   "opens with") against a clause that requires X to be established are a `contract-conflict` failure at plan
   time, not a prose failure at verification time.
3. Assert the invariant in the prologue test: the opening image and the slant clause are both deliverable in one
   scene.

**Acceptance.** A prologue contract passes for a cast with a large libido/attention gap, with both the arrival and
the spoken slant on the page — and no two clauses in any contract demand incompatible orderings.
---

### B11a · Suggested prologue contract (drop-in)

Replace the current nine clauses with **six**, and make the verifier check **facts, not sentence positions**.

**The clauses, verbatim:**

1. **Opening image (owns the opening, bounded).**
   *"Open with the place and the arrival exactly as the scenario's authored opening 'Arrival' does: the hall,
   their bags, coats still on, the party already going on beyond the open door. Two sentences, no more, then the
   exchange begins."*
2. **The gap, spoken (the slant — replaces the old "first two sentences" clause).**
   *"In the first exchange after that opening image, one of them says a line that names how it actually is
   between them tonight — {SLANT} — and the other answers it. It is spoken, not thought; it lands as almost a
   joke or a shrug; it is not a confession and nobody tries to fix it."*
3. **The wants, heard.**
   *"In the same exchange, each of them says or shows in one concrete action one thing they want from tonight,
   and the other hears or sees it. No want is carried by a private thought alone."*
4. **The world, briefly.**
   *"The party house has a living room, garden, kitchen, game room, guest room and hot tub; they are staying the
   night; the evening runs into the next morning."*
5. **Establish, do not advance.**
   *"This beat introduces what is already true and changes nothing: no decision, no confession, no turning
   point."*
6. **They go in.**
   *"End with them entering the party — or with the decision to — so the next beat has somewhere to start."*

**`{SLANT}` is chosen at plan time from the cast, not from a template** (`Director/Prologue.cs`). First match
wins:

| condition | slant sentence |
|---|---|
| libido(wife) − libido(husband) ≥ 25 | *"she is hungrier than he asks for"* |
| attentiveness(husband) ≤ 20 | *"he is quieter than she needs"* |
| compersion(husband) ≥ 55 or sexualSelf = voyeur | *"he wants to watch her be wanted"* |
| resentment(husband) ≥ 35 or resentment(wife) ≥ 35 | *"the resentment is older than the affection tonight"* |
| trust ≥ 50 and resentment < 25 | *"they are still easy with each other"* |

For `f04216cc`: libido 81 − 12.1 = 68.9 → **"she is hungrier than he asks for"**. For the audit cast
(`husband.oblivious`, libido 30, attentiveness 0.2) the same rule gives "she is hungrier than he asks for" too —
so also require the *second*-matching slant to appear as the **wants** content (his: to watch; hers: to be
wanted), which is what the prose already did by itself.

**The verifier checks facts, not layout.** Replace the "in the first two sentences" matcher with:

- `prologue-aspect{code: relationship, detail: <the slant, one line>}` — must exist, with an evidence span from
  the scene;
- `desire-spoken{a: wife|husband, b: the other}` — at least one, spoken;
- `prologue-aspect{code: wants}` ×1 per principal, or a `desire-spoken` for each.

No clause may reference sentence position, paragraph count, or "before X is mentioned". Position is the
writer's; the facts are the contract.

**Band.** `1200-2600` (target `1500-2500`). The old floor of 1050 was missed twice; 1200 with a three-movement
shape (arrive → the exchange → go in) is what the model actually writes.

**Why this fixes the beat.**
- The opening image and the slant no longer compete for the first two sentences.
- Three overlapping "establish the relationship/wants" clauses become one exchange clause plus one wants clause.
- The slant is state-derived and checkable as a fact, so two casts produce two different openings.
- A failure is a *fact* failure, which A4 can withhold and repair instead of publishing.

**Tests.**
1. Contract build for `f04216cc` contains clause 2 with **"she is hungrier than he asks for"** and no positional
   demand.
2. Contract build for a `husband.observer` cast contains **"he wants to watch her be wanted"**.
3. No generated contract contains both "before the bags" and a clause requiring the bags.
4. Real night: prologue passes on the first attempt with `relationship` + `desire-spoken` facts recorded.
---

### B12 · The repair retry drifts and shrinks

**P0 · repair loop · observed in session `f04216cc` beat 3 (2026-11-26)**

`fling.approach` ran three attempts and all three missed the same must-include. What each attempt wrote:

| attempt | what it staged | length |
|---|---|---|
| 1 | *"The game room, the door, the two of them in the better light."* — she takes him somewhere private, but never says the words that commit her | full scene |
| 2 | (degenerate) | **50 words** — below the 168-word floor |
| 3 | Becky goes to the **kitchen** and talks to **Priya** — the other man is not in the beat | full scene |

So the retries lose the beat's premise (the man, the first move, the privacy) and one of them returns 6% of the
prose. The loop is not converging; it is wandering.

**Root cause.** `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/RepairLoop.cs` re-issues the same
generation with the violation appended. Nothing pins the scene it is repairing: the writer re-plans from the
contract text alone, so the place, the participants and the premise are free to change. And nothing rejects a
repair that is shorter than the attempt it replaces.

**Fix.**
1. **Anchor the retry.** Every repair prompt carries, verbatim and immutable: the storylet's must-include, the
   scene location, the bound agents with their roles, and the previous attempt's prose labelled
   *"this draft failed because <violation>; do not re-plan the scene, keep its place and people and fix only
   what is named"*.
2. **Monotonic length.** A repair may never return fewer words than the attempt it replaces (or the band floor,
   whichever is higher). Reject and retry otherwise.
3. **Change strategy on the second failure.** Attempt 2 focuses on the single missing action (here: the words
   that commit her), not on a fresh scene. Attempt 3, if needed, is a different approach — never a third
   identical pass.
4. **On final failure: no prose.** Do not store `RendersJson` for a `Failed` step; the transcript must not contain
   a beat that never happened.

**Tests.** Scripted model returns a shorter repair → rejected; a repair that changes location or participants →
rejected as drift; a `Failed` step has empty `RendersJson`; and a real `fling.approach` passes within two
attempts.
---

### B13 · A boundary clause is not enforced — a same-sex breach was committed

**P0 · verification / boundaries · observed in session `f04216cc` beat 3 redo (2026-11-26)**

The beat's contract carries:

```
boundaryRuleIds: ["boundary.deal-breaker.gay", "boundary.no-same-sex"]
boundaryClauses: ["any contact or kiss between two men; a man's mouth on another man's mouth or body"]
```

The committed prose stages Becky and **Dana** (a background woman) in a charged, intimate exchange — *"Ask me
properly, and I'll answer properly"*, *"Dana's hand came up and rested light on Becky's forearm… and stayed"*,
*"I'll save the answer for you"*. The extraction even wrote `forbidden-touch{a: guest-3, b: Becky}` (guest-3 is
Dana). The verifier raised **only** a Disclosure contradiction; the boundary was not checked. The step committed.

**Root cause.** Two gaps, both visible here:
1. The boundary clause text is written for **two men** (*"between two men"*, *"a man's mouth on another man's"*),
   so a woman–woman exchange has no matcher. `boundary.no-same-sex` carries no clause text at all.
2. The commit path does not treat a `forbidden-touch` fact that breaches a declared boundary rule as a hard
   failure — the fact is written and the beat publishes.

**Fix.**
1. Every `boundary.*` rule gets an explicit, gender-aware matcher: the cast's genders from genesis, any
   same-sex intimate contact (touch with romantic/sexual intent, kiss, more) for `no-same-sex`; the male-male
   clause stays as a special case with its own text.
2. A `forbidden-touch` (or any boundary fact) whose agents fall under a declared `boundaryRuleId` is a **hard
   failure**: withhold the beat, do not write facts, do not publish the prose.
3. Assert it in the verifier's boundary pass, not in the extraction, so it fails before the commit.

**Tests.** Scripted beat: Becky + a female background guest, charged touch, `no-same-sex` in force → step
withheld; the same prose with the boundary absent → committed. A real night: zero boundary facts for pairs
covered by a declared rule.
---

## 3. Corrections to the audit itself (read before re-scoping)

**C1 · D-003 is not a defect.** `StepPlan.ArrivedAgentIds` means *"agents this beat brings into the scene"*, not
"who is present" (see the record comment in `StoryletSelector.cs:317-319`). An empty list on a beat where nobody
moved is correct. My audit misread it. **Re-scope D-003** to: "add `PresentAgentIds` to the plan if the journal
needs per-beat presence" — a nice-to-have, not a bug.

**C2 · D-028** stays P2 (evidence attribution), as already re-scoped.

---

## 4. What this session shows is working

| item | evidence |
|---|---|
| **D-029** relocation | beats 7–9 plans match the prose location |
| **D-030** display family | 11 of 12 acts carry reveal + deniability + who-for; beat 4 honours all three |
| **D-048** alternation | nine beats, longest same-family run **2** (display, movement, get-air, om, more-time) |
| **D-035/D-036** silent beats | 0 silent beats in 9 |
| **D-018 / D-024** trust seeded | marriage trust is **42.8** and resentment **19.8** where the audit cast had **0** — the seeding fix is real |
| **D-049** rotation | beat 6 binds the husband; beat 8 sets up a Ken beat — but the hand-off is dropped at beat 9 (see B1) |

### Not assessed in this session — do not claim these either way

Nine beats ran 19:00 → 20:14, so the night never reached the parts where the rest of the P0 set lives:

| item | why untested |
|---|---|
| **D-045** scene closes at the peak; rung regress | no scene boundary in 9 beats |
| **D-034** close extracted (implementer: `partial`) | same |
| **D-047** finishes recorded | no `betrayal-act`, no finish yet |
| **D-052** the night ends at breakfast | never reached breakfast |
| **D-053** `late-night` / `breakfast` slots | never reached 02:00 |
| **D-046** gradient monotonic | no `betrayal-act` at all |
| **D-019** dyad symmetry | trust is now seeded and symmetric in this cast (42.8 both ways) — but one cast is not a proof |
| **D-039** empty extraction guard | no empty extraction this session |

Two smaller observations, logged but not itemised: `arrived` is written **twice per person** at beat 2 (4 facts
for 2 people), and the theme that ignited at beat 2 was `stag-vixen` (dominant) with a **voyeur husband** — one
sample cannot tell calibration from noise (D-005 territory).

---

## 5. Acceptance for this brief

A night created on the app path in which:

1. no committed beat has `pass=false` (night report `beats failing: 0`);
2. no fact names an agent who did not act (B1);
3. the party arrival is staged once, in the prologue (B2);
4. state locations equal prose locations at every beat boundary (B3);
5. a display whose target does not look records `missed`, not `watched` (B4);
6. a prologue prompt contains no `encounter` wording and its band is 1,500–2,500 (A2, A3);
7. the belief header never claims solitude with 2+ present, and never omits a present principal (A1, A5);
8. an `om.*` beat contains a quotable move (B5);
9. the prologue states the couple's sexual situation, and two different casts state different ones (B7);
10. no `courted`/`noticed` claim is discarded on prose that plainly shows it (B8);
11. `advance-refused` appears only where the page shows a refusal (B9);
12. a beat that declares an intention is followed by a beat that discharges or abandons it (B10).

Report with: session id, night-report output, and one quote per line above.

---

## 6. Order of work

| # | item | why first |
|---|---|---|
| 1 | **A4** never publish a failed beat | without it every other fix can be bypassed |
| 2 | **B1** role resolution | corrupts all state; everything downstream reads it |
| 3 | **B3** locations, then **B2** arrival clause | the visible continuity break |
| 4 | **B4** offer vs seen, **B9** fact accuracy | stops the state from lying about what happened |
| 4b | **B10** stated intentions drive the next beat | the visible hand-off break; cheap once B1 is fixed |
| 5 | **A1 / A2 / A5** frame correctness | cheap, isolated, immediately visible in prompts |
| 6 | **B7 + B11 + B11a** prologue: state-derived slant, the six-clause contract, facts not positions | needs the state reads from #4; it is what makes the night *this* couple's |
| 7 | **A3** prologue band | needs A4 to matter |
| 8 | **B8** adjudicator bar | independent; cheap |
| 9 | **B5 / B6** content | independent; can run in parallel with 5–8 by a content owner |

**Do not** start B5/B6 before A4 — content fixes cannot be observed while failed beats publish.

---

## 7. Hand-off rules (short)

- Read `REMEDIATION-HANDOFF.md` for the ground rules and commands; this brief only adds the session-specific
  findings.
- You (the lead) edit the Drama core and the pack; agents may do read-only recon, new tests, or disjoint
  mechanical edits — max 3, ≤5 files, ≤20 min, never commit/publish/seed/run the app.
- Every claim needs a quote: prose, fact, or night-report line. "Tests pass" is not a result.
- Update `DRAMA-BACKLOG.md` statuses as you go, and append a section to `VERIFICATION-LOG.md` for the
  verification night.
