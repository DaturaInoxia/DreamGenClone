# D-160 — Open commitments: promises, appointments, anticipation, and the debt the engine forgets

**Status:** **designed and ruled — implementation in progress.** Operator ruling recorded in §5. Anticipation ruled
**drift-only** (2026-12-02). **T0.1 + T0.2 landed**; T0.3 and B1–B7 remain.
**Source finding:** `docs/drama-code-analysis/findings/F-007-no-promise-ledger.md` (prose session `9373e52d-d2b5-401d-b92d-3adc81f1d747`).
**Pack at time of analysis:** `drama-core@1.9.21` (847 entries). Code as of 2026-12-02.

**Implementation log**

| step | state | evidence |
|---|---|---|
| T0.1 adjudicator semantics | **landed 2026-12-02** | `AdjudicationPromptTemplate` carries `outcomeClass` + the type's `definition`; system prompt names commitments (`AdjudicationPromptTests` 2/2; `DramaExtractionClientTests` wiring proof) |
| T0.2 extraction hints | **landed 2026-12-02** | `intention`/`planned` hints name the promise and deferred-acceptance shapes + the extraction system rule; pack **`drama-core@1.9.23`** (847, hash `55ee829a…`), seeded `inserted=0 upgraded=67 skippedOperatorEdited=1 unchanged=779`; dev DB serves v2 Active (`CommitmentExtractionTests` 2/2) |
| LLM adapter + prompt suite | **68/68** | `RolePlay.Drama.Llm` + `ForbiddenTouchExtractionTests` + `PresenceLocationVocabularyTests` + `CommitmentExtractionTests` |
| T0.3 false discharge | **landed 2026-12-02** | `StatedIntention.Live` exposes the promise (who / what / to whom); one rule `Addresses` = bind **every** named agent, used by selection AND the contract clause; the clause names the promise and offers both branches. `OpeningSituationTests` + `SelectionAlternationTests` 23/23; full Drama suite **88 failed / 2261 passed** vs the `e39ec408` baseline worktree **88 failed / 2259 passed** — no new failures, +2 tests |
| B1–B7 | **pending** | the commitment model layer; B1 needs the pack manifest + seed again |

---

## 1. What the reader saw (the defect, verbatim)

Two distinct failures, both from the same night.

**A. A stated appointment was loaded and never fired.**
- s5 (discovery point): *"Ask me at two in the morning when the punch has done its work."* The prose reads the deferment as
  an appointment — *"the story now has its clock: 2 a.m."* — and the s5 close even ends *"the mantel clock ticked on toward
  whatever two in the morning would bring."*
- s6: a kiss happens at ~8 pm. *"the story now has a kiss at ~8 pm and a standing tryst at 2 am and no character has
  noticed the redundancy."*
- s7: *"The 2 a.m. appointment is never reconciled — second step running. The engine loaded that gun in s5 and has now
  walked past it twice."*

**B. A promise to the next beat was broken and never marked.**
- s9: Ken — *"I'll be right behind you and I'll be watching your feet on the gravel."*
- s10: he is not behind her. He stands in the living room making small talk while she is out at the fire.
  *"The prose never marks the break — no interior acknowledgment of the promise, no beat of self-derision, nothing…
  broken-unmarked."*

**Counter-example that proves the engine is not universally incapable:** Becky's s3 vow (*"I want to say yes once more than
usual tonight"*) was tracked and paid across s4–s5. But it was tracked as **character state** (desire), not as a promise;
the ladder's CEL reads her arousal, so the story followed. The engine models wanting; it does not model promising.

---

## 2. The chain, traced end to end (P7 — with the break named at each link)

