using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

namespace DreamGenClone.Tests.RolePlay.Drama.Llm;

/// <summary>
/// T-S2-38: recorded-fixture contract tests for the DramaExtraction client — a planned outcome confirmation, a
/// prose-originated fact, operator provenance, one repair of an unusable answer, and the missing-row failure.
/// </summary>
public sealed class DramaExtractionClientTests
{
    private const string ValidFacts = """
        {"facts":[
          {"agentId":"becky","factTypeId":"fact.crossing","plannedCheckId":"kiss",
           "args":{"a":"becky","b":"dean"},"channel":"Covert","confidence":0.7,
           "evidenceSpan":"her fingertips find his knee beneath the table"}
        ]}
        """;

    private const string ProseOnlyFacts = """
        {"facts":[
          {"agentId":"becky","factTypeId":"fact.perception","plannedCheckId":null,
           "args":{"a":"becky","b":"dean"},"channel":"Public","confidence":0.6,
           "evidenceSpan":"nobody notices her hand resting on the green felt"}
        ]}
        """;

    private const string OutOfCatalogFacts = """
        {"facts":[
          {"agentId":"becky","factTypeId":"fact.not-in-the-catalog","plannedCheckId":null,
           "args":{"a":"becky"},"channel":"Public","confidence":0.6,"evidenceSpan":"something"}
        ]}
        """;

    /// <summary>A verdict accepting a prose-originated claim, and one refusing it as a misreading.</summary>
    private const string ProseClaimConfirmed = """{"establishes": true, "reason": "the passage shows it happening"}""";

    private const string ProseClaimRefuted = """{"establishes": false, "reason": "the passage is atmosphere"}""";

    [Fact]
    public async Task Extract_ValidFacts_ReturnsConfirmedPlannedOutcome()
    {
        var completion = new ScriptedCompletionClient(ValidFacts);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request());

        Assert.Equal(1, result.Attempts);
        var fact = Assert.Single(result.Facts);
        Assert.Equal("becky", fact.AgentId);
        Assert.Equal("fact.crossing", fact.FactTypeId);
        Assert.Equal("kiss", fact.PlannedCheckId);
        Assert.Equal(FactChannels.Covert, fact.Channel);
        Assert.Equal(FactProvenance.Prose, fact.Provenance);
        Assert.Equal(0.7m, fact.Confidence);
        Assert.Equal("becky", fact.Args["a"]);

        var call = Assert.Single(result.Calls);
        Assert.Equal("DramaExtraction", call.Role);
        Assert.Equal("extraction", call.Purpose);
    }

    [Fact]
    public async Task Extract_ProseOriginatedFact_CarriesProseProvenance()
    {
        var completion = new ScriptedCompletionClient(ProseOnlyFacts, ProseClaimConfirmed);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request());

        var fact = Assert.Single(result.Facts);
        Assert.Null(fact.PlannedCheckId);
        Assert.Equal(FactProvenance.Prose, fact.Provenance);
    }

    [Fact]
    public async Task Extract_OperatorPosition_CarriesOperatorProvenance()
    {
        var completion = new ScriptedCompletionClient(ProseOnlyFacts, ProseClaimConfirmed);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request(operatorControl: true));

        var fact = Assert.Single(result.Facts);
        Assert.Equal(FactProvenance.Operator, fact.Provenance);
    }

    [Fact]
    public async Task Extract_OutOfCatalogThenValid_DoesExactlyOneRepair()
    {
        var completion = new ScriptedCompletionClient(OutOfCatalogFacts, ValidFacts);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request());

        Assert.Equal(2, result.Attempts);
        Assert.Equal(2, result.Calls.Count);
        Assert.Equal("extraction-repair", result.Calls[1].Purpose);
        Assert.Contains("Problems:", completion.Requests[1].User, StringComparison.Ordinal);
        Assert.Equal("kiss", Assert.Single(result.Facts).PlannedCheckId);
    }

    [Fact]
    public async Task Extract_UnusableAfterOneRepair_ThrowsDramaExt001()
    {
        var completion = new ScriptedCompletionClient("no json", "still no json");
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(() => client.ExtractAsync(Request()));

        Assert.Equal("DRAMA-EXT-001", ex.Code);
        Assert.Equal(2, completion.Calls);
    }

    [Fact]
    public async Task Extract_TextureFactTypeInRequest_ThrowsDramaCfg002()
    {
        var completion = new ScriptedCompletionClient(ValidFacts);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => client.ExtractAsync(Request(textureFactType: true)));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Equal(0, completion.Calls);
    }

    [Fact]
    public async Task Extract_MissingModelRow_ThrowsDramaCfg003WithoutCallingTheModel()
    {
        var completion = new ScriptedCompletionClient(ValidFacts);
        var client = new DramaExtractionClient(
            completion,
            new FixedModelResolver(AppFunction.DramaExtraction, throwMissingRow: true));

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(() => client.ExtractAsync(Request()));

        Assert.Equal("DRAMA-CFG-003", ex.Code);
        Assert.Equal(0, completion.Calls);
    }

    private static ExtractionRequest Request(
        bool operatorControl = false, bool textureFactType = false, string? renderText = null)
    {
        var crossing = DramaVerifyFixtures.FactType("fact.crossing", OutcomeClass.Crossing);
        var perception = DramaVerifyFixtures.FactType("fact.perception", OutcomeClass.Perception);
        var texture = DramaVerifyFixtures.FactType("fact.texture", null, FactCategory.Texture);

        var factTypes = new List<FactTypeEntry> { crossing, perception };
        if (textureFactType)
        {
            factTypes.Add(texture);
        }

        var control = operatorControl ? AgentControl.Operator : AgentControl.Engine;

        renderText ??= "<public>She leans in. Nobody notices her hand resting on the green felt.</public>";

        return new ExtractionRequest(
            "session-1",
            "step-1",
            1,
            300,
            [
                new ExtractionPosition("becky", "Becky", control, renderText),
            ],
            [DramaVerifyFixtures.Check()],
            factTypes);
    }

    /// <summary>
    /// A prose-originated claim is an accusation, not an observation. When the verdict refuses it the fact is dropped,
    /// so a misreading no longer fails a step - and the refusal is journaled, so the operator can see it happened.
    /// </summary>
    [Fact]
    public async Task Extract_MisreadProseClaim_IsDiscardedWhenTheVerdictRefusesIt()
    {
        var completion = new ScriptedCompletionClient(ProseOnlyFacts, ProseClaimRefuted);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request());

        Assert.Empty(result.Facts);
        Assert.Contains(result.Calls, call => call.Purpose == "extraction-adjudication");
    }

    /// <summary>
    /// A claim whose quoted evidence is not in the render is about text that is not there. It dies on the deterministic
    /// gate, before spending a verdict call.
    /// </summary>
    [Fact]
    public async Task Extract_UngroundedProseClaim_IsDiscardedWithoutAVerdictCall()
    {
        var completion = new ScriptedCompletionClient(ProseOnlyFacts);
        var client = new DramaExtractionClient(completion, new FixedModelResolver(AppFunction.DramaExtraction));

        var result = await client.ExtractAsync(Request(renderText: "<public>She leans in.</public>"));

        Assert.Empty(result.Facts);
        Assert.DoesNotContain(result.Calls, call => call.Purpose == "extraction-adjudication");
    }
}
