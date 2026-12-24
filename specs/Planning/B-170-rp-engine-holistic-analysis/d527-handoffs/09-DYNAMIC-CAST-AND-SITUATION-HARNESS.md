# D-527 Specialist Handoff 09 — Dynamic Session Cast, Mid-Session Introduction & Genesis-Validating Situation Harness

**Status:** PROPOSED EXPANSION (operator-authorized scope, 2026-12-23; sub-decisions `DQ-14..DQ-18` open before runtime/UI implementation). No runtime code, content, pack, database, or app change is authorized by this document.
**Ordering:** Strictly downstream of the ruled **Phase 0C** no-fallback guard gate (`DECISIONS.md`, 2026-12-22). Implemented across **Phases 5–7** and validated in **Phase 8**.
**Addresses:** `I-66` (harness fresh-genesis live mode & multi-man preset attribution bug), `I-67` (`/roleplay/create` per-session other-man add/remove), `I-68` (journaled mid-session introduction of a brand-new other man), `I-527-E` (live multi-man proof), and operator-directed situation & preset-sensitivity validation.

---

## 1. Scope & Non-Negotiable Invariants

1. **O-14 / I-19 preserved — genesis never invents the cast.** Every principal actor added at `/roleplay/create` or introduced mid-session is explicitly selected by the operator (or harness case definition) from real registered character data — never fabricated by the genesis LLM.
2. **I-18 preserved — no scripted arcs.** The situation harness configures cast, per-actor presets (personality, sexual-self, optional speech axes), scenario, and seed, then runs the ordinary director/selector/engine pipeline. It never forces a stage sequence, pins storylets to manufacture a pass, or counts an absent situation as a pass: if the target situation never arises, the verdict is **`Inconclusive`** with full causal diagnostics.
3. **DQ-4 preserved — session cast admission != encounter join.** Introducing a new other man mid-session adds him to the **session** (`DramaState.Agents`, dyads, wardrobe, presence, intentions, prompts). It never adds him to an open `ActiveEncounter` or grants join, per-act, or finish consent; joining an encounter still requires normal presence + `advance:join` (`encounter-joined`) + independent per-act / per-finisher consent ([Handoff 04](./04-ADVANCE-JOIN-AND-CONSENT.md)).
4. **Rule 1 / Rule 2 preserved — no fallbacks or hardcoded defaults.** Missing presets, character definitions, origins, locations, or capacity bounds fail fast with named diagnostics (`DRAMA-CFG-001/002/003`, `GEN-*`). Cast counts never silently truncate past `ScenarioSetup.maxOtherMen` (DQ-1: `1..9`).
5. **Rule 11 / §15 preserved — journaled, replayable, zero in-place state mutation.** Mid-session cast admission commits as an immutable journal step with full RNG draws and delta so `DramaReplayer.ReplayToAsync` reproduces step 0 through head bit-for-bit, and `RetryStepAsync` / journal truncation rolls back an admission cleanly without corrupting prior steps.
6. **Shared UI components preserved.** All session-creation and workspace controls reuse existing Drama pickers/components and `CommittedTextInput` for any free-text input; no private duplicate pickers or raw JSON forms.

---

## 2. Verified `[code]` Gaps Driving This Handoff

