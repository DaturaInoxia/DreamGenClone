# D-568 — Facade voice: the pair hold a normal conversation and whisper minimal dirty talk under cover

**Status:** DESIGNED rev. 3 — review-corrected and implementable; no code/content/pack change yet.
**Date:** 2026-12-25 (rev. 3 review: participant scope, live-cover release, and the complete prompt/data/watcher contract).
**Backlog:** D-568 ([DRAMA-BACKLOG.md](DRAMA-BACKLOG.md)).
**Plan:** [D568-FACADE-VOICE-CONVERSATION-PLAN.md](D568-FACADE-VOICE-CONVERSATION-PLAN.md) (12 steps).
**Builds on:** D-437 (speech axes, `speech-mode` fact, rulings 5/6/7/10), D-512 (adoration ladder), D-525
(husband-reference axis), D-521/D-523/D-540 (facade cover facts and their scope), D-544/D-545 (covered-facade
contract staging), D-549 (Public+Covered is the facade reading).

> **Review result.** Rev. 3's concept is sound, but its first execution draft was not complete: Layer B's resolved
> vocabulary and the non-spoken intensity had no runtime carrier, ordinary V/X instructions would contradict the
> facade layers, the change would have flagged an outsider husband, a route into a private room could be mistaken for
> renewed facade cover, and the watcher was left with the ordinary-speech clause. Those gaps are corrected below.
> The implementation remains a speech-only slice.

---

## 1. Operator concept and rulings

**Concept (operator, 2026-12-25):** when the encounter is a facade — people nearby, the pair doing the act behind
cover — their dialogue must be modified. Currently they perform dirty talk as if they were alone. They pretend to
be having a "normal" conversation, still at normal volume, adding to the facade cover — and on top of that they
can do **minimal dirty talk, whispered**.

**Rulings (operator, 2026-12-25, rev. 3):**

1. **Layer A — the conversation.** The pair hold an ordinary conversation at their own character's **normal
   volume**: deniable small talk about the surroundings (the party, the drinks, the music, the cards, the
   husband's nearness), never a description of what they are actually doing. The conversation *is* the added
   cover. The vocal band is **not** lowered — the character's own authored range governs it.
2. **Layer B — whispered dirty talk.** Minimal dirty talk about the act, **whispered**, interleaved with the
   conversation. It is a second spoken layer, not a replacement for Layer A.
3. **Layer B vocabulary: X2** — explicit anatomy and the act named plainly, but whispered and minimal.
4. **Layer B amount: 2** — a few whispered fragments per beat (authored ceiling), never sustained talk.
5. **Scope: covered facades only.** Public + Covered frame. The uncovered public facade (Exposed) is out of scope.
6. **Live-cover release (review clarification, 2026-12-25).** Facade voice is active while the encounter's
   **facade-scoped cover** is in force. Leaving the cover ends it; retaking the same kind of facade cover can
   resume it. An ordinary cover taken later in a private/routed room does **not** restart it. This supersedes
   rev. 3's earlier "for the rest of the encounter" wording. It remains state-driven, with no stages, counters or
   beat numbers (I-18).
7. **The non-spoken channel stays.** Breath, caught breath, body sound and the prose carry the act's weight at an
   authored intensity, alongside the two spoken layers.
8. **Participants (review clarification, 2026-12-25).** The mode is stamped for the **wife and every bound other
   man** (including joiners), plus the **husband only when he is a bound participant**
   (`HusbandRole.Participant`). A bound outsider/known-watcher husband and any background role keep ordinary speech.

Superseded (kept for the trail): rev. 1 capped the vocal band at V1 and delivered a whisper manner clause on a
capped band; rev. 2 dropped the vocal cap and made the act entirely non-spoken. Rev. 3 keeps rev. 2's Layer A and
adds Layer B and the non-spoken channel.

## 2. Current state (verified)

- [code] Speech is D-437: every character carries a `speechProfile` (`SpeechProfile.cs`: VocalMin/Max 0–5,
  ExplicitMin/Max 0–3, adoration, husbandReference). At the encounter's opening the orchestrator draws a seeded
  per-actor baseline into a `speech-mode` fact (`DramaStepOrchestrator.PendingSpeechModes` →
  `DialoguePlanner.Baseline`, profile range + two seeded draws only). Each beat's band is
  `DialoguePlanner.Beat`: baseline + arousal climb + hesitant pull + finish climb, clamped to the character range,
  X additionally capped by the rung's `SpeechExplicitnessCeiling`.
- [code] **Nothing in that chain reads the encounter's setting, exposure or cover.** The `encounter-frame` fact
  carries the axes (`EncounterFrame.ToFact` writes `setting`/`exposure`; `EncounterAxes` validates
  Public ⇒ exposure ≠ None), and D-549 established Public+Covered as the facade reading
  (`ActSituationDerivation.cs` lines 24/291). The orchestrator resolves `pendingFrame` (opening) or
  `sceneContext.Frame` (open encounter) at `DramaStepOrchestrator.cs` ~1359–1373, **before** the speech-mode draw
  at ~1414–1432 — the signal is in hand and ignored.
- [code] The spoken line is built by `SpeechBands.Line(speaker, beat)`: a V bullet (`VocalWord`), an X bullet
  (`ExplicitWord`), an adoration bullet and (other man only) a husband-reference bullet; above them
  `CompositionRule` and `LineOnceRule`, below them `AudibilityLine(maxVocal)`. The scene prompt renders that block
  between the wardrobe and the handoff (`DramaScenePromptBuilder.cs` ~798–860).
- [code] Ordinary `VocalWord` is not facade-safe: V0 forbids all words, while V2/V4/V5 direct words at what the
  speaker feels/wants/is doing. Printing it and then appending "ordinary conversation only" would give the writer
  contradictory instructions. Facade-flagged speakers therefore need a dedicated surface, not extra clauses after
  the ordinary bullets.
- [code] Audience-awareness exists only at output: `SpeechBands.AudibilityLine(maxVocal)` (room physics) and the
  watcher's hearing clause (`ContractBuilder.PairVocalBand` → V0–V1 selects `WatcherPovMuffledSpeechClause`,
  D-437 ruling 6). A V4 facade speaker currently prints "They are loud: the words carry past the room plainly"
  behind the cover, and the watcher is told to write "what she says" without distinguishing conversation from
  whisper.
