---
name: drama-night-analysis
description: Analyze a Drama RP night beat by beat — prose, theme/director/manager/selector flow, log, database and prompts — against the operator's expected arc and continuity, with tagged evidence and a decision protocol grounded in the design docs.
---

# Drama night analysis — the beat-by-beat audit

Use this skill when the operator says a beat landed (or asks to walk a session), wants the prose/flow audited, or asks
whether a night follows their expectations and keeps continuity. It is the procedure behind
`artifacts/analysis/<session8>-beat-by-beat-notes.md`.

**The night wins.** The holistic page is an index, never evidence. Every claim about the engine, the content or a
session carries `[code]` (read in the implementation, name the file), `[journal]` (queried from the session DB, name the
session/step/fact) or `[inference]` (unverified). A claim without a tag is not evidence.

## Before the first beat

1. Read `AGENTS.md`, `specs/Planning/B-170-rp-engine-holistic-analysis/HOLISTIC-STATE-2026-11-29.md` (§1–§3), the
   newest `DRAMA-ENGINE-INTENT.md`, and `DECISIONS.md` (it is operator law).
2. Read the **operator's expected arc for this session** and record it verbatim in the notes. If the operator has not
   stated one, ask; do not infer it from the last session. The recurring shape is in
   `references/operator-arc-and-continuity.md`.