| ID | Verified Current Code Behavior `[code]` | Why It Blocks Operator Scope |
|---|---|---|
| **I-66a** | `HarnessCommands.CreateLiveSessionAsync` (`HarnessCommands.cs:257-305`) only clones an existing session's accepted genesis via `PinGenesisAsync(sourceSessionId, ...)` and asserts catalog equality with the source session. | App-visible live harness runs cannot execute or validate fresh genesis creation (`DramaSessionCreation` → `CreateGenesisDraftAsync` → preset overrides → `GenesisValidator` → `AcceptGenesisAsync`). |
| **I-66b** | `DramaCreateRunner.ApplyOtherCharacterOrder` (`DramaCreateRunner.cs:1013-1055`) only reorders other men already in `ScenarioSetup.Cast`. `HarnessCommandLine.cs:498-540` accepts only single `--other-personality` / `--other-sexual-self` flags, and `DramaCreateRunner.ApplyProfileAsync` (`:1098-1112`) matches overrides by `agent.Role == "other"`. | In a 2+ other-man cast where every other man carries `Role == "other"`, `--other-personality` overwrites **every** other man with the same preset instead of binding per concrete `AgentId`/slot; harness cannot add/remove starting other men or specify independent presets per man. |
| **I-67** | `DramaSessionCreation.LoadCastControls` / `LoadCastPresetOptionsAsync` (`DramaSessionCreation.cs:783-855`) and `DramaSessionOptions.razor` (`:270-360`) display preset/speech selectors only for the fixed `ScenarioSetup.Cast` roster. | At `/roleplay/create`, the operator cannot add an extra other man for a group night or remove a second other man for a 1-man night without editing the shared active `ScenarioSetup` catalog entry. |
| **I-68a** | `DramaJournalDelta` (`DramaJournalDelta.cs:25-32`), `StateDelta` (`StateDelta.cs:54-60`), `StateCommitter.ApplyDelta` (`StateCommitter.cs:1520-1580`), and `JournalReplay.Apply` (`JournalReplay.cs:88-115`) apply dimension/belief/cooldown/move updates only to existing agents/dyads. `DramaStepKind` (`IDramaJournalStore.cs:16-30`) has no cast-admission step kind. | A brand-new other man cannot be introduced after step 0 without breaking replay or illegally mutating committed state in place. |
| **I-68b** | `DramaStepPlanner.OrderParticipants` (`DramaStepPlanner.cs:335-385`) requires exact 1:1 bijection between `ScenarioSetup.Cast` and `DramaState.Agents`; `DramaStepCatalogBuilder.LoadScenarioSetupAsync` (`DramaStepCatalog.cs:500-514`) reads one static `ResolvedSetupJson` and checks `PinnedCatalogJson` (`:270-285, 361-370`) for every `CharacterDefinition`, `CharacterPreset`, and `Character:<id>` `BoundaryRule`. | Overwriting `ResolvedSetupJson` in place would break historical replay/inspection for steps `< m` before the admission step `m`, and an unpinned `CharacterDefinition` would fail `DRAMA-CFG-001` on the next step. |
| **I-68c** | `DramaWorkspace.razor` (`:1-290`) has play/retry/end/resume/re-pin controls only; there is no mid-session cast introduction surface. | Operators have no UI flow to introduce a new other man after a session is running. |

---

## 3. Session-Creation Cast Management (`/roleplay/create`) — Phase 6

### 3.1 Single Owner & Per-Session Isolation
- **Single owner:** `DramaSessionCreation` + pure Domain `SessionCastBuilder` (validated through `ScenarioCastValidator.Validate`, DQ-1).
- **Per-session only:** Adding or removing other men at `/roleplay/create` edits **only** the session's projected `ScenarioSetup` snapshot written to `DramaSessionRecord.ResolvedSetupJson` (`DramaSessionOptions.razor:870-910`). It **never** mutates the active `ScenarioSetup` row in `DramaCatalogEntries`!

### 3.2 Allowed Operations & Validation
- **Protected roles:** Wife and husband (and any required scenario role) cannot be removed at creation; removal applies to `DramaRoles.IsOtherMan(member.Role)` rows only. Minimum starting other-man count follows **`DQ-15`** (`0` vs `1`).
- **Adding an other man:**
  - Operator picks a candidate character from the ruled candidate pool (**`DQ-14`**) not already in the session cast.
  - Enforces `otherMen.Count <= setup.MaxOtherMen` and `<= EngineSettings.cast.maxOtherMenCeiling` (DQ-1: `1..9`); exceeding capacity blocks creation with `DRAMA-CFG-002` naming every cast ID (zero truncation).
  - Appends a new `CastMember` (`Role = DramaRoles.Other`, `Principal = true`, concrete `AgentId`, required active `CharacterDefinitionId`), updates `StartPresence` (explicit starting room from scenario locations, never null/guessed), and generates required directed `PairDefinition` entries per **`DQ-18`** (explicit `OriginTypeId` or open for genesis proposal).
  - Removes dangling `Pairs`, `StartPresence`, `AgentControl`, `PresetOverrides`, and `personaAgentId` references cleanly when an other man is removed (failing fast if a removed man was explicitly pinned as persona rather than silently switching persona).
