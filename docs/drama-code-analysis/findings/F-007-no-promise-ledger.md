# F-007 - Open intentions/promises have no narrative ledger (dangling appointments, broken-unmarked promises)

Prose session: 9373e52d-d2b5-401d-b92d-3adc81f1d747 | Steps: 5, 6, 7, 9, 10 | Status: **routed (2026-12-02)** → DRAMA-BACKLOG **D-161**

## Prose evidence (quotes, step numbers)

**The 2 a.m. appointment dangles.** Step 6 notes, issue 4: "the story now has a kiss at ~8 pm *and* a standing
tryst at 2 am and no character has noticed the redundancy. One clause would fix it." Step 7 notes, issue 6: "The
2 a.m. appointment is never reconciled — second step running. The engine loaded that gun in s5 and has now walked
past it twice."

**The broken promise (operator-caught, L055).** Step 10 addendum: s9: **"I'll be right behind you and I'll be
watching your feet on the gravel."** s10: he is not behind her — he stands in the living room making small talk
while she is out at the fire. "The prose never marks the break — no interior acknowledgment of the promise, no
beat of self-derision, nothing… **broken-unmarked**, hitting Continuity (7→5) and Character (9→7)."

**Counter-example (done right):** Becky's s3 yes-vow ("I want to say yes once more than usual tonight") was
tracked and paid with interest (s4's reinterpretation, s5's bare want) — the engine CAN carry a promise when the
beats happen to. The prose analyzer's v2.0 protocol now runs an **Intention tracker** every step ("stated promises
are ledger rows; every step checks all open ones; broken-unmarked is always a finding") — the engine has no
equivalent that reaches the prose.

## Mechanism trace (code + spec citations, probes run)

Traced end to end (P7) against dev DB session `9373e52d`, probes recorded below. The chain breaks at **three**
independent links, not one.

**1. The prose (links 1–2).** s5: "Ask me at two in the morning when the punch has done its work." The s5 reader close
ends "the mantel clock ticked on toward whatever two in the morning would bring." s9: "I'll be right behind you and I'll
be watching your feet on the gravel."

**2. Extraction at s5 DID report the appointment** (`DramaLlmCalls`, `Purpose='extraction'`, attempt 1):
`planned {a: Dean, b: Becky, when: "two in the morning, after the game room empties", what: "meet alone in the kitchen
with the last of the bottle"}` and `decided {a: Dean, b: Becky, answer: deferred, until: "two in the morning",
mode: secret, place: kitchen}`.

**3. Adjudication REFUSED both** (`Purpose='extraction-adjudication'`, 11 verdicts at s5, three `false`):
*"The passage only shows Dean proposing a private meeting and Becky deferring with a line; no planned event between them
is shown occurring."* and *"The passage shows Becky deferring the decision to a later time, not deciding anything."*
Cause (code): `AdjudicationPromptTemplate.BuildUserPrompt` passes only `factTypeId`, `subjectAgentId`, `channel`,
`passage`, `render`; the system prompt asks "Does the passage show this event **happening**". A commitment is established
by the **utterance**, never by the future event; the type ids themselves are the only semantics the judge gets — and
`planned`'s catalog meaning is *"A future was promised"* while `decided`'s hint says *"deferred is a real answer (later,
not now)"*. Same adjudicator passed `intention` claims in the same session (s1, s3, s4: *"states her intention to go in
and be brave"*, *"states his intention to do a round of the garden shortly"*), so it is not refusing commitments as a
class — it is blind to the meaning of the type id.

**4. Extraction at s9 never proposed the promise.** The response lists six facts (`suspected`, `husband-attentive`,
`alibi-doubted`, `excuse-cover`, `moved`×2) — no `intention`, no `planned`. The `intention` hint targets a self-directed
plan ("I'll choose, but after I've pushed him") and never names a promise to another person about the next beat, which is
the s9 shape.

**5. Nothing committed.** `DramaFacts` for steps 5–10 contains no `planned`, `decided` or `intention` row. The session's
four `intention` rows are s1–s4.

