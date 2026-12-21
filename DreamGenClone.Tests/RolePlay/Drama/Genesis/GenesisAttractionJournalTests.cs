using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using Xunit.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>
/// ARCHITECTURE-V2 15: "Every draw is journaled with stream, index, value, and purpose." The directional attraction
/// spread is a draw, so every directed dyad must own exactly one <c>genesis.attraction</c> record in the seed's
/// <see cref="GenesisSeed.Draws"/>, and that record must be the value the formula used. These tests audit the journal
/// alone: they read the recorded stream/index/value/purpose, recompute the draw from the session seed, and rebuild every
/// attraction from the recorded uniform plus the dimensions the seed itself carries.
/// </summary>
public sealed class GenesisAttractionJournalTests
{
    private readonly ITestOutputHelper _output;

    public GenesisAttractionJournalTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public void EveryDirectedDyad_OwnsExactlyOneJournaledAttractionDraw()
    {
        var input = GenesisTestData.Input(seedValue: 20261118, openPair: true);
        var draft = GenesisDraftBuilder.Build(input);
        var assembled = Assemble(input, draft);

        foreach (var seed in new[] { draft.Seed, assembled })
        {
            var attractionDraws = seed.Draws
                .Where(draw => string.Equals(draw.StreamName, GenesisAttraction.Stream, StringComparison.Ordinal))
                .ToList();

            // One draw per direction, and no extra draws hiding on the stream.
            Assert.Equal(seed.Dyads.Count, attractionDraws.Count);
            Assert.Equal(
                seed.Dyads.Count,
                attractionDraws.Select(draw => draw.Purpose).Distinct(StringComparer.Ordinal).Count());

            foreach (var dyad in seed.Dyads)
            {
                var draw = Assert.Single(
                    attractionDraws,
                    candidate => string.Equals(
                        candidate.Purpose,
                        GenesisAttraction.Purpose(dyad.A, dyad.B),
                        StringComparison.Ordinal));

                // The record shape is (stream, index, value, purpose); the index is a real counter address.
                Assert.True(draw.Index >= 0, $"'{draw.Purpose}' has a negative draw index.");
                Assert.InRange(draw.Value, 0m, 1m);

                // The recorded value is a real counter-based draw of the recorded index, not a copied number.
                var replayed = RandomStreams.Uniform(RandomStreams.Draw(
                    RandomStreams.StreamSeed(unchecked((ulong)seed.SeedValue), GenesisAttraction.Stream),
                    draw.Index));
                Assert.Equal(replayed, draw.Value);
            }

            // Two directions never share one address (a hash collision would make the journal ambiguous).
            Assert.Equal(attractionDraws.Count, attractionDraws.Select(draw => draw.Index).Distinct().Count());
        }
    }

    [Fact]
    public void Journal_ReproducesEveryAttraction_FromTheRecordedDrawsAlone()
    {
        var input = GenesisTestData.Input(seedValue: 424242, openPair: true);
        var draft = GenesisDraftBuilder.Build(input);
        var assembled = Assemble(input, draft);

        foreach (var seed in new[] { draft.Seed, assembled })
        {
            var celState = StateFor(input, seed);

            foreach (var dyad in seed.Dyads)
            {
                var draw = RecordedDraw(seed, dyad.A, dyad.B);

                // Recompute the formula from the recorded uniform, the seed's own agents, and the seed's own vector -
                // no second roll and no profile source beyond what the seed records.
                var chemistry = GenesisAttraction.Chemistry(input, celState, dyad.A, dyad.B, dyad.Vector);
                var marriage = Marriage(seed, dyad.A, dyad.B);
                var modifier = marriage is null ? 1m : GenesisAttraction.SpouseModifier(dyad.Vector);
                var spread = input.Engine.GenesisClickSpread * ((draw.Value * 2m) - 1m);
                var expected = decimal.Round(
                    Clamp(((GenesisAttraction.BaseAttraction(Agent(seed, dyad.A), Agent(seed, dyad.B)) + chemistry)
                        * modifier) + spread),
                    2,
                    MidpointRounding.ToEven);

                Assert.Equal(dyad.Vector["attraction"], expected);
            }
        }
    }

