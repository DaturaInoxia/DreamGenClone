using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.ModelManager;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;

namespace DreamGenClone.Tests.RolePlay.Drama.Llm;

/// <summary>
/// T-S2-37: recorded-fixture contract tests for the DramaVerifier client — a clean verdict, violations with evidence,
/// one repair of an unusable answer, and the missing-Model-Manager-row failure.
/// </summary>
public sealed class DramaVerifierClientTests
{
    private const string PassVerdict = """{"violations": []}""";

    private const string ViolationVerdict = """
        {"violations":[
          {"agentId":"becky","class":"Commitment","kind":"mustIncludeMissing",
           "evidence":"her hand never reaches the felt"}
        ]}
        """;

    private const string UnknownAgentVerdict = """
        {"violations":[
          {"agentId":"ken","class":"Commitment","kind":"mustIncludeMissing","evidence":"not a position"}
        ]}
        """;

    [Fact]
    public async Task Verify_CleanVerdict_ReturnsNoViolationsAndOneCall()
    {
        var completion = new ScriptedCompletionClient(PassVerdict);
        var client = new DramaVerifierClient(completion, new FixedModelResolver(AppFunction.DramaVerifier));

        var result = await client.VerifyAsync(Request());

        Assert.Empty(result.Violations);
        Assert.Equal(1, result.Attempts);
        var call = Assert.Single(result.Calls);
        Assert.Equal("DramaVerifier", call.Role);
        Assert.Equal("verifier", call.Purpose);
        Assert.Equal("session-1", call.SessionId);
        Assert.Equal("step-1", call.StepId);
    }

    [Fact]
    public async Task Verify_ViolationVerdict_ReturnsClassAndKindPrefixedEvidence()
    {
        var completion = new ScriptedCompletionClient(ViolationVerdict);
        var client = new DramaVerifierClient(completion, new FixedModelResolver(AppFunction.DramaVerifier));

        var result = await client.VerifyAsync(Request());

        var violation = Assert.Single(result.Violations);
        Assert.Equal("becky", violation.AgentId);
        Assert.Equal(VerificationClass.Commitment, violation.Class);
        Assert.StartsWith("mustIncludeMissing: ", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("her hand never reaches the felt", violation.Evidence, StringComparison.Ordinal);
        Assert.True(
            VerificationKinds.TrySplit(violation.Evidence, out var kind, out _),
            "the evidence must carry a kind prefix");
        Assert.Equal(VerificationKinds.MustIncludeMissing, kind);
    }

    [Fact]
    public async Task Verify_UnusableThenClean_DoesExactlyOneRepair()
    {
        var completion = new ScriptedCompletionClient("not json at all", PassVerdict);
        var client = new DramaVerifierClient(completion, new FixedModelResolver(AppFunction.DramaVerifier));

        var result = await client.VerifyAsync(Request());

        Assert.Empty(result.Violations);
        Assert.Equal(2, result.Attempts);
        Assert.Equal(2, result.Calls.Count);
        Assert.Equal("verifier", result.Calls[0].Purpose);
        Assert.Equal("verifier-repair", result.Calls[1].Purpose);
        Assert.Contains("Problems:", completion.Requests[1].User, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Verify_UnknownAgent_IsUnusableAndRepaired()
    {
        var completion = new ScriptedCompletionClient(UnknownAgentVerdict, PassVerdict);
        var client = new DramaVerifierClient(completion, new FixedModelResolver(AppFunction.DramaVerifier));

        var result = await client.VerifyAsync(Request());

        Assert.Empty(result.Violations);
        Assert.Equal(2, result.Calls.Count);
        Assert.Contains("not a rendering position", completion.Requests[1].User, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Verify_UnusableAfterOneRepair_ThrowsDramaVer001()
    {
        var completion = new ScriptedCompletionClient("not json", "still not json");
        var client = new DramaVerifierClient(completion, new FixedModelResolver(AppFunction.DramaVerifier));

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(() => client.VerifyAsync(Request()));

        Assert.Equal("DRAMA-VER-001", ex.Code);
        Assert.Equal(2, completion.Calls);
    }

    [Fact]
    public async Task Verify_MissingModelRow_ThrowsDramaCfg003WithoutCallingTheModel()
    {
        var completion = new ScriptedCompletionClient(PassVerdict);
        var client = new DramaVerifierClient(
            completion,
            new FixedModelResolver(AppFunction.DramaVerifier, throwMissingRow: true));

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(() => client.VerifyAsync(Request()));

        Assert.Equal("DRAMA-CFG-003", ex.Code);
        Assert.Equal(0, completion.Calls);
    }

    [Fact]
    public async Task Verify_NoRenderingPosition_ThrowsDramaCfg002()
    {
        var completion = new ScriptedCompletionClient(PassVerdict);
        var client = new DramaVerifierClient(completion, new FixedModelResolver(AppFunction.DramaVerifier));
        var request = new VerifierRequest("session-1", "step-1", [], []);

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(() => client.VerifyAsync(request));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Equal(0, completion.Calls);
    }

    private static VerifierRequest Request()
    {
        var contract = DramaVerifyFixtures.Contract("becky", mustInclude: ["her hand on the felt"]);
        return new VerifierRequest(
            "session-1",
            "step-1",
            [
                new VerifierPosition(
                    "becky",
                    contract,
                    "<public>She leans in and holds his gaze across the table.</public>",
                    "You sit at the green table with Dean; Ken is across the room."),
            ],
            [DramaVerifyFixtures.Check()]);
    }
}
