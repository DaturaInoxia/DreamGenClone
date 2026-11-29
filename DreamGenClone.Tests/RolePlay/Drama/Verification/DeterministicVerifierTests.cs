using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Verification;

/// <summary>
/// T-S2-37: table-style coverage of the deterministic verifier — one test per violation class, plus the passing render
/// and the operator-position rules (ARCHITECTURE-V2 section 13).
/// </summary>
public sealed class DeterministicVerifierTests
{
    private const string ValidRender =
        "<public>She leans in and holds his gaze across the table while the game goes on around them and nobody "
        + "notices her hand resting on the green felt.</public>\n"
        + "<covert id=\"touch\">her fingertips find his knee beneath the table</covert>\n"
        + "<private>her pulse is loud in her ears</private>";

    [Fact]
    public void ValidRender_HasNoViolations()
    {
        var violations = Verify(Contract(covertActionIds: ["touch"]), ValidRender);

        Assert.Empty(violations);
    }

    [Fact]
    public void UnparseableRender_IsFormatViolation()
    {
        var violations = Verify(Contract(), "no channel tags at all");

        Assert.NotEmpty(violations);
        Assert.All(violations, violation => Assert.Equal(VerificationClass.Format, violation.Class));
        Assert.Contains(violations, violation => violation.Evidence.Contains("CH-001", StringComparison.Ordinal));
        Assert.All(violations, violation =>
            Assert.StartsWith("format: ", violation.Evidence, StringComparison.Ordinal));
    }