    [Fact]
    public void ReDerivingFromTheJournal_IsIdempotent_AndOrderIndependent()
    {
        var input = GenesisTestData.Input(seedValue: 777, openPair: true);
        var seed = Assemble(input, GenesisDraftBuilder.Build(input));

        // Re-derive in reverse key order: a keyed draw cannot depend on the derivation order.
        var reversed = seed.Dyads
            .OrderByDescending(dyad => GenesisAttraction.Purpose(dyad.A, dyad.B), StringComparer.Ordinal)
            .ToList();
        var rng = new GenesisRng(seed.SeedValue, seed.Draws);
        var celState = StateFor(input, seed);

        foreach (var dyad in reversed)
        {
            var chemistry = GenesisAttraction.Chemistry(input, celState, dyad.A, dyad.B, dyad.Vector);
            var value = GenesisAttraction.Derive(
                Agent(seed, dyad.A),
                Agent(seed, dyad.B),
                chemistry,
                input.Engine.GenesisClickSpread,
                rng,
                Marriage(seed, dyad.A, dyad.B),
                dyad.Vector);
            Assert.Equal(dyad.Vector["attraction"], value);
        }

        // The journal was the input, not an output: replay appended nothing and reordered nothing. (The in-memory list
        // order follows the call order, which the reversed walk changes; the recorded addresses and values do not.)
        Assert.Equal(seed.Draws.Count, rng.Draws.Count);
        Assert.Equal(Ordered(seed.Draws), Ordered(rng.Draws));

        // A legacy seed (no attraction records) is repaired on the next re-derivation, in a stable order.
        var legacy = seed with
        {
            Draws = seed.Draws
                .Where(draw => !string.Equals(draw.StreamName, GenesisAttraction.Stream, StringComparison.Ordinal))
                .ToList(),
        };
        var repairedRng = new GenesisRng(legacy.SeedValue, legacy.Draws);
        foreach (var dyad in legacy.Dyads)
        {
            _ = GenesisAttraction.Spread(input.Engine.GenesisClickSpread, repairedRng, dyad.A, dyad.B);
        }

        Assert.Equal(legacy.Dyads.Count, repairedRng.Draws.Count(draw =>
            string.Equals(draw.StreamName, GenesisAttraction.Stream, StringComparison.Ordinal)));
        Assert.Equal(
            Ordered(seed.Draws.Where(draw => string.Equals(draw.StreamName, GenesisAttraction.Stream, StringComparison.Ordinal)).ToList()),
            Ordered(repairedRng.Draws.Where(draw => string.Equals(draw.StreamName, GenesisAttraction.Stream, StringComparison.Ordinal)).ToList()));
    }

    /// <summary>
    /// The spread is the only seeded randomness in the value, and it is a function of the session seed and the directed
    /// pair alone: changing what the people are (their preset ranges) moves the attraction without touching the
    /// journal. That is what makes the recorded draw auditable on its own.
    /// </summary>
    [Fact]
    public void ProfileChange_MovesTheValue_ButNotTheRecordedDraw()
    {
        var baseline = GenesisTestData.Input(seedValue: 99, openPair: true);
        var hotter = GenesisTestData.Input(
            seedValue: 99,
            openPair: true,
            presets: WithAppeal(baselinePresets: GenesisTestData.Presets(), minimum: 80m, maximum: 100m));

        var first = Assemble(baseline, GenesisDraftBuilder.Build(baseline));
        var second = Assemble(hotter, GenesisDraftBuilder.Build(hotter));

        string[] DrawJson(GenesisSeed seed) => seed.Draws
            .Where(draw => string.Equals(draw.StreamName, GenesisAttraction.Stream, StringComparison.Ordinal))
            .Select(draw => JsonSerializer.Serialize(draw, DramaJson.Options))
            .ToArray();

        Assert.Equal(DrawJson(first), DrawJson(second));

        // The wife's appeal moved every direction that has her as the target, proving the profiles are not the draw.
        var moved = first.Dyads
            .Where(dyad => string.Equals(dyad.B, GenesisTestData.Becky, StringComparison.Ordinal))
            .Any(dyad => dyad.Vector["attraction"] != Dyad(second, dyad.A, dyad.B).Vector["attraction"]);
        Assert.True(moved, "raising the wife's appeal should move the directions aimed at her.");
    }

