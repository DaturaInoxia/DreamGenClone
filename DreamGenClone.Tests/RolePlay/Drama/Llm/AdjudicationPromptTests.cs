using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

namespace DreamGenClone.Tests.RolePlay.Drama.Llm;

/// <summary>
/// D-160 T0.1 (2026-12-02). Prose session <c>9373e52d</c> step 5: the extractor correctly reported an appointment as
/// <c>planned</c> + <c>decided</c>, and the adjudicator threw both away — "no planned event between them is shown
/// occurring", "the passage shows Becky deferring … not deciding anything". The judge was handed only the fact-type id,
/// so it asked whether the future meeting HAPPENED; a commitment is made by the words, and a deferred answer is an
/// answer. These are prompt-contract tests: they assert what the model is told, because the suite runs no live model.
/// </summary>
public sealed class AdjudicationPromptTests
{
    private const string Appointment =
        "Ask me at two in the morning when the punch has done its work.";

    [Fact]
    public void SystemPrompt_NamesCommitmentsAsEstablishedByTheUtterance()
    {
        var prompt = AdjudicationPromptTemplate.SystemPrompt;

        Assert.Contains("COMMITMENT", prompt, StringComparison.Ordinal);
        Assert.Contains("promise", prompt, StringComparison.Ordinal);
        Assert.Contains("appointment", prompt, StringComparison.Ordinal);
        Assert.Contains("deferred answer is still an answer", prompt, StringComparison.Ordinal);

        // The strict reading that already guards misreadings must survive for every other kind of claim.
        Assert.Contains("a rule of a game", prompt, StringComparison.Ordinal);
        Assert.Contains("For every other kind of claim", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildUserPrompt_CarriesTheFactTypesOwnDefinitionAndOutcomeClass()
    {
        const string definition = "A future was promised, with a concrete when.";
        var factType = new FactTypeEntry(
            "planned",
            new FactType(
                FactCategory.LoadBearing,
                FactObservability.Observable,
                OutcomeClass.Commitment,
                [new FactArg("a", FactArgType.Agent, true), new FactArg("when", FactArgType.Text, true)],
                [],
                [],
                false,
                definition));
        var fact = new ExtractedFact(
            "becky",
            "planned",
            FactProvenance.Prose,
            "Public",
            null,
            new SortedDictionary<string, object>(StringComparer.Ordinal),
            0.8m,
            Appointment);

        var prompt = AdjudicationPromptTemplate.BuildUserPrompt(fact, factType, Appointment);

        Assert.Contains("\"definition\":\"" + definition + "\"", prompt, StringComparison.Ordinal);
        Assert.Contains("\"outcomeClass\":\"Commitment\"", prompt, StringComparison.Ordinal);
        Assert.Contains("\"claim\"", prompt, StringComparison.Ordinal);
        Assert.Contains(Appointment, prompt, StringComparison.Ordinal);
    }
}
