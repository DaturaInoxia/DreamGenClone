using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Boundaries;

/// <summary>
/// B-170 T-S2-61 / ARCHITECTURE-V2 sections 11.1, 13 and 17: hard content boundaries are filters, never weights
/// (I-06), and a boundary can never be overridden.
/// <para>
/// S2 has no free-text steer intake surface yet (the steer contract clause arrives with the later slice), so the three
/// intake points the engine actually has are covered instead:
/// </para>
/// <list type="bullet">
/// <item>a <b>tag</b> rule and a <b>CEL predicate</b> rule filter the storylet out at selection (intake, before any
/// model call);</item>
/// <item>a <b>lexicon</b> rule that a rendered position's prose hits is rejected by the deterministic verifier and the
/// repair loop with <c>DRAMA-BND-001</c>.</item>
/// </list>
/// <para>
/// Every case asserts the same invariant: the step leaves the committed state untouched. No committed journal row is
/// written, the session head hash and index do not move, the failed attempt is journaled for inspection, and replay back
/// to the head still reproduces the pre-step state hash.
/// </para>
/// </summary>
public sealed class BoundaryRejectionTests
{
    private const string ForbiddenTerm = "cuckold";

    [Fact]
    public async Task RenderProseThatHitsALexiconBoundary_IsRejectedWithDramaBnd001_AndNothingCommits()
    {
        const string boundaryId = "boundary.no-degrading-terms";
        var rendered =
            "<public>She lets a " + ForbiddenTerm + "'s smile play at her mouth while the table goes quiet.</public>";

        await using var harness = await DramaStepHarness.CreateWithBoundariesAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk()],
            [DramaFixtures.Boundary(boundaryId, BoundaryKind.Lexicon, lexicon: [ForbiddenTerm])],
            rendered,
            DramaStepHarness.VerifierPass);

        var headBefore = await ReadHeadAsync(harness);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.Equal(DramaStepStatus.Failed, result.Status);
        Assert.Equal("DRAMA-BND-001", result.FailureCode);
        Assert.Contains(boundaryId, result.FailureMessage!, StringComparison.Ordinal);
        Assert.Contains(ForbiddenTerm, result.FailureMessage!, StringComparison.Ordinal);

        // The deterministic verifier produced the violation, and the repair loop reported it as a boundary block.
        var blocked = Assert.Single(
            harness.Sink.Events,
            e => e.EventKind == "DramaBoundaryBlocked");
        Assert.Contains(boundaryId, blocked.MetadataJson, StringComparison.Ordinal);
        Assert.Contains("\"stage\":\"verification\"", blocked.MetadataJson, StringComparison.Ordinal);

        await AssertCommittedStateUnchangedAsync(harness, headBefore);
        await AssertFailedAttemptJournaledAsync(harness, "DRAMA-BND-001", boundaryId);
    }

    [Fact]
    public async Task TagBoundary_FiltersTheStepAtIntakeBeforeAnyModelCall_AndNothingCommits()
    {
        var blockedStorylet = DramaFixtures.MakeStorylet(
            "party.explicit-beat",
            roles: [DramaFixtures.Role("wife")],
            tags: ["agenda:socialize", "content:explicit"],
            interest: "10");
        var boundary = DramaFixtures.Boundary("boundary.no-explicit", BoundaryKind.Tag, tags: ["content:explicit"]);

        await using var harness = await DramaStepHarness.CreateWithBoundariesAsync(
            maxRepairs: 0,
            [blockedStorylet],
            [boundary]);

        var headBefore = await ReadHeadAsync(harness);

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId));

        Assert.Equal("DRAMA-SEL-001", exception.Code);
        Assert.Contains("'" + blockedStorylet.Id + "'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("boundary:" + boundary.Id, exception.Message, StringComparison.Ordinal);

        // A tag boundary is a filter at selection: the step never reaches a render, verifier, close, or extraction call.
        Assert.Empty(harness.Completion.Requests);

        await AssertCommittedStateUnchangedAsync(harness, headBefore);
        await AssertFailedAttemptJournaledAsync(harness, "DRAMA-SEL-001", "boundary:" + boundary.Id);
    }

    [Fact]
    public async Task PredicateBoundary_FiltersTheStepAtIntake_AndNothingCommits()
    {
        const string boundaryId = "boundary.no-attention";
        var storylet = DramaFixtures.MakeStorylet(
            "party.smalltalk",
            roles: [DramaFixtures.Role("wife")],
            tags: ["agenda:socialize"],
            interest: "10");

        // Becky's need.attention is 50 in the shared fixture state, so this CEL predicate forbids the step.
        await using var harness = await DramaStepHarness.CreateWithBoundariesAsync(
            maxRepairs: 0,
            [storylet],
            [DramaFixtures.Boundary(boundaryId, BoundaryKind.Predicate, predicate: "agent(wife).need.attention >= 50")]);

        var headBefore = await ReadHeadAsync(harness);

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId));

        Assert.Equal("DRAMA-SEL-001", exception.Code);
        Assert.Contains("boundary:" + boundaryId, exception.Message, StringComparison.Ordinal);
        Assert.Empty(harness.Completion.Requests);

        await AssertCommittedStateUnchangedAsync(harness, headBefore);
        await AssertFailedAttemptJournaledAsync(harness, "DRAMA-SEL-001", "boundary:" + boundaryId);
    }

    [Fact]
    public async Task PredicateBoundary_ThatTheStateDoesNotSatisfy_DoesNotBlock()
    {
        var storylet = DramaFixtures.MakeStorylet(
            "party.smalltalk",
            roles: [DramaFixtures.Role("wife")],
            tags: ["agenda:socialize"],
            interest: "10");

        // The same rule shape as the blocking test, but its predicate is false for the fixture state: the CEL rule (not
        // the mere presence of a boundary) is what filters the step, so here the step commits.
        await using var harness = await DramaStepHarness.CreateWithBoundariesAsync(
            maxRepairs: 0,
            [storylet],
            [DramaFixtures.Boundary("boundary.no-attention", BoundaryKind.Predicate, predicate: "agent(wife).need.attention > 1000")],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.Equal(DramaStepStatus.Committed, result.Status);
        var committed = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        // The harness starts after the played prologue (step 1), so the first played moment step is 2.
        Assert.Equal(2, committed.StepIndex);
    }

    /// <summary>
    /// ATTRIBUTION (2026-11-23): the ambiguity policy at the surface that killed the measured night. A lexicon term in the
    /// reader close whose PAIR cannot be attributed is a journaled warning — the step commits — while a CONFIRMED pair is
    /// still the hard <c>DRAMA-BND-001</c> it always was. A false positive at the close is worse than a missed catch.
    /// </summary>
    [Fact]
    public async Task CloseWithAnUnattributedBoundaryTerm_CommitsWithAWarning_NotDramaBnd001()
    {
        var rule = SameSexRule();
        const string AmbiguousClose = "In the dark a kiss landed and nobody could say whose.";

        await using var harness = await DramaStepHarness.CreateWithBoundariesAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk()],
            [rule],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            AmbiguousClose);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.Equal(DramaStepStatus.Committed, result.Status);
        Assert.Null(result.FailureCode);

        // The warning is visible (the debug event) and the deviation is durable in the committed row.
        var warning = Assert.Single(harness.Sink.Events, e => e.EventKind == "DramaBoundaryAmbiguous");
        Assert.Contains(rule.Id, warning.MetadataJson, StringComparison.Ordinal);
        Assert.DoesNotContain(harness.Sink.Events, e => e.EventKind == "DramaBoundaryBlocked");

        var committed = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        Assert.NotNull(committed.VerificationJson);
        Assert.Contains("could not be attributed", committed.VerificationJson!, StringComparison.Ordinal);

        // The control that proves the rule still bites: a CONFIRMED pair in the same close position fails the step.
        await using var confirmed = await DramaStepHarness.CreateWithBoundariesAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk()],
            [rule],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            "Ken kissed Dean, hard and unpracticed.");

        var exception = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => confirmed.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId));
        Assert.Equal("DRAMA-BND-001", exception.Code);
        Assert.Contains("between two men", exception.Message, StringComparison.Ordinal);
    }

    private static BoundaryRuleEntry SameSexRule()
        => DramaFixtures.Boundary(
            "boundary.deal-breaker.gay",
            BoundaryKind.Tag,
            tags: ["same-sex"],
            lexicon: ["kiss", "kissed", "mouth on", "mouth against"],
            clause: "any contact or kiss between two men; a man's mouth on another man's mouth or body",
            sex: BoundaryRule.SameSex);

    /// <summary>The session head the invariant compares against: index, status, and the hash replay must reproduce.</summary>
    private static async Task<HeadBefore> ReadHeadAsync(DramaStepHarness harness)
    {
        var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        Assert.NotNull(session);
        Assert.NotNull(session!.HeadStateHash);

        return new HeadBefore(session.HeadStepIndex, session.HeadStateHash!, session.Status);
    }

    /// <summary>
    /// "The step leaves the committed state unchanged": no committed row, the head index/hash/status did not move, and a
    /// replay of the journal still rebuilds the same head hash from the genesis snapshot.
    /// </summary>
    private static async Task AssertCommittedStateUnchangedAsync(DramaStepHarness harness, HeadBefore before)
    {
        var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        Assert.NotNull(session);
        Assert.Equal(before.HeadStepIndex, session!.HeadStepIndex);
        Assert.Equal(before.HeadStateHash, session.HeadStateHash);
        Assert.Equal(before.Status, session.Status);

        Assert.Empty(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));

        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, before.HeadStepIndex);
        Assert.Equal(before.HeadStateHash, replay.StateHash);
        Assert.Equal(StateHasher.Compute(harness.Head), replay.StateHash);
    }

    /// <summary>The rejected attempt is still journaled (DATA-MODEL 2.5), so the operator can inspect why nothing moved.</summary>
    private static async Task AssertFailedAttemptJournaledAsync(DramaStepHarness harness, string code, string namedInFailure)
    {
        var failed = Assert.Single(await harness.Db.Journal.LoadStepsAsync(DramaStepHarness.SessionId));

        Assert.Equal(DramaStepStatus.Failed, failed.Status);
        Assert.Null(failed.StateHashAfter);
        Assert.NotNull(failed.FailureJson);
        Assert.Contains(code, failed.FailureJson!, StringComparison.Ordinal);
        Assert.Contains(namedInFailure, failed.FailureJson!, StringComparison.Ordinal);
        Assert.Contains(harness.Sink.Events, e => e.EventKind == "DramaStepFailed");
    }

    private sealed record HeadBefore(int HeadStepIndex, string HeadStateHash, DramaSessionStatus Status);
}