    [Fact]
    public void ShortRender_IsStyleViolation()
    {
        var violations = Verify(Contract(), "<public>Too short.</public>");

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Style, violation.Class);
        Assert.StartsWith("wordBandMissed: ", violation.Evidence, StringComparison.Ordinal);
        Assert.Equal("becky", violation.AgentId);
    }

    [Fact]
    public void LongRender_IsStopOverrunTempoViolation()
    {
        var violations = Verify(Contract(), "<public>" + DramaVerifyFixtures.Words(200) + "</public>");

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Tempo, violation.Class);
        Assert.StartsWith("stopOverrun: ", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void WordBandTolerance_WidensTheBand()
    {
        const string sixWords = "<public>One two three four five six.</public>";

        Assert.Equal(VerificationClass.Style, Assert.Single(Verify(Contract(), sixWords)).Class);

        var tolerated = Verify(
            Contract(),
            sixWords,
            policy: DramaVerifyFixtures.Policy(wordBandTolerancePercent: 50));

        Assert.Empty(tolerated);
    }

    [Fact]
    public void CovertTextInPublicChannel_IsLeakViolation()
    {
        const string leaked =
            "<public>She leans in and her fingertips find his knee beneath the table while the game goes on.</public>\n"
            + "<covert id=\"touch\">her fingertips find his knee beneath the table</covert>";

        var violations = Verify(Contract(covertActionIds: ["touch"]), leaked);

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Leak, violation.Class);
        Assert.StartsWith("covertInPublic: ", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void PrivateTextInPublicChannel_IsLeakViolation()
    {
        const string leaked =
            "<public>She leans in, her pulse is loud in her ears, and nobody notices her hand.</public>\n"
            + "<private>her pulse is loud in her ears</private>";

        var violations = Verify(Contract(), leaked);

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Leak, violation.Class);
        Assert.StartsWith("privateInPublic: ", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void PlannedCovertActionWithoutCovertSegment_IsLeakViolation()
    {
        const string publicOnly =
            "<public>She leans in and holds his gaze across the table while the game goes on around them.</public>";

        var violations = Verify(Contract(covertActionIds: ["touch"]), publicOnly);

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Leak, violation.Class);
        Assert.StartsWith("covertActionMissing: ", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("touch", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void CovertActionOutsideTheContract_IsLeakViolation()
    {
        const string unplanned =
            "<public>She leans in and holds his gaze across the table while the game goes on around them.</public>\n"
            + "<covert id=\"kiss\">his mouth finds hers</covert>";

        var violations = Verify(Contract(), unplanned);

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Leak, violation.Class);
        Assert.StartsWith("unknownCovertAction: ", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void AnotherPositionsCovertTextInPublic_IsLeakViolation()
    {
        var becky = new PositionRender(
            "becky",
            "<public>She leans in and her fingertips find his knee beneath the table while the game goes on.</public>");
        var dean = new PositionRender(
            "dean",
            "<public>He watches the cards.</public>\n"
            + "<covert id=\"touch\">her fingertips find his knee beneath the table</covert>");

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [
                DramaVerifyFixtures.Position("becky", Contract("becky")),
                DramaVerifyFixtures.Position("dean", Contract("dean", covertActionIds: ["touch"])),
            ],
            [becky, dean],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format));

        Assert.Contains(
            violations,
            violation => violation.AgentId == "becky"
                && violation.Class == VerificationClass.Leak
                && violation.Evidence.StartsWith("covertInPublic: ", StringComparison.Ordinal));
        Assert.DoesNotContain(violations, violation => violation.AgentId == "dean");
    }

    [Fact]
    public void AbsentAgentNamedInPublic_IsPerceptionViolation()
    {
        const string namesKen =
            "<public>She leans in, Ken is across the room, and nobody notices her hand on the green felt.</public>";

        var violations = Verify(Contract(), namesKen);

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Perception, violation.Class);
        Assert.StartsWith("absentAgentNamed: ", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("Ken", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void BoundaryLexiconTerm_IsBoundaryViolation()
    {
        const string violationText =
            "<public>She leans in with a cuckold's smile and nobody notices her hand on the green felt.</public>";

        var violations = Verify(
            Contract(),
            violationText,
            boundaries: [DramaVerifyFixtures.LexiconBoundary("boundary.deal-breaker.x", "cuckold")]);

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Boundary, violation.Class);
        Assert.StartsWith("boundaryHit: ", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("boundary.deal-breaker.x", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingMustIncludeClause_IsCommitmentViolation()
    {
        var contract = Contract(mustInclude: ["an open confrontation"], covertActionIds: ["touch"]);

        var violations = Verify(contract, ValidRender);

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Commitment, violation.Class);
        Assert.StartsWith("mustIncludeMissing: ", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("confrontation", violation.Evidence, StringComparison.Ordinal);
    }

    /// <summary>
    /// Live message defect: <c>mustIncludeMissing: Becky's eyes came up and met his…</c> quoted the prose and named
    /// neither the clause that was missed nor what the prose did instead, so the operator could not tell what to fix.
    /// The message must state the missed clause, and say what the prose did instead.
    /// </summary>
    [Fact]
    public void MissingMustIncludeClause_NamesTheClauseAndWhatTheProseDidInstead()
    {
        const string clause = "a violet lantern hums above the doorway";
        var contract = Contract(mustInclude: [clause]);
        const string scene =
            "<public>She leans in and holds his gaze across the table while the game goes on around them and nobody "
            + "notices her hand resting on the green felt.</public>";

        var violations = Verify(contract, scene);

        var violation = Assert.Single(violations);
        Assert.StartsWith("mustIncludeMissing: ", violation.Evidence, StringComparison.Ordinal);

        // WHICH clause was missed, named in full.
        Assert.Contains($"the must-include clause '{clause}' was missed", violation.Evidence, StringComparison.Ordinal);

        // WHAT the prose did instead, as a short excerpt.
        Assert.Contains("The prose instead: \"She leans in and holds his gaze", violation.Evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void PresentMustNotClause_IsCommitmentViolation()
    {
        var contract = Contract(mustNot: ["her hand"], covertActionIds: ["touch"]);

        var violations = Verify(contract, ValidRender);

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Commitment, violation.Class);
        Assert.StartsWith("mustNotPresent: ", violation.Evidence, StringComparison.Ordinal);
    }

    /// <summary>
    /// FIX 3, live DRAMA-EXT-001 (session <c>456bbd83</c>): the beat's must-not list is checked on the SHARED SCENE
    /// deterministically, with no model call. The ordinary storylets forbid "a kiss" and "sexual contact", and a clause is
    /// reported present only when EVERY content word of it appears - which is why the mirror check is safe to enable
    /// while the any-word must-include check stays off.
    /// </summary>
    [Fact]
    public void LiveMustNotClauses_KissAndSexualContact_AreCaughtOnTheSceneWithoutAModelCall()
    {
        const string scene =
            "<public>He crosses the room and there is a kiss, and then sexual contact, before she steps away.</public>";
        var contract = Contract(mustNot: ["a kiss", "sexual contact"]);
        var plan = DramaVerifyFixtures.Position("becky", contract);

        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [plan],
            [new PositionRender("becky", scene)],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            new PositionRender(DeterministicVerifier.SceneAgentId, scene),
            [plan]));

        var mustNot = violations
            .Where(violation => violation.AgentId == DeterministicVerifier.SceneAgentId
                && violation.Evidence.StartsWith(VerificationKinds.MustNotPresent + ": ", StringComparison.Ordinal))
            .ToList();
        Assert.Equal(2, mustNot.Count);
        Assert.All(mustNot, violation => Assert.Equal(VerificationClass.Commitment, violation.Class));
        Assert.Contains(mustNot, violation => violation.Evidence.Contains("'a kiss'", StringComparison.Ordinal));
        Assert.Contains(mustNot, violation => violation.Evidence.Contains("'sexual contact'", StringComparison.Ordinal));
    }

    [Fact]
    public void MustIncludeClauseWithOnlyFunctionWords_IsLeftToTheModel()
    {
        var contract = Contract(mustInclude: ["and the of"], covertActionIds: ["touch"]);

        var violations = Verify(contract, ValidRender);

        Assert.Empty(violations);
    }

    [Fact]
    public void OperatorPositionText_IsPublicAndSkipsChannelChecks()
    {
        const string operatorText = "She sits still and lets the game move around her, saying nothing at all.";

        var violations = Verify(Contract("becky"), operatorText, control: AgentControl.Operator);

        Assert.Empty(violations);
    }

    [Fact]
    public void OperatorPositionText_StillFailsTheBoundaryCheck()
    {
        const string operatorText = "She smiles a cuckold's smile and lets the game move around her.";

        var violations = Verify(
            Contract("becky"),
            operatorText,
            control: AgentControl.Operator,
            boundaries: [DramaVerifyFixtures.LexiconBoundary("boundary.deal-breaker.x", "cuckold")]);

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Boundary, violation.Class);
    }

    [Fact]
    public void RenderWithoutAPlan_ThrowsDramaCfg002()
    {
        var ex = Assert.Throws<DramaConfigurationException>(() => DeterministicVerifier.Verify(
            new DeterministicVerifyRequest(
                [DramaVerifyFixtures.Position("becky", Contract("becky"))],
                [new PositionRender("dean", ValidRender)],
                DramaVerifyFixtures.Presence(),
                [],
                DramaVerifyFixtures.Policy(),
                DramaVerifyFixtures.Format)));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    /// <summary>
    /// PART 2 acceptance: private text is capped at the private target even when a shared scene exists. The tempo word
    /// band is the SCENE's and was only checked on the legacy no-scene path, which is why the live padding went
    /// unmeasured; the private cap runs on both paths and its message names the private target.
    /// </summary>
    [Fact]
    public void PrivateTextOverThePrivateTarget_IsAStyleViolationNamingThePrivateTarget()
    {
        var privateText = string.Join(' ', Enumerable.Repeat("word", ContractBuilder.PrivateWordTarget.Max + 20));
        var raw =
            "<public>She leans in and holds his gaze across the table while the game goes on around them.</public>"
            + "<private>" + privateText + "</private>";

        var plan = DramaVerifyFixtures.Position("becky", Contract("becky"));
        var violations = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [plan],
            [new PositionRender("becky", raw)],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            Scene: new PositionRender(
                DeterministicVerifier.SceneAgentId,
                "The room holds its breath while the moment finds its shape between them."),
            ScenePositions: [plan],
            SceneWordBand: new WordRange(1, 500)));

        var violation = Assert.Single(violations);
        Assert.Equal(VerificationClass.Style, violation.Class);
        Assert.StartsWith("wordBandMissed: ", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains("private target", violation.Evidence, StringComparison.Ordinal);
        Assert.Contains(
            ContractBuilder.PrivateWordTarget.Max.ToString(System.Globalization.CultureInfo.InvariantCulture),
            violation.Evidence,
            StringComparison.Ordinal);
        Assert.Contains("at most two sentences", violation.Evidence, StringComparison.Ordinal);
    }

    private static BeatContract Contract(
        string agentId = "becky",
        IReadOnlyList<string>? mustInclude = null,
        IReadOnlyList<string>? mustNot = null,
        IReadOnlyList<string>? covertActionIds = null)
        => DramaVerifyFixtures.Contract(
            agentId,
            mustInclude: mustInclude,
            mustNot: mustNot,
            covertActionIds: covertActionIds);

    private static IReadOnlyList<VerificationViolation> Verify(
        BeatContract contract,
        string rawText,
        IReadOnlyList<AgentPresence>? presence = null,
        IReadOnlyList<BoundaryRuleEntry>? boundaries = null,
        VerifierPolicy? policy = null,
        AgentControl control = AgentControl.Engine)
        => DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [DramaVerifyFixtures.Position(contract.AgentId, contract, control)],
            [new PositionRender(contract.AgentId, rawText)],
            presence ?? DramaVerifyFixtures.Presence(),
            boundaries ?? [],
            policy ?? DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format));

    /// <summary>
    /// D-123 (2026-11-28): a FINISH-IN-ACT plan is supposed to run past the act into the orgasm, so the same long render that is a
    /// stopOverrun for a stop-at-act beat is not one for it. Both halves are asserted here, because the pair is the whole point:
    /// the flag suppresses the overrun only when the plan says the beat runs to the finish.
    /// </summary>
    [Fact]
    public void FinishInAct_RunsPastTheBandWithoutAStopOverrun_AndStopAtActStillFails()
    {
        var longRender = "<public>" + DramaVerifyFixtures.Words(200) + "</public>";

        var stopAtAct = Verify(Contract(), longRender);
        Assert.Contains(stopAtAct, violation => violation.Evidence.StartsWith("stopOverrun: ", StringComparison.Ordinal));

        var finishInAct = DeterministicVerifier.Verify(new DeterministicVerifyRequest(
            [DramaVerifyFixtures.Position(Contract().AgentId, Contract(), AgentControl.Engine)],
            [new PositionRender(Contract().AgentId, longRender)],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            StopPoint: StoryletStopPoints.FinishInAct));

        Assert.DoesNotContain(finishInAct, violation => violation.Evidence.StartsWith("stopOverrun: ", StringComparison.Ordinal));
    }
}
