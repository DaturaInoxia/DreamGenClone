# D-618 — reason evaluation fix proposal (A2-02)

**Status:** PROPOSAL (2026-12-30); **IMPLEMENTED Phase 1+2 (engine) + Phase 3a (`ReasonMood` motives prose)
2026-12-30 and Phase 3b (9-storylet `interest` mapping) by D-621 2026-12-31**, plus **2026-12-31 genesis role-bindings fix** (`GenesisDraftBuilder`/`CastAdmissionBuilder.BuildReasons`
now bind cast roles alongside `self`). Operator approved the recommendations ("go with your recommendations" / "go for
3a"): `ReasonEvaluation` runs at the end of `StateCommitter.Commit` (entry/exit hysteresis with role bindings, progress
rules on committed facts for active tracks, drift per elapsed hour), journaled via `ReasonTrackUpdate`;
`DramaStepCatalog.Reasons` / `ReasonDescriptions` / `HeadlessRunConfig.Reasons` feed it; `reason.permission` is
fact-based again; pack `drama-core@2.0.47` carries the D-621 remediation. **Phase 3c (`AdvanceResponse` reason term)
remains open** — cross-referenced in [HUSBAND-AGENCY-PLAN.md](HUSBAND-AGENCY-PLAN.md) (D-621, see §10 below).
The post-implementation audit (IG-05, IG-08) restored fail-fast missing-reason reads, validated reason literals
against pinned definitions, and moved the voyeur reason entry off oblivious misses (DECISIONS D-621g).

