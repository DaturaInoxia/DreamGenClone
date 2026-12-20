using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-446 (operator ruling, 2026-12-18): the engine-side target response to an advance. The verdict is read from the
/// target's own state (never a check draw, never prose), the four bands are the operator's, and the gate treats a later
/// refusal as a real answer.
/// </summary>
public sealed class AdvanceResponseTests
{
    private const string Wife = "becky";
    private const string Other = "dean";

    [Fact]
    public void VerdictBands_AreTheOperatorFloors_WithTheBandShiftForHigherActs()
    {
        Assert.Equal(AdvanceResponse.Accept, AdvanceResponse.VerdictForScore(0.55m));
        Assert.Equal(AdvanceResponse.Compromise, AdvanceResponse.VerdictForScore(0.54m));
        Assert.Equal(AdvanceResponse.Compromise, AdvanceResponse.VerdictForScore(0.35m));
        Assert.Equal(AdvanceResponse.Defer, AdvanceResponse.VerdictForScore(0.34m));
        Assert.Equal(AdvanceResponse.Defer, AdvanceResponse.VerdictForScore(0.20m));
        Assert.Equal(AdvanceResponse.Refuse, AdvanceResponse.VerdictForScore(0.19m));

        // Band 2 shifts all three floors by BandStep (0.15), so a band-1 compromise is not a band-2 accept.
        Assert.Equal(AdvanceResponse.Accept, AdvanceResponse.VerdictForScore(0.70m, band: 2));
        Assert.Equal(AdvanceResponse.Compromise, AdvanceResponse.VerdictForScore(0.69m, band: 2));
        Assert.Equal(AdvanceResponse.Compromise, AdvanceResponse.VerdictForScore(0.50m, band: 2));
        Assert.Equal(AdvanceResponse.Defer, AdvanceResponse.VerdictForScore(0.49m, band: 2));
        Assert.Equal(AdvanceResponse.Defer, AdvanceResponse.VerdictForScore(0.35m, band: 2));
        Assert.Equal(AdvanceResponse.Refuse, AdvanceResponse.VerdictForScore(0.34m, band: 2));
    }

    [Fact]
    public void Willingness_RisesWithTheTargetsState()
    {
        var willing = View(HighWillingOther(), privacy: 20m);
        var unwilling = View(LowWillingOther(), privacy: 20m);

        var willingScore = AdvanceResponse.Willingness(willing, Other, Wife, "other");
        var unwillingScore = AdvanceResponse.Willingness(unwilling, Other, Wife, "other");

        Assert.True(willingScore > unwillingScore);
        Assert.Equal(AdvanceResponse.Accept, AdvanceResponse.VerdictForScore(willingScore));
        Assert.Equal(AdvanceResponse.Refuse, AdvanceResponse.VerdictForScore(unwillingScore));
    }

    [Fact]
    public void FormalAdvance_OtherInitiates_TheWifesStateDecides()
    {
        var view = View(DramaFixtures.Agent(Wife, "wife"));

        var decision = AdvanceResponse.Resolve(Formal("test.formal.other", "other"), Bindings(), view);

        Assert.NotNull(decision);
        Assert.Equal("other", decision!.InitiatorRole);
        Assert.Equal("wife", decision.TargetRole);
        Assert.Equal(AdvanceResponse.Accept, decision.Verdict);
        Assert.Contains(decision.Effects, effect => effect.Contains("verdict: 'accept'", StringComparison.Ordinal));
        Assert.Contains(decision.Effects, effect => effect.Contains("desire-spoken", StringComparison.Ordinal));
        Assert.DoesNotContain(decision.Effects, effect => effect.Contains("advance-refused", StringComparison.Ordinal));
    }

