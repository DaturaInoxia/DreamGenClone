# B-170 Slice S0 - Stabilize (B-171, B-172, B-176)

| Field | Value |
|---|---|
| Status | **APPROVED by the operator 2026-11-03 (O-19)** - execute T-S0-01..08 to completion in one run (the approved plan is the approval unit); stop only for a scope change, a destructive action not covered here, or a blocker |
| Branch | `b170-drama-engine`, created from `development` as the first task (O-18) |
| Exit gate | G0 (`EXECUTION-PLAN.md` section 3) |
| Tasks | `TASKS-S0.md` |
| Machine | Any machine (no live AI calls in S0) |

## 1. Goal

Give the epic an honest, stable baseline: the one known no-fallback violation in the encounter thresholds fixed, the
suite green with the excused failures skipped by name, every fallback in RP code inventoried, and a guard test that
stops new fallbacks - zero tolerance in Drama Engine folders, a non-growing debt list for legacy code.

## 2. Scope

| In scope | Out of scope |
|---|---|
| Create the epic branch (O-18) | Any Drama Engine code (S2) |
| B-171: both encounter-confidence thresholds from configuration only; fail fast at startup when missing | Fixing the other legacy fallbacks (accepted debt, O-2); they are listed, not fixed |
| B-172: skip the 28 excused failures with a reason citing O-1 / B-172; list them | Deleting the excused tests (later image/LoRA cleanup, O-1) |
| B-172 (found 2026-11-03): two `QwenPromptEnhancerPromptAssetTests` cases fail only on machines with `core.autocrlf=true` (working copy CRLF, index LF); fix the line endings, not the test | Changing any test assertion |
| B-176: complete inventory, guard test, debt list, human-readable summary | The Drama isolation test (I-10) - S2, once Drama folders exist |
| A shared test helper that finds the repository root | Refactoring existing tests to use it |

## 3. Baseline evidence (2026-11-03, this machine)

`dotnet test DreamGenClone.Tests/DreamGenClone.Tests.csproj`: total 4,938, passed 4,908, **failed 30**, skipped 0,
5 min 57 s.

| Failing | Count | Fate |
|---|---|---|
| `CharacterLoraCoveragePlanGeneratorTests` (16 facts + 2 theories with 4 and 5 cases) | 25 | Skip, O-1 |
| `CharacterLoraCoverageSchemaTests.DescribeGaps_OnACompletePlan_IsEmpty` | 1 | Skip, O-1 |
| `CharacterLoraCellTemplateSeedTests.RenderKeys_AreTheTwelveFamilyFramingCombinations` | 1 | Skip, O-1 |
| `SceneImageResolutionTests.ImageEditorResolver_QmaCameraOn21NativeGraph_ResolvesAndExposesTheQmaTrigger` | 1 | Skip, O-1 |
| `QwenPromptEnhancerPromptAssetTests.TheVendoredPromptMatchesItsRecordedHash` (`system_prompt_t2i.txt`, `system_prompt_edit.txt`) | 2 | **Fix**: the test hashes raw bytes; `git ls-files --eol` shows `i/lf w/crlf` because `core.autocrlf=true` converted them on checkout. Not covered by O-1 |

Expected after S0: failed 0, skipped 28 (both machines).

## 4. Contracts introduced or changed

### 4.1 B-171

```csharp
// DreamGenClone.Infrastructure/Configuration/RolePlayMemoryOptions.cs - the two thresholds lose their initializers
public decimal? EncounterStartConfidenceThreshold { get; init; }
public decimal? EncounterEndConfidenceThreshold { get; init; }

// DreamGenClone.Web/Program.cs line 71 - replaces services.Configure<RolePlayMemoryOptions>(...)
builder.Services.AddOptions<RolePlayMemoryOptions>()
    .Bind(builder.Configuration.GetSection(RolePlayMemoryOptions.SectionName))
    .Validate(o => o.EncounterStartConfidenceThreshold is > 0m and <= 1m,
        "RolePlayMemory:EncounterStartConfidenceThreshold must be configured with a value in (0, 1].")
    .Validate(o => o.EncounterEndConfidenceThreshold is > 0m and <= 1m,
        "RolePlayMemory:EncounterEndConfidenceThreshold must be configured with a value in (0, 1].")
    .ValidateOnStart();
```