The engine never evaluated a `ReasonDefinition` after genesis: progress rules,
`exit`, and `driftPerHour` have no runtime consumer, and no content reads `reason(...)`. This made the wife's named
motives (revenge, connection, curiosity, neglect, and D-613's `reason.permission`) genesis-only labels. This doc
proposes how to fix it, decomposed so each piece can be taken independently.

**Authority:** code and the DATA-MODEL are the evidence. `[code]` cites below.

---

## 1. The goal (gameplay, in plain terms)

Make the wife's motives **move with the evening and influence her**. When the husband covertly clears the room and
encourages her, her "permission" pressure should rise; when he ignores her, her "neglect" should accumulate; and the
story should answer those numbers — she becomes more receptive, or the beats that fit her motive become more likely.
Today none of that happens.

## 2. Root cause — four missing pieces, one existing seam

What is missing (A2-02):

1. **Progress applier** — no code turns a committed fact into a reason's progress.
2. **Exit / drift** — the `exit` predicate and `driftPerHour` are never evaluated after genesis.
3. **Entry re-evaluation** — `entry` runs once at genesis with only `self` bound, so a fact-based entry can never
   activate later.
4. **Content reads** — no storylet reads `reason(...)`, so even a moving counter changes nothing.

What already exists and makes the fix small:

- `reason(<agent>, '<id>').progress` / `.active` is a first-class CEL path `[code: DATA-MODEL.md:725, StateCelView.cs:153-171]`.
- Reason **progress** is already writable and commit-safe: CEL effects write it (`CelEffects.cs:428-438`) and
  `StateCommitter` applies it as a `reason.<agent>|<id>.progress` delta (`StateCommitter.cs:1463-1473`). So moving
  progress is just a matter of **emitting those existing deltas** — no new state plumbing.
- Drift already runs every step through `DriftApplier.Apply` on the clock-advance leg, in the live orchestrator
  (`DramaStepOrchestrator.cs:750-766`, `.Retry.cs:1001-1016`, `DramaCreateRunner.cs:2432-2438`, `HeadlessSimulator.cs:338-354`)
  and is replayed through `StateCommitter.ApplyDelta` (`JournalReplay.cs:90`).

Only an **active flip** needs new plumbing (today only `.progress` is writable; `.active` is read-only).

## 3. The fix — four components

### C1 — Progress applier (engine, small, deterministic)

A pure `ReasonProgressApplier` that, given the just-committed facts and the reason definitions, returns the progress
updates:

```
for each reason track R (subject agent) and each committed fact F of type progress[i].factTypeId:
    if condition is null or evaluates true under bindings(self = subject, a/b = fact args, fact(...) visible):
        delta += eval(amount)
emit reason.<subject>|<id>.progress += delta
```

- **Hook:** immediately after a beat's facts are committed, alongside `DriftApplier` in the four sites named above —
  the same commit boundary, so replay stays exact.
- **Bindings / match rule (decision D4):** define whether a fact of a given type must name the subject. Recommend:
  a fact only touches a subject's track if the subject is among its `a`/`b`/`self` args, OR its `condition` decides —
  otherwise skip. (The shipped rows have `condition: null`, so the "must name the subject" guard is what keeps a
  `facilitated` fact from counting for the wrong agent in a multi-agent session.)
- **Tests:** `facilitated` → `reason.permission` +8; `opportunity-change` +6; non-matching fact → no change; a
  `condition` filter; a negative amount (`shared-pleasure` −8/−10); determinism across `ApplyDelta` replay.

### C2 — Exit + runtime entry (active flips) (engine, small)

- Evaluate `exit` each step (with full bindings) and flip `ReasonTrack.Active` off.
- **Decision D2:** also re-evaluate `entry` each step so a reason can *activate* later (hysteresis per
  `DATA-MODEL.md:489` "different predicates = hysteresis"). This is what lets D-613 restore its original fact-based
  `reason.permission` entry — `exists(fact('facilitated', {a: husband, b: wife})) and dyad(wife, other).opportunity >= 40` —
  which is the operator's original ruling and the faithful "rises when he clears the room".
- **New plumbing:** allow `reason.<agent>|<id>.active` as a committed state change (a small `StateDelta`/`StateCommitter`
  extension — progress already flows; `active` does not).
- **Tests:** exit flips off at threshold; entry flips on when the fact/dyad condition is met; replay parity.

### C3 — Reason drift (engine, small)

- `driftPerHour` is `Cel<decimal>`; apply `progress += driftPerHour × elapsedHours` on the same clock-advance leg
  `DriftApplier` uses (or fold it into C1's pass). `reason.permission` has drift `0`, so it's a no-op there; the shipped
  neglect/curiosity tracks would finally decay/accumulate.
- **Tests:** drift scales with elapsed hours; zero drift is a no-op.

### C4 — Content that reads reasons (content + design; the visible half)

This is what makes the counters matter. Options, in increasing cost:

- **(a) Advance-response term (recommended first slice).** Add reason terms to the wife's accept-score formula
  (`EngineSettings.advanceResponse.formula`) so rising permission/neglect/curiosity shifts whether she accepts the
  other man's overture. One authored formula + a small engine change to let that formula read `reason(...)`.
- **(b) Storylet interest/intention.** Let the relevant wife-side storylets read `reason(wife, 'id').progress` in
  their `interest`/`intention.strength` (a content sweep — no engine change, since the CEL path already exists).
- **(c) Reason-pressure pass.** A dedicated per-beat pass that converts reason progress into an arousal/willingness
  adjustment (a distinct mechanism; more design).

**Decision D3 (operator):** which reasons map to which behaviour, and how strongly. Recommend: start with (a) for
`permission` and `neglect`, then (b) for the beats whose theme matches the motive.

## 4. Tie-back to D-613 (`reason.permission`)

With C2 (runtime entry) the operator's original fact-based entry is restorable and `reason.permission` becomes
live: it activates when the husband actually facilitates, and C1 raises its progress from each `facilitated` /
`opportunity-change` commit. Without C2, keep the current genesis-time entry and let C1 move its progress. This doc
recommends C2 so the entry the operator first asked for is the one that ships.

## 5. Design decisions (operator ruling needed)

| # | Decision | Recommendation |
|---|---|---|
| D1 | Scope: C1 only vs full C1–C4 | Full, in phases (§6); C1 alone moves counters but stays invisible without C4 |
| D2 | Runtime `entry` re-evaluation (activate reasons mid-session) | Yes — enables the fact-based `reason.permission` and matches the hysteresis intent |
| D3 | How reasons drive the wife (formula vs storylet interest vs pressure pass) + strength | Advance-response term first, then storylet interest |
| D4 | Progress match rule + `condition`/`amount` bindings | Subject must be in the fact's args (or `condition` decides); bind `self`, `a`/`b`, and expose `fact(...)` |

## 6. Recommended phasing

1. **Phase 1 — C1 + C3** (progress + drift): restores the counters, deterministic and replay-safe, self-contained
   tests. No content change, no behaviour change yet.
2. **Phase 2 — C2** (active flips + runtime entry): restores fact-based activation; swap `reason.permission` back to
   its original entry.
3. **Phase 3 — C4** (content reads): the visible effect; operator-designed strength, then a night.

Acceptance for the whole fix: a session where the husband's covert facilitation raises permission and the wife's
receptivity visibly shifts, and neglect accumulates while he ignores her.

## 7. Risks / notes

- **Shared primitive.** Reasons are read by genesis (`GenesisDraftBuilder`, `CastAdmissionBuilder`), commit
  (`StateCommitter`), and replay (`JournalReplay`). Every change must flow through `StateDelta` so replay stays exact,
  and the shared-primitive rule applies: consumer list + one test per consumer family + the design doc updated in the
  same pass.
- **The four shipped reasons start moving for the first time** — a behaviour change to watch against existing nights.
- **Bindings must be defined before `condition`/`amount`** or content errors become `DRAMA-CEL-003` mid-session.
- **`crossingSupport` stays retired** (already removed from the model; no action).

---

## 8. Implementation status (2026-12-30, Phase 1+2 — engine)

The operator approved the recommendations (D1–D4). Implemented:

- **C1 progress** — `ReasonEvaluation` applies each matching `progress` row of the committed facts to active tracks
  (`facilitated` +8, `opportunity-change` +6 for `reason.permission`; the shipped four reasons' rows now run too).
  Match rule (D4): a row with a `condition` is filtered by it; a row with none pays only when the fact names the subject
  (agent id or role token `wife`/`husband`/`other`). Bindings: `self` + the cast roles, plus the fact's args for
  `condition`/`amount`.
- **C2 entry/exit** — evaluated every commit with the role bindings (hysteresis: entry activates an inactive track, exit
  deactivates an active one). Role identifiers are now allowed in reason CEL by `CatalogValidator.ValidateReasonCel`.
- **C3 drift** — `driftPerHour × elapsedHours` on active tracks.
- **Wiring** — runs at the end of `StateCommitter.Commit` when the pinned reasons are supplied; the update list rides
  `CommitResult.ReasonUpdates` -> `DramaJournalDelta.ReasonUpdates` -> `StateDelta.ReasonUpdates` ->
  `StateCommitter.ApplyDelta` (replay-safe). Sources: `DramaStepCatalog.Reasons` (loaded+pinned), commit input, and
  `HeadlessRunConfig.Reasons`.
- **`reason.permission`** — entry restored to `exists(fact('facilitated', {a: husband, b: 'wife'}))` (the literal `'wife'`
  is what the facilitate beats write); exit stays `agent(self).disposition.conscience >= 60`. Deviation from §4: the
  original `dyad(wife, other).opportunity >= 40` clause was dropped to avoid a hard dependency on an `other` binding in a
  session with no other man; `opportunity-change` still pays the track. Pack `drama-core@2.0.43` seeded.
- **Tests** — `ReasonEvaluationTests` 10/10 plus `StateCommitterTests`, `PackValidityTests`, `EntryActReachabilityTests`,
  `PayloadSchemaValidatorTests`, replay/orchestrator/headless/genesis classes green; build 0 errors.

**Still open — Phase 3 (C4, the visible half):** content that reads `reason(...)`. Recommended first slice was the
advance-response reason term (D3), then storylet `interest`/`intention` reads. Nothing in `content/drama` reads a reason
yet, so the counters now move but the wife's behaviour does not answer them until Phase 3 lands. Live acceptance owed.

---

## 9. Phase 3 — making the motives matter (3a prose / 3b targeted selection / 3c systemic)

**Status: 3a IMPLEMENTED 2026-12-30 (operator: "go for 3a"); 3b and 3c open.** Sequence: 3a first (prose), then 3b after
a night's read of the prose and the operator's mapping ruling, then 3c only if 3a+3b show the motives need teeth.

### 3a — her private "why" in her own prose (recommended first; NO selection change)

**Goal:** the writer knows *why* she is doing this — her active motives, in words — so the prose carries the reason, not
just the mood. No selection formula, interest, precondition, advance-response or verifier change.

**What it does, step by step:**
1. **`ReasonMood`** (new, next to `AffectMood` in `Domain/RolePlay/Drama/Director`): builds each bound agent's motive
   text from `state.Reasons` + the pinned reason definitions. Per agent: only its OWN **active** tracks, with their
   authored catalog `Description` and a strength phrase from the existing 34/67 bands ("a quiet pull" / "a real pull" /
   "a driving need"). One NAMED line per bound agent, the same shape as `AffectMood.Notes` (bound agents only; the beat
   never describes an off-page agent).
2. **Catalog descriptions**: add `ReasonDescriptions` (reason id -> the entry's `Description`) to `DramaStepCatalog` next
   to the `Reasons` payloads already added by D-618, loaded from the same pinned entries.
3. **Position prompt** (`DramaPromptBuilder`, the `SELF` section): `RenderPromptRequest` gains the motive note for the
   view's agent; SELF renders it under a `MOTIVES` heading. Only the view's own agent — SELF is her own.
4. **Scene prompt** (`DramaScenePromptBuilder`): the scene request gains the per-agent motive notes; rendered beside
   `STATE RIGHT NOW` (or its own `WHY ...` heading), one line per agent that has active motives.
5. **Orchestrator**: compute the motive notes next to `AffectMoodNotes` (same bound-agent selection) and pass them to
   both prompt builders (the position request at the `RenderPromptRequest` construction, and the scene request).
6. **Wording**: hers alone — "her private reason, never said aloud; it colours what she thinks and does". No digits, no
   label to repeat, not in the CONTRACT, and the prose is never required to name it (so the verifier is untouched:
   `reason.permission` is private state, not a fact).
7. **Privacy / tests**: never in another agent's SELF, never a `Public` fact, only bound agents. Tests: present for an
   active motive with progress; absent when inactive or zero progress; absent from another agent's prompt; and the
   existing prompt suites stay green.

**What 3a deliberately does NOT do:** change selection, `interest`, `intention`, preconditions, the advance-response
formula, or the verifier policy. It is a prompt/view change only.

### 3b — targeted selection (content only; needs the operator's mapping ruling)

- Add a `reason(wife, '<id>').progress` term to the `interest` and/or `intention.strength` of a chosen set of wife-side
  storylets — display beats, her approach/flirt beats, and the act families that match. Example shape:
  `interest: "clamp(<existing formula> + reason(wife, 'reason.permission').progress * 0.2, 0, <cap>)"`.
- **No engine change**: `reason(x, 'id').progress` is a readable CEL path and the storylet context already binds the
  role names. Content + pack bump + tests.
- **Operator decision owed:** the mapping table (which motive raises which beat family) and the strength. Start small
  (6-12 storylets) and measure on a night.
- **Do not** put reasons in `preconditions`/gates as vetoes; the state/gate layer stays the only gate.

### 3c — systemic: the advance-response reason term (engine + content; last)

- Add reason weights to `EngineSettings.advanceResponse.formula` (e.g. permission/neglect lifting her accept score) —
  new required knobs, so the same converter/validator/descriptor/fixture sweep D-613 did. This moves whether she says
  yes to an overture, not which storylet is drawn.
- Only if 3a+3b show the motives need teeth; acceptance on a new night.

### Order and acceptance

1. **3a** — the prose block; read a night. Acceptance: the prose explains her why (e.g. after he clears the room, her
   permission motive appears in her SELF and colours her choices) without the verifier or any selection change.
2. **3b** — operator rules the mapping; content pass; a night shows the matching beats winning more when the motive is
   high.
3. **3c** — only on request; engine knob pass; a night shows the accept shift.

---

## 10. Integration with Husband Agency (2026-12-31 code-verified review)

All remaining D-618 work and two code-verified bugs found during the 2026-12-31 review are folded into
[HUSBAND-AGENCY-PLAN.md](HUSBAND-AGENCY-PLAN.md) (proposed D-621, §6.8, §9 Ruling R7, §13 G11–G14, and §15 Slice 3 /
Slice 3b) so both plans stay on one decision path:

1. **Verified knowledge leak & missing retraction in `reason.permission.md` (`[code]`, G11):**
   `content/drama/ReasonDefinition/reason.permission.md` currently activates on any `facilitated` fact
   (`exists(fact('facilitated', {a: husband, b: 'wife'}))`) with an unconditional `facilitated` progress row (`+8`).
   Because purely covert beats (`facilitate.arrange-to-watch` `mode: 'watched'`, `facilitate.encourage-him` told only
   to the other man) also write `facilitated`, live Phase 3a `ReasonMood` prints *"She feels permitted: he cleared the
   room and wants this without saying it"* into the wife's `SELF` and scene `MOTIVES` blocks even when she has zero
   knowledge of his secret facilitation (violating `DRAMA-ENGINE-INTENT.md` and I-07). Its `exit`
   (`disposition.conscience >= 60`) also does not deactivate on husband `confronts`/`refuses`.
   - **Fix (folded into Husband Agency Slice 3):** narrow `reason.permission` `entry` and `facilitated` `progress` to
     wife-perceivable/explicit facilitation modes (`arranged`, `no-watch`, `asked`, plus `encouragement-known` / D-572
     spoken `knownToWife: 'true'` if ruled), excluding covert `mode: 'watched'` and `what: 'encourage-him'`; add
     `husband-stance` `confronts`/`refuses` to `exit`.
2. **Verified validator gap in `CatalogValidator.ValidateReasonCel` (`[code]`, G12):**
   `ReasonEvaluation.BindingWithFact` (`ReasonEvaluation.cs:204-213`) binds all triggering `fact.Args` keys (`a`, `b`,
   `mode`, `what`, `how`, `perception`, etc.) at runtime, but `CatalogValidator.ValidateReasonCel`
   (`CatalogValidator.cs:306-318`) validates `progress[i].condition` and `progress[i].amount` with only `self` + cast
   roles — causing any fact-arg condition (such as `mode == 'arranged'`) to fail `PackValidityTests`.
   - **Fix (folded into Husband Agency Slice 3):** extend `ValidateReasonCel` to add the target `FactType`'s declared
     arg names to each `progress[i]` `CelContext` with targeted validator tests.
3. **Role-generic engine supports husband motive tracks (`[code]`, G13):**
   `GenesisDraftBuilder.BuildReasons`, `CatalogValidator.ValidateReasonCel`, `ReasonEvaluation.Apply` (running at
   `StateCommitter.cs:1334`, after `DiscoveryObservation.Apply` at `:813`), `ReasonMood`, and both prompt builders
   already support `subjectRole: "husband"` with zero engine changes. Optional `subjectRole: "husband"`
   `ReasonDefinition` entries (`reason.husband.voyeur`, `reason.husband.compersion`, optionally `jealousy`) are queued
   under Husband Agency Ruling R7 / Slice 3 so husband motives accrue dynamically and populate his `MOTIVES` prose
   without inventing a second motive system.
4. **Phase 3b & 3c sequencing (`[code]`, G14):**
   Zero storylets currently read `reason(...)` (`content/drama/Storylet/` grep = 0) and `AdvanceResponse.cs` has zero
   reason reads. **Phase 3b** (content-only `interest`/`intention.strength` reads on 6–12 operator-mapped storylets,
   never preconditions) is folded into Husband Agency **Slice 3b** (under Ruling R7, including whether
   `interrupted{how: 'unaware'}` feeds `reason.neglect`). **Phase 3c** (`AdvanceResponse` formula knobs) remains
   explicitly deferred until post-3b live acceptance shows the motives need systemic acceptance-formula teeth.

---

## D-621 note (2026-12-31)

Phase 3a `reason.permission` now excludes covert `mode:'watched'` and `what:'encourage-him'`, includes
wife-perceivable/no-watch/asked/encouragement-known/spoken-permit facts, and exits on `confronts`/`refuses`.
`CatalogValidator.ValidateReasonCel` binds the triggering FactType's declared arg names for progress conditions (G12).
`reason.husband.voyeur` and `reason.husband.compersion` tracks are authored. Phase 3b's 9-storylet interest mapping is
implemented (DECISIONS D-621c); Phase 3c stays deferred. The D-621 IG remediation corrected the 3b neglect sign
(`reason.neglect` is positive), restored fail-fast missing-track reads, validates storylet reason literals against
pinned definitions, and gates `reason.husband.voyeur.entry` on a real witness/watch event (DECISIONS D-621g). See
backlog D-621.
