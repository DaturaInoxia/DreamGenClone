# D-506 — Corrective prompt handoff after D-500 live review

**Status:** implemented 2026-12-20 as **D-506** (source + targeted tests); **D-507 was not approved and is not implemented** — the wardrobe wording is the fixed C# transition clause, with no new settings branch. The operator app session after rebuild is the acceptance.
**Date:** 2026-12-19
**Evidence:** session `cfaf5d9f-081b-4fb3-b008-37871be93daf`, step `9:2`, all 21 LLM calls `[journal]`.
**Operator corrections:** this was a representative bad beat, not proof of a commit/verifier-pipeline defect; and
`"Wardrobe this beat: ..."` is an engine-declared wardrobe **transition**, not merely current state.
**Do not implement without an explicit "go ahead D-506" or "go ahead D-506 + D-507".**

---

## 1. Scope and decisions

### Included

1. The open act's contradictory stop condition.
2. Wardrobe transition wording: current `WHAT EVERYONE IS WEARING` is the baseline; `Wardrobe this beat` is the
   engine-declared delta.
3. BELIEFS semantics after D-500 — no raw syntax, but no generic/incorrect belief prose either.
4. Watcher `PreviousWatcherCover` duplicated inside MEMORY.
5. Bounded prompt-noise cleanup directly evidenced by the beat:
   - raw numeric state in position SELF;
   - scene system text repeated as user `## SCENE`;
   - scene previous-page and interaction-history overlap.
6. Tests and design docs for every changed behavior.

### Excluded

- `RepairLoop` policy, `DecideAsync`, or a commit-loop redesign. `VerificationJson.attempts[]` records `pass:false`
  because each attempt had violations; it is not proof that the committed state bypassed the configured commit path.
  Most beats do not fail this way (operator).
- `StateCommitter`, journal schema/state hashes, wardrobe fact application, DB migrations, app publish/restart/reseed,
  harness/night runs.
- Rewriting all scene memory, extraction, style catalog, or verifier architecture.
- Mojibake changes before tracing the first corruption point.
- `WHAT YOU KNOW OF THE TWO MEN` content (D-494/D-495/D-496/D-499).

### Approval options

| option | ships | recommendation |
|---|---|---|
| D-506 alone | stop wording, belief/memory fixes, verifier transition precision, prompt dedupe | safe first slice |
| **D-506 + D-507** | also persisted "show garment transition" instruction with no hardcoded default | **recommended full fix** |

---

## 2. Classification and source citations

- **IMPLEMENTATION BUG** — open-act stop contract contradicts itself. `ActRegisterConverter.BaseStopCondition =
  "the act is on the page and finished"` conflicts with act clauses that forbid finish and describe an act in progress.
- **IMPLEMENTATION BUG** — `StagingGarments` correctly creates assertions/mid-state credit but `Clause` renders only
  the destination state, hiding that the step declares a transition from the baseline wardrobe.
- **IMPLEMENTATION BUG** — D-500's `BeliefWriter` removes raw syntax but still emits semantically empty text such as
  `"You believe that you learned what Becky was hiding."`.
- **IMPLEMENTATION BUG** — `BuildPreviousWatcherCovers` and `ActorMemoryBuilder` independently supply the same
  watcher covert, so the prompt prints two copies.
- **IMPLEMENTATION BUG** — scene `## SCENE` repeats the system message; previous scene + interaction history overlap.
- **DESIGN GAP for D-507** — configurable wardrobe transition instruction text, if required by the no-fallback rule.

Citations: `ARCHITECTURE-V2 §7 stage 5, §12.1a, §12.2-12.3, §13`; `ACT-STAGING-AND-NEXT-CONTENT-PASS.md` §§1-1b;
`D500-PER-CHARACTER-MEMORY-HANDOFF.md` §§4.5/6; `PROMPT-SECTIONS.md`; D-135/D-192/D-505 in `DECISIONS.md`;
`DramaPromptBuilder.cs`, `BeliefWriter.cs`, `StagingGarments.cs`, `ActStaging.cs`, `ActRegisterConverter.cs`,
`ActorMemoryBuilder.cs`, `DramaStepOrchestrator.cs`.

---

## 3. Workstream A — open-act stop contract

### Evidence `[journal; code]`

The step 9:2 scene contract contains:

- `Stop at: the moment he is close but not finished.`
- `This beat covers this act only: show the act, then stop at its completion.`
- `Do NOT write his orgasm ... the beat stops with the act still in progress`
- `Stop when: the act is on the page and finished`.

### Required fix

Create **one open-act stop clause**, used consistently for scene and positions, with these semantics:

- the selected act happens on the page;
- continue while the act is in progress;
- stop before the man's orgasm/finish;
- do not repeat the act or advance to another act;
- must not use `finished` to mean the encounter or act is resolved.

Do **not** change finish-renderer / `finish.him` stop semantics. Do not edit migration converters unless explicitly
approved as the authoritative content source. If the old `ActRegisterConverter` phrase remains the source, stop and
report before touching it.

### Acceptance