    [Fact]
    public void FormalAdvance_WifeInitiates_TheOtherMansStateDecides()
    {
        var view = View(DramaFixtures.Agent(Other, "other"));

        var decision = AdvanceResponse.Resolve(Formal("test.formal.wife", "wife"), Bindings(), view);

        Assert.NotNull(decision);
        Assert.Equal("wife", decision!.InitiatorRole);
        Assert.Equal("other", decision.TargetRole);
        Assert.Equal(AdvanceResponse.Accept, decision.Verdict);
        Assert.Contains(decision.Effects, effect => effect.Contains("advance-answered", StringComparison.Ordinal));
        Assert.Contains(decision.MustInclude, clause => clause.Contains("YES", StringComparison.Ordinal));
    }

    [Fact]
    public void FormalAdvance_Refusal_WritesARefusalAndNoAcceptance()
    {
        var view = View(LowWillingOther(), privacy: 0m);

        var decision = AdvanceResponse.Resolve(Formal("test.formal", "wife"), Bindings(), view);

        Assert.NotNull(decision);
        Assert.Equal(AdvanceResponse.Refuse, decision!.Verdict);
        Assert.Contains(decision.Effects, effect => effect.Contains("verdict: 'refuse'", StringComparison.Ordinal));
        Assert.Contains(decision.Effects, effect => effect.Contains("advance-refused", StringComparison.Ordinal)
            && effect.Contains("beat: 'agenda:pursue:approach'", StringComparison.Ordinal));
        Assert.DoesNotContain(decision.Effects, effect => effect.Contains("desire-spoken", StringComparison.Ordinal));
        Assert.Contains(decision.MustInclude, clause => clause.Contains("refuses", StringComparison.Ordinal));
        Assert.Contains(decision.MustNot, clause => clause.Contains("encounter opening", StringComparison.Ordinal));
    }

    [Fact]
    public void DisplayAdvance_TakenAndRefused_WriteTheOtherMansAnswer()
    {
        var accepting = View(DramaFixtures.Agent(Other, "other"));
        var taken = AdvanceResponse.Resolve(Display("display.test"), Bindings(), accepting);
        Assert.NotNull(taken);
        Assert.Equal(AdvanceResponse.Display, taken!.Kind);
        Assert.Equal(AdvanceResponse.Accept, taken.Verdict);
        Assert.Contains(taken.Effects, effect => effect.Contains("display-answered", StringComparison.Ordinal)
            && effect.Contains("what: 'kneel'", StringComparison.Ordinal)
            && effect.Contains("how: 'taken'", StringComparison.Ordinal));

        var refusing = View(LowWillingOther(), privacy: 0m);
        var refused = AdvanceResponse.Resolve(Display("display.test"), Bindings(), refusing);
        Assert.NotNull(refused);
        Assert.Equal(AdvanceResponse.Refuse, refused!.Verdict);
        Assert.Contains(refused.Effects, effect => effect.Contains("display-answered", StringComparison.Ordinal)
            && effect.Contains("how: 'refused'", StringComparison.Ordinal));
        Assert.Contains(refused.Effects, effect => effect.Contains("advance-refused", StringComparison.Ordinal));
    }

    [Fact]
    public void Compromise_WritesTheCompromiseVerdict_WithoutAcceptanceOrRefusalFacts()
    {
        var view = View(CompromiseOther(), privacy: 20m, trust: 60m);

        var decision = AdvanceResponse.Resolve(Formal("test.formal", "wife"), Bindings(), view);

        Assert.NotNull(decision);
        Assert.Equal(AdvanceResponse.Compromise, decision!.Verdict);
        Assert.Contains(decision.Effects, effect => effect.Contains("verdict: 'compromise'", StringComparison.Ordinal));
        Assert.DoesNotContain(decision.Effects, effect => effect.Contains("desire-spoken", StringComparison.Ordinal));
        Assert.DoesNotContain(decision.Effects, effect => effect.Contains("advance-refused", StringComparison.Ordinal));
        Assert.Contains(decision.MustInclude, clause => clause.Contains("lesser act", StringComparison.Ordinal));
    }

