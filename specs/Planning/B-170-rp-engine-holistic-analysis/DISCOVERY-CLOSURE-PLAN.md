# DISCOVERY CLOSURE PLAN — the D-302 cluster remainder (2026-12-13)

**Scope.** The continuity and act-grounded discovery cluster (D-302's items D-303–D-308) is LANDED in the working tree
as of the 2026-12-11 re-stamp — verified against the code on 2026-12-13, not taken from the ledger. This plan covers
only what remains to CLOSE the cluster: one unbuilt implementation (the near-catch geometry check D-306 deferred to
D-307's placement), two operator-ruling packets (the severity Q2; the three proposals awaiting registration), and the
cluster's owed night acceptance. It is ONE feature unit: rule → implement → one acceptance night.

**Baseline.** The current working tree (NOT HEAD — the whole Drama landing is uncommitted on top of `e39ec408`), pack
`drama-core@1.9.125` (878 entries). Report-only note: nothing here commits or restores; the uncommitted state is
flagged to the operator separately.

---

## 0. The verified state of the landed six (evidence per item, code read 2026-12-13)

| item | landed evidence `[code]` | acceptance owed |
|---|---|---|
| D-303 | `SceneOpeningPolicy.ContinuesFromPreviousPage` (Domain `Director/SceneOpeningPolicy.cs`) is the opening predicate, called from `DramaStepOrchestrator.BuildScenePrompt` (~line 2965); `IsEncounterAct` keeps only the interaction-history exception (~line 3596) | a session where a non-act beat in an open scene opens mid-moment; a cut still establishes |
| D-304 | `content/drama/Storylet/discovery.near-catch.md`: gate = `act-in-progress` OR `beats_since(sexual-contact) < beats_since(scene-open)` + the four knowledge exclusions; `FactType/near-discovery.md`: `what` required, effects on `b` (selfRegard −2, conscience −1, libido +1, thrill +2) | a night where the near-catch plays only with an act/contact, writes `what`, moves her |
| D-305 | `FactType/discovered.md`: `what` required:true, "the find of the pair is `found-out`/`watched`"; `Storylet/husband.look-for-wife.md` names the find and forbids the confrontation; `FactType/husband-stance.md` rejects a neutral line | a night where the find writes `found-out`/`watched`, no `discovered`, no neutral-line `confronts` |
| D-306 | the near-catch mustNot "him inside the room with them" (content); `StoryletSelector.ApplyNearCatchAdjacency` (~line 4118), `NearCatchAdjacencyInterestBonus = 1.25` (~line 927) | a night where the near-catch is preferred when the husband is adjacent and never inside the room |
| D-307 | `Application/RolePlay/Drama/IDramaVerifierClient.cs` lines 44–54: `VerifierRequest.PreviousPage`/`Placement`/`OpenAct`; `Infrastructure .../VerifierPromptTemplate.cs` lines 159–161 render them; `VerifierOutputParserTests` (D-307 comment, line 50) proves the `Continue:`-prefix promotion | zero committed rewinds; ≥1 journaled continuity miss fixed on repair |
| D-308 | `Web .../Editors/DramaKindDescriptors.cs` lines 412–426: thirteen `perClass` fields incl. `Staging`, `Continuity` | the editor round-trip saves all thirteen keys (covered by the landed descriptor test) |

The ledger's own record of the landing (packs `1.9.109`–`1.9.111`, the test counts 83/83, 40/40, 72/72, 7/7) is in the
archive sections D-303–D-306/D-308 and the live D-307 section — that record is NOT re-proven here; the table above is
this plan's own read.

---

## 1. R1 — `CheckNearCatchGeometry` (code; the one unbuilt piece)

**Root cause.** D-306's hard page check was explicitly deferred: "the engine records a location, not a vantage, so a
verifier cannot yet say which door he stood at. When D-307 lands, `CheckNearCatchGeometry` can compare the page's
staged place with the pair's and report" `[code, DRAMA-BACKLOG-ARCHIVE-2026-Q4.md §D-306]`. D-307 increment 2 has since
landed the placement (`VerifierRequest.Placement`, `OpenAct`), so the blocker is gone — and the check does not exist:
no `CheckNearCatchGeometry` symbol in any `.cs` `[code, grep]`. Today the near-catch's room mustNot is judged only by
the generic lexical must-not term check (`MustNotTermCheck=true`, the every-content-word rule), which misses paraphrase
("he walked in on them" shares no content word with "him inside the room with them" beyond `him`/`room`).

**Design (proposed — needs the operator's confirmation of D1–D3 below).** A scene-level deterministic check in
`DeterministicVerifier.Verify`, in the scene pass right after `CheckFacadeSightline`, following the D-315
`DiscoveryProse` curated-vocabulary precedent (`Verification/DiscoveryProse.cs`):

1. **Trigger.** The beat's storylet id equals `StoryletSelector.NearCatchId` (`"discovery.near-catch"`). The
   deterministic request does not carry the storylet id today, so `DeterministicVerifyRequest` gains one appended
   optional field `StoryletId` (the record's standing convention: "Appended, never inserted"; null keeps the check
   silent exactly as `Brief`/`DepartureLocationIds` do — no legacy caller changes).
2. **Evidence.** The scene's public text. IN-ROOM staging (a violation): "walked in on them", "stepped inside the
   room", "inside the room with them", "in the room with them", "crossed the threshold", "he entered the room", "he
   shut the door behind him". AT-THE-THRESHOLD staging (legitimate, the contract's own shape): "at the door", "the
   doorway", "the latch", "the handle", "the hall", "one room away", "the corridor", "stopped outside". The vocabulary
   is conservative: a hit requires the in-room phrase joined to the scene's husband reference; a phrase the contract's
   mustNot would already catch lexically is unchanged (the check adds the paraphrase coverage, it does not duplicate
   the term check).
3. **Violation.** `VerificationClass.Continuity` — consistent with the two existing place checks (`locationDrift` D-313,
   `facadeInPlainSight` D-239 both chose `Continuity`) — with a new kind `VerificationKinds.NearCatchGeometry`
   ("nearCatchGeometry", appended to `All` in the fixed order). Class alternative rejected for now: `Staging` is the
   staged body/act clause's class; the room position is a place-continuity question like its two precedents.
4. **Guard, no fallbacks.** The check reads only configured/plan data: the storylet id (plan), the scene text (render),
   the vocabulary (code constants next to `DiscoveryProse`'s). If `request.Presence` carries no husband entry the
   evidence line omits his recorded place — it does NOT skip the prose judgement (the vocabulary is self-sufficient)
   and it does NOT substitute a default place. If the husband's recorded place equals the pair's `SceneLocationId` on a
   near-catch beat (the selection gate required `not together(husband, wife)`), the violation's message says so
   explicitly rather than silently passing: that state gap is the selection gate's business, not a silent skip.
5. **Severity.** `Continuity` is already `RejectStep` in `content/drama/VerifierPolicy/verifier.default.md`, so a hit
   triggers the repair loop (bounded by `maxRepairs: 2`), never a shipped page. This is hard-from-the-start; the Q2
   ruling (R2) may instead put the first night's findings in an advisory window — the operator decides once for both
   new findings (see R2 option B).

**Files.**
- `DreamGenClone.Domain/RolePlay/Drama/Verification/DeterministicVerifier.cs` — the appended `StoryletId` field; the new
  `CheckNearCatchGeometry` private method; the call in the scene pass after `CheckFacadeSightline` (~line 308).
- `DreamGenClone.Domain/RolePlay/Drama/Verification/VerificationRecord.cs` — the `NearCatchGeometry` kind const,
  appended to `All`.
- `DreamGenClone.Domain/RolePlay/Drama/Verification/NearCatchGeometry.cs` (new, or folded into `DiscoveryProse.cs`) —
  the phrase table, next to the `DiscoveryProse` precedent.
- `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/RepairLoop.cs` (~line 340, the only production
  construction site `[code, grep]`) — thread `request.Plan.StoryletId`.

**Tests (targeted only).** `DeterministicVerifierTests` or a new `NearCatchGeometryTests`:
`TheNearCatch_ThatStagesTheHusbandInsideTheRoom_IsAContinuityViolation`;
`TheNearCatch_AtTheDoorOrTheHall_IsNotAViolation`;
`ANearCatchPhrase_InAnyOtherBeat_IsSilent` (no `StoryletId` / another id);
`TheRecordedPlace_NeverSubstitutesForTheProse` (no presence → the prose still judges). Plus the existing
verifier/fixture batch stays green (the appended field keeps every positional caller's meaning).

**Blast radius.** One optional request field; one scene-level check that only the near-catch beats can trigger; no
selection, gate, contract or pack change; the repair path already exists. Risk: false positives on legitimate prose —
bounded by the conservative vocabulary and, if the operator prefers, by one advisory night (R2 option B).

**Design decisions — RULED (operator, 2026-12-13, recorded in `DECISIONS.md`).**
- **D1** the class: **`Continuity`** (joins `locationDrift`/`facadeInPlainSight`; no policy change).
- **D2** the severity: **hard from the start** (`Continuity` is already `RejectStep` in the default policy; no advisory
  window for the geometry check or the rewind promotion — this also resolves the Q2 open, §2 option A).
- **D3** the phrase table lives **in code** next to `DiscoveryProse` (the storylet's mustNot stays the content
  authority).

**Doc updates in the same pass (code change = design doc change).** The new ledger item D-364 (filed with this plan)
carries the landed record; the D-307 section's Open line loses the geometry deferral; the D-306 archive section is
closed history and stays as filed.

---

## 2. R2 — the severity Q2 packet (operator ruling; no code)

**The open decision.** The rewind/place-drift findings' severity: hard now vs one advisory night first. Current state
`[code]`: `locationDrift` emits `Continuity` (was `Presence`) since D-313/D-312, and the default policy's
`perClass.Continuity = "RejectStep"` repairs it (`content/drama/VerifierPolicy/verifier.default.md`); the D-307
increment-2 `Continue:`-prefix promotion routes a missed continuation clause to `Continuity` → repair as well. Both are
already hard; the ledger still lists Q2 as open (the D-307 section's own landed notes and its Open line are the
authoritative text).

**The evidence.** Session `10ce57e1` step 15 (pack `1.9.106`): the drift shipped under `Presence`/`AcceptWithDeviation`
and the page rewound — that night is the recorded reason the promotion and the repairability exist `[journal,
DRAMA-BACKLOG.md §D-307]`. Against advisory-first: a shipped rewind is the observed defect; the repair message re-sends
the original prompt, so a caught rewind is repaired at bounded cost (≤2 re-renders). For advisory-first: the model
verifier's prose-detected findings can false-positive (the D-315 wardrobe false positive, `watch.pretend` step 24, was
one — fixed by a filter, not by severity) `[journal, DRAMA-BACKLOG.md §D-315 item 10b]`.

**Options.**
- **A (RULED, 2026-12-13): keep hard.** Nothing changes; the acceptance night (R4) measures the false-positive rate on real
  prose; if the night shows FPs, they are fixed as filters (the D-315 precedent), not by severity.
- **B: one advisory night.** *Not chosen.*

**Where the ruling is recorded.** `DECISIONS.md` (append-only, new entry; mark the old Q2 open as resolved), the D-307
section, and the R1/R4 acceptance lines. No pack change under A; under B, the temporary mechanism must be named and
reverted in the same pass that promotes it — no hidden permanent branch.

---

## 3. R3 — the proposals awaiting the operator's registration (no code)

These are live values the ledger records as proposals `[code]`; **the operator confirmed them as the ruling
(2026-12-13, recorded in `DECISIONS.md`)**. Nothing changes; the values below are the decision.

| proposal | current value and where it lives | open question |
|---|---|---|
| the near-catch magnitudes | `FactType/near-discovery.md` effects on `b`: selfRegard −2, conscience −1, libido +1, thrill +2 (`thrill +2` is the proposal) | are the numbers the ruling? |
| the `what` register | the near-catch writes `what: 'the act'`; `discovered`'s register ("alone with him", "his hand at her dress") is the content author's | is `the act` the register? |
| the adjacency weight | `StoryletSelector.NearCatchAdjacencyInterestBonus = 1.25` (a code constant, ~line 927) | is 1.25 the ruling? (and, if it is ever tuned, whether it moves to UI-backed persisted config — flagged, not decided here) |

The ledger's open list also names "the anticipation/rebuff/adjacency weights" as one cluster; this plan registers the
adjacency weight only — the anticipation/rebuff weights belong to their own item and are not re-opened here.

---

## 4. R4 — the cluster's one-night acceptance (owed; the operator's app session is the acceptance)

**Order.** Preferred: rule Q2 (R2) → implement R1 under the ruled severity → republish → ONE acceptance night covering
the whole cluster. The acceptance may not run before R1 unless the operator splits the night (then R1 gets its own
later night; say so in the log).

**The night checklist** (journal evidence per item; query with the DbQuery tool; the session id, the steps and the
verbatim observation are the record):

1. **D-303** — a non-act beat inside an open scene at the same place opens mid-moment (the step-12 rewind shape cannot
   recur), and a cut/arrival still establishes or stages the walk. Evidence: the prompt's opening-rule lines
   (continuation vs establishing) on those steps.
2. **D-304** — the near-catch is eligible only with `act-in-progress` or a contact fresher than the scene-open; it
   writes `near-discovery {what}` with the effects on her (`selfRegard/conscience/libido/thrill`), and it never follows
   a find. Evidence: the eligibility JSON (`failedClauses`), the committed fact.
3. **D-305** — the find writes `found-out`/`watched`, never `discovered` from a witnessed scene; `discovered` carries
   `what`; no `husband-stance {confronts}` from a neutral line. Evidence: the extraction facts.
4. **D-306 + R1** — the near-catch is preferred when the husband is one room away (the selection journal shows the
   adjacency bonus), the page never puts him inside the room (the mustNot holds; under option A an R1 hit is repaired,
   not shipped), and no `locationDrift` commits.
5. **D-307** — zero committed rewinds; at least one journaled continuity miss that the repair fixed (proving the check
   is not a no-op).

**Known concurrent reds to report separately (not this cluster's).** The `modifier-live` pinned-catalog fixture drift
(the `FirstRunTests`/`SceneContinuityTests`/`PrologueTests` harness runs) — filed as concurrent in the D-303 landed
note; the pre-existing selector/`ConcurrentArenasTests` reds recorded in the D-315/D-363 landed notes.

**Harness note.** The SessionHarness is opt-in: only on the operator's explicit ask, exactly one session (`--runs 1`).
The operator's own app session is the acceptance.

---

## 5. Execution order and the confirmation gates

1. **Done (2026-12-13):** the plan filed; D-364 opened; **all four decisions ruled** (D1 `Continuity`, D2 hard-now, D3
   code, R3 confirmed — recorded in `DECISIONS.md` and in §1–§3 above).
2. **The only remaining gate: the operator's explicit start** (2026-12-13: *not yet*). "Go ahead" executes R1 to
   completion in one run: code + tests + the doc updates in §1 + the D-364 landed record.
3. **Republish** (the operator's own app; `helpers/publish-and-run.ps1` when asked) and the **one acceptance night** (R4).
4. **The log in the same pass:** D-364's landed record, the D-307 Open line, the HOLISTIC re-stamp if the night
   contradicts anything.

**Out of scope.** The `modifier-live` fixture drift; the anticipation/rebuff weights; the watcher-path Phase 6 open stag
(D-315); anything that commits or reverts the uncommitted working tree.