- No open act `act.*` contract contains `the act is on the page and finished`.
- Open acts contain exactly one consistent open-act stop instruction.
- Finish contracts never contain the open-act stop instruction.
- No instruction in the same contract contains `finished` while also saying `still in progress`.
- Existing related contract tests remain green.

---

## 4. Workstream B — wardrobe clause is a delta from baseline, not state

### Semantics confirmed `[code]`

`StagingGarments.For` derives the minimum transition from act exposure and current `CharacterWardrobe`:

- `Freed`: his lower/under pieces adjusted unless the act goes all the way.
- `Bare`: her outer-lower/under pieces adjusted, **not removed**.
- `Undressed`: both removed.

It returns a `GarmentAssertion` with `FactType`, `AgentId`, `Article`, `Detail`; the fact is committed with engine
provenance. `StagingGarments.Clause` currently renders only `Wardrobe this beat: article is <destination>`, and
`ActStaging` adds it as a separate must-include. The current `WHAT EVERYONE IS WEARING` block is the baseline. The
writer must show the subset of changes the engine is about to record.

### Required behavior

- `StagingGarments.Clause` (or a new wrapper used exclusively by it) explicitly labels the block as a **transition
  during this beat**, distinct from the baseline.
- Every assertion names the article and the destination state.
- `adjusted` says the article moves to the target state and **is not removed** (`open`, `pulled aside`, etc.).
- `removed` says the article comes off; the action must be on the page.
- Keep the original trigger exact: no assertion when baseline already equals/exceeds target; no assertion when no
  active garment is recorded.
- Do not infer extra articles, change fact types, or alter effect application.

### D-507 config (full fix)

Add required persisted `EngineSettings.wardrobeTransitionInstruction`:

```text
wardrobeTransitionInstruction: {
  lead: string,
  adjustedRule: string,
  removedRule: string
}
```

- Required at load, `DRAMA-CFG-002` on missing/invalid entries naming `EngineSettings`, entry id and field.
- Editor-visible with help.
- Seeded in all first-party EngineSettings payloads through the authoritative source/regeneration path.
- No fallback/default wording in code.

If D-507 is not approved, D-506 may only improve the fixed C# wording without adding a config branch; do not invent
configurable-looking alternatives.

### Acceptance

- Baseline and transition are visibly distinct in the prompt.
- Adjusted articles state destination and forbid removal.
- Removed articles state the on-page action.
- Already adjusted/target state emits no assertion and no clause.
- No garment recorded emits no assertion and no clause.
- Existing `garment-adjusted` / `garment-removed` facts remain unchanged.

---

## 5. Workstream C — BELIEFS need semantic value, not just clean syntax

### Evidence `[journal; code]`

Ken's actor prompt has:

> `You believe that you learned what Becky was hiding.`

This comes from `BeliefWriter.Clause("discovered")`. It is generic, adds no specific knowledge, and does not reflect
what the watcher actually saw.

### Required fix

1. Audit every belief template for whether it states real, usable knowledge.
2. Suppress `discovered` from writer output unless its actual arguments/source inside the actor's view can produce a
   concrete sentence. **Never emit the phrase `learned what X was hiding` as a generic fallback.**
3. Add an explicit named suppression set for any type that cannot be writer-rendered meaningfully; do not silently
   drop all non-presence beliefs.
4. Preserve complete raw beliefs in the verifier's `RawBeliefsBody`.
5. Do not fabricate specificity from unavailable private facts.

### Acceptance

- Step-9 shape no longer produces `You believe that you learned what Becky was hiding.`
- Suppressed types are named and documented.
- Other belief templates retain names/meaning and never print raw keys, IDs, confidence, level, pretence or source.
- Unknown/unlocked types still fail `DRAMA-CFG-002` unless explicitly suppressed.

---

## 6. Workstream D — dedupe watcher previous cover

### Evidence `[journal; code]`

`ActorMemoryBuilder` includes the prior watch covert as `What you did unseen`; `BuildPreviousWatcherCovers` passes the
same covert to `PreviousWatcherCover`, rendered as `YOUR PREVIOUS HIDDEN COVER`. Step 9:2 prints the long passage
twice.

### Required fix

- Keep `YOUR PREVIOUS HIDDEN COVER` as the authoritative one-paragraph handoff.
- Suppress the current watcher previous covert from MEMORY when it exactly matches `PreviousWatcherCover`.
- Keep the watcher's private and older memories.
- Apply to `Watcher` scene positions and `WatcherPov`.
- Keep the verifier structured view unchanged.

### Acceptance

- Identical watcher handoff text appears once.
- `What you did unseen` does not duplicate `YOUR PREVIOUS HIDDEN COVER`.
- Private and older memories remain.
- Non-watcher prompts are unchanged.

---

## 7. Workstream E — bounded prompt-noise cleanup

### 7.1 Position SELF raw state

Replace the position prompt's:

```text
State: affect.arousal=65.48, ...
```

with writer-facing state-in-words using the existing `DimensionBandLexicon`/D-496 architecture. Do not invent a second
state renderer and do not remove states that are needed for behavior. Add a test proving no `affect.<key>=` / `need.<key>=`
keys are rendered. The scene's existing state blocks stay intact.

