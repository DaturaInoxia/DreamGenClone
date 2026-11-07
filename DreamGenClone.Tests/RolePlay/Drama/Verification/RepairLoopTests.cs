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

namespace DreamGenClone.Tests.RolePlay.Drama.Verification;

/// <summary>
/// T-S2-37: the render + verify + repair loop — repair success, the repair limit and its per-class policy decision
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

        var passed = Assert.IsType<RepairOutcome.Passed>(outcome);
        Assert.Equal(2, passed.Attempts.Count);
        var render1 = Assert.Single(passed.Renders);
        Assert.Equal("becky", render1.AgentId);
        Assert.Equal(2, render.Calls);
        Assert.Equal(1, verifier.Calls);
        Assert.Equal(3, passed.Calls.Count);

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
    public async Task Run_RepairLimitReached_RejectsWithDramaVer001()
    {
        var contract = DramaVerifyFixtures.Contract("becky");
        var render = new ScriptedRenderClient(
            "<public>Too short.</public>",
            "<public>Too short.</public>",
            "<public>Too short.</public>");
        var verifier = new ScriptedVerifierClient(NoViolations, NoViolations, NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(maxRepairs: 2, style: VerifierAction.RejectStep),
            new RepairPosition.Engine(
                DramaVerifyFixtures.Position("becky", contract),
                Prompt())));

        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Equal("DRAMA-VER-001", rejected.Code);
        Assert.Equal(3, rejected.Attempts.Count);
        Assert.Equal(3, render.Calls);
        Assert.Equal(VerificationClass.Style, Assert.Single(rejected.Violations).Class);
        Assert.Empty(rejected.Renders);
    }

    [Fact]
    public async Task Run_RepairLimitReached_AcceptsWithDeviationAndJournalsTheDeviation()
    {
        var contract = DramaVerifyFixtures.Contract("becky");
        var render = new ScriptedRenderClient("<public>Too short.</public>", "<public>Too short.</public>");
        var verifier = new ScriptedVerifierClient(NoViolations, NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(
            contract,
            DramaVerifyFixtures.Policy(maxRepairs: 1, style: VerifierAction.AcceptWithDeviation),
            new RepairPosition.Engine(
                DramaVerifyFixtures.Position("becky", contract),
                Prompt())));

        var accepted = Assert.IsType<RepairOutcome.AcceptedWithDeviation>(outcome);
        Assert.Equal(2, accepted.Attempts.Count);
        Assert.Equal(VerificationClass.Style, Assert.Single(accepted.Violations).Class);
        Assert.Single(accepted.Renders);
        Assert.Single(sink.Events, e => e.EventKind == "DramaProseDeviation");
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
            DramaVerifyFixtures.Format);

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
            DramaVerifyFixtures.Format);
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
        private readonly Queue<string> _texts;

        internal ScriptedRenderClient(params string[] texts)
        {
            _texts = new Queue<string>(texts);
        }

        internal List<RenderRequest> Prompts { get; } = [];

        internal int Calls => Prompts.Count;

        public Task<RenderCallResult> RenderAsync(RenderRequest prompt, CancellationToken cancellationToken = default)
        {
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
