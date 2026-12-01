# CHARACTER-DRIVEN OUTCOMES — the all-cast program plan

| Field | Value |
|---|---|
| Status | **plan of record, accepted by the operator 2026-11-29** (goal §1 + decision protocol §2 adopted); DQ-1/2/3/5/6 **ruled 2026-11-29** (O-CD-4..O-CD-8) — only DQ-4 remains open, and its current ruling stands |
| Authority | Directs WHAT is built next and HOW agents propose it. Does not amend ARCHITECTURE-V2 (accepted, unchanged) or any invariant; it expands HOLISTIC-STATE Wave 2 ("make the people real") into the all-cast program. |
| Operator direction | 2026-11-29 conversation: goal text §1, decision protocol §2 (O-CD-1..O-CD-3 in §5). |
| Discovery | Wired through `AGENTS.md` (job row + documents table), `.github/instructions/drama-engine.instructions.md` (§ at end), and `HOLISTIC-STATE-2026-11-29.md` §5/§7. |
| Maintenance | §6. Amend only by operator ruling, recorded in §5's RULING LOG. |

---

## 1. The goal (the operator's words, 2026-11-29)

> "Sessions are determined by the characters' stats and each character is a full actor on its own. Sessions should
> generate different outcomes based on minor variations in the characters — the more the variation in the character,
> the more the story session will be different."

> "I have provided the specs and the expected outcomes. I should only need to intervene to make choices: the agent
> presents the options, pros and cons, so I can make an informed choice. I do not know the inner details of the
> system, only what I want as an outcome."

