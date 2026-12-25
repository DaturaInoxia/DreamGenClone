# D-568 — Facade voice: full implementation plan (rev. 3)

Companion to [D568-FACADE-VOICE-CONVERSATION-DESIGN.md](D568-FACADE-VOICE-CONVERSATION-DESIGN.md) (concept,
rulings, and verified code evidence). This is the execution plan: every step, in order, with the exact site, the
change, and its proof. Steps 1–9 are the implementation; steps 10–12 are validation and trail.

**Status:** review-corrected and implementable; no code/content/pack change yet. The approved plan is the approval
unit: once the operator says go, execute it end-to-end, stopping only for a blocker or a scope change. The one
explicit approval gate is the migration-converter edit in Step 9B.

**Operator rulings (2026-12-25, rev. 3, with the review clarifications), binding:**

| # | ruling |
|---|---|
| R1 | **Layer A — the conversation:** an ordinary conversation at the character's own **normal volume** (deniable small talk about the surroundings — party, drinks, music, cards, husband's nearness), never talk about the act. The conversation *is* the added cover; the vocal band is **not** lowered. |
| R2 | **Layer B — whispered dirty talk:** minimal dirty talk about the act, **whispered**, interleaved with the conversation. A second spoken layer, not a replacement for Layer A. |
| R3 | Layer B vocabulary: **X2** — the body and the act named plainly, but whispered. |
| R4 | Layer B amount: **2** fragments per speaker per beat (authored ceiling, not a quota), never sustained talk. |
| R5 | Scope: **covered facades only** (frame Public + Covered, the D-549 reading). Exposed public facades unchanged. |
| R6 | **Live-cover release:** facade voice is active while the facade-scoped cover is in force; leaving cover restores the ordinary D-437 climb from the same baseline, and retaking facade cover can resume it. An ordinary private-room cover is not facade cover. This replaces the old "for the rest of the encounter" wording. |
| R7 | **The non-spoken channel stays:** breath, caught breath, body sound and the prose carry the act's weight at an authored intensity, including for a V0 speaker. |
| R8 | **Participants:** wife + every bound other man (including joiners); the husband only when bound and `HusbandRole.Participant`; outsider/known-watcher husbands and background roles keep ordinary speech. |

Superseded: rev. 1's vocal cap (V1) and whisper manner clause; rev. 2's "nothing explicit is ever spoken" (now
"nothing explicit is spoken at conversation volume").

---

## Step 1 — Domain: authored fields and validation

### 1A. `EngineSettings.SpeechSettings`

**File:** `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/EngineSettings.cs`

Append four **trailing nullable** fields after `AdorationArousalFloor` (XML docs + D-568):

```csharp
int? FacadeConversationCeiling = null,
int? FacadeWhisperCeiling = null,
int? FacadeWhisperAmount = null,
int? FacadeNonSpokenIntensity = null
```

Why nullable in the DTO: this prevents C# positional fixtures from fabricating authored zeros and keeps the frozen
migration converter source-compatible. Null is not a usable value: both validators below fail it by name. No
runtime fallback exists.

### 1B. `PayloadSchemaValidator`

**File:** `DreamGenClone.Domain/RolePlay/Drama/Catalog/PayloadSchemaValidator.cs`

In `ValidateEngineSettings` add a raw-JSON presence check on the `speech` object **when it is present**. This
preserves pre-existing scoped payloads that do not configure speech; it must not turn an optional speech block into
a new catalog-wide requirement. Inside a present speech object, require each of the four fields and assert
`JsonValueKind.Number` plus an integral value (not merely a CLR `0` that may have defaulted). Then range-check the
typed values:

- X/intensity fields 0–3;
- amount 0–5;
- existing `speech`-block values retain their current validation behavior.

Failures use the validator's existing `DRAMA-SEED-001` `Invalid(kind, entryId, field, reason)` path, naming
`speech.facadeConversationCeiling`, etc. The runtime's whole-speech-block guard remains `RequireSpeechSettings`;
it runs only when speech behavior is requested and stays unchanged in location and meaning.

### 1C. `DialoguePlanner.ValidateSettings`

**File:** `DreamGenClone.Domain/RolePlay/Drama/Director/DialoguePlanner.cs`

