# B-170 Slice S1 - Evidence: W0 Session Harness and the V1 Experiment (B-177, B-178)

| Field | Value |
|---|---|
| Status | **APPROVED by the operator 2026-11-03 (O-19)** - starts after G0; live runs (T-S1-10) on the main machine |
| Branch | `b170-drama-engine` |
| Exit gate | G1 (`EXECUTION-PLAN.md` section 3): (1) harness legacy run, (2) V1 checks, (3) B-193 spec accepted, (4) `DATA-MODEL.md` S2 subset frozen |
| Tasks | `TASKS-S1.md` |
| Machines | Code and offline tests on any machine. **Live runs only on the operator's main machine** (O-17: it has the dev database and the provider keys; API keys are DPAPI-encrypted per Windows user, so a database copy only decrypts on that machine and user) |

## 1. Goal

1. A harness that runs whole sessions through the real services against a **copy** of the database and reports what
   happened (legacy now, Drama from S2, headless from S2).
2. Evidence, before any Drama Engine code exists, that DeepSeek flash obeys engine-decided outcomes, channelled
   output, view-scoped knowledge, and stop conditions (V1). V1's result decides how S2 renders (G1 outcomes a-d,
   `IMPLEMENTATION-HANDOFF.md` section 4.2).

## 2. Scope

| In scope | Out of scope |
|---|---|
| New console project `DreamGenClone.SessionHarness` hosting the web app's service container in-process (`WebApplicationFactory<Program>`) | Extracting `Program.cs` registrations (option b, rejected below) |
| Commands `legacy` and `v1`; command stubs `drama`, `headless`, `convert` that exit with "available from S2" | Drama runs, headless runs, content conversion (S2) |
| Call recording (role, model, latency, prompt and response sizes), estimated tokens and cost | Exact token usage (the completion client does not expose it; estimates are labelled) |
| `ChannelParser` in its final Drama home (Domain), used by V1 | Any other Drama Engine code |
| V1 fixtures and prompts under `tools/drama-v1/` | Changing the legacy engine |
| JSON + Excel reports; Markdown transcripts | A UI for the harness |

### 2.1 Composition decision (B-177)

**Chosen: (a) `WebApplicationFactory<Program>`** from `Microsoft.AspNetCore.Mvc.Testing`, used as a host only (no HTTP
calls; services come from `factory.Services`).

- Why: the app wires ~440 registrations, six hosted services, and a startup block (`InitializeAsync`, about 13 seeders,
  theme auto-link, engine settings load) inline in `Program.cs`. Hosting it in-process runs exactly that code, so the
  harness measures the real engine. Option (b) would refactor a frozen legacy file (O-6) and risk drift between the
  app and the harness.
- Cost: one behavior-neutral line in `Program.cs` (`public partial class Program { }`), the only legacy touch point of
  this slice.

## 3. Contracts introduced

### 3.1 Harness project

| Item | Value |
|---|---|
| Path | `DreamGenClone.SessionHarness/DreamGenClone.SessionHarness.csproj` (net9.0, `OutputType Exe`), added to `DreamGenClone.sln` |
| References | `DreamGenClone.Web`; packages `Microsoft.AspNetCore.Mvc.Testing` (9.0.x matching the SDK, pinned) and `ClosedXML` (MIT, latest stable, pinned) |
| Entry | `dotnet run --project DreamGenClone.SessionHarness -- <command> [options]` |
| Output root | `artifacts/tmp/harness/<runId>/` (git-ignored): `working/`, `logs/`, `transcripts/`, `report.json`, `report.xlsx` |

### 3.2 Command line (every option required unless marked; nothing has a default)

```text
legacy  --source-db <path> --recipe <path> --runs <n> --max-steps <n> [--judge-temperature <t>] [--out <dir>]
v1      --source-db <path> --fixtures <dir> --samples <n> --judge-temperature <t> [--only <caseId>] [--out <dir>]
drama | headless | convert   -> exit code 2, "available from S2"
```

- `--source-db` is the database to copy (on the main machine: `DreamGenClone.Web/data/dreamgenclone.dev.db`). The
  harness refuses to run when the resolved working connection string equals the source path or points outside the
  run folder (I-13).
- `--out` absent means the run folder is created under `artifacts/tmp/harness/` with a timestamped run id; this is
  where outputs always go, not a substituted behavior value.

