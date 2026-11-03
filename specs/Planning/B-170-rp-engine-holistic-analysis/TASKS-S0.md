# B-170 Slice S0 - Tasks

Spec: `SLICE-S0.md`. Template: `IMPLEMENTATION-HANDOFF.md` section 7. Run the full suite (about 6 minutes) at the end
of every task that changes code; use a focused `--filter` while iterating. Never stop the running web app; never use
`git restore` / `git checkout --` / `git reset --hard`; commit only when the operator asks.

| Task | Title | Depends on | Tier |
|---|---|---|---|
| T-S0-01 | Create the epic branch | - | cheap |
| T-S0-02 | Make the vendored Qwen prompt bytes match on every machine | 01 | cheap |
| T-S0-03 | Skip the 28 excused tests (O-1) | 01 | cheap |
| T-S0-04 | B-171: encounter thresholds from configuration only | 01 | cheap |
| T-S0-05 | Repository-root helper and fallback scanner | 01 | cheap |
| T-S0-06 | Build the legacy fallback debt list and its summary | 05 | strong |
| T-S0-07 | No-fallback guard test | 05, 06 | cheap |
| T-S0-08 | G0 evidence and backlog updates | 02, 03, 04, 07 | cheap |

---

## T-S0-01: Create the epic branch

- Workstream / backlog: S0 / B-170 (O-18)
- Depends on: -
- Model tier: cheap
- Read first: `EXECUTION-PLAN.md` section 7
- Create / modify: git branch only
- Contract: `git switch -c b170-drama-engine development` from a clean `development` (if the working tree has
  unrelated changes, stop and ask the operator - never stash, reset, or restore them)
- Behavior: 1. Confirm `git rev-parse --abbrev-ref HEAD` = `development`. 2. Create and switch. 3. Do not push.
- Tests: none
- Out of scope: commits, pushes
- Done when: `git rev-parse --abbrev-ref HEAD` prints `b170-drama-engine`

## T-S0-02: Make the vendored Qwen prompt bytes match on every machine

- Workstream / backlog: S0 / B-172
- Depends on: T-S0-01
- Model tier: cheap
- Read first: `DreamGenClone.Tests/RolePlay/QwenPromptEnhancerPromptAssetTests.cs`,
  `helpers/qwen-prompt-enhancer/prompts/manifest.json`
- Create / modify: `.gitattributes` (new, repo root); `helpers/qwen-prompt-enhancer/prompts/system_prompt_t2i.txt`,
  `helpers/qwen-prompt-enhancer/prompts/system_prompt_edit.txt` (line endings only)
- Contract: `.gitattributes` content: `helpers/qwen-prompt-enhancer/prompts/*.txt -text`
- Behavior: 1. Add the attribute. 2. Convert the two files' CRLF to LF in place (PowerShell:
  `[IO.File]::WriteAllText($p, ([IO.File]::ReadAllText($p) -replace "`r`n", "`n"))`, using a UTF-8 encoding without
  BOM if the file has none - check the first bytes before writing). 3. `git ls-files --eol helpers/qwen-prompt-enhancer/prompts/`
  must show `i/lf w/lf attr/-text` for both `.txt` files. 4. `git status` must not list them as modified. 5. If the hash
  still differs, stop and report (do not edit the manifest or the test).
- Tests: `dotnet test --filter "FullyQualifiedName~QwenPromptEnhancerPromptAssetTests"` - all pass
- Out of scope: the manifest, the test, any other file's line endings
- Done when: both hash cases pass on this machine; nothing else changed

## T-S0-03: Skip the 28 excused tests (O-1)

- Workstream / backlog: S0 / B-172
- Depends on: T-S0-01
- Model tier: cheap
- Read first: `SLICE-S0.md` section 3
- Create / modify: `DreamGenClone.Tests/RolePlay/CharacterLoraCoveragePlanGeneratorTests.cs`,
  `DreamGenClone.Tests/RolePlay/CharacterLoraCoverageSchemaTests.cs`,
  `DreamGenClone.Tests/RolePlay/CharacterLoraCellTemplateSeedTests.cs`,
  `DreamGenClone.Tests/RolePlay/SceneImageResolutionTests.cs` (locate each class with a search; paths may differ)
- Contract: on each failing method only, `[Fact(Skip = Excused)]` / `[Theory(Skip = Excused)]` with, per class,
  `private const string Excused = "O-1 / B-172: pre-existing failure excused by the operator on 2026-11-03; purge with the image/LoRA test cleanup.";`