Require each `int?` to be non-null and in range, throwing the existing `DRAMA-CFG-002` `Invalid(...)` with the
exact field name. Add a non-null helper; do not read `.Value` until validated. `RequireSpeechSettings` remains the
whole-block guard.

**Proof:** `PayloadSchemaValidatorTests`, `DialoguePlannerTests`, and `PackValidityTests` fail until all three
surfaces agree.

## Step 2 — Domain: `FacadeVoice` reader (new)

**File:** `DreamGenClone.Domain/RolePlay/Drama/Director/FacadeVoice.cs` (new)

Implement this exact pure API:

```csharp
public static bool DrawCondition(EncounterFrame? frame);
public static bool AppliesTo(EncounterFrame? frame, string? role);
public static bool CoverHolds(
    IReadOnlyList<Fact> facts, string wifeId, IReadOnlyList<string> otherManIds);
public static bool Active(
    SpeechMode mode, EncounterFrame? frame, string? role,
    bool facadeCoverHolds, bool isOpeningBeat);
```

Rules:

- `DrawCondition`: Public + Covered only; null/legacy axes false.
- `AppliesTo`: `DrawCondition(frame)` and the binding-slot role is wife, an other-man pool role, or husband with
  `HusbandRole.Participant`. The caller is the bound-agent path, so an unbound agent is never passed.
- `CoverHolds`: the caller resolves the bound wife id and distinct nonblank bound other-man ids from the binding
  map; fail `DRAMA-CFG-003` if a flagged mode exists with no bound wife. Iterate the other ids; true if the wife
  and one other share a **currently active facade-scoped** cover via `FacadeCover.IsFacadeScopedCover`. Do not
  use `HasCoverInForce`, which would include ordinary private-room cover.
- `Active`: unflagged → false. Opening beat → require a Public+Covered frame and eligible role, then true
  (D-544: the room cover makes the opening act legal before the cover fact commits). Continuation → require frame
  and axes; if flagged mode has no frame → `DRAMA-CFG-003`; non-facade frame/ineligible role → false; otherwise
  return `facadeCoverHolds` (R6 live-cover).

Doc comment cites R1–R8 and D-549/D-544/D-521/D-523/D-540. Add unit coverage for every branch.

## Step 3 — Domain: `SpeechMode` carries the facade flag

**File:** `DreamGenClone.Domain/RolePlay/Drama/Director/SpeechMode.cs`

- Append `bool FacadeVoice = false` **after** `EncounterId` to preserve all positional callers.
- `Args.FacadeVoice = "facadeVoice"`.
- `ToFact`: write only when true as `1m`. False/omitted for every ordinary fact.
- `FromFact`: absent false; numeric 0 false; numeric 1 true; any other number/type fails `DRAMA-CFG-003` naming
  the fact id and arg. Do not use a string bool parser.
- Document that absence is legitimate legacy history, not a substitute for a missing configuration.

## Step 4 — Domain: `DialoguePlanner`

**File:** `DreamGenClone.Domain/RolePlay/Drama/Director/DialoguePlanner.cs`

- Append optional `bool facadeVoice = false` to `Baseline` after the two draws. Do not alter the random call
  number, stream names, draw order, or band formulas; set `SpeechMode.FacadeVoice`.
- Append optional `bool facadeVoiceHolds = false` to `Beat` after `rungLabel`.
- Extend `SpeechBeat` with these trailing defaults (existing positional callers keep compiling):

```csharp
bool FacadeVoice = false,
int Whisper = 0,
int WhisperExplicit = 0,
int NonSpokenIntensity = 0
```

Add private `FacadeBeat(...)` called only after the existing required-setting/rung/arousal handling:

1. Vocal = `Math.Clamp(mode.VocalBaseline, profile.VocalMin, profile.VocalMax)` (no climb).
2. Explicit = `Math.Max(profile.ExplicitMin, new[] { mode.ExplicitBaseline, profile.ExplicitMax,
   settings.FacadeConversationCeiling!.Value, ceiling }.Min())`. No arousal climb enters it.
3. Whisper explicit = `Math.Max(profile.ExplicitMin, new[] { settings.FacadeWhisperCeiling!.Value,
   profile.ExplicitMax, ceiling }.Min())`.
