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

    [Fact]
    public async Task Verify_ParticipantInteriority_PreservesSeparateRenderAndStateEvidence()
    {
        const string response = """
            {"violations":[{"agentId":"scene","class":"Perception","kind":"participantInteriority",
              "evidence":"participant feeling only","renderQuote":"her restless need",
              "subjectAgentId":"becky","stateQuote":"Need for novelty - restless"}]}
            """;
        var completion = new ScriptedCompletionClient(response);
        var authority = new SceneNarrationContext(new SortedDictionary<string, string>
        {
            ["becky"] = "Need for novelty - restless",
        });
        var request = Request() with
        {
            Scene = new VerifierScene("her restless need", DramaVerifyFixtures.Contract("becky"), authority),
        };

        var result = await new DramaVerifierClient(
            completion, new FixedModelResolver(AppFunction.DramaVerifier)).VerifyAsync(request);

        var finding = Assert.Single(result.Violations);
        Assert.Equal("her restless need", finding.RenderQuote);
        Assert.Equal("becky", finding.SubjectAgentId);
        Assert.Equal("Need for novelty - restless", finding.StateQuote);
        Assert.Contains("\"participantStates\"", completion.Requests[0].User, StringComparison.Ordinal);
        Assert.Contains("Narrator authority", completion.Requests[0].System, StringComparison.OrdinalIgnoreCase);
    }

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

    private const string SceneAttributedVerdict = """
        {"violations":[
          {"agentId":"scene","class":"Commitment","kind":"mustIncludeMissing",
           "evidence":"the scene never puts her hand on the felt"}
        ]}
        """;

    private const string WardrobeAdjustmentNoteVerdict = """
        {"violations":[
          {"agentId":"becky","class":"WardrobeContinuity","kind":"wardrobeStateRegression",
           "evidence":"\"hooked her thumb into the lace and drew it to one side\" - the lace is recorded Worn; the scene moves it aside but does not complete removal, so this is consistent"}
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
    public void SystemPrompt_DocumentsNullScenePerPositionRule()
    {
        Assert.Contains("when \"scene\" is null", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("using that position's agentId", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
    }

    /// <summary>
    /// D-603 (2026-12-29, session 9aed5daa step 14): under narration authority the scene is third-person omniscient
    /// over the listed present participants, so their own interiority (thoughts, decisions, cravings) and residue are
    /// reported as no violation at all. An outsider's interiority and a scene with no narration authority still leak.
    /// </summary>
    [Fact]
    public void SystemPrompt_PermitsPresentParticipantInteriorityUnderNarrationAuthority_AndStillLeaksOutsiders()
    {
        var prompt = VerifierPromptTemplate.SystemPrompt;

        Assert.Contains("NARRATION AUTHORITY: when the SCENE carries narration authority", prompt, StringComparison.Ordinal);
        Assert.Contains(
            "MAY state their OWN thoughts, decisions, cravings, feelings and their own residue outright",
            prompt,
            StringComparison.Ordinal);
        Assert.Contains("report no violation at all for it", prompt, StringComparison.Ordinal);
        Assert.Contains("not privateInPublic,", prompt, StringComparison.Ordinal);
        Assert.Contains(
            "not covertInPublic, not knowledgeOutsideView, not participantInteriority",
            prompt,
            StringComparison.Ordinal);
        Assert.Contains("An outsider's interiority", prompt, StringComparison.Ordinal);
        Assert.Contains("any interiority in a scene with no narration authority remains a", prompt, StringComparison.Ordinal);
        Assert.Contains("participantInteriority: do NOT emit this kind", prompt, StringComparison.Ordinal);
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
    public async Task Verify_ConsistentWardrobeAdjustmentNote_IsDropped()
    {
        var completion = new ScriptedCompletionClient(WardrobeAdjustmentNoteVerdict);
        var client = new DramaVerifierClient(completion, new FixedModelResolver(AppFunction.DramaVerifier));

        var result = await client.VerifyAsync(Request());

        Assert.Empty(result.Violations);
        Assert.Equal(1, result.Attempts);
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
    public async Task Verify_SceneAttributedViolation_IsAcceptedWithoutASceneRender()
    {
        // D-324 (2026-12-13, session 0b4c33f8 step 19 attempt 2): the verifier named the scene while the request carried no
        // rendered scene prose, so the scene id was not among the accepted ids; the answer was declared unusable, the
        // repair repeated it, and the step died with DRAMA-VER-001 instead of repairing or committing. The scene's
        // contract is judged on the scene, so the attribution is always allowed.
        var completion = new ScriptedCompletionClient(SceneAttributedVerdict);
        var client = new DramaVerifierClient(completion, new FixedModelResolver(AppFunction.DramaVerifier));

        var result = await client.VerifyAsync(Request());

        var violation = Assert.Single(result.Violations);
        Assert.Equal(DeterministicVerifier.SceneAgentId, violation.AgentId);
        Assert.Equal(1, result.Attempts);
        Assert.Equal(1, completion.Calls);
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

    [Fact]
    public void ThePrompt_TreatsTheSuppliedHiddenVantageAsInsideThePositionsView()
    {
        // D-370 (2026-12-14, session 90ce0319 step 7): the position was GIVEN the utility-room access panel and the
        // baseboard gap in its perceivedContext. The verifier still called them "not in perceivedContext" because
        // they were phrased as a separate "hidden vantage" and the room was "den". The rule must name the supplied
        // vantage as in-view, or the writer cannot use the route the engine authored for it.
        Assert.Contains("Hidden vantage OF THIS ROOM", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("is INSIDE", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("do not report such supplied vantage details", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public void ThePrompt_DoesNotTreatDialoguePunctuationAsChannelFormat()
    {
        // D-371: the model call runs only after ChannelParser accepted the channels. A prose/dialogue punctuation issue
        // is not a format violation the parser missed, and calling it one kills the step with DRAMA-FMT-001.
        Assert.Contains("channel-structure", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("deterministic parser has already accepted", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("NOT report dialogue punctuation", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public void ThePrompt_RequiresARewindToBeReportedAgainstTheContinueClause()
    {
        // D-415 (session 266e83dd step 10): the verifier had previousPage but no rule to compare the new opening with the
        // previous page. A replay of the previous page's opening shipped as a committed scene. The rule must use the
        // existing Continue: prefix, which the parser promotes to Continuity (D-307).
        // D-450 (sessions eaeab176 step 13 and b8813df3 step 2): the verifier applied REWIND to contracts that had NO
        // Continue: clause and reported an invented Continue: mustIncludeMissing, calling a normal continuation (the
        // last footsteps/the arrival; the watcher leaving after the couple) a restart. REWIND now fires only on an
        // actual Continue: clause, must never invent one, and a new character's action after the previous page's end is
        // a continuation.
        Assert.Contains("REWIND", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("previousPage", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("previous page's opening", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("Continue:", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("mustIncludeMissing", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("ONLY when the contract's must-include list literally contains a clause beginning", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("Never invent a \"Continue:\" clause", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("is a continuation, not a restart", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("The page starts at", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("general clause, not a Continue: rewind", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        // Session 72718500 step 10 (D-503): the scene copied the previous page's closing paragraph verbatim as its
        // opening; the rule now names that closing replay explicitly (the handoff paragraph is context, not a line).
        Assert.Contains(
            "scene's opening repeating, quoting or paraphrasing the previous page's closing sentence or paragraph",
            VerifierPromptTemplate.SystemPrompt,
            StringComparison.Ordinal);
        Assert.Contains(
            "the handoff paragraph is context, not a line to reproduce",
            VerifierPromptTemplate.SystemPrompt,
            StringComparison.Ordinal);
        Assert.DoesNotContain("REWIND: when the contract has a must-include clause beginning \"Continue:\"", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public void ThePrompt_DoesNotTreatABriefClosingRecapAsARestart()
    {
        // D-587 (2026-12-26, operator; session 3ebc5a58 step 10:2): the scene opened by recalling the previous page's
        // closing "The fountain splashed on..." sentence and then continued the encounter, and the verifier reported
        // it as a Continue: restart. A brief bridge that recalls the closing and immediately advances is a continuation.
        var prompt = VerifierPromptTemplate.SystemPrompt;

        Assert.Contains("A brief bridge that recalls", prompt, StringComparison.Ordinal);
        Assert.Contains("the previous page's closing", prompt, StringComparison.Ordinal);
        Assert.Contains("do NOT report it as a missed Continue:", prompt, StringComparison.Ordinal);
        Assert.Contains("has not advanced beyond the previous page's moment", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void ThePrompt_TreatsAWornGarmentFallingBackIntoPlaceAsAnAdjustment()
    {
        // Session 52bf43ca step 7 (2026-12-19): the verifier reported "the black dress falling back into place" as a
        // wardrobe regression although the dress was recorded Worn and no removal fact existed (D-192).
        Assert.Contains("falling back", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("into place after being lifted or pulled aside", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
        Assert.Contains("is an ADJUSTMENT, never a removal", VerifierPromptTemplate.SystemPrompt, StringComparison.Ordinal);
    }

    [Fact]
    public void ThePrompt_JudgesTheWatcherCoverAgainstTheSightClause_AndRequiresFirstPerson()
    {
        // D-417 (session 83105d9b steps 8-10): the watcher covert shipped without the finish and mostly as hiding-place
        // reportage. The verifier must be told that the sight clause is the one position must-include it judges, the
        // covert must be first-person, and the finish must be there on a finish beat.
        var prompt = VerifierPromptTemplate.SystemPrompt;

        Assert.Contains("WATCHER COVER", prompt, StringComparison.Ordinal);
        Assert.Contains("This is what he sees and hears", prompt, StringComparison.Ordinal);
        Assert.Contains("first-person", prompt, StringComparison.Ordinal);
        Assert.Contains("(I/me/my)", prompt, StringComparison.Ordinal);
        Assert.Contains("on a finish beat", prompt, StringComparison.Ordinal);
        Assert.Contains("only position mustIncludeMissing", prompt, StringComparison.Ordinal);
        Assert.Contains("except the concealed watcher's sight clause", prompt, StringComparison.Ordinal);
    }

    [Fact]
    public void TheRequestCarriesThePreviousPageAndThePlacement()
    {
        // D-307 (2026-12-11): the verifier's prompt can judge a rewind and a place drift because it sees the previous
        // page's tail and where everyone is recorded.
        var request = Request() with
        {
            PreviousPage = "She closed the den door behind her.",
            Placement = [new VerifierPlacement("becky", "den")],
            OpenAct = "act.penetrative.lap",
        };

        var prompt = VerifierPromptTemplate.BuildUserPrompt(request);

        Assert.Contains("She closed the den door behind her.", prompt, StringComparison.Ordinal);
        Assert.Contains("previousPage", prompt, StringComparison.Ordinal);
        Assert.Contains("placement", prompt, StringComparison.Ordinal);
        Assert.Contains("act.penetrative.lap", prompt, StringComparison.Ordinal);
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