`RolePlayEngineService.TryDetectEncounterStartAsync` (line ~5579) and `TryDetectEncounterBoundaryAsync` (line ~5786):

```csharp
var memoryOptions = _memoryOptions?.Value
    ?? throw new InvalidOperationException("B-171: RolePlayMemory options are not registered; encounter detection needs RolePlayMemory:EncounterStartConfidenceThreshold.");
var threshold = memoryOptions.EncounterStartConfidenceThreshold
    ?? throw new InvalidOperationException("B-171: RolePlayMemory:EncounterStartConfidenceThreshold is not configured.");
```

(and the `End` equivalent). Both reads stay after the existing early returns, so code paths without semantic inference
are unaffected. `appsettings.json` and `appsettings.Development.json` already carry both keys (0.70).

### 4.2 B-176 guard test

| Item | Path |
|---|---|
| Repo-root helper | `DreamGenClone.Tests/Architecture/TestRepositoryRoot.cs` - `internal static string Find()`: walks up from `AppContext.BaseDirectory` to the folder containing `DreamGenClone.sln`; throws `InvalidOperationException("DreamGenClone.sln not found above <dir>")` |
| Scanner | `DreamGenClone.Tests/Architecture/FallbackScanner.cs` - pure: `IReadOnlyList<FallbackHit> Scan(string relativePath, string source)` |
| Guard test | `DreamGenClone.Tests/Architecture/RolePlayNoFallbackGuardTests.cs` |
| Debt list | `DreamGenClone.Tests/Architecture/rp-fallback-debt.json` (copied to output) |
| Summary | `specs/Planning/B-170-rp-engine-holistic-analysis/FALLBACK-DEBT.md` |

Rules (the scanner ignores `//` and `///` comment lines and the contents of string literals):

| Rule | Pattern | Drama folders | Legacy RP folders |
|---|---|---|---|
| F1 | `??` not followed by `throw` | forbidden | debt-listed |
| F2 | `??=` | forbidden | debt-listed |
| F3 | `GetValueOrDefault(` | forbidden | debt-listed |
| F4 | A `catch` block whose body contains no `throw` | forbidden | debt-listed |
| F5 | `Math.Max(` / `Math.Min(` / `Math.Clamp(` with a numeric literal argument | forbidden | debt-listed |
| F6 | A conditional expression whose false branch is a numeric literal (`: 50.0;`, `: 12)`) | forbidden | debt-listed |

Scope: legacy = `.cs` under `DreamGenClone.Web/Application/RolePlay/`, `DreamGenClone.Web/Domain/RolePlay/`,
`DreamGenClone.Application/RolePlay/`, `DreamGenClone.Domain/RolePlay/`, `DreamGenClone.Infrastructure/RolePlay/`, minus
`Drama/` subfolders and minus the media-pipeline files listed under `exclusions` (each with a reason). Drama = every
`.cs` under a `RolePlay/Drama/` folder of the four production projects (`DreamGenClone.Domain`, `.Application`,
`.Infrastructure`, `.Web`); no exclusions and no debt entries allowed there. Test projects and the harness are not
scanned.

Debt list schema:

```json
{
  "schemaVersion": 1,
  "baselineCount": 0,
  "exclusions": [ { "path": "DreamGenClone.Web/Application/RolePlay/SceneImageService.cs", "reason": "media pipeline, not RP engine behavior" } ],
  "entries": [
    { "file": "DreamGenClone.Web/Application/RolePlay/RolePlayContinuationService.cs", "rule": "F1",
      "text": "<trimmed line, whitespace collapsed>", "occurrence": 1,
      "category": "behavior | display | infrastructure", "ticket": "B-176", "note": "MaxPromptChars ?? 35000" }
  ]
}
```

