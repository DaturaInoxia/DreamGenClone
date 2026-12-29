using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

namespace DreamGenClone.Tests.RolePlay.Drama.Verification;

/// <summary>
/// T-S2-37: the render + verify + repair loop ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â¢ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡Ãƒâ€šÃ‚Â¬ÃƒÆ’Ã‚Â¢ÃƒÂ¢Ã¢â‚¬Å¡Ã‚Â¬Ãƒâ€šÃ‚Â repair success, the repair limit and its per-class policy decision
/// (<c>RejectStep</c> with <c>DRAMA-VER-001</c> / <c>DRAMA-FMT-001</c> / <c>DRAMA-BND-001</c>, or
/// <c>AcceptWithDeviation</c> with the deviation journaled), and the operator-position rule that operator input is
/// never re-rendered.
/// </summary>
public sealed class RepairLoopTests
{
    private static readonly VerificationViolation[] NoViolations = [];

    [Fact]
    public async Task Run_FormatFailureThenValidRender_RepairsOnceAndPasses()
    {
        var contract = DramaVerifyFixtures.Contract(
            "becky",
            mustInclude: ["her hand"],
            covertActionIds: ["touch"]);
        const string watcherRender =
            "<public>He stays in the dark and watches.</public>\n" +
            "<covert id=\"watch\">He sees only the floor and the low edge of the sofa.</covert>\n" +
            "<private>He holds his breath against the wall.</private>";
        var render = new ScriptedRenderClient(
            "no channel tags at all",
            DramaVerifyFixtures.ValidRender,
            watcherRender);
        var verifier = new ScriptedVerifierClient(NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(maxRepairs: 2),
            new RepairPosition.Engine(
                DramaVerifyFixtures.Position("becky", contract),
                Prompt())));

        var passed = Assert.IsType<RepairOutcome.Passed>(outcome);
        Assert.Equal(2, passed.Attempts.Count);
        Assert.Single(passed.Attempts[0].Violations, violation =>
            violation.Evidence.Contains("CH-004", StringComparison.Ordinal));
        var render1 = Assert.Single(passed.Renders);
        Assert.Equal("becky", render1.AgentId);
        Assert.Equal(2, render.Calls);
        Assert.Equal(1, verifier.Calls);

        // The three journaled calls are now the shared scene render, the initial render, and the repair, plus the
        // verifier's one call: 4. The scene render is not a position, so render.Calls (position prompts) is unchanged.
        Assert.Equal(4, passed.Calls.Count);

        Assert.Contains(
            "The previous render violated these checks",
            render.Prompts[1].UserMessage,
            StringComparison.Ordinal);
        Assert.Contains("format:", render.Prompts[1].UserMessage, StringComparison.Ordinal);

