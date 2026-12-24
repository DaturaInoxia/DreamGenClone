# Document State Ledger — B-170 folder (2026-12-22)

Every `.md` file in this folder and its subfolders (161 files), its state **as the document itself claims it**,
and the correlation with the backlog. Evidence for each state is the doc's own status lines; the authoritative
per-item backlog state is the re-stamp appendix of `HOLISTIC-STATE-2026-11-29.md` (lines 1146–1927, 2026-12-11 →
2026-12-21) — the §2/§4 tables are binary-guarded and cannot be edited in place, so the appendix is the authority.

State vocabulary:
- **IMPLEMENTED** — the doc says its work landed (code/content/tests).
- **LANDED-UNACCEPTED** — landed in source + targeted tests; the operator night/app acceptance is owed (the dominant
  pattern for everything from 2026-12-14 onward; the running app is behind packs 1.9.135 → 1.9.178).
- **OPEN** — the doc says its work is not implemented (draft/proposed/planned/approved-not-built).
- **PARTIAL** — some slices/parts landed, the rest open.
- **REFERENCE / ANALYSIS / INDEX** — no implementation claim (n/a).

---

## 1. Root folder (140 files)

### 1a. IMPLEMENTED / LANDED

| File | State per doc | Evidence |
|---|---|---|
| ACCEPTANCE-9f025383.md | Completed | acceptance record |
| ACT-BUDGET-AND-ENCOUNTER-FRAME-DESIGN.md | LANDED-UNACCEPTED | S1–S4 implemented 2026-12-14/15; **D-379 FAILED acceptance** (session `1e56d413`), correction pass landed; one fresh non-harness night owed |
| ACT-STAGING-AND-NEXT-CONTENT-PASS.md | IMPLEMENTED (staging layer) | 2026-12-02 |
| CHARACTER-DRIVEN-OUTCOMES-PLAN.md | PARTIAL | Phases B–F landed 2026-12-01; continues via EROTIC-ARC-PLAN.md (Proposed, awaiting go) |
| CONTEXT-AND-MEMORY.md | IMPLEMENTED | D-500 + D-501, 2026-12-19 |
| CONTINUITY-AND-DISCOVERY-DESIGN-DISCUSSION.md | IMPLEMENTED | ruled and landed 2026-12-11; D-303–D-308 (packs 1.9.109–111); D-318 filed |
| COVER-SIGHTLINE-PARTY-DESIGN.md | IMPLEMENTED | 2026-12-08 |
| D135-WARDROBE-STATE-PLAN.md | IMPLEMENTED | W1–W4, 2026-12-03 |
| D142-ACT-IN-PROGRESS-SPEC.md | IMPLEMENTED | landed in slices |
| D161-PROMISE-LEDGER-PLAN.md | PARTIAL | designed/ruled; implementation in progress (re-stamp protects D-161 via S4; no landing entry) |
| D437-DIALOGUE-DURING-SEX.md | IMPLEMENTED | 2026-12-18 (165/165) + D-512 adoration ladder (230/230) + D-525 fourth axis (170/170, pack 1.9.178) |
| D443-ACT-AGENCY-AND-WILLINGNESS.md | IMPLEMENTED | complete under D-468 (2026-12-19): all 30 base acts + 90 registers actor-authored; wife-mirror/parity remain out of scope |
| D446-ADVANCE-RESPONSE-PLAN.md | PARTIAL | stages 2–5 implemented 2026-12-18 + D-467; band-1 rendered response + headless path open |
| D500-PER-CHARACTER-MEMORY-HANDOFF.md | LANDED-UNACCEPTED | 2026-12-19; 22/22 + 143/143 targeted; rebuild + reseed 1.9.171 + new session owed |
| D506-PROMPT-CONTRACT-CORRECTIVE-HANDOFF.md | LANDED-UNACCEPTED | 2026-12-20 (273/273 + 92/92); **D-507 NOT approved**; acceptance owed |
| DISCOVERY-CLOSURE-PLAN.md | PARTIAL | cluster landed; remainder plan |
| DRAMA-LOCATION-BRIDGE-PLAN.md | IMPLEMENTED | 2026-11-08/09 |
| DRIFT-AND-CIRCULATION-DESIGN-DISCUSSION.md | PARTIAL | D-293 landed; rest discussion |
| ENCOUNTER-IDENTITY-DESIGN.md | IMPLEMENTED | landed 2026-12-07 |
| FINISH-SYSTEM-DESIGN.md | IMPLEMENTED (historical baseline) | implementation since landed |
| HANDOFF-DISPLAY-EXPOSURE-IMPLEMENTATION-PROMPT.md | LANDED-UNACCEPTED | Slice 1 (D-383) wired + targeted-tested 2026-12-15; D-385 Slice 2 completed same day; D-386 loop fix; night owed |
| LOCATION-COVER-SIGHTLINE-DESIGN-PROMPT.md | IMPLEMENTED | ruled + implemented (D-239) |
| NIGHT-INVARIANTS.md | IMPLEMENTED (as contract) | 2026-12-13 |
| TIME-AND-OCCASIONS-DESIGN.md | PARTIAL | partially built |
| TIME-SYSTEM-DESIGN.md | PARTIAL | Phase A built; B–E design only |
| WATCHER-HUSBAND-PATH-PLAN.md | PARTIAL | first slice landed 2026-12-11; frontier moved to D-378/D-469/D-486–D-489 |
| WATCHER-NIGHT-ISSUE-REGISTER.md | LANDED-UNACCEPTED | all 21 register items landed; fresh-night proof owed; register is not the current watcher state (D-486–D-491, D-397/D-400, D-421/424/431/432/436 postdate it) |
| WATCHER-VANTAGE-FROM-THE-ASSET-MANAGER-PLAN.md | PARTIAL | T1 landed; T2–T6 open |

