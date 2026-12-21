# SESSION 4b579265 — hand-off

**Brief:** `SESSION-4b579265-FIX-BRIEF.md` (A1–A5, B1–B10, C1–C2), worked in its §6 order.
**Backlog:** `DRAMA-BACKLOG.md` — every item has its entry, its proofs and its measurements there.
**Acceptance report:** `ACCEPTANCE-9f025383.md` — the twelve §5 lines against a full night, one quote each.

Nothing was committed or pushed. No fallbacks were added: every new path either succeeds, journals a named deviation, or fails.

---

## 1. State of the brief

| item | state | where it lives |
|---|---|---|
| **A1** · no solitude claim with 2+ present | **done, real-night** | `0` solitude phrases in 11,048 prompts of night `9f025383` |
| **A2** · no encounter wording on non-encounter beats | **done** | prologue carries `0` "encounter" |
| **A3** · prologue band 1,500–2,500 | **implemented, at the writer's limit** | band is the operator's ruling; writer produced 798–1,626 words across runs; **decision needed** |
| **A4** · a failed beat is not published | **implemented; acceptance line open** | shape violations withhold; semantic misses publish with a named deviation; **decision needed** |
| **A5** · company line names every present principal | **done, real-night** | 25 `Also here:` clauses in the night |
| **B1** · role substitution | **done** | `CheckRoleSubstitution`; caught a real substitution on the night |
| **B2** · the party arrival is not replayed | **done, real-night** | 6 first-arrival clauses vs 31 room-to-room; state-driven |
| **B3** · state locations follow the prose | **done as named detection** | `LocationAgreement` journals `DRAMA-STG-023`; fired 0 times (cast never scattered) |
| **B4** · offer vs seen | **done** | `missed` fact type + a landed clause on every display act; `missed(...)` committed on the night |
| **B5** · `om.*` family has moves | **done** | `om.flirt`, `om.leading-question`, `om.proposition`; `om.claim` redefined; 5 new fact types; the register resolved at plan time |
| **B6** · `display.kneel` concrete reveal | **done** | names the reveal and the innocent reading |
| **B7** · the prologue states the couple's situation | **done, real-night** | state-derived clause in the first two sentences; two casts differ (proved) |
| **B8** · the adjudicator bar | **done** | qualitative claims kept at 33% confidence; load-bearing still refused |
| **B9** · `advance-refused` only on a shown refusal | **done** | `AdvanceCorroboration`; `DRAMA-EXT-021` never fired on the night = every refusal had an advance |
| **B10** · stated intentions drive the next beat | **done** | `intention` fact type (9 committed on the night), selection preference, abandon clause |
| **C1** · D-003 re-scoped | **done** | not a defect; `PresentAgentIds` is a P3 nice-to-have |
| **C2** · D-028 stays P2 | **done** | recorded |

---

## 2. The three decisions this session could not make for you

### A3 — the prologue band

The operator's ruling is 1,500–2,500 (tolerated floor 1,050 after the 30% tolerance). The writer produces **798–1,626 words**,
median ≈900, for a single-call prologue. Night `9f025383` wrote **1,044** — nine words short.

- **Segment the prologue** (two or three render calls, concatenated). Correct per the ruling; the only way this writer reaches
  1,500 reliably. Largest piece of work.
- **Lower the band** to ~800–1,600. Cheap, honest, contradicts the ruling.
- **Leave it**: the prologue is repaired, often withheld, and a withheld prologue stops the night at beat one.

### A4 — the acceptance line

`beats failing: 13` on night `9f025383`. Ten were the model over-judging an authored clause; the engine now confirms its OWN
clauses (`EngineClauseCorroboration`) and treats format as repairable, but authored-clause verdicts still stand.

- **Withhold on a missed must-include** → `beats failing: 0`; nights end early.
- **Re-scope the line** to "no unresolved SHAPE violation is published; every unresolved semantic clause is journaled with its
  quote". The night passes as it stands.
- **Make the verifier smarter** per authored clause. Largest, the only one that raises quality.

### The Commitment class (found this session)

Night `d5a7cb6c` died at beat 30: `ladder.1d`'s `lands` branch demands *"Buttons, straps and hooks giving way under his
fingers"*, and the writer would not unfasten anything in three attempts. A Commitment-class miss **always** rejects — that is the
pack author's policy, and no published beat on `9f025383` ever carried one. Options: soften the clause, give undressing its own
beat, or downgrade the class to accept-with-deviation.

---

## 2b. Added after the brief closed — B11 / B12 / B13 (operator-reported, session `f04216cc`)

| item | state | detail |
|---|---|---|
| **B13 detection** | **done** | `BoundaryProseMatcher` asked *"are both men?"* for a `sex: same` rule, so a woman-woman contact matched nothing; `BoundaryFactGate` collected MEN only. Both now ask the rule's real question. 83 / 0 boundary tests |
| **B13 target** | **done (unit level)** | the clause naming the other man was gated on **two** suitors, so a one-other night never named him and the writer was free to pick a background guest. Every beat about the other man now names him, says she is drawn to him, and says everyone else is background. 3 / 3 proofs |
| **B13 enforcement** | **in progress** | a breach is now a repair instruction the writer must clear, but the loop still returns `Passed` at zero repair budget, so an unfixed breach can publish. Needs the withhold guard plus one deliberate test change (`BoundaryExtractionTests` asserts the pre-B13 rule "a refused claim is not a failed step") |
| **B12 anchor** | **done** | the repair prompt carries the previous draft verbatim plus "do not re-plan: keep its place, its people and its premise" |
| **B12 shrink** | **done, deliberately at half** | a repair returning less than half the previous word count is discarded and the better draft restored. The brief wording ("never fewer words") refused a legitimate 41→24-word correction, so the floor is half and the deviation is recorded |
| **B12 no prose on failure** | **done** | `JournalFailureAsync` clears `RendersJson`, so a failed step cannot put a beat that never happened into the transcript |
| **B12 strategy change** | **open** | the correction text already varies per attempt; what is unproven is that attempt 3 is a *different kind* of instruction |
| **B11** | **open** | the prologue contract still contains mutually exclusive must-includes; the brief has a drop-in replacement at §B11a |

**Full suite after this work: `RolePlay.Drama` 2189 / 0.**
## 3. What the engine does now that it did not before

- It **confirms the clauses it wrote itself** (`EngineClauses`, `EngineClauseCorroboration`) instead of trusting the model on them.
- It **classifies hard must-nots** (`[hard]` in content, stripped before the writer sees it) so an absence can be enforced at all.
- It **corroborates plan-written facts** (`AdvanceCorroboration`) so a refusal nobody saw is not recorded.
- It **names its own disagreements** (`LocationAgreement`) rather than smoothing them.
- It **repairs format faults** instead of failing the night on one.
- It carries **nine new fact types** (`intention`, `missed`, `decided`, `planned`, `befriended`, `backed-off`, `overheard`, and
  the om family's vocabulary) and **four new om acts**.

## 4. Numbers

| | |
|---|---|
| `RolePlay.Drama` suite | **2189 / 0** |
| Content suite | **721 / 0** |
| Best night | `9f025383` — 49 beats, 0 silent, ended on a Closing |
| Pack | `drama-core@1.6.27`, hash `c5188f5…` |

## 5. What is not claimed

- The prose reading as one continuous story. That needs a human read; the acceptance script says so too.
- The app path end-to-end (a night created and played on the app, not the harness).
- A3's band and A4's line: implemented, not green, and both are yours to decide.
