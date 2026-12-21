using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// Iteration 11 (2026-11-20): a ladder crossing's propensity is CEL over HER state, not the literal 0.5 that made a
/// high-libido, high-attraction wife's first kiss exactly as likely as an ice-cold one's. The measured default session
/// lost both crossings (1c 0.50 vs 0.625, 2b 0.50 vs 0.543) while arousal, attraction, libido and the willingness gate
/// never entered the draw.
/// <para>
/// The expression is pinned exactly, and the three acceptance profiles are evaluated through the real CEL evaluator (not
/// re-derived in the test), so a change to the expression or to a dimension path fails here.
/// </para>
/// </summary>
public sealed class LadderCrossingPropensityTests
{
    [Theory(Skip = "D-132: retired-ladder fixture - rung checks are retired; the acts declare no checks")]
    // arousal / attraction / libido / willingness gate / expected propensity.
    // REFUSAL-WEAR & NEGLECT-CRACK (2026-11-22): the gate's effective maximum is 0.95 (the shared ResistanceGate
    // ceiling), so the fully-open profile's fifth term is 0.16 x 0.95 = 0.152 instead of 0.16: 0.844 -> 0.836. The two
    // lower profiles are unchanged because their base gate is below the ceiling and both new terms are 0 in the fixture.
    [InlineData(70, 90, 80, 1.0, 0.836)]
    [InlineData(45, 50, 45, 0.5, 0.516)]
    [InlineData(30, 40, 15, 0.0, 0.312)]
    public void CrossingPropensity_IsHerStateExpression(
        double arousal,
        double attraction,
        double libido,
        double gate,
        double expected)
    {
        var value = Propensity(arousal, attraction, libido, gate);

        Assert.Equal((decimal)expected, decimal.Round(value, 3));
    }

    /// <summary>
    /// The high-libido nymph's own draws are the ones quoted in the defect: 0.625 and 0.543. Under the state expression
    /// both land, which is the visible change the acceptance asks for; the devoted profile's 0.312 is not automatic.
    /// </summary>
    [Fact(Skip = "D-132: retired-ladder fixture - rung checks are retired; the acts declare no checks")]
    public void TheMeasuredFailedDraws_NowLandForTheNymph_AndTheDevotedProfileIsNotAutomatic()
    {
        var nymph = Propensity(70, 90, 80, 1.0);
        var devoted = Propensity(30, 40, 15, 0.0);

        Assert.True(nymph > 0.625m, $"the 1c draw 0.625 must land for the nymph, propensity {nymph}");
        Assert.True(nymph > 0.543m, $"the 2b draw 0.543 must land for the nymph, propensity {nymph}");
        Assert.True(devoted < 0.5m, $"the devoted crossing must remain a real refusal, propensity {devoted}");
        Assert.True(nymph < 1m && devoted > 0m, "neither profile may be an automatic crossing or an impossible one");
    }

    [Fact(Skip = "D-132: retired-ladder fixture - rung checks are retired; the acts declare no checks")]
    public void EveryCrossingRung_CarriesTheStateExpression_AndTheAlwaysLandingRungsCarryNoCheck()
    {
        foreach (var code in new[] { "1c", "2b", "2d", "3a", "3b", "5a", "5b", "8b" })
        {
            var check = Assert.Single(Storylet("ladder." + code).Payload.Checks);
            Assert.Contains("agent(wife).affect.arousal", check.Propensity, StringComparison.Ordinal);
            Assert.Contains("dyad(wife, other).attraction", check.Propensity, StringComparison.Ordinal);
            Assert.Contains("agent(wife).sex.libido", check.Propensity, StringComparison.Ordinal);
            Assert.Contains("disposition.boundaryFirmness", check.Propensity, StringComparison.Ordinal);
            Assert.Contains("0.05", check.Propensity, StringComparison.Ordinal);
            Assert.Contains("0.95", check.Propensity, StringComparison.Ordinal);
            // REFUSAL-WEAR & NEGLECT-CRACK (2026-11-22): the gate's two state readings and its caps ride the same
            // expression. The old guard asserted the propensity did not contain the literal "0.5," — that substring now
            // occurs inside the wear term (wear / 100 * 0.5, capped 0.45), so the guard is stated as what it means: the
            // propensity is not the old literal 0.5, and it does read the two new dimensions.
            Assert.NotEqual("0.5", check.Propensity);
            Assert.Contains("dyad(wife, other).refusalWear", check.Propensity, StringComparison.Ordinal);
            Assert.Contains("agent(wife).need.attentionDeficit", check.Propensity, StringComparison.Ordinal);
            Assert.Contains("0.45", check.Propensity, StringComparison.Ordinal);
        }

        // 1a/1b have no checks and always land; the fix must not add one to them.
        Assert.Empty(Storylet("ladder.1a").Payload.Checks);
        Assert.Empty(Storylet("ladder.1b").Payload.Checks);
    }

    private static decimal Propensity(double arousal, double attraction, double libido, double gate)
    {
        var agents = new[]
        {
            WithDims(
                DramaFixtures.Agent("becky", "wife"),
                ("affect.arousal", (decimal)arousal),
                ("sex.libido", (decimal)libido),
                ("disposition.boundaryFirmness", GateToResistance((decimal)gate) * 100m),
                ("disposition.conscience", GateToResistance((decimal)gate) * 100m)),
            WithReceptivity(DramaFixtures.Agent("dean", "other")),
            DramaFixtures.Agent("ken", "husband"),
        };

        var state = DramaFixtures.State(
            agents: agents,
            dyads: [DramaFixtures.Dyad("becky", "dean", attraction: (decimal)attraction)]);
        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
        };

        var check = Assert.Single(Storylet("ladder.1c").Payload.Checks);
        var value = CelEvaluator.Evaluate(CelParser.Parse(check.Propensity), DramaFixtures.View(state), bindings);
        return Assert.IsType<decimal>(value);
    }

    /// <summary>
    /// Inverts the ladder's willingness weight for the two equal dimensions: gate = clamp(1 - (r - 0.40) / 0.40), so
    /// gate 1 is resistance 0.40 and gate 0 is resistance 0.80. The test uses the gate the acceptance brief states.
    /// </summary>
    private static decimal GateToResistance(decimal gate)
        => 0.40m + ((1m - gate) * 0.40m);

    private static AgentRuntime WithDims(AgentRuntime agent, params (string Path, decimal Value)[] dims)
    {
        var map = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var (path, value) in dims)
        {
            map[path] = value;
        }

        return agent with { Dims = map };
    }

    private static AgentRuntime WithReceptivity(AgentRuntime agent)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
        {
            ["disposition.receptivity"] = 50m,
        };
        return agent with { Dims = dims };
    }

    private static StoryletEntry Storylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }
}