This restates the founding intent the binding documents already carry: the B-170 epic README's operator goal
(*"runs are varied and surprising even with identical inputs"* — retrievable via
`git show 2d692335:specs/Planning/B-170-rp-engine-holistic-analysis/README.md`) and its Part 4 nine dislikes;
B-193 README §1 (*"every character is an actor"*; *"this is where the different outcomes come from"*);
ARCHITECTURE-V2 §4's dislikes→mechanisms table; and D-064's recorded goal (*"different characters should behave
differently based on their stats"*). **No new architecture is required.** This program closes the gap between that
intent and the build.

## 2. The decision protocol (BINDING on every agent doing this work)

1. **The operator decides; agents propose.** Every design choice inside this program is presented to the operator
   as options with pros/cons and a recommendation, written in **outcome language** (what changes in the nights),
   not implementation language. Never decide a design direction for the operator; never pick a value and call it
   done (AGENTS.md "No guessing").
2. **Check §5 first.** Before asking anything, read the RULING LOG; never re-present a ruled question. When the
   operator rules, record it in the RULING LOG (date + choice + one-line consequence) in the same pass.
3. **The first session of any step opens with the queue.** Present the open DECISION QUEUE items relevant to the
   step, take the rulings, then execute the ruled plan end-to-end — the approved plan is the approval unit; stop
   only for a scope change, a destructive mutation the plan does not cover, or a blocker.
4. **Calibration before structure** (RULED, O-CD-4 — in force): any proposal that adds a beat-shaping rule — a
   reservation, a budget, a monotonic command, a forced beat class — must name the **measured defect** it fixes
   (session id), show **why character calibration cannot hold that line instead**, and cite the divergence tests
   (Phase B) as proof it does not flatten profile-driven variety.
5. **Evidence, always.** Every claim cites a session id, test name, or file line. The drama-engine working protocol
   (P1–P9 in `.github/instructions/drama-engine.instructions.md`) applies to all of this program.
6. **Every step ends green and re-stamped.** Tests pass; the step's line in §4, the HOLISTIC-STATE page, and the
   backlog item are updated **in the same pass**. New items take the next free D-number; never renumber.

## 3. Where the system stands against the goal (2026-11-29, evidence)

| finding | evidence |
|---|---|
| The skeleton honors the goal and is proven: salience is per-agent stat-driven CEL; same seed replays identically; different seeds diverge; two wife profiles diverge by beat 2 | `ProfileDrivenDivergenceTests` (green, re-run 2026-11-29), `NoScriptChecksTests` NS5/NS6 |
| The wife is the only full actor: 446 arousal writers for her vs 62 (other man) and 2 (husband sex.*); every agent's mood rendered in her feminine voice | `F-014-role-state-asymmetry.md` probes; D-136 splits; D-137 open |
| The husband's noticing is decided by seeded checks that do not read his stats ("the preset said aware; the check said does-not-notice"); stance flips unmarked | `F-003-preset-rendering.md`; D-124/D-090/D-117 open |
| Mid-scene act choice is rule-decided, not people-decided: the next act is exactly the next code; every 3rd beat mandates an escalation class | `LadderPolicy` (D-122/D-139); `StoryletSelector.EscalationReservationEveryBeats` |
| Divergence is carried by check branches, not selection; no test measures that bigger stat deltas produce bigger story deltas | `ProfileDrivenDivergenceTests`' own caveat; no dose–response test exists |
| The pair "click" is compressed: 63.5% of 200 seeds dealt a weak hand; High attraction unreachable (best 44.62/100) | `GEN-W02-DEAD-HAND-MEASUREMENT.md` |
| The other man is half-wired: 10 `om.*` presets + 15 origin types seeded + pursuit partially read, but **zero storylets read origin**; entanglement has no dimension and no readers; discretion has no leak beats | greps 2026-11-29; `OM-FAMILY-DESIGN.md` |
| Identical openings across replays | ruled BY DESIGN 2026-11-29 (`F-012`); reopenable as an explicit request (DQ-4) |

## 4. The program (phases, steps, acceptance)

Lanes: **W** wife · **H** husband · **OM** other man · **+1** second other man. Every ⚙️ step is agent work with a
plan + operator go-ahead (the repo's RP-engine change gate); each ends tests-green and re-stamped (rule 6).

### Phase A — rulings (operator only; see the DECISION QUEUE, §5)

A1 = DQ-1 (repair rule — RULED, O-CD-4) · A2 = DQ-2 (freeze — RULED, O-CD-5) · A3 = instruments scheduled P0 (in force).

### Phase B — instruments (one session; tests + read-only audits; no behavior changes)

- **B1 ⚙️ W dose–response test** — extend `ProfileDrivenDivergenceTests`: three profiles ordered by stat distance
  assert monotonically growing divergence, **plus a mid-scene variant** (the funnels' territory, which no test
  currently covers). Acceptance: red/green baseline recorded.
- **B2 ⚙️ H divergence test** — `husband.oblivious` vs `husband.observer`, same seed, assert *noticing outcomes*
  diverge. Expected red today; it is F-003's acceptance bar.
- **B3 ⚙️ OM divergence test** — `om.nice-guy` vs `om.dominant`, same seed, assert the beats **he initiates**
  diverge. Partial-green today; the reds name his wiring gaps.
- **B4 ⚙️ OM wiring audit** (read-only) — one table: for origin, entanglement, discretion, pursuit, persistence —
  which storylets read each. Scopes C5.
- **B5 ⚙️ +1 casting check** (read-only) — can a scenario cast `other2` today (the pool rule and rival/compete beats
  exist); does genesis draw a second man's preset/origin/click independently. Scopes Phase E.
- **B6 ⚙️ divergence column in the night protocol** — `NEEDS-A-NIGHT-MATRIX.md` + HOLISTIC-STATE §6: every
  acceptance night runs twice, one preset flip. Apply first to the in-flight D-142 night.

### Phase C — parity wave (H and OM may run as parallel sessions; C1 → C2 → C3 ordered)

- **C1 ⚙️ D-137** — mood lines per agent, that agent's voice, named. Unblocks C2–C5.
- **C2 ⚙️ F-003 routes 1–2 (H)** — perception propensities read perceptiveness/attentiveness; the preset reaches the
  render. Acceptance: **B2 goes green.**
- **C3 ⚙️ D-124 + D-090 (H)** — stance as monotonic state, no unmarked flips.
- **C4 ⚙️ D-136a (H+OM)** — state writers for both in the 29 acts / 12 finishes. Acceptance: the F-014 writer-count
  probe shows 446/62/2 collapsing toward parity.
- **C5 ⚙️ OM wiring (D-136b scope, from B4)** — origin effects as catalog CEL on the 15 existing entries with
  storylet readers (a best friend and a random man are different nights); an entanglement dimension + expression
  beats (asks for more, possessive, pushes to take her away) feeding the arc basins that already exist;
  discretion/brag leak beats through the background cast; `om.*` family breadth per `OM-FAMILY-DESIGN.md`.
  Acceptance: **B3 fully green; an origin flip changes the night.**
- **C6 ⚙️ D-136c → D-136b/d** — affect parity, his arcs, the CEL surface.

### Phase D — calibration (parallel with C; content-only, never collides)

- **D1 ⚙️ GEN-W02 (RULED, O-CD-6 — raise the distribution)** — recalibrate attraction/compatibility amounts; **both dyad directions stay separate
  readable dials** (his→hers and hers→his; the 46 asymmetric seeds are a playable story shape, not a warning to
  hide). Acceptance: the 200-seed measurement re-run — High band reachable, weak-hand rate collapsed.

### Phase E — the second other man (+1) (RULED, O-CD-7 — enabled once C1–C4 land)

- **E1 ⚙️ casting + genesis enablement (from B5)** — a scenario declares two other men; genesis draws each man's
  preset, origin, and click independently, and both dyads with her separately.
- **E2 ⚙️ rivalry dyad content** — widen `rival.*`/`compete.*`: the two men interact **independent of her** (status
  games, one-upping, tacit awareness); two different `om.*` presets must produce two different triangles.
- **E3 ⚙️ group-scene parity** — `group.*` beats name the acting pair (D-142 §9 already specifies this) and read
  each man's own stats.
- **E4 ⚙️ the +1 divergence test** — same seed, one other man vs two: the night diverges; flip the second man's
  preset: his initiated beats diverge. **Capstone: adding a person must change the world.**

### Phase F — funnel audit (RULED, O-CD-8 — all six, trial-gated; parallel; selector-side; one at a time)

- **F1 ⚙️** for each funnel — escalation reservation → ladder's "exactly the next code" (keep the no-repeat/
  no-backwards half) → theme act reservation → thread pricing → scene bands → D-142 budgets after its night lands:
  a mini-spec naming the **original measured defect**, re-run that night with the funnel softened, and **keep the
  funnel only if the defect returns**. Never remove by fiat (P8 — each removal is a design change with its own
  measured night).

### Phase G — the proof nights (after C2–C5, D1, E1–E3)

- **G1 ⚙️ the four-flip acceptance night** — one base night, four reruns, each flipping exactly one thing:
  **W** preset (the trajectory must move) · **H** preset (the drama/knowledge must move) · **OM** preset (the
  stakes and the ending must move) · **+1** (the topology itself must move). Record all four divergence columns in
  `VERIFICATION-LOG.md` + HOLISTIC-STATE. **This table is the program's completion criterion**: one scenario,
  four different worlds, each true to its people.

## 5. DECISION QUEUE and RULING LOG

### RULING LOG (decided — binds all agents; never re-ask)

| id | date | ruling |
|---|---|---|
| O-CD-1 | 2026-11-29 | The goal text in §1 is the operator's direction for this program. |
| O-CD-2 | 2026-11-29 | Decision protocol adopted: agents propose options with pros/cons in outcome language; the operator chooses; rulings bind and are recorded here. |
| O-CD-3 | 2026-11-29 | This plan is the path of record for cast parity and variety; discoverability wired (AGENTS.md, drama-engine instructions, HOLISTIC-STATE). |
| O-CD-4 | 2026-11-29 | **DQ-1 ruled: binding calibration-first gate.** Any beat-shaping rule proposal must name its measured defect, show why character calibration cannot hold the line, and cite the divergence tests. Protocol rule 4 is in force. |
| O-CD-5 | 2026-11-29 | **DQ-2 ruled: hard wife-first freeze** until Phase C's parity items land; act-chain defect fixes exempt. |
| O-CD-6 | 2026-11-29 | **DQ-3 ruled: raise the attraction distribution** (GEN-W02 option d). D1 is approved as a content recalibration: pack version bump and genesis-test re-baselining in the same pass. |
| O-CD-7 | 2026-11-29 | **DQ-5 ruled: enable the second other man as Phase E once C1–C4 land.** |
| O-CD-8 | 2026-11-29 | **DQ-6 ruled: audit all six funnels, trial-gated** — each keeps its job only if its original measured defect returns without it. |

### DECISION QUEUE (ruled 2026-11-29 except DQ-4; the options and pros/cons below are the record of what was chosen)

**DQ-1 — the repair rule. RULED 2026-11-29 (O-CD-4): binding calibration-first gate.** *Outcome: when a night misbehaves, may the engine keep adding beat-shaping rules, or
must character calibration be tried first?* **(a) Binding calibration-first gate** [recommended] — pros: stops the
one drift pattern that quietly recreated "similar endings" inside scenes; cost: one extra spec pass when a funnel is
genuinely needed. (b) Advisory guidance only — flexible, but the drift habit continues. (c) No rule.

**DQ-2 — the wife-first freeze. RULED 2026-11-29 (O-CD-5): hard freeze until Phase C's parity items land; act-chain defect fixes exempt.** *Outcome: may new wife-only enhancements land before the husband/other-man
catch-up work closes?* **(a) Hard freeze until Phase C's parity items land; act-chain defect fixes exempt**
[recommended] — forces sequencing; the wife keeps every fix she needs to stay working. (b) Soft priority only —
history shows new wife polish wins scheduling fights.

**DQ-3 — the click calibration (GEN-W02). RULED 2026-11-29 (O-CD-6): raise the attraction distribution.** *Outcome: how often is a night dealt a pair that actually wants each
other?* (a) Leave as-is — 63.5% of seeds get a weak hand. (b) Fix the warning's scope only — cosmetic. (c)
Guarantee at least one mid-band pair via a repair draw — changes determinism/provenance rules. **(d) Raise the
attraction distribution (content recalibration)** [recommended] — the only option that makes strong click
reachable; costs a pack version bump and re-baselining the genesis tests.

**DQ-4 — opening freshness (F-012).** *Outcome: should replays of one scenario open with different scenery?* The
current ruling stands (identical **by design**, 2026-11-29 — replay determinism). Reopen as a seeded
prologue-rails design item after this program if variety still feels low. [recommended: keep for now.]

**DQ-5 — the second other man (+1). RULED 2026-11-29 (O-CD-7): enable as Phase E once C1–C4 land.** *Outcome: can a scenario field two rival other men?* **(a) Enable as Phase E
once C1–C4 land** [recommended] — the biggest new story shape; content cost is real but bounded by the existing
pool machinery and rival/compete beats. (b) Defer until single-man parity is fully proven — lower risk, delays the
unlimited-cast goal. (c) Out of scope for now.

**DQ-6 — funnel audit scope. RULED 2026-11-29 (O-CD-8): all six, trial-gated.** *Outcome: which beat-shaping rules get re-tested against character calibration?*
**(a) All six, trial-gated** [recommended] — each keeps its job only if its original defect returns without it.
(b) Only the two strongest suspects (escalation reservation; ladder's exact-next-code). (c) None until parity
lands.

## 6. The session protocol (BINDING — how work is logged and resumed)

**START — every session, before touching anything:**
1. Read `AGENTS.md`, then the newest `HOLISTIC-STATE-*.md` (§1–§3: what stands; what is in flight and therefore
   unproven).
2. For any cast-parity/variety work, read this plan in order: **§5 RULING LOG** (what is decided — never re-ask a
   ruled question), then the **tail of §7 SESSION LOG** (where the last session stopped), then the §4 step lines.
3. Do not trust an unproven claim from the last session's log: verify the evidence it cites (test name, night id,
   file line) before building on it. The night beats the page; the journal beats the memory.

**END — in the same pass, before reporting anything done:**
1. Append the session's entry to §7 SESSION LOG. **Not logged = not done** — no step is complete without its
   entry, and no claim in a report may exceed what the entry evidences.
2. Mark the landed step lines in §4 (`— landed <date>`).
3. Re-stamp HOLISTIC-STATE in the same pass: §2 (what landed), §3 (what is in flight / unproven), §4 (the item).
4. Update the touched `DRAMA-BACKLOG.md` items; new work items take the next free D-numbers, never renumber.
5. A session that stops **mid-step** — blocked, interrupted, or out of turn budget — still appends its entry, with
   the **Next:** line naming the exact resume point. The Next line is the hand-off contract; the next session
   starts there and does not re-derive the plan.
6. Tests green before the entry is written. A red test is a finding to log, not a step to mark done.

**Log entry format (append-only; one per session; newest last):**

```
### <date> · <harness/agent> · steps <ids>
- Done: <step> — <what landed>, evidence: <test name / night id / file line>.
- Unproven: <what is claimed but not yet evidenced — carried forward until proven>.
- Next: <the exact resume point for the next session>.
- Rulings needed: <queued items to present to the operator, or "none">.
```

**Maintenance (standing rules):**
- This plan is amended only by operator ruling, recorded in §5's RULING LOG.
- Pointers elsewhere (AGENTS.md, the drama-engine instructions, HOLISTIC-STATE) reference this file and never
  duplicate its content — one canonical source, no drift between copies.
- When Phase G is recorded, this plan's status becomes `done done` and HOLISTIC-STATE §1 gains one sentence:
  *same scenario, four flips, four different nights.*

## 7. SESSION LOG (append-only — the cross-session resume point)

### 2026-11-29 · Copilot chat session · plan creation + rulings
- Done: the drift audit and independent review that motivated this program (evidence: `F-014-role-state-asymmetry.md`,
  `F-003-preset-rendering.md`, `GEN-W02-DEAD-HAND-MEASUREMENT.md`, `LadderPolicy.cs`, and the divergence tests
  re-run green 2026-11-29: `ProfileDrivenDivergenceTests` 2/2, `NoScriptChecksTests.NS6`); this plan written and
  wired into `AGENTS.md`, `.github/instructions/drama-engine.instructions.md`, and HOLISTIC-STATE §5/§7; rulings
  O-CD-1..O-CD-8 recorded, the five operator choices taken via the decision queue the same day.
- Unproven: nothing in Phases B–G has started; every step's acceptance is untested. The concurrent D-142 landing
  (the `ActSituation` kind, `actsituation.*` entries, `D142EligibilityAuditTests`) was observed mid-flight in the
  working tree — that work owns its own log entries.
- Next: **Phase B, step B1** (the W dose–response test). No rulings required; B1–B6 may run as one session.
- Rulings needed: none — DQ-1/2/3/5/6 are ruled; DQ-4 keeps its standing by-design ruling.
