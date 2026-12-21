# D-135 — Character Wardrobe as Drama Session State — PLAN

**Status: IMPLEMENTED 2026-12-03 (W1–W4 code landed; see section 11 for the implementation record, the deviations, and
what remains unproven). The baseline test suite was already red before this work (93 failures at HEAD `e39ec408`, plus
pre-existing uncommitted content edits in the working tree); this change adds no new failure beyond that pre-existing
state — evidence in section 11.4.**

## 11. IMPLEMENTATION RECORD (2026-12-03)

### 11.1 What landed

**Domain (pure)**
- `Domain/RolePlay/Drama/State/Wardrobe/WornGarment.cs` — `GarmentWearState`, `WornGarment`, `CharacterWardrobe`,
  `GarmentFactTypes`, `WardrobeArticles` (the closed canonical slot vocabulary).
- `Domain/RolePlay/Drama/State/Wardrobe/WardrobeStateFold.cs` — the read-time fold over garment facts, with the
  authored wardrobe prose resolved from the pinned setup. An adjusted/removed fact for an unrecorded article changes
  nothing (no invention); an agent with no surviving article is absent (no empty entries).
- `Domain/RolePlay/Drama/State/Wardrobe/WardrobeStartResolver.cs` — the ONE outfit chooser (place hint rank → lean
  rank → link order → session-seeded tiebreak), the base-layer rule (bra/panties/boxers/socks/stockings/tights worn
  under the primary garment), and `NeedsReDress` (A3 predicate).
- `PayloadEnums.cs` — `OutcomeClass.Wardrobe`.
- `VerificationRecord.cs` — `VerificationClass.WardrobeContinuity`, its name/parse mapping, the
  `OutcomeClass.Wardrobe → WardrobeContinuity` mapping, and the kinds `namedNotWorn` / `wardrobeStateRegression`
  (both model kinds).
- `ScenarioSetup.cs` — `WardrobeGarmentDefinition`, `StartingGarment`, `CastWardrobeSnapshot`,
  `CastMember.Wardrobe`, `LocationDefinition.GarmentHints`.
- `ViewBuilder.cs` — `ActorFrame.Wardrobe` folded from the committed facts (this step's facts do not exist yet).
- `GenesisStateBuilder.cs` — `BuildStepZeroFacts(seed, setup, leanRules)`: the accepted genesis writes the resolved
  outfit as `garment-worn` facts (provenance `Genesis`, channel `Backstory`), resolved with the sampled dimensions and
  the configured lean; `BuildState` takes the same lean list so the committed step facts and the replayed state agree.

**Application**
- `ExtractionRequest.Wardrobe`, `VerifierRequest.Wardrobe` (the folded state of dress the prose is written/judged
  against).

**Infrastructure**
- `ExtractionPromptTemplate` — the wardrobe block (recorded state of dress) plus the rules: canonical `article` slots,
  a new garment needs dressing evidence, never report a garment the prose does not show.
- `VerifierPromptTemplate` — `WardrobeContinuity` in the class list, the two kinds and their rules, and the tracked
  `wardrobe` data in the user message.
- `EngineContentConverter` — the seeded policy gains `WardrobeContinuity = RejectStep` (Q4).

**Web / engine wiring**
- `DramaWardrobeResolver` — pins each cast member's whole linked wardrobe catalogue at session creation (the actual
  creation path is `DramaCreateRunner`, the only path that creates Drama sessions today).
- `DramaGenesisService` — loads the lean rules once per acceptance and passes them to both the state build and the
  step-0 fact list (a divergence there would be `DRAMA-JRN-001`).
- `DramaStepOrchestrator` — the scene prompt's WHAT EVERYONE IS WEARING block; extraction and verifier receive the
  recorded wardrobe; the A3 re-dress stage (`BuildReDressFactsAsync`) declares `garment-worn`/`garment-changed` facts on
  the night skip and on a hint-mismatched arrival, commits them with the beat, and hands the scene prompt a one-line
  acknowledgement.
- `DramaPromptBuilder` — "You are wearing" in the SELF block (authored prose quoted; removed articles named).
- `DramaScenePromptBuilder` — the WHAT EVERYONE IS WEARING section, the acknowledgement line, and two system rules
  (keep the recorded wardrobe; dress a character who has nothing recorded in one named garment).
- `DramaServiceCollectionExtensions` — the studio wardrobe port pair registered.

**Production studio**
- `ISceneImageWardrobeContext` (Application) + `DramaSceneImageWardrobeContext` (replays the journal to the
  interaction's step and folds; joins the pinned setup's prose), `LegacySceneImageWardrobeContext` (documented
  not-tracked: null), `SceneImageWardrobeContext` (router by engine kind, living in `Drama/Images/` beside its narrative
  sibling — moved there in the closing pass because the legacy-isolation guard forbids a legacy-located Drama consumer).
- `SceneImageBeatAnalysisService` — an optional tracked-wardrobe parameter: a character with tracked state gets
  `tracked wardrobe: …` as its authoritative clothing line (prose quoted, `[Removed]` marked) and the system prompt
  gains the "tracked wardrobe is authoritative" rule; a legacy session is byte-identical (null).
- `SceneImageBeatGenerationJobHandler` — resolves the tracked state per interaction and passes it.

**Content (pack 1.9.26 → 1.9.27, 848 → 852 entries)**
- `content/drama/FactType/garment-{worn,adjusted,removed,changed}.md` — LoadBearing/Observable/`Wardrobe`, empty
  effects (the fold reads facts; no CEL), with provenance and extraction hints.
- `content/drama/VerifierPolicy/verifier.default.md` — the `WardrobeContinuity: RejectStep` row.
- `content/drama/pack.json` — entry count and hash recomputed over the entry payload hashes.

**UI**
- `DramaGenesisReview` — a "Starting outfit" line per agent, computed with the SAME resolver, lean and seed the
  accepted seed will use.
- `DramaSessionInspector` — a "Wardrobe — recorded state of dress" panel (article, garment, authored prose, detail,
  removed marker, source asset name or engine-invented, since-step), folded from the replayed state.

### 11.2 Deviations from the plan (surfaced, not hidden)

1. **Seeded draw → seeded tiebreak.** The plan said "one seeded `genesis.sample` draw journaled in the seed". Adding a
   draw at acceptance would rewrite the genesis draw journal and RNG indices; instead the tiebreak among equals is a
   SHA-256 of `sessionSeed|assetId`, which is deterministic, replay-stable, differs across sessions, and needs no RNG
   bookkeeping. Behaviourally equivalent for ties; no draw is journaled.
