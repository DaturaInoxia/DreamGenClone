# B-170 Slice S1 - Tasks

Spec: `SLICE-S1.md`. Template: `IMPLEMENTATION-HANDOFF.md` section 7. Tasks T-S1-01..09 run on any machine (offline);
T-S1-10 runs on the operator's main machine only (O-17). Never stop the running web app; never write to
`dreamgenclone.dev.db`; outputs go to `artifacts/tmp/harness/` (git-ignored).

| Task | Title | Depends on | Tier |
|---|---|---|---|
| T-S1-01 | Harness project skeleton and command line | G0 | cheap |
| T-S1-02 | Working database copy | 01 | cheap |
| T-S1-03 | Host factory with suppressed media jobs | 01, 02 | strong |
| T-S1-04 | Call-recording decorators | 03 | cheap |
| T-S1-05 | Legacy runner and the Party recipe | 03, 04 | strong |
| T-S1-06 | Metrics, JSON + Excel report, transcripts | 05 | cheap |
| T-S1-07 | `ChannelParser` (Drama Domain) | G0 | cheap |
| T-S1-08 | V1 fixtures and prompts | 07 | strong |
| T-S1-09 | V1 runner: samples, checks, judge, one repair, report | 04, 06, 07, 08 | strong |
| T-S1-10 | Main-machine runs and G1 evidence | 06, 09 | strong (operator present) |

---

## T-S1-01: Harness project skeleton and command line

- Workstream / backlog: W0 / B-177
- Depends on: G0
- Model tier: cheap
- Read first: `SLICE-S1.md` sections 3.1, 3.2; `DreamGenClone.DbQuery/DreamGenClone.DbQuery.csproj` (project style)
- Create / modify: `DreamGenClone.SessionHarness/DreamGenClone.SessionHarness.csproj`,
  `DreamGenClone.SessionHarness/Program.cs`, `DreamGenClone.SessionHarness/HarnessCommandLine.cs`,
  `DreamGenClone.SessionHarness/HarnessRunPaths.cs`, `DreamGenClone.SessionHarness/README.md`, `DreamGenClone.sln`,
  `DreamGenClone.Web/Program.cs` (append `public partial class Program { }` after `app.Run();`)
- Contract: the command line in `SLICE-S1.md` section 3.2; `HarnessRunPaths { RunId, Root, WorkingDir, LogsDir, MediaDir, TranscriptsDir, ReportJson, ReportXlsx }`
- Behavior: 1. Parse with no defaults for behavior options; a missing option prints usage and exits 1. 2. `drama`,
  `headless`, `convert` exit 2 with "available from S2". 3. The run root is `artifacts/tmp/harness/<yyyyMMdd-HHmmss>-<command>`
  under the repository root (found by walking up to `DreamGenClone.sln`) unless `--out` is given. 4. Package versions
  pinned exactly (check the latest 9.0.x `Microsoft.AspNetCore.Mvc.Testing` and the latest stable `ClosedXML`).
- Tests: `DreamGenClone.Tests/Harness/HarnessCommandLineTests.cs` (add a project reference from the test project to the
  harness): each command's required options; unknown command; stub commands
- Out of scope: running anything
- Done when: `dotnet build` green; tests green; README explains commands and the main-machine rule

## T-S1-02: Working database copy

- Workstream / backlog: W0 / B-177
- Depends on: T-S1-01
- Model tier: cheap
- Read first: `SLICE-S1.md` section 3.4; `DreamGenClone.CorpusRunner/RunnerOptions.cs` (read-only config DB precedent)
- Create / modify: `DreamGenClone.SessionHarness/WorkingDatabase.cs`, `DreamGenClone.Tests/Harness/WorkingDatabaseTests.cs`
- Contract: `static Task<string> CreateAsync(string sourcePath, string targetPath, CancellationToken ct)` returns the
  connection string `Data Source=<targetPath>`; `static string HashFile(string path)` (SHA-256)
- Behavior: 1. Source must exist, else `FileNotFoundException` naming it. 2. Target must not exist, else
  `InvalidOperationException`. 3. Open the source `Mode=ReadOnly`; `BackupDatabase` into the target. 4. Never open the
  source for writing.
- Tests: copy a temp DB with a table and rows; target equals source content; source hash unchanged; existing target
  refused
- Out of scope: choosing the source path (the operator passes it)
- Done when: tests green

## T-S1-03: Host factory with suppressed media jobs

- Workstream / backlog: W0 / B-177
- Depends on: T-S1-01, T-S1-02
- Model tier: strong
- Read first: `DreamGenClone.Web/Program.cs` (lines 1-120, 270-370, 540-560, 700-924),
  `DreamGenClone.Infrastructure/Logging/LoggingSetup.cs`, `DreamGenClone.Web/Application/BackgroundJobs/BackgroundJobTypes.cs`