    /// <summary>
    /// The pre-journal build computed the spread as <c>Uniform(Draw(StreamSeed(seed, "genesis.attraction"), index))</c>
    /// with the index hashed from the directed pair key, and never recorded it. The journal now records that exact draw,
    /// so this test freezes the values: over 200 seeds the attraction derived from the recorded draw equals the value
    /// the old build produced. This is the before/after comparison (movement = 0).
    /// </summary>
    [Fact]
    public void RecordedDraw_KeepsThePreJournalValues_Across200Seeds()
    {
        var compared = 0;
        for (long seedValue = 1; seedValue <= 200; seedValue++)
        {
            var input = GenesisTestData.Input(seedValue: seedValue, openPair: true);
            var seed = Assemble(input, GenesisDraftBuilder.Build(input));
            var celState = StateFor(input, seed);

            foreach (var dyad in seed.Dyads)
            {
                var draw = RecordedDraw(seed, dyad.A, dyad.B);
                var legacyUniform = LegacyUniform(seedValue, dyad.A, dyad.B);
                Assert.Equal(legacyUniform, draw.Value);

                var chemistry = GenesisAttraction.Chemistry(input, celState, dyad.A, dyad.B, dyad.Vector);
                var marriage = Marriage(seed, dyad.A, dyad.B);
                var modifier = marriage is null ? 1m : GenesisAttraction.SpouseModifier(dyad.Vector);
                var legacySpread = input.Engine.GenesisClickSpread * ((legacyUniform * 2m) - 1m);
                var legacyAttraction = decimal.Round(
                    Clamp(((GenesisAttraction.BaseAttraction(Agent(seed, dyad.A), Agent(seed, dyad.B)) + chemistry)
                        * modifier) + legacySpread),
                    2,
                    MidpointRounding.ToEven);

                Assert.Equal(legacyAttraction, dyad.Vector["attraction"]);
                compared++;
            }

            if (seedValue is 1 or 7 or 42 or 200)
            {
                var sample = RecordedDraw(seed, GenesisTestData.Becky, GenesisTestData.Dean);
                _output.WriteLine(
                    $"seed {seedValue}: becky->dean uniform={sample.Value:0.#################} "
                    + $"index={sample.Index} attraction={Dyad(seed, GenesisTestData.Becky, GenesisTestData.Dean).Vector["attraction"]:0.##}");
            }
        }

        _output.WriteLine($"compared {compared} directed dyads over 200 seeds: recorded draw == pre-journal derivation for every one.");
    }

    /// <summary>
    /// A dyad section re-roll rebuilds the dyads on the section's own seeded reroll stream. The merged seed must carry
    /// the redraft's attraction draws, not the previous draft's records, or the journal would name the pair while holding
    /// a value the merged attraction never used. (Which seed base produced the redraft is the marker draw's job; the
    /// draw value itself is now recorded.)
    /// </summary>
    [Fact]
    public void DyadReroll_ReplacesTheJournaledSpreadWithTheRedraftsDraws()
    {
        var input = GenesisTestData.Input(seedValue: 42, openPair: true);
        var current = GenesisDraftBuilder.Build(input).Seed;
        var rerollSeed = GenesisSectionReroll.RerollSeedValue(
            current.SeedValue,
            GenesisReviewSection.Dyads,
            GenesisSectionReroll.FirstAttempt);
        var redraft = GenesisDraftBuilder.Build(input with { SeedValue = rerollSeed }).Seed;
        var merged = GenesisSectionReroll.Apply(
            input,
            current,
            redraft,
            GenesisReviewSection.Dyads,
            GenesisSectionReroll.FirstAttempt);

        Assert.Equal(merged.Dyads.Count, merged.Draws.Count(draw =>
            string.Equals(draw.StreamName, GenesisAttraction.Stream, StringComparison.Ordinal)));

        foreach (var dyad in merged.Dyads)
        {
            var purpose = GenesisAttraction.Purpose(dyad.A, dyad.B);
            var mergedDraw = Assert.Single(
                merged.Draws,
                draw => string.Equals(draw.StreamName, GenesisAttraction.Stream, StringComparison.Ordinal)
                    && string.Equals(draw.Purpose, purpose, StringComparison.Ordinal));
            var redraftDraw = Assert.Single(
                redraft.Draws,
                draw => string.Equals(draw.StreamName, GenesisAttraction.Stream, StringComparison.Ordinal)
                    && string.Equals(draw.Purpose, purpose, StringComparison.Ordinal));
            Assert.Equal(redraftDraw, mergedDraw);

            // The merged value is the redraft's value, and the recorded uniform is the spread that produced it.
            Assert.Equal(Dyad(redraft, dyad.A, dyad.B).Vector["attraction"], dyad.Vector["attraction"]);
            Assert.InRange(
                input.Engine.GenesisClickSpread * ((mergedDraw.Value * 2m) - 1m),
                -input.Engine.GenesisClickSpread,
                input.Engine.GenesisClickSpread);
        }

        Assert.Single(
            merged.Draws,
            draw => string.Equals(
                draw.StreamName,
                GenesisSectionReroll.StreamName(GenesisReviewSection.Dyads),
                StringComparison.Ordinal));
    }