### 7.2 Scene system duplicated in user `## SCENE`

The scene request currently has full scene instructions in `system` and repeats them in user `## SCENE`. Remove the
duplicated user block; keep one authoritative system message. Prove no hard constraint is lost.

### 7.3 Previous page vs interaction history

Keep the D-174 split:

- `PREVIOUS PAGE`: the previous scene and continuation handoff.
- `INTERACTION HISTORY`: older committed beats only.
- Remove the duplicate previous-scene summary from the handoff when it adds no new instruction.
- Assert no repeated opening/closing/event sentences between the two sections.

### 7.4 Style/contract terminology

The rung-3 style prohibits graphic anatomical descriptions while the explicit act contract requires body words. Change
the style wording to preserve heat while clearly exempting the act's required contact words ("no gratuitous graphic
anatomy beyond the contract's explicit act terms"). If this requires content-pack edits, stop for D-507/content approval;
do not hand-edit generated content.

---

## 8. OID/scope hygiene

If D-506 or D-507 is no longer free at implementation time, take the next two free IDs and record the substitution.
D-506 must not renumber existing items.

### Files (likely touch map)

- `DreamGenClone.Domain/RolePlay/Drama/Director/ActStaging.cs`
- `DreamGenClone.Domain/RolePlay/Drama/Director/StagingGarments.cs`
- `DreamGenClone.Infrastructure/RolePlay/Drama/Migration/ActRegisterConverter.cs` **only if operator explicitly places
  the migration source in scope**
- `DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaPromptBuilder.cs`
- `DreamGenClone.Web/Application/RolePlay/Drama/Prompts/BeliefWriter.cs`
- `DreamGenClone.Domain/RolePlay/Drama/Rendering/ActorMemoryBuilder.cs` (if dedupe is owned here)
- `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs`
- `.../DramaStepOrchestrator.Retry.cs` (parity only)
- `EngineSettings.cs`, payload validator, editor descriptor, and seed sources **only if D-507 is approved**.

### Tests

- `ActStagingTests`: open-act stop clause; wardrobe baseline/delta; adjusted/removed; already-at-target; no garment.
- `BeliefWriterTests`: discovered generic phrase absent; named suppressions; meaningful cases.
- `D500WriterPromptTests`: no numeric state; watcher handoff once; no raw beliefs.
- `ActorMemoryBuilderTests`: watcher dedupe if touched.
- `DramaPromptBuilderTests`: scene system not repeated; previous-page/history separated; style precedence.
- `DramaStepOrchestratorTests` only if wiring changes.
- D-507 payload/editor/pack tests as applicable.

### Docs (same pass)

- `PROMPT-SECTIONS.md`
- `ACT-STAGING-AND-NEXT-CONTENT-PASS.md`
- `D500-PER-CHARACTER-MEMORY-HANDOFF.md` (addendum: semantic beliefs/watcher dedupe)
- `ARCHITECTURE-V2.md` only if the stop/wardrobe contract semantics are clarified, not to match code silently
- `DATA-MODEL.md` only for D-507 settings
- `DRAMA-BACKLOG.md` D-506/D-507 status/evidence
- `DECISIONS.md` append-only decisions + correction of any D-500 overclaim
- `VERIFICATION-LOG.md`
- newest `HOLISTIC-STATE-*.md` §2/§4 re-stamp
- `ENCOUNTER-ENGINE-REFERENCE.md` if the encounter contract wording is documented there.

---

## 9. Execution protocol

1. Read `AGENTS.md`, newest HOLISTIC-STATE, `DRAMA-ENGINE-INTENT.md`, `DECISIONS.md`, this handoff,
   `ACT-STAGING-AND-NEXT-CONTENT-PASS.md`, `D500-PER-CHARACTER-MEMORY-HANDOFF.md`, `PROMPT-SECTIONS.md`, the drama
   engine instructions, and the RP no-fallback instructions.
2. Verify claims at the cited code locations; stop if the tree has materially moved beyond this handoff.
3. Confirm D-506/D-507 availability and the operator's selected approval unit.
4. Add/update ISSUES.md classifications before code.
5. Implement workstreams A-E only as approved.
6. Update docs in same pass.
7. Build: `dotnet build DreamGenClone.Tests --no-restore` (or smallest covering build).
8. Run only targeted tests for changed classes. Report pre-existing reds separately; do not assert they were caused by
   or fixed by this change without a before/after baseline.
9. Stop. No app publish/restart/reseed/harness/night.

---

## 10. Acceptance / closure

Tests must prove the prompt contract. A new operator app session after rebuild (and reseed if D-507/content requires
it) is required before D-506 is `done done`:

- an open manual act has no finish contradiction;
- a garment adjustment is shown as a transition and does not regress/remove the wrong article;
- watcher handoff appears once;
- BELIEFS is useful or absent, not generic;
- position SELF has no raw numeric state;
- scene system text and previous scene are not duplicated.

Until then report **implemented at code/prompt level; operator session acceptance owed**.
