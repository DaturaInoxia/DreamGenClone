using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// DEVOTED-RECEPTIVITY (2026-11-22): the measured night <c>ba0ef9a9</c> ran <c>wife.devoted</c> and drew receptivity
/// <b>2.72</b> — a legal draw from the "Loyal Good Wife" profile's legacy <c>SeductionReceptivity</c> band [0, 20], which
/// makes her read as a-sexual: the four theme beats whose propensity IS
/// <c>agent(wife).disposition.receptivity / 100</c> sit at 0.027 for her, roughly a fortieth of a coin flip. The operator's
/// band for a devoted wife is 20-28 (midpoint 24).
/// <para>
/// These tests are the before/after measurement: they read the range the PACK actually declares (so the same test ran
/// before the change), sample 20 seeds through the real <see cref="GenesisDraftBuilder"/>, print every draw, and pin the
/// new band. The reserved wife is measured beside her and is deliberately NOT changed — the operator asked for the
/// finding, not for the decision.
/// </para>
/// </summary>
public sealed class DevotedWifeReceptivityTests
{
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const int SeedCount = 20;

    private readonly ITestOutputHelper _output;

    public DevotedWifeReceptivityTests(ITestOutputHelper output) => _output = output;

    /// <summary>
    /// (d) The devoted wife's receptivity draws land in 20-28 across seeds, and the pack itself declares that band (the
    /// preset -> converter path, not a hand-edited payload).
    /// </summary>
    [Fact]
    public async Task DevotedWife_Receptivity_IsTwentyToTwentyEight_AcrossSeeds()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var snapshot = await LoadPartyInputAsync(db);

        var devotedInput = WithPresets(snapshot, BeckyAgent, "wife.devoted", "sexself.balanced");
        var band = PresetRange(devotedInput, "wife.devoted", "disposition.receptivity");
        _output.WriteLine($"PACK DECLARES wife.devoted disposition.receptivity = [{band.Min}, {band.Max}]");

        // The draws are sampled BEFORE the band is asserted, so this same test is the before/after measurement: run it on
        // the pre-change pack (declared [0, 20]) and every seed prints; run it after and the band assertion pins 20-28.
        var values = new List<decimal>(SeedCount);
        for (var seed = 1; seed <= SeedCount; seed++)
        {
            var input = devotedInput with { SeedValue = seed };
            var draft = GenesisDraftBuilder.Build(input);
            var value = Receptivity(draft.Seed, BeckyAgent);
            values.Add(value);
            _output.WriteLine($"seed {seed,2}: wife.devoted + sexself.balanced -> receptivity {value:0.00}");
        }

        var summary = Summarize(values);
        _output.WriteLine(
            $"WIFE.DEVOTED RECEPTIVITY seeds 1-{SeedCount}: min={summary.Min:0.00} median={summary.Median:0.00} "
            + $"mean={summary.Mean:0.00} max={summary.Max:0.00}");