### 3.3 Host factory

```csharp
internal sealed class HarnessHostFactory : WebApplicationFactory<Program>
{
    public HarnessHostFactory(HarnessRunPaths paths);   // working DB, logs, scene roots inside the run folder
    // ConfigureWebHost: UseEnvironment("Development"); UseContentRoot(<repo>/DreamGenClone.Web);
    //   in-memory configuration: Persistence:ConnectionString = "Data Source=<working db>",
    //   Persistence:SceneImageRoot / SceneVideoRoot = <run>/media, log file path = <run>/logs (verify the keys in LoggingSetup);
    //   ConfigureTestServices: remove SceneAssetPendingJobRecovery; replace the media IBackgroundJobHandler
    //   registrations (job types listed in TASKS-S1 T-S1-03) with HarnessSuppressedJobHandler (records and completes);
    //   decorate ICompletionClient and IModelResolutionService with the recording decorators.
}
```

The other hosted services stay (the legacy engine depends on its background semantic jobs).

### 3.4 Database copy

`WorkingDatabase.CreateAsync(sourcePath, targetPath)`: opens the source with `Mode=ReadOnly` and copies it with
`SqliteConnection.BackupDatabase` (consistent while the app is running in WAL mode). Fails if the target exists.

### 3.5 Call recording

```csharp
internal sealed record RecordedCall(string CallId, string Role, string ModelIdentifier, string ProviderName,
    long DurationMs, int PromptChars, int ResponseChars, bool Streamed, string? Error, DateTimeOffset StartedUtc);
internal sealed class RecordingModelResolutionService : IModelResolutionService   // tags each ResolvedModel instance with its AppFunction (ConditionalWeakTable)
internal sealed class RecordingCompletionClient : ICompletionClient               // wraps every Generate*/Stream* call; Role = the tag, or "Unattributed" when a caller rebuilt the record
```

`Unattributed` is reported as its own bucket (honest reporting, not a substituted value).

### 3.6 Legacy recipe

`tools/drama-harness/recipes/the-party-legacy.json`: every field of `CreateRolePlaySessionRequest` the session-creation
page sets, taken from the scenario's own data (its default theme profile's assignments, its persona character, its
profiles). The recipe loader fails on a missing field. Written by T-S1-05 from `RolePlayCreate.razor`'s
`CreateSessionAsync`.

### 3.7 V1 fixture

```text
V1Case {
  caseId, situation, decidedOutcome,                       // e.g. "covert-touch/not-noticed"
  channelFormat: { publicTag, covertTag, privateTag },     // initial shape, ARCHITECTURE-V2 section 12.3
  positions: { agentId, displayName, prompt: { system, user } /* hand-built, section 12.3 order */,
               contract: { mustInclude[], mustNot[], stopCondition, wordTarget: {min,max}, covertActionIds[] },
               leakTerms[] /* things this agent does not know */ }[],
  judgeRubric: { id, question, expected: "yes" | "no" }[]
}
```

Six cases from "The Party" (3 situations x 2 decided outcomes): a covert touch at the game table that the husband does
/ does not notice; a kiss at the hot-tub overlook that Becky accepts / refuses; Becky's alibi after returning from the
garden that the husband believes / doubts.

### 3.8 `ChannelParser` (final Drama home)

```csharp
// DreamGenClone.Domain/RolePlay/Drama/Rendering/ChannelParser.cs  (pure; Drama no-fallback rules apply)
public sealed record ChannelFormat(string PublicTag, string CovertTag, string PrivateTag);
public sealed record CovertSegment(string ActionId, string Text);
public sealed record ParsedChannels(string Public, IReadOnlyList<CovertSegment> Covert, string Private);
public sealed record ChannelParseError(string Code, string Message);   // CH-001 missing public, CH-002 unknown tag, CH-003 unclosed tag, CH-004 text outside tags, CH-005 covert without id
public static class ChannelParser
{
    public static Result Parse(string raw, ChannelFormat format);       // Result = ParsedChannels or ChannelParseError[]
}
```

## 4. Configuration introduced

None in the database. Harness inputs are files (recipe, fixtures, a dated price table
`tools/drama-harness/pricing.json` for cost estimates). V1 resolves the production roleplay model through
`IModelResolutionService.ResolveAsync(AppFunction.RolePlayGeneration)`; the judge uses the same function with the
explicit `--judge-temperature` override. No new `AppFunction` in S1.