- [code] Cover state is journaled: the opening facade act commits `cover` (facade-scoped, D-521/D-523),
  `cover-change` and `set(dyad(...).concealment, 50)` (`FacadeCover.Effects`); leaving cover writes
  `cover-change ... to: 'none', how: 'left'` (`SceneBoundary.cs` ~2008–2032, D-540). `FacadeCover.IsFacadeScopedCover`
  reads the **currently active** facade-scoped cover; `HasCoverInForce` deliberately also sees ordinary covers and
  is therefore too broad for this feature.
- [code] `FacadeCover.Effects` supports a participant-set cover and has an `includeHusband` option; the normal
  opening path does not include an audience husband. Speech eligibility must therefore key on the frame's
  `HusbandRole`, not on whether the husband happens to share the pair's cover.
- [code] A covered facade is normally `SceneStance.Hidden`, and the watcher POV is only bound for
  `SceneStance.Watches` (D-534/D-544, `DramaStepOrchestrator` ~1700-1735). D-568 must not invent a watcher
  POV merely to prove the whisper masking; the hearing clause applies only where the existing stance already
  binds one.
- [code] `SpeechBeat` is constructed directly by tests and fixtures (33 positional call sites) and by
  `DialoguePlanner`; adding mandatory positional members would create noisy breakage. New scalar fields must be
  appended with defaults. `SpeechSettings` is constructed positionally in three test files and in
  `EngineContentConverter`; the frozen converter must stay compiling without changing conversion behavior.
- [code] `DramaKindDescriptors.EngineSettings()` currently exposes `speech.*` as the UI-backed policy surface.
  `PayloadSchemaValidator` does not currently require the speech block. The scene prompt's speech budget is
  4000 characters in the current pack; duplicating long clauses per speaker would threaten it.

## 3. Design

### 3.1 One signal source, two lifecycle points

The frame supplies **encounter identity** and the cover facts supply **live state**:

- Draw time: `FacadeVoice.DrawCondition(frame)` is true only for `Setting == Public && Exposure == Covered`.
  `FacadeVoice.AppliesTo(frame, role)` additionally requires an eligible speaker (R8). The orchestrator passes
  `pendingFrame` at opening and the open frame at `advance:join`; it does not re-derive settings or exposure.
- Continuation time: `FacadeVoice.Active(...)` re-reads the current frame and the live facade cover. There is no
  redraw, script, beat number, or second configuration source.

### 3.2 Authored data (no defaults)

`SpeechSettings` (`EngineSettings.cs`) gains four authored-required fields, appended after `AdorationArousalFloor`
so the existing semantic order stays clear. They are `int?` trailing members with **no runtime defaults**: the
nullable DTO shape keeps existing typed constructors source-compatible while `ValidateSettings` requires an authored
value; no fallback is substituted. The pack validator rejects missing/non-integer JSON
before a caller can treat a CLR zero as authored.