        Assert.Equal(20m, band.Min);
        Assert.Equal(28m, band.Max);
        Assert.All(values, value => Assert.InRange(value, 20m, 28m));
        Assert.True(values.Max() > values.Min(), "the draws must vary across seeds, not be a constant.");
        Assert.Equal(24m, decimal.Round((band.Min + band.Max) / 2m, 2));
    }

    /// <summary>
    /// The reserved wife beside her: unchanged 0-15, so the operator can decide with both distributions in hand. The
    /// finding is NOT that she needs the same change — her band is the authored "needs trust and safety first" band and
    /// the devoted band was the defect — it is that the 0-15 draw produces the same order of a-sexual theme propensity
    /// (0.00-0.15) the devoted wife had, and the operator asked for that comparison explicitly.
    /// </summary>
    [Fact]
    public async Task ReservedWife_Receptivity_StaysZeroToFifteen_AndTheComparisonIsReported()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var snapshot = await LoadPartyInputAsync(db);

        var reservedInput = WithPresets(snapshot, BeckyAgent, "wife.reserved", "sexself.low-libido");
        var band = PresetRange(reservedInput, "wife.reserved", "disposition.receptivity");
        _output.WriteLine($"PACK DECLARES wife.reserved disposition.receptivity = [{band.Min}, {band.Max}]");

        var values = new List<decimal>(SeedCount);
        for (var seed = 1; seed <= SeedCount; seed++)
        {
            var input = reservedInput with { SeedValue = seed };
            var draft = GenesisDraftBuilder.Build(input);
            var value = Receptivity(draft.Seed, BeckyAgent);
            values.Add(value);
            _output.WriteLine($"seed {seed,2}: wife.reserved + sexself.low-libido -> receptivity {value:0.00}");
        }

        var summary = Summarize(values);
        _output.WriteLine(
            $"WIFE.RESERVED RECEPTIVITY seeds 1-{SeedCount}: min={summary.Min:0.00} median={summary.Median:0.00} "
            + $"mean={summary.Mean:0.00} max={summary.Max:0.00}");
        Assert.Equal(0m, band.Min);
        Assert.Equal(15m, band.Max);
        Assert.All(values, value => Assert.InRange(value, 0m, 15m));
    }

    /// <summary>
    /// What receptivity actually moves, measured through the real pack and the real CEL evaluator: the theme beats whose
    /// propensity IS <c>receptivity / 100</c>. The devoted band (24) is 8.8x the measured 2.72 and the reserved band's
    /// midpoint (7.5) is 2.8x; this is the "a-sexual behaviour" the operator reported, stated as the number the draw
    /// compares against.
    /// </summary>
    [Fact]
    public async Task Receptivity_IsTheThemePropensity_AndTheDevotedBandMovesItFromAnImpossibleDrawToARealOne()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var snapshot = await LoadPartyInputAsync(db);

        var devoted = WithPresets(snapshot, BeckyAgent, "wife.devoted", "sexself.balanced") with { SeedValue = 7 };
        var reserved = WithPresets(snapshot, BeckyAgent, "wife.reserved", "sexself.low-libido") with { SeedValue = 7 };

        var devotedState = StateOf(devoted);
        var reservedState = StateOf(reserved);
        var privacy = Privacy(devoted.Setup);

        // THEME-MODEL MIGRATION (2026-11-24, changed expectation): the two deleted chain families are gone. The kept
        // converted families whose banked propensity is `disposition.receptivity / 100` are Exhibitionism and Under his
        // nose; Awakening and the other themes' sparks are products of live state, not propensity draws.
        var receptivityThemes = new[]
        {
            "theme.exhibitionism.spark",
            "theme.public-facade.spark",
        };

        foreach (var themeId in receptivityThemes)
        {
            var storylet = Storylet(themeId);
            var check = Assert.Single(storylet.Payload.Checks);
            Assert.Contains("disposition.receptivity", check.Propensity, StringComparison.Ordinal);

            var devotedReceptivity = ReceptivityOf(devotedState, BeckyAgent);
            var reservedReceptivity = ReceptivityOf(reservedState, BeckyAgent);
            var devotedValue = Propensity(devotedState, devoted, storylet, check);
            var reservedValue = Propensity(reservedState, reserved, storylet, check);
            var beforeValue = decimal.Round(OldDevotedBandValue(devotedReceptivity) / 100m, 6);
            _output.WriteLine(
                $"{themeId}: devoted receptivity {devotedReceptivity:0.00} -> propensity {devotedValue:0.0000} "
                + $"(before the change the same seed drew {OldDevotedBandValue(devotedReceptivity):0.00} -> {beforeValue:0.0000}); "
                + $"reserved {reservedReceptivity:0.00} -> {reservedValue:0.0000}");
            Assert.Equal(decimal.Round(devotedReceptivity / 100m, 6), devotedValue);
            Assert.True(devotedValue > 0.15m, $"{themeId}: the devoted wife's theme propensity is {devotedValue}, still a-sexual.");
            Assert.True(reservedValue <= 0.15m, $"{themeId}: the reserved wife's propensity is {reservedValue}; the 0-15 band is unchanged.");
            Assert.True(devotedValue > beforeValue, $"{themeId}: the new band must beat the old draw {beforeValue}.");
        }
    }

    /// <summary>
    /// The value the SAME SEED drew under the old [0, 20] band, derived exactly: <see cref="GenesisRng.Range"/> is
    /// <c>min + (max - min) * u</c> rounded to 2dp, and changing a band does not change how many draws the stream makes,
    /// so the same uniform <c>u</c> produced <c>u * 20</c> before and <c>20 + u * 8</c> now.
    /// </summary>
    private static decimal OldDevotedBandValue(decimal drawn)
    {
        var uniform = (drawn - 20m) / 8m;
        var old = uniform * 20m;
        return old < 0m ? 0m : decimal.Round(old, 2);
    }

    private static decimal ReceptivityOf(DramaState state, string wifeId)
        => state.Agents[wifeId].Dims["disposition.receptivity"];

    private static decimal Propensity(
        DramaState state,
        GenesisInput input,
        StoryletEntry storylet,
        StoryletCheck check)
    {
        var bindings = Bindings(input.Setup, state);
        var value = CelEvaluator.Evaluate(
            CelParser.Parse(check.Propensity),
            new StateCelView(state, Settings(), Privacy(input.Setup), new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal))),
            bindings);
        return Assert.IsType<decimal>(value);
    }

    private static SortedDictionary<string, object> Bindings(ScenarioSetup setup, DramaState state)
    {
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var member in setup.Cast)
        {
            if (state.Agents.TryGetValue(member.AgentId, out var agent))
            {
                bindings[agent.Role] = agent.AgentId;
            }
        }

        return bindings;
    }

    private static SortedDictionary<string, decimal> Privacy(ScenarioSetup setup)
    {
        var privacy = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var location in setup.Locations)
        {
            privacy[location.Id] = location.Privacy;
        }

        return privacy;
    }

    private static DramaState StateOf(GenesisInput input)
        => GenesisStateBuilder.BuildState(GenesisDraftBuilder.Build(input).Seed, 1140, input.Setup);

    private static SessionSettings Settings()
        => new(
            [],
            0m,
            1m,
            new IntensitySettings(1, 5, null),
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal),
            "none",
            GenesisMode.Review,
            false);

    private static decimal Receptivity(GenesisSeed seed, string agentId)
        => seed.Agents.Single(agent => string.Equals(agent.AgentId, agentId, StringComparison.Ordinal))
            .Dimensions["disposition.receptivity"];

    private static (decimal Min, decimal Median, decimal Mean, decimal Max) Summarize(IReadOnlyList<decimal> values)
    {
        var ordered = values.OrderBy(value => value).ToList();
        var mean = decimal.Round(ordered.Sum() / ordered.Count, 2);
        var median = ordered.Count % 2 == 1
            ? ordered[ordered.Count / 2]
            : decimal.Round((ordered[(ordered.Count / 2) - 1] + ordered[ordered.Count / 2]) / 2m, 2);
        return (ordered[0], median, mean, ordered[^1]);
    }

    private static DimensionRange PresetRange(GenesisInput input, string presetId, string path)
    {
        var preset = input.Presets[presetId];
        foreach (var range in preset.Ranges)
        {
            if (string.Equals(range.Path, path, StringComparison.Ordinal))
            {
                return range;
            }
        }

        throw new InvalidOperationException($"preset '{presetId}' declares no '{path}'.");
    }

    private static StoryletEntry Storylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }

    private static GenesisInput WithPresets(
        GenesisInput input,
        string characterId,
        string personality,
        string sexualSelf)
    {
        var member = input.Setup.Cast.Single(candidate => string.Equals(candidate.AgentId, characterId, StringComparison.Ordinal));
        var characters = new SortedDictionary<string, CharacterDefinition>(input.Characters, StringComparer.Ordinal);
        var definition = characters[member.CharacterDefinitionId];
        characters[member.CharacterDefinitionId] = definition with
        {
            Presets = definition.Presets with
            {
                Personality = new PresetOptions([new PresetOption(personality, 1m)]),
                SexualSelf = new PresetOptions([new PresetOption(sexualSelf, 1m)]),
            },
        };
        return input with { Characters = characters };
    }

    private static async Task<GenesisInput> LoadPartyInputAsync(DramaTestDb db)
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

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
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, seedValue: 1);
        var record = await db.Sessions.GetSessionAsync(created.SessionId);
        Assert.NotNull(record);
        var snapshot = await new GenesisCatalogBuilder(db.Catalog).LoadAsync(record!, settings);
        return snapshot.Input;
    }
}
