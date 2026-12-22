using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

public sealed class AdvanceMatrixTests
{
    private const string Wife = "becky";
    private const string Dean = "dean";
    private const string Sam = "sam";
    private const string Husband = "ken";

    [Fact]
    public void TwoManAct_ReportsTheExactRefusingTargetAndKeepsPerTargetAnswers()
    {
        var wife = DramaFixtures.Agent(Wife, DramaRoles.Wife);
        var dean = WithDims(
            DramaFixtures.Agent(Dean, DramaRoles.Other),
            ("sex.libido", 85m),
            ("affect.arousal", 75m),
            ("disposition.conscience", 10m),
            ("disposition.boundaryFirmness", 10m),
            ("affect.guilt", 0m),
            ("drive.pursuit", 80m),
            ("need.attention", 70m));
        var sam = WithDims(
            DramaFixtures.Agent(Sam, "other2"),
            ("sex.libido", 0m),
            ("affect.arousal", 0m),
            ("disposition.conscience", 100m),
            ("disposition.boundaryFirmness", 100m),
            ("affect.guilt", 100m),
            ("drive.pursuit", 0m),
            ("need.attention", 0m));
        var state = DramaFixtures.View(DramaFixtures.State(
            agents: [wife, dean, sam],
            dyads:
            [
                DramaFixtures.Dyad(Wife, Dean, attraction: 100m),
                DramaFixtures.Dyad(Wife, Sam, attraction: 0m),
            ]));
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Dean,
            ["other2"] = Sam,
        };
        var act = Act("act.group", ["wife", "other", "other2"]);
        var policy = DramaFixtures.AdvanceResponsePolicy();

        var failures = AdvanceMatrix.ActFailures(act, bindings, state.AllFacts(), state, policy);
        var responses = AdvanceMatrix.Resolve(act, bindings, state, policy);

