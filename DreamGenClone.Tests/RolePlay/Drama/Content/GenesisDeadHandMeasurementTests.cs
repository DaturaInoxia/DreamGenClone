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

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// Measurement and acceptance guard for the directional attraction seed (ARCHITECTURE-V2 10.1): how often does genesis
/// deal The Party a dead hand (GEN-W02, every checked pair's attraction in the lowest click band), what is the highest
/// dyad attraction each seed gets, and are the values profile-driven and directional? The measurement is the shipped
/// pack, the shipped presets, 200 seed values, and the same draft + proposal assembly the review service runs. The
/// tests also prove the two-wife appetite/appeal split, the principals' appeal spread, and determinism.
/// </summary>
public sealed class GenesisDeadHandMeasurementTests
{
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

    private readonly ITestOutputHelper _output;

    public GenesisDeadHandMeasurementTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public async Task TheParty_200Seeds_ReportsDeadHandRateAndBestAttractionDistribution()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var snapshot = await LoadPartyInputAsync(db);
        var manifest = ContentPackFormat.ReadManifest(await File.ReadAllTextAsync(
            Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "pack.json")));
        Assert.Equal(ScenarioId, snapshot.ScenarioId);
        // E1 (2026-12-01, O-CD-7): the Party casts TWO other men (Dean and Sam), so eight cast members, all principals
        // scenario characters.
        Assert.Equal(8, snapshot.Setup.Cast.Count);
        Assert.Equal(4, snapshot.Setup.Pairs.Count);
        var proposal = GenesisProposalParser.Parse(PackSeedingTests.RealGenesisProposal, out var error);
        Assert.Null(error);
        Assert.NotNull(proposal);

        const int seedCount = 200;
        var best = new List<decimal>(seedCount);
        var bestAnyDyad = new List<decimal>(seedCount);
        var checkedPairs = new List<decimal>(seedCount * 2);
        var allDyads = new List<decimal>(seedCount * 8);
        var blocked = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var deadHand = 0;

        for (var seed = 1; seed <= seedCount; seed++)
        {
            var input = snapshot with { SeedValue = seed };
            GenesisSeed assembled;
            try
            {
                var draft = GenesisDraftBuilder.Build(input);
                assembled = GenesisSeedAssembler.Apply(input, draft, proposal!, []);
            }
            catch (DramaConfigurationException ex)
            {
                blocked[ex.Code] = blocked.TryGetValue(ex.Code, out var count) ? count + 1 : 1;
                continue;
            }

            var checkedValues = CheckedPairAttractions(input, assembled);
            var allValues = AllDyadAttractions(assembled);
            checkedPairs.AddRange(checkedValues);
            allDyads.AddRange(allValues);
            best.Add(checkedValues.Count == 0 ? 0m : checkedValues.Max());
            bestAnyDyad.Add(allValues.Count == 0 ? 0m : allValues.Max());
            if (assembled.Diagnostics.Any(diagnostic =>
                    string.Equals(diagnostic.Code, "GEN-W02", StringComparison.Ordinal)
                    && string.Equals(diagnostic.Field, "dyads", StringComparison.Ordinal)
                    && !diagnostic.BlocksStart))
            {
                deadHand++;
            }
        }

        var completed = best.Count;
        var blockedTotal = blocked.Values.Sum();
        Assert.Equal(seedCount, completed + blockedTotal);
        Assert.Equal(deadHand, best.Count(value => value < GenesisClickBands.MidFloor));

        var ordered = best.OrderBy(value => value).ToList();
        var summary = Summarize(ordered);
        var anyDyad = Summarize(bestAnyDyad.OrderBy(value => value).ToList());

        _output.WriteLine($"GEN-W02 MEASUREMENT - The Party, shipped presets, seeds 1-{seedCount}");
        _output.WriteLine($"PACK={manifest.PackId}@{manifest.PackVersion} HASH={(manifest.PackHash.Length > 12 ? manifest.PackHash[..12] : manifest.PackHash)}");
        _output.WriteLine($"SEEDS={seedCount} COMPLETED={completed} BLOCKED={blockedTotal}"
            + (blockedTotal == 0
                ? string.Empty
                : " (" + string.Join(", ", blocked.Select(pair => pair.Key + "=" + pair.Value)) + ")"));
        _output.WriteLine($"DEAD_HAND={deadHand} "
            + $"RATE_OF_COMPLETED={(completed == 0 ? 0d : (double)deadHand / completed):P1} "
            + $"RATE_OF_ALL_SEEDS={(double)deadHand / seedCount:P1}");
        _output.WriteLine($"BEST_ATTRACTION min={summary.Min:0.##} median={summary.Median:0.##} mean={summary.Mean:0.##} max={summary.Max:0.##}");
        _output.WriteLine("BEST_ATTRACTION_BINS " + DescribeBins(ordered));
        _output.WriteLine($"ALL_DYADS_BEST min={anyDyad.Min:0.##} median={anyDyad.Median:0.##} mean={anyDyad.Mean:0.##} max={anyDyad.Max:0.##}");
        _output.WriteLine("ALL_DYADS_BEST_BINS " + DescribeBins(bestAnyDyad.OrderBy(value => value).ToList()));
        _output.WriteLine($"ALL_DYADS_DEAD_HAND={bestAnyDyad.Count(value => value < GenesisClickBands.MidFloor)} "
            + $"RATE={(double)bestAnyDyad.Count(value => value < GenesisClickBands.MidFloor) / seedCount:P1}");

        // The two non-blocking click bands are the operator-facing reading of the same numbers.
        _output.WriteLine(
            $"BANDS low(<{GenesisClickBands.MidFloor})={ordered.Count(value => value < GenesisClickBands.MidFloor)} "
            + $"mid={ordered.Count(value => value >= GenesisClickBands.MidFloor && value < GenesisClickBands.HighFloor)} "
            + $"high(>={GenesisClickBands.HighFloor})={ordered.Count(value => value >= GenesisClickBands.HighFloor)}");
        _output.WriteLine($"SEEDS_WITH_HIGH={ordered.Count(value => value >= GenesisClickBands.HighFloor)} "
            + $"RATE={(double)ordered.Count(value => value >= GenesisClickBands.HighFloor) / seedCount:P1}");

        var orderedChecked = checkedPairs.OrderBy(value => value).ToList();
        var orderedAll = allDyads.OrderBy(value => value).ToList();
        ReportDirectionValues("CHECKED_PAIR_VALUES", orderedChecked);
        ReportDirectionValues("ALL_DYAD_VALUES", orderedAll);

        // The acceptance targets (ARCHITECTURE-V2 10.1 (iii)): the high band is reachable, a dead hand is rare, and
        // the values are not degenerate at exactly zero.
        Assert.Contains(ordered, value => value >= GenesisClickBands.HighFloor);
        Assert.True(
            ordered.Count(value => value >= GenesisClickBands.HighFloor) >= seedCount / 10,
            $"only {ordered.Count(value => value >= GenesisClickBands.HighFloor)}/{seedCount} seeds hold a high pair.");
        Assert.True(
            (double)deadHand / seedCount < 0.15,
            $"GEN-W02 fired on {deadHand}/{seedCount} seeds ({((double)deadHand / seedCount):P1}); the target is below 15%.");
        Assert.True(
            orderedChecked.Count(value => value == 0m) <= orderedChecked.Count / 4,
            $"{orderedChecked.Count(value => value == 0m)}/{orderedChecked.Count} checked-pair values are exactly 0.");
    }

    /// <summary>
    /// Acceptance proof (2): the same man, two wives. Her appetite (libido, receptivity, uninhibitedness) is the source
    /// of her direction; his appeal is the target. His direction is the reverse: his appetite (held constant) against
    /// her appeal, so it may move when her preset changes her appeal, but not because she wants him.
    /// </summary>
    [Fact]
    public async Task TwoWives_SameMan_HerAttractionFollowsHerAppetite_HisFollowsHerAppeal()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var snapshot = await LoadPartyInputAsync(db);
        var proposal = PartyProposal();

        // Hold the man's profile constant: one personality and one sexual self, so his appeal and appetite are the
        // same draw in both builds. HUSBAND-DISPOSITION (2026-11-21): the two new husband dimensions are two more samples
        // in genesis's shared draw stream, so every fixed-seed illustration below shifts with them; the illustration is
        // re-anchored at seed 42, where the same contrast holds (the reserved wife lands Low and the appetent one Mid).
        var baseInput = WithPresets(snapshot with { SeedValue = 42 }, KenAgent, "husband.caring", "sexself.balanced");
        var hotInput = WithPresets(baseInput, BeckyAgent, "wife.uninhibited", "sexself.high-libido");
        var reservedInput = WithPresets(baseInput, BeckyAgent, "wife.reserved", "sexself.low-libido");

        var hot = GenesisSeedAssembler.Apply(hotInput, GenesisDraftBuilder.Build(hotInput), proposal, []);
        var reserved = GenesisSeedAssembler.Apply(reservedInput, GenesisDraftBuilder.Build(reservedInput), proposal, []);

        var hotWife = hot.Agents.Single(agent => agent.AgentId == BeckyAgent);
        var reservedWife = reserved.Agents.Single(agent => agent.AgentId == BeckyAgent);
        var hotAppetite = GenesisAttraction.Appetite(hotWife);
        var reservedAppetite = GenesisAttraction.Appetite(reservedWife);
        var hotToHim = Attraction(hot, BeckyAgent, KenAgent);
        var reservedToHim = Attraction(reserved, BeckyAgent, KenAgent);
        var himToHot = Attraction(hot, KenAgent, BeckyAgent);
        var himToReserved = Attraction(reserved, KenAgent, BeckyAgent);

        _output.WriteLine("TWO_WIVES same man (Ken, husband.caring + sexself.balanced), seed 42");
        _output.WriteLine(
            $"  wife.uninhibited + sexself.high-libido: appetite={hotAppetite:0.##} appeal={GenesisAttraction.Appeal(hotWife):0.##} "
            + $"her->him={hotToHim:0.##} ({GenesisClickBands.Band(hotToHim)}) him->her={himToHot:0.##} ({GenesisClickBands.Band(himToHot)})");
        _output.WriteLine(
            $"  wife.reserved + sexself.low-libido:     appetite={reservedAppetite:0.##} appeal={GenesisAttraction.Appeal(reservedWife):0.##} "
            + $"her->him={reservedToHim:0.##} ({GenesisClickBands.Band(reservedToHim)}) him->her={himToReserved:0.##} ({GenesisClickBands.Band(himToReserved)})");

        // Her direction is her appetite against the same man: the uninhibited, high-libido wife clicks, the reserved,
        // low-libido wife does not.
        Assert.True(hotAppetite > reservedAppetite + 30, "the two wives must differ in appetite for this proof to mean anything.");
        Assert.True(hotToHim >= GenesisClickBands.MidFloor, $"her->him was {hotToHim}, expected Mid or High.");
        Assert.True(reservedToHim < GenesisClickBands.MidFloor, $"her->him was {reservedToHim}, expected Low.");
        Assert.True(hotToHim > reservedToHim, "the appetent wife must be more attracted to the same man.");

        // His direction is his appetite against HER appeal. The two presets author different appeal bands, so the
        // values may differ - for the right reason: the target changed, not her desire.
        Assert.NotEqual(
            GenesisAttraction.Appeal(hotWife),
            GenesisAttraction.Appeal(reservedWife));
        _output.WriteLine(
            $"  him->her differs because her appeal differs ({GenesisAttraction.Appeal(hotWife):0.##} vs "
            + $"{GenesisAttraction.Appeal(reservedWife):0.##}); his own appetite and appeal are held constant.");
    }

    /// <summary>
    /// Acceptance proof (3): every principal gets an appeal from the shipped personality presets, and the values move
    /// across seeds. The highest-appeal principal is not a fixed member of the cast.
    /// </summary>
    [Fact]
    public async Task PrincipalAppeal_VariesAcrossSeeds_AndTheHighestIsNotAlwaysTheSamePerson()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var snapshot = await LoadPartyInputAsync(db);

        var principals = new[] { BeckyAgent, DeanAgent, KenAgent };
        var names = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [BeckyAgent] = "Becky",
            [DeanAgent] = "Dean",
            [KenAgent] = "Ken",
        };
        var values = new SortedDictionary<string, List<decimal>>(StringComparer.Ordinal);
        foreach (var principal in principals)
        {
            values[principal] = [];
        }

        var highest = new SortedDictionary<string, int>(StringComparer.Ordinal);
        const int seedCount = 200;
        for (var seed = 1; seed <= seedCount; seed++)
        {
            var draft = GenesisDraftBuilder.Build(snapshot with { SeedValue = seed });
            string? bestId = null;
            var bestValue = -1m;
            foreach (var principal in principals)
            {
                var agent = draft.Seed.Agents.Single(candidate => candidate.AgentId == principal);
                var appeal = GenesisAttraction.Appeal(agent);
                values[principal].Add(appeal);
                if (appeal > bestValue)
                {
                    bestValue = appeal;
                    bestId = principal;
                }
            }

            highest[bestId!] = highest.TryGetValue(bestId!, out var count) ? count + 1 : 1;
        }

        _output.WriteLine($"PRINCIPAL_APPEAL The Party, shipped presets, seeds 1-{seedCount} (seed 1 first)");
        foreach (var principal in principals)
        {
            var ordered = values[principal].OrderBy(value => value).ToList();
            var summary = Summarize(ordered);
            _output.WriteLine(
                $"  {names[principal]}: seed1={values[principal][0]:0.##} min={summary.Min:0.##} "
                + $"median={summary.Median:0.##} mean={summary.Mean:0.##} max={summary.Max:0.##}");
        }

        _output.WriteLine(
            "  highest-appeal seeds: "
            + string.Join(", ", highest.Select(pair => names[pair.Key] + "=" + pair.Value)));

        Assert.All(values, pair => Assert.All(pair.Value, value => Assert.InRange(value, 0m, 100m)));
        Assert.True(highest.Count >= 2, "the highest-appeal principal should not be the same person on every seed.");

        // appeal is a registry dimension, so CEL can read it like any other agent number.
        var expression = CelParser.Parse("agent(becky).appeal >= 50");
        CelTypeChecker.Check(
            expression,
            new CelContext(CelContextKind.GenesisRule, new HashSet<string>(StringComparer.Ordinal) { "becky" }));
    }

    /// <summary>
    /// Acceptance proof (5): same seed + profiles = identical attraction; changing one preset moves every direction
    /// that person is part of, and leaves a direction between two other people unchanged.
    /// </summary>
    [Fact]
    public async Task Attraction_IsDeterministic_AndAPresetChangeMovesOnlyTheAffectedDirections()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var snapshot = await LoadPartyInputAsync(db);
        var proposal = PartyProposal();

        // Both builds pin Becky's presets to ONE option each, so the preset-selection draws and the total draw count
        // are identical; only the ranges (and therefore her values) differ.
        var devotedInput = WithPresets(snapshot with { SeedValue = 7 }, BeckyAgent, "wife.devoted", "sexself.balanced");
        var uninhibitedInput = WithPresets(snapshot with { SeedValue = 7 }, BeckyAgent, "wife.uninhibited", "sexself.balanced");

        var first = GenesisSeedAssembler.Apply(devotedInput, GenesisDraftBuilder.Build(devotedInput), proposal, []);
        var second = GenesisSeedAssembler.Apply(devotedInput, GenesisDraftBuilder.Build(devotedInput), proposal, []);
        var changed = GenesisSeedAssembler.Apply(uninhibitedInput, GenesisDraftBuilder.Build(uninhibitedInput), proposal, []);

        Assert.Equal(AttractionMap(first), AttractionMap(second));

        // Becky is the source of her directions and the target of the others, so both move.
        Assert.NotEqual(Attraction(first, BeckyAgent, DeanAgent), Attraction(changed, BeckyAgent, DeanAgent));
        Assert.NotEqual(Attraction(first, BeckyAgent, KenAgent), Attraction(changed, BeckyAgent, KenAgent));
        Assert.NotEqual(Attraction(first, DeanAgent, BeckyAgent), Attraction(changed, DeanAgent, BeckyAgent));
        Assert.NotEqual(Attraction(first, KenAgent, BeckyAgent), Attraction(changed, KenAgent, BeckyAgent));

        // Nobody else changed: Ken <-> Dean keeps its value exactly.
        Assert.Equal(Attraction(first, KenAgent, DeanAgent), Attraction(changed, KenAgent, DeanAgent));
        Assert.Equal(Attraction(first, DeanAgent, KenAgent), Attraction(changed, DeanAgent, KenAgent));
        _output.WriteLine("DETERMINISM first==second; Becky's four directions moved; Ken<->Dean unchanged.");
    }

    private static GenesisProposal PartyProposal()
    {
        var proposal = GenesisProposalParser.Parse(PackSeedingTests.RealGenesisProposal, out var error);
        Assert.Null(error);
        Assert.NotNull(proposal);
        return proposal!;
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

    private static decimal Attraction(GenesisSeed seed, string a, string b)
        => seed.Dyads.Single(dyad =>
                string.Equals(dyad.A, a, StringComparison.Ordinal) && string.Equals(dyad.B, b, StringComparison.Ordinal))
            .Vector["attraction"];

    private static string AttractionMap(GenesisSeed seed)
        => string.Join(
            "|",
            seed.Dyads
                .OrderBy(dyad => dyad.A, StringComparer.Ordinal)
                .ThenBy(dyad => dyad.B, StringComparer.Ordinal)
                .Select(dyad => dyad.A + ">" + dyad.B + "=" + dyad.Vector["attraction"].ToString(System.Globalization.CultureInfo.InvariantCulture)));

    private void ReportDirectionValues(string label, IReadOnlyList<decimal> ordered)
    {
        var summary = Summarize(ordered);
        var bands = ordered
            .GroupBy(GenesisClickBands.Band)
            .ToDictionary(group => group.Key, group => group.Count());
        _output.WriteLine(
            $"{label} count={ordered.Count} min={summary.Min:0.##} median={summary.Median:0.##} "
            + $"mean={summary.Mean:0.##} max={summary.Max:0.##} atZero={ordered.Count(value => value == 0m)} "
            + $"low={bands.GetValueOrDefault(ClickBand.Low)} mid={bands.GetValueOrDefault(ClickBand.Mid)} "
            + $"high={bands.GetValueOrDefault(ClickBand.High)}");
        _output.WriteLine(label + "_BINS " + DescribeBins(ordered));
    }

    private static (decimal Min, decimal Median, decimal Mean, decimal Max) Summarize(IReadOnlyList<decimal> ordered)
    {
        if (ordered.Count == 0)
        {
            return (0m, 0m, 0m, 0m);
        }

        var mean = decimal.Round(ordered.Sum() / ordered.Count, 2);
        var median = ordered.Count % 2 == 1
            ? ordered[ordered.Count / 2]
            : decimal.Round((ordered[(ordered.Count / 2) - 1] + ordered[ordered.Count / 2]) / 2m, 2);
        return (ordered[0], median, mean, ordered[ordered.Count - 1]);
    }

    private static string DescribeBins(IReadOnlyList<decimal> ordered)
        => string.Join(
            "; ",
            Enumerable.Range(0, 10).Select(bin =>
            {
                // Values carry two decimals, so the upper bound is exclusive: an integer upper bound silently dropped
                // every value in (high, high + 1), e.g. 69.5 belonged to no bin.
                var low = bin * 10;
                var high = bin == 9 ? 100 : low + 9;
                var count = bin == 9
                    ? ordered.Count(value => value >= low && value <= 100)
                    : ordered.Count(value => value >= low && value < low + 10);
                return $"{low}-{high}: {count}";
            }));

    /// <summary>
    /// The values GEN-W02 reads: every <c>attraction</c> over the scenario's directed setup pairs. The reverse
    /// directions and the marriage dyads are not what the warning inspects.
    /// </summary>
    private static List<decimal> CheckedPairAttractions(GenesisInput input, GenesisSeed seed)
    {
        var values = new List<decimal>();
        foreach (var pair in input.Setup.Pairs)
        {
            foreach (var dyad in seed.Dyads)
            {
                if (!string.Equals(dyad.A, pair.A, StringComparison.Ordinal)
                    || !string.Equals(dyad.B, pair.B, StringComparison.Ordinal))
                {
                    continue;
                }

                if (dyad.Vector.TryGetValue("attraction", out var attraction))
                {
                    values.Add(attraction);
                }
            }
        }

        return values;
    }

    /// <summary>Every directed dyad's attraction in the seed, including the reverse directions and the marriage dyads.</summary>
    private static List<decimal> AllDyadAttractions(GenesisSeed seed)
    {
        var values = new List<decimal>(seed.Dyads.Count);
        foreach (var dyad in seed.Dyads)
        {
            if (dyad.Vector.TryGetValue("attraction", out var attraction))
            {
                values.Add(attraction);
            }
        }

        return values;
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
