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

    // D-513: the policy is the pack's authored per-band table, not a code default. Tests validate the pack and use it.
    private static readonly AdvanceResponseSettings Policy = DramaFixtures.AdvanceResponsePolicy();

    private static AdvanceResponseSettings Settings() => DramaFixtures.AdvanceResponsePolicy();

    [Fact]
    public void VerdictBands_ReadTheAuthoredFloors_AndAllowAHigherWillingnessToAcceptBand8()
    {
        Assert.Equal(AdvanceResponse.Accept, AdvanceResponse.VerdictForScore(0.55m, Settings()));
        Assert.Equal(AdvanceResponse.Compromise, AdvanceResponse.VerdictForScore(0.54m, Settings()));
        Assert.Equal(AdvanceResponse.Compromise, AdvanceResponse.VerdictForScore(0.35m, Settings()));
        Assert.Equal(AdvanceResponse.Defer, AdvanceResponse.VerdictForScore(0.34m, Settings()));
        Assert.Equal(AdvanceResponse.Defer, AdvanceResponse.VerdictForScore(0.20m, Settings()));
        Assert.Equal(AdvanceResponse.Refuse, AdvanceResponse.VerdictForScore(0.19m, Settings()));

        // Starting rows are band 1: 0.55/0.35/0.20, +0.10 per band.
        Assert.Equal(AdvanceResponse.Accept, AdvanceResponse.VerdictForScore(0.65m, Settings(), band: 2));
        Assert.Equal(AdvanceResponse.Compromise, AdvanceResponse.VerdictForScore(0.64m, Settings(), band: 2));
        Assert.Equal(AdvanceResponse.Compromise, AdvanceResponse.VerdictForScore(0.45m, Settings(), band: 2));
        Assert.Equal(AdvanceResponse.Defer, AdvanceResponse.VerdictForScore(0.44m, Settings(), band: 2));
        Assert.Equal(AdvanceResponse.Defer, AdvanceResponse.VerdictForScore(0.30m, Settings(), band: 2));
        Assert.Equal(AdvanceResponse.Refuse, AdvanceResponse.VerdictForScore(0.29m, Settings(), band: 2));

        // The old 0.15 shift demanded 1.60 at band 8 and made high acts impossible. The authored row is 1.25, so a
        // strongly willing raw score above 1 is an accept.
        Assert.Equal(AdvanceResponse.Accept, AdvanceResponse.VerdictForScore(1.25m, Settings(), band: 8));
        Assert.Equal(AdvanceResponse.Compromise, AdvanceResponse.VerdictForScore(1.24m, Settings(), band: 8));
        Assert.Equal(AdvanceResponse.Accept, AdvanceResponse.VerdictForScore(1.485995m, Settings(), band: 8));
    }

    [Fact]
    public void AdvanceResponseSettings_AMissingBand_FailsByBandAndDoesNotSubstitute()
    {
        var missing = new AdvanceResponseSettings(
        [
            new AdvanceResponseBand(1, 0.55m, 0.35m, 0.20m),
            new AdvanceResponseBand(3, 0.75m, 0.55m, 0.40m),
        ]);

        var error = Assert.Throws<DramaConfigurationException>(() => missing.ForBand(3));
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("expected contiguous band 2", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Willingness_RisesWithTheTargetsState()
    {
        var willing = View(HighWillingOther(), privacy: 20m);
        var unwilling = View(LowWillingOther(), privacy: 20m);

        var willingScore = AdvanceResponse.Willingness(willing, Other, Wife, "other");
        var unwillingScore = AdvanceResponse.Willingness(unwilling, Other, Wife, "other");

        Assert.True(willingScore > unwillingScore);
        Assert.Equal(AdvanceResponse.Accept, AdvanceResponse.VerdictForScore(willingScore, Settings()));
        Assert.Equal(AdvanceResponse.Refuse, AdvanceResponse.VerdictForScore(unwillingScore, Settings()));
    }

    [Fact]
    public void FormalAdvance_OtherInitiates_TheWifesStateDecides()
    {
        var view = View(DramaFixtures.Agent(Wife, "wife"));

        var decision = AdvanceResponse.Resolve(Formal("test.formal.other", "other"), Bindings(), view, Settings());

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

        var decision = AdvanceResponse.Resolve(Formal("test.formal.wife", "wife"), Bindings(), view, Settings());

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

        var decision = AdvanceResponse.Resolve(Formal("test.formal", "wife"), Bindings(), view, Settings());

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
        var taken = AdvanceResponse.Resolve(Display("display.test"), Bindings(), accepting, Settings());
        Assert.NotNull(taken);
        Assert.Equal(AdvanceResponse.Display, taken!.Kind);
        Assert.Equal(AdvanceResponse.Accept, taken.Verdict);
        Assert.Contains(taken.Effects, effect => effect.Contains("display-answered", StringComparison.Ordinal)
            && effect.Contains("what: 'kneel'", StringComparison.Ordinal)
            && effect.Contains("how: 'taken'", StringComparison.Ordinal));

        var refusing = View(LowWillingOther(), privacy: 0m);
        var refused = AdvanceResponse.Resolve(Display("display.test"), Bindings(), refusing, Settings());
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

        var decision = AdvanceResponse.Resolve(Formal("test.formal", "wife"), Bindings(), view, Settings());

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

        var decision = AdvanceResponse.Resolve(Formal("test.formal", "wife"), Bindings(), view, Settings());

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
        Assert.Null(AcceptedAdvanceGate.Fail([], Wife, Other, BandAct("1c").Payload, accepting, Settings()));

        var deferring = View(DeferOther(), privacy: 20m, trust: 20m);
        Assert.Equal(AcceptedAdvanceGate.ResponseFailurePrefix + AdvanceResponse.Defer,
            AcceptedAdvanceGate.Fail([], Wife, Other, BandAct("1c").Payload, deferring, Settings()));

        var refusing = View(LowWillingOther(), privacy: 0m);
        Assert.Equal(AcceptedAdvanceGate.ResponseFailurePrefix + AdvanceResponse.Refuse,
            AcceptedAdvanceGate.Fail([], Wife, Other, BandAct("1c").Payload, refusing, Settings()));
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
        var taken = AdvanceResponse.Resolve(Display("display.test"), Bindings(), View(DramaFixtures.Agent(Other, "other")), Settings());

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
    public void DisplayVerdict_DoesNotCountAsAnAcceptedPairAdvance()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "displayed", 0, ("a", Wife), ("b", Other), ("what", "kneel")),
            DramaFixtures.MakeFact("f2", "display-answered", 0, ("a", Wife), ("b", Other), ("what", "kneel"), ("how", "taken")),
            Answer(AdvanceResponse.Accept, stepIndex: 1) with { Args = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = Wife,
                ["b"] = Other,
                ["kind"] = AdvanceResponse.Display,
                ["beat"] = "display.test",
                ["verdict"] = AdvanceResponse.Accept,
                ["score"] = 0.9m,
            } },
        };

        Assert.Null(AdvanceResponse.LatestVerdict(facts, Wife, Other));
        Assert.NotNull(AdvanceResponse.LatestVerdict(facts, Wife, Other, includeDisplay: true));
    }

    [Fact]
    public void BandOneAct_WithARefusingTarget_FailsEvenAfterADisplayAcceptance()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("f1", "displayed", 0, ("a", Wife), ("b", Other), ("what", "kneel")),
            DramaFixtures.MakeFact("f2", "display-answered", 0, ("a", Wife), ("b", Other), ("what", "kneel"), ("how", "taken")),
            DramaFixtures.MakeFact(
                "f3", DisplayResponseState.AdvanceStartedFactType, 1,
                ("a", Other), ("b", Wife),
                ("kind", DisplayResponseState.Formal), ("beat", "om.proposition")) with { StepIndex = 2 },
        };
        var refusing = View(LowWillingOther(), privacy: 0m);

        Assert.Equal(
            AcceptedAdvanceGate.ResponseFailurePrefix + AdvanceResponse.Refuse,
            AcceptedAdvanceGate.Fail(facts, Wife, Other, BandAct("1c").Payload, refusing, Settings()));
    }

    [Fact]
    public void HigherAct_NeedsItsOwnBandWillingness()
    {
        var accepting = View(HighWillingOther(), privacy: 20m);
        var score = AdvanceResponse.Willingness(accepting, Other, Wife, "other", band: 1);
        Assert.Equal(AdvanceResponse.Accept, AdvanceResponse.VerdictForScore(score, Settings(), band: 1));

        // D-513: floors rise per authored band. Find the first band this score cannot accept, then prove a target
        // above that row's accept floor clears it; never infer a linear formula from the rows.
        var decision = AdvanceResponse.Resolve(
            BandAct("8a"),
            Bindings(),
            accepting,
            Settings());
        Assert.True(decision!.Willingness > 1m);
        Assert.Equal(AdvanceResponse.Accept, decision.Verdict);
        Assert.Equal(AdvanceResponse.Accept, AdvanceResponse.VerdictForScore(decision.Willingness, Settings(), band: 8));
        Assert.Null(AcceptedAdvanceGate.Fail([], Wife, Other, BandAct("8a").Payload, accepting, Settings()));
    }

    [Fact]
    public void AVeryWillingRawScore_AcceptsBandEight_AndIsNotClampedToOne()
    {
        Assert.Equal(AdvanceResponse.Accept, AdvanceResponse.VerdictForScore(1.485995m, Settings(), band: 8));

        var score = AdvanceResponse.Willingness(View(HighWillingOther()), Other, Wife, "other");
        Assert.True(score > 1m);
        Assert.Equal(AdvanceResponse.Accept, AdvanceResponse.VerdictForScore(score, Settings(), band: 8));
    }

    /// <summary>
    /// D-513 / session 4f9d522b step 12: the exact step-11 wife state and hot-tub privacy 85. The old code journaled
    /// this raw value as 1.0 and refused band 7; the raw score is 1.462995, so the authored band-8 row is an accept.
    /// </summary>
    [Fact]
    public void Step11ExactState_RawWillingnessIsNotClamped_AndAcceptsBand8()
    {
        var wife = WithDims(
            DramaFixtures.Agent(Wife, "wife", arousal: 60.34m),
            ("sex.libido", 91.27m),
            ("disposition.conscience", 34.28m),
            ("disposition.boundaryFirmness", 5.92m),
            ("affect.guilt", 9.19m),
            ("disposition.receptivity", 87.45m),
            ("need.attention", 54.11m));
        var other = DramaFixtures.Agent(Other, "other");
        var husband = DramaFixtures.Agent("ken", "husband", control: AgentControl.Operator);
        var state = DramaFixtures.State(
            agents: [wife, other, husband],
            dyads: [DramaFixtures.Dyad(Wife, Other, attraction: 100m)],
            couples:
            [
                new CoupleRuntime(
                    Wife,
                    "ken",
                    "married",
                    65.11m,
                    38.19m,
                    54.43m,
                    new SortedDictionary<string, decimal>(StringComparer.Ordinal)
                    {
                        [Wife] = 71.21m,
                        ["ken"] = 74.42m,
                    }),
            ],
            clockMinute: 172,
            stepIndex: 11);
        var view = DramaFixtures.View(
            state,
            locationPrivacy: new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                [DramaFixtures.LivingRoom] = 85m,
                [DramaFixtures.Kitchen] = 15m,
                [DramaFixtures.Garden] = 80m,
            });

        var score = AdvanceResponse.Willingness(view, Wife, Other, "wife");

        Assert.Equal(1.462995m, score);
        Assert.Equal(AdvanceResponse.Accept, AdvanceResponse.VerdictForScore(score, Settings(), band: 7));
        Assert.Equal(AdvanceResponse.Accept, AdvanceResponse.VerdictForScore(score, Settings(), band: 8));
    }

    [Fact]
    public void AMissingBandRow_FailsByName_WithoutSubstitutingAnotherRow()
    {
        var policy = new AdvanceResponseSettings(
        [
            new AdvanceResponseBand(1, 0.55m, 0.35m, 0.20m),
            new AdvanceResponseBand(3, 0.75m, 0.55m, 0.40m),
        ]);

        var error = Assert.Throws<DramaConfigurationException>(
            () => AdvanceResponse.VerdictForScore(1.485995m, policy, band: 2));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("expected contiguous band 2", error.Message, StringComparison.Ordinal);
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
        Assert.Null(AcceptedAdvanceGate.Fail(refusal, Wife, Other, BandAct("1c").Payload, laterAccepting, Settings()));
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
        var decision = AdvanceResponse.Resolve(otherAct, Bindings(), View(DramaFixtures.Agent(Wife, "wife")), Settings());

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