        Assert.Contains(AdvanceMatrix.ResponseFailurePrefix + AdvanceResponse.Refuse + ":" + Sam, failures);
        Assert.DoesNotContain(AdvanceMatrix.ResponseFailurePrefix + AdvanceResponse.Refuse + ":" + Dean, failures);
        Assert.NotNull(responses);
        Assert.Equal(Dean, responses!.TargetAgentId);
        Assert.Contains(responses.AdditionalTargets!, target => target.TargetAgentId == Sam
            && target.Verdict == AdvanceResponse.Refuse);
        Assert.Contains(responses.AdditionalTargets!.Single(target => target.TargetAgentId == Sam).Effects,
            effect => effect.Contains("b: 'sam'", StringComparison.Ordinal)
                && effect.Contains("verdict: 'refuse'", StringComparison.Ordinal));
    }

    [Fact]
    public void DisplayDebt_BlocksOnlyTheOwedViewerAndAllowsThatViewersOwnOverture()
    {
        var facts = new[]
        {
            DramaFixtures.MakeFact("d1", "displayed", 0, ("a", Wife), ("b", Sam), ("what", "kneel")),
            DramaFixtures.MakeFact("d2", "display-answered", 0, ("a", Wife), ("b", Sam), ("what", "kneel"), ("how", "taken")),
        };
        var deanBindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Dean,
        };
        var samBindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            ["other2"] = Sam,
        };
        var act = Act("act.touch", ["wife", "other"]);
        var samAct = Act("act.sam-touch", ["wife", "other2"]);
        var overture = DramaFixtures.MakeStorylet(
            "om.flirt.sam",
            initiatorRole: "other2",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other2", order: 1)],
            effects: ["fact('advance-started', {a: other2, b: wife, kind: 'overture', beat: 'om.flirt.sam'}, channel: 'Private')"]);

        Assert.Null(AdvanceMatrix.DisplayDebtFailure(act, deanBindings, facts));
        Assert.Equal(
            AdvanceMatrix.DisplayDebtFailurePrefix + Sam,
            AdvanceMatrix.DisplayDebtFailure(samAct, samBindings, facts));
        Assert.Null(AdvanceMatrix.DisplayDebtFailure(overture, samBindings, facts));
    }

    [Fact]
    public void JoinConsentTargetsTheJoiningMan_NotAnExistingBoundMan()
    {
        var wife = DramaFixtures.Agent(Wife, DramaRoles.Wife);
        var dean = WithDims(
            DramaFixtures.Agent(Dean, DramaRoles.Other),
            ("sex.libido", 0m),
            ("affect.arousal", 0m),
            ("disposition.conscience", 100m),
            ("disposition.boundaryFirmness", 100m),
            ("affect.guilt", 100m),
            ("drive.pursuit", 0m),
            ("need.attention", 0m));
        var sam = WithDims(
            DramaFixtures.Agent(Sam, "other2"),
            ("sex.libido", 100m),
            ("affect.arousal", 100m),
            ("disposition.conscience", 0m),
            ("disposition.boundaryFirmness", 0m),
            ("affect.guilt", 0m),
            ("drive.pursuit", 100m),
            ("need.attention", 100m));
        var state = DramaFixtures.View(DramaFixtures.State(
            agents: [wife, dean, sam],
            dyads:
            [
                DramaFixtures.Dyad(Wife, Dean, attraction: 0m),
                DramaFixtures.Dyad(Wife, Sam, attraction: 100m),
            ]));
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Dean,
            ["other2"] = Sam,
        };
        var join = DramaFixtures.MakeStorylet(
            "group.invite-join",
            initiatorRole: DramaRoles.Wife,
            tags: ["advance:join"],
            roles:
            [
                DramaFixtures.Role(DramaRoles.Wife),
                DramaFixtures.Role("other2", order: 2),
            ]);
        join = join with { Payload = join.Payload with { JoinPath = "invitation" } };

        var decision = AdvanceMatrix.Resolve(
            join,
            bindings,
            state,
            DramaFixtures.AdvanceResponsePolicy(),
            EncounterId.ForOpening(3, 1),
            encounterSceneNumber: 1);

        Assert.NotNull(decision);
        Assert.Equal(Sam, decision!.TargetAgentId);
        Assert.Equal("other2", decision.TargetRole);
        Assert.Empty(decision.AdditionalTargets ?? []);
        Assert.Contains(decision.Effects, effect => effect.Contains("encounter-joined", StringComparison.Ordinal)
            && effect.Contains("scene: 1", StringComparison.Ordinal)
            && effect.Contains("agent: 'sam'", StringComparison.Ordinal)
            && effect.Contains("by: 'becky'", StringComparison.Ordinal)
            && effect.Contains("path: 'invitation'", StringComparison.Ordinal));
    }

    [Fact]
    public void PerActConsentAndCompromisePairs_IncludeEveryDeclaredParticipant()
    {
        var wife = DramaFixtures.Agent(Wife, DramaRoles.Wife);
        var dean = WithDims(
            DramaFixtures.Agent(Dean, DramaRoles.Other),
            ("sex.libido", 85m), ("affect.arousal", 75m), ("disposition.conscience", 10m),
            ("disposition.boundaryFirmness", 10m), ("affect.guilt", 0m), ("drive.pursuit", 80m),
            ("need.attention", 70m));
        var sam = WithDims(
            DramaFixtures.Agent(Sam, "other2"),
            ("sex.libido", 0m), ("affect.arousal", 0m), ("disposition.conscience", 100m),
            ("disposition.boundaryFirmness", 100m), ("affect.guilt", 100m), ("drive.pursuit", 0m),
            ("need.attention", 0m));
        var husband = WithDims(
            DramaFixtures.Agent(Husband, DramaRoles.Husband),
            ("sex.libido", 0m), ("affect.arousal", 0m), ("disposition.conscience", 100m),
            ("disposition.boundaryFirmness", 100m), ("affect.guilt", 100m), ("drive.pursuit", 0m),
            ("need.attention", 0m));
        var state = DramaFixtures.View(DramaFixtures.State(
            agents: [wife, dean, sam, husband],
            dyads:
            [
                DramaFixtures.Dyad(Wife, Dean, attraction: 100m),
                DramaFixtures.Dyad(Wife, Sam, attraction: 0m),
                DramaFixtures.Dyad(Wife, Husband, attraction: 0m),
            ]));
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = Wife,
            [DramaRoles.Other] = Dean,
            ["other2"] = Sam,
            [DramaRoles.Husband] = Husband,
        };
        var act = Act("act.group-with-husband", ["wife", "other", "other2", "husband"]);
        act = act with
        {
            Payload = act.Payload with
            {
                GroupScene = true,
                GroupParticipants = ["wife", "other", "other2", "husband"],
            },
        };

        var failures = AdvanceMatrix.ActFailures(
            act,
            bindings,
            state.AllFacts(),
            state,
            DramaFixtures.AdvanceResponsePolicy());
        var responses = AdvanceMatrix.Resolve(act, bindings, state, DramaFixtures.AdvanceResponsePolicy());
        var compromisePairs = AdvanceMatrix.ActPairsFor(act, bindings);

        Assert.Contains(AdvanceMatrix.ResponseFailurePrefix + AdvanceResponse.Refuse + ":" + Husband, failures);
        Assert.NotNull(responses);
        Assert.Contains(responses!.AdditionalTargets!, target => target.TargetAgentId == Husband
            && target.Verdict == AdvanceResponse.Refuse);
        Assert.Equal(new[] { Dean, Sam, Husband }, compromisePairs.Select(pair => pair.OtherId));
    }

    private static StoryletEntry Act(string id, IReadOnlyList<string> roles)
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: DramaRoles.Wife,
            tags: ["ladder"],
            roles: roles.Select((role, index) => DramaFixtures.Role(role, order: index)).ToList(),
            effects: ["fact('intimacy-step', {a: wife, b: other, code: '2a', scene: 1}, channel: 'Private')"]);

    private static AgentRuntime WithDims(AgentRuntime agent, params (string Key, decimal Value)[] dimensions)
    {
        var values = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var (key, value) in dimensions)
        {
            values[key] = value;
        }

        return agent with { Dims = values };
    }
}
