using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Web.Application.RolePlay.Drama.Events;

namespace DreamGenClone.Tests.RolePlay.Drama.Events;

/// <summary>
/// T-S2-43 / DATA-MODEL section 13: one test per debug-event kind asserting the event name, the
/// <c>CorrelationId = StepId</c> contract, and every payload field.
/// </summary>
public sealed class DramaDebugEventsTests
{
    private const string SessionId = "session-1";
    private const string StepId = "session-1:step:1:1";

    [Fact]
    public void StepStarted_HasTheClassifiedInput()
    {
        var record = DramaDebugEvents.StepStartedEvent(
            SessionId,
            StepId,
            1,
            "OperatorAgentAction",
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["ken"] = "He waits." },
            "party.smalltalk");

        AssertEvent(record, DramaDebugEvents.StepStarted, StepId);
        using var document = Parse(record);
        Assert.Equal(1, document.RootElement.GetProperty("stepIndex").GetInt32());
        var input = document.RootElement.GetProperty("input");
        Assert.Equal("OperatorAgentAction", input.GetProperty("kind").GetString());
        Assert.Equal("He waits.", input.GetProperty("operatorPositions").GetProperty("ken").GetString());
        Assert.Equal("party.smalltalk", input.GetProperty("pickedStoryletId").GetString());
    }

    [Fact]
    public void ConfigResolved_HasTheWinningEntry()
    {
        var record = DramaDebugEvents.ConfigResolvedEvent(SessionId, "Storylet", "party.smalltalk", 2, "Scenario:sc-1", "Scenario");

        AssertEvent(record, DramaDebugEvents.ConfigResolved, null);
        using var document = Parse(record);
        Assert.Equal("Storylet", document.RootElement.GetProperty("kind").GetString());
        Assert.Equal("party.smalltalk", document.RootElement.GetProperty("entryId").GetString());
        Assert.Equal(2, document.RootElement.GetProperty("version").GetInt32());
        Assert.Equal("Scenario:sc-1", document.RootElement.GetProperty("scope").GetString());
        Assert.Equal("Scenario", document.RootElement.GetProperty("source").GetString());
    }

    [Fact]
    public void WorldAdvanced_HasTheClockTempoAndDraw()
    {
        var draw = new RngDraw("world.jitter", 3, 0.42m, "advance:1");
        var record = DramaDebugEvents.WorldAdvancedEvent(SessionId, StepId, 10, 25, "tempo.steady", draw);

        AssertEvent(record, DramaDebugEvents.WorldAdvanced, StepId);
        using var document = Parse(record);
        Assert.Equal(10, document.RootElement.GetProperty("clockStart").GetInt32());
        Assert.Equal(25, document.RootElement.GetProperty("clockEnd").GetInt32());
        Assert.Equal("tempo.steady", document.RootElement.GetProperty("tempo").GetString());
        Assert.Equal(0.42m, document.RootElement.GetProperty("draw").GetDecimal());
        Assert.Equal(3, document.RootElement.GetProperty("drawIndex").GetInt64());
    }

    [Fact]
    public void IntentionsComputed_HasPerAgentAgendaStrengths()
    {
        var snapshot = new IntentionsSnapshot([new AgentIntention("becky", "party.smalltalk", "agenda:socialize", 0.75m)]);
        var record = DramaDebugEvents.IntentionsComputedEvent(SessionId, StepId, snapshot);

        AssertEvent(record, DramaDebugEvents.IntentionsComputed, StepId);
        using var document = Parse(record);
        var agents = document.RootElement.GetProperty("agents");
        Assert.Equal(0.75m, agents.GetProperty("becky").GetProperty("agenda:socialize").GetDecimal());
    }

    [Fact]
    public void StoryletSelected_IsTheEligibilityReport()
    {
        var report = new EligibilityReport(
            [new EligibilityCandidate("party.smalltalk", new SortedDictionary<string, string>(StringComparer.Ordinal), true, [], 0.5m, 2m, 0.8m, 1.1m, 0.4m, [])],
            "party.smalltalk");
        var record = DramaDebugEvents.StoryletSelectedEvent(SessionId, StepId, report);

        AssertEvent(record, DramaDebugEvents.StoryletSelected, StepId);
        using var document = Parse(record);
        Assert.Equal("party.smalltalk", document.RootElement.GetProperty("drawn").GetString());
        var candidate = Assert.Single(document.RootElement.GetProperty("candidates").EnumerateArray());
        Assert.Equal("party.smalltalk", candidate.GetProperty("storyletId").GetString());
        Assert.True(candidate.GetProperty("eligible").GetBoolean());
        Assert.Equal(0, candidate.GetProperty("failed").GetArrayLength());
        Assert.Equal(0.5m, candidate.GetProperty("intentionStrength").GetDecimal());
        Assert.Equal(2m, candidate.GetProperty("interest").GetDecimal());
        Assert.Equal(0.8m, candidate.GetProperty("envelopeFit").GetDecimal());
        Assert.Equal(1.1m, candidate.GetProperty("tendencyBias").GetDecimal());
        Assert.Equal(0.4m, candidate.GetProperty("salience").GetDecimal());
    }

    [Fact]
    public void CheckResolved_HasThePropensityTermsAndOutcome()
    {
        var check = new ResolvedCheck(
            "check-1",
            OutcomeClass.Crossing,
            "becky",
            new PropensityTerms(0.4m, 1.5m, 0.6m),
            0.25m,
            "outcome.yes");
        var record = DramaDebugEvents.CheckResolvedEvent(SessionId, StepId, check);

        AssertEvent(record, DramaDebugEvents.CheckResolved, StepId);
        using var document = Parse(record);
        Assert.Equal("check-1", document.RootElement.GetProperty("checkId").GetString());
        Assert.Equal("becky", document.RootElement.GetProperty("subject").GetString());
        Assert.Equal(0.6m, document.RootElement.GetProperty("propensity").GetDecimal());
        var terms = document.RootElement.GetProperty("terms");
        Assert.Equal(0.4m, terms.GetProperty("raw").GetDecimal());
        Assert.Equal(1.5m, terms.GetProperty("scale").GetDecimal());
        Assert.Equal(0.6m, terms.GetProperty("effective").GetDecimal());
        Assert.Equal(0.25m, document.RootElement.GetProperty("draw").GetDecimal());
        Assert.Equal("outcome.yes", document.RootElement.GetProperty("outcome").GetString());
    }

    [Fact]
    public void ContractIssued_HasTheAgentAndRenderedContract()
    {
        var record = DramaDebugEvents.ContractIssuedEvent(SessionId, StepId, "becky", "must include: her hand");

        AssertEvent(record, DramaDebugEvents.ContractIssued, StepId);
        using var document = Parse(record);
        Assert.Equal("becky", document.RootElement.GetProperty("agentId").GetString());
        Assert.Equal("must include: her hand", document.RootElement.GetProperty("contract").GetString());
    }

    [Fact]
    public void RenderCompleted_HasTheCallAndChannelLengths()
    {
        var call = MakeCall("call-render-1", 7, "deepseek-flash", "TestProvider");
        var render = new RenderRecord("becky", "She smiles.", [new CovertSegment("touch", "His hand.")], "She wants more.", [call.CallId]);
        var record = DramaDebugEvents.RenderCompletedEvent(SessionId, StepId, "becky", call, render);

        AssertEvent(record, DramaDebugEvents.RenderCompleted, StepId);
        Assert.Equal("becky", record.ActorName);
        Assert.Equal("deepseek-flash", record.ModelIdentifier);
        Assert.Equal("TestProvider", record.ProviderName);
        Assert.Equal(7, record.DurationMs);
        using var document = Parse(record);
        Assert.Equal("becky", document.RootElement.GetProperty("agentId").GetString());
        Assert.Equal("call-render-1", document.RootElement.GetProperty("callId").GetString());
        Assert.Equal(7, document.RootElement.GetProperty("durationMs").GetInt32());
        var channels = document.RootElement.GetProperty("channels");
        Assert.Equal("She smiles.".Length, channels.GetProperty("public").GetInt32());
        Assert.Equal("His hand.".Length, channels.GetProperty("covert").GetInt32());
        Assert.Equal("She wants more.".Length, channels.GetProperty("private").GetInt32());
    }

    [Fact]
    public void VerifierResult_HasTheAttemptPassAndViolations()
    {
        var record = DramaDebugEvents.VerifierResultEvent(
            SessionId,
            StepId,
            new VerificationRecord(
                2,
                false,
                [new VerificationViolation("becky", VerificationClass.Style, "mustNotPresent: the hat")]));

        AssertEvent(record, DramaDebugEvents.VerifierResult, StepId);
        using var document = Parse(record);
        Assert.Equal(2, document.RootElement.GetProperty("attempt").GetInt32());
        Assert.False(document.RootElement.GetProperty("pass").GetBoolean());
        var violation = Assert.Single(document.RootElement.GetProperty("violations").EnumerateArray());
        Assert.Equal("becky", violation.GetProperty("agentId").GetString());
        Assert.Equal("Style", violation.GetProperty("class").GetString());
        Assert.Equal("mustNotPresent: the hat", violation.GetProperty("evidence").GetString());
    }

    [Fact]
    public void RepairAttempt_HasTheAgentAttemptAndQuotedViolations()
    {
        var record = DramaDebugEvents.RepairAttemptEvent(
            SessionId,
            StepId,
            "becky",
            2,
            [new VerificationViolation("becky", VerificationClass.Format, "format: missing public tag")]);

        AssertEvent(record, DramaDebugEvents.RepairAttempt, StepId);
        using var document = Parse(record);
        Assert.Equal("becky", document.RootElement.GetProperty("agentId").GetString());
        Assert.Equal(2, document.RootElement.GetProperty("attempt").GetInt32());
        var violation = Assert.Single(document.RootElement.GetProperty("violations").EnumerateArray());
        Assert.Equal("Format", violation.GetProperty("class").GetString());
        Assert.Equal("format: missing public tag", violation.GetProperty("evidence").GetString());
    }

    [Fact]
    public void ProseDeviation_HasTheClassPolicyAndEvidence()
    {
        var record = DramaDebugEvents.ProseDeviationEvent(
            SessionId,
            StepId,
            "becky",
            VerificationClass.Style,
            VerifierAction.AcceptWithDeviation,
            "style: too ornate");

        AssertEvent(record, DramaDebugEvents.ProseDeviation, StepId);
        using var document = Parse(record);
        Assert.Equal("Style", document.RootElement.GetProperty("class").GetString());
        Assert.Equal("AcceptWithDeviation", document.RootElement.GetProperty("policy").GetString());
        Assert.Equal("style: too ornate", document.RootElement.GetProperty("evidence").GetString());
    }

    [Fact]
    public void ExtractionResult_HasTheFactsAndReconciliation()
    {
        var fact = ExtractedFactRecord();
        var reconciliation = new ReconciliationResult([fact], [], [], [], [], [], []);
        var record = DramaDebugEvents.ExtractionResultEvent(SessionId, StepId, [fact], reconciliation, []);

        AssertEvent(record, DramaDebugEvents.ExtractionResult, StepId);
        using var document = Parse(record);
        var facts = document.RootElement.GetProperty("facts");
        Assert.Equal(1, facts.GetArrayLength());
        var extracted = Assert.Single(facts.EnumerateArray());
        Assert.Equal("becky", extracted.GetProperty("agentId").GetString());
        Assert.Equal("fact.first-kiss", extracted.GetProperty("factTypeId").GetString());
        var result = document.RootElement.GetProperty("reconciliation");
        Assert.Equal(1, result.GetProperty("accepted").GetArrayLength());
        Assert.Equal(0, result.GetProperty("rejected").GetArrayLength());
        Assert.Equal(0, result.GetProperty("violations").GetArrayLength());
        Assert.Equal(0, result.GetProperty("deviations").GetArrayLength());
    }

    [Fact]
    public void FactCommitted_HasTheFactIdentityAndProvenance()
    {
        var record = DramaDebugEvents.FactCommittedEvent(SessionId, StepId, FactRecord());

        AssertEvent(record, DramaDebugEvents.FactCommitted, StepId);
        using var document = Parse(record);
        Assert.Equal("f1:1", document.RootElement.GetProperty("factId").GetString());
        Assert.Equal("fact.first-kiss", document.RootElement.GetProperty("factTypeId").GetString());
        Assert.Equal("becky", document.RootElement.GetProperty("args").GetProperty("agent").GetString());
        Assert.Equal("Engine", document.RootElement.GetProperty("provenance").GetString());
        Assert.Equal("Public", document.RootElement.GetProperty("channel").GetString());
    }

    [Fact]
    public void BeliefChanged_HasTheHolderPropositionAndValues()
    {
        var update = new BeliefUpdate("becky", "proposition.kissed", true, 0.8m, 2, "None");
        var record = DramaDebugEvents.BeliefChangedEvent(SessionId, StepId, update, before: false);

        AssertEvent(record, DramaDebugEvents.BeliefChanged, StepId);
        using var document = Parse(record);
        Assert.Equal("becky", document.RootElement.GetProperty("holderId").GetString());
        Assert.Equal("proposition.kissed", document.RootElement.GetProperty("propositionKey").GetString());
        Assert.False(document.RootElement.GetProperty("before").GetBoolean());
        Assert.True(document.RootElement.GetProperty("after").GetBoolean());
    }

    [Fact]
    public void MilestoneRecorded_HasTheRecognizerMilestoneAndFact()
    {
        var record = DramaDebugEvents.MilestoneRecordedEvent(
            SessionId,
            StepId,
            new MilestoneUpdate("arc.party", "first-kiss", "f1:1"));

        AssertEvent(record, DramaDebugEvents.MilestoneRecorded, StepId);
        using var document = Parse(record);
        Assert.Equal("arc.party", document.RootElement.GetProperty("recognizerId").GetString());
        Assert.Equal("first-kiss", document.RootElement.GetProperty("milestoneId").GetString());
        Assert.Equal("f1:1", document.RootElement.GetProperty("factId").GetString());
    }

    [Fact]
    public void ArcRecognized_HasTheInstanceBindingsAndBasin()
    {
        var arc = new ArcInstance(
            "arc.party:becky:dean",
            "arc.party",
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["a"] = "becky", ["b"] = "dean" },
            1,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["first-kiss"] = "f1:1" },
            "together");
        var record = DramaDebugEvents.ArcRecognizedEvent(SessionId, StepId, arc);

        AssertEvent(record, DramaDebugEvents.ArcRecognized, StepId);
        using var document = Parse(record);
        Assert.Equal("arc.party:becky:dean", document.RootElement.GetProperty("instanceId").GetString());
        Assert.Equal("arc.party", document.RootElement.GetProperty("recognizerId").GetString());
        Assert.Equal("becky", document.RootElement.GetProperty("bindings").GetProperty("a").GetString());
        Assert.Equal("dean", document.RootElement.GetProperty("bindings").GetProperty("b").GetString());
        Assert.Equal("together", document.RootElement.GetProperty("basin").GetString());
    }

    [Fact]
    public void SteerApplied_HasTheTextTargetAndRationalization()
    {
        var record = DramaDebugEvents.SteerAppliedEvent(SessionId, StepId, "push them together", "becky", "the party is ending");

        AssertEvent(record, DramaDebugEvents.SteerApplied, StepId);
        using var document = Parse(record);
        Assert.Equal("push them together", document.RootElement.GetProperty("text").GetString());
        Assert.Equal("becky", document.RootElement.GetProperty("target").GetString());
        Assert.Equal("the party is ending", document.RootElement.GetProperty("rationalization").GetString());
    }

    [Fact]
    public void BoundaryBlocked_HasTheRuleStageAndEvidence()
    {
        var record = DramaDebugEvents.BoundaryBlockedEvent(
            SessionId,
            StepId,
            "boundary.no-same-sex",
            "verification",
            "boundaryHit: hard boundary rule 'boundary.no-same-sex' forbids the term 'x'.");

        AssertEvent(record, DramaDebugEvents.BoundaryBlocked, StepId);
        using var document = Parse(record);
        Assert.Equal("boundary.no-same-sex", document.RootElement.GetProperty("ruleId").GetString());
        Assert.Equal("verification", document.RootElement.GetProperty("stage").GetString());
        Assert.Contains("forbids the term", document.RootElement.GetProperty("evidence").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public void GenesisCompleted_HasTheModeAcceptanceDiagnosticsAndHash()
    {
        var record = DramaDebugEvents.GenesisCompletedEvent(
            SessionId,
            "genesis:session-1",
            "AutoAccept",
            "AutoAccept",
            [new GenesisDiagnostic("GEN-W01", "Warning", "a warning", "backstory", false)],
            "hash-1");

        AssertEvent(record, DramaDebugEvents.GenesisCompleted, "genesis:session-1");
        using var document = Parse(record);
        Assert.Equal("AutoAccept", document.RootElement.GetProperty("mode").GetString());
        Assert.Equal("AutoAccept", document.RootElement.GetProperty("acceptedBy").GetString());
        var diagnostic = Assert.Single(document.RootElement.GetProperty("diagnostics").EnumerateArray());
        Assert.Equal("GEN-W01", diagnostic.GetProperty("code").GetString());
        Assert.Equal("Warning", diagnostic.GetProperty("severity").GetString());
        Assert.Equal("a warning", diagnostic.GetProperty("message").GetString());
        Assert.Equal("backstory", diagnostic.GetProperty("field").GetString());
        Assert.False(diagnostic.GetProperty("blocksStart").GetBoolean());
        Assert.Equal("hash-1", document.RootElement.GetProperty("stateHash").GetString());
    }

    [Fact]
    public void ProjectionFailed_HasTheStepIndexCodeAndError()
    {
        var record = DramaDebugEvents.ProjectionFailedEvent(SessionId, StepId, 1, "DRAMA-PRJ-001", "no legacy session");

        AssertEvent(record, DramaDebugEvents.ProjectionFailed, StepId);
        Assert.Equal("Error", record.Severity);
        using var document = Parse(record);
        Assert.Equal(1, document.RootElement.GetProperty("stepIndex").GetInt32());
        Assert.Equal("DRAMA-PRJ-001", document.RootElement.GetProperty("code").GetString());
        Assert.Equal("no legacy session", document.RootElement.GetProperty("error").GetString());
    }

    [Fact]
    public void StepCommitted_HasTheStepHashDurationAndCallCount()
    {
        var record = DramaDebugEvents.StepCommittedEvent(SessionId, StepId, 1, "hash-1", 120, 4);

        AssertEvent(record, DramaDebugEvents.StepCommitted, StepId);
        Assert.Equal(120, record.DurationMs);
        using var document = Parse(record);
        Assert.Equal(1, document.RootElement.GetProperty("stepIndex").GetInt32());
        Assert.Equal("hash-1", document.RootElement.GetProperty("stateHash").GetString());
        Assert.Equal(120, document.RootElement.GetProperty("durationMs").GetInt32());
        Assert.Equal(4, document.RootElement.GetProperty("calls").GetInt32());
    }

    [Fact]
    public void StepFailed_HasTheCodeMessageAndStage()
    {
        var record = DramaDebugEvents.StepFailedEvent(SessionId, StepId, 1, "DRAMA-SEL-001", "nothing eligible", "select");

        AssertEvent(record, DramaDebugEvents.StepFailed, StepId);
        Assert.Equal("Error", record.Severity);
        using var document = Parse(record);
        Assert.Equal(1, document.RootElement.GetProperty("stepIndex").GetInt32());
        Assert.Equal("DRAMA-SEL-001", document.RootElement.GetProperty("code").GetString());
        Assert.Equal("nothing eligible", document.RootElement.GetProperty("message").GetString());
        Assert.Equal("select", document.RootElement.GetProperty("stage").GetString());
    }

    [Fact]
    public void CompletionDeferred_HasTheUncoveredBasinsAndReason()
    {
        var record = DramaDebugEvents.CompletionDeferredEvent(
            SessionId,
            StepId,
            7,
            ["arc.affair:fling-ended"],
            "the arcs rest in basins [arc.affair:fling-ended] but no closing storylet declares them; the session continues");

        AssertEvent(record, DramaDebugEvents.CompletionDeferred, StepId);
        Assert.Equal("Warning", record.Severity);
        using var document = Parse(record);
        Assert.Equal(7, document.RootElement.GetProperty("stepIndex").GetInt32());
        var basins = document.RootElement.GetProperty("basins").EnumerateArray().Select(item => item.GetString()).ToList();
        Assert.Equal(new[] { "arc.affair:fling-ended" }, basins);
        Assert.Contains(
            "the session continues",
            document.RootElement.GetProperty("reason").GetString(),
            StringComparison.Ordinal);
    }

    private static void AssertEvent(RolePlayDebugEventRecord record, string kind, string? correlationId)
    {
        Assert.Equal(kind, record.EventKind);
        Assert.Equal(SessionId, record.SessionId);
        Assert.Equal(correlationId, record.CorrelationId);
    }

    private static JsonDocument Parse(RolePlayDebugEventRecord record) => JsonDocument.Parse(record.MetadataJson);

    private static DramaLlmCallRecord MakeCall(string callId, int durationMs, string model, string provider)
        => new(
            callId,
            SessionId,
            StepId,
            "DramaRender",
            "render:becky",
            1,
            model,
            provider,
            "{}",
            "<public>She smiles.</public>",
            null,
            durationMs,
            DateTime.UtcNow,
            null);

    private static ExtractedFact ExtractedFactRecord()
        => new(
            "becky",
            "fact.first-kiss",
            FactProvenance.Prose,
            "Public",
            null,
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["agent"] = "becky" },
            0.8m,
            "he kissed her");

    private static Fact FactRecord()
        => new(
            "f1:1",
            "fact.first-kiss",
            new SortedDictionary<string, object>(StringComparer.Ordinal) { ["agent"] = "becky" },
            "Engine",
            "Public",
            true,
            12,
            1,
            false,
            null,
            "he kissed her");
}