| # | Link | What actually happened | Evidence |
|---|---|---|---|
| 1 | Prose | Both commitments are stated on the page | session notes s5, s9 |
| 2 | Extraction (s5) | The extractor **did** report the appointment — as `planned {a: Dean, b: Becky, when: "two in the morning, after the game room empties", what: "meet alone in the kitchen"}` and `decided {a: Dean, b: Becky, answer: deferred, until: "two in the morning", mode: secret, place: kitchen}` | `DramaLlmCalls` s5, `Purpose='extraction'`, attempt 1 |
| 3 | Adjudication (s5) | **Both claims refused**: *"no planned event between them is shown occurring"*, *"the passage shows Becky deferring the decision to a later time, not deciding anything"* | `DramaLlmCalls` s5, `Purpose='extraction-adjudication'` (11 verdicts, 3 `false`) |
| 4 | Extraction (s9) | **The promise was never proposed.** Six facts reported (`suspected`, `husband-attentive`, `alibi-doubted`, `excuse-cover`, `moved` ×2) — none is a commitment | `DramaLlmCalls` s9, attempt 1 |
| 5 | Commit | `DramaFacts` for steps 5–10 contains **no** `planned`, `decided`, or `intention` row (the four `intention` rows in the session are s1–s4) | `DramaFacts` probe, session `9373e52d` |
| 6 | Selection | With no fact, `StatedIntention.Target` returns null → no preference, no abandon clause | `StatedIntention.Target`; `StoryletSelector.ApplyStatedIntention` |
| 7 | Contract | No clause asks the writer to keep or mark anything; the beat is written as if nothing was owed | s10 prose |
| 8 | Close / memory | The next prompt's only continuity is the previous step's scene + close; there is no open-threads block in either the scene prompt or the close prompt | `DramaStepOrchestrator.BuildSceneMemory`; `DramaPromptBuilder.CloseTemplate` |

**The break is at links 3, 4 and 6 — three independent causes, not one.**

### 2.1 Link 3 — the adjudicator is asked to judge a fact type it was never told about

`AdjudicationPromptTemplate.BuildUserPrompt` passes only `factTypeId`, `subjectAgentId`, `channel`, `passage`, `render`
(`AdjudicationPromptTemplate.cs`). The judge's system prompt asks: *"Does the passage show this event happening, so that
the prose itself established it?"*

A commitment can never satisfy that question. `planned` means **"A future was promised"** and `decided` means **"A demand
was put to her and she answered it"** (`content/drama/FactType/planned.md`, `decided.md`). The future event does not happen
in the passage — **the promise does**, in the utterance. And `decided`'s own hint says *"deferred is a real answer (later,
not now) and must name until when"* — the type explicitly counts the s5 answer, while the judge explicitly does not.