2. **Invention (Q3a) is delegated to the prose model.** No separate proposer LLM call exists. The scene prompt directs
   the writer to dress a character with no recorded clothing in ONE plainly stated garment; the extraction then records
   it as `garment-worn` (the ruling's evidence bar: naming the garment is the explanation). The engine still never
   invents a garment itself.
3. **`DramaSessionCreation` (Web) was not changed.** It only writes session rows; the setup snapshot is produced by its
   caller. The catalogue is pinned in `DramaCreateRunner`, the path that actually creates Drama sessions (there is no
   Web creation page yet). A future UI creation path must call `DramaWardrobeResolver.ResolveCatalogueAsync` the same
   way.
4. **No scenario authors `garmentHints` yet.** Schema, guided editor field, resolver ranking and the A3 trigger are all
   in place, but the shipped ScenarioSetup payloads carry no hints (authoring is content, P9: regenerate, never
   hand-edit). Until hints are authored, A3's location trigger is inert and the initial outfit is chosen by lean + link
   order (documented absence; nothing defaulted). This is the remaining W4 content item.
5. **Studio per-beat `WardrobeContinuity` reference binding is NOT changed.** The beat analysis now carries the tracked
   state authoritatively (the high-value half), but `SceneBeatCatalogueSnapshotBuilder` still binds the first bindable
   linked item rather than the garment actually worn at that beat. This is the second remaining W3 item.
6. **Enrichment `clothing` validation is NOT added.** The enrichment contract already forbids naming a garment not
   worn and forbids negations; with the beat analysis now authoritative the residual risk is low, but the plan's
   "returned article set disagrees → named contract violation" check is not implemented.

### 11.3 Rule compliance

- No fallback/default garment anywhere: absent links, unmatched hints, empty folds and unrecorded articles are all
  documented absences ("not established"), never substituted outfits.
- One decision path per behaviour: the fold is the only worn-state reader; `WardrobeStartResolver` is the only outfit
  chooser (genesis start and runtime re-dress); wardrobe links resolve through `ICharacterWardrobeReadinessResolver`;
  the studio reads one port.
- No script (I-18): the two re-dress triggers are a declared world event (night skip) and authored location data + a
  state predicate; no counters, stages, or arc awareness.
- Every behaviour control is catalog/DB data (VerifierPolicy row, location hints, lean rules) through guided editors.

### 11.4 Test evidence (and the pre-existing baseline)

- The repository's HEAD `e39ec408` already fails **93** tests (7 707 pass, 102 skipped) — content/instrument arm
  failures, e.g. `FinishMoveSelector.cs` `double` (NS-7), `AffairPlacementTests` (`ownerRole` absent from the committed
  ScenarioSetup), `PackValidityTests` (a committed CRLF entry file), and two `ProfileDrivenDivergenceTests`.
- The working tree additionally carries **pre-existing uncommitted edits** (e.g. `EngineSettings/engine.md`,
  `FactType/intention.md`, `FactType/planned.md`, the four `act.grind.bare*` storylets, `ActStaging.cs`,
  `ContractBuilder.cs`, `StoryletSelector.cs`) that are not part of this work.
- This change was diffed against that baseline: after adding the new tests and fixing the in-test verifier policies,
  the only failure not in the HEAD baseline is
  `ProfileDrivenDivergenceTests.DoseResponse_MidScene_MoreStatDistanceChangesMoreOfTheScene`, and it was proven
  pre-existing: running it in a clean HEAD worktree **with only the pre-existing dirty content files copied in** (no
  code changes from this work) reproduces the identical failure ("no shared mid-scene beat was reached in 24 ordinary
  beats"). Seeds derive from the session seed and attempt only (`RandomStreams`), so no catalog or garment change can
  move a trajectory.
- New tests: `DreamGenClone.Tests/RolePlay/Drama/State/WardrobeStateFoldTests.cs` (12 tests — fold ordering,
  removal/changeover, no-invention, prose resolution, hint/lean/order/baseline-layer selection, no-catalogue absence,
  the A3 predicate, the class/kind mapping, and the genesis step-0 facts). They pass.
- `PackValidityTests` hash/count tests pass for the new pack (the remaining pack failure is the pre-existing CRLF
  entry, not these files, which are LF).

### 11.5 Closing pass (2026-12-03, second session — the three code items)

The three code items §11.5 listed are now implemented; only the night remains.

**Item 1 — authored location `garmentHints` (the A3 location trigger).**
This exposed a rule the plan had wrong: for a Drama place, the **Asset Manager `SceneAssets` row is the single
author** of the place (the ScenarioSetup packs ship no `locations[]`), so hints could not be authored "on the shipped
scenarios' locations". They belong on the asset, and reach the place by projection:

- `SceneAsset.DramaGarmentHints` (`DreamGenClone.Domain/RolePlay/SceneAssetModels.cs`), persisted as column
  `DramaGarmentHints` (index 66, added to `AssetSelectColumns`, INSERT and UPDATE, plus the `ALTER TABLE` migration) in
  `DreamGenClone.Infrastructure/RolePlay/SceneAssetRepository.cs`.
- `SceneAssetService`/`ISceneAssetRepository`/`ISceneAssetService` carry the value through the save path.
- `DramaLocationsProjector.ParseGarmentHints` maps asset hints → `LocationDefinition.GarmentHints` at projection, and
  fails **by name** on a malformed hint (never a silent drop).
- Operator surface: **Location Studio** (`LocationStudio.razor`) gained the garment-hints field, fed from the shared
  `GarmentHintValues` vocabulary so the operator picks from the canonical article hints.
- Dev DB: `ALTER TABLE` applied, then the `drama-garment-hints` DbQuery command
  (`DreamGenClone.DbQuery/DramaGarmentHints.cs`) backfilled 3 rows — `hot-tub`, `beach`, `beach-change-rooms` →
  `Swimwear`.
- Tests: `DramaLocationsProjectorTests` (2 new — hints projected, malformed hint refused by name).

**Item 2 — per-beat studio reference binding.** The studio previously bound whatever the *profile* recorded; it now
binds the garment the session records as **worn at that beat's step**:

- `SceneBeatProductionSourceSnapshot.WardrobeAssetIdByProfileKey` carries the per-profile decision.
- `SceneBeatProductionSnapshotBuilder.BuildAsync` resolves the worn garment at the beat's `n0` evidence interaction
  through `ISceneImageWardrobeContext`, keeping only garments that are bindable (character wardrobe, approved), then
  calls the unchanged `BuildCore`. A resolved-but-unbindable garment is recorded as an **explicit null** ("nothing
  bindable") — distinct from "not resolved", so the assembler never falls back to a stale profile wardrobe.
- `SceneBeatProductionAssembler.BuildTypedReferences` prefers the map entry when present.
- `SceneBeatProductionSnapshotBuilder` moved singleton → **scoped** (it now consumes scoped wardrobe services); the
  pipeline service calls `BuildAsync`.
- Tests: `WardrobeProductionBindingTests` (2 new assembler cases; `SourceSnapshot` gained a `wornWardrobe` argument).

**Item 3 — enrichment `clothing` consistency check.** The beat-analysis parser accepted a description that
re-introduces a garment the session recorded as removed (exactly what an image model would then render):

- `SceneMomentEnrichmentParser.Parse(..., IReadOnlyList<SceneImageWardrobeState>? wardrobeState = null)` gained
  `ValidateWardrobeContinuity`, which refuses an **affirmatively** named `Removed` article (matching either the article
  or the garment name) with a message naming the character, the garment and the D-135 rule. `NamesAffirmatively` scores
  a five-token negation window (`no`, `not`, `without`, `nude`, `naked`, `off`, `gone`, …) so "Naked; no panties on."
  is accepted — the correct description of that state.
- `SceneMomentEnrichmentJobHandler` resolves the wardrobe state through the same `ISceneImageWardrobeContext` port
  (optional dependency + `ISceneBeatCatalogueRepository`), so the legacy path (no wardrobe) is byte-identical.
- Tests: `SceneMomentEnrichmentParserTests` (4 new cases — removed garment named affirmatively refused; two negated
  forms accepted; no tracked wardrobe skips the check). 27/27 in the file pass.
- Known adjacent gap, **not introduced here**: `NormalizeWardrobe` strips only *leading* negations, so a *trailing*
  form ("panties gone") is neither stripped nor caught by the continuity check. Left alone deliberately — widening the
  negation window on the check would misread "panties and no bra" as negating "panties", losing a real contradiction.

**Architecture guards exercised by this pass (and what they caught).**

- `DramaIsolationTests.LegacyCode_DoesNotReferenceDrama_OutsideAllowList` caught the studio router living in a **legacy**
  location (`Web/Application/RolePlay/SceneImageWardrobeContext.cs`). Fixed forward by moving it beside its narrative
  sibling — `Web/Application/RolePlay/Drama/Images/SceneImageWardrobeContext.cs`, namespace
  `...RolePlay.Drama.Images` — the same shape `SceneImageNarrativeContext` already has, so no allow-list entry was needed.
  The two offenders the test still reports (`DreamGenClone.DbQuery/DramaSeed.cs`,
  `DreamGenClone.Web/Components/Pages/LocationStudio.razor` line 5) are **pre-existing at HEAD** (verified with
  `git show HEAD:`); the guard was already red for them.
- `RolePlayNoFallbackGuardTests.DramaFolders_HaveNoFallbacks` flagged four `??` sites in the new wardrobe code. Fixed
  rather than accepted: `WardrobeStateFold.SetWorn` now takes `detail` as a **non-null** argument and each fact case
  passes its own recorded value (`Text(fact, "detail")` / `Text(fact, "over")`), and `Text` returns the converted arg
  after an explicit `is string` branch. For the two **flags masks** (`LocationDefinition.GarmentHints`,
  `SceneAsset.WardrobeHints`) the coalesce became an explicit `is null` / `HasValue` check in `HintsOf` and at the
  catalogue build, with a comment recording the reasoning: `WardrobeGarmentHint.None` is the mask's **empty value for
  unauthored hints**, not a substituted configuration. No wardrobe file appears in the guard's offender list; the
  remaining offenders are pre-existing (their files are untouched by this work).

**Verification.** `dotnet build DreamGenClone.sln` clean; targeted runs: `WardrobeStateFoldTests`,
`WardrobeProductionBindingTests`, `SceneMomentEnrichmentParserTests`, `DramaLocationsProjectorTests`,
`B168LocationNodePersistenceTests`, `PayloadSchemaValidatorTests`, `PackValidityTests`,
`SceneBeatProductionAssembler*`, `SceneBeatProductionSnapshotBuilder*` → 113 run, 112 pass, the single failure the
pre-existing CRLF `EngineSettings/engine.md`.

**Full suite (closing pass).** 7 931 tests: **7 735 pass, 94 fail, 102 skipped**. That is the same 94-failure set as
the §11.4 run (the 93-failure HEAD baseline plus the proven-pre-existing `DoseResponse_MidScene`), with the failing test
names **unchanged** before and after this pass (set-diffed), and **+8 passing tests** (4 enrichment cases, 2 assembler,
2 projector) — i.e. the closing pass introduced no new failure and no fallback/architecture regression beyond the
pre-existing ones recorded above.

**Note for the operator (not a code gap):** the git-tracked `dreamgenclone.snapshot.db` still predates column
`DramaGarmentHints`; a fresh clone adds it on first open (the migration runs), and the snapshot refresh
(`helpers/refresh-snapshot.ps1`) is an operator step.

**Pack 1.9.27 exposed a seeder defect — total Drama-step outage, fixed the same day (D-164).** Adding the required
`WardrobeContinuity` key to `verifier.default`'s `perClass` made the seeder upgrade the entry correctly (new version
Active, previous version Retired), and then `DramaContentSeeder.PruneRemovedEntriesAsync` validated **every**
`Origin='ContentPack'` row — including the retired one, whose payload predates the new required class — and deleted by
`(Kind, EntryId)` with **no version filter**, removing the valid Active row too. `VerifierPolicy` then had zero rows and
every Drama step failed `DRAMA-CFG-001 Required catalog entry is missing: Kind='VerifierPolicy',
EntryId='verifier.default'` (observed on session `1665216a`; log 2026-12-03 08:43:15). Fixed forward in
`PruneRemovedEntriesAsync`: only `Status='Active'` rows are judged (a load reads Active only) and an unreadable row is
deleted by its own `(Kind, EntryId, Scope, Version)`. Regression test
`DramaContentSeederTests.AnUnreadableRetiredVersion_DoesNotTakeTheActiveEntryDown`; the D-077 test (an unreadable
*active* row is still pruned) keeps passing. Recovery is a restart — the seeder runs unconditionally at startup and
re-inserts the entry as version 1. Full record: `DRAMA-BACKLOG.md` D-164.

**Session audit 2026-12-03 (D-165) — the catalogue was never pinned on the UI path.** Auditing session
`b94d09b1-1c52-4ecd-a77f-6d23ccbdab46` (The Party, 19 steps) showed the read path working and the write path dead: the
prompts carried `You are wearing …` and `## WHAT EVERYONE IS WEARING` from step 9 (presence-scoped, and the prose never
contradicted the record), but there were **zero** garment facts at step 0 and only four in nineteen steps, with
`"wardrobe": null` in every extraction request up to step 8. `DramaWardrobeResolver.ResolveCatalogueAsync` had one
caller — the SessionHarness — so the UI create path (`DramaSessionOptions.razor`) serialized a setup whose cast members
had **no `wardrobe` property at all**; `WardrobeStartResolver` then short-circuits and genesis records no outfit. Fixed
forward: the resolve call now sits between the voyeur resolver and the location projection (harness order), and the
extraction prompt states that the `agent` argument is the **wearer**, never the person touching the garment (the same
session recorded Becky adjusting "his shirt"). Guarded by
`WardrobeUiContractTests.DramaSessionCreation_PinsTheWardrobeCatalogue`. Existing sessions keep their snapshot — a new
session is needed, and the night is the proof (full record: `DRAMA-BACKLOG.md` D-165).

**Session audit 2026-12-03b (D-166) — the lean never matched, and nothing said what the cast was dressing FOR.** The
operator expected the Evening Dress for a dinner-party opening; the session opened in a Blue Sundress because (a) the
opening place authors no hints, (b) every seeded lean rule missed — `rule.StatName` ("Exhibitionism") was looked up
verbatim against the seed's dimension keys (`disposition.exhibitionism`) — and (c) the garments then tied and the
wardrobe's link order decided. `ArticleFromText` also matched raw substrings, filing a lace bodysuit under "hat" via the
word "t**hat**". Ruled and fixed the same day: `WardrobeLeanStatMap` (one place the two stat vocabularies meet, no
invented equivalences), whole-word article matching, `ScenarioSetup.StartingGarmentHints` as the **starting occasion**
used only at genesis (arrival re-dress keeps place hints), and base layers that follow the active lean so her stats can
leave underwear off. The occasion value itself is data the operator authors (The Party → Opening wardrobe → Formal), and
Yellow Sundress must lose its `Formal` tag or it still wins on link order. Full record: `DRAMA-BACKLOG.md` D-166.

**D-167 (same day)** — the first session that proved the loop (`5f370443`: genesis outfit, wardrobe in every prompt, and the
verifier rejecting "a deep green dress" against the recorded `Evening Dress`) also showed prose restating what Becky had on
(`garment-worn` without `assetId`) erasing the wardrobe link from step 1, so the prompt lost the item's authored prose and
the studio had nothing to bind. Fixed: the fold keeps the recorded `assetId` for a plain re-wear of an active slot (a
changeover must name its own), and the extraction prompt no longer asks for a re-wear at all.

**2026-12-14 regression, session `31de2d03-b0de-4093-a5ed-080144f408e0` — an earring extraction removed the dress.**
The prologue extractor submitted `garment-removed {article: dress}` with the evidence **"she began to take off her
earrings"**. The prose-grounding gate only confirmed that quote existed; the adjudicator did not receive the `article`
claim, so it voted yes. The fold marked the Evening Dress Removed and all three step-2 attempts failed
`WardrobeContinuity` because the page put the black dress back on without a dressing transition. `[journal]`

Fixed deterministically in `GarmentClaimGrounding`: a `garment-removed` claim must name its canonical article (or the
descriptive `garment` name) in the evidence span before grounding/adjudication. `AdjudicationPromptTemplate` now sends
both `article` and `garment` to the verdict too. The exact earring claim is discarded without a model call; a real
"drew the dress over her head" removal is retained. Regression:
`DramaExtractionClientTests.Extract_GarmentRemovalClaim_MustNameTheRemovedArticle`, included in the 162/0/1 targeted
union. The existing session is poisoned by the committed bad fact and cannot validate the fix; a fresh session after
republish is required. `[code/test]`
### 11.6 What remains1. **The night** (§6 W4 acceptance) — real-LLM sessions proving: a prose garment not in state is flagged by the verifier   / extraction; an authored wardrobe garment survives into the beat renders that reference it; no object/prop scope
   creep (no jacket added that the previous step did not wear). Requires the operator (live sessions); tracked as
   `d135-night`.

### 11.7 D-412 — a re-dress replaces the worn outfit (2026-12-16)

Session `beb2e274` step 7 had the wardrobe acknowledgement "everyone present is now dressed for Hot Tub", but its
worn-garment block still listed the black dress, the Blue Swimsuit and the red lingerie together. `BuildReDressFactsAsync`
looped only the resolved new outfit and emitted `garment-worn`/`garment-changed`; it never removed an active article
absent from the new outfit. Before the fix the return's step-15 prompt still carried the dress, the swimsuit and the
lingerie (`pulled aside`) at once.

`WardrobeReDress.Plan` (Domain/State/Wardrobe) now diffs the folded worn state against the resolved outfit: old active
articles absent from the outfit are `garment-removed`, same-slot replacements stay `garment-changed`, and an unchanged
active article still in `Adjusted` is re-worn so its old on-body fit does not survive. `BuildReDressFactsAsync` builds
its facts from that plan; the scene acknowledgement asks the writer to show what came off and what went on. The
extraction prompt now spells out that a garment bundled, carried or dropped is off the body and reports it as
`garment-removed`, and that putting a garment back on is `garment-worn`. No pack and no schema change.

Tests: `WardrobeStateFoldTests.ReDressPlan_*` (three cases) and
`WardrobeExtractionPromptTests.ExtractionPrompt_TreatsAMovedGarmentAsARemoval_AndAPutBackOnGarmentAsWorn`. The combined
targeted class run is 73 passed / 1 pre-existing red (`FinishContractDirectnessTests`'s old finish.him phrase). The
hot-tub replacement is deterministic; the living room authors no garment hint, so the return's removal is still
extracted and the new session is the acceptance. `[code/test/session beb2e274]`

## 1. The operator's scope (ruling 2026-11-30, verbatim requirements)

1. All characters persist what they are wearing **for every step** — garment state is session state.
2. Used for **prompt prose** AND the **production studio** (the beat-production image pipeline).
3. The engine must know the **exact clothing and the state of dress**; removals and changes are remembered and
   carried forward.
4. Clothing draws from the **character's Asset Manager wardrobe as the main source**; the **wardrobe RP prose**
   (the wardrobe item's authored narrative) tells the engine what each garment is; **Garment Hints**
   (`WardrobeGarmentHint`, B-196) help choose clothing for the scenario (hot tub, beach, dinner party, sleepwear).
5. **State of dress is tracked per article**, including underwear/bra: worn, not worn, removed.
6. The engine **may create new clothing** when the character has no suitable article — the invented garment is
   tracked the same way for the rest of the session (until changed, or an obvious timeshift).
7. **No garment may appear in a scene without an explanation**; the engine must not add jackets or swap clothes the
   character was not wearing in the previous step.

This extends the 2026-11-29 D-135 ruling (garments for characters only; bags/objects stay with S5/B-188).

## 2. The verified today (code evidence, not the page)

- **No garment fact type exists.** The pinned `FactType` catalog (`content/drama/FactType/`, ~150 seeded entries) is
  presence/perception/social/intensity vocabulary — no `garment-*` entry. No garment state exists anywhere in
  `DramaState` (`DreamGenClone.Domain/RolePlay/Drama/State/DramaState.cs`).
- **The Drama scene prompt carries clothing only in the prologue.** `DramaScenePromptBuilder.AppendPrologue` renders
  each character's static `CharacterPhysicalAttributes` (`clothing` / `default clothing` authored profile strings);
  the ordinary-step `PRESENT` block carries name/role/voice only (`DramaScenePromptBuilder.cs`, PRESENT section).
  Mid-session the scene writer has **no clothing anchor at all** — which is why session `9373e52d` s7 unbuttoned "the
  front of her dress" over a blouse the prose established at s1 (D-135's finding, `F-001-unbridged-state-changes.md`).
- **The image pipeline free-invents clothing per beat.** `SceneImageBeatAnalysisService` instructs the model
  "use explicit turn evidence first; otherwise use supplied profile clothing; otherwise write 'not established'" and
  supplies only the static profile clothing line; `SceneMomentEnrichmentContract` carries a free-text `clothing`
  field; `PromptPlanBuilder` / `StillBriefFactSheet` / `SceneImagePovProjection` render that frozen scalar.
- **The wardrobe continuity reference is state-blind.** `SceneBeatCatalogueSnapshotBuilder.ResolveWardrobeAssetIdAsync`
  binds the FIRST bindable (approved-image) linked wardrobe item in lean/link order — one asset per character for the
  whole catalogue, chosen at snapshot time, never per-step, never aware of what the session actually put on or took
  off.
- **B-196 already built the vocabulary and links** (implemented 2026-11-12): wardrobe items are `SceneAssets`
  (Type=Wardrobe) with authored RP prose (`NarrativeDescription`), a studio image prompt (`Prompt`), and
  `WardrobeHints` (Everyday/Formal/Swimwear/Sleepwear/Athletic/Workwear/Loungewear/Intimate +
  Modest/Revealing/ExhibitionFriendly); `CharacterWardrobeLink` keys per character TEMPLATE id;
  `WardrobeLeanRule`/`WardrobeLeanRuleEvaluator` are configured, role-scoped, UI-backed stat→garment lean rules;
  `ICharacterWardrobeReadinessResolver` is the ONE owner→links→approved-image path. The Drama engine consumes none of
  it today.

## 3. Design — one mechanism per requirement

### 3.1 State: garment facts + a read-time fold (never a second state store)

Garments are **facts**, not a new `AgentRuntime` sub-model (DECISION Q1; this is D-135's own mechanism choice):
new seeded `FactType` entries — all `observability: Observable`, `category: LoadBearing`, `outcomeClass: Wardrobe`
(new outcome class, §8 spec changes):

| factTypeId | args (required\*) | meaning |
|---|---|---|
| `garment-worn` | `agent`\*, `article`\*, `garment`\*, `assetId?`, `detail?` | the article is put on / is worn from the start |
| `garment-adjusted` | `agent`\*, `article`\*, `detail`\* | still worn, state of dress changed (unbuttoned, open, untucked, pulled aside) |
| `garment-removed` | `agent`\*, `article`\* | taken off; stays in the record as removed this scene |
| `garment-changed` | `agent`\*, `article`\*, `garment`\*, `assetId?`, `over`\* | swapped (dress → robe over it, shoes → heels) |

`article` is a canonical short name (`"blouse"`, `"bra"`, `"panties"`, `"heels"`); `garment` is the descriptive name
("Dean's flannel shirt", "the black one-piece"); `assetId` is the wardrobe `SceneAsset.Id` when the garment comes from
the character's linked wardrobe, null when engine-invented. `detail` carries the state of dress in words
("front unbuttoned to the waist", "pulled aside").

The **current worn state is a pure read-time fold** over the session's garment facts — the same shape as
`BelievedPresence` (derived, never stored, never a second truth): `WardrobeStateFold.Build(state)` → per agent, the
ordered article set `{ article, garment, assetId?, wearState (Worn|Adjusted|Removed|Changed-over), detail?, sinceStep,
evidenceSpan }`. Because it folds the fact log, journal truncation (edits) and replay stay correct with no extra
machinery, and `DramaState`'s schema, hash, and snapshot formats are untouched (DATA-MODEL §6.1/§6.3 unchanged except
the payload catalog).

Underwear/bra are ordinary articles — the fold tracks them exactly like outerwear (requirement 5). An article never
recorded is "not established" — the prompt carries no line for it and invents nothing.

### 3.2 Initial wardrobe: resolved at session creation, pinned, genesis-seeded

At session creation (the same pass that snapshots `CastMember.Body`, D-123, and resolves `Voyeur`), a new
`DramaWardrobeResolver` resolves each cast member's starting outfit and snapshots it into the resolved
`ScenarioSetup`:

1. **Source**: the character's linked wardrobe items (`ICharacterWardrobeLinkService`, owner→template id through
   `ICharacterIdentityOwnerResolver` — the ONE B-127 path; no second resolution logic).
2. **Hint preference (ruling 2026-11-30: the pool is ALL of the character's linked garments, not one)**: the candidate
   pool is every linked wardrobe item the readiness resolver can bind. The start location's authored `garmentHints`
   (new `LocationDefinition` field, §8) **rank** the pool — hint-matched items (hot tub → `Swimwear`, dinner venue →
   `Formal`, bedroom → `Sleepwear`) sort above unmatched ones; they never empty the pool. A location with no authored
   hints is a documented authored absence: the hint tier is skipped and the lean alone speaks.
3. **Lean**: among the matched items, the configured `WardrobeLeanRule` set prefers Modest / Revealing /
   ExhibitionFriendly per the character's genesis-sampled state (rule match by role; Q6 decides the Drama-side stat
   mapping; an unmatched rule set is a documented absence, not a default).
4. **Order**: remaining ties by link `Ordinal`, then one seeded `genesis.sample` draw journaled in the seed.
5. **Invention**: only when the character has no linked garment at all, or none the lean does not forbid for the
   situation — the engine creates the garment (Q3's remaining sub-ruling: who writes it). The invented garment is
   tracked identically (`assetId` null, provenance Engine) and is NOT auto-promoted into the wardrobe library;
   promotion stays an operator action in the Wardrobe tab.
6. **Mid-session changes (ruling 2026-11-30)**: a character can change clothing any time the prose shows or names
   the change — the extraction evidence bar is "the prose names the change or the garment" ("by the time he came
   back she was in her nightgown" is an explanation; a full dressing scene is not required). With no mention at all,
   the worn state simply persists — the engine never auto-swaps inside a running scene (requirement 7).

The resolved outfit is committed as the genesis seed's step-0 facts (`Channel = Backstory`,
`Provenance = Genesis`), shown line-per-character on the **genesis review screen**, and accepted with the seed
(I-19: no session takes a step without its genesis seed). New sessions therefore start with a complete, accepted
garment state; sessions created before this feature fold an empty garment log = "not established" (documented
absence, no fallback).

### 3.3 Prose updates: extraction carries the wardrobe, verbatim-named

The synchronous load-bearing extraction (ARCHITECTURE-V2 §14) learns garment fact types like any other:

- `ExtractionRequest` gains the current worn-state vocabulary — per agent, the canonical `article`/`garment` names,
  their wear state, and their evidence spans (the `EstablishedDetails` precedent: "is this garment already canon?").
- `ExtractionPromptTemplate` gains the same rule shape the locations list already has: *an `article` argument must
  use one of the listed canonical names; a garment the prose newly puts on must be reported as `garment-worn` with an
  evidenceSpan showing the dressing; never invent a garment the prose does not show.* The extractor never decides
  what is worn — it records what the prose showed (I-06 untouched).
- Reconciliation: a garment fact naming an article the character does not wear AND no dressing evidence in the span
  is a flagged deviation (§3.4), not an auto-commit contradiction; a garment fact with dressing evidence commits
  (requirement 6: prose putting on a jacket IS the explanation; silence is not a contradiction, §14 amendment).

### 3.4 Verification: a new §13 class `WardrobeContinuity`

The LLM verifier batch (ARCHITECTURE-V2 §13) gains the worn state per present character and one new violation class
with two triggers:

- **named-not-worn**: the prose names/interacts with a garment the character is not recorded wearing, with no
  dressing shown (requirement 7 — the "jacket appears" case);
- **state-regression**: a garment re-worn/re-fastened with no dressing prose, or a removed garment still described as
  worn (requirement 3 — "remembered and carried forward").

Policy is configured per class in the `VerifierPolicy` catalog (seeded rows, UI-editable; Q4 recommends
`RejectStep` so the repair loop re-renders the position before the step commits; a violation that survives its
repairs is journaled as a deviation and — if the prose evidenced it — extracted as fact, so canon absorbs what the
reader saw while the flag remains in the journal). Deterministic checks are untouched: garments are prose-read, not
lexicon-scored.

### 3.5 Prompts: two new bounded sections, both data-driven

- **Character prompt** (`DramaPromptBuilder`): the wearer's own fold renders inside `SelfBody` as
  "You are wearing: …" (per-article line with state of dress, quoting the wardrobe item's authored RP prose
  (`NarrativeDescription`) — requirement: "use the wardrobe RP prose to know what the clothing is"). The prologue's
  static `clothing`/`default clothing` attribute lines stay; the live state supersedes them from step 1 on.
- **Scene prompt** (`DramaScenePromptBuilder`): a "WHAT EVERYONE IS WEARING" section, per present character, one
  line per article — the D-064 "HER STATE RIGHT NOW" precedent exactly (optional dictionary on
  `ScenePromptRequest`, appended after mood, budgeted, absent when the fold is empty).

Both sections are journaled with the step plan and budget-checked (`DRAMA-BUD-001`).

### 3.6 Timeshift (ruled 2026-11-30: A3): the engine re-dresses at declared discontinuities, and the prose acknowledges it

Two engine-declared re-dress triggers, both authored-data-driven, both journaled:

1. **The declared night skip** — `DayCycle.NightSkipMinutes > 0` (the multi-day pack's bedtime skip): each
   principal's outfit is re-resolved through §3.2 against the new day's first location hints and committed as
   Engine-provenance `garment-changed`/`garment-worn` facts at the advancing step, journaled with the skip.
2. **Arrival at a location whose authored garment expectations mismatch the worn set** (operator ruling A3): when a
   move lands a principal at a location whose authored `garmentHints` are non-empty and disjoint from the worn
   set's hints (hot tub declares `Swimwear`, the worn set is jeans-and-tee; the bedroom declares `Sleepwear`), the
   resolver re-runs against that location's hints (full pool → hint rank → lean → ordinal → seeded draw; invention
   path Q3a when nothing suits) and commits `garment-changed` facts with provenance Engine. The trigger is authored
   location data and a state predicate — a location with no authored `garmentHints` never re-dresses, a worn set
   that already matches never re-fires, and moving back to an unhinted room keeps the swimwear on (continuity, not
   a schedule).

**Requirement 7 stays intact (the reconciliation)**: an A3 re-dress is never a silent swap — the engine DECLARED
it (journaled facts + a `DramaWardrobeReResolved` debug event naming the location and the before/after), and the
scene prompt's wardrobe section carries an acknowledgment line ("she padded back out in her suit") so the writer
lands one clause of explanation in the prose. Every other change — a decision to undress, a robe thrown over — is
prose-driven and extracted (§3.3): no mention at all, the state persists; any mention of the change or the garment
("by the time he came back she was in her nightgown") is the explanation — a dressing scene is not required. No
counters, no undress stages (I-18: the triggers are authored data + state predicates).

### 3.7 Production studio: an engine-neutral wardrobe port, per-beat grounded

The `ISceneImageNarrativeContext` pattern (DATA-MODEL §9.3) is replicated:

- New Application-layer port `ISceneImageWardrobeContext.GetWornStateAsync(sessionId, interactionId)` →
  per-character worn state at that projected interaction's step clock. The **Drama** implementation folds the
  journal facts (reads the step, the head state at that step, and the pinned setup — the exact
  `DramaSceneImageNarrativeContext` shape); the **Legacy** implementation returns the documented
  not-tracked marker, and the legacy beat analysis keeps today's behavior byte-identical (rule: no silent
  downgrade in either direction — a Drama session with no garment facts renders "not established", which is what it
  already rendered).
- `SceneImageBeatAnalysisService`: the per-character "supplied clothing" line becomes the tracked state (articles +
  state of dress, quoting the wardrobe RP prose), and the rule becomes **"tracked wardrobe state is authoritative;
  refine its state of dress only from this beat's own prose; never add or drop an article the prose does not show"**.
- `SceneMomentEnrichmentContract`: the `clothing` output is validated against the supplied state — a returned
  article set that disagrees with the tracked set is a named contract violation, not a silent pass.
- `SceneBeatCatalogueSnapshotBuilder` / `SceneBeatProductionAssembler`: the `WardrobeContinuity` reference binds
  **per beat** to the wardrobe asset actually worn at that beat's clock (approved image required, via the existing
  readiness resolver); an engine-invented garment or an unapproved item keeps the requirement statement and reports
  the unapproved item, exactly as today's convention. The frozen state's `clothing` scalar — which
  `PromptPlanBuilder`, `StillBriefFactSheet`, and `SceneImagePovProjection` already render — is now state-grounded,
  so every downstream prompt surface inherits it with no second pipeline.

### 3.8 UI (operator inspection, I-16 shared surfaces)

- **DramaGenesisReview**: one line per character listing the resolved starting outfit (accepted with the seed).
- **DramaSessionInspector**: a wardrobe panel per character — article, garment, source (linked asset name or
  "engine-invented"), wear state, since-step, evidence span.
- **Scenario editor** (guided, `DramaKindDescriptors.cs` field): the location `garmentHints` chips
  (reusing the `WardrobeGarmentHintCatalog` labels — no second vocabulary).
- Wardrobe authoring itself is untouched — the existing Wardrobe tab and asset inspector remain the ONE authoring
  surface for garments and links (B-196).

## 4. File list (blast radius)

**Domain (pure, new + edits)**

| file | change |
|---|---|
| `Domain/RolePlay/Drama/State/Wardrobe/WornGarment.cs`, `WardrobeStateFold.cs` | NEW — the fold + records |
| `Domain/RolePlay/Drama/Catalog/Payloads/ScenarioSetup.cs` | `LocationDefinition.GarmentHints` (authored, nullable for pre-field packs); `CastMember.Wardrobe` (resolved snapshot, D-123 `Body` pattern) |
| `Domain/RolePlay/Drama/Rendering/ViewBuilder.cs` | fold output into `ActorFrame`/`ActorView` (wearer's own state) |
| `Domain/RolePlay/Drama/Verification/*` | the `WardrobeContinuity` class descriptor + verifier feedback shapes |
| `Domain/RolePlay/Drama/Extraction/ExtractedFact.cs` | no change (generic); garment types are catalog data |

**Web/Application Drama**

| file | change |
|---|---|
| `DramaWardrobeResolver.cs` (new, `Web/Application/RolePlay/Drama/`) | session-creation + night-skip resolution (pure core + link/lean services) |
| `Orchestration/DramaStepOrchestrator.cs` | fold wiring into prompts/extraction/verifier/commit; night-skip re-resolution stage |
| `Prompts/DramaPromptBuilder.cs` | "You are wearing" in `SelfBody` |
| `Prompts/DramaScenePromptBuilder.cs` | `WardrobeNotes` on `ScenePromptRequest` → "WHAT EVERYONE IS WEARING" |
| `DramaSessionCreation.cs` | resolver call + resolved-setup snapshot + seed facts |
| `Images/SceneImageWardrobeContext.cs` + `DramaSceneImageWardrobeContext.cs` (new) | the §3.7 port pair, registered in `DramaServiceCollectionExtensions`; the router lives in `Drama/Images/` (it consumes the Drama namespaces) beside `SceneImageNarrativeContext` |
| `Editors/DramaKindDescriptors.cs` | location `garmentHints` guided-editor field |
| `Components/Pages/DramaGenesisReview.razor`, `DramaSessionInspector.razor` | §3.8 panels (razor-editing rules apply) |

**Engine-neutral image pipeline (shared, not legacy-RP files)**

| file | change |
|---|---|
| `SceneImageBeatAnalysisService.cs` | supplied-clothing line + rule §3.7 |
| `SceneMomentEnrichmentContract.cs` (+ its handler) | clothing validation §3.7 |
| `SceneBeatCatalogueSnapshotBuilder.cs`, `SceneBeatProductionAssembler.cs` | per-beat `WardrobeContinuity` binding |
| `LegacySceneImageWardrobeContext.cs` (new) | documented not-tracked implementation |

**Content (seeds, P9: generated/regenerated, never hand-edited)** — new `FactType` entries
(`content/drama/FactType/garment-*.md` with provenance), scenario setup regeneration for location garment hints,
`VerifierPolicy` seed rows for the new class.

**Untouched**: legacy RP engine files (`RolePlayContinuationService`, legacy prompt slots — B-196's
`ICharacterWardrobeTextResolver` keeps serving legacy sessions unchanged), `DramaState` schema, `AgentRuntime`,
the journal/state-hash formats, wardrobe authoring UI.

## 5. What this design never does (rule compliance)

- No fallback/default garment anywhere: absent links, unmatched hints, or empty folds are **documented absences**
  ("not established"), named in diagnostics and journaled — never a substituted outfit.
- One decision path per behavior: worn state folds ONE fact log; wardrobe links resolve through ONE owner→link
  service; lean through ONE evaluator; the studio reads ONE port.
- No script (I-18): no step counters, no "undress stage"; garment facts are events the prose showed plus two
  engine-declared transitions (genesis start, declared night skip).
- The prose model never decides what is worn (I-06): extraction records evidence; the fold is deterministic.
- Every behavior control is catalog/DB data edited through guided editors (VerifierPolicy rows, location hints,
  lean rules) — nothing in `appsettings*.json`, nothing code-only.

## 6. Slices (implementation order, each ends green)

- **W1 — state + resolution + prompts**: fold, fact-type seeds, resolver, genesis seed facts, character/scene prompt
  sections, session-creation snapshot, genesis review line, inspector panel. Unit + replay tests.
- **W2 — extraction + verification**: extraction prompt/parse/reconcile for garment types, verifier class +
  policies + repair-loop wiring. Contract tests on recorded fixtures.
- **W3 — production studio**: the port pair, beat-analysis/enrichment grounding, per-beat wardrobe reference
  binding, fact-sheet lines. Snapshot/binding tests.
- **W4 — content + night**: scenario pack regeneration (location hints), full suite, then the acceptance night
  (`NEEDS-A-NIGHT-MATRIX.md` row): the D-135 acceptance — a prose garment not in state is flagged; an authored
  garment survives into renders that reference it; no object/prop scope creep.

## 7. Test plan

Table-driven fold tests (put-on/adjust/remove/change-over/night-skip ordering, edit truncation); extraction contract
tests (canonical-name rule, dressing-evidence rule, discard paths); verifier policy tests (named-not-worn,
state-regression, repair-then-absorb); replay determinism (fold from journal only); snapshot builder tests
(per-beat binding, unapproved reporting); the night per §6 W4.

## 8. Spec changes this request authorizes (§25 impact list)

- **ARCHITECTURE-V2 §13** — new violation class `WardrobeContinuity` (+ policy seeding).
- **ARCHITECTURE-V2 §14** — garment fact extraction rules (canonical vocabulary, dressing evidence).
- **ARCHITECTURE-V2 §12.2/§12.3** — the fold-derived worn-state block in the view/prompt contract.
- **ARCHITECTURE-V2 §16** — night-skip wardrobe re-resolution.
- **DATA-MODEL §3.2** — `LocationDefinition.garmentHints`; `CastMember` resolved wardrobe snapshot;
  `FactType` payload gains the `Wardrobe` outcome class; new `garment-*` fact-type entries.
- **DATA-MODEL §13** — new debug events (`DramaWardrobeResolved`, `DramaWardrobeReResolved`) alongside the
  existing `DramaFactCommitted` for garment facts.
- **DATA-MODEL §12** — diagnostic code `DRAMA-WRD-001` (required wardrobe data missing/invalid, fail-fast).

## 9. DECISION QUEUE (operator rulings 2026-11-30 recorded in §10)

| # | question | options | recommendation |
|---|---|---|---|
| Q1 | Where garment state lives | (a) facts + read-time fold; (b) new `AgentRuntime` sub-model | **(a)** — RULED (a) |
| Q2 | Who picks the initial outfit | (a) deterministic resolver (pool → hint rank → lean → ordinal → seeded draw); (b) genesis LLM proposes from the linked wardrobe | **(a)** — RULED (a) |
| Q3 | Who writes an invented garment | RULED in part: the pool is ALL linked garments (hints rank, never filter); invention only when no linked garment suits. Remainder RULED (a): the genesis/step LLM proposes one named garment (validated, journaled) | **(a)** — RULED (a) |
| Q4 | Policy for `named-not-worn` | (a) `RejectStep` (repair loop re-renders; absorbs only if it survives); (b) `AcceptWithDeviation` (flag only) | **(a)** — RULED (a) |
| Q5 | The autonomous re-dress triggers | §9.1 | **A3** — RULED (night skip + location-arrival mismatch, engine-declared and prose-acknowledged per §3.6) |
| Q6 | Drama-side lean input | §9.2 | **(a)** — RULED (Drama-scoped lean rule rows) |

### 9.1 Q5 in detail — what the engine may re-dress without prose (RULED: A3)

First, the three cases the plan already separates (this is the "not every wardrobe change needs to be explicitly
stated" part, which does NOT need a ruling — it is the evidence bar):

1. **No mention at all** → the worn state persists untouched. The engine never swaps clothes inside a running
   scene — jeans stay jeans; this is what kills the "jeans in one beat, t-shirt the next" break.
2. **Any mention of the change or the garment** ("by the time he came back she was in her nightgown", "she stepped
   out of her heels") → extraction updates the state. A dressing SCENE is not required — naming it is the
   explanation.
3. **The autonomous timeshift** → the engine re-resolves and commits new `garment-*` facts with provenance Engine,
   journaled with the skip. No prose needed because the reader was not there.

What remains to rule is case 3's trigger:

- **A1 — declared night skip only.** `DayCycle.NightSkipMinutes > 0` is today the only multi-hour jump in the world
  model (ordinary advances are storylet duration + gap in minutes). Pro: zero new configuration, fires exactly once
  per day boundary, cannot misfire. Con: a future pack that authors another long skip (a time-skip beat, a
  "the next afternoon" jump) would leave yesterday's clothes on — the trigger is tied to one mechanism.
- **A2 — night skip PLUS a configured obvious-timeshift band.** Any single step whose clock advance crosses a
  configured threshold (a UI-backed, persisted `EngineSettings` band, e.g. ≥ 240 minutes) triggers the same
  re-resolution, whatever caused the jump. Pro: encodes "an obvious timeshift where the character would not be
  wearing the same clothing" as DATA, so future long skips inherit the correct behavior; the threshold is visible
  and editable; with the current packs it behaves identically to A1 (only the night skip is that long). Con: one
  more setting to author; a threshold chosen badly (too low) would re-dress on a long ordinary beat — mitigated by
  seeding it high (4 hours) where no ordinary beat can reach.
- **A3 — night skip + location-facility re-dress** (auto change on arriving at a pool/bedroom whose location
  declares a changing facility). Con: this is schedule-driven dressing — clothes change because a door opened, with
  no prose showing it, which is exactly the unexplained swap requirement 7 forbids, and it edges toward the legacy
  phase system (I-18). Not recommended; listed because it is the "hot tub arrival" reading of the original request.

**Recommendation was A2; the operator ruled A3** (2026-11-30). The recorded reconciliation (§3.6): the location
trigger fires only on authored `garmentHints` mismatch, the change is engine-DECLARED (journaled facts + debug
event), and the scene prompt acknowledges it so the reader gets a line of explanation — requirement 7 is satisfied
by declaration + acknowledgment rather than by prose-only evidence.

### 9.2 Q6 in detail — how Drama state feeds the wardrobe lean rules (RULED: a)

The lean rules (B-196) are already persisted, role-scoped, UI-editable rows: *when a character of role X sits at
comparison/threshold on stat S, prefer Modest / Revealing / ExhibitionFriendly garments*.

- **(a) Drama-scoped rule rows.** The lean table gains rows authored against Drama dimension paths
  (`affect.arousal`, `disposition.exhibitionism`, …) — the same editor, the same evaluator, one rules table. The
  Drama resolver passes the accepted genesis values keyed by those paths; a rule naming a path the agent does not
  carry simply does not match (documented absence, no lean line — the B-196 convention).
  **Pro:** everything the lean does is visible and editable in the UI the rules already live in; no mapping code to
  disagree with the editor; adding a new lean (e.g. `disposition.voyeurism`) is authoring, not a code change; Drama
  and legacy rules cannot silently collide because they name different stat vocabularies.
  **Con:** the lean table must be seeded with Drama rows before the feature does anything (a seeding pass, seeded
  with the rest per I-15); an operator must know a Drama dimension path to author one (the guided editor's field
  help carries the pinned dimension registry, mitigating this).
- **(b) A fixed code mapping** Drama dims → the five canonical legacy stat names, feeding the existing rows
  unchanged.
  **Pro:** zero new authoring; the existing seeded rules work on Drama sessions immediately.
  **Con:** the mapping is hidden code the rules editor cannot see or change — a rule says "Arousal ≥ 50" but the
  value arriving is `affect.arousal` through a mapping nobody can inspect; when the mapping is wrong (or a legacy
  stat has no Drama equivalent — legacy stats like `SelfEsteem` have no Drama dim), the rule silently stops
  matching, which is a hidden behavior branch — the exact shape the no-fallback/no-hidden-branch rules forbid. It
  also couples the Drama engine to the legacy adaptive-stat vocabulary (isolation rule 12).

**Recommendation: (a).** The cons of (b) are not style objections: a mapping the editor cannot see is the same
class of defect D-134 documented for descriptions, and the isolation rule names the legacy stat vocabulary as
legacy-only.

## 10. RULING LOG (D-135)

| date | ruling |
|---|---|
| 2026-11-29 | Garments for characters only; bags/objects out of scope (world objects stay with S5/B-188). |
| 2026-11-30 | Operator scope expansion: wardrobe state serves prompt prose AND the production studio; exact clothing + per-article state of dress (underwear/bra); Asset-Manager wardrobe as main source (RP prose describes, garment hints rank); invented garments allowed and tracked identically; no garment appears without an explanation; no unexplained swaps. |
| 2026-11-30 | **Q1 = (a)** facts + read-time fold. |
| 2026-11-30 | **Q2 = (a)** deterministic resolver. |
| 2026-11-30 | **Q3 (scope part)** the candidate pool is ALL of the character's linked garments — hints RANK the pool, never filter it; a character can change clothing mid-session; the extraction evidence bar is "the prose names the change or the garment", not a dressing scene. Invention-source sub-ruling (LLM proposes vs configured default) still open, recommendation (a). |
| 2026-11-30 | **Q4 = (a)** `RejectStep` with the repair loop; survives-policy absorbs with a journaled deviation. |
| 2026-11-30 | Q5, Q6: operator asked for the detailed mechanics/pros-cons (§9.1, §9.2) before ruling. |
| 2026-11-30 | **Q5 = A3** — the engine re-dresses at the declared night skip AND on arrival at a location whose authored garment hints mismatch the worn set. Reconciliation recorded: the trigger is authored location data + a state predicate (no schedule, no counters); the change is engine-declared (journaled facts, `DramaWardrobeReResolved` event) and the scene prompt acknowledges it in a line, so no swap is ever silent. The obvious-timeshift band (A2's extra setting) was NOT adopted. |
| 2026-11-30 | **Q6 = (a)** Drama-scoped lean rule rows authored against Drama dimension paths in the existing UI-backed lean table; no hidden code mapping. |
| 2026-12-03 | **Q7 (act staging vs the wardrobe) = the act's code wins on exposure, and the wardrobe supplies/moves it — it is not "the writer's problem".** `ActStaging`'s `Exposure` (`cloth`/`freed`/`bare`/`undressed`, capped by the place's undress limit) stays derived from the act's code depth: an act is never downgraded to `cloth` because a garment is recorded, and never flipped ineligible (that produces the "reads shallower than its code" Crossing violation). What changes is that staging is FED the folded wardrobe and, when the state does not already provide the exposure the act needs, the beat **declares the minimum transition** — `garment-adjusted` before `garment-removed`, only the slots at the point of contact — as engine-provenance facts committed WITH the step (the Q5/A3 acknowledgement contract), so the writer renders it and the extraction records it. A character with **nothing recorded** gets no garment assertion at all: staging neither blocks nor invents clothing. Evidence for "not the writer's problem": the prose was rejected for garment contradictions twice on 2026-12-03 (sessions `5f370443`, `b6253f77` — `namedNotWorn`), so a staging line that ignores the wardrobe manufactures a guaranteed repair loop. |
| 2026-11-30 | **Q3 remainder = (a)** the genesis/step LLM proposes the rare invented garment; validated, journaled, tracked identically. |

**All six decisions are ruled. The plan is decision-complete; implementation awaits the operator's explicit go-ahead
(the change-gate rule: the approved plan is the approval unit and then W1–W4 run in one pass).**

After the remaining rulings: the approved plan is the approval unit — every slice W1–W4 runs in one pass, tests green
at each slice, and the result is reported once at the end (repo change-gate rule).

**Rollback round-trip audit (2026-12-03, the arc implementor rolled the wardrobe wiring back and re-applied it).** Verified
intact and singular: `StagingGarments` (`For`/`Clause`/`AssertSlots`), the `garments` parameters on `ActStaging.Select`,
`Wardrobes` on `ContractRequest` + `Garments` on `ContractSet`, and the orchestrator chain — fold -> `contracts.Garments` ->
`stagingGarmentFacts` -> `beatWardrobeState` -> verifier wardrobe -> `acceptedProseFacts` **once each** (no duplicated side
effects). Every other wardrobe marker survived: the D-167 fold asset preservation, the starting occasion
(`ScenarioSetup.StartingGarmentHints` + genesis + editor), whole-word article matching, base layers following the lean,
`WardrobeLeanStatMap`, both extraction-prompt rules, the UI create-path catalogue call, the asset garment-hints
column/projector/studio/DbQuery command, the studio wardrobe router under `Drama/Images`, the per-beat binding map, the
enrichment clothing check, and the D-164 seeder prune fix with both of its regression tests. Build clean; 109 targeted +
241 arc/wardrobe tests green; seeder 6/6. The only loss was documentation: the `StagingGarments` doc comment and
per-branch comments (including the "never a downgrade" rationale) were dropped in the re-apply and have been restored.

**D-373 follow-up (2026-12-14, session 2355abfb steps 11-13):** a real removal quoted with a pronoun (stepped out of the last of it and let it fall; drew them down and off) must not be dropped by the garment-slot gate. The gate grounds the article or the descriptive garment in the reader-visible paragraph containing the span; the garment-removed/garment-adjusted fact types carry the optional descriptive garment; the extraction prompt requires the garment word. The earring paragraph still names no dress and is still rejected. Pack 1.9.127; tests DramaExtractionClientTests 21/21.

**D-382 (2026-12-15, session 1e56d413 step 3, operator):** the recorded wardrobe list is a baseline, not an allow-list. 
amedNotWorn is retired for the verifier; a new garment the actor introduces (swim trunks at the tub) is recorded as garment-worn from the body even when the character is already wearing it and no dressing is shown. The continuity rule is the recorded state: Removed-shown-worn, the staging stay-on contradiction, and a recorded Worn/Adjusted garment replaced by different clothes with no shown or logical explanation. The D-239 removal filter keeps the replacement claim.
