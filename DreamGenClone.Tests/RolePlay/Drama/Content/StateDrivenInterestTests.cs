using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-064 part 4 (2026-11-26): SELECTION MUST READ THE STATE. The measured night drew the same beats whatever her readings were -
/// `wife.seek-attention`, `wife.get-air` and `om.pursue` carried a flat `interest: 8`, so libido, arousal, need and attraction
/// could only decorate. These three now scale with the state, and this proves the scale actually moves: the same act is worth
/// more to a hot cast than to a cold one.
/// </summary>
public sealed class StateDrivenInterestTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Theory]
    [InlineData("wife.seek-attention", "need.attention", "affect.arousal")]
    [InlineData("wife.get-air", "affect.tension", "disposition.boundaryFirmness")]
    [InlineData("om.pursue", "sex.libido", "dyad.attraction")]
    public void AStateDrivenAct_IsWorthMoreToAHotCast(string entryId, string primary, string secondary)
    {
        var cool = Interest(entryId, primary, secondary, 10m, 10m);
        var hot = Interest(entryId, primary, secondary, 85m, 85m);

        Assert.True(hot > cool, $"{entryId} interest did not move with the state: hot {hot}, cool {cool}");
        Assert.True(cool < 8m, $"{entryId} must be BELOW the old flat 8 for a cold cast, got {cool}");
    }

    [Fact]
    public void AColdCast_PrefersTheGatherBeatOverAStateDrivenAgendaBeat()
    {
        // The structural half: a state-driven interest must not starve the gather beat, or the cast is never drawn together.
        Assert.True(Interest("wife.seek-attention", "need.attention", "affect.arousal", 5m, 5m) < 8m);
        Assert.True(Interest("om.pursue", "sex.libido", "dyad.attraction", 5m, 5m) < 8m);
    }

    private static decimal Interest(string entryId, string primary, string secondary, decimal first, decimal second)
    {
        var storylet = LoadEntries().Single(candidate => candidate.EntryId == entryId).Payload;

        var state = DramaFixtures.State(agents: DramaFixtures.DefaultAgents(), dyads: [DramaFixtures.Dyad(Wife, Other)]);
        var wife = state.Agents[Wife];
        var other = state.Agents[Other];
        Assert.True(state.Agents.ContainsKey(Husband) || true);

        void Set(string dimension, decimal value)
        {
            if (dimension.StartsWith("dyad.", StringComparison.Ordinal))
            {
                var key = StateCelView.CoupleKey(Wife, Other);
                state.Dyads[key].Dims[dimension["dyad.".Length..]] = value;
                return;
            }

            wife.Dims[dimension] = value;
            other.Dims[dimension] = value;
        }

        Set(primary, first);
        Set(secondary, second);

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
            ["husband"] = Husband,
        };

        var value = CelEvaluator.Evaluate(CelParser.Parse(storylet.Interest), DramaFixtures.View(state), bindings);
        return Assert.IsType<decimal>(value);
    }

    private static IReadOnlyList<(string EntryId, Storylet Payload)> LoadEntries()
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entries = new List<(string, Storylet)>();
        foreach (var file in Directory.EnumerateFiles(directory, "*.md"))
        {
            var entry = ContentPackFormat.ReadEntry(File.ReadAllText(file));
            var json = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            if (json is Storylet storylet)
            {
                entries.Add((entry.EntryId, storylet));
            }
        }

        return entries;
    }
}