3. Read the existing notes for the other sessions in the series (`artifacts/analysis/*-beat-by-beat-notes.md`) and
   carry forward only what the operator confirms. Create `artifacts/analysis/<session8>-beat-by-beat-notes.md` if it
   does not exist (the file's shape is `references/notes-template.md`); append, never rewrite history.
4. Confirm the session: id, head step, pinned pack (`DramaSessions.PinnedCatalogJson`, `DramaContentPackState`), the
   app URL. The running app may be an older build than the tree — say so.

## One beat at a time

Pull the beat, then read it in this order. Do not analyse the next beat before the current one is written down.

1. **The plan** — `DramaSteps.PlanJson`: `storyletId`, `sceneLocationId`, `rung`, `stopPoint`, `brief`
   (`sceneNumber`, `actKind`, `actBudget`, `sceneOpen`, `wordTarget`), `positions[].contract`, `picked`.
2. **The direction** — `agentDirection`: proposals (agent, goal, utility), `chosenAgentId`, `managerAllowed`,
   `managerFailedCondition`, `note`, `blocked`, `intent`, `unmet`, `intentMatch`.
3. **The theme** — `ignition`: every spark's probability/roll/caught/blocked, `ignitedTheme`, `reservation`
   (`theme`, `decision`, `actIds`, `honoured`, `ineligible`), counters.
4. **The report** — `EligibilityJson`: candidates, `eligible`, `failed`, `failedClauses`, salience. Remember: a pinned
   re-selection stores a one-row report; the baseline the director read is not persisted (a known journal gap).
5. **The facts** — `DramaFacts` for the step: `displayed`, `courted`, `missed`, `noticed`, `moved`, `garment-*`,
   `intention`, `scene-open`, `intimacy-step`, `theme-*`, `thread-*`.
6. **The page** — `RendersJson`: `scene`, `summary`, `positions[].private`. Read the prose against the contract, not
   against the plan's hopes.
7. **The verification** — `VerificationJson` (stored: `pass`, violations) **and** the raw `DramaLlmCalls` verifier
   response (the stored set can be a filtered subset — a discarded `Commitment`/`mustNotPresent` is a finding).
8. **The deltas** — `DeltasJson`: arousal, affect, dyads, cooldowns, moves.
9. **The prompts** — `DramaLlmCalls` for the step: the render `RequestJson` (contract, STYLE length, STATE, memory,
   PRESENT) and the verifier/extraction responses.
10. **The log** — `DreamGenClone.Web/logs/dreamgenclone-<date>.log` around the beat: failures are not always logged;
    a delayed flush can make a live log look empty.
11. **The components** — apply `references/component-flow.md`; record the stage that decided the beat.
12. **Continuity and alignment** — apply `references/operator-arc-and-continuity.md`; compare with the operator's arc.

The exact SQL and commands are in `references/beat-intake.md`. The query files live in `queries/`; run them with the
built tool from the repo root, with `DREAMGEN_DB` set to a harness run's `working/session.db` when analysing a copy:

```
DreamGenClone.DbQuery/bin/Debug/net9.0/DreamGenClone.DbQuery.exe sql .agents/skills/drama-night-analysis/queries/step-overview.sql <sessionId>
```

## The flow audit

The beat is the output of a chain; find the first stage where the wanted beat was lost, and name it by its evidence:

**theme ignition/reservation → selector (stand-down, escalation, theme act, thread, arrival) → director (candidate
pool, per-agent policy, scheduler round) → manager (hard veto vs soft unmet, intent match) → orchestrator (pin is the
law, routing, re-selection) → contract (must-include, must-not, stop) → prompt (word target, STYLE, STATE, memory,
PRESENT) → writer → verifier (deterministic + LLM, repair) → extraction (facts, adjudication) → commit (deltas,
projections) → continuity.**

`references/component-flow.md` has each stage's decision points, the code sites, and the known defect patterns
(display dominance, the theme slot deadlock, the pursuit exclusion, the semantic stop overrun, the double word
target, the flat affect seed, the discovery variant gap, the routing-ineligible cover, the pin-is-law, the manager's
soft conditions). Check the patterns explicitly; they recur.

## The decision protocol

When the beat is misaligned and the operator wants it fixed:

1. **Decide from the documents, not from the symptom.** The intent page, the encounter one-pager, the intent
   implementation design, and `DECISIONS.md` are the authority. If they conflict with the code, the page/decision
   wins; if the operator's expectation conflicts with them, the operator's expectation is a new ruling — record it
   and change the doc in the same pass.
2. **Classify the remedy — not everything is a fix.** A gap can be a bug (the code does not do what the design says),
   a content gap (a new or modified storylet), a data-model gap (the location/cover/line-of-sight, the knowledge
   state, the finish outcome space, a fact or dimension), a character/genesis/formula gap (the preset dims, the
   genesis draws, the formulas/policy), a component gap (the selector/director/manager/orchestrator/verifier), or a
   spec gap (a new ruling/the intent page). Do not force the night or the existing data to fit: the packs, stats,
   genesis, formulas and the location model may be changed (D-218, the holistic design review). Name the remedy class
   before the change; a new storylet, a location-model change or a stat/genesis change is a first-class remedy, not a
   workaround. Content/theme work edits `content/drama` only; code fixes go to the narrowest component that owns the
   decision; never add a fallback or a default for a gate or state input.
3. **Prove it.** A test per changed decision (repo style: xUnit `[Fact]`, real pack payloads via
   `ContentPackFormat.ReadEntry`, fakes only for the boundary). Then rebuild, run **only the targeted tests** (a
   `--filter` on the changed class/namespace/test name — never the full suite), and record the pre-existing reds
   separately — "tests pass" is not "fixed".
4. **Re-manifest and seed.** Content changes: `SessionHarness pack-manifest --dir content/drama --version <next>` then
   `DbQuery drama-seed` (expect `upgraded=<n>`), and read the pack state back.
5. **Write the trail.** Append to `DECISIONS.md` (append-only, one decision per entry), add the backlog item (next free
   number, evidence + tests + open acceptance), re-stamp `HOLISTIC-STATE` §2/§4, update the design doc the change
   contradicts, and append the fix set to the session notes. Not logged = not done.
6. **Acceptance is a new session.** A code change starts a new session from the beginning on the republished build
   (the operator's rule); a content change is pinned to existing sessions, so it needs a new session too. The old
   session is evidence, not a test bed. Do not run the app (publish/restart) unless asked.

Details, templates and the exact queries: `references/fix-protocol.md`.

## The report

Return, in this order:

- **The session** — id, head, pack, build, whether the running app is current.
- **The beats** — one line per beat: storylet, what played, the stage that decided it, the delta vs the arc.
- **The arc status** — which steps of the operator's arc played, which never could, and why (each with a tag).
- **The defects** — ranked, each with the journal/code evidence, the pattern name, and whether it is pre-existing.
- **The decisions** — what changes (or why not), the design-doc grounding, the tests, the pack/version, the trail.
- **The acceptance** — what the next new session must show; what is still unproven.

## Anti-patterns

- Citing the holistic page or this skill as evidence.
- Analysing a whole night from memory instead of the journal.
- Trusting `EligibilityJson` as the candidate pool without checking whether it is a pinned one-row report.
- Reading the stored `VerificationJson` as the verifier's full verdict.
- Calling a beat "aligned" because the prose is good while the state says 0 acts.
- Fixing the migration converters, renumbering backlog items, or editing the app/tests beyond the ask.
- Declaring a fix from unit tests alone; the night is the acceptance.