    [Fact]
    public void Defer_WritesAnAppointment_NotAnImmediateAct()
    {
        var view = View(DeferOther(), privacy: 20m, trust: 20m);

        var decision = AdvanceResponse.Resolve(Formal("test.formal", "wife"), Bindings(), view);

        Assert.NotNull(decision);
        Assert.Equal(AdvanceResponse.Defer, decision!.Verdict);
        Assert.Equal(360, decision.AppointmentMinute);
        Assert.Contains(decision.Effects, effect => effect.Contains("secret-meeting", StringComparison.Ordinal)
            && effect.Contains("atMinute: 360", StringComparison.Ordinal));
        Assert.DoesNotContain(decision.Effects, effect => effect.Contains("intimacy-step", StringComparison.Ordinal));
        Assert.Contains(decision.MustInclude, clause => clause.Contains("defers", StringComparison.Ordinal));
    }

    [Fact]
    public void Gate_AcceptsAnEngineAcceptOrCompromise_AndRefusesRefuseOrDefer()
    {
        foreach (var verdict in new[] { AdvanceResponse.Accept, AdvanceResponse.Compromise })
        {
            var facts = new[] { Answer(verdict: verdict) };
            Assert.Null(AcceptedAdvanceGate.Fail(facts, Wife, Other, BandAct("2a").Payload));
        }

        foreach (var verdict in new[] { AdvanceResponse.Refuse, AdvanceResponse.Defer })
        {
            var facts = new[] { Answer(verdict: verdict) };
            Assert.Equal(AcceptedAdvanceGate.NoAcceptedAdvance,
                AcceptedAdvanceGate.Fail(facts, Wife, Other, BandAct("2a").Payload));
        }
    }

    [Fact]
    public void Gate_ALaterRefusalOverridesAnOlderLegacyFormalPair()
    {
        var accepted = DramaFixtures.MakeFact("f1", "asked", 1, ("a", Other), ("b", Wife));
        var desire = DramaFixtures.MakeFact("f2", "desire-spoken", 1, ("a", Wife), ("b", Other));
        var refused = Answer(verdict: AdvanceResponse.Refuse, stepIndex: 2);
        var facts = new[] { accepted, desire, refused };

        Assert.Equal(AcceptedAdvanceGate.NoAcceptedAdvance,
            AcceptedAdvanceGate.Fail(facts, Wife, Other, BandAct("2a").Payload));
    }

    [Fact]
    public void Gate_AnImmediateBandOneOfferNeedsTheTargetsAccept()
    {
        var accepting = View(DramaFixtures.Agent(Other, "other"));
        Assert.Null(AcceptedAdvanceGate.Fail([], Wife, Other, BandAct("1c").Payload, accepting));

        var deferring = View(DeferOther(), privacy: 20m, trust: 20m);
        Assert.Equal(AcceptedAdvanceGate.ResponseFailurePrefix + AdvanceResponse.Defer,
            AcceptedAdvanceGate.Fail([], Wife, Other, BandAct("1c").Payload, deferring));

        var refusing = View(LowWillingOther(), privacy: 0m);
        Assert.Equal(AcceptedAdvanceGate.ResponseFailurePrefix + AdvanceResponse.Refuse,
            AcceptedAdvanceGate.Fail([], Wife, Other, BandAct("1c").Payload, refusing));
    }

    [Fact]
    public void PendingCompromise_LastsUntilAnActLandsAndIsConsumedByALaterAnswer()
    {
        var compromise = Answer(AdvanceResponse.Compromise, stepIndex: 2);
        Assert.True(AdvanceResponse.HasPendingCompromise([compromise], Wife, Other));

        var act = DramaFixtures.MakeFact("f1", "intimacy-step", 2, ("a", Wife), ("b", Other), ("code", "2a")) with { StepIndex = 3 };
        Assert.False(AdvanceResponse.HasPendingCompromise([compromise, act], Wife, Other));

        var accept = Answer(AdvanceResponse.Accept, stepIndex: 3);
        Assert.False(AdvanceResponse.HasPendingCompromise([compromise, accept], Wife, Other));
    }