- **Live preset/speech pickers (`DramaSessionOptions.razor`):**
  - The existing per-cast `Character presets` section (`DramaSessionOptions.razor:270-360`) dynamically reflects every added/removed other man with full role-filtered `Personality`, `SexualSelf`, and 4-axis `Speech` (`Vocal`, `Explicit`, `Pussy adoration`, `Husband reference`, D-525) selectors keyed by concrete `AgentId`.
  - Creation runs the exact existing projection chain (`DramaCastVoyeurResolver.ResolveAsync` → `DramaWardrobeResolver.ResolveCatalogueAsync` → `DramaLocationsProjector.ProjectAsync`) on the modified session setup, then proceeds into normal step-0 Genesis (`Review` or `AutoAccept`).

---

## 4. Mid-Session Cast Introduction (New Actor Admission) — Phases 5 & 6

### 4.1 Pure Domain Initialization (`CastAdmissionBuilder`, Phase 5)
Reuses the existing genesis building blocks so step-0 genesis and mid-session admission **cannot diverge**:
1. **Pre-admission validation (fail-fast):**
   - Session must be `EngineSchemaVersion == 2` (`DRAMA-MIG-001` for v1) and `Status` in `{ Ready, Running }`.
   - Candidate `AgentId` must not already exist in head `DramaState.Agents` (`DRAMA-CFG-002`).
   - Resulting other-man count must satisfy `ScenarioCastValidator` (`<= setup.MaxOtherMen` and `<= EngineSettings.cast.maxOtherMenCeiling`).
   - Selected `CharacterDefinition`, `Personality` preset, `SexualSelf` preset, `OriginType`(s), arrival `LocationId` (must be an authored location in session `Setup.Locations` or explicit `off-stage`), and optional 4-axis speech pins must all exist, match role/layer/ladders (`SpeechAdorationRules`, `SpeechHusbandReferenceRules`), and be active in the catalog.
2. **Deterministic seeded sampling (pure, zero `Random.Shared` / `Guid.NewGuid()`):**
   - Uses dedicated named streams (`cast-admission.<agentId>.preset`, `.dims`, `.dyad.<otherId>`, `.wardrobe`) seeded from `(session.SeedValue, admissionStepIndex, agentId)` through `RandomStreams` / `GenesisRng`; every draw is recorded in `DramaStepRecord.DrawsJson` and advances `DramaState.Rng`.
   - Samples agent dimensions via `GenesisPresetRanges.Merge` + `GenesisDraftBuilder` sampling; runs `GenesisRule` (`NeedSeed` + `AffectSeed`) and `RequireEveryRequiredDimension`; validates via `GenesisValidator` dimension/limit rules (O-16 hard limits copied unchanged).
   - Builds `ReasonTrack`s and validated `SpeechProfile`.
   - Derives directed `DyadRuntime` vectors via `GenesisAttraction.Derive` for every required pair per **`DQ-18`** (`(wife, M)` / `(M, wife)` + husband/other-man pairs as ruled), using the explicit or proposed `OriginTypeId` (**`DQ-16`**).
   - Resolves `Body` + `Voyeur` (`DramaCastVoyeurResolver`) and `Wardrobe` catalogue (`DramaWardrobeResolver`), then picks initial worn outfit via `WardrobeStartResolver` + `IWardrobeLeanRuleRepository` emitting `garment-worn` facts (`FactProvenance.Engine`).
   - Emits engine facts: `cast-admitted` (durable admission fact naming `agent`, `role`, `definition`, `loc`, `origin`), arrival `arrived`/`present` fact (unless explicit `off-stage`), `garment-worn` facts, and any stated/origin backstory facts.

