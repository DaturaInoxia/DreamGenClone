# Promise to scheduled encounter — the bridge plan

**Status:** PROPOSED — plan/design only. No runtime code, content, pack, database or publish is authorised by this
document. Runtime phases are gated by the D-527 entry gate (`d527-handoffs/00-IMPLEMENTATION-ENTRY-GATE.md`) and by the
operator decisions in §7. **Tree:** `development` @ `52e9c1c2`. **Evidence:** session
`703f6f21-9d08-4d6f-b2f1-865dac74e026` (the door promise) and the current code. **No new D-number is assigned here.**
**Relates:** D-161 (promise ledger), D-295/D-296/D-298/D-301/D-309 (deferred appointment and time), D-446/D-447/D-513
(advance/response/plan), D-527 (multi-man refactor), D-063 (`secret-meeting` origin).

---

## 1. The three objects and the missing bridge

| Object | Record in the engine | Creator | Reader | What it does |
|---|---|---|---|---|
| **Promise** — what the characters said | `planned`: `a` promiser, `b` promised-to, `when` text, `what`, `horizon` (`soon`/`later-tonight`/`tomorrow`), `importance` (`minor`/`major`/`critical`) | Extraction / adjudication from prose (Prose provenance) | `OpenCommitments` → `DramaStepOrchestrator` contract clause | Reminder, due/overdue clause, `commitment-settled`, lapsed record. **No schedule, no phase, no clock.** |
| **Appointment** — the engine's timed meeting | `secret-meeting`: `a` wife, `b` other, `place?`, `atMinute?` | Engine `AdvanceResponse` on a `defer` verdict (`atMinute = clock + 60`); `SecretMeeting.Fold` on an extracted `decided {answer: deferred, mode: secret}`; content `wife.meet-me` (`place` only) | `StoryletSelector.DeferredAppointment` → `EncounterPhase.Deferred`; discovery risk | Holds the approach while the clock is before `atMinute`, then a declared skip to the minute. **It is not the encounter.** |
| **Encounter** — the scene that actually plays | `scene-open` / `encounter-frame` / acts / finish | A selected act/finish beat; `SceneBoundary` closes it | `SceneSelectionContext`, selector, director, `StateCommitter` | The sex scene with its budget, acts, finish, resolve, return, post-encounter. |