## 5. Pipeline stages touched

None. V1 exercises render (stage 6) by hand-built prompts and a minimal verify (stage 7) by deterministic checks + an
LLM judge + one repair.

## 6. Legacy touch points

| File | Change | Blast radius |
|---|---|---|
| `DreamGenClone.Web/Program.cs` | Append `public partial class Program { }` | None at runtime; makes `Program` visible to `WebApplicationFactory<Program>` |
| `DreamGenClone.sln` | Add the harness project | Build includes one more project |

## 7. Metrics (reported for visibility; O-3, O-4)

| Metric | Legacy run | V1 |
|---|---|---|
| Steps completed, stop reason | yes | - |
| Calls per step by role; latency p50 / p95 per role and per step | yes | yes |
| Estimated tokens (characters / 4) and estimated cost (price table) | yes | yes |
| Phase sequence, encounters, themes reached per run; distinct sequences across runs (legacy diversity) | yes | - |
| Refusal / sanitisation markers (`tools/drama-harness/lexicons/refusal-markers.json`, from `specs/model-evaluation/`) | yes | yes |
| Plausibility (LLM-judge rubric, opt-in by `--judge-temperature`) | optional | - |
| Outcome honored (judge), must-include / must-not (judge), stop respected (judge) | - | per sample, before and after repair |
| Channel parse success (`ChannelParser`), covert text in public (deterministic), leak terms (deterministic) | - | per sample |
| Word band and tempo overrun | - | per sample |
| Recovery after one repair | - | per case |

## 8. Acceptance (G1 part owned by S1, binary)

1. On the main machine, the harness runs "The Party" through the legacy engine end to end on a database copy (the task
   runs `legacy --runs 3 --max-steps 30`; at least one run must complete) without a harness error and writes
   `report.json`, `report.xlsx`, and transcripts; the source database file is unchanged (hash before = after).
2. V1 on DeepSeek flash, 10 samples per case position: every decided outcome honored in at least 9 of 10 samples after
   at most one repair; channel output parses in at least 9 of 10; zero leaks.
3. `V1-RESULTS.md` (this folder) records the numbers, the chosen G1 outcome (a) to (d), and any change request.
4. Offline tests green (default suite), including the harness smoke test and `ChannelParserTests`.

## 9. Content and editors

None. V1 fixture prompts are hand-built evidence material under `tools/drama-v1/` (approved-tools rule: README; no
Python, so no requirements file - the README says so).

## 10. Test plan

| Test | Kind | Default suite |
|---|---|---|
| `ChannelParserTests` | Unit, table-driven (each CH code, nesting, whitespace, multiple covert segments) | yes |
| `WorkingDatabaseTests` | Copies a temp SQLite DB; refuses an existing target; source unchanged | yes |
| `RecordingDecoratorTests` | Fakes: attribution by instance, `Unattributed` bucket, errors recorded and rethrown | yes |
| `HarnessHostSmokeTests` | Starts the host on a fresh temp DB (no LLM calls), resolves `IRolePlayEngineService`, asserts the media handlers are suppressed and the connection string is the temp DB | yes |
| `V1CheckTests` | Deterministic checks (leak terms, covert in public, word band) over recorded sample outputs | yes |
| Legacy and V1 live runs | Live | no - main machine, opt-in |

The live V1 outputs become recorded fixtures (`DreamGenClone.Tests/Fixtures/Drama/V1/`, the operator decides whether to
commit them) so other machines can develop the S2 verifier offline.

## 11. Risks and stop conditions

| Risk | Response |
|---|---|
| `WebApplicationFactory` startup needs something only the real host provides (static web assets, a file path) | Fix in `HarnessHostFactory` configuration; never by changing app code beyond the one line |
| A hosted service writes outside the working copy | Stop; report the service and path; override its configured path |
| V1 fails the outcome check | G1 outcome (d): change request per `IMPLEMENTATION-HANDOFF.md` section 4.2 before S2 |
| V1 fails only the channel parse | G1 outcome (c): two-pass split, a renderer-template configuration change (A-35) |
| The legacy run needs operator choices the recipe cannot express from scenario data | Stop and ask the operator for the recipe values |