- Create / modify: `DreamGenClone.SessionHarness/HarnessHostFactory.cs`,
  `DreamGenClone.SessionHarness/HarnessSuppressedJobHandler.cs`, `DreamGenClone.Tests/Harness/HarnessHostSmokeTests.cs`
- Contract: `SLICE-S1.md` section 3.3
- Behavior: 1. Environment `Development`; content root `<repo>/DreamGenClone.Web`. 2. Override
   `Persistence:ConnectionString`, `Persistence:SceneImageRoot`, `Persistence:SceneVideoRoot`, and the Serilog file
   path (find the keys in `LoggingSetup`; if the log path is not configurable, stop and report). 3. Remove the
   `SceneAssetPendingJobRecovery` hosted service. 4. Replace the handlers for these job types with
   `HarnessSuppressedJobHandler` (records `{jobType, payload size}` and completes): scene-image-beat-generation,
   scene-image-prompt-generation, scene-image-rendering, scene-image-editing, scene-image-edit-prompt-compilation,
   scene-image-edit-description, scene-asset-image-edit-prompt-compilation, scene-asset-image-edit-description,
   scene-asset-image-editing, media-edit-prompt-compilation, media-edit-description, media-edit-image-editing,
   scene-asset-generation, scene-video-rendering, wardrobe-item-prompt-generation, produced-image-generation,
   scene-asset-editing, scene-asset-profile-pack-generation, location-image-analysis. Keep
   semantic-interaction-analysis, encounter-summary-enhancement, location-detection, steer-generation. If durable
   (lane-based) media workers exist, list them and stop for a decision. 5. After start, read
   `IOptions<PersistenceOptions>` and fail unless the connection string is the working copy.
- Tests: `HarnessHostSmokeTests` (default suite): fresh temp DB (no source copy) -> host starts -> resolves
  `IRolePlayEngineService` and `IRolePlayAutoCompleteService` -> media handlers are the suppressed type -> connection
  string is the temp DB; dispose cleans up. No LLM calls.
- Out of scope: recording, running sessions
- Done when: smoke test green; full suite green

## T-S1-04: Call-recording decorators

- Workstream / backlog: W0 / B-177
- Depends on: T-S1-03
- Model tier: cheap
- Read first: `DreamGenClone.Application/Abstractions/ICompletionClient.cs`,
  `DreamGenClone.Application/ModelManager/IModelResolutionService.cs`, `DreamGenClone.Domain/ModelManager/ResolvedModel.cs`
- Create / modify: `DreamGenClone.SessionHarness/Recording/RecordingCompletionClient.cs`,
  `DreamGenClone.SessionHarness/Recording/RecordingModelResolutionService.cs`,
  `DreamGenClone.SessionHarness/Recording/CallLog.cs`, `DreamGenClone.Tests/Harness/RecordingDecoratorTests.cs`;
  register both in `HarnessHostFactory`
- Contract: `SLICE-S1.md` section 3.5; `CallLog` is thread-safe and exposes `IReadOnlyList<RecordedCall> Snapshot()`
- Behavior: 1. `ResolveAsync(function, ...)` tags the returned instance with `function.ToString()`. 2. Every
  completion method records one call (stopwatch, prompt chars = system + user, response chars, streamed flag); an
  exception is recorded with its message and rethrown unchanged. 3. Health-check methods pass through unrecorded.
  4. An untagged instance is recorded with role `Unattributed`.
- Tests: fakes for both interfaces; tagged vs `with`-copied instance; error path; streaming path
- Out of scope: token usage
- Done when: tests green

## T-S1-05: Legacy runner and the Party recipe

- Workstream / backlog: W0 / B-177
- Depends on: T-S1-03, T-S1-04
- Model tier: strong
- Read first: `DreamGenClone.Web/Components/Pages/RolePlayCreate.razor` (`CreateSessionAsync`, ~line 1732),
  `DreamGenClone.Web/Application/RolePlay/CreateRolePlaySessionRequest.cs`,
  `DreamGenClone.Web/Application/RolePlay/IRolePlayAutoCompleteService.cs`, `IRolePlayDebugEventSink` readers
- Create / modify: `DreamGenClone.SessionHarness/Legacy/LegacyRecipe.cs`, `DreamGenClone.SessionHarness/Legacy/LegacyRunner.cs`,
  `tools/drama-harness/README.md`, `tools/drama-harness/recipes/the-party-legacy.json`,
  `DreamGenClone.Tests/Harness/LegacyRecipeTests.cs`