[code: OpenCommitments.cs#L44-L159; StoryletSelector.cs#L421-L467; AdvanceResponse.cs#L136]

**The missing link:** `planned` is not read by the selector, `secret-meeting` is not read by `OpenCommitments`, and no
stage turns a prose promise into an engine appointment. The two ledgers run in parallel and never meet. `[code: grep —
`PlannedFactType` is consumed only by `OpenCommitments`; `OpenCommitments` is consumed only by the orchestrator]`

**Why the session is evidence for the gap.** Session `703f6f21` committed five `planned` facts (steps 4–7; latest
`f7:11`: Dean → Becky, "come to his door, unlatched", "when the house goes quiet", `later-tonight`, `critical`, clock
106). There is **no** `secret-meeting`, **no** `atMinute`, **no** `commitment-settled`. Step 4's `om.proposition`
resolved `advance-answered … verdict: accept` (score 1.0923), so the engine's only appointment producer (a `defer`) did
not fire. Steps 5–7 contracts did carry the promise reminder ("The appointment is still coming: …"), which proves the
ledger works; the promise was remembered but nothing was scheduled. `[journal: DramaFacts steps 4–7; PlanJson
positions[].contract.mustInclude, steps 5–7]`

---

## 2. Design documents around this work (the map)

All paths are under `specs/Planning/B-170-rp-engine-holistic-analysis/` unless stated. Read in authority order
(`DRAMA-ENGINE-INTENT.md` → `DECISIONS.md` → instructions → `ARCHITECTURE-V2.md`/`DATA-MODEL.md` → current plans →
code references → indexes).

| Document | What it contributes / rules | Status for this plan |
|---|---|---|
| `DRAMA-ENGINE-INTENT.md` | North star: the encounter is the goal; the state opens acts; the manager's pick is the law; the display is not an act; the gates are routes. | Canonical. An appointment must serve an encounter, never force one. |
| `DECISIONS.md` **D-161** (2026-12-02) | Operator ruling R1–R9: appointments are kept; many may be open, not all kept; importance; timing next beat/hours/tomorrow; anticipation; they may not wait (early fulfilment); missed appointments mentioned; the defect is forgetting. | **Binding.** The promise ledger's acceptance basis. |
| `DECISIONS.md` **D-295 / Q5** (2026-12-09) | Operator outcomes: frustration moves her; the party pulls them apart; "a failed pursuit or proposition or maybe later appointment should end the scene not just continue on to the next minute." Q5(b): a later appointment closes the scene (`appointed`) and schedules the next, not the next beat. | **Binding outcomes; mechanisms were proposed.** Q5(b)'s `appointed` close has no code today. |
| `DECISIONS.md` **D-298 + addenda**, **D-301**, **D-309** | Deferred appointment: `atMinute` (default +60), `EncounterPhase.Deferred`, inverted selection filter, declared skip, forced harness proof; anticipation pass on the skipped passage; `time-jump` fact. | Landed (code/tests). The general time-shift item is still open — see backlog D-296. |
| `DECISIONS.md` **D-446/D-447/D-513** + `D446-ADVANCE-RESPONSE-PLAN.md` | Advance/response model; **Plan is optional logistics — "a scheduled meeting … It is not consent"**; a defer writes the appointment (`secret-meeting` with `atMinute`); at the plan time the act still checks current willingness; D-447 removed the universal plan gate; D-513 authored band floors. | Implemented (stages 2–5; D-467 fixed F1/F2 and added band/higher-act target responses); the remaining full act-content/agency and rendered-response/headless items are at the end of the plan. **The "plan" definition is the model to reuse.** |
| `DECISIONS.md` **D-527** + `DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md` + `d527-handoffs/00-IMPLEMENTATION-ENTRY-GATE.md`, `01-ENCOUNTER-IDENTITY-FRAME-AND-POLICY.md`, `04-ADVANCE-JOIN-AND-CONSENT.md`, `05-LIFECYCLE-FINISH-AND-POST-ENCOUNTER.md` | Current proposed multi-man refactor. Handoff 04: a `defer` writes `secret-meeting` at `clock + EngineSettings.advanceResponse.deferralMinutes` **for that target only**; handoff 01: `Origin == Planned` is derived from `secret-meeting`, route, `offer-answered`, or formal accept + route; handoff 05: shared lifecycle and post-encounter. | **PROPOSED, not implementation-ready; phases gated.** The bridge must integrate here, not fork a pair-only path. |
| `D161-PROMISE-LEDGER-PLAN.md` | The promise spec: §5 ruling R1–R9, §6 B1–B7, §8 acceptance N-1…N-8, §10 non-goals (no prose-time parsing, drift-only anticipation). | Design authority for the ledger. **Header/log is stale:** it still says "T0.3 and B1–B7 remain", while `DRAMA-BACKLOG.md#L1089` says T0.1–T0.3 + B1–B4 landed and **B5 (anticipation drift), B7 (closing) + nights remain**. |
| `DRIFT-AND-CIRCULATION-DESIGN-DISCUSSION.md` Q5 | The proposed/landed deferred-appointment shape; the two defects it exposed (a `secret-meeting` minted on a refused proposition; the skip cooling her before anticipation landed). | Background/evidence; D-298/D-301 landed the narrow slice. |
| `TIME-SYSTEM-DESIGN.md` | §9 rollout: Phase A record (built), **B cue**, C bands, D rescale, E horizon (B–E open); §10 acceptance; §11 rulings (mode bands, no random minute, player time skip). | The cue→minute work of §8 Phase 5; do not invent minutes before it. |
| `ARCHITECTURE-V2.md` | §11.15 World-initiated storylets schedule events (the party's games, hot tub, bedtime); §11.1/A-40/A-43 cited by D-161; §25 existing mechanisms first; §14 extraction/adjudication. | D-161 §3 named a World storylet with a clock precondition for "the appointment itself"; no such appointment storylet exists today. |
| `DATA-MODEL.md` | §3.2 fact types; §5.4 CEL cannot read a fact's argument. | Explains why due must be computed in code (not a CEL clock precondition on `planned.horizon`). |
| `ENCOUNTER-ENGINE-REFERENCE.md` | Canonical safe-change reference: §3.2 advance/response/defer (`secret-meeting` at clock+60), the commitment/rung clause interaction, phases, finish, resolve/return. | Must be updated in the same pass as any code change. |
| `ENCOUNTER-STATE-MACHINE-DESIGN.md` | Phase model and acceptance; older text says "the plan/midnight (`planned`) is unchanged: the accepted starts the encounter now; the plan remains a separate commitment." | Context; verify the stale statements before relying on them. |
| `ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md` | Planned private rendezvous, the private-room route producer (`world.commit.a-private-room`), the planned brief/private frame. | The place/route side of an appointment; not the timing side. |
| `D441-ENCOUNTER-NEEDS-ACCEPTANCE-AND-PLAN.md`, `D442-PRE-ENCOUNTER-REFACTOR.md`, `D443-ACT-AGENCY-AND-WILLINGNESS.md` | Pre-encounter/plan/route history; `wife.meet-me` is post-crossing; a plan/route is not a gate input since D-447. | Historical context; **D-442 is paused separately (D-527 DQ-12)**. Not authority for the bridge. |
| `D063-CLAIM-MODES-HANDOFF.md`, `D063-IMPLEMENTATION-STATUS.md` | Origin of `secret-meeting`: a `decided {mode: secret}` writes the pair-level meeting; it is the state discovery risk reads. | Explains why `secret-meeting` is not merely a calendar entry. |
| `ISSUES.md` **I-26a/b/c**; `docs/drama-code-analysis/findings/F-007-no-promise-ledger.md` | The original promise defect, routing and ruling. | Closed/landed in part; keep as evidence. |
| `DRAMA-BACKLOG.md` **D-161** (`#L1083`), **D-296** (`#L2117`, OPEN), **D-298** (`#L2100`, the finish-pending place override), **D-367**, **D-438**, **D-446**, **D-527** | The live item ledger. D-367: an injected commitment clause cannot veto the rung; D-438: the pre-due reminder is only on the promiser's initiating beat. **Numbering caveat:** `DECISIONS.md`/`DRIFT`/`README` use **D-298** for the deferred appointment; `DRAMA-BACKLOG.md#L2100` uses **D-298** for the finish-pending place override. The D-161 plan file is itself titled "D-160" while the item is D-161 (its own number-collision note). Cite document + title, never the bare id. | D-296 is the open general time-shift item; D-161 carries the promise ledger state. |
| `NIGHT-INVARIANTS.md` (`#L141`), `D142-ACT-IN-PROGRESS-SPEC.md` (`#L240`) | A missed-appointment clause must not veto the rung; an authored act/frame clause still can. | A constraint on any new appointment clause. |
| `content/drama/FactType/{planned,secret-meeting,commitment-settled}.md`; `content/drama/Storylet/{wife.meet-me,wife.waiting}.md`; `content/drama/EngineSettings/engine.md` | The data/content the bridge touches: `planned` has no `place`; `secret-meeting` has `place?`/`atMinute?`; `wife.meet-me` writes `place` only; commitments settings (later-tonight 240, soon 90, tomorrow 720, grace 30, maxSurfaced 2). | Seed-source content — edit `content/drama` only; confirm no converter writer before editing. |
| `HOLISTIC-STATE-2026-11-29.md`, `DRAMA-BACKLOG.md`, `VERIFICATION-LOG.md`, `NEEDS-A-NIGHT-MATRIX.md`, `README.md` | Indexes/ledgers/snapshots. | **Never evidence.** Re-stamp on every landing. |
| `D527-NEON-COMPLETE-HANDOFF.md`, `D527-NEON-SECOND-PASS-HANDOFF.md` | Review briefs for the D-527 second pass. | Context; not authority. |

---

## 3. Current implementation — what exists

### 3.1 Promise ledger (`planned`) — works, reminder-only

- `OpenCommitments.For` reads every open `planned`; due = `fact.ClockMinute + HorizonMinutes[horizon]`; rank = authored
  importance then due; one open commitment per (declarer, aimed-at), newest wins; a `commitment-settled` closes the oldest
  open promise of the pair. [code: OpenCommitments.cs#L60-L159]
- `DramaStepOrchestrator` surfaces at most `maxSurfaced` (2) commitments in the selected storylet's contract: pre-due only
  when the promiser is a rendering role **and the initiator** (D-438); due-now on any beat where the promiser renders;
  overdue by grace while the pair are not together → a lapse clause and an engine `commitment-settled {outcome: lapsed}`.
  [code: DramaStepOrchestrator.cs#L1376-L1466]
- The only engine-authored settlement is **lapsed**; `kept` / `kept-early` / `broken` / `superseded` are written by
  extraction (`commitment-settled` hint). [code: DramaStepOrchestrator.cs#L1432; commitment-settled.md#L16]
- `OpenCommitments.Due` exists but is called only by tests; production compares `ClockMinute >= owed.DueMinute` inline.
  [code: OpenCommitments.cs#L194-L215]

### 3.2 Appointment (`secret-meeting`) — works for the engine-defer path only

- `AdvanceResponse.Resolve` writes `secret-meeting {a: wife, b: other, atMinute: clock + SecretMeeting.DeferralMinutes}`
  on a `defer` verdict; the minute is `clock + 60` (hard-coded `DeferralMinutes`). [code: AdvanceResponse.cs#L136, L490-L497; SecretMeeting.cs#L36]
- `SecretMeeting.Fold` writes `atMinute = clockMinute + 60` when an extracted `decided` has `answer: deferred` and
  `mode: secret`; it **dedupes by pair** (an existing `secret-meeting` for the pair stops a later one). [code: SecretMeeting.cs#L39-L113]
- `StoryletSelector.DeferredAppointment` reads the newest `secret-meeting` with `atMinute` for the wife/other pair whose
  minute is ahead and with no `scene-open` since; `EncounterPhase.Deferred` denies act/display/approach/route/finish via
  `EncounterPhasePolicy.ServesInApproachOver`. [code: StoryletSelector.cs#L421-L467; EncounterPhase.cs#L124-L149]
- After 3 beats and a >15-minute gap, the advance sets `clockEnd = atMinute` (`TimeSource.Skip`), journals the skip and
  the `time-jump` fact (`TimeJump.Fold`), and runs the D-301 anticipation pass on the skip beat (`need.climax +1/hour`,
  `tension +1/hour`, `arousal +2/hour`). [code: DramaStepOrchestrator.cs#L566-L580, L6977-L6979; Anticipation.cs#L27-L32]
- Forced proof: `DeferredAppointmentHarnessTests` seeds `secret-meeting {atMinute: 600}`, asserts `Deferred`, one `Skip`
  beat landing at 600, and the next beat starting there. [code: DeferredAppointmentHarnessTests.cs#L12-L100]
- Content `wife.meet-me` writes `secret-meeting` with `place` (post-crossing; requires `crossed`) and **no** `atMinute`.
  [code: wife.meet-me.md#L16]

---

## 4. Current implementation gaps

Ordered by whether the gap is about the promise, the appointment, the encounter, or the refactor.

| # | Gap | Evidence | Impact |
|---|---|---|---|
| **G1** | **No prose-promise → appointment conversion.** A committed `planned` never creates a `secret-meeting`/appointment. | `planned` is read only by `OpenCommitments`; `DeferredAppointment` reads only `secret-meeting`. `[code: OpenCommitments.cs#L83; StoryletSelector.cs#L427-L467]` | The operator's door promise is remembered but never scheduled. This is the main defect. |
| **G2** | **Two disconnected ledgers.** `OpenCommitments` does not read `secret-meeting`/`advance-answered defer`; `DeferredAppointment` does not read `planned`. An engine-created defer has no promise clause/anticipation unless extraction also wrote `planned`; a prose promise has no schedule. | `[code: OpenCommitments.cs#L60-L159; StoryletSelector.cs#L427]` | Duplicate or missing obligations; a kept appointment does not settle the promise; a defer may be invisible to the reminder ledger. |
| **G3** | **The fact shapes do not meet.** `planned` has no `place`; `secret-meeting` has no `what`/`importance`/link to the promise. The engine defer writes `atMinute` with no `place`; `wife.meet-me` writes `place` with no `atMinute`. | `[code: planned.md#L16; secret-meeting.md#L16; AdvanceResponse.cs#L490-L497; wife.meet-me.md#L16]` | No single record carries who/what/when/where/importance; the scheduled scene cannot know the promised place; the ledger cannot close the right promise. |
| **G4** | **Time is band-only; `when` is not parsed.** Due = clock + horizon offset. `when` ("when the house goes quiet") is stored but unused. `later-tonight` is +240; the engine defer default is +60; two unrelated time policies. | `[code: OpenCommitments.cs#L36-L38; engine.md#L16; SecretMeeting.cs#L36]`; D-161 §10 says no prose-time parsing; `TIME-SYSTEM-DESIGN.md` §9 Phase B is open. | The scheduled minute does not match the story's own time cue; a 2 a.m. appointment and a "house goes quiet" appointment both become +60 or +240. |
| **G5** | **No appointment lifecycle around an open scene.** Q5(b) says a later appointment closes the scene (`appointed`) and schedules the next. There is no `appointed` `SceneBoundary` close reason; `Deferred` is only derived when no scene is open (`pair.IsOpen ? Act : …`). | `[code: SceneBoundary.cs#L793-L880; StoryletSelector.cs#L376-L388]` | A promise made inside the hot-tub encounter (this session) cannot enter the hold until the encounter closes; no rule exists for an appointment due during an open scene; the approach does not close as `appointed`. |
| **G6** | **The appointment scene is not reserved or opened.** After the skip the deferred phase is over and normal selection resumes; there is no appointment opportunity/world storylet or priority; D-161 §3's "appointment itself happens — a World-initiated storylet with a clock precondition" is not built. | `[code: DeferredAppointment returns null at/after the minute; StoryletSelector.cs#L451]`; no appointment storylet in `content/drama/Storylet`. | Even a scheduled minute may play as an unrelated beat; the operator's "appointment scene opens there" is not guaranteed. |
| **G7** | **Settlement is mostly extraction-owned.** Only `lapsed` is engine-authored; `kept` / `kept-early` / `broken` / `superseded` rely on the extraction reporting `commitment-settled`; an appointment's success/failure does not settle the promise. | `[code: DramaStepOrchestrator.cs#L1432; commitment-settled.md#L16]`; D-161 §6 B3 says settlement is engine-authored. | A kept appointment can leave the promise open; a broken one can be forgotten; the N-5/N-6 acceptance claims are unproved. |
| **G8** | **B5 anticipation drift is missing.** No `DriftRule` references `planned`/`commitment`; D-301's anticipation runs only on a `TimeSource.Skip` beat, not across the wait. CEL cannot compute a per-fact due from `horizon`. | `[code: content/drama/DriftRule/* has no planned/commitment reader; Anticipation.cs#L32]`; `DRAMA-BACKLOG.md#L1089` B5 owed. | R6 (anticipation while open/approaching) is not implemented; the promise is present but the characters do not feel it. |
| **G9** | **B7 closing acknowledgement is missing.** No closing storylet carries an open-appointment acknowledgement; no closing clause is injected. | `[code: grep closing*.md for planned/appointment/commitment — none]`; `DRAMA-BACKLOG.md#L1089` B7 owed. | An appointment still open at the timeline end is not acknowledged by the closing beat. |
| **G10** | **One-meeting-per-pair dedupe drops later appointments.** `SecretMeeting.Fold` refuses a second `secret-meeting` for the same pair; the D-298 open list records this. | `[code: SecretMeeting.cs#L47-L56, L76]; [spec: DECISIONS.md#L1928]` | A later promise for the same pair cannot be scheduled; the old appointment silently stands. |
| **G11** | **No newest-supersedes on `secret-meeting`.** `planned` collapses to newest per (declarer, aimed-at); appointments do not. | `[code: OpenCommitments.cs#L136-L158 vs SecretMeeting.cs#L76]` | Re-stated promises can schedule the wrong/old minute; a stale appointment cannot be distinguished. |
| **G12** | **D-527 mismatch.** Current `DeferredAppointment`/`EncounterPhase` is pair-level and uses the first other man; D-527 handoff 04 requires defer per target at `EngineSettings.advanceResponse.deferralMinutes` and "never blocking an already-open separate encounter with another man"; handoff 01 derives `Origin Planned` from `secret-meeting`. | `[code: StoryletSelector.cs#L368, L427; EncounterPhase.cs#L136]`; `[spec: d527-handoffs/04-ADVANCE-JOIN-AND-CONSENT.md#L33; d527-handoffs/01-ENCOUNTER-IDENTITY-FRAME-AND-POLICY.md#L76]` | A bridge written on the current pair-only path will be rewritten by D-527 or will break multi-man behaviour. |
| **G13** | **Skip is not clamped to the timeline.** The deferred override assigns `clockEnd = deferredAtMinute` with no horizon/timetable clamp at that site; D-296's proposal says the skip is clamped by the night's horizon/timetable. | `[code: DramaStepOrchestrator.cs#L700-L710]`; `[spec: DRAMA-BACKLOG.md#L2123]` | An appointment made near the end can overshoot the horizon/break the timeline. |
| **G14** | **Secrecy conflation.** `secret-meeting` means "alone without the husband knowing" and feeds discovery risk; promoting every promise to `secret-meeting` asserts secrecy the promise may not have (sanctioned/known meetings). | `[code: secret-meeting.md#L9; D063-IMPLEMENTATION-STATUS.md#L325-L331; SecretMeeting.cs#L7-L19]` | A general appointment model on `secret-meeting` would corrupt the discovery/risk state for non-secret meetings. Decide the fact shape first. |
| **G15** | **Stale D-161 plan header/log.** The plan says "T0.3 and B1–B7 remain"; the backlog says T0.1–T0.3 and B1–B4 landed, B5/B7 + nights remain. | `[spec: D161-PROMISE-LEDGER-PLAN.md#L3-L4; DRAMA-BACKLOG.md#L1089]` | Agents reading the plan will re-do or mis-scope the landed work; the bridge plan must point at the true status. |
| **G16** | **`planned` place is not extracted** and the `planned` schema has no `place`; the `what`/`when` text is not parsed. | `[code: planned.md#L16]`; no `place` in the schema. | The promised place ("his door") is only in `what`/`when`; the appointment scene cannot name it. |

---

## 5. Target model (recommended)

This is the model the plan proposes for the operator's decision. It keeps the two records the operator already named and
adds the bridge between them. It assumes **DQ-1(A)** — the `secret-meeting` record becomes the appointment record; if the
operator rules **DQ-1(B)**, read the new `appointment` fact in place of `secret-meeting` throughout §5.

**Invariant.** *A promise is what the characters said; an appointment is what the engine put on its clock; an encounter
is what the state admitted.* The first never silently becomes the third; the second never forces the third.

### 5.1 One obligation, one schedule

- **`planned`** remains the **promise ledger** record (who promised whom, what, when-text, horizon, importance). Keep its
  current reader (`OpenCommitments`) and its current contract clause. Add an optional `place` (Text) so the promised
  location can travel; add extraction guidance for it (don't parse the free text in the engine).
- **`secret-meeting`** (or a renamed `appointment` — **DQ-1**) is the **appointment record**. Add the fields the bridge
  needs: a link to the promise (`source` = the `planned` fact id, or `planned` arg), `what`, `importance`, and `place`
  (already present). Keep `atMinute` engine-computed.
- **`OpenCommitments` reads both sources.** One ledger entry is built from a `planned` (if present) plus its linked
  appointment; an engine `defer` with no `planned` is still an entry (the promise is the defer answer itself). Due is the
  appointment's `atMinute` when linked, else the horizon band. The ledger ranks and surfaces as today.
- **One appointment per (wife, man) pair; newest supersedes.** The scheduler is the single writer of `atMinute` and
  `place`; a re-stated promise or a later appointment supersedes the old one (old `commitment-settled: superseded`). The
  fold's "one meeting per pair ever" dedupe must become "one live appointment per pair; past/settled appointments do not
  block a new one".
- **`Origin Planned`** (D-527 handoff 01) should continue to read the appointment fact; if the fact is renamed, update the
  list.

### 5.2 How a scheduled encounter is created (the bridge)

A pure Domain **`AppointmentScheduler`** runs at commit/plan, after extraction and before the next selection:

1. Collect open promises (`planned`, not settled) and existing appointments.
2. For each promise with a concrete time signal (a future `when`/horizon), a wife/man pair, and no newer appointment for
   that pair: create or update the appointment with `source = planned`, `place` (from the new `place` arg), `atMinute`
   (resolved time — §5.3), `what`, `importance`.
3. The engine `defer` path remains a producer: it writes the appointment with `atMinute = clock + deferralMinutes` (from
   `EngineSettings`, per D-527 handoff 04) and creates/links the promise ledger entry (the defer answer is itself the
   promise; it is not settled until it is kept, broken, superseded or lapsed). The scheduler is idempotent if extraction
   also wrote `planned`.
4. An appointment made **during an open scene** is a future appointment: the open scene continues under its own rules;
   the appointment is live for the hold only once the pair have no open scene. An appointment made in an approach (no
   open scene) may close that approach `appointed` (Q5(b)); decide in **DQ-5**.
5. Run once; no step counter, no cursor, no arc read (D-161 §10; I-18). Missing/unknown horizon or importance fails
   `DRAMA-CFG-002`, never a substituted value.

### 5.3 Time resolution

- **First slice:** due = horizon band (`later-tonight` 240, `soon` 90, `tomorrow` 720), as today; the `when` text is
  retained but not parsed. This respects D-161 §10 and the current TIME-SYSTEM Phase A/B split.
- **Second slice (TIME-SYSTEM Phase B):** a deterministic cue→minute resolver authored in content/settings (e.g. a
  `when` cue mapped to the scenario's timetable/world event), or an extraction-provided normalised cue; the engine, not
  the model, computes the minute. Do not let an LLM invent minutes.
- The engine defer default (+60) and the horizon bands are two policies; the plan must define one (`EngineSettings.
  advanceResponse.deferralMinutes` for an explicit defer; the horizon for a prose promise; the cue when available).

### 5.4 The hold, the skip, and the appointment scene

- While the appointment is live for the pair and no scene is open: `EncounterPhase.Deferred` (per target, D-527 handoff
  04) holds the approach; party/couple/husband/world beats serve; act/display/approach/route/finish are denied.
- After the social window and a >15-minute gap: skip to `atMinute` (`TimeSource.Skip`, `time-jump`, drift over the whole
  elapsed, D-301 anticipation), **clamped** to the horizon/timetable.
- At the minute: normal selection resumes. The appointment should be served as an opportunity (a priority, a reserved
  route/meeting beat, or a world-initiated storylet — **DQ-6**); the act still checks current willingness (D-446
  §3.3). If the target refuses / is not there / the state does not admit, the appointment is `broken` (not silently
  skipped); if the pair meet but the state admits only a social beat, the appointment is `kept` and the encounter waits
  for its own gates.
- Phase precedence must be defined: `Deferred` is currently evaluated before `PostEncounter`; the plan must state which
  owns a beat when an appointment is live during the post-encounter window (and keep D-517's exclusions intact).
- `SceneBoundary` gains the `appointed` close (for an approach scene ended by the appointment) if DQ-5 chooses it; the
  existing close reasons (finish/satiety, separation, refusal, interruption) stay.

### 5.5 Settlement (engine-authored where structural)

At commit, derive the appointment's outcome from the same plan/facts the effects already write:

| Situation | Outcome |
|---|---|
| the meeting/encounter opens for the pair at or after `atMinute` | `kept` |
| the pair meet early (R7) | `kept-early`; the beat says what the standing time now is |
| the target refuses, the pair do not meet, the page contradicts it | `broken` |
| a later appointment supersedes it, or a later beat makes it moot | `superseded` |
| due + grace passed, not together, not addressed | `lapsed` (existing engine clause) |

Settlement writes `commitment-settled` for the linked promise(s) and closes the appointment. If the promise was stated
in both directions (Dean→Becky and Becky→Dean), the appointment is one unit: settle both or define the single unit
(**DQ-7**). Extraction may still report a prose settlement; one owner consumes it, no double.

### 5.6 Anticipation (B5) and closing (B7)

- **B5:** maintain the operator's "drift only, no anticipation clause" ruling. Because CEL cannot read a per-fact due,
  implement either (a) an engine anticipation pass over open appointments (the D-301 pattern, but across the wait, with
  weights in settings), or (b) a derived `appointment-approaching` fact written by the engine and read by a content
  `DriftRule`. Both stop when the appointment settles. Recommend (a) for consistency with D-301; decide in **DQ-8**.
- **B7:** the closing beat acknowledges an appointment still open at the timeline end. Either an orchestrator-injected
  closing clause (generic; one source) or authored closing content; decide in **DQ-8**.

---

## 6. Integration with D-527 (must be respected)

- The D-527 master plan is **PROPOSED, not implementation-ready**; Phase 0A is done and Phase 0B needs the operator's
  explicit go (`DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md#L3-L6`).
- Handoff 04 already owns the defer: `secret-meeting` at
  `clock + EngineSettings.advanceResponse.deferralMinutes`, per target, never blocking another man's encounter
  (`d527-handoffs/04-ADVANCE-JOIN-AND-CONSENT.md#L33`). The bridge's appointment fact/fields must be added there, not
  forked.
- Handoff 01 already lists `secret-meeting` in `Origin == Planned`
  (`d527-handoffs/01-ENCOUNTER-IDENTITY-FRAME-AND-POLICY.md#L76`). Keep that in sync.
- Handoff 05 owns the shared lifecycle/finish/post-encounter (`EncounterFrame` v2, partial leave, `PostEncounterState`);
  the `appointed` close and the appointment scene's place in the lifecycle belong there.
- **Recommended sequencing:** fold this bridge into D-527 as an addendum to handoffs 04/05 (fact shape, scheduler,
  settlement, anticipation, closing), after Phase 4 (the v2 encounter lifecycle) and before Phase 6 (content/migration).
  A pre-D-527 v1 hotfix is possible but is rework; if the operator wants immediate parity, take **DQ-10**.
- Do not add a new parallel scheduling model that ignores `EngineSettings.advanceResponse.deferralMinutes`, per-target
  defer, or the 1..N participant model.

---

## 7. Decision queue (operator)

Each item is an open operator choice unless marked **RULED**. Recommendations are proposals only; no value is defaulted.

| ID | Question | Options | Recommendation / existing ruling |
|---|---|---|---|
| **DQ-1** | **Fact shape** | (A) extend `secret-meeting` with link/what/importance and make it the appointment; (B) new `appointment` fact, keep `secret-meeting` for secrecy; (C) extend `planned` with `atMinute`/`place` and read it from the selector. | **(A)** matches the existing selector, `AdvanceResponse`, D-527 handoff 04 and `Origin Planned`; least churn. If sanctioned/non-secret meetings are in scope, **(B)** is cleaner — decide first (see **DQ-9**). |
| **DQ-2** | **What turns a prose promise into an appointment** | (A) every open `planned` with a usable time signal (horizon/cue) and a wife/man pair; (B) only when the promise names a concrete time **and** place; (C) only on the engine `defer`. | **(A)** for the horizon slice, with the concrete time/place required once cue parsing exists (Phase 5). (C) is today's behaviour and is the gap. |
| **DQ-3** | **Time resolution** | (A) horizon band only (current); (B) deterministic cue table/timetable (TIME-SYSTEM Phase B); (C) extraction-provided normalised minute. | **(A)** now; **(B)** next; avoid **(C)** — engine computes minutes. Reconcile the +60 defer default with the 240 band. |
| **DQ-4** | **Place** | (A) add optional `place` to `planned`, extract it, copy to the appointment; (B) leave place out and let the selector choose; (C) require a place for an appointment. | **(A)**; absent place is not a fallback — the appointment may have no place (if DQ-2 permits time-only scheduling) and selection decides; if **(C)**, absence blocks scheduling and the promise waits. |
| **DQ-5** | **An appointment made during an open encounter** | (A) always future; the open encounter continues; the appointment becomes live after it closes; (B) close the scene `appointed` immediately; (C) superseed/ignore if the scene runs past due. | **(A)** for an open scene; **(B)** for a pre-scene approach (Q5(b)); define the due-during-scene rule (e.g. `superseded`/`kept` by the ongoing encounter). |
| **DQ-6** | **What is "the appointment scene"?** | (A) a reserved appointment opportunity/storylet at the minute (priority, no forced act); (B) a World-initiated storylet with a clock precondition (D-161 §3); (C) ordinary selection only after the skip. | **(A)** closest to the existing selector; **(B)** is the D-161 design intent but requires a new content/clock mechanism; **(C)** is today and is the gap. The act still checks current willingness (D-446). |
| **DQ-7** | **Settlement ownership and mirror** | (A) engine derives `kept`/`kept-early`/`broken`/`superseded`/`lapsed` from plan facts; extraction may also report; the appointment settles both directions' promises; (B) extraction-only except `lapsed`; (C) engine only for structural outcomes, extraction for prose-only. | **(A)** for structural outcomes (D-161 §6 B3); (C) is the safest hybrid. One settlement per appointment, closing both directions as one unit. |
| **DQ-8** | **Anticipation and closing mechanism** | (A) engine anticipation pass + injected closing clause; (B) derived approaching fact + content drift rule, and authored closing content; (C) no change yet. | **(A)** consistent with D-301 and generic; **(B)** if the operator wants content-tuned weights. Keep the "drift only, no anticipation clause" ruling. |
| **DQ-9** | **Secrecy conflation** | (A) `secret-meeting` for every appointment (the genre's meeting is assumed secret); (B) a distinct `appointment` fact or a `secret` flag, with `secret-meeting` only when secrecy is asserted. | **(B)** if sanctioned/known meetings are in scope; **(A)** only if all scheduled meetings are secret by definition. This affects `DQ-1`. |
| **DQ-10** | **Sequencing** | (A) D-527-integrated (handoffs 04/05 addendum, after Phase 4); (B) a narrow v1 hotfix now for the prose-promise gap, reworked later. | **(A)** to avoid double work; **(B)** only if the operator wants an immediate operator session and accepts the rework. Runtime work remains Phase-gated. |

---

## 8. Phased implementation plan

Runtime phases are **blocked by the D-527 gate** until the operator gives the go; only Phase 0 may proceed now. Each
runtime phase names its targeted tests (never the full suite) and the docs it must update in the same pass.

| Phase | Scope | Gate / owner | Targeted proofs (proposed) | Docs updated in same pass |
|---|---|---|---|---|
| **0 — Decisions + doc truth (now, no runtime)** | Record the §7 answers; correct the stale D-161 status/log; file the new item (next free D-number, operator-assigned); link this plan from the backlog/holistic when accepted. No code/content/pack/DB. | Operator; no test needed. | Read-only audit (this document). | `D161-PROMISE-LEDGER-PLAN.md` header/log; `DRAMA-BACKLOG.md` D-161/D-296 pointer; `HOLISTIC-STATE-2026-11-29.md` §2/§4 index; `ISSUES.md` new gaps. |
| **1 — Appointment model (fact + vocabulary)** | Lock DQ-1/DQ-3/DQ-4/DQ-9; add the appointment fields (`source`, `what`, `importance`, `place` on `planned` or the chosen fact); extraction hints; `EngineSettings.advanceResponse.deferralMinutes` (D-527 handoff 04); settings validation. | D-527 Phase 0B/4 (fact changes); content/pack seed only with approval. | `PackValidityTests`, `PackCatalogValidationTests`, `PayloadSchemaValidatorTests`, `CommitmentExtractionTests`; the chosen fact's args/schema. | `DATA-MODEL.md`; `ENCOUNTER-ENGINE-REFERENCE.md`; `D161-PROMISE-LEDGER-PLAN.md`; D-527 handoff 04/01 if the fact shape changes. |
| **2 — Bridge at commit/plan** | Pure `AppointmentScheduler` (or the chosen name) after extraction: planned → appointment; engine defer → appointment + link; newest supersedes; pair dedupe becomes live-only; no fallback on missing horizon/importance; `OpenCommitments` reads the linked appointment (due = `atMinute`), the ledger and the appointment close together. | D-527 Phase 4/5 (commit/StateCommitter); RP-engine approval. | New `AppointmentSchedulerTests`; extend `OpenCommitmentsTests` (link, due from `atMinute`, source, mirror), `SecretMeetingTests` (dedupe/newest), `AdvanceResponseTests` (deferralMinutes, link), `DramaStepOrchestratorTests`. | `DATA-MODEL.md`; `ENCOUNTER-ENGINE-REFERENCE.md`; `D161` §6 B2/B3; `ISSUES.md`; `DRAMA-BACKLOG.md`. |
| **3 — Hold, skip, appointment scene** | Define/land the appointment close (`appointed`) if DQ-5 says so; per-target `Deferred` (D-527); skip clamped to the horizon/timetable; phase precedence with `PostEncounter`; the appointment opportunity at the minute (DQ-6); the act still checks current willingness; `Origin Planned` stays in sync. | D-527 Phase 4 (lifecycle, per-target defer) + handoff 05; operator go. | `EncounterPhaseTests`; `DeferredAppointmentHarnessTests` extended to a prose-promise fixture; `AgentDirectorTests` per-target; `SceneBoundaryTests` (`appointed`); `AppointmentOpportunityTests` (or the chosen name); `AppointmentMultiManTests`; one forced harness run `--runs 1` only if approved. | `ENCOUNTER-STATE-MACHINE-DESIGN.md`; `ENCOUNTER-ENGINE-REFERENCE.md`; `d527-handoffs/04,05`; `NIGHT-INVARIANTS.md` if the clause changes. |
| **4 — Settlement** | Engine-derived `kept`/`kept-early`/`broken`/`superseded`/`lapsed` from the plan/committed facts; one settlement per appointment; both directions; extraction coexistence (no double); the appointment's past/settled state does not block a later appointment. | D-527 Phase 5 (StateCommitter) / commit pass; RP-engine approval. | New `AppointmentSettlementTests`; `OpenCommitmentsTests`; `StateCommitterTests`; `DramaReplayerTests` (replay identity). | `D161` §6 B3; `DATA-MODEL.md`; `ENCOUNTER-ENGINE-REFERENCE.md`; `VERIFICATION-LOG.md`. |
| **5 — Anticipation (B5) + closing (B7)** | Implement DQ-8: while an appointment is open/approaching, raise the owner's existing dimensions (drift-only, no clause) and stop on settlement; closing acknowledges an open appointment at the timeline end. | Content/settings + the chosen engine pass; operator ruling already says drift-only. | `AppointmentAnticipationTests`; `ClosingAppointmentTests`; `AffectMood`/prompt render proof if the state changes; one night for N-4. | `D161` §6 B5/B7; `content/drama` closing/drift content; `HOLISTIC-STATE` §2/§4. |
| **6 — Cue and place (optional, TIME-SYSTEM Phase B)** | Deterministic cue→minute mapping/timetable; extract `place`; refine "house quiet"/"two in the morning"; clamp. | TIME-SYSTEM Phase B + D-527 Phase 6 content; operator ruling on the cue vocabulary. | `TimeCueTests`; `CommitmentExtractionTests`; `PackValidityTests`; a night with a named cue. | `TIME-SYSTEM-DESIGN.md`; `D161` §10; `DATA-MODEL.md`; content fact type hints. |
| **7 — Operator-path acceptance** | New operator session(s) on the republished build; one night per claim; do not use `703f6f21` as acceptance. Update the backlog/holistic/verification/needs-a-night. | Operator; D-527 Phase 8 (DB/seed/publish) if the bridge rides it. | The night claims: D-161 N-1…N-8 plus the bridge claims in §9; record session id/beats. | `VERIFICATION-LOG.md`; `DRAMA-BACKLOG.md`; `HOLISTIC-STATE-2026-11-29.md`; `NEEDS-A-NIGHT-MATRIX.md`. |

**Ordering note:** Phases 1–4 touch the same `EncounterPhase`/`AdvanceResponse`/`SecretMeeting`/`StateCommitter` surfaces
D-527 Phases 3–5 will rewrite. Under DQ-10(A), land the D-527 v2 encounter runtime first and add this bridge as an
addendum to handoffs 04/05; under DQ-10(B), a v1 hotfix is a separate operator-approved slice with known rework.

---

## 9. Acceptance — one night per claim

Use the existing D-161 N-1…N-8 and add the bridge claims. Each is a unit proof, then an orchestrator proof, then an
operator night; the session id and beats are the report.

| # | Claim | Observe | Pass |
|---|---|---|---|
| **B-1** | A prose promise becomes an appointment | a `planned` with a concrete time is in the journal; a `secret-meeting`/appointment with `atMinute`, `source`, `place` follows | the appointment commits; no duplicate when extraction already wrote one |
| **B-2** | The appointment and the promise are one ledger | `OpenCommitments` surfaces the linked promise; due uses `atMinute`; the clause names the same what | one due, one clause, no two-owner disagreement |
| **B-3** | An engine `defer` is also a promise | a defer produces the appointment and the ledger entry; the reminder/anticipation applies | `advance-answered defer` + appointment + ledger entry |
| **B-4** | Newest wins | a re-stated or later appointment supersedes the old | old `superseded`; the new minute drives the hold |
| **B-5** | Hold, skip and appointment minute | before the minute: `Deferred` per target, acts denied, party/couple/world serve; after the social window: one `Skip` beat lands on `atMinute`; `time-jump`; drift over the elapsed; clamped | the open scene is not wrongly closed; a separate encounter with another man is not blocked |
| **B-6** | The appointment scene at the minute | the minute arrives; the appointment opportunity is served; the act still checks current willingness | the meeting opens if state admits; no forced act; refusal is `broken` |
| **B-7** | Settlement | kept / kept-early / broken / superseded / lapsed are engine-derived for the structural cases; both directions settle; extraction does not double | one `commitment-settled` per appointment; the promise closes |
| **B-8** | Anticipation and closing | while open/approaching the owner's state rises (drift only, no clause); at the timeline end the closing acknowledges it | N-4 and B-7 of D-161 |
| **B-9** | No fallback / no silent default | missing horizon/importance fails `DRAMA-CFG-002`; missing `deferralMinutes` fails; no invented minute/place | the named configuration errors, never a default |
| **B-10** | Multi-man (D-527) | an appointment with one man does not hold or block another man's encounter; `Origin Planned`; per-target defer | the per-target hold; the other man's encounter proceeds |

**Not acceptance:** the old session `703f6f21` is evidence of the gap, not a test bed. A code/content change starts a new
session on the republished build.

---

## 10. Risks, non-goals, open questions

- **No force.** The appointment never forces an act or consent; current willingness at the minute is a gate (D-446
  §3.3; D-513).
- **No prose-time parsing in the first slice.** D-161 §10; the cue work is TIME-SYSTEM Phase B. Do not let an LLM invent
  minutes.
- **No new dimension/channel** for anticipation (D-161 ruling: drift only; existing state render).
- **No fallbacks or defaults** for due/place/importance/horizon/deferralMinutes; fail `DRAMA-CFG-002`.
- **Secrecy is a separate axis** from scheduling; do not let the appointment write assert `knows`/`secret` state that the
  prose did not establish (DQ-9).
- **D-527 churn.** The current `secret-meeting`/`EncounterPhase`/`StateCommitter` code is being refactored; the bridge
  should ride the v2 lifecycle, not create a second truth.
- **Phase precedence.** `Deferred` currently outranks `PostEncounter`; the appointment may overlay a post-encounter
  window. Decide before landing.
- **Do not make the meeting exclusive to sex.** A promise can be a social or non-sexual meeting; the appointment is the
  meeting, the encounter is state-gated.
- **Not in this plan:** group appointments (more than one man at one appointment), cross-session continuity, a new
  scheduler bean, deleting the promise ledger, or changing the migration converters.

---

## 11. Trail

- **Status:** PROPOSED. No code, content, pack, database or publish changed by this document.
- **Next action:** the operator answers §7 (or delegates); then Phase 0 updates the stale D-161 status and links this
  plan; the runtime work waits for the D-527 gate and the phase go.
- **Evidence to carry forward:** session `703f6f21` (the door promise; five `planned` facts; no `secret-meeting`);
  `D161-PROMISE-LEDGER-PLAN.md` §5/§6/§8; `DRAMA-BACKLOG.md` D-161/D-296; `DECISIONS.md` D-161/D-295/D-298/D-301/
  D-446/D-447/D-527; `d527-handoffs/01,04,05`; the code sites named in §3–§4.
