using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// D-620: since D-589 an encounter opens on its ROUTE fact (slipped-away/cover) or finish, never on an act's rung. A
/// route opener whose prose misses its own must-include clause is accepted as a Commitment deviation and its rung is
/// withheld, but the route fact itself commits and the scene still opens. The orchestrator must keep the plan's
/// encounter identity for that beat; clearing it wrote a scene-open with no durable encounter id (DRAMA-CFG-003).
/// </summary>
public sealed class RouteOpenerUnearnedRungTests
{
    [Fact]
    public void IndependentCoverAndTalkSlip_DoNotOpenEncounterByRouteFact()
    {
        var cover = DramaFixtures.MakeStorylet(
            "cover.pair.take",
            effects: ["fact('cover', {a: wife, b: other, kind: 'table', scope: 'facade'}, channel: 'Private')"]);
        var talk = DramaFixtures.MakeStorylet(
            "brief.slip-away.talk",
            effects: ["fact('slipped-away', {a: wife, b: other, how: 'talk'}, channel: 'Public')"]);

        Assert.False(ActRungs.WritesRouteOpener(cover.Payload));
        Assert.False(ActRungs.WritesRouteOpener(talk.Payload));
    }

    [Fact]
    public void PrivateCommitmentAndWillingSlip_OpenByRouteFact()
    {
        var privateCommitment = DramaFixtures.MakeStorylet(
            "world.commit.a-private-room",
            effects: ["fact('private-room-committed', {a: wife, b: other}, channel: 'Private')"]);
        var willingSlip = DramaFixtures.MakeStorylet(
            "brief.slip-away",
            effects: ["fact('slipped-away', {a: wife, b: other, how: 'slipped'}, channel: 'Public')"]);

        Assert.True(ActRungs.WritesRouteOpener(privateCommitment.Payload));
        Assert.True(ActRungs.WritesRouteOpener(willingSlip.Payload));
    }

    [Fact]
    public async Task RouteOpener_WithUnearnedRung_StillCommitsItsSceneOpenWithAnEncounterId()
    {
        var routeOpener = DramaFixtures.MakeStorylet(
            "route.test.private-commit",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            tags: ["content:route", "content:concealment", "agenda:conceal"],
            effects: ["fact('private-room-committed', {a: wife, b: other}, channel: 'Private')"],
            checks: [],
            contract: new StoryletContract(
                ["the moon turns green"],
                [],
                "Stop once the cover is taken.",
                []));

        await using var harness = await DramaStepHarness.CreateWithStateAndPolicyAsync(
            maxRepairs: 0,
            [routeOpener],
            DramaFixtures.State(
                agents:
                [
                    DramaFixtures.Agent("becky", DramaRoles.Wife, characterDefinitionId: "char.becky"),
                    DramaFixtures.Agent("dean", DramaRoles.Other, characterDefinitionId: "char.dean"),
                    DramaFixtures.Agent(
                        "ken",
                        DramaRoles.Husband,
                        control: AgentControl.Operator,
                        characterDefinitionId: "char.ken"),
                ],
                dyads: [DramaFixtures.Dyad("becky", "dean")],
                clockMinute: 0,
                stepIndex: 1),
            DramaVerifyFixtures.Policy(
                maxRepairs: 0,
                commitment: VerifierAction.AcceptWithDeviation,
                presence: VerifierAction.AcceptWithDeviation),
            factTypes: RouteFactTypes(),
            DramaStepHarness.RenderText,
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        using var facts = JsonDocument.Parse(step.FactsJson!);
        var open = Assert.Single(
            facts.RootElement.EnumerateArray(),
            fact => fact.GetProperty("factTypeId").GetString() == "scene-open");
        var args = open.GetProperty("args");
        Assert.True(args.TryGetProperty("encounter", out var encounterId), "scene-open has no durable encounter id");
        Assert.False(string.IsNullOrWhiteSpace(encounterId.GetString()));
        Assert.Contains("\"encounter\"", step.PlanJson!, StringComparison.Ordinal);
    }

    private static IReadOnlyList<FactTypeEntry> RouteFactTypes()
        =>
        [
            new(
                "private-room-committed",
                new FactType(
                    FactCategory.Texture,
                    FactObservability.Observable,
                    OutcomeClass.Perception,
                    [
                        new FactArg("a", FactArgType.Agent, true),
                        new FactArg("b", FactArgType.Agent, true),
                    ],
                    [],
                    [],
                    false,
                    "test private-room commitment")),
            DramaFixtures.MakeFactType("scene-open"),
            DramaFixtures.MakeFactType("encounter-frame"),
            DramaFixtures.MakeFactType("speech-mode"),
        ];
}