        Assert.Equal(2, sink.Events.Count(e => e.EventKind == "DramaRenderCompleted"));
        Assert.Single(sink.Events, e => e.EventKind == "DramaRepairAttempt");
        Assert.Equal(2, sink.Events.Count(e => e.EventKind == "DramaVerifierResult"));
    }

    [Fact]
    public async Task Run_ThePositionPrompt_CarriesThePageItAnswers()
    {
        // D-326 (2026-12-13, operator "DO A"): the position is given the scene this beat has already written, so its
        // staging agrees with the page instead of being rebuilt from the contract. Session 064fd41b step 9: the watcher's
        // cover had Dean standing while the scene had him seated with her in his lap; the step died after three passes.
        var contract = DramaVerifyFixtures.Contract("becky", covertActionIds: ["touch"]);
        var render = new ScriptedRenderClient("no channel tags at all", DramaVerifyFixtures.ValidRender);
        var verifier = new ScriptedVerifierClient(NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(maxRepairs: 2),
            new RepairPosition.Engine(
                DramaVerifyFixtures.Position("becky", contract),
                Prompt())));

        Assert.IsType<RepairOutcome.Passed>(outcome);

        // The initial position prompt already carries the page through SCENE SO FAR; the REPAIRED prompt is the one that
        // used to be blind (session 064fd41b step 9: the repaired watcher cover rebuilt a standing Dean).
        var repaired = render.Prompts[1];
        Assert.Contains(DramaPromptBuilder.SceneOnThePageHeading, repaired.UserMessage, StringComparison.Ordinal);
        Assert.Contains(ScriptedRenderClient.ScenePublic, repaired.UserMessage, StringComparison.Ordinal);
        Assert.Contains("Do not restate it or copy its sentences", repaired.UserMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_SceneKindConcealTrailRepair_UsesItsSuppliedHiddenVantage()
    {
        // D-375 (session 930219cc step 7): the trailing/hiding position is a Scene, not an appended WatcherPov. Its
        // hidden vantage lives in ViewSummary, and that is what must bound the repair prompt.
        var contract = DramaVerifyFixtures.Contract(
            "ken",
            covertActionIds: [ContractBuilder.WatcherPovCovertId]);
        var trail = new PositionPlan("ken", AgentControl.Engine, contract, PositionKind.Scene);
        var prompt = Prompt() with
        {
            AgentId = "ken",
            UserMessage = "Render the trail.\n\nSCENE SO FAR (this same moment, already written by the characters who acted before you)\nOld close-up scene.",
            ViewSummary = "Hidden vantage OF THIS ROOM: a quarter-inch gap under the den baseboard shows the sleeper sofa edge, feet, movement in the desk-lamp glow. Voices carry clearly.",
        };
        const string watcherRender =
            "<public>He stays low in the dark.</public>\n" +
            "<covert id=\"watch\">He sees only the floor and the low edge of the sofa.</covert>\n" +
            "<private>He holds his breath against the wall.</private>";
        var render = new ScriptedRenderClient(watcherRender, watcherRender);
        var verifier = new ScriptedVerifierClient(
            [new VerificationViolation("ken", VerificationClass.Perception, "knowledgeOutsideView: He described a sleeve tug the floor gap cannot show.")],
            NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);
        var request = Request(
            contract,
            DramaVerifyFixtures.Policy(maxRepairs: 1),
            new RepairPosition.Engine(trail, prompt)) with
        {
            Plan = DramaVerifyFixtures.Plan(positions: [trail]),
            Positions = [new RepairPosition.Engine(trail, prompt)],
            Presence =
            [
                new AgentPresence("becky", "Becky", Present: true),
                new AgentPresence("dean", "Dean", Present: true),
                new AgentPresence("ken", "Ken", Present: true),
            ],
        };

        var outcome = await loop.RunAsync(request);

        Assert.IsType<RepairOutcome.Passed>(outcome);
        var repaired = render.Prompts[^1];
        Assert.Contains("EVENT CONTINUITY ONLY", repaired.UserMessage, StringComparison.Ordinal);
        Assert.Contains("His hidden vantage is the only source of his sensory detail", repaired.UserMessage, StringComparison.Ordinal);
        Assert.Contains("Never import its close-up actions", repaired.UserMessage, StringComparison.Ordinal);
        Assert.DoesNotContain("Old close-up scene", repaired.UserMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_RepairLimitReached_RejectsWithDramaVer001()
    {
        // A position's planned covert action is its own job (the scene cannot take it), so a render that never produces it
        // is a repairable position violation. After the repair limit it rejects with DRAMA-VER-001.
        var contract = DramaVerifyFixtures.Contract("becky", covertActionIds: ["touch"]);
        var render = new ScriptedRenderClient(
            "<public>She holds his gaze across the table and says nothing at all.</public>",
            "<public>She holds his gaze across the table and says nothing at all.</public>",
            "<public>She holds his gaze across the table and says nothing at all.</public>");
        var verifier = new ScriptedVerifierClient(NoViolations, NoViolations, NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(maxRepairs: 2, leak: VerifierAction.RejectStep),
            new RepairPosition.Engine(
                DramaVerifyFixtures.Position("becky", contract),
                Prompt())));

        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Equal("DRAMA-VER-001", rejected.Code);
        Assert.Equal(3, rejected.Attempts.Count);
        Assert.Equal(3, render.Calls);
        Assert.Equal(VerificationClass.Leak, Assert.Single(rejected.Violations).Class);
        Assert.Empty(rejected.Renders);
    }

    [Fact]
    public async Task Run_RepairLimitReached_AcceptsWithDeviationAndJournalsTheDeviation()
    {
        var contract = DramaVerifyFixtures.Contract("becky", covertActionIds: ["touch"]);
        var render = new ScriptedRenderClient(
            "<public>She holds his gaze across the table and says nothing at all.</public>",
            "<public>She holds his gaze across the table and says nothing at all.</public>");
        var verifier = new ScriptedVerifierClient(NoViolations, NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(maxRepairs: 1, leak: VerifierAction.AcceptWithDeviation),
            new RepairPosition.Engine(
                DramaVerifyFixtures.Position("becky", contract),
                Prompt())));

        var accepted = Assert.IsType<RepairOutcome.AcceptedWithDeviation>(outcome);
        Assert.Equal(2, accepted.Attempts.Count);
        Assert.Equal(VerificationClass.Leak, Assert.Single(accepted.Violations).Class);
        Assert.Single(accepted.Renders);
        Assert.Single(sink.Events, e => e.EventKind == "DramaProseDeviation");
    }

    [Fact]
    public async Task Run_PositionWordBandMiss_IsAcceptedWithDeviationAndNeverRerendered()
    {
        // D-587 (2026-12-26, session 3ebc5a58 step 10:2): a position's word-band miss is a Style deviation. The
        // candidate list used to ignore IsLengthViolation, so a long watcher covert re-rendered the position and spent
        // a verification pass; the operator's rule is "I do not want to block on word counts ever".
        var contract = DramaVerifyFixtures.Contract("becky");
        var render = new ScriptedRenderClient(
            "<public>placeholder</public>\n<private>" + DramaVerifyFixtures.Words(90) + "</private>");
        var verifier = new ScriptedVerifierClient(NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(maxRepairs: 2),
            new RepairPosition.Engine(DramaVerifyFixtures.Position("becky", contract), Prompt())));

        var accepted = Assert.IsType<RepairOutcome.AcceptedWithDeviation>(outcome);
        Assert.Equal(1, render.Calls);
        Assert.Single(accepted.Attempts);
        var violation = Assert.Single(accepted.Violations);
        Assert.Equal(VerificationClass.Style, violation.Class);
        Assert.StartsWith("wordBandMissed: ", violation.Evidence, StringComparison.Ordinal);
        var deviation = Assert.Single(sink.Events, e => e.EventKind == "DramaProseDeviation");
        Assert.Contains("wordBandMissed", deviation.MetadataJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_PositionWordBandMiss_NeverBlocksEvenWhenStyleIsConfiguredRejectStep()
    {
        // D-587: "never block on word counts ever" - even a policy mapping Style to RejectStep cannot turn a count into
        // a gate. The page also carries an accepted Perception deviation so the loop reaches the per-class decision.
        var contract = DramaVerifyFixtures.Contract("becky");
        var render = new ScriptedRenderClient(
            "<public>placeholder</public>\n<private>" + DramaVerifyFixtures.Words(90) + "</private>");
        var modelFinding = new VerificationViolation(
            RepairLoop.SceneAgentId,
            VerificationClass.Perception,
            VerificationKinds.Evidence(VerificationKinds.KnowledgeOutsideView, "the scene reports a place nobody saw"));
        var verifier = new ScriptedVerifierClient([modelFinding]);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(
                maxRepairs: 2,
                style: VerifierAction.RejectStep,
                perception: VerifierAction.AcceptWithDeviation),
            new RepairPosition.Engine(DramaVerifyFixtures.Position("becky", contract), Prompt())));

        var accepted = Assert.IsType<RepairOutcome.AcceptedWithDeviation>(outcome);
        Assert.Equal(1, render.Calls);
        Assert.Single(accepted.Attempts);
        Assert.Equal(2, accepted.Violations.Count);
        Assert.Contains(accepted.Violations, violation =>
            violation.Class == VerificationClass.Style
            && violation.Evidence.StartsWith("wordBandMissed: ", StringComparison.Ordinal));
        Assert.Contains(accepted.Violations, violation => violation.Class == VerificationClass.Perception);
        var deviations = sink.Events.Where(e => e.EventKind == "DramaProseDeviation").ToList();
        Assert.Equal(2, deviations.Count);
        Assert.All(deviations, deviation =>
            Assert.Contains("AcceptWithDeviation", deviation.MetadataJson, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Run_PrivateChannelWordBandMiss_NeverFailsTheTurnEvenWhenStyleIsRejectStep()
    {
        // Operator ruling (session 8a766ef2 step 11:1, finishresolve.return): "wordBandMisses should never fail the
        // turn, any and all channels." The step failed after three attempts because the running build predated D-587;
        // this pins the guarantee for the PRIVATE channel at the return beat's 180-word target - the exact shape that
        // failed (244 words in the private channel over its 180-word target) - even with Style configured RejectStep.
        var contract = DramaVerifyFixtures.Contract(
            "becky",
            privateWordTarget: new WordRange(80, 180),
            privateSentenceTarget: new WordRange(3, 6));
        var render = new ScriptedRenderClient(
            "<public>placeholder</public>\n<private>" + DramaVerifyFixtures.Words(244) + "</private>");
        var verifier = new ScriptedVerifierClient(NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(maxRepairs: 2, style: VerifierAction.RejectStep),
            new RepairPosition.Engine(DramaVerifyFixtures.Position("becky", contract), Prompt())));

        var accepted = Assert.IsType<RepairOutcome.AcceptedWithDeviation>(outcome);
        Assert.Equal(1, render.Calls);
        Assert.Single(accepted.Attempts);
        var violation = Assert.Single(accepted.Violations);
        Assert.Equal(VerificationClass.Style, violation.Class);
        Assert.Contains("words in the private channel is over its private target of 180 words", violation.Evidence, StringComparison.Ordinal);
        var deviation = Assert.Single(sink.Events, e => e.EventKind == "DramaProseDeviation");
        Assert.Contains("wordBandMissed", deviation.MetadataJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_RejectionSummaryNamesOnlyBlockers_AndJournalsPrivateLengthWarning()
    {
        var contract = DramaVerifyFixtures.Contract("becky");
        var render = new ScriptedRenderClient(
            "<public>placeholder</public>\n<private>" + DramaVerifyFixtures.Words(91) + "</private>");
        var continuity = new VerificationViolation(
            RepairLoop.SceneAgentId,
            VerificationClass.Continuity,
            VerificationKinds.Evidence(VerificationKinds.LocationDrift, "the scene opens in the wrong room"));
        var verifier = new ScriptedVerifierClient([continuity]);
        var loop = new RepairLoop(render, verifier, new RecordingDebugSink());

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(maxRepairs: 0, style: VerifierAction.RejectStep),
            new RepairPosition.Engine(DramaVerifyFixtures.Position("becky", contract), Prompt())));

        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Contains("1 blocking violation(s)", rejected.Message, StringComparison.Ordinal);
        Assert.Contains("[Continuity]", rejected.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("wordBandMissed", rejected.Message, StringComparison.Ordinal);
        Assert.Contains(Assert.Single(rejected.Attempts).Violations, violation =>
            violation.Evidence.StartsWith("wordBandMissed: ", StringComparison.Ordinal));
        Assert.Equal(1, render.Calls);
    }

    [Fact]
    public async Task Run_ChannelFormatRejected_RejectsWithDramaFmt001AndNoRender()
    {
        var contract = DramaVerifyFixtures.Contract("becky");
        var render = new ScriptedRenderClient("no channel tags at all");
        var verifier = new ScriptedVerifierClient();
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(maxRepairs: 0, format: VerifierAction.RejectStep),
            new RepairPosition.Engine(
                DramaVerifyFixtures.Position("becky", contract),
                Prompt())));

        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Equal("DRAMA-FMT-001", rejected.Code);
        Assert.Equal(0, verifier.Calls);
        Assert.Empty(rejected.Renders);
    }

    [Fact]
    public async Task Run_HardBoundaryHit_RejectsWithDramaBnd001()
    {
        var contract = DramaVerifyFixtures.Contract("becky");
        var render = new ScriptedRenderClient(
            "<public>" + DramaVerifyFixtures.PublicText + " A cuckold's smile plays at her mouth.</public>");
        var verifier = new ScriptedVerifierClient(NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var request = Request(
            contract,
            DramaVerifyFixtures.Policy(maxRepairs: 0, boundary: VerifierAction.RejectStep),
            new RepairPosition.Engine(
                DramaVerifyFixtures.Position("becky", contract),
                Prompt()),
            boundaries: [DramaVerifyFixtures.LexiconBoundary("boundary.deal-breaker.x", "cuckold")]);

        var outcome = await loop.RunAsync(request);

        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Equal("DRAMA-BND-001", rejected.Code);
        Assert.Equal(VerificationClass.Boundary, Assert.Single(rejected.Violations).Class);
    }

    [Fact]
    public async Task Run_ModelBoundaryClaimOnAHeterosexualScene_IsDroppedAndTheStepPasses()
    {
        // BOUNDARY-PROSE (2026-11-22), measured regression: a rendered run rejected a Ken/Becky reader close after three
        // repairs on a self-contradicting model boundaryHit ("no same-sex content appears, so no boundary rule is
        // violated"). The deterministic lexicon is the boundary rule's source of truth, so the claim is dropped.
        var contract = DramaVerifyFixtures.Contract("becky");
        var render = new ScriptedRenderClient("<public>Ken kissed Becky and the room went quiet.</public>");
        var modelClaim = new VerificationViolation(
            DeterministicVerifier.SceneAgentId,
            VerificationClass.Boundary,
            VerificationKinds.Evidence(
                VerificationKinds.BoundaryHit,
                "boundary.no-same-sex / boundary.deal-breaker.gay: the scene renders Ken and Becky (husband and wife) "
                + "kissing; no same-sex content appears, so no boundary rule is violated."));
        var verifier = new ScriptedVerifierClient([modelClaim]);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var rule = DramaFixtures.Boundary(
            "boundary.no-same-sex",
            BoundaryKind.Tag,
            tags: ["same-sex"],
            lexicon: ["kiss", "kissed", "mouth on"],
            clause: "any contact or kiss between two men; a man's mouth on another man's mouth or body",
            sex: BoundaryRule.SameSex);
        var plan = DramaVerifyFixtures.Plan(positions: [DramaVerifyFixtures.Position("becky", contract)]);
        var request = new RepairRequest(
            "session-1",
            plan,
            [new RepairPosition.Engine(plan.Positions[0], Prompt())],
            DramaVerifyFixtures.Presence(),
            [rule],
            DramaVerifyFixtures.Policy(maxRepairs: 0, boundary: VerifierAction.RejectStep),
            DramaVerifyFixtures.Format,
            DramaVerifyFixtures.Scene(),
            BoundaryAgents:
            [
                new BoundaryAgent("becky", "Becky", Male: false),
                new BoundaryAgent("dean", "Dean", Male: true),
                new BoundaryAgent("ken", "Ken", Male: true),
            ]);

        var outcome = await loop.RunAsync(request);

        var passed = Assert.IsType<RepairOutcome.Passed>(outcome);
        Assert.DoesNotContain(
            passed.Attempts.SelectMany(attempt => attempt.Violations),
            violation => violation.Class == VerificationClass.Boundary);
    }

    [Fact]
    public async Task Run_UnmatchedMustNotClaim_IsJournaledWithoutAttributingAnUnrelatedClause()
    {
        var contract = DramaVerifyFixtures.Contract("becky", mustNot: ["a kiss"], covertActionIds: ["touch"]);
        var position = DramaVerifyFixtures.Position("becky", contract);
        var render = new ScriptedRenderClient(DramaVerifyFixtures.ValidRender);
        var modelClaim = new VerificationViolation(
            RepairLoop.SceneAgentId,
            VerificationClass.Commitment,
            VerificationKinds.Evidence(VerificationKinds.MustNotPresent, "Priya leaned in"));
        var verifier = new ScriptedVerifierClient([modelClaim]);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(maxRepairs: 0),
            new RepairPosition.Engine(position, Prompt())));

        Assert.True(
            outcome is RepairOutcome.Passed,
            outcome is RepairOutcome.Rejected rejected ? rejected.Message : outcome.ToString());
        var passed = Assert.IsType<RepairOutcome.Passed>(outcome);
        var attempt = Assert.Single(passed.Attempts);
        var discarded = Assert.Single(attempt.DiscardedMustNots!);
        Assert.Contains("Priya leaned in", discarded.Evidence, StringComparison.Ordinal);
        var journalEvent = Assert.Single(sink.Events, e => e.EventKind == "DramaProseDeviation");
        Assert.Contains("no uniquely matching plan clause was identified", journalEvent.MetadataJson, StringComparison.Ordinal);
        Assert.DoesNotContain("'a kiss'", journalEvent.MetadataJson, StringComparison.Ordinal);
        Assert.Contains("Priya leaned in", journalEvent.MetadataJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_HardMustNotSemanticFinding_IsRepairedAndCommittedWithoutClauseMisattribution()
    {
        var hardClause = "[hard] a stranger watching";
        var contract = DramaVerifyFixtures.Contract("becky", mustNot: [hardClause], covertActionIds: ["touch"]);
        var position = DramaVerifyFixtures.Position("becky", contract);
        var semanticFinding = new VerificationViolation(
            RepairLoop.SceneAgentId,
            VerificationClass.Commitment,
            VerificationKinds.Evidence(
                VerificationKinds.MustNotPresent,
                "Dean directly addresses the observer, violating the witness's exclusion."));
        var render = new ScriptedRenderClient(
            DramaVerifyFixtures.ValidRender,
            DramaVerifyFixtures.ValidRender);
        var verifier = new ScriptedVerifierClient([semanticFinding], [semanticFinding]);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(maxRepairs: 1),
            new RepairPosition.Engine(position, Prompt())));

        Assert.True(
            outcome is RepairOutcome.AcceptedWithDeviation,
            outcome is RepairOutcome.Rejected rejected ? rejected.Message : outcome.ToString());
        var accepted = Assert.IsType<RepairOutcome.AcceptedWithDeviation>(outcome);
        var deviation = Assert.Single(accepted.Deviations);
        Assert.Contains("no unique plan clause could be identified", deviation.Evidence, StringComparison.Ordinal);
        Assert.Contains("Dean directly addresses the observer", deviation.Evidence, StringComparison.Ordinal);
        Assert.DoesNotContain("'[hard] a stranger watching'", deviation.Evidence, StringComparison.Ordinal);
        Assert.Contains("the verifier's must-not verdict is binding for this repair", render.ScenePrompts[1].UserMessage, StringComparison.Ordinal);
        Assert.Contains("Dean directly addresses the observer", render.ScenePrompts[1].UserMessage, StringComparison.Ordinal);
        Assert.Equal(2, accepted.Attempts.Count);
    }

    [Fact]
    public async Task Run_OperatorPositionViolation_IsNeverRerendered()
    {
        var contract = DramaVerifyFixtures.Contract("becky");
        var render = new ScriptedRenderClient();
        var verifier = new ScriptedVerifierClient(NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var plan = DramaVerifyFixtures.Plan(
            positions: [DramaVerifyFixtures.Position("becky", contract, AgentControl.Operator)]);

        var request = new RepairRequest(
            "session-1",
            plan,
            [new RepairPosition.Operator(plan.Positions[0], "She smiles a cuckold's smile and says nothing.")],
            DramaVerifyFixtures.Presence(),
            [DramaVerifyFixtures.LexiconBoundary("boundary.deal-breaker.x", "cuckold")],
            DramaVerifyFixtures.Policy(maxRepairs: 2, boundary: VerifierAction.AcceptWithDeviation),
            DramaVerifyFixtures.Format,
            DramaVerifyFixtures.Scene());

        var outcome = await loop.RunAsync(request);

        var accepted = Assert.IsType<RepairOutcome.AcceptedWithDeviation>(outcome);
        Assert.Equal(0, render.Calls);
        Assert.Equal(VerificationClass.Boundary, Assert.Single(accepted.Violations).Class);
    }

    [Fact]
    public async Task Run_ChannelFormatConfiguredAcceptWithDeviation_ThrowsDramaCfg002()
    {
        var contract = DramaVerifyFixtures.Contract("becky");
        var render = new ScriptedRenderClient("no channel tags at all");
        var verifier = new ScriptedVerifierClient();
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var request = Request(
            contract,
            DramaVerifyFixtures.Policy(maxRepairs: 0, format: VerifierAction.AcceptWithDeviation),
            new RepairPosition.Engine(
                DramaVerifyFixtures.Position("becky", contract),
                Prompt()));

        var ex = await Assert.ThrowsAsync<DramaConfigurationException>(() => loop.RunAsync(request));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
    }

    [Fact]
    public async Task Run_ModelFormatClaimOnParsedRender_IsDiscarded_NotRejected()
    {
        var contract = DramaVerifyFixtures.Contract(
            "becky",
            mustInclude: ["her hand"],
            covertActionIds: ["touch"]);
        var render = new ScriptedRenderClient(DramaVerifyFixtures.ValidRender);
        var verifier = new ScriptedVerifierClient(
        [
            new VerificationViolation(
                DeterministicVerifier.SceneAgentId,
                VerificationClass.Format,
                VerificationKinds.Evidence(
                    VerificationKinds.Format,
                    "\"\"Dean said, \"\"... - doubled quotation marks in the dialogue line")),
        ]);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(),
            new RepairPosition.Engine(
                DramaVerifyFixtures.Position("becky", contract),
                Prompt())));

        // D-371: the parser accepted the channels before the model was called, so a model Format claim about dialogue
        // punctuation is discarded rather than becoming a hard DRAMA-FMT-001.
        Assert.IsType<RepairOutcome.Passed>(outcome);
        Assert.Equal(1, verifier.Calls);
    }

    [Fact]
    public async Task Run_EnginePosition_RendersTheSharedSceneAsItsPublic()
    {
        var contract = DramaVerifyFixtures.Contract(
            "becky",
            mustInclude: ["her hand"],
            covertActionIds: ["touch"]);
        var render = new ScriptedRenderClient(
            DramaVerifyFixtures.ValidRender,
            DramaVerifyFixtures.ValidRender,
            DramaVerifyFixtures.ValidRender);
        var verifier = new ScriptedVerifierClient(NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(),
            new RepairPosition.Engine(
                DramaVerifyFixtures.Position("becky", contract),
                Prompt())));

        var record = Assert.Single(Assert.IsType<RepairOutcome.Passed>(outcome).Renders);

        // ARCHITECTURE-V2 12.1a: the position's own public is discarded in favour of the shared scene; its covert and
        // private channels stay its own.
        Assert.Equal(ScriptedRenderClient.ScenePublic, record.Public);
        Assert.Equal(DramaVerifyFixtures.CovertTouch, Assert.Single(record.Covert).Text);
        Assert.Equal(DramaVerifyFixtures.PrivateThought, record.Private);
    }

    [Fact]
    public async Task Run_SceneRenderDoesNotParse_RejectsWithDramaFmt001AndNeverJudgesThePositions()
    {
        var contract = DramaVerifyFixtures.Contract(
            "becky",
            mustInclude: ["her hand"],
            covertActionIds: ["touch"]);
        var render = new ScriptedRenderClient(DramaVerifyFixtures.ValidRender)
        {
            SceneRaw = "prefix <public>unclosed",
        };
        var verifier = new ScriptedVerifierClient(NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(maxRepairs: 1),
            new RepairPosition.Engine(
                DramaVerifyFixtures.Position("becky", contract),
                Prompt())));

        // Session 2df0e606 step 17: the scene wrapped its beat in <p>, the old loop kept scene=null, rendered the
        // positions blind, and let the verifier judge each interiority placeholder as the beat. A scene that produced
        // no public is the scene's own Format failure: repaired as a scene violation, then DRAMA-FMT-001 by name.
        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Equal("DRAMA-FMT-001", rejected.Code);
        Assert.Single(rejected.Violations, violation =>
            violation.AgentId == RepairLoop.SceneAgentId
            && violation.Class == VerificationClass.Format
            && violation.Evidence.StartsWith("format: ", StringComparison.Ordinal)
            && violation.Evidence.Contains("CH-003", StringComparison.Ordinal));
        Assert.Equal(2, rejected.Attempts.Count);
        Assert.Equal(2, render.ScenePrompts.Count);
        Assert.Empty(render.Prompts);
        Assert.Equal(0, verifier.Calls);
    }

    [Fact]
    public async Task Run_UntaggedSceneProse_IsKeptAndGivenToPositions()
    {
        var contract = DramaVerifyFixtures.Contract(
            "becky",
            mustInclude: ["her hand"],
            covertActionIds: ["touch"]);
        const string untagged = "The laugh stayed in the room, and her hand found his forearm as she passed him.";
        var render = new ScriptedRenderClient(DramaVerifyFixtures.ValidRender) { SceneRaw = untagged };
        var verifier = new ScriptedVerifierClient(NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(),
            new RepairPosition.Engine(
                DramaVerifyFixtures.Position("becky", contract),
                Prompt())));

        // D-369: a fully untagged reply parses as CH-004 + CH-001. Recover it as the scene instead of leaving the
        // positions to invent the beat from their own contracts.
        var record = Assert.Single(Assert.IsType<RepairOutcome.Passed>(outcome).Renders);
        Assert.Equal(untagged, record.Public);
        Assert.Contains(untagged, Assert.Single(render.Prompts).UserMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_SceneWithMalformedTags_RejectsWithDramaFmt001()
    {
        var contract = DramaVerifyFixtures.Contract(
            "becky",
            mustInclude: ["her hand"],
            covertActionIds: ["touch"]);
        var render = new ScriptedRenderClient(DramaVerifyFixtures.ValidRender)
        {
            SceneRaw = "<public>She starts to answer.</public> but the rest is outside the channel.",
        };
        var verifier = new ScriptedVerifierClient(NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(maxRepairs: 0),
            new RepairPosition.Engine(
                DramaVerifyFixtures.Position("becky", contract),
                Prompt())));

        // D-369: a reply with BOTH a valid public segment and stray text is not the untagged scene case; it is never
        // silently rewritten into clean prose. The scene's Format failure is now named and the step rejects with
        // DRAMA-FMT-001 instead of judging the position placeholders as the beat.
        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Equal("DRAMA-FMT-001", rejected.Code);
        Assert.Single(rejected.Violations, violation =>
            violation.AgentId == RepairLoop.SceneAgentId
            && violation.Class == VerificationClass.Format
            && violation.Evidence.Contains("CH-004", StringComparison.Ordinal));
        Assert.Empty(render.Prompts);
        Assert.Equal(0, verifier.Calls);
    }

    [Fact]
    public async Task Run_SceneWithUnknownTag_RepairsTheFormatAndPositionsAnswerTheRecoveredScene()
    {
        var contract = DramaVerifyFixtures.Contract(
            "becky",
            mustInclude: ["her hand"],
            covertActionIds: ["touch"]);
        const string scene =
            "The room settles into the moment before anyone speaks, and her hand rests on the green felt while nobody moves.";
        var render = new ScriptedRenderClient(DramaVerifyFixtures.ValidRender)
        {
            // The exact live failure shape (session 2df0e606 step 17): the scene writer wrapped the beat in <p>.
            SceneRaws = new Queue<string>(["<p>" + scene + "</p>", "<public>" + scene + "</public>"]),
        };
        var verifier = new ScriptedVerifierClient(NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(maxRepairs: 2),
            new RepairPosition.Engine(
                DramaVerifyFixtures.Position("becky", contract),
                Prompt())));

        var passed = Assert.IsType<RepairOutcome.Passed>(outcome);
        Assert.Equal(2, passed.Attempts.Count);
        Assert.Single(passed.Attempts[0].Violations, violation =>
            violation.AgentId == RepairLoop.SceneAgentId
            && violation.Class == VerificationClass.Format
            && violation.Evidence.Contains("CH-002", StringComparison.Ordinal));
        Assert.Equal(scene, passed.Scene);

        // The malformed pass rendered NO position; the pass the scene parsed rendered it once with the scene in its
        // prompt. The scene repair carries the parser's format error and the raw draft being fixed.
        Assert.Equal(2, render.ScenePrompts.Count);
        Assert.Single(render.Prompts);
        Assert.Contains(scene, render.Prompts[0].UserMessage, StringComparison.Ordinal);
        Assert.Contains("format:", render.ScenePrompts[1].UserMessage, StringComparison.Ordinal);
        Assert.Contains("CH-002", render.ScenePrompts[1].UserMessage, StringComparison.Ordinal);
        Assert.Contains("<p>" + scene + "</p>", render.ScenePrompts[1].UserMessage, StringComparison.Ordinal);

        // The model verifier ran only on the pass that had a scene.
        Assert.Equal(1, verifier.Calls);
    }

    [Fact]
    public async Task Run_EnginePositionNotAtTheScene_IsSkipped()
    {
        var beckyContract = DramaVerifyFixtures.Contract("becky", covertActionIds: ["touch"]);
        var kenContract = DramaVerifyFixtures.Contract("ken");
        var render = new ScriptedRenderClient(
            DramaVerifyFixtures.ValidRender,
            DramaVerifyFixtures.ValidRender,
            DramaVerifyFixtures.ValidRender);
        var verifier = new ScriptedVerifierClient(NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var plan = DramaVerifyFixtures.Plan(positions:
        [
            DramaVerifyFixtures.Position("becky", beckyContract),
            DramaVerifyFixtures.Position("ken", kenContract),
        ]);

        var request = new RepairRequest(
            "session-1",
            plan,
            [
                new RepairPosition.Engine(plan.Positions[0], Prompt()),
                new RepairPosition.Engine(
                    plan.Positions[1],
                    Prompt() with { AgentId = "ken", UserMessage = "Write Ken's moment." }),
            ],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(),
            DramaVerifyFixtures.Format,
            DramaVerifyFixtures.Scene());

        var outcome = await loop.RunAsync(request);

        // Ken is not at the scene location (Presence says so), so he is never asked to render; only Becky's position
        // reaches the model.
        Assert.Equal(1, render.Calls);
        Assert.Equal("becky", Assert.Single(Assert.IsType<RepairOutcome.Passed>(outcome).Renders).AgentId);
    }

    [Fact]
    public async Task Run_EnginePositionsAllElsewhere_ThrowsDramaCfg002BeforeAnyModelCall()
    {
        var contract = DramaVerifyFixtures.Contract("ken");
        var render = new ScriptedRenderClient();
        var verifier = new ScriptedVerifierClient();
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var plan = DramaVerifyFixtures.Plan(positions: [DramaVerifyFixtures.Position("ken", contract)]);
        var request = new RepairRequest(
            "session-1",
            plan,
            [new RepairPosition.Engine(plan.Positions[0], Prompt() with { AgentId = "ken" })],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(maxRepairs: 0),
            DramaVerifyFixtures.Format,
            DramaVerifyFixtures.Scene());

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(() => loop.RunAsync(request));

        Assert.Equal("DRAMA-CFG-002", exception.Code);
        Assert.Contains("not at the scene location", exception.Message, StringComparison.Ordinal);
        Assert.Contains("ken", exception.Message, StringComparison.Ordinal);
        Assert.Equal(0, render.Calls);
        Assert.Empty(render.ScenePrompts);
    }

    [Fact]
    public async Task Run_OperatorPositionNotAtTheScene_StillRenders()
    {
        var contract = DramaVerifyFixtures.Contract("ken");
        var render = new ScriptedRenderClient();
        var verifier = new ScriptedVerifierClient(NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var plan = DramaVerifyFixtures.Plan(positions:
            [DramaVerifyFixtures.Position("ken", contract, AgentControl.Operator)]);
        var request = new RepairRequest(
            "session-1",
            plan,
            [new RepairPosition.Operator(plan.Positions[0], "Ken stays where he is and says nothing.")],
            DramaVerifyFixtures.Presence(),
            [],
            DramaVerifyFixtures.Policy(maxRepairs: 0),
            DramaVerifyFixtures.Format,
            DramaVerifyFixtures.Scene());

        var outcome = await loop.RunAsync(request);

        // Operator input is not model output: position filtering never applies to it, even when the operator's
        // character is elsewhere.
        Assert.Equal(0, render.Calls);
        var record = Assert.Single(Assert.IsType<RepairOutcome.Passed>(outcome).Renders);
        Assert.Equal("ken", record.AgentId);
        Assert.Equal("Ken stays where he is and says nothing.", record.Public);
    }

    private static RepairRequest Request(
        BeatContract contract,
        VerifierPolicy policy,
        RepairPosition position,
        IReadOnlyList<BoundaryRuleEntry>? boundaries = null)
    {
        var plan = DramaVerifyFixtures.Plan(positions: [position.Plan]);
        return new RepairRequest(
            "session-1",
            plan,
            [position],
            DramaVerifyFixtures.Presence(),
            boundaries ?? [],
            policy,
            DramaVerifyFixtures.Format,
            DramaVerifyFixtures.Scene());
    }

    private static RenderRequest Prompt()
        => new(
            "session-1",
            "step-1",
            "becky",
            "You are Becky. Answer with tagged channels only.",
            "Write the moment where your hand comes to rest on the felt.",
            "You sit at the green table with Dean; Ken is across the room.",
            DramaVerifyFixtures.Format);

    private sealed class ScriptedRenderClient : IDramaRenderClient
    {
        // The scene is the beat now, so the fixture scene satisfies the fixture contract's band and its usual
        // must-include word ("her hand"). A scene that is too short is a scene-level Style violation, not a position one.
        internal const string ScenePublic =
            "The room settles into the moment before anyone speaks, and her hand rests on the green felt while nobody moves.";
        private const string SceneText = "<public>" + ScenePublic + "</public>";

        private readonly Queue<string> _texts;

        internal ScriptedRenderClient(params string[] texts)
        {
            _texts = new Queue<string>(texts);
        }

        /// <summary>
        /// When set, the scene render uses this raw reply instead of the default tagged scene. A reply with malformed
        /// tag material exercises the unrecoverable ParseFailed path; plain prose exercises the D-369 untagged case.
        /// </summary>
        internal string? SceneRaw { get; init; }

        /// <summary>Per-scene-call replies, consumed in order; empty falls back to <see cref="SceneRaw"/>.</summary>
        internal Queue<string>? SceneRaws { get; init; }

        /// <summary>When true, the scene render exercises the existing malformed-call branch verbatim.</summary>
        internal bool FailScene { get; init; }

        /// <summary>The position prompts this client rendered. The shared scene render is kept separately.</summary>
        internal List<RenderRequest> Prompts { get; } = [];

        /// <summary>The shared scene prompt the repair loop renders first (ARCHITECTURE-V2 12.1a).</summary>
        internal List<RenderRequest> ScenePrompts { get; } = [];

        internal int Calls => Prompts.Count;

        public Task<RenderCallResult> RenderAsync(RenderRequest prompt, CancellationToken cancellationToken = default)
        {
            if (string.Equals(prompt.AgentId, RepairLoop.SceneAgentId, StringComparison.Ordinal))
            {
                // These tests script the position renders; the scene render (which now runs first) is answered here
                // so it neither consumes a position answer nor shifts the position addresses the assertions read.
                ScenePrompts.Add(prompt);
                var sceneRaw = SceneRaws is { Count: > 0 }
                    ? SceneRaws.Dequeue()
                    : SceneRaw ?? (FailScene ? "not a scene answer" : SceneText);
                var sceneCallId = "scene-call-" + ScenePrompts.Count;
                var sceneCall = new DramaLlmCallRecord(
                    sceneCallId,
                    prompt.SessionId,
                    prompt.StepId,
                    "DramaRender",
                    "render",
                    1,
                    "deepseek-flash",
                    "TestProvider",
                    "{}",
                    sceneRaw,
                    null,
                    5,
                    DateTime.UtcNow,
                    null);

                if (FailScene)
                {
                    return Task.FromResult<RenderCallResult>(
                        new RenderCallResult.ParseFailed(
                            [new ChannelParseError("CH-001", "Exactly one public segment is required.")],
                            sceneRaw,
                            sceneCall));
                }

                var sceneParse = ChannelParser.Parse(sceneRaw, prompt.Format);
                if (sceneParse is ChannelParseResult.Fail sceneFailure)
                {
                    return Task.FromResult<RenderCallResult>(
                        new RenderCallResult.ParseFailed(sceneFailure.Errors, sceneRaw, sceneCall));
                }

                var sceneChannels = ((ChannelParseResult.Ok)sceneParse).Channels;
                return Task.FromResult<RenderCallResult>(
                    new RenderCallResult.Rendered(
                        RenderRecord.From(prompt.AgentId, sceneChannels, [sceneCallId]),
                        sceneRaw,
                        sceneCall));
            }

            Prompts.Add(prompt);
            if (_texts.Count == 0)
            {
                throw new InvalidOperationException("The render script has no response left.");
            }

            var raw = _texts.Dequeue();
            var callId = "render-call-" + Prompts.Count;
            var call = new DramaLlmCallRecord(
                callId,
                prompt.SessionId,
                prompt.StepId,
                "DramaRender",
                "render",
                1,
                "deepseek-flash",
                "TestProvider",
                "{}",
                raw,
                null,
                5,
                DateTime.UtcNow,
                null);

            var parse = ChannelParser.Parse(raw, prompt.Format);
            if (parse is ChannelParseResult.Fail failure)
            {
                return Task.FromResult<RenderCallResult>(
                    new RenderCallResult.ParseFailed(failure.Errors, raw, call));
            }

            var channels = ((ChannelParseResult.Ok)parse).Channels;
            return Task.FromResult<RenderCallResult>(
                new RenderCallResult.Rendered(RenderRecord.From(prompt.AgentId, channels, [callId]), raw, call));
        }
    }

    private sealed class ScriptedVerifierClient : IDramaVerifierClient
    {
        private readonly Queue<VerificationViolation[]> _verdicts;

        internal ScriptedVerifierClient(params VerificationViolation[][] verdicts)
        {
            _verdicts = new Queue<VerificationViolation[]>(verdicts);
        }

        internal int Calls { get; private set; }

        public Task<VerifierCallResult> VerifyAsync(VerifierRequest request, CancellationToken cancellationToken = default)
        {
            Calls++;
            if (_verdicts.Count == 0)
            {
                throw new InvalidOperationException("The verifier script has no verdict left.");
            }

            var call = new DramaLlmCallRecord(
                "verifier-call-" + Calls,
                request.SessionId,
                request.StepId,
                "DramaVerifier",
                "verifier",
                1,
                "deepseek-flash",
                "TestProvider",
                "{}",
                "{}",
                null,
                3,
                DateTime.UtcNow,
                null);

            return Task.FromResult(new VerifierCallResult(_verdicts.Dequeue(), [call], 1));
        }
    }

    private sealed class RecordingDebugSink : IRolePlayDebugEventSink
    {
        internal List<RolePlayDebugEventRecord> Events { get; } = [];

        public Task WriteAsync(RolePlayDebugEventRecord record, CancellationToken cancellationToken = default)
        {
            Events.Add(record);
            return Task.CompletedTask;
        }
    }
}