4. Whisper count = `vocal == 0 || whisperExplicit == 0 ? 0 : settings.FacadeWhisperAmount!.Value`.
5. `AdorationPermitted=false`, `HusbandReferencePermitted=false`, `FacadeVoice=true`,
   `NonSpokenIntensity=settings.FacadeNonSpokenIntensity!.Value`.

When the flag is false, the existing ordinary branch must remain byte-for-byte the same behavior:
`FacadeVoice=false`, `Whisper=0`, `WhisperExplicit=0`, `NonSpokenIntensity=0`, and the existing climb/clamps and
content-floor logic.

No stage, counter, beat index, arc, or C# policy literals (I-18/no fallback).

## Step 5 — Domain: `SpeechBands`

**File:** `DreamGenClone.Domain/RolePlay/Drama/Director/SpeechBands.cs`

- Add `FacadeConversationVocalWord(int band)` covering V0–V5; V0 is wordless, V1 sparse; V2–V5 rise in amount
  but only ever about ordinary surroundings/normal conversation at the character's band.
- Add `FacadeRules(int nonSpokenIntensity)` returning the common rules once:
  - Layer A: ordinary, answered conversation about the surroundings, at the printed V band;
  - Layer B: whispered fragments only, under the cover, at each speaker's printed count and X band; maximum,
    not a quota; nothing at conversation volume;
  - non-spoken: map 0–3 to prose-only, breath/caught breath, breath+body+bitten-off fragment, sustained explicit
    non-spoken emission; no extra quoted lines;
  - Line-Once applies to both spoken layers.
- Add `AudibilityLine(int maxVocal, bool facadeConversation = false)`: the existing one-arg behavior must stay
  exact; facade variant says normal conversation carries per `maxVocal` physics while whispers/non-spoken sound
  stay under cover. V0 callers pass `facadeConversation=false`.
- Add a `FacadeLine(speaker, beat)` branch called by `Line` when `beat.FacadeVoice`:
  - validate speaker role/V/X with the existing rules; do not render the ordinary V/X/adoration/husband-reference
    bullets;
  - print `Facade conversation (V…): {FacadeConversationVocalWord}`;
  - print `Conversation vocabulary (X…): {ExplicitWord}` with the explicit subject boundary (ordinary
    surroundings only, never the act/body);
  - if `Whisper > 0`, print `Layer B — whispered fragments (max {Whisper} this beat, X{WhisperExplicit} - …):
    {ExplicitWord}`; if zero, print that no whispered fragment is available this beat.
- Keep the ordinary `Line` branch byte-identical for all other beats. No phrase library/example lines.

## Step 6 — Domain: watcher hearing clause

**File:** `DreamGenClone.Domain/RolePlay/Drama/Director/ContractBuilder.cs`

Add `WatcherPovFacadeSpeechClause` beside the existing watcher speech constants. It must state: ordinary
conversation reaches him at the room-physics level; the act remains masked by the cover; whispered fragments and
non-spoken sound do not reach him as intelligible words.

Update the existing watcher clause selection at ~2929:

1. `silent` → existing no-speech clause;
2. flagged `SpeechBeat` with V>0 → facade clause;
3. V0–V1 → existing muffled clause;
4. otherwise existing speech clause.

A flagged all-V0 beat falls through to the existing muffled clause unless silent; do not invent conversation.
No other watcher contract, sighting, stance, position, or POV change.

## Step 7 — Web: frame-aware draw and beat wiring

**File:** `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs`

### 7A. Draw sites (~1418–1432)

- `PendingSpeechModes`: add `EncounterFrame? frame` and extract an agent→binding-slot map from `bindings`.
  `DrawSpeechModesForAgents` takes the map plus the frame; it evaluates `FacadeVoice.AppliesTo(frame,
  bindingRole)` per agent — **never `agent.Role`** — and passes it to `DialoguePlanner.Baseline`.
- `PendingJoinSpeechModes`: add `EncounterFrame? frame` and pass the joining man's pool slot (`other`/`other2`)
  and frame through the same drawer. The join's eligible roles are already constrained to other men by
  `PendingJoinSpeechModes`; `AppliesTo` remains the one eligibility predicate.
- Opening call passes `pendingFrame`; join call passes `sceneContext.Frame`. The frame is already resolved
  ~1359–1373; do not resolve another one.

### 7B. `SpeechBandsFor` (~3470)

Add **one trailing optional** `EncounterFrame? encounterFrame = null`. Existing test callers stay valid.

