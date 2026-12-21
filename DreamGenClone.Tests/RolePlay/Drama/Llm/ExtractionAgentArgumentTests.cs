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

    /// <summary>
    /// The measured crash: session <c>840bd051</c> step 17, a <c>ladder.1a</c> beat whose rendering positions were Becky
    /// and Dean and whose prose had Ken watching. Extraction reported <c>forbidden-touch(a="Ken")</c>, Ken had no
    /// rendering position, the name was left unresolved, and the commit's fact-type effects threw
    /// <c>DRAMA-CEL-003 agent 'Ken' does not exist</c> - killing the step over one fact argument.
    /// <para>
    /// The resolution now covers the whole cast, not only the beat's positions, so the fact names Ken's id and commits
    /// normally. Ken is present in the room; he simply has nothing to say in this beat.
    /// </para>
    /// </summary>
    [Fact]
    public void Parse_ResolvesAnAgentWhoIsInTheCastButHasNoRenderingPosition()
    {
        const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

        var json = "{\"facts\":[{\"agentId\":\"" + BeckyAgent + "\",\"factTypeId\":\"fact.crossing\","
            + "\"plannedCheckId\":\"kiss\",\"args\":{\"a\":\"Ken\",\"b\":\"" + DeanAgent + "\"},\"channel\":\"Public\","
            + "\"confidence\":0.7,\"evidenceSpan\":\"Ken watched them\"}]}";

        var parsed = ExtractionOutputParser.Parse(json, ContextWithCast(KenAgent), out var error);

        Assert.True(string.IsNullOrEmpty(error), error);
        Assert.NotNull(parsed);
        var fact = Assert.Single(parsed!.Facts);
        Assert.Equal(KenAgent, fact.Args["a"]);
        Assert.Empty(parsed.Discarded);
    }

    /// <summary>The same shape, but the name is in nobody's cast: it stays as written, for the commit to refuse by name.</summary>
    [Fact]
    public void Parse_LeavesANameNoPositionAndNoCastEntryKnows()
    {
        var json = "{\"facts\":[{\"agentId\":\"" + BeckyAgent + "\",\"factTypeId\":\"fact.crossing\","
            + "\"plannedCheckId\":\"kiss\",\"args\":{\"a\":\"A Stranger\",\"b\":\"" + DeanAgent + "\"},"
            + "\"channel\":\"Public\",\"confidence\":0.7,\"evidenceSpan\":\"a stranger watched them\"}]}";

        var parsed = ExtractionOutputParser.Parse(json, Context(), out var error);

        Assert.True(string.IsNullOrEmpty(error), error);
        Assert.NotNull(parsed);
        var fact = Assert.Single(parsed!.Facts);
        Assert.Equal("A Stranger", fact.Args["a"]);
    }

    private static ExtractionParseContext ContextWithCast(string kenAgent)
    {
        var factType = DramaVerifyFixtures.FactType("fact.crossing", OutcomeClass.Crossing);
        return new ExtractionParseContext(
            [
                new ExtractionAgentContext(BeckyAgent, "Becky", FactProvenance.Prose),
                new ExtractionAgentContext(DeanAgent, "Dean", FactProvenance.Prose),
            ],
            [factType],
            ["kiss"],
            Cast:
            [
                new ExtractionAgentContext(BeckyAgent, "Becky", FactProvenance.Prose),
                new ExtractionAgentContext(DeanAgent, "Dean", FactProvenance.Prose),
                new ExtractionAgentContext(kenAgent, "Ken", FactProvenance.Prose),
            ]);
    }
}