- Behavior: 1. Annotate exactly these methods - `CharacterLoraCoveragePlanGeneratorTests`:
  `Generate_MatchesTheCaptureMatrixPerDistance` (theory), `Generate_MatchesTheCaptureMatrixPerAngle` (theory),
  `Generate_MeetsEveryDiversityMinimum`, `Generate_CoversEveryFaceReferenceExactlyWhereAFaceExists`,
  `Generate_NeverPairsALightWithASettingItCannotOccurIn`, `Generate_NeverRepeatsACondition`,
  `Generate_WorksOnAFreshStore_WithNoExplicitEnsure`, `Generate_KeepsOneUniqueSeedPerCellInsideTheConfiguredRange`,
  `Generate_SnapshotsTheVocabularyFromTheStore`, `Generate_BalancesClothedAndUnclothedHalfAndHalf`,
  `Generate_UsesTheConfiguredAspectPerDistance`, `Generate_VariesThePoseClassAndNeverRepeatsItSideBySide`,
  `Generate_RefusesWhenTheConfiguredMinimaDisagreeWithTheMatrix`, `Policy_IsSeededByTheFirstOpen_NotOnlyByAnExplicitEnsure`,
  `Generate_IsDeterministicApartFromItsTimestamp`, `Generate_ProducesTheConfiguredMatrix`,
  `Generate_HoldsOutTheVariationCellsAndTheBehindPair`, `Generate_ClaimsAStanceOnlyWhereTheFramingCanShowIt`;
  `CharacterLoraCoverageSchemaTests.DescribeGaps_OnACompletePlan_IsEmpty`;
  `CharacterLoraCellTemplateSeedTests.RenderKeys_AreTheTwelveFamilyFramingCombinations`;
  `SceneImageResolutionTests.ImageEditorResolver_QmaCameraOn21NativeGraph_ResolvesAndExposesTheQmaTrigger`.
  2. Change nothing else in those files (no assertion, no setup). 3. Methods in those classes that pass stay unskipped.
- Tests: full suite - the 28 cases report Skipped with the reason
- Out of scope: fixing or deleting the tests
- Done when: the suite shows exactly 28 skipped; the method list above is pasted into the B-172 backlog row

## T-S0-04: B-171 - encounter thresholds from configuration only

- Workstream / backlog: S0 / B-171
- Depends on: T-S0-01
- Model tier: cheap
- Read first: `DreamGenClone.Infrastructure/Configuration/RolePlayMemoryOptions.cs`,
  `DreamGenClone.Web/Program.cs` (line ~71), `DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs`
  (`TryDetectEncounterStartAsync` ~5568, `TryDetectEncounterBoundaryAsync` ~5750), both appsettings files
- Create / modify: the three files above; `DreamGenClone.Tests/RolePlay/RolePlayMemoryOptionsValidationTests.cs` (new)
- Contract: `SLICE-S0.md` section 4.1, verbatim
- Behavior: 1. Remove the two `= 0.70m` initializers and make both properties `decimal?`; update their XML comments
  (no "Default:" text). 2. Replace `Configure<RolePlayMemoryOptions>` with the validated registration. 3. Replace both
  `?? 0.70m` reads with the two-step fail-fast reads; keep them after the existing early returns. 4. Leave
  `Math.Max(12, ...)` and every other line untouched (debt list, O-2/O-6).
- Tests: `RolePlayMemoryOptionsValidationTests` - build an `OptionsBuilder` through a `ServiceCollection` with in-memory
  configuration and assert, table-driven: both keys 0.70 -> valid; start missing -> `OptionsValidationException`
  naming `EncounterStartConfidenceThreshold`; end missing -> names `EncounterEndConfidenceThreshold`; 0 -> invalid;
  1.01 -> invalid; 1 -> valid. Extract the registration into `RolePlayMemoryOptionsRegistration.Add(IServiceCollection, IConfiguration)`
  in `DreamGenClone.Infrastructure/Configuration/` so the test and `Program.cs` call the same code.
- Out of scope: the other `RolePlayMemoryOptions` initializers (debt)
- Done when: `grep "?? 0.70m"` finds nothing; new tests pass; full suite green (28 skipped)

## T-S0-05: Repository-root helper and fallback scanner

- Workstream / backlog: S0 / B-176
- Depends on: T-S0-01
- Model tier: cheap
- Read first: `SLICE-S0.md` section 4.2
- Create / modify: `DreamGenClone.Tests/Architecture/TestRepositoryRoot.cs`,
  `DreamGenClone.Tests/Architecture/FallbackScanner.cs`, `DreamGenClone.Tests/Architecture/FallbackScannerTests.cs`
- Contract:
  ```csharp
  internal static class TestRepositoryRoot { internal static string Find(); }
  internal sealed record FallbackHit(string File, string Rule, int Line, string Text);   // Text = trimmed, whitespace collapsed
  internal static class FallbackScanner
  {
      internal static IReadOnlyList<FallbackHit> Scan(string relativePath, string source);
  }
  ```