- Resolve bound `wifeId` from `DramaRoles.Wife`, distinct bound `otherIds`, and a per-agent **binding role** by
  iterating bindings rather than assuming `agent.Role` is the pool slot. Build an id→role map so `other` and
  `other2` both work.
- Compute `facadeCoverHolds` once from `state.Facts`, `wifeId`, and `otherIds` via
  `FacadeVoice.CoverHolds(state.Facts, wifeId, otherIds)`.
- Per speaker after the existing mode resolution:
  `facadeVoiceHolds = FacadeVoice.Active(mode, encounterFrame, bindingRole, facadeCoverHolds, isOpening)`;
  pass it to `DialoguePlanner.Beat(..., facadeVoiceHolds)`.
- Add `encounterFrame` to the required check before computing: a flagged mode with no frame must fail via
  `FacadeVoice.Active`, not be silently ordinary.
- The live call at ~1693 passes `pendingFrame ?? encounterFrameForSituation`; opening uses pending, continuation
  uses the frame already resolved for the step. Watch out: `pendingFrame` is null on continuation, and
  `encounterFrameForSituation` equals the open frame.
- Preserve the existing `isOpening` argument: `sceneBrief.SceneOpens` in the live path and
  `plan.Brief is { SceneOpens: true }` on retry. Do not infer opening from `pendingFrame`, which is null on a
  fixture/private path.

### 7C. Retry

**File:** `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.Retry.cs`

The retry's `SpeechBandsFor` call (around line 267) must pass the same frame as the first render. It has
`plan.EncounterFrame` only for the opening. After `driftState` has been rebuilt and `catalog` loaded, create:

```csharp
var retryScene = SceneSelectionContext.For(
    driftState.Facts,
    driftState.Agents.Values.ToList(),
    stepIndex,
    catalog.Engine.RequirePostEncounter());
var retryFrame = plan.EncounterFrame ?? retryScene.Frame;
```

Then pass `retryFrame` as the new trailing `SpeechBandsFor` argument. Do not call `ResolvePendingFrame`, `SceneBudget`,
or any policy resolution from the retry path — the frame must be the same journaled frame the first render read. If
the first-render path used a frame and the retry cannot find it, a flagged mode fails by name rather than degrading.

Keep the existing `isOpening: plan.Brief is { SceneOpens: true }` argument unchanged. Retry mode resolution must
continue to use `plan.SpeechModes` (opening) or committed `speech-mode` facts (continuation); the frame argument does
not alter that path.

## Step 8 — Web: scene prompt facade surface

**File:** `DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaScenePromptBuilder.cs` (~798–860)

- Track separately: `anyFacadeVoice`, `anyOrdinaryVoice`, `facadeConversation`, `ordinaryMaxVocal` and
  `facadeMaxVocal`, based on the **same speakers actually rendered**. Do not reuse a max from a speaker group
  that has no line in this section.
- Keep the existing per-speaker `SpeechBands.Line` call; it branches on the beat.
- Print the ordinary `CompositionRule` only when a non-facade speaker was rendered; print
  `SpeechBands.FacadeRules(maxNonSpokenIntensity)` once when any facade speaker was rendered. Wording must make
  each rule apply only to its covered speakers so mixed scenes do not conflict.
- Keep `LineOnceRule` once.
- Audibility: when facade speakers rendered, use `SpeechBands.AudibilityLine(facadeMaxVocal,
  facadeConversation)`; if ordinary speakers also rendered, append the ordinary audibility for
  `ordinaryMaxVocal` with labels that distinguish the two groups. A facade-only section with facade V0 passes
  `facadeConversation:false` and must not fall back to an ordinary max of 0 to invent conversation. An
  ordinary-only section calls the existing one-argument overload and stays byte-identical.
- Budget: keep the existing guard. The common rules are printed once, specifically to keep
  wife+two-men+participating-husband under 4000. Add a budget test rather than changing the budget.

## Step 9 — Content, editor, fixtures, pack

### 9A. Author the engine values

**File:** `content/drama/EngineSettings/engine.md` (`speech` block)

```json
"facadeConversationCeiling": 1,
"facadeWhisperCeiling": 2,
"facadeWhisperAmount": 2,
"facadeNonSpokenIntensity": 2
```