| field | type / validation | authored value | meaning |
|---|---|---:|---|
| `FacadeConversationCeiling` | required int 0–3 | 1 | Layer A vocabulary ceiling: deniable conversation, no anatomical naming. |
| `FacadeWhisperCeiling` | required int 0–3 | 2 | Layer B vocabulary ceiling before character/rung clamps (R3). |
| `FacadeWhisperAmount` | required int 0–5 | 2 | Layer B maximum fragments for one speaker in one beat (R4). 0 explicitly disables Layer B. |
| `FacadeNonSpokenIntensity` | required int 0–3 | 2 | Non-spoken output level (R7). 0 = prose only, 1 = breath/caught breath, 2 = breath + body sound + occasional bitten-off fragment, 3 = sustained explicit non-spoken emission. |

Authored in `content/drama/EngineSettings/engine.md` under `"speech"`:

```json
"facadeConversationCeiling": 1,
"facadeWhisperCeiling": 2,
"facadeWhisperAmount": 2,
"facadeNonSpokenIntensity": 2
```

There are **two validation layers**, with their existing responsibilities:

1. `PayloadSchemaValidator` checks the raw `speech` object's four fields **when the speech block is present**,
   asserting JSON-number/integer type before relying on CLR values, then checks all four ranges. A seeded
   `engine` entry must carry the block. A scoped payload that omits speech remains outside this new check: the
   current validator does not require a speech block there, and D-568 is not a catalog-wide behavior change. A
   supplied speech object can never omit one of the new fields. Its named payload failure is `DRAMA-SEED-001`,
   naming `speech.<field>` (the validator's existing contract).
2. `DialoguePlanner.ValidateSettings` checks the same ranges on the typed policy for callers that construct it
   directly and throws `DRAMA-CFG-002` naming the field. `RequireSpeechSettings` continues to fail when speech
   behavior is requested but the whole block is missing.

`EngineSettings.speech` remains the one policy source. No C# literal supplies any of the four values.
`DramaKindDescriptors.EngineSettings()` gains four required numeric fields so the policy is UI-backed; this is not
a hidden code-only control.

### 3.3 `FacadeVoice` — new pure reader

New `DreamGenClone.Domain/RolePlay/Drama/Director/FacadeVoice.cs`:

```csharp
public static bool DrawCondition(EncounterFrame? frame);
public static bool AppliesTo(EncounterFrame? frame, string? role);
public static bool CoverHolds(
    IReadOnlyList<Fact> facts, string wifeId, IReadOnlyList<string> otherManIds);
public static bool Active(
    SpeechMode mode, EncounterFrame? frame, string? role,
    bool facadeCoverHolds, bool isOpeningBeat);
```

- `DrawCondition`: `frame?.Axes is { Setting: Public, Exposure: Covered }`; null/legacy axes → false.
- `AppliesTo`: true when `DrawCondition(frame)` and the **binding-slot role** is `wife`, any
  `DramaRoles.IsOtherMan(role)`, or `husband` with `frame.Axes.HusbandRole == Participant`. Background/unknown
  roles are false. The orchestrator only calls it for a bound agent; an unbound role/agent has no mode. For a
  join, the binding role is the joining man's pool slot (`other2`, etc.).
- `CoverHolds`: true when the bound wife and **at least one** bound other man share a currently active
  facade-scoped cover. It delegates to `FacadeCover.IsFacadeScopedCover` for each `(wife, otherId)` pair and
  does not use `HasCoverInForce`, because an ordinary private-room cover is not evidence of a live facade cover.
  The encounter-level read is deliberate: a joiner must not lose facade voice merely because the opening cover's
  participant list was written before he joined.
- `Active`:
  - mode flag false → false (legacy and non-facade facts stay ordinary);
  - opening beat → requires the supplied `pendingFrame` to satisfy the draw condition and the role to be eligible,
    then true. The opening act is legal through the room cover before the cover fact commits (D-544);
  - continuation → requires a current frame. A flagged mode with no frame/axes is `DRAMA-CFG-003`, never a silent
    no-op. If the current frame is no longer Public+Covered, false; if the role is no longer eligible, false;
    otherwise returns `facadeCoverHolds` (R6 live-cover).

### 3.4 Draw-time flag, journaled on the mode

`DialoguePlanner.Baseline` gains an **optional trailing** `bool facadeVoice = false`. The random draws, their
stream/indices and the drawn V/X bands do not change. The returned `SpeechMode` carries the flag.

`SpeechMode` gains an optional trailing `bool FacadeVoice = false` **after** `EncounterId`, so every existing
positional caller keeps its meaning, plus `Args.FacadeVoice = "facadeVoice"`:

- `ToFact`: writes `facadeVoice: 1m` only when true. False and pre-feature facts omit it, preserving the legacy
  fact shape.
- `FromFact`: absent → false; numeric 0 → false, 1 → true; any other numeric value or non-numeric type →
  `DRAMA-CFG-003` naming the fact id and `facadeVoice`. This is the same 0/1 fact convention as
  `EncounterFrame` (FactArgs rejects booleans).
- Retries re-read the committed mode; they never redraw (D-437 ruling 5).
- A mode flag is only stamped for an `AppliesTo(frame, role)` speaker. An outsider husband therefore remains
  unflagged; absence for genuine pre-feature history is legitimate and is not a failure.

### 3.5 Per-beat model and state-driven release

`SpeechBeat` gains four **optional trailing** fields, in this order, so all existing positional constructors stay
valid:

```csharp
bool FacadeVoice = false,
int Whisper = 0,           // Layer B fragment ceiling for this speaker; 0 when Layer B is off
int WhisperExplicit = 0,   // resolved Layer B X vocabulary
int NonSpokenIntensity = 0;
```

`DialoguePlanner.Beat` gains one **optional trailing** `bool facadeVoiceHolds = false` after `rungLabel`. The
settings argument already carries the four authored values.

When `facadeVoiceHolds` is true for that speaker:

| channel | rule |
|---|---|
| Layer A amount/voice | `clamp(mode.VocalBaseline, profile.VocalMin, profile.VocalMax)` — **unclimbed**. Hesitant/finish/arousal do not change it, and the band itself is not lowered. |
| Layer A vocabulary | `min(mode.ExplicitBaseline, profile.ExplicitMax, settings.FacadeConversationCeiling, rungCeiling)`, then the profile floor is applied; no arousal climb enters it. No adoration or husband-reference content is active. |
| Layer B count | `settings.FacadeWhisperAmount`, except 0 when Layer A vocal is V0 or the resolved Layer B vocabulary is X0. The count is **not** derived from `ExplicitMax` (X range and fragment count are different units). |
| Layer B vocabulary | `min(settings.FacadeWhisperCeiling, profile.ExplicitMax, rungCeiling)`, then the profile floor is applied. Thus R3's X2 is a ceiling, never an override of the character or rung. |
| Non-spoken | `settings.FacadeNonSpokenIntensity`, independent of V0 and of Layer B's count. |
| Flags | `FacadeVoice = true`; `Whisper` and `WhisperExplicit` are as resolved above. |

When it is false — cover left, non-facade frame, ineligible speaker, or an unflagged mode — the **existing**
arousal/hesitant/finish climb, rung ceiling, profile clamp and content allowances execute unchanged from the same
journaled baseline. `FacadeVoice=false`, `Whisper=0`, `WhisperExplicit=0`, `NonSpokenIntensity=0`.

V0 remains wordless (D-437): it gets no conversation or whisper fragments, but it still receives the configured
non-spoken direction. This avoids the contradiction between `VocalWord(0)`'s "no words at all" and a mandatory
conversation.

### 3.6 Prompt delivery — a facade surface, not contradictory extra bullets

`SpeechBands.Line(speaker, beat)` branches on `beat.FacadeVoice`:

- **Do not print the ordinary V/X/adoration/husband-reference bullets for that speaker.** They are the wrong
  instruction surface (V0 forbids words; V2/V4/V5 encourage talk about the act; adoration must stay inactive).
- Print compact, speaker-specific resolved values:
  - `Facade conversation (V{beat.Vocal})` using a new `FacadeConversationVocalWord(band)` (0 wordless, 1 sparse,
    2 brief, 3 conversational, 4 full, 5 dominant) that describes ordinary conversation at the character's own
    level, never direct talk about the act;
  - `Conversation vocabulary (X{beat.Explicit} - …): {ExplicitWord(beat.Explicit)} This layer's subject is the
    ordinary surroundings, never the act, the body or what is happening under the cover.`
  - when `Whisper > 0`, `Layer B — whispered fragments (max {beat.Whisper} this beat, X{beat.WhisperExplicit} - …):
    {ExplicitWord(beat.WhisperExplicit)} Whispered only, never at conversation volume.`
- Keep `SpeechAdorationRules`/`SpeechHusbandReferenceRules` validation and the per-speaker V/X range guards; a
  malformed band fails by name, never clamps into a different instruction.

The common layer rules are printed **once per SPEECH section**, not duplicated per speaker, through
`SpeechBands.FacadeRules(int nonSpokenIntensity)`:

- Layer A is a believable ordinary conversation about the immediate surroundings, answered naturally at normal
  volume; for facade-flagged speakers it replaces the ordinary composition and content allowances and never
  describes the act.
- Layer B is interleaved whispered fragments under the cover, bounded by each speaker's printed count and X band;
  never sustained talk and never quoted at conversation volume. The fragment count is a maximum, not a quota.
- The non-spoken instruction maps the authored 0–3 value to prose-only / breath / breath+body sound+bitten-off
  fragment / sustained explicit non-spoken emission, always without extra quoted dialogue. No phrase library or
  example lines are added (D-437 rule).

`LineOnceRule` still applies to **both** spoken layers: a repeated alibi and a repeated whisper are the same
continuity defect.

**Budget follow-up (2026-12-31, session `e686b98e` step 6).** The mixed facade + ordinary section exceeded
`sectionBudgets.speech` (4101/4000) because the facade rules and the ordinary composition rule were both printed.
The composition rule now prints only for an ordinary speaker with a content axis (see §3.8), and the three shared rule
blocks are kept compact (composition 738, facade 679, Line-Once 241 chars) without dropping a tested instruction. The
budget stays 4000; no content-pack change.

`SpeechBands.AudibilityLine(int maxVocal, bool facadeConversation = false)` keeps the existing one-argument
behavior. The facade variant states what the room hears: ordinary conversation at the room-physics volume
represented by `maxVocal`, while whispered fragments and non-spoken sound stay under the cover and do not carry
as words. `facadeConversation` is true only when at least one **facade-flagged speaker has V>0**. The facade variant uses
the facade group's own `facadeMaxVocal`; a mixed section appends the ordinary group's own audibility from
`ordinaryMaxVocal`; a completely wordless V0 facade does not claim an audible conversation.

### 3.7 Orchestrator wiring (no new frame resolution path)

`DramaStepOrchestrator` changes only the speech path:

1. **Opening draw.** `PendingSpeechModes(..., pendingFrame)` passes the already-resolved pending frame through
   `DrawSpeechModesForAgents`. The drawer builds the agent→binding-slot map from `bindings` (not
   `agent.Role`), calls `FacadeVoice.AppliesTo(pendingFrame, bindingRole)` and passes the result to
   `DialoguePlanner.Baseline(..., facadeVoice)`. The draw order and stream indices are unchanged.
2. **Join draw.** `PendingJoinSpeechModes(..., sceneContext.Frame)` does the same for an accepted joining other
   man. It passes the joiner's binding pool slot (`other` / `other2`) to the same `AppliesTo` and remains
   limited to joining other men, as D-527 Phase 4 defines.
3. **Beat bands.** `SpeechBandsFor(..., EncounterFrame? encounterFrame)` gains one trailing optional parameter.
   It resolves the bound `wife`, bound `other*` role list, and each speaker's binding-slot role from `bindings`. It
   computes `facadeCoverHolds = FacadeVoice.CoverHolds(state.Facts, wifeId, otherIds)` once per beat, then
   `FacadeVoice.Active(mode, encounterFrame, bindingRole, facadeCoverHolds, isOpening)` per speaker, and passes the
   result to `DialoguePlanner.Beat(..., facadeVoiceHolds)`.
   - Live opening call: `pendingFrame`.
   - Live continuation call: `encounterFrameForSituation`, which is resolved once earlier in the step.
   - Retry call: `plan.EncounterFrame` for an opening; for a continuation, the open frame read by the
     already-reconstructed `sceneContext`. The retry must not resolve a different frame policy.
   - Existing tests that pass no frame retain ordinary behavior.
4. **SpeechBandsFor does not mutate state and does not reuse a previous beat's mode.** It reads the committed
   `speech-mode` per the existing D-437 path, including the joiner's pending mode on the join beat.

### 3.8 Scene and watcher delivery — one computation, three consumers

`DramaScenePromptBuilder`:

- tracks `anyFacadeVoice` and `anyOrdinaryVoice` from the values actually rendered;
- prints the ordinary `CompositionRule` only for non-facade speakers (a true facade-only section must not be
  contradicted by "adoration must happen in the spoken lines") **and only when a non-facade speaker carries a non-None
  adoration or husband-reference allowance**. A mixed section whose only ordinary speaker is a wordless V0 husband
  with no content axis prints no composition rule: its ~1,000-character axis text was dead weight and made the
  3-speaker mixed section 4101 chars, over `sectionBudgets.speech` 4000 (`DRAMA-BUD-001`, session `e686b98e` step 6).
  A mixed section with an ordinary content axis prints the ordinary rule once and the facade rule once;
- computes `facadeConversation = speechBands.Any(b => b.FacadeVoice && b.Vocal > 0)` and **separate maxima**:
  `facadeMaxVocal` from facade speakers and `ordinaryMaxVocal` from ordinary speakers. A facade-only section calls
  `AudibilityLine(facadeMaxVocal, facadeConversation)`; a mixed section appends the ordinary audibility using
  `ordinaryMaxVocal`, labeled by group. It must never use a max from a group that printed no line: a V0-only
  facade section passes `facadeConversation:false`, and an ordinary-only section keeps the one-argument overload;
- leaves `maxVocal` as ordinary room physics from the printing speakers, so a multi-man/participation fact does
  not invent a voice.

`ContractBuilder` gains one facade-specific watcher clause, selected from the same `SpeechBeat` values:

- `WatcherPovFacadeSpeechClause`: he hears their ordinary conversation at a volume matching the loudest
  conversation band; the covert act is masked by the cover and the whispered fragments/breath do not reach him
  as intelligible words. No sight/stance knowledge is added.
- Selection precedence: `silent` → existing no-speech clause; otherwise any `FacadeVoice && Vocal > 0` → facade
  clause; otherwise existing V0–V1 muffling; otherwise existing full speech. The no-speech, silent and ordinary
  paths are unchanged.
- A covered pair normally has no watcher POV at all (D-534/D-544 hide them and the stance is `Hidden`); the
  facade clause is used only on beats where a watcher position already exists. D-568 does not create one.
- This is **not** a watcher-POV redesign: no sight, stance, presence, discovery, or participation change.

### 3.9 Scope and precedence

- R8 governs who gets the flag; the guest/background speakers are never mutated.
- D-371 stop clause and D-406 no-speech still beat the mode for that beat (D-437 ruling 7): a silent beat keeps its
  silent rules and gets no SPEECH section at all (existing behaviour, unchanged).
- Line-Once (D-437 ruling 10) applies to both spoken layers.
- No act/route/budget/gate/frame/situation/perception/extraction change. The engine's manager-pick law and the
  encounter ladder are untouched.
- Exposed public facades (R5), ordinary/non-facade encounters and pre-feature `speech-mode` facts stay ordinary.

## 4. Data-model summary

| surface | change |
|---|---|
| `EngineSettings.speech` (`SpeechSettings`) | + four required fields (0–3 X/intensity, 0–5 amount), appended after `AdorationArousalFloor` |
| `EngineSettings.speech` payload + editor | raw-field presence/integer validation; four `DramaKindDescriptors` fields; pack content + manifest |
| `speech-mode` fact | + optional numeric `facadeVoice` arg; written only for an eligible facade mode; absent in every ordinary/pre-feature fact |
| `SpeechMode` record | + optional trailing `FacadeVoice = false` |
| `SpeechBeat` record | + optional trailing `FacadeVoice`, `Whisper`, `WhisperExplicit`, `NonSpokenIntensity` |
| Prompt surfaces | facade-only speaker block; common facade rules; facade room audibility; watcher facade hearing clause |
| `FacadeVoice` reader | new pure frame-eligibility + live facade-scoped cover reader |

## 5. File list (exact sites)

**Domain/data:**

1. `DreamGenClone.Domain/RolePlay/Drama/Catalog/Payloads/EngineSettings.cs` — four `SpeechSettings` fields.
2. `DreamGenClone.Domain/RolePlay/Drama/Catalog/PayloadSchemaValidator.cs` — `speech` presence/raw integer
   validation plus ranges; missing `speech` and each new field fail by name.
3. `DreamGenClone.Domain/RolePlay/Drama/Director/FacadeVoice.cs` — **new** reader.
4. `DreamGenClone.Domain/RolePlay/Drama/Director/SpeechMode.cs` — optional flag for `ToFact`/`FromFact`.
5. `DreamGenClone.Domain/RolePlay/Drama/Director/DialoguePlanner.cs` — `Baseline` flag; `Beat` two-layer rule;
   `ValidateSettings` ranges.
6. `DreamGenClone.Domain/RolePlay/Drama/Director/SpeechBands.cs` — facade speaker surface, facade V/X wording,
   common facade rules, non-spoken intensity clauses, audibility overload.
7. `DreamGenClone.Domain/RolePlay/Drama/Director/ContractBuilder.cs` — facade watcher hearing clause and selection
   from existing `SpeechBeat`s.

**Web/orchestration/UI:**

8. `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.cs` — draw sites
   (~1414–1432), `PendingSpeechModes`, `PendingJoinSpeechModes`, `DrawSpeechModesForAgents`, `SpeechBandsFor`
   (~3470) and its call at ~1693.
9. `DreamGenClone.Web/Application/RolePlay/Drama/Orchestration/DramaStepOrchestrator.Retry.cs` — pass the
   retry-equivalent frame (the plan's `EncounterFrame` for opening; the open frame from the reconstructed
   `SceneSelectionContext` for continuation).
10. `DreamGenClone.Web/Application/RolePlay/Drama/Prompts/DramaScenePromptBuilder.cs` — ~798–860: facade rule
    selection, facade-capable speakers, audibility.
11. `DreamGenClone.Web/Application/RolePlay/Drama/Editors/DramaKindDescriptors.cs` — four required speech fields.

**Content/conversion/tests/docs:**

12. `content/drama/EngineSettings/engine.md` — four fields in the `speech` block.
13. `content/drama/pack.json` — regenerated by the pack-manifest command (never hand-edited).
14. `DreamGenClone.Infrastructure/RolePlay/Drama/Migration/EngineContentConverter.cs` — author the same four
    values in `Engine()` so regeneration stays in lockstep (explicit operator approval is required before editing
    the converter; it must not otherwise be touched).
15. Tests, including `EngineContentConverterTests.cs` (see §6).
16. Same-pass docs (see §7).

**Explicitly no change to:** `FacadeCover`, `EncounterFrame`/`EncounterAxes`, `ActSituationDerivation`,
`SceneBoundary`, act/route/budget/gate selection, `RoomGraph`, perception, watcher stance or POV binding, or
extraction. The design reads the existing frame/cover/fact primitives as-is.

## 6. Tests (targeted only)

1. **New `FacadeVoiceTests`:** Public+Covered true for each eligible speaker; Private, Public+Exposed, null/legacy
   axes false; participant husband true; outsider/known-watcher husband and background false; live facade cover
   true until `kind:none`, then false; ordinary non-facade-scoped cover false; retake true; opening flag needs
   the frame; flagged mode without a frame fails `DRAMA-CFG-003`; unflagged legacy mode stays false.
2. **`DialoguePlannerTests`:** baseline draws are unchanged in values and order; facade baseline sets the flag;
   facade beat leaves V unclimbed; Layer A X clamp; `Whisper` is exactly the authored amount (not
   `min(amount, ExplicitMax)`) and zero at V0/X0; Layer B X clamp by character and rung; non-spoken field set;
   adoration/husband-reference inactive; release restores the ordinary climb and allowances from the same
   baseline; malformed/missing fields fail `DRAMA-CFG-002` by name. Existing no-facade tests remain the proof of
   ordinary behavior.
3. **`SpeechModeFactTests`:** `facadeVoice` round-trips as 1; false omits the arg; absence reads false; malformed
   numeric and string values fail `DRAMA-CFG-003` naming the fact id and arg.
4. **`SpeechBandsTests`:** flagged speaker uses the facade surface (no ordinary V/X/adoration bullet), V0 has a
   wordless facade form, whisper count/vocabulary are printed, non-spoken intensity selects the right text,
   facade audibility variant, unflagged output is byte-identical to its pre-change expected strings.
5. **Orchestrator tests:** opening Public+Covered journals flags for wife + bound other man only (participant
   husband if applicable; outsider husband unflagged); Private frame journals none; join against an open covered
   facade journals the joining man's flag with the same stream behavior; an `other2` binding uses its binding
   slot rather than `agent.Role`; live facade cover turns the mode on, release turns it off, an ordinary cover
   stays off and retaking facade cover turns it on; retry uses the same mode and frame as the first render. All
   pre-existing `SpeechBandsFor` positional callers without the new argument stay green.
6. **Scene-prompt tests:** flagged SPEECH section contains the facade rules and correct audibility; mixed
   ordinary+facade speakers get the ordinary composition rule only for the ordinary part and no contradictory
   adoration instruction on the facade speaker; V0 facade section has no conversation audibility; speech budget
   still fits with wife + two other men (and participant husband where applicable).
7. **`WatcherPovContractTests`:** flagged bands select the facade hearing clause, distinguish whisper from
   conversation, and leave no-speech, V0–V1, ordinary loud, and no-band paths unchanged.
8. **`PayloadSchemaValidatorTests` and editor wiring:** each missing/new field and non-integer value fails by
   `speech.<field>`; `DramaKindDescriptors.EngineSettings()` exposes all four; the modified engine fixture is
   valid.
9. **Fixture updates:** every direct `SpeechSettings(...)` construction and the `PurposeBuiltEditorWiringTests`
   engine JSON fixture gains the four values; `EngineContentConverterTests` (only if converter editing is
   approved) proves the generated values match `engine.md`.
10. **`PackValidityTests`:** a dedicated assertion checks `engine.Payload.Speech` carries all four expected
    values; then manifest consistency and hash pass.

Command shape (per the repo's targeted-tests rule; never the full suite):

```powershell
dotnet test DreamGenClone.Tests --no-build --nologo --filter "FullyQualifiedName~FacadeVoice|DialoguePlanner|SpeechMode|SpeechBands|DramaStepOrchestrator|SharedEncounterLifecycle|WatcherPovContract|DramaScenePromptBuilder|PurposeBuiltEditorWiring|PayloadSchemaValidator|PackValidity"
```

Build first, then run the targeted tests; report any pre-existing reds separately.

## 7. Same-pass documentation (hard rule: code change = design doc change)

- `D437-DIALOGUE-DURING-SEX.md` — new section "Facade voice (D-568)": the two spoken layers, the non-spoken
  channel, the live-cover release, the participant scope, and the note that rev. 1's vocal cap and rev. 2's
  all-non-spoken act were superseded.
- `DRAMA-BACKLOG.md` — D-568 status → IMPLEMENTED with the test evidence and the pack version/hash.
- `HOLISTIC-STATE-2026-11-29.md` — §2/§4 re-stamp.
- `DECISIONS.md` — append the operator's rev. 3 rulings **including the two review clarifications** (R6 live
  cover; R8 participants). Append-only.
- `ENCOUNTER-ENGINE-REFERENCE.md` — one line in the speech/encounter subsection: while a covered facade's
  facade-scoped cover holds, its spoken channels are conversation + whispered fragments and the non-spoken
  channel carries the act; leaving the cover restores ordinary D-437 speech, retaking facade cover can resume it.

## 8. Acceptance

One operator-requested session (DQ-17 = A, `--runs 1`) containing a covered facade encounter:

1. On the opening beat and while the facade-scoped cover holds, the pair hold ordinary conversation at their own
   normal volume (party/drinks/music/cards/husband's nearness), interleaved with at most two whispered fragments
   per speaker at the resolved X vocabulary. Nothing explicit is said at conversation volume; breath/body sound
   carries the rest.
2. The built prompt's SPEECH section has the facade speaker blocks, the common facade rules, the non-spoken
   instruction, and the facade audibility line — with no contradictory ordinary V/adoration bullet for the
   flagged speakers.
3. Leave the cover mid-encounter: the next beat returns to the ordinary D-437 climb/full content. Retaking facade
   cover can resume facade voice (live-cover ruling). Routing into a private room must not be read as live facade
   cover.
4. Where a watcher position already exists, its covert hears ordinary conversation at room-physics volume and
   does not receive the whispered words; his stance/sight and the watcher position are unchanged. A covered
   facade whose pair is `Hidden` must not gain a new WatcherPov.
5. If the encounter is not covered, or an outsider husband speaks, they retain ordinary speech.

The session journal, the rendered prompt, and the page are the acceptance evidence; tests alone do not close the
item.

## 9. Blast radius

Speech planning, speech prompt output, the watcher's hearing clause, engine speech policy validation/editor/content,
and their tests/docs only. No act selection, route, budget, gate, frame, scene-kind, perception, extraction or
watcher-position behavior changes. Non-facade speaker output stays byte-identical. Existing `speech-mode` facts
remain readable (the new arg is optional and omitted for ordinary modes). The only content change is the four
fields in `engine.md` plus the regenerated manifest (and the matching converter values if explicitly approved).

## 10. Superseded (rev. 1 and rev. 2, kept for the trail)

- **Rev. 1** capped the vocal band at V1 and the explicit band at X1 under cover and delivered the whisper as a
  manner clause on a capped band, with two authored ceiling fields.
- **Rev. 2** dropped the vocal cap, kept the pair's spoken channel as conversation only, and made the act entirely
  non-spoken at an authored intensity, with two authored fields.
- **Rev. 3 (original draft)** documented four authored fields and a two-layer band, but left the resolved Layer B
  vocabulary and non-spoken intensity without carriers, appended facade clauses after contradictory ordinary
  bullets, flagged outsider husbands, and assumed the watcher needed no change.
- **Rev. 3 (review-corrected, this document)** keeps the concept and adds the complete implementation contract:
  facade-specific prompt surface, per-speaker Layer B vocabulary/count, non-spoken delivery, participant
  eligibility, facade-scoped live cover, watcher parity, and all fixture/editor/pack/validation changes. The
  clarified live-cover release supersedes "for the rest of the encounter". Rev. 1's vocal cap stays dead; rev. 2's
  "nothing explicit is ever spoken" remains narrowed to "nothing explicit is spoken at conversation volume".