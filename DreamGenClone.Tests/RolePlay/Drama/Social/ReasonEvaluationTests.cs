using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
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