Test behavior:

1. Drama scope: any hit fails, naming file, line, rule, and text.
2. Legacy scope: the multiset of `(file, rule, text, occurrence)` hits must equal `entries`. A hit not in the list
   fails ("new fallback in legacy RP code: fix it; legacy files take bug fixes only (O-6)"). An entry with no hit fails
   ("debt fixed: remove the entry and lower baselineCount").
3. `entries.Count == baselineCount`, and `baselineCount` is set once in S0; a later increase is a review failure.
4. Every `exclusions` path exists and has a non-empty reason.

## 5. Configuration introduced

None beyond the B-171 options validation. No catalog kinds (S2).

## 6. Pipeline stages touched

None of the Drama pipeline. Legacy: the two encounter-detection threshold reads.

## 7. Legacy touch points (RP-engine change gate)

| File | Change | Blast radius |
|---|---|---|
| `DreamGenClone.Infrastructure/Configuration/RolePlayMemoryOptions.cs` | Two properties become `decimal?` without initializers | Compile-time: every reader of the two properties (only `RolePlayEngineService`, two lines) |
| `DreamGenClone.Web/Program.cs` | Options validation on start | Startup fails with a named message if the keys are missing; both appsettings files carry them |
| `DreamGenClone.Web/Application/RolePlay/RolePlayEngineService.cs` | Two threshold reads fail fast instead of `?? 0.70m` | Only sessions with semantic inference reach them; behavior with the configured 0.70 is unchanged |
| 3 test files (O-1) | `Skip = "..."` on 21 methods (28 cases) | Excused tests stop failing; no assertion changed |
| `.gitattributes` (new) + the two vendored prompt files | `helpers/qwen-prompt-enhancer/prompts/*.txt -text`; the two working copies converted to LF (a forward edit that makes them equal to the index) | Bytes match the index on every machine; `git status` stays clean |

## 8. Acceptance (G0, binary)

1. `dotnet test` on the branch: failed 0, skipped exactly the 28 listed cases, each with the O-1 / B-172 reason.
2. `grep "?? 0.70m"` in `RolePlayEngineService.cs` returns nothing; `RolePlayMemoryOptionsValidationTests` proves that
   missing or out-of-range thresholds fail validation and that 0.70 passes.
3. `RolePlayNoFallbackGuardTests` passes.
4. `rp-fallback-debt.json` matches the scan exactly (the guard test's own check) and `FALLBACK-DEBT.md` summarizes it.
5. B-171, B-172, B-176 backlog rows updated; the excused test list recorded in the B-172 row.

## 9. Content and editors

None (S2 onward).

## 10. Test plan

| Test | Kind |
|---|---|
| `RolePlayMemoryOptionsValidationTests` | Unit: options validation table (missing, 0, 1.01, 0.70) |
| `FallbackScannerTests` | Unit, table-driven: each rule F1-F6 with positive and negative snippets (`?? throw` allowed, comments and strings ignored, multi-line catch with and without `throw`) |
| `RolePlayNoFallbackGuardTests` | Architecture: the four behaviors in section 4.2 |
| Full suite | Green with 28 skips |

## 11. Risks and stop conditions

| Risk | Response |
|---|---|
| The scan finds far more legacy hits than the audit's ~47 behavior sites (display null-guards, infrastructure) | Expected; they are categorized `display` / `infrastructure` in the debt list. The list is large but exact and non-growing |
| A Drama-scope rule needs a legitimate exception later (for example `Math.Max(0, index)`) | Not allowed by an inline suppression. Raise a change request to refine the rule; never weaken the scanner silently |
| An excused test starts passing | The skip stays (O-1); it is purged with the image/LoRA cleanup |
| The startup validation fails on a machine whose appsettings lack the keys | Correct behavior (I-01); add the keys to that machine's configuration |