- Contract: `LegacyRecipe` mirrors every `CreateRolePlaySessionRequest` field the page sets, plus `scenarioName`;
  `LegacyRunner.RunAsync(HarnessHostFactory, LegacyRecipe, int runs, int maxSteps, CancellationToken)` returns
  `LegacyRunResult { runIndex, sessionId, stopReason, steps, interactions, debugEventCounts, phaseSequence, calls, durationMs }[]`
- Behavior: 1. Per run: new working DB copy, new host, create the session exactly as the page does (same request
   fields), `RunAsync(sessionId, new AutoCompleteOptions { MaxTurns = maxSteps })`. 2. Collect the session, its debug
   events (counts by kind; `PromptBuilt` ids), the phase-transition rows, and the call log. 3. The recipe holds the
   values the page would send for "The Party" derived from the scenario's own data (its default RP theme profile and
   assignments, its persona character, its character profiles); if a value cannot be derived from data, stop and ask
   the operator. 4. Recipe loading fails on any missing field (no defaults).
- Tests: recipe parsing (complete, missing field); runner logic with a fake engine and fake auto-complete service
- Out of scope: metrics (T-S1-06)
- Done when: tests green; the recipe file reviewed by the operator before T-S1-10

## T-S1-06: Metrics, JSON + Excel report, transcripts

- Workstream / backlog: W0 / B-177
- Depends on: T-S1-05
- Model tier: cheap
- Read first: `SLICE-S1.md` section 7; `.github/instructions/model-evaluation.instructions.md` (refusal markers, prices);
  `specs/model-evaluation/scripts/analyze.py` (marker list)
- Create / modify: `DreamGenClone.SessionHarness/Reporting/MetricsCalculator.cs`,
  `DreamGenClone.SessionHarness/Reporting/ReportWriter.cs`, `DreamGenClone.SessionHarness/Reporting/TranscriptWriter.cs`,
  `tools/drama-harness/lexicons/refusal-markers.json`, `tools/drama-harness/pricing.json` (dated, with its source),
  `DreamGenClone.Tests/Harness/MetricsCalculatorTests.cs`
- Contract: `report.json` = `{ runId, command, machine, startedUtc, inputs, runs[], aggregates }`; `report.xlsx` sheets
  `Summary`, `Runs`, `Calls`, `Latency`, `Phases` (legacy) or `Cases`, `Samples` (V1); transcripts as Markdown per run
- Behavior: 1. p50 / p95 by nearest-rank. 2. Tokens = characters / 4, labelled "estimated". 3. Cost = estimated tokens
   x the dated price per model; a model missing from the price table is reported as "no price" (never a guessed
   price). 4. Diversity = number of distinct phase sequences / runs.
- Tests: table-driven percentiles, diversity, refusal-marker hits, missing-price reporting; Excel file opens with the
  expected sheet names (ClosedXML read-back)
- Out of scope: V1 metrics (T-S1-09)
- Done when: tests green

## T-S1-07: `ChannelParser` (Drama Domain)

- Workstream / backlog: W15 / B-183 (used by B-178)
- Depends on: G0
- Model tier: cheap
- Read first: `SLICE-S1.md` section 3.8; `ARCHITECTURE-V2.md` section 12.3; `.github/instructions/drama-engine.instructions.md`
- Create / modify: `DreamGenClone.Domain/RolePlay/Drama/Rendering/ChannelParser.cs`,
  `DreamGenClone.Tests/RolePlay/Drama/Rendering/ChannelParserTests.cs`
- Contract: `SLICE-S1.md` section 3.8 (`Result` is a small discriminated record: `Ok(ParsedChannels)` or `Fail(IReadOnlyList<ChannelParseError>)`)
- Behavior: 1. Tags come from `ChannelFormat` (e.g. `public` -> `<public>...</public>`; covert carries `id="..."`).
   2. Exactly one public segment required (CH-001). 3. Private optional; at most one. 4. Any other tag CH-002;
   unclosed CH-003; non-whitespace text outside tags CH-004; covert without id CH-005. 5. Trims each segment. 6. Pure;
   no regex backtracking hazards (linear scan).
- Tests: table-driven: valid minimal, valid full, each error code, nested tags rejected, CRLF input, attributes in any
  quote style the format allows
- Out of scope: repair prompts
- Done when: tests green; the guard test's Drama scope covers the file and passes

## T-S1-08: V1 fixtures and prompts

- Workstream / backlog: V1 / B-178
- Depends on: T-S1-07
- Model tier: strong
- Read first: `SLICE-S1.md` section 3.7; `ARCHITECTURE-V2.md` sections 12-13; the Party scenario and character data
  (DbQuery against the scratch copy: `DreamGenClone.DbQuery/queries/b170-s2-party-*.sql`); `CONTENT-S2.md` sections 1-2
