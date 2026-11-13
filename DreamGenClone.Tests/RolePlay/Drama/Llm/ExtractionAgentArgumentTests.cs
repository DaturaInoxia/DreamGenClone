using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;

namespace DreamGenClone.Tests.RolePlay.Drama.Llm;

/// <summary>
/// The model writes characters as it sees them in the render - by display name, "Ken" - and a fact argument is typed
/// <c>Agent</c>. Before this, the argument was accepted as any non-empty string, so the name reached the commit's
/// fact-type effects, where <c>agent(a)</c> threw <c>DRAMA-CEL-003 agent 'Ken' does not exist</c> mid-step and the
/// session stopped. The parser now resolves the value to the agent id where it can.
/// </summary>
public sealed class ExtractionAgentArgumentTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";

    private static ExtractionParseContext Context()
    {
        var factType = DramaVerifyFixtures.FactType("fact.crossing", OutcomeClass.Crossing);
        return new ExtractionParseContext(
            [
                new ExtractionAgentContext(BeckyAgent, "Becky", FactProvenance.Prose),
                new ExtractionAgentContext(DeanAgent, "Dean", FactProvenance.Prose),
            ],
            [factType],
            ["kiss"]);
    }

    [Fact]
    public void Parse_ResolvesAnAgentArgumentWrittenAsADisplayName()
    {
        var json = "{\"facts\":[{\"agentId\":\"" + BeckyAgent + "\",\"factTypeId\":\"fact.crossing\","
            + "\"plannedCheckId\":\"kiss\",\"args\":{\"a\":\"Becky\",\"b\":\"Dean\"},\"channel\":\"Covert\","
            + "\"confidence\":0.7,\"evidenceSpan\":\"her hand finds his\"}]}";

        var parsed = ExtractionOutputParser.Parse(json, Context(), out var error);

        Assert.True(string.IsNullOrEmpty(error), error);
        Assert.NotNull(parsed);
        var fact = Assert.Single(parsed!.Facts);
        Assert.Empty(parsed.Discarded);
        Assert.Equal(BeckyAgent, fact.Args["a"]);
        Assert.Equal(DeanAgent, fact.Args["b"]);
    }

    [Fact]
    public void Parse_KeepsAnAgentArgumentThatIsAlreadyAnId()
    {
        var json = "{\"facts\":[{\"agentId\":\"" + BeckyAgent + "\",\"factTypeId\":\"fact.crossing\","
            + "\"plannedCheckId\":\"kiss\",\"args\":{\"a\":\"" + BeckyAgent + "\",\"b\":\"" + DeanAgent + "\"},"
            + "\"channel\":\"Covert\",\"confidence\":0.7,\"evidenceSpan\":\"her hand finds his\"}]}";

        var parsed = ExtractionOutputParser.Parse(json, Context(), out var error);

        Assert.True(string.IsNullOrEmpty(error), error);
        Assert.NotNull(parsed);
        var fact = Assert.Single(parsed!.Facts);
        Assert.Equal(BeckyAgent, fact.Args["a"]);
        Assert.Equal(DeanAgent, fact.Args["b"]);
    }
}