    [Fact]
    public void DisplayAccept_DoesNotRequireAnOutLoudAcknowledgment()
    {
        var taken = AdvanceResponse.Resolve(Display("display.test"), Bindings(), View(DramaFixtures.Agent(Other, "other")));

        Assert.NotNull(taken);
        Assert.Equal(AdvanceResponse.Accept, taken!.Verdict);
        Assert.DoesNotContain(
            taken.MustInclude,
            clause => clause.Contains("a word", StringComparison.OrdinalIgnoreCase)
                || clause.Contains("out loud", StringComparison.OrdinalIgnoreCase)
                || clause.Contains("out-loud", StringComparison.OrdinalIgnoreCase)
                || clause.Contains("acknowledg", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(taken.MustInclude, clause => clause.Contains("display", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void BandOneAct_WithARefusingTarget_FailsEvenAfterADisplayAcceptance()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "displayed", 0, ("a", Wife), ("b", Other), ("what", "kneel")),
            DramaFixtures.MakeFact("f2", "display-answered", 0, ("a", Wife), ("b", Other), ("how", "taken")),
        };
        var refusing = View(LowWillingOther(), privacy: 0m);

        Assert.Equal(
            AcceptedAdvanceGate.ResponseFailurePrefix + AdvanceResponse.Refuse,
            AcceptedAdvanceGate.Fail(facts, Wife, Other, BandAct("1c").Payload, refusing));
    }

    [Fact]
    public void HigherAct_NeedsItsOwnBandWillingness()
    {
        var accepting = View(HighWillingOther(), privacy: 20m);
        var score = AdvanceResponse.Willingness(accepting, Other, Wife, "other", band: 1);
        Assert.Equal(AdvanceResponse.Accept, AdvanceResponse.VerdictForScore(score, band: 1));

        var higherBand = Enumerable.Range(2, 7)
            .First(band => !string.Equals(AdvanceResponse.VerdictForScore(score, band), AdvanceResponse.Accept, StringComparison.Ordinal));
        var higherAct = BandAct(higherBand + "a");

        Assert.NotEqual(
            (string?)null,
            AcceptedAdvanceGate.Fail([], Wife, Other, higherAct.Payload, accepting));
        Assert.Null(AcceptedAdvanceGate.Fail([], Wife, Other, BandAct("1c").Payload, accepting));
    }

    [Fact]
    public void RefusalIsACurrentVerdict_NotAPermanentWithdrawal()
    {
        var refusal = new[]
        {
            DramaFixtures.MakeFact("f-refuse", AdvanceResponse.FactType, 0, ("a", Other), ("b", Wife),
                ("kind", AdvanceResponse.Formal), ("beat", "test.formal"), ("verdict", AdvanceResponse.Refuse), ("score", 0.1m)),
        };
        var laterAccepting = View(HighWillingOther(), privacy: 20m);

        // The prior refusal is a state answer, not a permanent no: when the target's current state accepts, the act can
        // be offered again. The north star's engine-keeps-trying rule wins over a stale refusal fact.
        Assert.Null(AcceptedAdvanceGate.Fail(refusal, Wife, Other, BandAct("1c").Payload, laterAccepting));
    }

    [Fact]
    public void OtherInitiatedAct_IsAnsweredByTheWifesState()
    {
        var otherAct = DramaFixtures.MakeStorylet(
            "test.act.other",
            initiatorRole: "other",
            tags: ["ladder", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '1c', scene: world.scene.number}, channel: 'Private')"]);
        var decision = AdvanceResponse.Resolve(otherAct, Bindings(), View(DramaFixtures.Agent(Wife, "wife")));

        Assert.NotNull(decision);
        Assert.Equal("other", decision!.InitiatorRole);
        Assert.Equal("wife", decision.TargetRole);
        Assert.Equal(AdvanceResponse.Act, decision.Kind);
        Assert.Equal(AdvanceResponse.Accept, decision.Verdict);
        Assert.Contains(decision.Effects, effect => effect.Contains("advance-answered", StringComparison.Ordinal));
    }

    private static StateCelView View(AgentRuntime target, decimal privacy = 30m, decimal trust = 60m)
    {
        var wife = string.Equals(target.Role, "wife", StringComparison.Ordinal) ? target : DramaFixtures.Agent(Wife, "wife");
        var other = string.Equals(target.Role, "other", StringComparison.Ordinal) ? target : DramaFixtures.Agent(Other, "other");
        var cast = new[]
        {
            wife,
            other,
            DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator),
        };
        var state = DramaFixtures.State(
            agents: cast,
            dyads: [DramaFixtures.Dyad(Wife, Other, trust: trust, attraction: 30m)],
            couples: [DramaFixtures.Couple(Wife, "ken")],
            clockMinute: 300,
            stepIndex: 1);
        var privacyMap = new SortedDictionary<string, decimal>(StringComparer.Ordinal)
        {
            [DramaFixtures.LivingRoom] = privacy,
            [DramaFixtures.Kitchen] = 15m,
            [DramaFixtures.Garden] = 80m,
        };
        return DramaFixtures.View(state, locationPrivacy: privacyMap);
    }

    private static AgentRuntime HighWillingOther()
        => WithDims(
            DramaFixtures.Agent(Other, "other"),
            ("sex.libido", 85m),
            ("affect.arousal", 75m),
            ("disposition.conscience", 10m),
            ("disposition.boundaryFirmness", 10m),
            ("affect.guilt", 0m),
            ("drive.pursuit", 80m),
            ("need.attention", 70m));

    private static AgentRuntime LowWillingOther()
        => WithDims(
            DramaFixtures.Agent(Other, "other"),
            ("sex.libido", 0m),
            ("affect.arousal", 0m),
            ("disposition.conscience", 100m),
            ("disposition.boundaryFirmness", 100m),
            ("affect.guilt", 100m),
            ("drive.pursuit", 0m),
            ("need.attention", 0m));

    private static AgentRuntime CompromiseOther()
        => WithDims(
            DramaFixtures.Agent(Other, "other"),
            ("sex.libido", 40m),
            ("affect.arousal", 20m),
            ("disposition.conscience", 50m),
            ("disposition.boundaryFirmness", 40m),
            ("affect.guilt", 20m),
            ("drive.pursuit", 0m),
            ("need.attention", 50m));

    private static AgentRuntime DeferOther()
        => WithDims(
            DramaFixtures.Agent(Other, "other"),
            ("sex.libido", 40m),
            ("affect.arousal", 20m),
            ("disposition.conscience", 50m),
            ("disposition.boundaryFirmness", 40m),
            ("affect.guilt", 20m),
            ("drive.pursuit", 0m),
            ("need.attention", 30m));

    private static AgentRuntime WithDims(AgentRuntime agent, params (string Key, decimal Value)[] dims)
    {
        var copy = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var pair in dims)
        {
            copy[pair.Key] = pair.Value;
        }

        return agent with { Dims = copy };
    }

