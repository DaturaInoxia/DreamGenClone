using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Social;

/// <summary>
/// D-618 (A2-02): after genesis the wife's reason tracks move — the entry/exit hysteresis, the progress rules on committed
/// facts, and the drift per elapsed hour. These are the pure reason pass; the committer applies and journals its updates.
/// </summary>
public sealed class ReasonEvaluationTests
{
    private const string Becky = "becky";
    private const string Ken = "ken";

    [Fact]
    public void AWaitMiss_DoesNotActivateTheVoyeurReason_ButASightingDoes()
    {
        // D-621 IG-08: voyeurism's reason entry is a real witness/watch event, not every oblivious miss.
        var path = Path.Combine(
            TestRepositoryRoot.Find(),
            "content",
            "drama",
            "ReasonDefinition",
            "reason.husband.voyeur.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var definition = new ReasonDefinitionEntry(
            entry.EntryId,
            (ReasonDefinition)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        var agents = new List<AgentRuntime>
        {
            WifeAgent(),
            OtherAgent(),
            HusbandAgent(voyeurism: 70m),
        };
        var miss = DramaFixtures.State(
            agents: agents,
            facts:
            [
                DramaFixtures.MakeFact("miss", "witness-response", args:
                    [("a", (object)Ken), ("perception", (object)"misses")]),
            ]);
        var missResult = ReasonEvaluation.Apply(
            miss,
            [],
            [definition],
            DramaFixtures.View(miss),
            0m);
        Assert.DoesNotContain(missResult.Updates, update =>
            update.ReasonId == "reason.husband.voyeur" && update.Active);

        var sighting = DramaFixtures.State(
            agents: agents,
            facts:
            [
                DramaFixtures.MakeFact("see", "witness-response", args:
                    [("a", (object)Ken), ("perception", (object)"sees")]),
            ]);
        var sightingResult = ReasonEvaluation.Apply(
            sighting,
            [],
            [definition],
            DramaFixtures.View(sighting),
            0m);
        Assert.Contains(sightingResult.Updates, update =>
            update.ReasonId == "reason.husband.voyeur" && update.Active);
    }

    [Fact]
    public void TheRealGiveTheRoomEffects_PayThePermissionReasonOnce()
    {
        var path = Path.Combine(
            TestRepositoryRoot.Find(),
            "content",
            "drama",
            "ReasonDefinition",
            "reason.permission.md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        var definition = new ReasonDefinitionEntry(
            entry.EntryId,
            (ReasonDefinition)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
        var facilitated = DramaFixtures.MakeFact(
            "facilitated",
            "facilitated",
            args:
            [
                ("a", (object)Ken),
                ("b", (object)"wife"),
                ("what", (object)"give-the-room"),
                ("mode", (object)"no-watch"),
            ]);
        var opportunity = DramaFixtures.MakeFact(
            "opportunity",
            "opportunity-change",
            args: [("a", (object)Becky), ("b", (object)"dean"), ("why", (object)"husband-left")]);
        var state = DramaFixtures.State(facts: [facilitated, opportunity]) with
        {
            Reasons = new SortedDictionary<string, ReasonTrack>(StringComparer.Ordinal)
            {
                [BeckyPermissionKey] = new ReasonTrack(Becky, "reason.permission", 0m, true),
            },
        };

        var result = ReasonEvaluation.Apply(
            state,
            [facilitated, opportunity],
            [definition],
            DramaFixtures.View(state),
            0m);

        var update = Assert.Single(result.Updates, item => item.ReasonId == "reason.permission");
        Assert.Equal(14m, update.Progress);
    }

    [Fact]
    public void AMissingReasonTrack_IsAConfigurationError_NotASilentZero()
    {
        var state = DramaFixtures.State();
        var reasons = new SortedDictionary<string, ReasonTrack>(state.Reasons, StringComparer.Ordinal);
        reasons.Remove(BeckyPermissionKey);
        var missing = state with { Reasons = reasons };
        var bindings = new Dictionary<string, object>(StringComparer.Ordinal) { ["wife"] = Becky };

        var ex = Assert.Throws<DramaConfigurationException>(() => CelEvaluator.Evaluate(
            CelParser.Parse("reason(wife, 'reason.permission').progress"),
            DramaFixtures.View(missing),
            bindings));

        Assert.Equal("DRAMA-CEL-003", ex.Code);
    }

    private const string BeckyPermissionKey = Becky + "|reason.permission";

    private static AgentRuntime WifeAgent() => DramaFixtures.Agent(Becky, "wife");

    private static AgentRuntime OtherAgent() => DramaFixtures.Agent("dean", "other");

    private static AgentRuntime HusbandAgent(decimal voyeurism)
    {
        var agent = DramaFixtures.Agent(Ken, "husband");
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
        {
            ["disposition.voyeurism"] = voyeurism,
        };
        return agent with { Dims = dims };
    }

    private static ReasonDefinitionEntry Permission(
        string entry = "exists(fact('facilitated', {a: husband, b: 'wife'}))") => new(
        "reason.permission",
        new ReasonDefinition(
            "wife",
            entry,
            "agent(self).disposition.conscience >= 60",
            [
                new ReasonProgress("facilitated", null, "8"),
                new ReasonProgress("opportunity-change", null, "6"),
            ],
            "0"));

    private static DramaState StateWith(ReasonTrack track, params Fact[] facts)
    {
        var state = DramaFixtures.State(facts: facts);
        return state with
        {
            Reasons = new SortedDictionary<string, ReasonTrack>(StringComparer.Ordinal)
            {
                [track.AgentId + "|" + track.ReasonId] = track,
            },
        };
    }

    private static Fact Facilitated(string factId, string other = "wife")
        => DramaFixtures.MakeFact(factId, "facilitated", args: [("a", Ken), ("b", other)]);

    [Fact]
    public void CovertWatchedFacilitation_DoesNotActivateOrPayReasonPermission()
    {
        var definition = D621Permission();
        var fact = DramaFixtures.MakeFact(
            "f-watched",
            "facilitated",
            args:
            [
                ("a", (object)Ken),
                ("b", (object)"wife"),
                ("what", (object)"arrange-to-watch"),
                ("mode", (object)"watched"),
            ]);
        var state = StateWith(new ReasonTrack(Becky, "reason.permission", 0m, false), fact);

        var result = ReasonEvaluation.Apply(state, [fact], [definition], DramaFixtures.View(state), 0m);

        Assert.Empty(result.Updates);
    }

    [Fact]
    public void CompersionNoWatchFacilitation_ActivatesAndPaysReasonPermission()
    {
        var definition = D621Permission();
        var fact = DramaFixtures.MakeFact(
            "f-no-watch",
            "facilitated",
            args:
            [
                ("a", (object)Ken),
                ("b", (object)"wife"),
                ("what", (object)"give-the-room"),
                ("mode", (object)"no-watch"),
            ]);
        var state = StateWith(new ReasonTrack(Becky, "reason.permission", 0m, false), fact);

        var result = ReasonEvaluation.Apply(state, [fact], [definition], DramaFixtures.View(state), 0m);

        var update = Assert.Single(result.Updates);
        Assert.True(update.Active);
        Assert.Equal(8m, update.Progress);
    }

    [Fact]
    public void AConfrontingStance_ExitsReasonPermission()
    {
        var definition = D621Permission();
        var confronts = DramaFixtures.MakeFact(
            "f-confronts",
            "husband-stance",
            args:
            [
                ("a", (object)Ken),
                ("b", (object)Becky),
                ("stance", (object)"confronts"),
                ("knownToWife", (object)"true"),
            ]);
        var state = StateWith(new ReasonTrack(Becky, "reason.permission", 30m, true), confronts);

        var result = ReasonEvaluation.Apply(state, [], [definition], DramaFixtures.View(state), 0m);

        var update = Assert.Single(result.Updates);
        Assert.False(update.Active);
    }

    private static ReasonDefinitionEntry D621Permission() => new(
        "reason.permission",
        new ReasonDefinition(
            "wife",
            "exists(fact('facilitated', {a: husband, b: 'wife', mode: 'arranged'})) or exists(fact('facilitated', {a: husband, b: 'wife', mode: 'no-watch'})) or exists(fact('facilitated', {a: husband, b: 'wife', mode: 'asked'}))",
            "exists(fact('husband-stance', {a: husband, b: wife, stance: 'confronts'}))",
            [new ReasonProgress("facilitated", "(mode == 'arranged' or mode == 'no-watch' or mode == 'asked') and what != 'encourage-him'", "8")],
            "0"));

    [Fact]
    public void FacilitatedFact_RaisesAnActivePermissionTrack()
    {
        var fact = Facilitated("f1");
        var state = StateWith(new ReasonTrack(Becky, "reason.permission", 0m, true), fact);

        var result = ReasonEvaluation.Apply(state, [fact], [Permission()], DramaFixtures.View(state), 0m);

        var update = Assert.Single(result.Updates);
        Assert.Equal(Becky, update.AgentId);
        Assert.Equal(8m, update.Progress);
        Assert.True(update.Active);
    }

    [Fact]
    public void FacilitatedFact_ActivatesAnInactivePermissionTrack_AndPaysItInTheSamePass()
    {
        var fact = Facilitated("f1");
        var state = StateWith(new ReasonTrack(Becky, "reason.permission", 0m, false), fact);

        var result = ReasonEvaluation.Apply(state, [fact], [Permission()], DramaFixtures.View(state), 0m);

        var update = Assert.Single(result.Updates);
        Assert.True(update.Active);
        Assert.Equal(8m, update.Progress);
    }

    [Fact]
    public void FactNotNamingTheSubject_DoesNotPayTheTrack()
    {
        var fact = Facilitated("f1", other: "some-guest");
        var state = StateWith(new ReasonTrack(Becky, "reason.permission", 0m, true), fact);

        var result = ReasonEvaluation.Apply(state, [fact], [Permission()], DramaFixtures.View(state), 0m);

        Assert.Empty(result.Updates);
    }

    [Fact]
    public void ExitPredicate_DeactivatesTheTrack()
    {
        var state = StateWith(new ReasonTrack(Becky, "reason.permission", 0m, true));
        var agent = state.Agents[Becky];
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal)
        {
            ["disposition.conscience"] = 60m,
        };
        var agents = new SortedDictionary<string, AgentRuntime>(state.Agents, StringComparer.Ordinal)
        {
            [Becky] = agent with { Dims = dims },
        };
        state = state with { Agents = agents };

        var result = ReasonEvaluation.Apply(state, [], [Permission()], DramaFixtures.View(state), 0m);

        var update = Assert.Single(result.Updates);
        Assert.False(update.Active);
    }

    [Fact]
    public void DriftPerHour_AccruesWithElapsedTime_OnAnActiveTrack()
    {
        var definition = new ReasonDefinitionEntry(
            "reason.neglect",
            new ReasonDefinition(
                "wife",
                "agent(self).need.attention >= 6",
                "agent(self).need.attention <= 2",
                [],
                "2"));
        var state = StateWith(new ReasonTrack(Becky, "reason.neglect", 10m, true));

        var result = ReasonEvaluation.Apply(state, [], [definition], DramaFixtures.View(state), 1.5m);

        var update = Assert.Single(result.Updates);
        Assert.Equal(13m, update.Progress);
        Assert.True(update.Active);
    }

    [Fact]
    public void DriftPerHour_DoesNotAccrueOnAnInactiveTrack()
    {
        var definition = new ReasonDefinitionEntry(
            "reason.neglect",
            new ReasonDefinition(
                "wife",
                "agent(self).need.attention <= 2",
                "agent(self).need.attention <= 2",
                [],
                "2"));
        var state = StateWith(new ReasonTrack(Becky, "reason.neglect", 10m, false));

        var result = ReasonEvaluation.Apply(state, [], [definition], DramaFixtures.View(state), 1.5m);

        Assert.Empty(result.Updates);
    }

    [Fact]
    public void Progress_ClampsToTheRegistryBounds()
    {
        var fact = Facilitated("f1");
        var state = StateWith(new ReasonTrack(Becky, "reason.permission", 98m, true), fact);

        var result = ReasonEvaluation.Apply(state, [fact], [Permission()], DramaFixtures.View(state), 0m);

        Assert.Equal(100m, Assert.Single(result.Updates).Progress);
    }

    [Fact]
    public void ProgressCondition_FiltersTheRow()
    {
        var definition = new ReasonDefinitionEntry(
            "reason.permission",
            new ReasonDefinition(
                "wife",
                "true",
                "false",
                [new ReasonProgress("facilitated", "b == 'wife'", "5")],
                "0"));
        var withWife = Facilitated("f1");
        var state = StateWith(new ReasonTrack(Becky, "reason.permission", 0m, true), withWife);

        var paid = ReasonEvaluation.Apply(state, [withWife], [definition], DramaFixtures.View(state), 0m);
        Assert.Equal(5m, Assert.Single(paid.Updates).Progress);

        var withGuest = Facilitated("f2", other: "guest");
        var state2 = StateWith(new ReasonTrack(Becky, "reason.permission", 0m, true), withGuest);
        var unpaid = ReasonEvaluation.Apply(state2, [withGuest], [definition], DramaFixtures.View(state2), 0m);
        Assert.Empty(unpaid.Updates);
    }

    [Fact]
    public void ApplyDelta_AppliesReasonTrackUpdates()
    {
        var state = StateWith(new ReasonTrack(Becky, "reason.permission", 0m, false));
        var delta = new StateDelta([], [], [], [], [], [], null, null,
            [new ReasonTrackUpdate(Becky, "reason.permission", 8m, true)]);

        var next = StateCommitter.ApplyDelta(state, delta, 2, 540, state.Completion, []);

        var track = next.Reasons[Becky + "|reason.permission"];
        Assert.Equal(8m, track.Progress);
        Assert.True(track.Active);
    }

    [Fact]
    public void JournalRoundTrip_CarriesReasonUpdates()
    {
        var state = StateWith(new ReasonTrack(Becky, "reason.permission", 0m, false));
        var delta = DramaJournalDelta.Create(
            [],
            [],
            [],
            [],
            null,
            reasonUpdates: [new ReasonTrackUpdate(Becky, "reason.permission", 8m, true)]);

        var roundTrip = DramaJournalDelta.Parse(DramaJournalDelta.Serialize(delta), 2);
        var next = StateCommitter.ApplyDelta(state, roundTrip.ToStateDelta(), 2, 540, state.Completion, []);

        var track = next.Reasons[Becky + "|reason.permission"];
        Assert.Equal(8m, track.Progress);
        Assert.True(track.Active);
    }
}