- Behavior: 1. Rules F1-F6 exactly as in `SLICE-S0.md` section 4.2. 2. Strip `//` comments (outside strings), skip
  lines whose trimmed text starts with `///`, blank out the contents of regular, verbatim, interpolated, and raw string
  literals before matching (keep line numbers). 3. F4 uses brace matching from each `catch` to the end of its block
  and reports the `catch` line. 4. `relativePath` uses `/` separators. 5. No file I/O inside `Scan`.
- Tests: `FallbackScannerTests` - one `[Theory]` per rule with at least three positive and three negative snippets:
  `?? throw new X()` not F1; `"a ?? b"` in a string not F1; `// x ?? 1` not F1; `catch (Exception) { throw; }` not F4;
  multi-line `catch { log(); }` is F4; `Math.Max(0, x)` is F5; `Math.Max(a, b)` not F5; `x ? y : 50.0;` is F6;
  `Foo(count: 12)` not F6.
- Out of scope: reading the repository, the debt list
- Done when: scanner tests pass; full suite green

## T-S0-06: Build the legacy fallback debt list and its summary

- Workstream / backlog: S0 / B-176
- Depends on: T-S0-05
- Model tier: strong (classification judgment)
- Read first: `SLICE-S0.md` section 4.2; the B-176 backlog row (known behavior sites)
- Create / modify: `DreamGenClone.Tests/Architecture/rp-fallback-debt.json`,
  `DreamGenClone.Tests/DreamGenClone.Tests.csproj` (copy the JSON to output),
  `specs/Planning/B-170-rp-engine-holistic-analysis/FALLBACK-DEBT.md`
- Contract: the debt-list schema in `SLICE-S0.md` section 4.2
- Behavior: 1. Produce the raw scan with a one-off temporary test (not committed) that runs `FallbackScanner` over the
  legacy scope and writes JSON to `artifacts/tmp/b176/scan.json` (git-ignored); delete the temporary test afterwards.
  2. Fill `exclusions` with media-pipeline files (scene image, scene asset, scene beat, production media,
  video, LoRA, wardrobe, pose, identity, ComfyUI) - each with the reason "media pipeline, not RP engine behavior";
  stop and ask if a file's category is unclear. 3. Classify each entry: `behavior` (changes RP decisions, prompts,
  thresholds, selection, or stats), `display` (labels, logging, UI text), `infrastructure` (I/O plumbing). 4. Every
  site named in the B-176 backlog row must appear as `behavior` with a `note`. 5. Set `baselineCount` = entry count.
  6. `FALLBACK-DEBT.md`: counts per file x category, the full `behavior` list with notes, the exclusions list, and
  how to retire an entry.
- Tests: covered by T-S0-07
- Out of scope: fixing any entry
- Done when: the JSON validates against the schema; every B-176 named site is present; the summary exists

## T-S0-07: No-fallback guard test

- Workstream / backlog: S0 / B-176
- Depends on: T-S0-05, T-S0-06
- Model tier: cheap
- Read first: `SLICE-S0.md` section 4.2
- Create / modify: `DreamGenClone.Tests/Architecture/RolePlayNoFallbackGuardTests.cs`
- Contract: four facts - `DramaFolders_HaveNoFallbacks`, `LegacyFolders_MatchTheDebtList`,
  `DebtList_DoesNotGrow`, `Exclusions_ExistAndHaveReasons`
- Behavior: the four behaviors in `SLICE-S0.md` section 4.2; failure messages list every offending
  `file:line rule text`. `DramaFolders_HaveNoFallbacks` passes vacuously until Drama folders exist and must not be
  skipped.
- Tests: the class itself; plus a temporary local check (not committed) that adding `var x = y ?? 1;` to a legacy RP
  file makes `LegacyFolders_MatchTheDebtList` fail
- Out of scope: the I-10 isolation test (S2)
- Done when: the four facts pass; full suite green (28 skipped)

## T-S0-08: G0 evidence and backlog updates

- Workstream / backlog: S0 / B-171, B-172, B-176
- Depends on: T-S0-02, T-S0-03, T-S0-04, T-S0-07
- Model tier: cheap
- Read first: `EXECUTION-PLAN.md` section 3 (G0)
- Create / modify: `specs/Planning/backlog.md` (B-171, B-172, B-176 rows), `EXECUTION-PLAN.md` (G0 evidence line)
- Behavior: 1. Run the full suite and record total / passed / skipped / failed and duration. 2. Set B-171 and B-176
  to `implemented`, B-172 to `implemented` with the excused list. 3. Add a dated G0 evidence line to
  `EXECUTION-PLAN.md`. 4. Keep every backlog row at exactly 7 pipes.
- Tests: full suite
- Out of scope: committing (the operator decides)
- Done when: the G0 checks 1-5 in `SLICE-S0.md` section 8 are all true and reported to the operator
