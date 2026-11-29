# HOLISTIC STATE — 2026-11-29

**One entry point.** Everything else in this folder is evidence for a line below. If a fact here disagrees with an
older document, this page is newer and wins; the older document is still the evidence.

---

## 1. Where the system stands in one paragraph

The engine runs end to end: sessions, prose, extraction, facts, journals, the web app, 2,145 orchestrator/unit tests
green. The **act chain** — the sex-ladder the whole product depends on — is the one thing that has never worked
through a night: acts repeated, failed on the rung check, and after the latest work stopped advancing at all. The
cause of the "stops advancing" was found and fixed at the root (a duplicated code extraction returning a digit), and
a night is playing to prove it. Everything else — the husband's awareness, the theme variety, the length, the role
state — is downstream of that chain and is organised below.

---

## 2. What landed this week (code + content)

| change | what it does | where | status |
|---|---|---|---|
| **D-123 A — mechanics clause** | acts carry a structured `mechanics` (hands/body/sound/response/pacing/stop) composed into the clause | `Storylet.Mechanics`, `ContractBuilder.MechanicsClause` | landed, 29 acts carry it |
| **D-123 A — bodies block** | `BODIES IN THIS SCENE` from the character profile, in words | `CharacterBodyProjection`, `DramaPromptBuilder` | landed |
| **D-123 A — stop point** | `stop-at-act` / `finish-in-act`, `endsEncounter`, narrow verifier suppression | `ContractBuilder`, `DeterministicVerifier`, `StateCommitter` | landed |
| **D-122 1.1 — act ceiling** | the heat ceiling and style text now come from the act's own code, not the plan's band | `ActRungs.CeilingOf`, orchestrator | landed |
| **Register split** | style register from the code **family** (1x/2x/3x…), ceiling from the code number | `ActRegisters` | landed |
| **D-122 4 — rung earned** | a failed beat writes no `intimacy-step`; `CommitInput.Verified` | `StateCommitter` | landed |
| **D-122 5 — monotonic ladder** | next act is exactly the next code; a finish closes the scene; 1x opens it | `LadderPolicy`, `LadderGate` | landed, gate wired |
| **the gate's code (lead)** | `IntimacyCode` returned only the digit, so every act was denied "anchor 1c, expected 1d". Now delegates to `ActRungs.CodeOf` | `StoryletSelector` | **fixed 2026-11-29, tests 67/67** |
| **D-131 — first-time guard** | `not exists(fact('finish'))` on `fling.first-time` | content | landed |
| **D-132 — test debt** | retired ladder fixtures moved to `Tests/Fixtures/retired-storylets`, scoped quarantine list | tests | 2145 pass / 79 skipped |
| **D-133 — act bands** | truncated to 1..5 mechanically | content | placeholder, not authored |

## 3. What is in flight (do not assume it works)

1. **The acceptance night** — running now (`tools/acceptance-night.ps1 -Seed 51 -MaxSteps 40`, log
   `artifacts/analysis/acceptance-after-1d-fix.log`). It decides whether the act chain climbs. **Until it is read,
   the chain is unproven.**
2. **`lovers-before` effect** — the fact that stops `fling.first-time` repeating. Adding it crashes the harness before
   the journal opens; cause unknown; reverted. The fix must be captured from process stderr.
3. **D-137 — prompt voice** — the scene prompt prints every agent's state in a feminine voice under "HER STATE RIGHT
   NOW" (*"she is cold to it"* for Ken). Approved, not started.
4. **F-003 routes** — perception propensities that ignore perceptiveness/attentiveness; the scene render not seeing the
   genesis preset. Approved in principle, not started.
5. **D-136 — role-state parity** — the engine's live state channel is the wife's (539/108/122 storylets; 446 vs 62
   arousal writers). Large; decomposed into D-136a–d; not started.

## 4. The backlog, organised

**Closed and verified (do not re-open without new evidence):** D-004, D-021, D-022, D-025, D-027, D-028, D-030, D-033,
D-034, D-039, D-045, D-047, D-049, D-055, D-056, D-057, D-060, D-062, D-063, D-064, D-065, D-067, D-073, D-100,
D-114, D-116. **Withdrawn:** D-072, D-089, D-120. **Deferred:** D-075.

**P0 — the act chain and the state it depends on**

| id | item | state |
|---|---|---|
| D-122 | act beats fail and repeat: ceiling/advance/relocation/verifier | ceiling + register + rung + ladder landed; **relocation clause still fires in the right room; "advance" still in the style directive** |
| D-123 | act detail + bodies | A/B landed; **Part C (finishes) ruled: fallback + bodies sentence, no 12 rewrites** |
| D-121 | a finish must end the encounter | partly in (`endsEncounter`), act gate not |
| D-130 | a clause demands a witness nobody bound | open |
| D-131 | first-time fires twice | guard in; `lovers-before` blocked by the crash |
| D-083 | rung sequence no repeat/no skip | policy landed; night unproven |
| D-108 | theme ignites into an empty room | open |
| D-124 + D-090 | husband's stance flips with no transition | open (F-003 files the evidence) |
| D-117 | knowing confront on an oblivious husband | open |
| D-118 | consent fork lost after a spoken desire for both | open |
| D-119 | a character in the room not on the page | open |
| D-128 | acts play but write no `betrayal-act` | open |
| D-138 | `discovery.someone-notices` has no checks | open |
| D-137 | state printed in the wrong voice | open, approved |

**P0 — integrity**

| D-040 | failed beats are published (41 in three sessions) | open |
| D-042 | `world.arrival` always eligible | open |
| D-074 | heat ceiling from the plan rung (same as D-122 1.1) | fixed by the ceiling change; confirm on a night |
| D-132 | ladder test debt | 63/64, one red quarantined with a reason |