    private static SortedDictionary<string, string> Bindings()
        => new(StringComparer.Ordinal) { ["wife"] = Wife, ["other"] = Other };

    private static StoryletEntry Formal(string id, string initiatorRole)
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: initiatorRole,
            tags: [AdvanceResponse.FormalTag],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('asked', {a: wife, b: other}, channel: 'Private')"]);

    private static StoryletEntry Display(string id)
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: "wife",
            tags: ["content:display"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('displayed', {a: wife, b: other, what: 'kneel', deniability: 'plain', aim: 'direct'}, channel: 'Private')"]);

    private static StoryletEntry BandAct(string code)
        => DramaFixtures.MakeStorylet(
            "test.act." + code,
            initiatorRole: "wife",
            tags: ["ladder", "agenda:intimacy"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '" + code + "', scene: world.scene.number}, channel: 'Private')"]);

    private static Fact Answer(string verdict, int stepIndex = 1)
        => DramaFixtures.MakeFact(
            "f-" + verdict,
            AdvanceResponse.FactType,
            0,
            ("a", Wife),
            ("b", Other),
            ("kind", AdvanceResponse.Formal),
            ("beat", "test.formal"),
            ("verdict", verdict),
            ("score", 0.5m)) with
        {
            StepIndex = stepIndex,
        };
}
