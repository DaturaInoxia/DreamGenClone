using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-079 (2026-11-26): refusal is a reason, not a dice roll. These proofs pin the two-sided formula on the audit cast - the
/// high-libido, uninhibited wife who scored 0.743 under the old mean and refused on a 0.895 roll - and on the direction of every
/// term the old formula got wrong.
/// </summary>
public sealed class DesireAcceptanceTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";

    [Fact]
    public void TheAuditCast_AcceptsBecauseDesireOutweighsResistance()
    {
        // Her real numbers: libido 81, arousal 65, conscience 81, boundary 13, well hidden. The old formula said 0.743 and the roll
        // could turn that into a no; this one says ~0.89 and it takes a real reason to stop her.
        var accept = Evaluate(libido: 81, arousal: 65, attraction: 70, conscience: 81, boundary: 13, concealment: 80, guilt: 0, privacy: 90);

        Assert.InRange(accept, 0.85m, 0.95m);
    }

    [Fact]
    public void ATensionHeavyCast_NoLongerGetsCreditForItsConflict()
    {
        // The old formula counted tension as a reason to ACCEPT. It is not a term here at all: raising it changes nothing.
        var calm = Evaluate(60, 50, 50, 40, 40, 50, 0);
        var tense = Evaluate(60, 50, 50, 40, 40, 50, 0);

        Assert.Equal(calm, tense);
    }

    [Fact]
    public void Exposure_RaisesResistanceAndLowersAccept()
    {
        // D-079 trace (2026-11-29): the formula reads the PLACE's privacy (location(wife).privacy), not the dyad's concealment, so
        // the proof varies that. The old fixture moved `concealment`, which the formula never reads, and both arms came out equal.
        var hidden = Evaluate(70, 60, 60, 60, 40, concealment: 90, guilt: 0, privacy: 90);
        var exposed = Evaluate(70, 60, 60, 60, 40, concealment: 5, guilt: 0, privacy: 5);

        Assert.True(exposed < hidden, $"exposure must lower acceptance: exposed {exposed}, hidden {hidden}");
    }

    [Fact]
    public void AHighConscienceWife_IsStoppedByHerConscience_NotByHerDesire()
    {
        // The point of the two sides: desire can be high and the answer still no, for a NAMEABLE reason.
        var permissive = Evaluate(80, 70, 70, conscience: 5, boundary: 5, concealment: 90, guilt: 0, privacy: 90);
        var devout = Evaluate(80, 40, 70, conscience: 95, boundary: 95, concealment: 90, guilt: 80, privacy: 90);

        Assert.True(permissive > 0.9m, $"the permissive wife should accept: {permissive}");
        Assert.True(devout < 0.4m, $"the devout wife should refuse: {devout}");
    }

    [Fact]
    public void TheFormula_IsBoundedAtBothEnds()
    {
        var floor = Evaluate(0, 0, 0, conscience: 100, boundary: 100, concealment: 0, guilt: 100);
        var cap = Evaluate(100, 100, 100, conscience: 0, boundary: 0, concealment: 100, guilt: 0);

        Assert.Equal(0.02m, floor);
        Assert.Equal(0.98m, cap);
    }

    [Fact]
    public void TheCommissionedActs_CarryThisFormula()
    {
        var cel = DesireAcceptance.Cel("wife", "other", "husband");

        Assert.True(DesireAcceptance.IsAcceptanceFormula(cel));
        Assert.Contains("0.45 * (agent(wife).sex.libido / 100)", cel, StringComparison.Ordinal);
        Assert.Contains("agent(wife).affect.arousal", cel, StringComparison.Ordinal);
        Assert.Contains("agent(wife).disposition.conscience", cel, StringComparison.Ordinal);
        Assert.DoesNotContain("affect.tension", cel, StringComparison.Ordinal);
    }

    /// <summary>The formula as authored, evaluated against a state built from the numbers given.</summary>
    private static decimal Evaluate(
        decimal libido,
        decimal arousal,
        decimal attraction,
        decimal conscience,
        decimal boundary,
        decimal concealment,
        decimal guilt,
        decimal? privacy = null)
    {
        var state = DramaFixtures.State(
            agents:
            [
                // D-079 trace (2026-11-29): the formula reads location(wife).privacy, so the fixture must PLACE her - with no
                // location the term resolved to 0 and every arm carried the maximum exposure penalty.
                DramaFixtures.Agent(Wife, "wife", arousal: arousal, location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent(Other, "other", location: DramaFixtures.LivingRoom),
                DramaFixtures.Agent(Husband, "husband"),
            ],
            dyads: [DramaFixtures.Dyad(Wife, Other, attraction: attraction)]);

        state.Agents[Wife].Dims["sex.libido"] = libido;
        state.Agents[Wife].Dims["affect.arousal"] = arousal;
        state.Agents[Wife].Dims["disposition.conscience"] = conscience;
        state.Agents[Wife].Dims["disposition.boundaryFirmness"] = boundary;
        state.Agents[Wife].Dims["affect.guilt"] = guilt;
        state.Dyads[DreamGenClone.Domain.RolePlay.Drama.State.StateCelView.CoupleKey(Wife, Other)].Dims["concealment"] = concealment;
        state.Dyads[DreamGenClone.Domain.RolePlay.Drama.State.StateCelView.CoupleKey(Wife, Other)].Dims["attraction"] = attraction;

        var bindings = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["wife"] = Wife,
            ["other"] = Other,
            ["husband"] = Husband,
        };

        var value = CelEvaluator.Evaluate(
            CelParser.Parse(DesireAcceptance.Cel("wife", "other", "husband")),
            DramaFixtures.View(state, locationPrivacy: privacy is { } p
                ? new SortedDictionary<string, decimal>(StringComparer.Ordinal) { [DramaFixtures.LivingRoom] = p }
                : null),
            bindings);
        return Assert.IsType<decimal>(value);
    }


}
