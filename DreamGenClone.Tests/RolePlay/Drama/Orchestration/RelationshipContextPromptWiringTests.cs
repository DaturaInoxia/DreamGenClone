using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// D-619: the relationship origin context reaches the shared scene writer through the real step path - pinned
/// OriginType rows -> DramaStepCatalog.OriginWriterNotes -> RelationshipContext.Build -> ScenePromptRequest -> the
/// scene prompt's RELATIONSHIPS section. A head state whose dyads carry origins and whose cast is present renders the
/// notes; the fixture catalog's origin map is loaded from the pinned rows.
/// </summary>
public sealed class RelationshipContextPromptWiringTests
{
    [Fact]
    public async Task ScenePrompt_CarriesTheRelationshipOriginNotesFromCommittedDyads()
    {
        var head = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", DramaRoles.Wife, characterDefinitionId: "char.becky") with { DisplayName = "Becky" },
                DramaFixtures.Agent("dean", DramaRoles.Other, characterDefinitionId: "char.dean") with { DisplayName = "Dean" },
                DramaFixtures.Agent(
                    "ken",
                    DramaRoles.Husband,
                    control: AgentControl.Operator,
                    characterDefinitionId: "char.ken") with { DisplayName = "Ken" },
            ],
            dyads:
            [
                DramaFixtures.Dyad("becky", "dean") with { OriginTypeId = "origin.wife-friend" },
                DramaFixtures.Dyad("dean", "becky") with { OriginTypeId = "origin.wife-friend" },
                DramaFixtures.Dyad("ken", "dean") with { OriginTypeId = "origin.friends-husband" },
            ],
            clockMinute: 0,
            stepIndex: 1);

        await using var harness = await DramaStepHarness.CreateWithStateAndPolicyAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk()],
            head,
            DramaVerifyFixtures.Policy(maxRepairs: 0, presence: VerifierAction.AcceptWithDeviation),
            factTypes: null,
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var step = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.True(step.Status != DramaStepStatus.Failed, step.FailureCode + ": " + step.FailureMessage);

        var scene = Assert.Single(
            harness.Completion.Requests,
            request => request.System.Contains("single scene that everyone present", StringComparison.Ordinal));
        var section = Section(scene.User, "## RELATIONSHIPS");
        Assert.Contains("The wife's friend:", section, StringComparison.Ordinal);
        Assert.Contains("an old friendship, not a first meeting", section, StringComparison.Ordinal);
        Assert.Contains("A friend of both:", section, StringComparison.Ordinal);
        Assert.DoesNotContain("B-193", section, StringComparison.Ordinal);
    }

    private static string Section(string prompt, string heading)
    {
        var start = prompt.IndexOf(heading, StringComparison.Ordinal);
        Assert.True(start >= 0, $"the prompt carries no '{heading}' section");
        var rest = prompt[(start + heading.Length)..];
        var end = rest.IndexOf("\n## ", StringComparison.Ordinal);
        return end < 0 ? rest : rest[..end];
    }
}