    private static GenesisSeed Assemble(GenesisInput input, GenesisDraft draft)
    {
        var proposal = new GenesisProposal(
            [new GenesisProposalOrigin(
                GenesisTestData.Becky,
                GenesisTestData.Dean,
                GenesisTestData.OriginPreset,
                "They know each other from the party.")],
            [],
            [],
            new GenesisProposalArrangement("none", "The couple arrives with no arrangement."),
            "A quiet evening at the party.");
        return GenesisSeedAssembler.Apply(input, draft, proposal, ["call-1"]);
    }

    private static SortedDictionary<string, CharacterPreset> WithAppeal(
        SortedDictionary<string, CharacterPreset> baselinePresets,
        decimal minimum,
        decimal maximum)
    {
        var presets = new SortedDictionary<string, CharacterPreset>(baselinePresets, StringComparer.Ordinal);
        var wife = presets[GenesisTestData.WifePreset];
        var ranges = wife.Ranges
            .Select(range => string.Equals(range.Path, "appeal", StringComparison.Ordinal)
                ? new DimensionRange("appeal", minimum, maximum)
                : range)
            .ToList();
        presets[GenesisTestData.WifePreset] = wife with { Ranges = ranges };
        return presets;
    }

    /// <summary>The pre-journal spread derivation, written out independently of <see cref="GenesisAttraction.Spread"/>.</summary>
    private static decimal LegacyUniform(long seedValue, string a, string b)
    {
        var index = (long)(RandomStreams.Fnv1a64(
            GenesisAttraction.Stream + "|" + GenesisCollections.DirectedKey(a, b)) & 0x7FFFFFFFUL);
        return RandomStreams.Uniform(RandomStreams.Draw(
            RandomStreams.StreamSeed(unchecked((ulong)seedValue), GenesisAttraction.Stream),
            index));
    }

    private static GenesisCelState StateFor(GenesisInput input, GenesisSeed seed)
    {
        var celState = new GenesisCelState(input.Setup, input.Session);
        foreach (var agent in seed.Agents)
        {
            celState.Agents[agent.AgentId] = agent;
        }

        foreach (var dyad in seed.Dyads)
        {
            celState.Dyads[GenesisCollections.DirectedKey(dyad.A, dyad.B)] = dyad;
        }

        foreach (var couple in seed.Couples)
        {
            celState.Couples[GenesisCollections.OrderedKey(couple.A, couple.B)] = couple;
        }

        return celState;
    }

    private static RngDraw RecordedDraw(GenesisSeed seed, string a, string b)
        => Assert.Single(
            seed.Draws,
            draw => string.Equals(draw.StreamName, GenesisAttraction.Stream, StringComparison.Ordinal)
                && string.Equals(draw.Purpose, GenesisAttraction.Purpose(a, b), StringComparison.Ordinal));

    /// <summary>The journal compared by recorded address, not by the order the calls happened in.</summary>
    private static List<RngDraw> Ordered(IReadOnlyList<RngDraw> draws)
        => draws
            .OrderBy(draw => draw.StreamName, StringComparer.Ordinal)
            .ThenBy(draw => draw.Index)
            .ThenBy(draw => draw.Purpose, StringComparer.Ordinal)
            .ToList();

    private static AgentSeed Agent(GenesisSeed seed, string agentId)
        => seed.Agents.Single(agent => string.Equals(agent.AgentId, agentId, StringComparison.Ordinal));

    private static DyadSeed Dyad(GenesisSeed seed, string a, string b)
        => seed.Dyads.Single(dyad => string.Equals(dyad.A, a, StringComparison.Ordinal)
            && string.Equals(dyad.B, b, StringComparison.Ordinal));

    private static CoupleSeed? Marriage(GenesisSeed seed, string a, string b)
    {
        var key = GenesisCollections.OrderedKey(a, b);
        foreach (var couple in seed.Couples)
        {
            if (string.Equals(GenesisCollections.OrderedKey(couple.A, couple.B), key, StringComparison.Ordinal))
            {
                return couple;
            }
        }

        return null;
    }

    private static decimal Clamp(decimal value)
    {
        if (value < 0m)
        {
            return 0m;
        }

        return value > 100m ? 100m : value;
    }
}