### 9B. Migration converter consistency — explicit approval gate

`EngineContentConverter` creates `SpeechSettings` without the four values. The repository's migration freeze means
the converter may not be edited without the operator explicitly asking for that source change. There is no
"ship without the converter" option: regeneration would omit required values and produce an invalid engine
payload.

**Approval gate:** when the operator says go, ask them to explicitly include the narrow converter edit if it was not
already named. Then:

- add the same four values (1, 2, 2, 2) in `EngineContentConverter.Engine()`;
- update `EngineContentConverterTests` so the generated engine speech policy matches the authored values and
  validates through both validators;
- do not change any other converter behavior.

If that approval is not given, stop before content/runtime implementation and report the block; do not weaken
validation to accommodate a stale generated payload.

### 9C. Editor surface

**File:** `DreamGenClone.Web/Application/RolePlay/Drama/Editors/DramaKindDescriptors.cs`

Add four required fields to the `EngineSettings()` "Speech progression" section with 0–3 / 0–5 ranges and
help text matching §3.2. This is the UI-backed configuration surface required by the RP rules.

### 9D. Tests and fixtures

- Update the `PurposeBuiltEditorWiringTests.EngineSettings` JSON fixture's `speech` object with the four fields.
  The raw-JSON validator requires them, so this fixture must not be left stale.
- Update every canonical test `SpeechSettings(...)` construction used by speech tests to include the four values
  explicitly (for example the `DialoguePlannerTests.Settings` and `Engine()` fixture). Do **not** rely on a
  modification of `DramaStepOrchestratorTests.BuildEngineSettings` (that is a single-use private helper, not a
  shared fixture): add the keys only to the `engineSettings:` argument at each construction that actually exercises
  speech, or pass a fully populated `Speech` alongside the existing `EngineSettings` override. Preserve the current
  arousal/climb values and assert the old ordinary behavior is unchanged.
- Keep one negative test that omits a required field. Because the DTO members are nullable, compile-time fixtures
  cannot accidentally subtract values that the JSON is expected to author.
- Add a dedicated pack-validity assertion: `engine.Payload.Speech` carries the four expected authored values.

### 9E. Rebuild the manifest and validate the pack

**Files:** `content/drama/EngineSettings/engine.md`, `content/drama/pack.json`

Run from the repo root (the harness regenerates the manifest; never hand-edit its hash/count/timestamp):

```powershell
dotnet run --project DreamGenClone.SessionHarness -- pack-manifest --dir content/drama --version 2.0.8
dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~PackValidity"
```

Record the resulting pack count/hash and the eventual `drama-seed` report in the docs. Do not seed the live DB or
restart/publish the app as part of this docs plan; that belongs to the explicitly requested implementation run.

## Step 10 — Tests (targeted only)

| test | proves |
|---|---|
| new `FacadeVoiceTests` | Public+Covered eligibility for wife/other/participant husband; Private, Exposed, outsider husband, background and null/legacy frame false; live facade cover true, ordinary cover false, release false, retake true; flagged mode with no frame fails `DRAMA-CFG-003` |
| `DialoguePlannerTests` | baseline draws/flags unchanged; facade V stays unclimbed; Layer A/B X ceilings (character + rung) and whisper count independent of `ExplicitMax`; V0/X0 gives no whisper but retains non-spoken; adoration/husband-reference inactive; release restores ordinary climb; nullable/missing/out-of-range settings fail `DRAMA-CFG-002` |
| `SpeechModeFactTests` | `facadeVoice` 1 round-trip and false omission; legacy absence false; string/boolean/2 fails `DRAMA-CFG-003` naming the fact + arg |
| `SpeechBandsTests` | facade surface replaces ordinary bullets only when flagged; V0 wordless; whisper count/X and non-spoken 0–3; audibility ordinary/facade/V0; unflagged output unchanged |
| orchestrator tests | opening flags exactly the eligible bound speakers; participant husband only; joiner receives the flag with unchanged stream order; `other2` uses its binding slot (not `agent.Role`); live cover/release/retake; retry uses the first-render frame |
| `DramaScenePromptBuilderTests` | facade rules once, ordinary rule only for ordinary speakers, no contradictory facade adoration; V0 facade audibility; mixed speakers and budget |
| `WatcherPovContractTests` | facade hearing clause; whispered words stay out; no-speech/V0–V1/ordinary loud/no-band paths unchanged |
| `PayloadSchemaValidatorTests` | when a speech block is present, each missing field/non-integer value/out-of-range fails `DRAMA-SEED-001` naming `speech.<field>`; a payload without a speech block is untouched; `engine` must carry the block |
| editor wiring | `EngineSettings()` descriptor exposes the four fields; fixture valid |
| `EngineContentConverterTests` | if approved: converter values match engine.md and validate through both validators |
| `PackValidityTests` | the engine payload has the four authored values; manifest entry count/hash agree |