**6. Even a committed promise is forgotten by design, and "discharged" by an unrelated bind.**
`StatedIntention.Target` skips any fact with `fact.StepIndex < stepIndex - 1` — the promise is live for **exactly one
beat** (documented in the type: `horizon` = `this-beat`/`next-beat`). `ApplyStatedIntention` (StoryletSelector) excludes
non-binding candidates *when some candidate binds the named person*; the abandon clause is added only when **nothing**
binds them (`DramaStepOrchestrator`, `!BindingsInclude(bindings, intentionTarget)`). So s10 — which binds Ken in the
living room for its own reasons — would be counted as **discharging** an s9 promise, with no obligation to keep it or
mark the break. That is the s10 defect expressed as a code property.

**7. Also write-only:** `horizon` is read by nothing (documented `this-beat`/`next-beat`, but s1–s4 wrote `tonight`,
`now`, `immediate` — the vocabulary is not enforced). `planned` and `decided` have **no reader at all** (0 CEL references
in the pack; `supersededBy`/`reason` are never written or read). The only commitment fact with a consumer is
`offer-answered`, read by four `stag.*` storylet preconditions — bespoke per-family wiring, not a mechanism.

**8. Presentation.** `DramaStepOrchestrator.BuildSceneMemory` carries only the previous step's scene + close; the close
prompt (`DramaPromptBuilder.CloseTemplate` / `BuildClose`) has STYLE / INTENSITY / STOP / RESOLVED OUTCOME / SCENE / PLACE /
PRESENT / MOMENT and no open-threads block, and forbids summarising earlier moments. A promise made 5 beats earlier is
invisible to the writer.

**Counter-example explained:** Becky's s3 vow worked because it became *character state* (desire/arousal), which the
ladder's CEL reads. The engine models **wanting**; it does not model **promising**.

## Root cause (one paragraph, exact link in the chain)

Three breaks, none of them "the writer forgot": **(a)** the adjudicator cannot judge a commitment because it is handed a
fact-type id with no meaning, so a correctly-extracted appointment is discarded as "not shown occurring"
(`AdjudicationPromptTemplate.BuildUserPrompt`); **(b)** the extractor is not asked for the promise shape that s9 is, so the
promise never enters the pipeline (`ExtractionPromptTemplate`, `FactType/intention.md` hint); and **(c)** the one
mechanism that does read a promise (`StatedIntention` + `ApplyStatedIntention`) is scoped to one beat and treats
"a candidate binds the person" as discharge, so a beat that binds the promiser for another reason silently satisfies the
debt. Underneath all three: no commitment fact has a reader except `offer-answered`, and no surface (contract, close,
scene memory) is told what is still owed.

## Classification (BUG / DESIGN GAP / CONTENT-CONFIG / BY DESIGN + citation)

**Split classification (P2 requires exactly one per issue; recorded as two issues + one policy decision):**

- **IMPLEMENTATION GAP** — the adjudicator is asked to judge a fact type without its semantics, and discards claims the
  catalog defines as established by the utterance. Against ARCHITECTURE-V2 §14 (a prose-originated fact is judged on
  whether the prose supports it) and B8's own rule that a supported claim is accepted, never discarded
  (`DramaExtractionClient`, B8 comment). → ISSUES **I-26a**.
- **IMPLEMENTATION GAP** — a live commitment is treated as discharged when a beat merely binds the named person, and the
  one-beat window cannot express a due time. Against §11.1 ("selection reads the initiator's own state" — a promise is
  that state). → ISSUES **I-26b**.
- **CONTENT/CONFIG** — the extraction hints do not name the promise shapes that the fact types exist for. → folded into
  **I-26a/b** implementation, tested by prompt assertions.
- **DESIGN DECISION (operator)** — what the engine *owes* the reader (keep / mark / lapse, and where it surfaces). The
  spec is silent; the decision is recorded in D-161 §6 (DQ-A..DQ-F). **Not** an architecture change: ARCHITECTURE-V2 §25's
  first branch is satisfied with existing mechanisms (FactType + own-state CEL predicate + this-moment contract clause +
  a clock-keyed world storylet), and A-40 explicitly permits "CEL predicates over a character's own state" and "clock time
  … only as world facts".

