using System.Text;
using System.Text.RegularExpressions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-142 §13 step 1 (spec v2 §4): THE BRIEF-PATH ELIGIBILITY AUDIT, as an executable record.
/// <para>
/// <b>The question.</b> Before the act budget can promote a finish, can each of the pack's twelve finishes actually become
/// ELIGIBLE in a brief path — the pair slipped away, one or two acts landed? The budget cannot make an ineligible finish
/// eligible (spec §4, finding 2), so every row that says NO here is a row where the brief must close with the return
/// instead of a finish, and the record says so rather than leaving it to memory.
/// </para>
/// <para>
/// <b>The method, and why it is a real measurement.</b> The cast is a REAL seeded genesis: the pack is seeded into a temp
/// database and a Party session is created with the given seed, then the wife's two presets are pinned the way the
/// review screen pins them (the same edit <c>ProfileDrivenDivergenceTests</c> makes) and the draft is accepted. The
/// wife's arousal, thrill, boundary firmness and conscience, and the other man's arousal, stamina and recovery are read
/// from that accepted state. The acts' own declarations then supply the deltas: the feeding act's effect list is executed
/// through the production <see cref="CelEffects"/> with the production dimension specs, the way the committer runs it.
/// The finish's OWN precondition string is then evaluated by the production <see cref="CelEvaluator"/>. Nothing here
/// restates a gate: the numbers in the table are the pack's and the evaluator's.
/// </para>
/// <para>
/// <b>The arrangement.</b> The brief state is the pair alone in a private place (both present at <c>den</c>, privacy 90,
/// no third party), with <c>scene.number</c> 1 — which is what a slip-away produces. A public arrangement would fail
/// <c>unobservable(wife, other)</c> and every row would say NO for a reason that has nothing to do with the gates the
/// audit is about; the refusal guards (<c>boundary-asserted</c>, <c>advance-refused</c>) are absent, which is the brief's
/// own premise.
/// </para>
/// <para>
/// <b>What is deliberately NOT measured.</b> Whether the ARRIVAL at that private place happens inside one or two beats
/// (a movement/situation beat's problem, not a finish gate's), and the draws that decide WHICH act opens the scene.
/// The rows record the code the feeding act writes.
/// </para>
/// </summary>
public sealed class D142EligibilityAuditTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const string PrivacyPlace = "den";
    private const decimal PrivacyPlaceValue = 90m;

    /// <summary>The acceptance profile every measured night uses: uninhibited + exhibitionist.</summary>
    private const string UninhibitedPersonality = "wife.uninhibited";
    private const string UninhibitedSexualSelf = "sexself.exhibitionist";

    /// <summary>The control profile: the wife the finish gate's willingness clamp is supposed to hold back.</summary>
    private const string ReservedPersonality = "wife.reserved";
    private const string ReservedSexualSelf = "sexself.low-libido";

    private readonly ITestOutputHelper _output;

    public D142EligibilityAuditTests(ITestOutputHelper output) => _output = output;

    public static TheoryData<long> AuditSeeds => new() { 11L, 51L };

    /// <summary>
    /// One row per finish × seed for the acceptance profile. It asserts the record is COMPLETE (all twelve finishes, each
    /// with the codes its own precondition names) and writes it to <c>artifacts/analysis/d142-eligibility-audit/</c>; the
    /// verdicts themselves are the measurement and are transcribed into <c>D142-ELIGIBILITY-AUDIT.md</c>.
    /// </summary>
    // D-146 (2026-11-30, quarantined 2026-12-01): the per-code finish audit was superseded. The two renderers
    // (finish.him / finish.her) carry no per-act codes - the ENGINE selects the move (FinishMoveSelector) and the
    // renderer stages it - so "measure each finish code on a brief path" no longer has a subject. The current
    // model is covered by the finish/move tests, the finish renderers and the D-136a readiness gates.
    [Theory(Skip = "D-146: the per-code finish audit was superseded by the two renderers + FinishMoveSelector")]
    [MemberData(nameof(AuditSeeds))]
    public async Task EachFinish_IsMeasuredOnABriefPath(long seed)
    {
        var rows = await MeasureAsync(seed, UninhibitedPersonality, UninhibitedSexualSelf);
        // D-146 (2026-11-30): the finishes are the TWO renderers now (finish.him / finish.her), not twelve per-act
        // storylets; the audit measures the finishes the pack actually has.
        Assert.Equal(2, rows.Count);

        var report = Render(seed, UninhibitedPersonality, UninhibitedSexualSelf, rows);
        WriteReport($"seed-{seed}-uninhibited.md", report);
        _output.WriteLine(report);

        // The record must name the codes each finish's own precondition requires; an empty list means the audit did not
        // read the pack and the row would be a guess.
        foreach (var row in rows)
        {
            Assert.NotEmpty(row.RequiredCodes);
            Assert.False(string.IsNullOrWhiteSpace(row.FeedingActId), $"{row.FinishId} has no feeding act in the pack.");
            Assert.False(string.IsNullOrWhiteSpace(row.FeedingCode), $"{row.FinishId} feeds from no implemented code.");
        }
    }

    /// <summary>
    /// The control: a reserved, low-libido wife. The audit's second question is whether the gates can be met at all, and
    /// the willingness clamp inside the finish precondition is the one gate arousal cannot answer, so it is measured
    /// separately instead of being averaged into the acceptance rows.
    /// </summary>
    // D-146 (2026-11-30, quarantined 2026-12-01): the per-code finish audit was superseded. The two renderers
    // (finish.him / finish.her) carry no per-act codes - the ENGINE selects the move (FinishMoveSelector) and the
    // renderer stages it - so "measure each finish code on a brief path" no longer has a subject. The current
    // model is covered by the finish/move tests, the finish renderers and the D-136a readiness gates.
    [Fact(Skip = "D-146: the per-code finish audit was superseded by the two renderers + FinishMoveSelector")]
    public async Task AReservedWife_CannotReachAnyFinish_OnABriefPath()
    {
        var rows = await MeasureAsync(11L, ReservedPersonality, ReservedSexualSelf);
        // D-146 (2026-11-30): the finishes are the TWO renderers now (finish.him / finish.her), not twelve per-act
        // storylets; the audit measures the finishes the pack actually has.
        Assert.Equal(2, rows.Count);

        var report = Render(11L, ReservedPersonality, ReservedSexualSelf, rows);
        WriteReport("seed-11-reserved.md", report);
        _output.WriteLine(report);

        // Every finish's own precondition carries the willingness clamp; whatever the arousal, the clamp is the answer
        // for this cast and the brief must close with the return rather than a finish (spec §4).
        Assert.All(rows, row => Assert.False(row.EligibleAfterOneAct || row.EligibleAfterTwoActs));
    }

    // ── the measurement ──────────────────────────────────────────────────────────────────────────────────────────────

    private async Task<IReadOnlyList<Row>> MeasureAsync(long seed, string personality, string sexualSelf)
    {
        await using var db = await SeedRealPackAsync();
        var state = await CreateAcceptedStateAsync(db, seed, personality, sexualSelf);
        var storylets = LoadStorylets();

        var finishes = storylets.Values
            .Where(storylet => storylet.Payload.Tags.Contains("finish", StringComparer.Ordinal))
            .OrderBy(storylet => storylet.Id, StringComparer.Ordinal)
            .ToList();
        // D-146: the pack has the two finish renderers, not twelve per-act finishes.
        Assert.Equal(2, finishes.Count);

        var wife = state.Agents[BeckyAgent];
        var other = state.Agents[DeanAgent];

        var rows = new List<Row>(finishes.Count);
        foreach (var finish in finishes)
        {
            // THE GENERIC FINISH (2026-11-29) names no code on purpose: it ends any act in progress, and its place is
            // derived from the act family. It is measured by its own test, not by the per-code audit.
            if (finish.Payload.Tags.Contains("finish-generic", StringComparer.Ordinal))
            {
                continue;
            }

            var required = RequiredCodes(finish.Payload.Preconditions);
            Assert.NotEmpty(required);

            var (feedingAct, feedingCode) = FeedingAct(storylets, required);
            var brief = BriefState(wife, other, feedingAct, feedingCode, stepIndex: 3);

            var afterOne = ApplyAct(brief, feedingAct, stepIndex: 3);
            var eligibleOne = Evaluate(finish.Payload.Preconditions, afterOne);

            // The second act is the next IMPLEMENTED code after the feeding code (the monotonic rule's next rung), so
            // "two acts" is a legal pair inside the brief rather than a repeat.
            var second = NextAct(storylets, feedingCode, out var secondCode);
            var afterTwo = second is null ? afterOne : ApplyAct(afterOne, second, stepIndex: 4);
            var eligibleTwo = Evaluate(finish.Payload.Preconditions, afterTwo);

            var reading = afterOne;
            rows.Add(new Row(
                finish.Id,
                required,
                feedingAct.Id,
                feedingCode,
                second?.Id,
                secondCode,
                Round(reading.AgentDimension(BeckyAgent, "affect.arousal")),
                Round(reading.AgentDimension(BeckyAgent, "affect.thrill")),
                Round(reading.AgentDimension(DeanAgent, "affect.arousal")),
                Round(HisArousalGate(other)),
                WantsWillingness(reading),
                Evaluate(UnobservableGate, reading),
                eligibleOne,
                eligibleTwo));
        }

        return rows;
    }

    /// <summary>The brief: the pair alone in a private place, one act landed, no refusal in the scene.</summary>
    private static FakeCelState BriefState(
        AgentRuntime wife,
        AgentRuntime other,
        StoryletEntry feedingAct,
        string feedingCode,
        int stepIndex)
    {
        var state = new FakeCelState { StepIndex = stepIndex, ClockMinute = 90 };
        state.SetPresence(BeckyAgent, PrivacyPlace);
        state.SetPresence(DeanAgent, PrivacyPlace);
        state.SetLocationPrivacy(BeckyAgent, PrivacyPlaceValue);
        state.SetLocationPrivacy(DeanAgent, PrivacyPlaceValue);
        state.SetSession("scene.number", 1m);
        state.SetSpouse(BeckyAgent, KenAgent);
        state.SetSpouse(KenAgent, BeckyAgent);

        // The seeded cast's own numbers: the whole point of the audit is that the gates are read from a real genesis.
        foreach (var (path, value) in wife.Dims)
        {
            state.SetAgentDimension(BeckyAgent, path, value);
        }

        foreach (var (path, value) in other.Dims)
        {
            state.SetAgentDimension(DeanAgent, path, value);
        }

        // The scene is open (a slip-away opens it), and the act that got them here has landed.
        state.AddFactAtStep("scene-open", FactArgs(("a", BeckyAgent), ("b", DeanAgent)), clockMinute: 80, stepIndex: 2);
        state.AddFactAtStep(
            "intimacy-step",
            FactArgs(("a", BeckyAgent), ("b", DeanAgent), ("code", feedingCode), ("scene", 1m)),
            clockMinute: 85,
            stepIndex: stepIndex - 1);

        return state;
    }

    /// <summary>Executes one act's own effect list through the production effect engine and folds it into the state.</summary>
    private static FakeCelState ApplyAct(FakeCelState state, StoryletEntry act, int stepIndex)
    {
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = BeckyAgent,
            ["other"] = DeanAgent,
            ["husband"] = KenAgent,
        };

        var effects = act.Payload.Effects.Select(CelParser.Parse).ToList();
        var nextFact = 0;
        var delta = CelEffects.Apply(
            effects,
            state,
            bindings,
            new EffectContext(stepIndex, 90, "Engine", () => $"audit-{stepIndex}-{nextFact++}"),
            DimensionRegistry.ResolveNumericSpec);

        foreach (var update in DeltaPaths.Merge(delta.DimensionUpdates))
        {
            var path = DeltaPaths.Parse(update.Path);
            if (string.Equals(path.Root, "agent", StringComparison.Ordinal))
            {
                state.SetAgentDimension(path.Owner, path.Member, update.After);
            }
        }

        foreach (var fact in delta.NewFacts)
        {
            state.AddFactAtStep(fact.FactTypeId, fact.Args, fact.ClockMinute, fact.StepIndex);
        }

        state.StepIndex = stepIndex;
        return state;
    }

    // ── the pack reads ──────────────────────────────────────────────────────────────────────────────────────────────

    private static IReadOnlyDictionary<string, StoryletEntry> LoadStorylets()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var result = new SortedDictionary<string, StoryletEntry>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(directory, "*.md").Order(StringComparer.Ordinal))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var payload = Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
            result[entry.EntryId] = new StoryletEntry(entry.EntryId, 1, payload);
        }

        return result;
    }

    /// <summary>
    /// The intimacy-step codes a finish's OWN precondition names on the pair. Read from the pack, never from this file's
    /// memory of the template: a finish that gains or loses a code must move its own row.
    /// </summary>
    private static IReadOnlyList<string> RequiredCodes(string precondition)
    {
        var codes = new List<string>();
        foreach (Match match in Regex.Matches(
                     precondition,
                     @"code:\s*'(?<code>[1-8][a-g])'",
                     RegexOptions.CultureInvariant))
        {
            var code = match.Groups["code"].Value;
            if (!codes.Contains(code, StringComparer.Ordinal))
            {
                codes.Add(code);
            }
        }

        return codes;
    }

    /// <summary>The shallowest required code that an act in the pack actually writes: the act a brief would reach first.</summary>
    private static (StoryletEntry Act, string Code) FeedingAct(
        IReadOnlyDictionary<string, StoryletEntry> storylets,
        IReadOnlyList<string> requiredCodes)
    {
        var byCode = new SortedDictionary<string, StoryletEntry>(StringComparer.Ordinal);
        foreach (var storylet in storylets.Values)
        {
            if (!storylet.Payload.Tags.Contains("ladder", StringComparer.Ordinal))
            {
                continue;
            }

            var code = ActRungs.CodeOf(storylet.Payload);
            if (code is not null && !byCode.ContainsKey(code))
            {
                byCode[code] = storylet;
            }
        }

        foreach (var code in requiredCodes.OrderBy(ActRungs.IndexOf))
        {
            if (byCode.TryGetValue(code, out var act))
            {
                return (act, code);
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"No act writes any of the required codes ({string.Join(", ", requiredCodes)}); the finish is unreachable and the "
            + "audit cannot record a brief path for it.");
    }

    /// <summary>The next IMPLEMENTED code above the feeding code (the monotonic rule's next rung), or null at the top.</summary>
    private static StoryletEntry? NextAct(
        IReadOnlyDictionary<string, StoryletEntry> storylets,
        string code,
        out string? nextCode)
    {
        var byCode = new SortedDictionary<string, StoryletEntry>(StringComparer.Ordinal);
        foreach (var storylet in storylets.Values)
        {
            if (!storylet.Payload.Tags.Contains("ladder", StringComparer.Ordinal))
            {
                continue;
            }

            var candidate = ActRungs.CodeOf(storylet.Payload);
            if (candidate is not null && !byCode.ContainsKey(candidate))
            {
                byCode[candidate] = storylet;
            }
        }

        var anchor = ActRungs.IndexOf(code);
        for (var index = anchor + 1; index < ActRungs.Order.Count; index++)
        {
            if (byCode.TryGetValue(ActRungs.Order[index], out var act))
            {
                nextCode = ActRungs.Order[index];
                return act;
            }
        }

        nextCode = null;
        return null;
    }

    // ── the gate readings (the real predicates, evaluated) ───────────────────────────────────────────────────────────

    private const string UnobservableGate = "unobservable(wife, other)";

    /// <summary>The willingness clamp every finish carries: the average of boundary firmness and conscience below 0.71.</summary>
    private const string WillingnessGate =
        "((agent(wife).disposition.boundaryFirmness / 100 + agent(wife).disposition.conscience / 100) / 2) < 0.71";

    private static bool Evaluate(string precondition, FakeCelState state)
    {
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = BeckyAgent,
            ["other"] = DeanAgent,
            ["husband"] = KenAgent,
        };

        return (bool)CelEvaluator.Evaluate(CelParser.Parse(precondition), state, bindings);
    }

    private static bool WantsWillingness(FakeCelState state) => Evaluate(WillingnessGate, state);

    /// <summary>The other man's own readiness gate: <c>45 + 0.35 * stamina</c>.</summary>
    private static decimal HisArousalGate(AgentRuntime other)
        => 45m + 0.35m * other.Dims["sex.stamina"];

    private static decimal Round(decimal value) => Math.Round(value, 1, MidpointRounding.AwayFromZero);

    private static SortedDictionary<string, object> FactArgs(params (string Key, object Value)[] args)
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            result[key] = value;
        }

        return result;
    }

    // ── the session (real pack, real genesis) ────────────────────────────────────────────────────────────────────────

    private static async Task<DramaTestDb> SeedRealPackAsync()
    {
        var db = await DramaTestDb.CreateAsync();
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);
        return db;
    }

    /// <summary>Creates one real Party session for the seed, pins the wife's two presets, accepts, and replays the head.</summary>
    private static async Task<DramaState> CreateAcceptedStateAsync(
        DramaTestDb db,
        long seed,
        string personality,
        string sexualSelf)
    {
        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            
                
                new Character { Id = "28d673b0-88ce-4932-a99e-65c5b4957412", Name = "Sam" },],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            options.Tendencies,
            options.AgentControl,
            KenAgent,
            arrangement: "none",
            GenesisMode.Review,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, seed);

        var harness = FirstRunFixture.BuildService(db, genesisProposal: PackSeedingTests.RealGenesisProposal);
        await harness.Service.CreateGenesisDraftAsync(created.SessionId);
        var draft = await harness.Service.GetGenesisDraftAsync(created.SessionId)
            ?? throw new InvalidOperationException($"Session '{created.SessionId}' has no genesis draft.");

        // The review screen's preset dropdowns: pin the two presets, and the save re-derives the dimensions each declares
        // from the pack's own ranges. No dimension is overwritten here.
        var withPreset = draft with
        {
            Agents = draft.Agents
                .Select(agent => string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal)
                    ? agent with
                    {
                        PresetRefs = new GenesisPresetRefs(personality, sexualSelf, agent.PresetRefs.Circumstance),
                    }
                    : agent)
                .ToList(),
        };
        await harness.Service.EditGenesisDraftAsync(created.SessionId, withPreset);
        await harness.Service.AcceptGenesisAsync(created.SessionId);

        var record = await db.Sessions.GetSessionAsync(created.SessionId)
            ?? throw new InvalidOperationException($"Session '{created.SessionId}' disappeared after genesis.");
        var head = await harness.Replayer.ReplayToAsync(created.SessionId, record.HeadStepIndex);
        return head.State;
    }

    // ── the record ───────────────────────────────────────────────────────────────────────────────────────────────────

    private sealed record Row(
        string FinishId,
        IReadOnlyList<string> RequiredCodes,
        string FeedingActId,
        string FeedingCode,
        string? SecondActId,
        string? SecondCode,
        decimal Arousal,
        decimal Thrill,
        decimal HisArousal,
        decimal HisArousalGate,
        bool Willingness,
        bool Unobservable,
        bool EligibleAfterOneAct,
        bool EligibleAfterTwoActs)
    {
        public bool Eligible => EligibleAfterOneAct || EligibleAfterTwoActs;
    }

    private static string Render(long seed, string personality, string sexualSelf, IReadOnlyList<Row> rows)
    {
        var text = new StringBuilder();
        text.AppendLine($"# D-142 brief-path eligibility audit — seed {seed}");
        text.AppendLine();
        text.AppendLine($"- Wife presets: `{personality}` + `{sexualSelf}` (pinned through the genesis draft, real seed {seed}).");
        text.AppendLine("- Arrangement: the pair alone at `den` (privacy 90), scene 1, no refusal guard in the scene.");
        text.AppendLine("- The feeding act's own effects are executed by `CelEffects`; the finish's own precondition is evaluated by `CelEvaluator`.");
        text.AppendLine();
        text.AppendLine("| finish | required codes | feeding act (code) | 2nd act (code) | arousal | thrill | his arousal / gate | willingness | unobservable | eligible after 1 | after 2 | verdict |");
        text.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var row in rows)
        {
            var verdict = row.Eligible
                ? "reachable: promote on the first eligible beat"
                : "NO: close with the return (accept no finish)";
            text.AppendLine(
                $"| `{row.FinishId}` | {string.Join(", ", row.RequiredCodes)} | `{row.FeedingActId}` ({row.FeedingCode}) | "
                + $"{(row.SecondActId is null ? "—" : $"`{row.SecondActId}` ({row.SecondCode})")} | "
                + $"{row.Arousal} ({Met(row.Arousal >= 50m)}) | {row.Thrill} ({Met(row.Thrill >= 25m)}) | "
                + $"{row.HisArousal} / {Round(row.HisArousalGate)} ({Met(row.HisArousal >= row.HisArousalGate)}) | "
                + $"{Met(row.Willingness)} | {Met(row.Unobservable)} | {Met(row.EligibleAfterOneAct)} | "
                + $"{Met(row.EligibleAfterTwoActs)} | {verdict} |");
        }

        text.AppendLine();
        return text.ToString();
    }

    private static string Met(bool value) => value ? "yes" : "**no**";

    private static void WriteReport(string fileName, string report)
    {
        var root = Path.Combine(TestRepositoryRoot.Find(), "artifacts", "analysis", "d142-eligibility-audit");
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, fileName), report);
    }
}



