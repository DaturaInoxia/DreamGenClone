using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Llm;

/// <summary>
/// D-455: the extraction prompt must name the fact types that can confirm a planned check, so the model cannot use the
/// check id itself (session `123e86c7` step 16 returned `factTypeId:"composure"`, which the pack does not define, and
/// the composure branch was withheld).
/// </summary>
public sealed class CheckOutcomeExtractionPromptTests
{
    [Fact]
    public void ThePrompt_NamesTheFactTypesThatConfirmThePlannedCheck_AndForbidsTheCheckIdAsAFactType()
    {
        var request = new ExtractionRequest(
            "session-1",
            "step-16",
            16,
            177,
            [new ExtractionPosition("becky", "Becky", AgentControl.Engine, "prose", string.Empty, "prose")],
            [new ResolvedCheck(
                "composure",
                OutcomeClass.Disclosure,
                "becky",
                new PropensityTerms(0.5m, 1m, 0.5m),
                0.3m,
                "lands")],
            [],
            Locations: DramaFixtures.Locations(),
            OutcomeFactTypes: new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
            {
                ["composure"] = ["alibi", "returned-composed"],
            });

        var prompt = ExtractionPromptTemplate.BuildUserPrompt(request);

        Assert.Contains("\"outcomeFactTypes\":[\"alibi\",\"returned-composed\"]", prompt, StringComparison.Ordinal);
        Assert.Contains("The checkId is never a fact type", ExtractionPromptTemplate.SystemPrompt, StringComparison.Ordinal);
    }
}