### 4.2 Journal, Delta, Catalog Pinning & Replay Contract (Phase 5)
- **Step kind:** Add `DramaStepKind.CastAdmission` to `IDramaJournalStore.cs` (`DramaStepKind`).
- **Additive replay-safe delta (`DramaJournalDelta` & `StateDelta`):**
  - Add `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CastAdmissionDelta? CastAdmission = null` to `DramaJournalDelta` and `StateDelta`, containing:
    - `AddedCastMembers` (`IReadOnlyList<CastMember>` — full resolved member with `Body`, `Voyeur`, `Wardrobe`),
    - `AddedAgents` (`IReadOnlyList<AgentRuntime>`),
    - `AddedDyads` (`IReadOnlyList<DyadRuntime>`),
    - `AddedReasons` (`IReadOnlyList<ReasonTrack>`),
    - `AddedPairs` (`IReadOnlyList<PairDefinition>`),
    - `AddedPresetRefs` (`SortedDictionary<string, GenesisPresetRefs>`),
    - `AddedSpeechProfiles` (`SortedDictionary<string, SpeechProfile>`).
  - **Byte-identical historical replay invariant:** `WhenWritingNull` guarantees every existing v1 and v2 step without a cast admission serializes to the **exact same canonical JSON bytes and SHA-256 `StateHash`**!
  - `StateCommitter.ApplyDelta` applies `CastAdmission` deterministically: rejects duplicate agent/dyad/reason keys with `DRAMA-JRN-001`, inserts the new `AgentRuntime`, `DyadRuntime`s, and `ReasonTrack`s into the new `DramaState`, and advances `StepIndex` / `Clock` / `Rng` identically during live commit and `JournalReplay.Apply`.
- **Effective cast order across replay (`DramaStepPlanner.OrderParticipants`):**
  - Base cast order comes from step-0 `ResolvedSetupJson.Cast`.
  - Any committed `DramaStepKind.CastAdmission` step at `StepIndex <= targetStep` appends its `AddedCastMembers` in step order to produce the **step-scoped effective `ScenarioSetup`** (`EffectiveSetupAt(baseSetup, committedSteps, stepIndex)`).
  - Result: `ResolvedSetupJson` stays immutable (preserving step-0 truth!), historical replay/inspection at step `< m` sees the original cast with exact 1:1 bijection, and steps `>= m` see the expanded cast in deterministic scenario+admission order!