**Not BY DESIGN, and the earlier suspicion is corrected:** the finding file's original suspicion was "DESIGN GAP vs I-18".
I-18 forbids *arc position / step count / threshold gate* as a cause, and A-43 forbids *arc-direction language* in
contracts. A promise is a recorded fact (provenance journalled), read as the character's own state, due by the scenario
clock, and surfaced as a this-moment obligation with both branches. That is inside I-18/A-43 as written, so the missing
piece is implementation plus a policy ruling — not a spec amendment.

## Blast radius (components, callers, spec sections, migrations, tests)

| area | files / impact |
|---|---|
| Adapter prompt | `Infrastructure/RolePlay/Drama/Llm/AdjudicationPromptTemplate.cs`, `DramaExtractionClient.cs` |
| Extraction prompt | `Infrastructure/RolePlay/Drama/Llm/ExtractionPromptTemplate.cs`; `content/drama/FactType/{intention,planned}.md` (hint text) |
| Director (pure) | `Domain/.../Director/StatedIntention.cs`, `StoryletSelector.cs` (`ApplyStatedIntention`) |
| Orchestration | `Web/.../Orchestration/DramaStepOrchestrator.cs` (clause insertion; `BuildSceneMemory` unchanged) |
| Content (policy layer, post-ruling) | one clock-keyed `world.*` storylet per the `world.gather` pattern; `decided.supersededBy` becomes written |
| Catalog / DB | one new setting (I-02) for the horizon offset + lapse policy; **no schema migration**; no new FactType |
| Tests | `AdjudicationPromptTests` (new), `ExtractionPromptTemplateTests`, `SelectionAlternationTests`, `OpeningSituationTests`; `ObservabilityCatalogueTests` fact-type counts unchanged (no new fact type) |
| Specs cited | ARCHITECTURE-V2 §11.1, §11.4, §11.15, §12.1a, §13, §14, §25, A-38, A-40, A-43, I-03, I-04, I-18; DATA-MODEL §2.8, §3.2, §5.4, §6.3 |
| Sequencing | T0.2 shares `ExtractionPromptTemplate.cs` with **gate zero** (`ACT-STAGING-AND-NEXT-CONTENT-PASS.md` §3) → gate zero first. T0.3 touches selection → RP-engine gate, after D-132/D-146 |

## Proposed fix / route (plan + file list | analysis doc + backlog item | data change)

**Routed to DRAMA-BACKLOG D-161** (`planned`, P1) with the binding implementation plan
`specs/Planning/B-170-rp-engine-holistic-analysis/D161-PROMISE-LEDGER-PLAN.md`.

- **T0.1** adjudicator semantics (+ tests) — no gate, adapter only.
- **T0.2** extraction hints for the promise shapes — rides gate zero.
- **T0.3** stop the false discharge (live commitment, address-aware preference, clause with both branches) — RP-engine gate.
- **Policy layer** after DQ-A..DQ-F: commitment lifecycle `open → kept | broken-marked | superseded | lapsed`; three
  surfaces (owner state, this-moment contract clause, clock-keyed world situation); horizon = relative category +
  configured offset (CEL has no fact-arg accessor — DATA-MODEL §5.4).
- **Acceptance:** five night claims (N-1..N-5) in the plan §8; no claim closes on unit tests alone.

## Decision request (what the operator must approve or decide)

D-161 §6, DQ-A..DQ-F. The material one is **DQ-A**: *what does the engine owe the reader for a stated commitment* —
nothing (documented limitation), keep-or-mark, or a contractual beat obligation. Recommendation: keep-or-mark for the next
beat, contractual once the appointment comes due. If DQ-A = "nothing", the prose methodology must be told the Intention
tracker is scoring against behaviour the engine will not deliver.

## Outcome

**2026-12-02 — investigated, classified, routed.** No engine code changed (RP-engine change gate). Evidence: probes over
`DramaLlmCalls` (s5 extraction + 11 adjudication verdicts; s9 extraction), `DramaFacts` (steps 5–10 and all
`intention`/`planned`/`decided` rows), and the code sites cited above. Next action: operator ruling on DQ-A..DQ-F, then
execute the plan's steps 1–3 in one pass (after gate zero and after the D-132/D-146 working set settles). Forward-only —
this section is never deleted.