Build first. Then run (per the targeted-tests rule; never the full suite):

```powershell
dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~FacadeVoice|DialoguePlanner|SpeechMode|SpeechBands|DramaStepOrchestrator|SharedEncounterLifecycle|WatcherPovContract|DramaScenePromptBuilder|PurposeBuiltEditorWiring|PayloadSchemaValidator|PackValidity|EngineContentConverter"
```

Pre-existing reds are reported separately, never presented as this change's. All tests introduced for D-568 must
pass. Acceptance is not reached if any new test is skipped/disabled.


## Step 11 — Same-pass documentation (hard rule)

- `D437-DIALOGUE-DURING-SEX.md` — new "Facade voice (D-568)" section: the two spoken layers, the non-spoken
  channel, the live-cover release, the participant scope, and the rev. 1/rev. 2 supersession.
- `DRAMA-BACKLOG.md` — D-568 status → IMPLEMENTED with the test evidence and the pack version/hash.
- `HOLISTIC-STATE-2026-11-29.md` — §2/§4 re-stamp in the same pass.
- `DECISIONS.md` — append all eight rev. 3 rulings, including the two review clarifications (append-only; no
  history rewritten).
- `ENCOUNTER-ENGINE-REFERENCE.md` — one line in the speech/encounter subsection: while a covered facade's
  facade-scoped cover holds, its spoken channels are conversation + whispered fragments and the non-spoken
  channel carries the act; leaving cover restores ordinary D-437 speech, retaking facade cover can resume it.

## Step 12 — Acceptance

One operator-requested session (DQ-17 = A, `--runs 1`) containing a covered facade encounter:

1. On the opening beat and while the facade-scoped cover holds, the pair hold ordinary conversation at their own
   normal volume (party/drinks/music/cards/husband's nearness), interleaved with at most two whispered fragments
   per speaker at the resolved X vocabulary. Nothing explicit is said at conversation volume; breath/body sound
   carries the rest.
2. The built SPEECH section has the facade speaker blocks, the common facade rules, the non-spoken
   instruction, and the facade audibility line — with no contradictory ordinary V/adoration bullet.
3. Leave cover: the next beat returns to the ordinary D-437 climb/full content. Retake facade cover: the facade
   mode can resume (R6 live-cover). Route into a private room: it must not be read as live facade cover.
4. Where a watcher position already exists (D-568 does not create one for a covered facade whose pair is
   `Hidden`), its covert hears ordinary conversation at room-physics volume and does not receive the whispered
   words; his stance/sight/position are unchanged. Verify no new WatcherPov appears.
5. An Exposed facade or an outsider husband keeps ordinary speech. A participating husband gets the facade
   surface only when eligible.

The journaled facts, built prompt, and page are the acceptance evidence. Tests alone do not close D-568.

---

## Order of work

1 → 2 → 3 → 4 → 5 → 6 → 7 → 8 → 9 → 10 → 11 → 12. Steps 1–9 are one approved run; the implementer executes it
to completion without re-asking between steps, stopping only for a blocker or a scope change. The Step 9B
converter edit is part of the plan's approval gate: the operator must explicitly include it when saying go; if it
is refused, stop before touching code and report the blocker.

## Out of scope

- Exposed public facades (R5).
- Act/route/budget/gate/frame/scene-kind/perception/extraction changes.
- Watcher stance, sight, or POV selection changes (only the hearing clause consumes the existing bands).
- D-371 stop clause / D-406 no-speech precedence (unchanged; silent beats get no SPEECH section).
- Line-Once redesign (unchanged; it now governs both spoken layers).
- Rev. 1's vocal cap and rev. 2's all-non-spoken act (superseded, not kept dormant).
- Any change to migration converter behavior beyond the four approved values.