- **Catalog pinning & session settings update:**
  - `DramaCastAdmissionService` (exposed on `IDramaSessionService`) atomically:
    1. Extends `DramaSessionRecord.PinnedCatalogJson` with any newly needed active `CharacterDefinition`, `CharacterPreset`, `OriginType`, and `Character:<agentId>` / `Character:<defId>` `BoundaryRule` versions (never downgrading/re-pinning existing entries; failing `DRAMA-CFG-001` if any required entry is inactive/missing);
    2. Adds `AgentControl[newAgentId] = AgentControl.Engine` (and records chosen preset/speech overrides) in `SettingsJson`;
    3. Commits the `DramaStepKind.CastAdmission` journal row + `DramaStateSnapshots` row + `DramaFacts` rows in one `IDramaJournalStore.AppendCommittedStepAsync` transaction, updating `HeadStepIndex` / `HeadStateHash` / `ProjectionStepIndex`.
  - **Strict encounter boundary isolation:** If an encounter is currently open at the moment of admission, `ActiveEncounterRegistry` does **not** add the new man to `ActiveOtherManIds` (nor mutate the active `EncounterFrame` unless he is placed visibly into the encounter's room, in which case `VisibleOutsiders` accurately sees him as a visible outsider and triggers normal material-change / exposure / interruption rules!). Joining an encounter remains a separate `advance:join` decision (DQ-4).
- **Workspace UI (`DramaWorkspace.razor`, Phase 6):**
  - Guided "Introduce Other Man" drawer/panel available when `CanPlay` (and not busy), displaying current capacity `otherMen / maxOtherMen`, candidate character picker, Personality / Sexual-Self / 4-axis Speech pickers (reusing the same option loader as `DramaSessionOptions`), origin picker, arrival location picker (scenario rooms + `off-stage`), and fail-fast error banner.

---

## 5. Genesis-Validating Situation & Preset-Sensitivity Harness — Phase 7

### 5.1 Two Explicit App-Visible Live Harness Modes
Both modes run through `HarnessHostFactory` with full web-app startup initialization and seeding parity (operator ruling, 2026-12-23) against the live development DB so every session is immediately inspectable in the running web app (`/drama/session/{id}`):

1. **Fresh-Genesis Live Mode (primary validation mode):**
   - Drives the real creation pipeline: `DramaSessionCreation.LoadOptionsAsync` → per-session cast add/remove (`SessionCastBuilder`) → `DramaCastVoyeurResolver` → `DramaWardrobeResolver` → `DramaLocationsProjector` → `DramaSessionCreation.CreateAsync` (with concrete `AgentId`-keyed `PresetOverrides`, fixing `I-66b`) → `CreateGenesisDraftAsync` → optional dimension pins → `AcceptGenesisAsync` → **Genesis Validation Gate** → step-by-step live play (plus optional scheduled mid-session `CastAdmission` action at step `k`) → `DramaReplayer.ReplayToAsync` hash proof!
2. **Pinned-Genesis Regression Mode (retained explicitly):**
   - Copies a known accepted genesis via `PinGenesisAsync` (`HarnessCommands.CreateLiveSessionAsync`) strictly to validate engine/prompt/content changes against a fixed, known step-0 world.

### 5.2 Per-Actor Concrete Preset Targeting (Fixes `I-66b`)
- Replace single role-matched `--other-personality` / `--other-sexual-self` application (`DramaCreateRunner.cs:1098-1112`) with concrete per-actor specs (CLI + JSON case manifest):
  - `--add-other <characterId>` / `--remove-other <characterId>` (session-creation cast edit);
  - `--actor-preset <agentIdOrSlot>:personality=<id>,sexualSelf=<id>,vocal=<n>,explicit=<n>,adoration=<lvl>,husbandRef=<lvl>` (repeatable; targets exact `AgentId` or explicit 1-based slot `other:1`, `other:2`, `other:3`, never broadcasting across all `Role == "other"` agents!);
  - `--introduce-other <step>=<characterId>[:personality=<id>,sexualSelf=<id>,origin=<id>,location=<locId>]` (triggers real `IDramaSessionService.AdmitOtherManAsync` at step `<step>`).

### 5.3 Mandatory Genesis Validation Gate (Runs Before Step 1)
Every fresh-genesis harness session validates and reports:
- Cast completeness & capacity (`ScenarioCastValidator`, exact requested `AgentId`s, `Role`, `CharacterDefinitionId`, `Voyeur`, `Body`, `Wardrobe`);
- Preset landing & range compliance (`AgentSeed.PresetRefs` equals every requested preset; every sampled dimension inside merged preset ranges; affect seeds re-applied after preset overrides);
- Dyad & origin completeness (every required pair seeded with non-null `OriginTypeId` and finite attraction vector);
- Catalog pin completeness (every required kind pinned and active, explicitly verifying `EncounterPolicy` — I-57 guard);
- Step-0 determinism (`DramaReplayer.ReplayToAsync(sessionId, 0)` matches `HeadStateHash`).
A failed genesis check stops the run with a named `GenesisValidationFailed` verdict and full diagnostics before burning LLM render calls.

### 5.4 Declarative Situation-Coverage Profiles (Non-Scripted — I-18 Compliant)
Each profile specifies **only** scenario, cast, per-actor presets, optional mid-session admission, seed, and max beats — never storylet pins or forced arcs. Every check outputs **`Pass`**, **`Fail`**, or **`Inconclusive`** (if the triggering situation never naturally emerged, with exact eligibility/proposal/check trace showing why):

| Case ID | Cast & Presets | What the Harness Validates From Journal & Replay |
|---|---|---|
| `sit.oblivious-husband` | Wife `wife.uninhibited` + Husband `husband.oblivious` (`perceptiveness/attentiveness` 0..20) + 1 OM (`om.experienced`) | Fresh genesis passes; `DisplayWitness` perception propensity is low and witness outcome matches oblivious stats (`misses`/`explains-away`); encounter reaches acts → finish → resolve → return → post-encounter; `drama-replay` matches. |
| `sit.watchful-husband` | Same scenario/seed/wife/OM + Husband `husband.watchful` (`perceptiveness/attentiveness` 50..70, `jealousy` 70..90) | Fresh genesis passes; `DisplayWitness` propensity clears awareness gates (`sees`/`knows`) and diverges from oblivious control; knowledge facts persist even on delayed/thrills responses (`DisplayWitness.cs:447` fix); zero pair knowledge leak. |
| `sit.concealed-watcher` | Wife `wife.uninhibited` + Husband `husband.watchful` (or `husband.observer`) + `sexself.voyeur` (with voyeur encounter profile) + 1 OM (`om.experienced`) | Hidden vantage rendered in watcher `LOCATION`; concealed POV runs without leaking `ObserverContext` into `Setting`/pair beliefs; watcher stays concealed across finish + resolve, then rendered `conceal.watcher.return` writes `watcher-returned` before wife return (D-378). |
| `sit.wife-reserved-restraint` | Wife `wife.reserved` (exhibitionism 0..10, receptivity 0..15, discretion/boundary/conscience 75..100) + Husband `husband.watchful` (or `husband.oblivious`) + 1 OM (`om.experienced`) | **Negative/restraint proof:** `ExposureRisk` actor cap and willingness gate prevent premature `Public + Covered` contact; if any contact later occurs, journal proves genuine prior state movement raised her willingness/arousal first (never an un-warmed facade jump). |
| `sit.wife-uninhibited-facade` | Same scenario/seed/husband/OM + Wife `wife.uninhibited` + `sexself.exhibitionist` | Higher `ExposureRisk` wife score/cap than reserved wife; display/overture/covered-contact legality follows single-zone `RoomGraph.ReadFacadeForAudience` and pre-pick `EncounterLegalityEvaluator`; blocked acts route pre-pick rather than post-pick override. |
| `sit.group-two-men-start` | Added at creation: Wife `wife.uninhibited` + Husband `husband.oblivious` + 2 concrete OMs (e.g. Dean `om.experienced` + Sam `om.dominant`/`om.nice-guy`, distinct presets) | Both men have independent genesis/dyads/wardrobe; real-GUID cast order & concrete proposal ownership (`I-527-A/C`); independent per-viewer `DisplayResponseMap` debt; shared single-zone `CoverZone` + capacity check; DQ-4 join consent (`encounter-joined`) separate from per-act & finish consent; one shared `EncounterFrame` + `AllActiveMenMustFinish` (DQ-3/DQ-5); split release & participants-only `OtherMenAway` (DQ-7). |
| `sit.group-three-men-start` | Added at creation (`maxOtherMen >= 3`): Wife + Husband + 3 concrete OMs with distinct presets | DQ-6 3-man proof: bounded `EncounterBinder` (no combinatorial blowup), `CoverZone.MaxCoveredParticipants` enforced, 4-speaker `sectionBudgets.speech` headroom verified without `DRAMA-BUD-001`. |
| `sit.mid-session-intro` | Starts with 1 OM (or 0 if `DQ-15=A`), plays ordinary beats, then invokes `CastAdmission` mid-session to introduce a brand-new OM with explicit presets/origin/room, then continues play | `DramaStepKind.CastAdmission` commits cleanly; step-0..head `DramaReplayer` matches every `StateHash`; historical steps before admission retain original cast; new man appears in intentions/proposals/dyads/wardrobe/prompts; open encounter (if any) does **not** auto-add him without `advance:join`. |
| `sit.pinned-genesis-regression` | `PinGenesisAsync` clone of a known accepted genesis session | Isolated regression proof: identical step-0 `StateHash` and cast/dyads; diffs engine/content/prompt behavior against baseline. |

### 5.5 Preset-Sensitivity Comparison Runner (`drama-compare`)
- Executes **Run A** and **Run B** holding scenario, seed, cast, and active catalog pins identical while changing **exactly one** actor's preset (e.g., `husband.oblivious` vs `husband.watchful`; `wife.reserved` vs `wife.uninhibited`; `om.nice-guy` vs `om.dominant` on Man 1 or Man 2).
- Writes structured `comparison.json` + readable `comparison.md`:
  - **Genesis diff:** preset refs, sampled dimension L1 delta on the flipped actor, zero unintended drift on unflipped actors' independent streams, dyad attraction delta;
  - **Decision diff:** first differing beat index, differing storylets / bindings / check propensities / `DisplayWitness` decisions / `ExposureRisk` actor caps / `AgentPolicy` utilities;
  - **End-state diff:** per-agent dimension L1 distance and fact-type delta;
  - **Verdict:** **`Pass`** (causal divergence linked to the flipped preset's dimensions and expected direction, e.g. reserved wife more restrained on `Public + Covered` than uninhibited wife, watchful husband higher noticing propensity than oblivious), **`Fail`** (`Identical` beats/decisions when the flipped actor's channel was exercised, or violated invariant/restraint), or **`Inconclusive`** (the flipped actor's channel never entered play within `maxSteps`).
- Subject to **`DQ-17`** operator ruling on standing harness invocation rules (never run automatically without explicit operator authorization).

---

## 6. Open Operator Sub-Decisions (`DQ-14..DQ-18` — MUST BE RULED BEFORE IMPLEMENTATION)

| ID | Question | Options | Pros / Cons | Recommendation |
|---|---|---|---|---|
| **DQ-14** | **Candidate character pool when adding an other man** (at `/roleplay/create` and mid-session) | **(A)** Scenario characters not yet in `Cast` **plus** any active library `CharacterDefinition` (binding its stable `identity.ref` GUID as `AgentId`, resolving body/wardrobe when linked); **(B)** Only characters already attached to `Scenario.Characters` (`GEN-011` unchanged); **(C)** Any active `CharacterDefinition` only (ignoring `Scenario.Characters`). | **(A)** Lets the operator add any authored character to any scenario without editing the scenario first, while still requiring real authored definitions (no invented cast, O-14 intact); **(B)** forces pre-adding every possible future man to `Scenario.Characters`; **(C)** splits scenario-linked metadata. | **A** — with explicit `GEN-011` amendment allowing operator-selected active library `CharacterDefinition` entries, and zero synthetic/invented characters. |
| **DQ-15** | **Minimum starting other-man count when removing at `/roleplay/create`** | **(A)** Allow removing down to **0** other men at creation (enabling a couple-only start before a mid-session introduction); **(B)** Require at least **1** other man at creation (`0` fails `DRAMA-CFG-002`). | **(A)** Supports true "start as couple, introduce man later" nights, but requires auditing every step-0/pre-encounter reader so `otherMen.Count == 0` never throws; **(B)** simpler invariant, always has an `other` in step-0 state. | **A** (if couple-only start → mid-session intro is desired) or **B** (if every session starts with >= 1 other man). *Operator choice.* |
| **DQ-16** | **Mid-session introduction initialization mode, step shape & mid-session removal** | *Init:* **(1)** Deterministic seeded preset/dimension/dyad/wardrobe build with operator-chosen presets + origin + room (no LLM genesis call mid-session); **(2)** Optional LLM `DramaGenesis` proposal for origin/backstory (matching step-0 Review/AutoAccept). *Step:* **(X)** Dedicated atomic `DramaStepKind.CastAdmission` journal step (clock unchanged or explicit); **(Y)** Folded into next `Moment` step. *Mid-session removal:* **(R1)** Introduce-only mid-session (add/remove at creation); **(R2)** Also allow explicit mid-session depart/remove (`off-stage`). | **(1)+(X)** is fast, deterministic, cleanly replayable/truncatable, and never disrupts an open beat; **(2)** adds richer LLM backstory at the cost of a genesis pause mid-night. **(R1)** matches current request cleanly; **(R2)** adds departure lifecycle rules if an actor is mid-encounter. | **1 + X + R1** (with optional Review/LLM backstory hook as a clean follow-on if desired). |
| **DQ-17** | **Standing harness execution policy for situation suites & A-vs-B preset comparisons** | **(A)** Opt-in only: keep single-session default for ad-hoc checks, and allow explicit operator-authorized **named situation suites** (1 run per named situation) and **paired A-vs-B preset comparisons** (2 runs: A vs B, same seed); **(B)** Strict single-session-per-invocation only (operator invokes each case and each A/B half separately). | **(A)** Makes full situation & preset-sensitivity verification one clean, repeatable operator-approved command while still forbidding unapproved multi-seed sweeps; **(B)** strictly preserves the existing one-session wording in `AGENTS.md` at higher manual effort. | **A** — update `AGENTS.md` / `.github/copilot-instructions.md` in the same pass once ruled so the harness rule and D-527 validation contract agree. |
| **DQ-18** | **Required directed dyads for a newly added / introduced other man `M`** | **(A)** Required `(wife, M)` / `(M, wife)` **plus** `(husband, M)` / `(M, husband)` and `(existingOther, M)` / `(M, existingOther)` using chosen origin (or authored neutral-stranger origin for non-wife pairs); **(B)** Only `(wife, M)` / `(M, wife)` required; other pairs optional. | **(A)** Prevents `DRAMA-CEL-003` missing-dyad failures in `compete.*`, `rival.*`, and husband perception beats under no-fallback; **(B)** fewer fields to pick, but risks runtime missing-dyad errors in group/rivalry content. | **A** — explicit authored origin for `(wife, M)` and explicit authored origin (no guessed fallback) for husband/other pairs. |

---

## 7. Targeted Proof Matrix (Never Full Suite)

| Slice | Targeted Test Classes (`dotnet test DreamGenClone.Tests --nologo --filter ...`) | Mandatory Assertions |
|---|---|---|
| **Session-creation cast add/remove (`I-67`)** | `FullyQualifiedName~SessionCastBuilderTests\|FullyQualifiedName~DramaSessionCreationTests\|FullyQualifiedName~DramaSessionOptionsTests` | Add 2nd/3rd other man updates `ResolvedSetupJson` (`Cast`, `Pairs`, `StartPresence`), `AgentControl`, and `PresetOverrides` without touching catalog `ScenarioSetup`; removing an other man strips dangling pairs/presence/overrides; exceeding `maxOtherMen` fails `DRAMA-CFG-002`; wife/husband removal rejected; persona dangling check fails fast. |
| **Mid-session admission & replay (`I-68`)** | `FullyQualifiedName~CastAdmissionTests\|FullyQualifiedName~DramaReplayerTests\|FullyQualifiedName~ReplayRegressionTests\|FullyQualifiedName~DramaStepPlannerTests\|FullyQualifiedName~DramaWorkspaceCastAdmissionTests` | New man initialized with presets/dims/affect/needs/dyads/wardrobe/speech; `DramaStepKind.CastAdmission` commits atomically; `DramaReplayer.ReplayToAsync` matches every hash from step 0 through post-admission steps; steps without admission serialize byte-identically (`StateHash` unchanged); `OrderParticipants` succeeds at step `< m` (old cast) and `>= m` (expanded cast); `RetryStepAsync` rollback past admission removes admitted actor; open encounter does NOT auto-add admitted man to `ActiveOtherManIds`; v1 session fails `DRAMA-MIG-001`. |
| **Fresh-genesis live harness & preset comparison (`I-66`)** | `FullyQualifiedName~HarnessCommandLineTests\|FullyQualifiedName~DramaCommandTests\|FullyQualifiedName~DramaCreateRunnerTests\|FullyQualifiedName~SituationHarnessEvaluatorTests` | Fresh-genesis live mode creates app-visible session via `DramaSessionCreation` + `CreateGenesisDraftAsync` + `AcceptGenesisAsync` and runs Genesis Validation Gate; per-`AgentId`/slot preset overrides apply independently to Dean vs Sam (fails on old `Role == "other"` matcher); pinned-genesis regression mode stays intact; mid-session admission harness hook executes real `AdmitOtherManAsync`; situation evaluator emits `Pass`/`Fail`/`Inconclusive` (never `Pass` when situation never occurred); A-vs-B comparison flags `Identical` as failure and traces causal preset delta. |
