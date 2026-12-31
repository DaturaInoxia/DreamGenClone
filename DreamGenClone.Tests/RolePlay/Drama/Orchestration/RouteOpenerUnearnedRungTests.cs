using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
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
    public async Task RouteOpener_WithUnearnedRung_StillCommitsItsSceneOpenWithAnEncounterId()
    {
        var routeOpener = DramaFixtures.MakeStorylet(
            "route.test.cover",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            tags: ["content:route", "content:concealment", "agenda:conceal"],
            effects: ["fact('cover', {a: wife, b: other, kind: 'table'}, channel: 'Private')"],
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
                "cover",
                new FactType(
                    FactCategory.LoadBearing,
                    FactObservability.Observable,
                    OutcomeClass.Perception,
                    [
                        new FactArg("a", FactArgType.Agent, true),
                        new FactArg("b", FactArgType.Agent, true),
                        new FactArg("kind", FactArgType.Tag, false),
                    ],
                    [],
                    [],
                    false,
                    "test cover")),
            DramaFixtures.MakeFactType("scene-open"),
            DramaFixtures.MakeFactType("encounter-frame"),
            DramaFixtures.MakeFactType("speech-mode"),
        ];
}