Same run, same adjudicator, different types: `intention` claims passed (*"Dean states his intention to do a round of the
garden shortly"*, s4; *"Becky explicitly assigns Ken the job…"*, s1). The judge is not hostile to commitments; it is
**blind to the semantics of the type id it is handed**.

### 2.2 Link 4 — the extractor does not look for a promise to the next beat

`s9` had a textbook case: a promise, aimed at the person standing next to him, with an explicit next action. It went
unreported. The `intention` extraction hint targets *"what they are about to do next… 'I'll choose, but after I've
pushed him'"* — it never says **a promise to another person's next beat** counts, and the s9 line is that shape.

### 2.3 Link 6 — a committed promise would be forgotten by design, and "discharged" by a beat that never addresses it

Even when an `intention` **does** commit, the mechanism is narrower than the behaviour it claims:

1. **One beat only.** `StatedIntention.Target` skips any fact with `fact.StepIndex < stepIndex - 1`. A promise is owed by
   the *next* beat and forgotten after it. That cannot express a 6-hour appointment.
2. **Binding is treated as discharging.** `ApplyStatedIntention` excludes non-binding candidates when *any* candidate binds
   the named person. The abandon clause is added only when **nothing** binds them
   (`DramaStepOrchestrator.cs`, `!BindingsInclude(bindings, intentionTarget)`).
   So s10 — Ken in the living room with the party — *binds* Ken for its own reasons and therefore **silently satisfies the
   promise**, with no obligation to keep it or mark it broken. This is the s10 defect as a code property, not bad luck.
3. **`horizon` is written and never read.** Nothing in code or CEL reads it. The DB rows show why the documented
   `this-beat` / `next-beat` vocabulary is not enforced: s1–s4 wrote `tonight`, `now`, `immediate`.

### 2.4 The general case: commitment facts are write-only

| fact type | committed by | read by | consequence |
|---|---|---|---|
| `offer-answered` | extraction | **4 `stag.*` storylet preconditions** | the only commitment with a reader — bespoke, per family |
| `planned` | extraction (refused in practice) | **nothing** | 0 CEL references in the pack; no code reader |
| `decided` | extraction (refused in practice) | **nothing** | same; its `supersededBy`/`reason` args are never written or read |
| `intention` | extraction | `StatedIntention` (one beat, code) | selection preference + abandon clause only |

So the engine has **no general mechanism**. It has one purpose-built family (`stag`), one one-beat code helper, and two
fact types that are recorded and then inert.

---

## 3. Why this is spec-legal with existing mechanisms (§25 test)

ARCHITECTURE-V2 §25: *"A new requirement must first be expressed with existing mechanisms: a registry dimension, a catalog
entry (storylet, fact type, reason, arc recognizer, boundary), or a CEL rule. If it cannot be, it needs an architecture
change request."*

| The concern | Existing mechanism | Cited permission |
|---|---|---|
| A promise was made, to whom, what, how important, on what horizon | a **FactType** (`planned` already declares `when`; `intention` already declares `horizon`) | DATA-MODEL §3.2 |
| "This character is carrying an unmet promise" | the fact is **the character's own state**; intentions/preconditions read `agent(self)` | §11.1; A-40 (*"CEL predicates over a character's own state … are allowed"*) |
| "The appointment is due / near" | **clock time as a world fact** — the `world.gather` pattern (`world.clock.minute >= 40`) | A-40 (*"clock time matters only as world facts"*) |
| Anticipation and excitement between now and then | **drift rules on existing dimensions** (`agent.affect.thrill`, `agent.affect.arousal`, `agent.need.sexual`), rendered by the existing per-agent `STATE RIGHT NOW` channel (D-137) | A-40 (pressure = bounded character state driven by drift rules); §12.3 |
| "In this beat, keep it, reach for it early, or mark the break/lapse" | a **contract must-include on the current moment**, offering the branches | A-43 (*"contracts describe only the moment"*) |
| The appointment itself happens | a **World-initiated storylet** with a clock precondition | §11.15 |
| Elapsed-time horizons as content | the shipped precedent: every ladder rung carries `since(fact('intimacy-step', …)) >= 10` clock minutes, judged **CONFORMANT-with-note** | review `AREA-3-DIRECTOR.md` F-3-17; A-40 |

**No invariant needs amending.** What was missing is three code defects (§4), two fact-type/content changes and one drift
rule (§6), and the policy — now ruled (§5).

**Why this is not a script (I-18):** no stage, phase or cursor; nothing becomes eligible from a step or turn count; the only
time input is the scenario clock read as a world fact; commitments are recorded facts with provenance; selection reads the
initiator's own state; contract clauses are about *this* beat and always offer the character a choice; arcs are untouched.

---

## 4. The three defects (fixable now, independent of the policy layer)

### T0.1 — the adjudicator must know what it is judging  *(adapter prompt + test)*

**File:** `DreamGenClone.Infrastructure/RolePlay/Drama/Llm/AdjudicationPromptTemplate.cs` (+ call site `DramaExtractionClient.cs`)

Extend the claim object with `outcomeClass` and the fact type's one-line `meaning`; add one rule to the system prompt:

> A fact type whose meaning is a **commitment** ("a future was promised", "she answered a demand", "a character said what
> they will do next") is established when the passage contains the **utterance that makes it**. The promised event does
> not have to happen in this passage. A deferred answer is an answer.

**Tests:** `AdjudicationPromptTests` — the claim carries the meaning; the prompt names commitments; the recorded **s5 pair**
(`planned` + `decided`) resolves `establishes: true`. Crossing/Disclosure/Perception keep today's strict test (the B8
poker-rule guard must not weaken).

### T0.2 — the extractor must look for promises  *(prompt hints; shares `ExtractionPromptTemplate.cs` with gate zero)*

- `intention` hint: add the promise shape — *"a promise to another person about what the speaker will do next ('I'll be
  right behind you', 'wait for me')"*.
- `planned` hint: add the deferred-answer shape — *"a concrete time offered and accepted, including a deferred acceptance
  ('ask me at two when the punch has done its work')"*.
- Hints also state that the appointment is a **thing to look forward to** (it is what the anticipation layer reads), and
  name the `horizon`/`importance` values (see §6 B1).

**Tests:** `ExtractionPromptTemplateTests` — both shapes appear; `horizon`/`importance` values are listed.

### T0.3 — binding a person is not keeping a promise  *(Director selection + orchestrator contract)*

1. `StatedIntention` exposes the **live commitment** (what is owed), not only the person.
2. `ApplyStatedIntention` prefers a candidate that binds the target **and can address the commitment**; a merely-binding
   candidate is the fallback.
3. The clause is added **whenever the commitment is live** and the selected beat does not address it — not only when
   nothing binds — and names both branches (keep it, or break it and say so).

**Tests:** `SelectionAlternationTests`, `OpeningSituationTests` — (a) one-beat preference preserved; (b) a beat that binds
the promiser for an unrelated reason does **not** suppress the clause; (c) the clause names the promise's content.
**Gate:** RP-engine approval; land after D-132/D-146.

---

## 5. THE RULING (operator, 2026-12-02) — binding

Recorded in the operator's words, then expressed as design.

> *"the appointment should be kept, there could be many appointmens not all can be kept, some appointments are more
> imporant than others and some are promises that will be kept, the timing of the appointmen should be honoured next beat,
> or several hours away (many beats) or even the next day, these appointments can be used to build up the story and the
> anticipation and excitment for the apponntment, in this case the appointment is to possibly have sex which they are
> excited about, they may not be able to wait for the appointment, missed apppointments should still somehow be mentioned,
> currntly they are made the story forgets about them in the next beat no anticipation to it or mention of it again which
> breaks the realism of the content"*

| # | Ruling | Design consequence |
|---|---|---|
| R1 | **Appointments are kept** — they are real obligations, not colour | open commitments are state, and they are settled explicitly (§6 B3) |
| R2 | **Many may be open; not all can be kept** | a concurrent set is held; settlement includes `broken`; a conflict is dramatic material, not an error |
| R3 | **Some are more important than others** | per-commitment `importance` (validated tag), used to rank and to bound surfacing |
| R4 | **Some promises will be kept** | `kept` and `kept-early` are first-class outcomes |
| R5 | **Timing is honoured: next beat, hours away (many beats), or the next day** | horizon **bands** with configured offsets; not a one-beat window |
| R6 | **Appointments build anticipation and excitement** (the sexual appointment they are excited about) | an **anticipation drift** on existing dimensions while open and approaching, rendered by the existing per-agent state channel |
| R7 | **They may not be able to wait** | **early fulfilment is legitimate**: `kept-early` settles the appointment and the beat must say what the standing time now is |
| R8 | **Missed appointments are still mentioned** | `lapsed` is acknowledged on the page at the next beat that binds the person (never silent) |
| R9 | **The defect is forgetting, with no anticipation** | the four surfaces in §6 B4/B5/B6 exist precisely to keep it alive |

**DQ resolutions:** DQ-A → keep, with anticipation and acknowledged lapse. DQ-B → horizon **bands** + configured offsets
(`intention` = the next-beat band; `planned` = `soon` / `later-tonight` / `tomorrow`). DQ-C → owner state + contract, plus
the closing at the timeline end. DQ-D → early fulfilment = `kept-early` + supersede clause. DQ-E → lapse must be
mentioned. DQ-F → first cut covers prose-reported appointments **and** the engine path where a claim beat's `deferred`
answer *is* an appointment (`decided{answer:deferred, until:…}`); no genesis-declared appointments in this cut.

---

## 6. The ruled model — what to build

### B1 — the vocabulary (fact types + validation)

Source of truth: Drama-native FactTypes are **seed-source pack entries** (`content/drama/FactType/*.md`, the B10
precedent), not converter output; legacy-derived FactTypes go through their converter. Confirm the writer of each file
touched (one grep) before editing; never hand-edit converter output.

- **`planned`** (existing, "A future was promised") gains:
  - `horizon` — Tag: `soon` \| `later-tonight` \| `tomorrow` (the long bands)
  - `importance` — Tag: `minor` \| `major` \| `critical`
- **`intention`** (existing, the next-beat promise) gains:
  - `importance` — Tag: `minor` \| `major` \| `critical`
  - its `horizon` is pinned to the enforced set (`this-beat` \| `next-beat`) — today s1–s4 wrote `tonight`/`now`/`immediate`
- **`commitment-settled`** (new) — args: `a` (who owed it), `b` (to whom), `what` (Text), `outcome`
  Tag: `kept` \| `kept-early` \| `broken` \| `superseded` \| `lapsed`, `why` (Text, optional).
  Provenance: `Engine` (except `kept-early`, which the prose shows and extraction reports).
- **B1b — tag validation.** `FactArgType.Tag` has no allowed-value mechanism today (which is why `horizon` holds free
  text). Add an optional `values` list to the arg spec and reject an out-of-set value at import with a named diagnostic
  (`DRAMA-SEED-001`). This is the guard that stops the next `horizon`-style drift.

**Deliverables:** the three FactType entries; a validator rule + test; pack manifest bump; `drama-seed`.

### B2 — `OpenCommitments` (pure Domain helper)

One reader, in the shape of `ActContinuity` / `SceneSelectionContext`:

```
OpenCommitments.For(state, agentId)   → commitments that agent owes, still open
OpenCommitments.Due(state, nowMinute) → past due (not yet settled)
OpenCommitments.Rank(commitments)     → importance desc, then time-to-due asc
```

- **Due is computed, never stored:** `due = fact.ClockMinute + offset(horizon)`; CEL cannot read a fact's argument
  (DATA-MODEL §5.4), so the helper reads the fact object and the offset from the settings. Deterministic; the clock minute
  is passed in.
- Open = no matching `commitment-settled` for the commitment.

### B3 — settlement (engine-authored, journaled)

At commit (stage 10), the engine settles every open commitment the beat resolved:

| situation | outcome written |
|---|---|
| the beat stages the promised thing, at or after its band | `kept` |
| the beat stages it **before** due (R7) | `kept-early` — plus a clause on the standing appointment |
| the prose shows it broken/refused, or the beat contradicts it | `broken` |
| a later beat makes it moot (the kiss vs the 2 a.m.) | `superseded` + `why` |
| due + configured grace passed and the beat did not address it | `lapsed` |

`kept`/`broken`/`superseded` on a beat that addressed it are derived from the same plan facts the effects already write —
no guessing from prose. `lapsed` is engine-decided at the next commit that binds the owner.

### B4 — the contract clause (this moment, bounded, both branches)

At most **N** commitments (configured, default 2) reach the contract, ranked by B2. The clause is one of:

- **due/overdue:** *"{name}'s {what} is owed now. In this beat {name} either keeps it, or breaks it and the break is on the
  page."*
- **early (R7):** *"{name} cannot wait for {when}. If the beat takes it early, the standing appointment must be named as
  superseded — what is the {when} now?"*
- **lapse (R8):** *"The {what} {name} promised has come and gone unremarked. In this beat {name} notices that it did."*

Never a list of all open threads. Never arc-direction language.

**Anticipation is not a clause** (operator ruling with the go-ahead, 2026-12-02: *drift only*). The build-up is state,
not instruction: the owner's thrill/arousal rises while the appointment is open (B5) and the existing per-agent state
channel renders it. The contract says nothing about anticipation.

### B5 — anticipation (R6) via existing dimensions

A **drift rule** (content) conditioned on an open, approaching commitment raises `agent.affect.thrill` and, for a sexual
appointment, `agent.affect.arousal` / `agent.need.sexual` toward the due time, clamped by the registry; the existing
per-agent `STATE RIGHT NOW` rendering (D-137, landed) makes it legible in every prompt. **No new dimension, no new
channel.** The drift stops when the commitment settles (kept/broken/superseded/lapsed), so a resolved thread cannot keep
charging the character.

### B6 — settings (DB catalog, I-02)

| setting | purpose | validation |
|---|---|---|
| `offset.soon` / `offset.later-tonight` / `offset.tomorrow` | minutes added to the commit clock per horizon band | positive integers; `later-tonight` must not cross the span end |
| `grace.minutes` | how long past due before `lapsed` | non-negative |
| `surface.max` (N) | commitments reaching one contract | 1..4 |
| `importance.order` | ranking order of the tag values | the three values exactly once |
| `anticipation.enabled` + per-band amounts | the drift amounts | bounded by the registry |

Missing/invalid → `DRAMA-CFG-002` naming the setting. No code literals.

### B7 — the closing

An appointment still open at the timeline end is **acknowledged by the closing storylet** (it already receives basins and
state). This is the one place the close may name an open thread, because the night is ending — not a summary, a last
beat. `timeframe.the-party` spans 19:00 → 11:00 (960 minutes, `days: 1`), so a `tomorrow` band is reachable inside a night.

---

## 7. Implementation order

| step | work | files | gate |
|---|---|---|---|
| 0 | content-pass **gate zero** (extractor code vocabulary) | `ExtractionPromptTemplate.cs` | sequenced; nothing here starts first |
| 1 | **T0.1** adjudicator semantics | `AdjudicationPromptTemplate.cs`, `DramaExtractionClient.cs`, `AdjudicationPromptTests` (new) | none |
| 2 | **T0.2** extraction hints (rides step 0's file) + T0.1 fixture | `ExtractionPromptTemplate.cs`, `FactType/{intention,planned}.md` hints, `ExtractionPromptTemplateTests` | rides step 0 |
| 3 | **T0.3** false discharge | `StatedIntention.cs`, `StoryletSelector.cs`, `DramaStepOrchestrator.cs`, 2 test files | RP-engine approval; after D-132/D-146 |
| 4 | **B1/B1b** fact types + tag validation | 3 FactType entries, `PayloadSchemaValidator.cs`, `FactArgSpec`, validator tests, manifest + `drama-seed` | content source review |
| 5 | **B2** `OpenCommitments` | new Domain helper + table-driven tests | none (pure) |
| 6 | **B3** settlement | `StateCommitter` (or the commit path) + tests over the five outcomes | RP-engine approval |
| 7 | **B4** contract clause | `ContractBuilder` / orchestrator; `SelectionAlternationTests`, `OpeningSituationTests` | RP-engine approval |
| 8 | **B5** anticipation drift + **B6** settings | one drift rule, settings seeder + validation, `AffectMood` unaffected | content + I-02 |
| 9 | **B7** closing acknowledgement | closing storylet content (`closing.*`) + test | content |
| 10 | **night proofs** (§8) | — | one night per claim |

Steps 1–2 can run the moment gate zero closes. Steps 4–9 are one approved work unit after step 3.

---

## 8. Acceptance — one night per claim

| # | claim | setup | observe | pass |
|---|---|---|---|---|
| N-1 | A stated appointment becomes a fact | a beat proposes a later meeting with a time and it is deferred/accepted | `planned` (or `decided{answer:deferred,until:…}`) in `DramaFacts`, provenance `Prose`, adjudication `true` | the fact commits |
| N-2 | A next-beat promise becomes a fact | a character says "I'll be right behind you" | `intention` at that step | commits on the **first** attempt |
| N-3 | A broken promise is marked | next beat binds the promiser for another reason | the beat's `mustInclude` + the prose | the clause is present and the prose keeps or marks the break |
| N-4 | **Anticipation** | a night with an appointment several beats out | the owner's prompt `STATE RIGHT NOW` across the intervening beats, and the prose | thrill/arousal rise while open; the appointment is *present* in the intervening beats without being a checklist |
| N-5 | **Early fulfilment** | a beat takes it early (the kiss) | `commitment-settled{kept-early}` + the supersede clause; the prose names what the standing time now is | the 2 a.m. is not silently forgotten |
| N-6 | **Lapse mentioned** | the clock passes due + grace untouched | `commitment-settled{lapsed}` + the lapse clause + the prose | the character notices it came and went |
| N-7 | **Priority** | two open commitments, one `critical` one `minor` | which one reaches the contract when N = 1 | the critical one, and the minor one is not lost (still open) |
| N-8 | **Next-day horizon** | an appointment whose band is `tomorrow` | due computed across the night; the beat at/after it | honoured or acknowledged within the span (19:00→11:00) |

Each night also runs with one preset flipped (`NEEDS-A-NIGHT-MATRIX.md` divergence column).

---

## 9. Blast radius

| area | impact |
|---|---|
| Domain (pure) | new `OpenCommitments`; `StatedIntention`; `StoryletSelector`; possibly `StateCommitter` — no I/O, no clock of its own |
| Web orchestration | clause insertion into `ContractBuilder` input |
| Infrastructure | two adapter prompt templates; no wire-schema change |
| Content source | 3 FactType entries, 1 drift rule, `closing.*` acknowledgement; manifest bump + `drama-seed` |
| Catalog/DB | validator rule for tag values; 5 settings; **no schema migration**, no new dimension |
| Tests | `AdjudicationPromptTests`, `ExtractionPromptTemplateTests`, `SelectionAlternationTests`, `OpeningSituationTests`, new `OpenCommitmentsTests` (table-driven), settlement tests, a settings-validation test |
| Invariants | I-01 no fallback (settings validated, fail fast); I-02 settings in a DB catalog; I-03 unchanged (goals/outcomes untouched); I-04 determinism (due computed from the passed clock); I-18 unaffected |
| Not touched | arcs, basins, intensity/finish, the ladder, extraction of physical state, legacy RP |

---

## 10. What this plan deliberately does not do

- No stage, phase, cursor or step counter (I-18); no arc reading (A-38).
- No new dimension and no new prompt channel — anticipation uses existing drift + the existing state render, and is
  **drift only** (no anticipation clause in the contract; operator ruling 2026-12-02).
- No unbounded checklist: at most N commitments reach one contract, ranked.
- No forcing a promise to be kept: every clause offers the break, and a break is marked, not prevented (I-14).
- No prose-time parsing: horizons are bands with configured offsets (explicit clock parsing is a later refinement).
- No cross-session continuity (EROIC-ARC Phase 4 was dropped): a `tomorrow` appointment is inside this night's span.
- Nothing starts before gate zero of the content pass.

**2026-12-17 D-438 correction.** The pre-due (early) clause is surfaced only when the promiser is the beat's initiator, not whenever the promiser merely renders. Session `241a8285` step 18 showed the reminder on a husband-initiated discovery beat pulling the previous appointment exchange back into the scene. Due/overdue clauses are unchanged.