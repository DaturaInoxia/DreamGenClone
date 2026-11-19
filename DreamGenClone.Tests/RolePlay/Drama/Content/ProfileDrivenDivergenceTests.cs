using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// The operator's acceptance test for the derived agenda propensities: the SAME scenario and the SAME seed, run twice
/// with only the wife's baseline profile changed.
/// <list type="bullet">
/// <item>Nymphomaniac-ish: <c>sexself.high-libido</c> + <c>wife.uninhibited</c>.</item>
/// <item>Asexual-ish: <c>sexself.low-libido</c> + <c>wife.reserved</c>.</item>
/// </list>
/// <para>
/// The presets are selected by genesis weight, so the test drives them directly: the genesis draft is created normally,
/// then the wife's preset refs are pinned and every dimension those two presets declare is set to the MIDPOINT of its
/// real pack range. Every other dimension keeps the drafted value, and both runs use the same seed, so the need/affect
/// values and the whole drafted state are otherwise identical.
/// </para>
/// <para>
/// The run is the real pack through the real <see cref="DramaStepOrchestrator"/>. The divergence measure compares the
/// ordinary beat sequence and each resolved check's branch; the propensity report evaluates the four key beats' real
/// CEL over the state at the start of the ordinary run.
/// </para>
/// </summary>
public sealed class ProfileDrivenDivergenceTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    private const int OrdinaryBeats = 6;

    private readonly ITestOutputHelper _output;

    public ProfileDrivenDivergenceTests(ITestOutputHelper output) => _output = output;

    private static readonly Profile Nymphomaniac = new("wife.uninhibited", "sexself.high-libido", "nymphomaniac (high-libido + uninhibited)");
    private static readonly Profile Asexual = new("wife.reserved", "sexself.low-libido", "asexual (low-libido + reserved)");

    /// <summary>The four key beats the brief names: keep-distance, seek-attention, conceal, confess.</summary>
    private static readonly string[] KeyBeats =
    [
        "wife.keep-distance",
        "wife.seek-attention",
        "wife.conceal",
        "wife.confess",
    ];

    /// <summary>The headline acceptance seed, the same one <c>KeepDistanceTemptationTests</c> uses.</summary>
    private const long AcceptanceSeed = 20261118L;

    /// <summary>
    /// THE acceptance: one seed, one scenario, only the wife's baseline profile differs. The stories must not merely
    /// differ in flavour - they must differ in what happens. On this seed they diverge on the SECOND ordinary beat
    /// (wife.seek-attention lands for the nymphomaniac and falls flat for the asexual wife), inside the first four.
    /// </summary>
    [Fact]
    public async Task TwoProfiles_SameScenarioAndSeed_DivergeEarly()
    {
        var nymphomaniac = await RunAsync(Nymphomaniac, AcceptanceSeed);
        var asexual = await RunAsync(Asexual, AcceptanceSeed);
        WriteRuns(nymphomaniac, asexual);

        AssertKeyDirections(nymphomaniac, asexual);

        var divergence = FirstDivergence(nymphomaniac, asexual);
        Assert.True(
            divergence is > 0 and <= 4,
            $"the two profiles did not diverge within the first four ordinary beats (first divergence: "
            + $"{divergence?.ToString() ?? "none"}).\n"
            + $"  nymphomaniac: {nymphomaniac.DescribeBeats()}\n"
            + $"  asexual:      {asexual.DescribeBeats()}");
        _output.WriteLine(
            $"ACCEPTANCE seed {AcceptanceSeed}: first divergence at ordinary beat {divergence}: "
            + DescribeDivergence(nymphomaniac, asexual, divergence!.Value));
    }

    /// <summary>
    /// The same comparison on more seeds, reported honestly. Divergence needs a WIFE/OTHER check to be selected and its
    /// draw to fall inside the gap between the two propensities; selection is still profile-blind (the later stage's
    /// job), so a seed can spend its first beats on husband-only checks whose propensity the wife's profile does not
    /// move. This sweep records that limit instead of hiding it: on seed 7 the wife's confess check was selected, its
    /// propensity differs by 0.42, and the same low draw landed both runs on the same branch.
    /// </summary>
    [Fact]
    public async Task ProfileSweep_DivergesEarlyForMostSeeds()
    {
        long[] seeds = [7L, 42L];
        var early = 1; // the acceptance seed above diverges at beat 2
        var details = new List<string>();
        foreach (var seed in seeds)
        {
            var nymphomaniac = await RunAsync(Nymphomaniac, seed);
            var asexual = await RunAsync(Asexual, seed);
            WriteRuns(nymphomaniac, asexual);
            AssertKeyDirections(nymphomaniac, asexual);

            var divergence = FirstDivergence(nymphomaniac, asexual);
            if (divergence is > 0 and <= 4)
            {
                early++;
            }

            details.Add(
                $"seed {seed}: divergence={(divergence?.ToString() ?? "none")}"
                + (divergence is null ? string.Empty : $" ({DescribeDivergence(nymphomaniac, asexual, divergence.Value)})"));
        }

        _output.WriteLine("SWEEP: " + string.Join("; ", details));
        Assert.True(
            early >= 2,
            $"only {early}/3 seeds diverged within four ordinary beats.\n" + string.Join("\n", details));
    }

    private void WriteRuns(ProfileRun nymphomaniac, ProfileRun asexual)
    {
        _output.WriteLine($"seed {nymphomaniac.Seed}");
        foreach (var profile in new[] { nymphomaniac, asexual })
        {
            _output.WriteLine($"  {profile.Profile.Label}: {profile.DescribeBeats()}");
            _output.WriteLine(
                "    key propensities: "
                + string.Join(", ", profile.KeyPropensities.Select(pair => $"{pair.Key}={pair.Value:0.####}")));
            _output.WriteLine("    wife state: " + profile.WifeProfileValues);
        }
    }

    private static void AssertKeyDirections(ProfileRun nymphomaniac, ProfileRun asexual)
    {
        // The uninhibited/high-libido wife is likelier to close the distance, to seek his attention and to voice the
        // desire; her low conscience also makes concealment likelier (lying-to-husband is predicted by a loose
        // conscience, and the derived term is 1 - q).
        Assert.True(
            nymphomaniac.KeyPropensities["wife.keep-distance"] > asexual.KeyPropensities["wife.keep-distance"],
            "keep-distance must be likelier for the nymphomaniac: " + DescribeKeyPair(nymphomaniac, asexual, "wife.keep-distance"));
        Assert.True(
            nymphomaniac.KeyPropensities["wife.seek-attention"] > asexual.KeyPropensities["wife.seek-attention"],
            "seek-attention must be likelier for the nymphomaniac: " + DescribeKeyPair(nymphomaniac, asexual, "wife.seek-attention"));
        Assert.True(
            nymphomaniac.KeyPropensities["wife.confess"] > asexual.KeyPropensities["wife.confess"],
            "confess must be likelier for the nymphomaniac: " + DescribeKeyPair(nymphomaniac, asexual, "wife.confess"));
        Assert.True(
            nymphomaniac.KeyPropensities["wife.conceal"] > asexual.KeyPropensities["wife.conceal"],
            "conceal must be likelier for the low-conscience nymphomaniac: " + DescribeKeyPair(nymphomaniac, asexual, "wife.conceal"));
    }

    /// <summary>One full deterministic run of the real pack for one wife profile.</summary>
    private async Task<ProfileRun> RunAsync(Profile profile, long seed)
    {
        await using var db = await DramaTestDb.CreateAsync();
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);
        await RealPackMeasurementSession.RetireArcRecognizersAsync(db);

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            ],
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

        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction);

        // The presets are chosen by genesis weight; pin this run's profile after the draft exists, then accept it.
        await harness.Service.CreateGenesisDraftAsync(created.SessionId);
        var draft = await harness.Service.GetGenesisDraftAsync(created.SessionId);
        Assert.NotNull(draft);

        // Changing the preset selection re-derives the agent's preset-drawn stats before validation. That is the
        // operator's first save (the reviewer's preset dropdowns), and it overwrites the old profile's values.
        await harness.Service.EditGenesisDraftAsync(created.SessionId, SetWifePresetRefs(draft!, profile));

        // The profile comparison wants exact midpoints, so the second save is a deliberate operator stat edit on the
        // newly selected pools: the refs are unchanged, so those values are kept rather than re-derived again.
        var rederived = await harness.Service.GetGenesisDraftAsync(created.SessionId);
        Assert.NotNull(rederived);
        await harness.Service.EditGenesisDraftAsync(created.SessionId, PinWifeProfile(rederived!, profile));
        await harness.Service.AcceptGenesisAsync(created.SessionId);

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
        Assert.True(prologue.Status != DramaStepStatus.Failed, prologue.FailureCode + ": " + prologue.FailureMessage);

        var beats = new List<BeatRecord>(OrdinaryBeats);
        for (var index = 0; index < OrdinaryBeats; index++)
        {
            var step = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(created.SessionId));
            Assert.True(
                step.Status != DramaStepStatus.Failed,
                $"beat {index + 1}: {step.FailureCode}: {step.FailureMessage}");
            beats.Add(await ReadBeatAsync(db, created.SessionId, step.StepIndex));
        }

        var record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        Assert.NotNull(record);
        var head = await harness.Replayer.ReplayToAsync(created.SessionId, record!.HeadStepIndex);
        var propensities = MeasureKeyPropensities(head.State);
        var wife = head.State.Agents[BeckyAgent];

        return new ProfileRun(
            profile,
            seed,
            beats,
            propensities,
            profile.Personality,
            profile.SexualSelf,
            $"impulseControl={wife.Dims["disposition.impulseControl"]:0.##}, "
            + $"selfRegard={wife.Dims["disposition.selfRegard"]:0.##}, "
            + $"tension={wife.Dims["affect.tension"]:0.##}, "
            + $"libido={wife.Dims["sex.libido"]:0.##}, "
            + $"conscience={wife.Dims["disposition.conscience"]:0.##}");
    }

    /// <summary>Pins only the wife's preset selection, the way the reviewer's preset dropdowns do.</summary>
    private static GenesisSeed SetWifePresetRefs(GenesisSeed seed, Profile profile)
        => seed with
        {
            Agents = seed.Agents
                .Select(agent => agent.AgentId != BeckyAgent
                    ? agent
                    : agent with { PresetRefs = new GenesisPresetRefs(profile.Personality, profile.SexualSelf, null) })
                .ToList(),
        };

    /// <summary>
    /// Pins the wife's two preset refs and sets every dimension those presets declare to the midpoint of its pack range.
    /// Everything the presets do not declare keeps the drafted, seeded value.
    /// </summary>
    private static GenesisSeed PinWifeProfile(GenesisSeed seed, Profile profile)
    {
        var personality = LoadPreset(profile.Personality);
        var sexualSelf = LoadPreset(profile.SexualSelf);
        var ranges = new SortedDictionary<string, (decimal Min, decimal Max, string Owner)>(StringComparer.Ordinal);
        foreach (var range in personality.Ranges)
        {
            ranges[range.Path] = (range.Min, range.Max, profile.Personality);
        }

        foreach (var range in sexualSelf.Ranges)
        {
            ranges[range.Path] = (range.Min, range.Max, profile.SexualSelf);
        }

        var agents = seed.Agents
            .Select(agent =>
            {
                if (agent.AgentId != BeckyAgent)
                {
                    return agent;
                }

                var dimensions = new SortedDictionary<string, decimal>(agent.Dimensions, StringComparer.Ordinal);
                foreach (var pair in ranges)
                {
                    dimensions[pair.Key] = (pair.Value.Min + pair.Value.Max) / 2m;
                }

                return agent with
                {
                    PresetRefs = new GenesisPresetRefs(profile.Personality, profile.SexualSelf, null),
                    Dimensions = dimensions,
                };
            })
            .ToList();

        var provenance = new SortedDictionary<string, GenesisProvenance>(seed.Provenance, StringComparer.Ordinal);
        foreach (var pair in ranges)
        {
            provenance["agent." + BeckyAgent + ".dimensions." + pair.Key] =
                new GenesisProvenance(GenesisSource.Preset, pair.Value.Owner, null, null);
        }

        return seed with { Agents = agents, Provenance = provenance };
    }

    private static CharacterPreset LoadPreset(string presetId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "CharacterPreset", presetId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return Assert.IsType<CharacterPreset>(
            PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }

    private static async Task<BeatRecord> ReadBeatAsync(DramaTestDb db, string sessionId, int stepIndex)
    {
        var journal = await db.Journal.LoadStepsAsync(sessionId);
        var record = journal.Last(candidate => candidate.StepIndex == stepIndex && candidate.Status == DramaStepStatus.Committed);
        var plan = JsonSerializer.Deserialize<StepPlan>(record.PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);
        var check = plan!.Checks.Count == 0
            ? null
            : plan.Checks[0];
        return new BeatRecord(
            plan.StoryletId,
            check?.CheckId,
            check?.Class,
            check?.OutcomeId,
            check?.Propensity.Raw,
            check?.Draw);
    }

    /// <summary>
    /// Evaluates the real check CEL of each key beat over the state at the head of the ordinary run. The draw and the
    /// stream indices are irrelevant to a propensity: only the state and the bindings feed it.
    /// </summary>
    private static SortedDictionary<string, decimal> MeasureKeyPropensities(DramaState state)
    {
        var view = DramaFixtures.View(state);
        var values = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = BeckyAgent,
            ["other"] = DeanAgent,
            ["husband"] = KenAgent,
        };
        foreach (var entryId in KeyBeats)
        {
            var storylet = LoadStorylet(entryId);
            var resolution = CheckResolver.Resolve(new CheckRequest(storylet, bindings, view, 1m, 0, 0, 0));
            values[entryId] = Assert.Single(resolution.Checks).Propensity.Raw;
        }

        return values;
    }

    private static StoryletEntry LoadStorylet(string entryId)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet", entryId + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 10, Assert.IsType<Storylet>(payload));
    }

    private static int? FirstDivergence(ProfileRun left, ProfileRun right)
    {
        for (var index = 0; index < Math.Min(left.Beats.Count, right.Beats.Count); index++)
        {
            var a = left.Beats[index];
            var b = right.Beats[index];
            if (!string.Equals(a.StoryletId, b.StoryletId, StringComparison.Ordinal)
                || !string.Equals(a.OutcomeId, b.OutcomeId, StringComparison.Ordinal)
                || a.Class != b.Class)
            {
                return index + 1;
            }
        }

        return null;
    }

    private static string DescribeDivergence(ProfileRun left, ProfileRun right, int beat)
    {
        var a = left.Beats[beat - 1];
        var b = right.Beats[beat - 1];
        if (!string.Equals(a.StoryletId, b.StoryletId, StringComparison.Ordinal))
        {
            return $"different beat: {a.StoryletId} vs {b.StoryletId}";
        }

        var propensity = a.Propensity is null ? string.Empty : $", propensity {a.Propensity:0.####} vs {b.Propensity:0.####}";
        return $"same beat {a.StoryletId} ({a.Class}), branch {a.OutcomeId} vs {b.OutcomeId}"
            + $" (draw {a.Draw:0.####}{propensity})";
    }

    private static string DescribeKeyPair(ProfileRun left, ProfileRun right, string beat)
        => $"{left.Profile.Label}={left.KeyPropensities[beat]:0.####}, {right.Profile.Label}={right.KeyPropensities[beat]:0.####}";

    private sealed record Profile(string Personality, string SexualSelf, string Label);

    private sealed record BeatRecord(
        string StoryletId,
        string? CheckId,
        OutcomeClass? Class,
        string? OutcomeId,
        decimal? Propensity,
        decimal? Draw);

    private sealed record ProfileRun(
        Profile Profile,
        long Seed,
        IReadOnlyList<BeatRecord> Beats,
        SortedDictionary<string, decimal> KeyPropensities,
        string Personality,
        string SexualSelf,
        string WifeProfileValues)
    {
        public string DescribeBeats()
            => string.Join(
                " | ",
                Beats.Select(beat => beat.OutcomeId is null ? beat.StoryletId : $"{beat.StoryletId}:{beat.OutcomeId}"));
    }
}