**P1 — quality, verify on new sessions:** D-005, D-006, D-009, D-023, D-038, D-050, D-051, D-061, D-076, D-079,
D-082, D-086, D-091, D-112, D-113, D-115, D-125, D-126, D-127, D-129, D-133, D-136.

**P2/P3 — features or later:** D-008, D-012, D-013, D-014, D-020, D-031, D-037, D-043, D-058, D-060, D-066, D-069,
D-073, D-081, D-088, D-101–D-107 (implementer's own rows).

**Needs a night (test matrix):** `NEEDS-A-NIGHT-MATRIX.md` — 16 rows, 7 proven, 8 inconclusive (condition gaps), 1
blocked by D-129. Rows 3/10/13/16 must re-run after the act-chain build.

**Housekeeping:** the backlog now contains ~10 duplicate/obsolete rows (D-059, D-068, D-070, D-071, D-076–D-079 appear
twice; D-003 is re-scoped as not-a-defect). Archive them on the next pass so the open count is real.

## 5. Document map (what to read, in what order)

| document | role |
|---|---|
| **HOLISTIC-STATE-2026-11-29.md** (this) | the entry point; status, priorities, plan |
| `DRAMA-BACKLOG.md` | the item ledger; every item has evidence and a section |
| `NEEDS-A-NIGHT-MATRIX.md` | the 16 things that can only be proven by a night |
| `D122-ACT-CHAIN-HANDOFF.md`, `D123-ACTS-HANDOFF.md` | the two recent implementation briefs (what was asked and why) |
| `F-003-preset-rendering.md`, `F-014-role-state-asymmetry.md` | the two new analyses: husband preset/noticing; wife-only state |
| `SESSION-45bbdd2b-PASS6.md`, `SESSION-a0be8977-PASS4.md` | beat-by-beat prose analysis of two nights; the source of many items |
| `THEME-MODEL.md`, `OM-FAMILY-DESIGN.md`, `TIME-SYSTEM-DESIGN.md` | design references |
| `D064-AFFECT-EROSION-HANDOFF.md`, `D063-*` | the affect and claim-modes designs |
| `VERIFICATION-LOG.md` | the log of every verification (long; search by item) |
| `ISSUES.md` | the older drift ledger; superseded by the backlog for items, still useful for the 2026-11-08 genesis/themes history |
| `REMEDIATION-PLAN.md` | historical programme plan; superseded by this page |

## 6. The validation plan for the new sessions

**Per session, in this order — and only this order, because each step depends on the one above:**

1. **Does the act chain climb?** Read the `intimacy-step` codes in beat order. Pass = strictly increasing, no repeat,
   no backwards step, within a scene. Fail = the same code twice, or a lower code after a higher one.
2. **Does a beat pass on the first attempt?** Read `VerificationJson.attempts`. Pass = one attempt with `pass=true` for
   act beats. Fail = 3–4 attempts or `pass=false` published.
3. **Does the prose deliver the act?** Read one act beat's prose against its code and the register: is the act named
   and performed, with the bodies from the profile (*"long and thick… both hands and still not cover it"*)?
4. **Does a finish end the encounter?** After a `finish`, no act until a new scene-open; the aftermath is next.
5. **Is the husband a person?** His state exists in the prompt (his own arousal/tension, not hers); his stance does not
   flip without a beat; he does not "forget" what he saw.
6. **Are the themes varied?** Two themes ignite in a night, not one; a display uses the other man as the audience.
7. **Is the prose the right length?** Within the tempo band, and the band is printed in the prompt.

**What to record per session:** the id, the beat table (act → code → attempts → pass), the rung sequence, the themes
ignited, and the three worst prose lines. That becomes the next verification log entry.

## 7. The plan after the commit

**Wave 1 — prove the chain (this week).**
1. Read the running night. If the chain climbs: D-122/D-083/D-074 are proven; close them.
2. If it fails: the failure names an act code; trace the gate's input (the extraction is now single-sourced).
3. Land **D-121** (finish closes the encounter) and **D-130** (witness clause only when bound).
4. Capture the `lovers-before` crash from process stderr, then land **D-131**.

**Wave 2 — make the people real.**
5. **D-137** (prompt voice/attribution), then **F-003 routes 1–2** (perception propensities from perceptiveness +
   attentiveness; falls-flat explains away in the preset's voice).
6. **D-124 + D-090** (stance as state) and **D-117** (gate the knowing confront).
7. **D-118** (consent fork), **D-119** (present character on the page), **D-128** (betrayal-act facts), **D-138**
   (discovery needs a check).

**Wave 3 — the quality pass.**
8. **D-050** (identical openings), **D-038** (`"the next room"`), **D-061** (takes-no-part false positive), **D-091**
   (phrase false positive), **D-126** (arousal pinned at 100), **D-113** (length band printed), **D-125** (cast the
   watcher), **D-127** (background POV).
9. **D-136a** (state writes in the 41 acts/finishes), then **D-136c** (affect parity), then D-136b/d.
10. Re-run the needs-a-night matrix rows 1/3/5/10/12/13 on the fixed build; close or itemise each.

**Wave 4 — hygiene.** Archive the duplicate rows, keep D-132's quarantine shrinking, and re-read this page each week.

---

## 8. The honest risks

- **The chain may still not climb** after the gate fix — the night will say. The next suspect is the *anchor* (a scene
  whose recorded code is stale) or an act's eligibility (a 1x act may not be eligible in the room).
- **`lovers-before` has an unexplained crash** — until it is understood, `first-time` can repeat.
- **The act prose may read tame** after the ceiling clamp (D-123's caveat): the register split mitigates it; a night
  decides.
- **The state asymmetry (D-136) is the deepest item** — until it lands, the husband is described, not alive.