> **2026-12-22 second verification pass (§1a code-existence audit):** every code-claiming §1a entry above was
> checked against `DreamGenClone.Domain/RolePlay/Drama/` + `content/drama/` — all confirmed by artifact existence
> (EncounterFrame/ActBudgetPolicy family for D-379; ActStaging; State/Wardrobe + GarmentClauses for D135;
> DialoguePlanner/SpeechAdorationRules/SpeechBands/SpeechHusbandReferenceRules for D437/D-512/D-525; ActRegisters
> for D443; AdvanceResponse for D446; ActorMemory/ActorMemoryBuilder for D-500; Display*/Exposure* families for
> D-383/385/386; EncounterIdentity + Finish* family; Watcher*/Husband* family; DriftApplier for D-293;
> LocationMap/RoomGraph/DayCycle/TimeJump for location/time items). Fix-level claims not checkable at symbol level
> (D-506 contract fix, D-161 promise ledger, D142 act-in-progress, D-303–308, DISCOVERY-CLOSURE) tagged [inference];
> no §1a entry found stale.
| D063-CLAIM-MODES-HANDOFF.md | IMPLEMENTED | [code] `DreamGenClone.Domain/RolePlay/Drama/Director/ClaimModes.cs` (ClaimMode enum, ClaimModePlan, ClaimModeInput) + `ClaimModesTests.cs`; archive line 1849: D-063 closed, verified 2026-11-28. (Moved from §1b — 2026-12-22 code verification pass.) |
| WATCHER-POV-COVERT-CHANNEL-DESIGN.md | IMPLEMENTED | [code] `Director/WatcherPov.cs` (D-316, operator 2026-12-11) + `WatcherPovFacts.cs` + 5 test classes; re-stamp line 246. (Moved from §1b.) |
| D316-WATCHER-POV-HANDOFF.md | IMPLEMENTED | [code] same as WATCHER-POV-COVERT-CHANNEL-DESIGN above. (Moved from §1b.) |
| D440-GAZE-IS-A-FLIRT.md | IMPLEMENTED | [code] `content/drama/Storylet/act.gaze.md` (no ladder/intimacy-step); `ActRungs.cs` lines 65–69 (D-443 slice 2 reclassification); `SceneThread.cs` line 238 maps `content:flirt`; re-stamp line 1617. (Moved from §1b.) |
| POST-CROSSING-PLAN.md | IMPLEMENTED | [code] `Journal/PostCrossing.cs`, `CrossingUtility.cs`, `CheatingLine.cs`, `StateCommitter.cs`; re-stamp lines 111 + 1089: D-283 landed 2026-12-09 (pack drama-core@1.9.95, 38/38 tests, nights 5763a182/05916abc/1906a2ac). The doc's own header ("No code until approved") is stale. (Moved from §1b.) |
| D123-ACTS-HANDOFF.md | IMPLEMENTED | [journal] archive lines 1756/1775: parts 1 and 3 done 2026-11-28; re-stamp lines 69–71. (Moved from §1b — the ledger's "parts 1 and 3 not done" was stale.) |

### 1b. OPEN / NOT IMPLEMENTED

> **2026-12-22 code-verification pass:** every entry below was re-checked against the actual code. Entries whose
> doc state was stale (actually implemented) were moved to §1a with evidence; entries needing nuance are annotated
> inline. The remaining entries are CONFIRMED genuinely open — no implementation found in code.

| File | State per doc |
|---|---|
| ACT-SITUATION-DERIVATION-AND-ENCOUNTER-POLICY-DESIGN.md | DRAFT, no implementation — CONFIRMED open |
| ARC-MODEL-V2.md | PROPOSED, document only — CONFIRMED open |
| D439-SESSION-VARIATION.md | OPEN (near-tie audit done; needs ruling + implementation) — CONFIRMED open: near-tie utility window not applied; D-458 exact-tie tiebreak landed separately |
| D441-ENCOUNTER-NEEDS-ACCEPTANCE-AND-PLAN.md | OPEN, no implementation — CONFIRMED open |
| D442-PRE-ENCOUNTER-REFACTOR.md | PARTIAL — slice 1 landed (re-stamp line 1616: D-440 slice 1, 1a/1b no longer open the encounter, SceneBoundaryTests 22/22); full refactor remains paused/discovery (line 1604). DQ-12: separate |
| D514-BELIEF-EVIDENCE-PLAN.md | No code (DQ-12: Phase 5) — CONFIRMED open |
| DRAMA-VENUE-FIT-PLAN.md | NOT approved, NOT implemented (re-stamp: "D-384 remains PLAN, not approved, nothing implemented") — CONFIRMED open |
| DRAMA-VENUE-FIT-SPEC.md | Proposal; plan not approved — CONFIRMED open |
| DRAMA-ENGINE-REFACTOR-MASTER-PLAN.md | PROPOSED, not implementation-ready (D-527 architecture core) — CONFIRMED: re-stamp lines 1857–1901, "PROPOSED ARCHITECTURE CORE (NOT implementation-ready) — no runtime code"; no runtime code until DQ-1..DQ-13 ruled in DECISIONS.md and Phase 0A gets an explicit go |
| D527-NEON-COMPLETE-HANDOFF.md | REVIEW REQUIRED — CONFIRMED open (same re-stamp lines 1857–1901; Phase 0A RED proofs executed 2026-12-21, tests only) |
| D527-NEON-SECOND-PASS-HANDOFF.md | REVIEW REQUIRED — CONFIRMED open (same as above) |
| EROTIC-ARC-PLAN.md | Proposed, awaiting go — CONFIRMED open |
| PLAYABILITY-PLAN.md | Not implemented — CONFIRMED open |
| PRESSURE-PACING-AND-CONSEQUENCE-PLAN.md | Nothing implemented — CONFIRMED open |
| PROMISE-TO-SCHEDULED-ENCOUNTER-PLAN.md | PROPOSED only — CONFIRMED open |
| TIME-TEMPO-GRANULARITY.md | Approved, not implemented — CONFIRMED open |
| SECOND-OTHER-MAN-DESIGN.md | Discussion, no ruling — CONFIRMED open |
| OM-FAMILY-DESIGN.md | Design note — CONFIRMED open |
| THEME-MODEL.md | Proposed — CONFIRMED open |
| TARGET-MODEL.md | SPEC doc, not an implementation target — "draft for review, 2026-12-04. This is the spec the implementation answers to"; "implemented" does not apply |
| TARGET-MODEL-IMPL-08-MANAGER-INTENT.md | Implementation research/change plan for §8 — [code] `Director/EncounterManager.cs` exists (`record EncounterIntent` line 16, `static class EncounterManager` line 42), so the current-code inventory it describes exists; whether the §8 change plan landed is unverified [inference] |
| SCENE-FRAMING-DESIGN.md | PARTIAL — doc header (2026-11-19) says "design and plan only. No product code changed", but [code] the design's core concepts now exist via other items: `Director/SceneBrief.cs`, `Director/SceneBriefBuilder.cs` (`SceneBrief Build(SceneFrame frame)` line 38), `Director/FrameBands.cs` (OpportunityBand enum, four bands brief/some/long/open at 0-24/25-49/50-79/80-100), `content/drama/Vocabulary/frame-opportunity-bands.md`, `SceneFrameContentTests`. (The `ImageStep/SceneFramingClause.cs`/`SceneCameraStatement.cs` files are an unrelated image-pipeline name collision.) |
| ENCOUNTER-MODEL-ONE-PAGE.md | PARTIAL — doc says "model draft, 2026-12-06. No code", but [code] `Director/EncounterPhase.cs` exists (`enum EncounterPhase` line 9, incl. WarmUp line 97) plus `PostEncounterState.cs` and `EncounterPhase.PostEncounter` (re-stamp line 1699); the encounter state machine appears implemented — the one-page model itself remains a draft |
| ENCOUNTER-STATE-MACHINE-DESIGN.md | Discussion — CONFIRMED open (distinct from the implemented EncounterPhase above) |
| DRAFT-EXPOSURE-DISPLAY-APPROACH-PLAN.md | Review complete, decisions requested — CONFIRMED open |
| SITUATION-MODEL-MIGRATION.md | PARTIAL — companion to SITUATION-MODEL.md (operator-ruled 2026-12-09). [code] `SituationModelTests.cs` exists (D-271/D-272 situation model on disk). Re-stamp lines 1448/1457: D-241 landed 2026-12-08 (acceptance PARTIAL, watcher addendum landed); D-242 slices 1/2/4 landed 2026-12-08; the SITUATION-MODEL quick facade and D-242 remainder remain unimplemented |
| IMPLEMENTATION-HANDOFF.md | PLANNING doc, not an implementation target — B-170 planning brief, "READY 2026-11-03"; S0 execution status is tracked by the backlog items, not this doc |
| IMPLEMENTATION-PLAN.md | Unverified plan status [inference] — "ready to implement" consequence/pressure/state-rendering plan (2026-11-08); no mention in HOLISTIC-STATE or DRAMA-BACKLOG; `StoryletSelector.cs` line 1646 has a recency-window comment; whether it landed is unverified |

### 1c. REFERENCE / ANALYSIS / INDEX / LEDGER (no implementation claim — n/a)

| File | Kind |
|---|---|
| README.md | folder index |
| HOLISTIC-STATE-2026-11-29.md | entry-point index + **the re-stamp appendix (authority on item state)** |
| DRAMA-BACKLOG.md | live item ledger (item record to 2026-12-13; re-stamp supersedes) |
| DRAMA-BACKLOG-ARCHIVE-2026-Q4.md | archived ledger (139 closed + history + triaged sections) |
| DRAMA-ENGINE-INTENT.md | canonical north star |
| DRAMA-ENGINE-COMPONENTS.md | component reference |
| ENCOUNTER-ENGINE-REFERENCE.md | canonical safe-change reference; verified 2026-12-15 — **post-dates: D-379 correction, D-466 post phase, D-482 window, D-508 gate, D-513; re-verification pass advised** |
| VERIFICATION-LOG.md | every verification, searchable by item |
| ISSUES.md | drift ledger (I-527-A..H, I-39..I-54 classified) |
| NEEDS-A-NIGHT-MATRIX.md | the 16 items provable only by a night |
| PROMPT-SECTIONS.md | living doc |
| DIMENSION-BANDS.md | content vocabulary reference |
| ENGINE-MAP.md | map |
| ARCHITECTURE-V2.md | ACCEPTED design (2026-11-03) |
| CONTENT-MIGRATION-PLAN.md | ACCEPTED binding |
| SLICE-S0.md / SLICE-S1.md / SLICE-S2.md | APPROVED (O-19, 2026-11-03) |
| TASKS-S0.md / TASKS-S1.md / TASKS-S2.md | task lists |
| DATA-MODEL.md | draft planning deliverable |
| EXECUTION-PLAN.md | plan |
| CONTENT-S2.md / EDITORS-S2.md | PLANNED (2026-11-03) |
| S2-SEAMS.md | seams analysis |
| S4-ACCEPTANCE.md | acceptance record |
| G1-NIGHT-RUNBOOK.md | runbook |
| D122-ACT-CHAIN-HANDOFF.md | act-chain brief |
| D063-IMPLEMENTATION-STATUS.md | status report |
| D064-AFFECT-EROSION-HANDOFF.md | handoff |
| D142-ELIGIBILITY-AUDIT.md | EXECUTED (audit) |
| D442-PRE-ENCOUNTER-BEATS.md / D442-RUNG-AUDIT.md | discovery/evidence |
| B1–B5 (DIVERGENCE-BASELINE ×3, OM-WIRING-AUDIT, SECOND-OTHER-MAN-CHECK) | baseline/audit reports |
| ARC-CONTENT-SORT.md / AWARENESS-PROFILES-FIT.md / COVER-SIGHTLINE-PARTY-INVENTORY.md / POSITION-MATRIX-FIT.md / FINISH-VOCABULARY-FIT.md / THEME-DATA-INVENTORY-2026-11-02.md | analysis/inventory |
| CHECKPOINT-REPORT-2026-11-28.md / FEATURE-STATUS-2026-11-11.md / V1-RESULTS.md / ESCALATION-EVIDENCE-2026-11-19.md / PACK-DRIFT-AUDIT-2026-11-18.md | reports/audits |
| CONFORMANCE-REVIEW.md / CONFORMANCE-REVIEW-SCOPE.md / HOLISTIC-DESIGN-REVIEW-2026-12-07.md / REASSESS-2026-12-03.md / RECONCILIATION.md / REVIEW-SESSIONS-2026-11-18.md | reviews |
| REVIEW-PROMPT-2026-11-03.md / REVIEW-PROMPT-ARCHITECTURE-2026-11-03.md / REVIEW-architecture-2026-11-03-r4.md / REVIEW-cross-model-2026-11-02.md / REVIEW-cross-model-2026-11-02-r2.md / REVIEW-cross-model-2026-11-03-r3.md | review prompts/records |
| DESIGN-QUESTIONS-2026-11-02.md / IMPLEMENTATION-DECISIONS-2026-11-19.md | analysis/decisions |
| FINDINGS-REMEDIATION-PLAN.md / REMEDIATION-PLAN.md / REMEDIATION-HANDOFF.md / FALLBACK-DEBT.md / F-FUNNEL-AUDIT.md | remediation/debt (per-finding states vary) |
| HANDOVER.md / SESSION-HANDOFF.md | handovers |
| SESSION-4b579265-FIX-BRIEF.md / SESSION-45bbdd2b-PASS6.md / SESSION-a0be8977-PASS4.md | session analyses |
| MATRIX-SEX-SCENES.md | authored content |
| SITUATION-MODEL.md | operator-ruled 2026-12-09 (model doc) |
| ENCOUNTER-LESSONS.md | lessons |

---

## 2. d527-handoffs/ (10 files)

| File | State |
|---|---|
| 00-IMPLEMENTATION-ENTRY-GATE.md | REVIEW DELTA (C1–C6 reconciled) |
| 00-PHASE-0A-RESULTS.md | EXECUTED — RED proofs, tests only (combined 15F/6P/21T + retry-step timeout); no runtime/content/DB |
| 01-ENCOUNTER-IDENTITY-FRAME-AND-POLICY.md … 08-PROMPTS-MEMORY-SPEECH-AND-SHARED-PRIMITIVES.md (8 files) | PROPOSED — no implementation authorised; Phase 0B needs an explicit operator go. **Verified 2026-12-22** [code-grep]: zero matches for `D-527\|Phase 0B\|Phase 0C` across Drama domain / Web RP app / content pack — nothing implemented. Doc 08's code anchors confirmed verbatim: `ContractBuilder.cs:937` (husband-wardrobe fallback), `:366` (`ActFrames.ById("conceal") ?? frame`), `ActorMemoryBuilder.cs:71-76` (simplified first-slice skip), `WifeCharacterKnowledge.cs` exists. |

## 3. review/ (8 files)

AREA-1-PIPELINE-JOURNAL.md … AREA-8-ROLES-BUDGET.md — read-only conformance reviews (n/a).

## 4. evidence-d527/ (3 files)

README.md, generator/README.md, validation-results.md — evidence package for the D-527 second pass (n/a).

---

## 5. Correlation with the backlog (re-stamp appendix, 2026-12-11 → 2026-12-21)

**CORRECTED 2026-12-22 (code-verification pass):** the original claim "no contradictions found" was wrong. Six docs
claiming "not implemented" were verified as actually implemented in code (D-063, D-316/watcher-POV, D-440, D-283/
post-crossing, D-123 parts 1+3) and four more are partial (D-442, SCENE-FRAMING-DESIGN, ENCOUNTER-MODEL-ONE-PAGE,
SITUATION-MODEL-MIGRATION). See §1a/§1b annotations for the evidence. The re-stamp confirmations below remain valid.

| Doc claim | Re-stamp confirms |
|---|---|
| D-303–D-308 landed | ✅ 2026-12-11 re-stamp; D-318 filed; severity Q2/weights open |
| D-379 S1–S4 landed, not accepted | ✅ exact match — FAILED acceptance (`1e56d413`), correction landed, night owed |
| D-383/D-385/D-386 display slices | ✅ 2026-12-15 re-stamps; night owed |
| D-506 fixed, D-507 not approved | ✅ 2026-12-20 |
| D-500/D-501 implemented | ✅ addendum; acceptance = rebuild + reseed 1.9.171 + new session |
| D-443 complete (D-468), D-446 stages | ✅ D-467/D-468 re-stamps 2026-12-19 |
| D-437 + D-512 + D-525 | ✅ all three addenda landed (packs 1.9.141/1.9.172/1.9.178) |
| D-384 venue-fit not implemented | ✅ "PLAN, not approved, nothing implemented" |
| D-527 proposed, Phase 0A executed | ✅ "PROPOSED (NOT implementation-ready)"; 0A RED proofs 15F/6P/21T; 0B needs go |
| D-439–D-442 open | ✅ D-439 near-tie audit; DQ-12 rulings |
| D-526 | ✅ **reverted 2026-12-21** — any doc referencing the Occluded stance is stale |

## 6. Consolidated NOT-DONE list

### Code-landed but acceptance owed
- **D-379** — one fresh non-harness night (the biggest single owed proof).
- **~40 items D-382 → D-525** — "source + targeted tests landed; night/app acceptance owed"; the running app is
  behind packs 1.9.135 → 1.9.178 (rebuild + reseed + new session).
- **D-527 Phase 0B/0C** — needs explicit operator go.
- **Watcher fresh-night proof** — the register's 21 items.

### Open backlog items (no doc claims them done)
D-392 (garden lap/manual, no ruling) · D-398 (situational finish design) · D-399 (om.proposition ranking) ·
D-400 (watcher late-arrival, deferred; D-397 not final) · D-407 (speech-default audit + 342/340 overshoot) ·
D-411 (pounding position-memory) · D-420 (harness residuals) · D-426 (position-change transitions) ·
D-428 (support surface in staging) · D-448 (watcher/stop-clause gap) · D-462 · step-11 commit-path defect
(`707bef99`) · D-507 (not approved) · D-443 remainder (wife mirror, parity) · D-446 remainder (band-1 rendered
response, headless) · D-283 (crossing gate) · D-241/D-242 (full facade / situation model) ·
pre-existing test reds (ActFamilyHygiene mojibake, DeterministicVerifier private-target, SceneThread ×4,
AgentDirector ×2, PackMappingAudit ×2, `RetryStep_DrawsNewValues` hang, `char.becky speechProfile` fixture gap).

### Docs with no implementation at all
See §1b and §2 — the design/proposal set (D-439, D-441, D-514, D-384, D-527 handoffs, time system B–E,
playability, pressure-pacing, promise-to-scheduled, ARC-MODEL-V2, act-situation derivation, second-other-man,
theme/target/encounter-state-machine drafts).

**Removed from this list by the 2026-12-22 code-verification pass** (verified implemented or partial in code):
post-crossing (D-283), covert channel / watcher-POV (D-316), D-063 claim modes, D-440 gaze, D-123 parts 1+3,
D-442 slice 1, SCENE-FRAMING core concepts, ENCOUNTER-MODEL (EncounterPhase), SITUATION-MODEL-MIGRATION slices.

---

*Method note: states were read from each doc's own status lines (first 40 lines) and first lines; the backlog
correlation is from the HOLISTIC-STATE re-stamp appendix. The `**P#` marker lines in DRAMA-BACKLOG.md are NOT a
reliable state source — 201 of 208 items have no marker near their heading.*