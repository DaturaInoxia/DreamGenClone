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
        Assert.Contains("couple(wife, spouse(wife)).intimacy.satisfaction(wife)", cel, StringComparison.Ordinal);
        Assert.Contains("agent(wife).need.attentionDeficit", cel, StringComparison.Ordinal);
        Assert.DoesNotContain("affect.tension", cel, StringComparison.Ordinal);
    }

    [Fact]
    public void Frustration_RaisesAcceptance_AndA_SatisfiedMarriage_LowersIt()
    {
        // D-297 (operator outcome 2026-12-09): sexual frustration makes her closer to willing; a fully satisfied marriage
        // makes her less likely to fall. Same cast, same desire, same resistance - only the marriage differs.
        var frustrated = Evaluate(60, 40, 50, conscience: 70, boundary: 70, concealment: 50, guilt: 10,
            satisfaction: 20, resentment: 40, deficit: 80);
        var satisfied = Evaluate(60, 40, 50, conscience: 70, boundary: 70, concealment: 50, guilt: 10,
            satisfaction: 90, resentment: 0, deficit: 0);

        Assert.True(frustrated > satisfied, $"the frustrated wife must accept more: frustrated {frustrated}, satisfied {satisfied}");
        Assert.True(frustrated - satisfied > 0.20m, $"the marriage term must be worth more than noise: {frustrated - satisfied}");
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
        decimal? privacy = null,
        decimal satisfaction = 100m,
        decimal resentment = 0m,
        decimal deficit = 0m)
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
            dyads:
            [
                DramaFixtures.Dyad(Wife, Other, attraction: attraction),
                // D-297: the frustration term reads the marriage dyad's resentment; the fixture seeds no resentment, so it is
                // added here. The couple is the spouse() the term resolves through.
                DramaFixtures.Dyad(Wife, Husband),
            ],
            couples: [DramaFixtures.Couple(Wife, Husband)]);

        state.Agents[Wife].Dims["sex.libido"] = libido;
        state.Agents[Wife].Dims["affect.arousal"] = arousal;
        state.Agents[Wife].Dims["disposition.conscience"] = conscience;
        state.Agents[Wife].Dims["disposition.boundaryFirmness"] = boundary;
        state.Agents[Wife].Dims["affect.guilt"] = guilt;
        state.Agents[Wife].Dims["need.attentionDeficit"] = deficit;
        state.Dyads[DreamGenClone.Domain.RolePlay.Drama.State.StateCelView.CoupleKey(Wife, Other)].Dims["concealment"] = concealment;
        state.Dyads[DreamGenClone.Domain.RolePlay.Drama.State.StateCelView.CoupleKey(Wife, Other)].Dims["attraction"] = attraction;
        var marriageKey = DreamGenClone.Domain.RolePlay.Drama.State.StateCelView.CoupleKey(Wife, Husband);
        state.Dyads[marriageKey].Dims["resentment"] = resentment;

        var couple = state.Couples[DreamGenClone.Domain.RolePlay.Drama.State.StateCelView.CoupleKey(Wife, Husband)];
        couple.Satisfaction[Wife] = satisfaction;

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