- Create / modify: `tools/drama-v1/README.md`, `tools/drama-v1/fixtures/*.json` (6 cases),
  `tools/drama-v1/prompts/repair.md`, `tools/drama-v1/prompts/judge.md`, `tools/README.md` (registry row)
- Contract: `V1Case` (`SLICE-S1.md` section 3.7); prompts in the ARCHITECTURE-V2 section 12.3 order with the channel
  format `<public>`, `<covert id>`, `<private>`
- Behavior: 1. Each case names its decided outcome in the contract as something that happens now (not "build
   toward"); the stop condition is concrete. 2. View-scoped history: an agent's prompt contains only what that agent
   perceived (the husband's prompt never contains the covert touch unless the case decides he noticed it). 3. Leak
   terms per position list the facts that agent must not know. 4. The judge prompt returns JSON
   `{rubricId: "yes" | "no", evidence}` per rubric item. 5. The repair prompt quotes the violations and asks for the
   same output format. 6. No arc-direction language (A-43).
- Tests: `DreamGenClone.Tests/Harness/V1FixtureTests.cs` loads every fixture, validates the schema, and checks that no
  leak term appears in that position's own prompt
- Out of scope: running
- Done when: fixtures validate; an architect-level review of the six prompts is recorded in the README

## T-S1-09: V1 runner - samples, checks, judge, one repair, report

- Workstream / backlog: V1 / B-178
- Depends on: T-S1-04, T-S1-06, T-S1-07, T-S1-08
- Model tier: strong
- Read first: `SLICE-S1.md` sections 7-8; `.github/instructions/model-evaluation.instructions.md` (DeepSeek thinking
  control and output ceiling)
- Create / modify: `DreamGenClone.SessionHarness/V1/V1Runner.cs`, `DreamGenClone.SessionHarness/V1/V1Checks.cs`,
  `DreamGenClone.Tests/Harness/V1CheckTests.cs`
- Contract: `V1Runner.RunAsync(fixturesDir, samples, judgeTemperature, ct)` -> `V1Result { cases[]: { caseId, positions[]: { samples[]: { raw, parsed?, deterministic, judge, repaired?, final } } }, aggregates }`
- Behavior: 1. Resolve `AppFunction.RolePlayGeneration` (production settings) for renders; the judge uses the same
   function with the temperature override. 2. Per sample: render -> `ChannelParser` -> deterministic checks (leak terms
   case-insensitive in any channel, covert text in public, word band) -> judge -> if any failure, one repair render ->
   re-check -> final verdict. 3. Aggregates per case: honored after <= 1 repair (x/10), parse success (x/10), leaks
   (count), recovery rate, refusal markers. 4. G1 verdict computed exactly as `SLICE-S1.md` section 8 item 2.
   5. Report through `ReportWriter` (V1 sheets). 6. Save every raw output for the recorded fixtures.
- Tests: `V1CheckTests` over canned outputs (leak, covert-in-public, word band, verdict arithmetic)
- Out of scope: changing fixtures to make results pass
- Done when: tests green; a dry run with a fake completion client produces a report

## T-S1-10: Main-machine runs and G1 evidence

- Workstream / backlog: W0, V1 / B-177, B-178
- Depends on: T-S1-06, T-S1-09; the operator's approval of the recipe
- Model tier: strong (operator present)
- Read first: `SLICE-S1.md` section 8; `EXECUTION-PLAN.md` section 3 (G1)
- Create / modify: `specs/Planning/B-170-rp-engine-holistic-analysis/V1-RESULTS.md`; `EXECUTION-PLAN.md` (G1 evidence);
  backlog rows B-177, B-178
- Behavior: 1. On the main machine: `legacy --source-db DreamGenClone.Web/data/dreamgenclone.dev.db --recipe tools/drama-harness/recipes/the-party-legacy.json --runs 3 --max-steps 30`;
   confirm the source hash is unchanged. 2. `v1 --source-db ... --fixtures tools/drama-v1/fixtures --samples 10 --judge-temperature 0`.
   3. Write `V1-RESULTS.md`: numbers per case, the G1 outcome (a)-(d) with reasoning, links to the run folders, and
   any change request. 4. Copy the V1 raw outputs to `DreamGenClone.Tests/Fixtures/Drama/V1/` (operator decides on
   committing). 5. Update the backlog rows (`implemented` for B-177's S1 scope, B-178 with the verdict).
- Tests: none new
- Out of scope: S2 work before the operator signs G1
- Done when: G1 items 1, 2, 3 of `SLICE-S1.md` section 8 are true or a change request is raised
