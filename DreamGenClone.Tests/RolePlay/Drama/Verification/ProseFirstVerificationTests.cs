using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;
using ChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Rendering.ChannelFormat;

namespace DreamGenClone.Tests.RolePlay.Drama.Verification;

/// <summary>
/// GROK-PROSE-FIRST (2026-12-28): the Prose-first verification profile's acceptance and repair behaviour. A
/// literary-only finding (a replay of an already-played, non-state-changing action, or a harmless recap / repeated
/// closing passage) commits as a journaled warning with zero repair rounds; everything the classifier cannot
/// establish as literary-only — place drift, a finding with no previous page, a wrong required act, a hard boundary,
/// unparseable output — stays blocking, and the configured one repair round is exhausted exactly once. A Strict
/// policy (no proseFirst block) keeps the existing behaviour for the same prose.
/// </summary>
public sealed class ProseFirstVerificationTests
{
    [Fact]
    public void NarrationExtension_IsExplicit_AndMissingItsFlagFailsValidation()
    {
        var legacy = ProseFirstPolicy();
        var json = System.Text.Json.JsonSerializer.Serialize(legacy, DramaJson.Options);
        var validated = Assert.IsType<VerifierPolicy>(
            PayloadSchemaValidator.Validate(CatalogKinds.VerifierPolicy, "verifier.old", json));
        Assert.Null(validated.ProseFirst!.Narration);

        var invalid = legacy with
        {
            ProseFirst = new ProseFirstSettings(true, true, new ProseFirstNarrationSettings(null)),
        };
        var error = Assert.Throws<DramaConfigurationException>(() =>
            PayloadSchemaValidator.Validate(CatalogKinds.VerifierPolicy, "verifier.new",
                System.Text.Json.JsonSerializer.Serialize(invalid, DramaJson.Options)));
        Assert.Contains("proseFirst.narration.allowParticipantInteriority", error.Message, StringComparison.Ordinal);
    }
    private const string PreviousPage =
        "The room settles into the moment before anyone speaks, and her hand rests on the green felt while nobody " +
        "moves. She leans in and holds his gaze across the table.";

    private const string ReportedClosing =
        "The alcove's shadow wrapped them tighter, the crackle of the distant fire and the laughter from the second " +
        "couch underscoring how exposed they stayed even here, yet that very vulnerability only deepened the " +
        "suggestive pull, their bodies attuned in the moment with light electric tension that promised more " +
        "without crossing into the visible.";

    private static readonly VerificationViolation[] NoViolations = [];

    // --- The profile fixtures -------------------------------------------------

    private static VerifierPolicy ProseFirstPolicy(int maxRepairs = 1)
    {
        var strict = DramaVerifyFixtures.Policy(maxRepairs);
        return strict with
        {
            ProseFirst = new ProseFirstSettings(AdvisoryReplay: true, AdvisoryRecap: true),
        };
    }

    private static VerifierPolicy ProseFirstReplayOnlyPolicy()
    {
        var strict = DramaVerifyFixtures.Policy(maxRepairs: 1);
        return strict with
        {
            ProseFirst = new ProseFirstSettings(AdvisoryReplay: true, AdvisoryRecap: false),
        };
    }

    // --- The violation fixtures ----------------------------------------------

    /// <summary>A replay of already-played material: the parser's promoted missed "Continue:" clause form.</summary>
    private static VerificationViolation Replay(string quote)
        => new(
            RepairLoop.SceneAgentId,
            VerificationClass.Continuity,
            VerificationKinds.Evidence(
                VerificationKinds.MustIncludeMissing,
                $"missed clause: Continue: the encounter already open is this beat's scene - the prose instead: \"{quote}\""));

    /// <summary>A harmless recap / repeated closing passage: the same quote without the "Continue:" marker.</summary>
    private static VerificationViolation Recap(string quote)
        => new(
            RepairLoop.SceneAgentId,
            VerificationClass.Continuity,
            VerificationKinds.Evidence(
                VerificationKinds.MustIncludeMissing,
                $"missed clause: the page repeats the closing passage - the prose instead: \"{quote}\""));

    private static VerificationViolation LocationDrift()
        => new(
            RepairLoop.SceneAgentId,
            VerificationClass.Continuity,
            VerificationKinds.Evidence(
                VerificationKinds.LocationDrift,
                "the page opened \"In the guest room at the top of the stairs\" but the beat is staged in the garden"));

    private static VerificationViolation Boundary()
        => new(
            "becky",
            VerificationClass.Boundary,
            VerificationKinds.Evidence(
                VerificationKinds.BoundaryHit,
                "hard boundary rule 'no-kissing': the scene shows a kiss"));

    private static VerificationViolation WrongAct()
        => new(
            "becky",
            VerificationClass.Commitment,
            VerificationKinds.Evidence(
                VerificationKinds.MustIncludeMissing,
                "missed clause: her hand comes to rest on the felt"));

    // --- The advisory commits as a warning ------------------------------------

    [Fact]
    public async Task ProseFirst_ReplayOfAlreadyPlayedAction_CommitsAsWarningWithZeroRepairRounds()
    {
        var render = new ScriptedRenderClient();
        var verifier = new ScriptedVerifierClient([Replay("She leans in and holds his gaze")]);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(ProseFirstPolicy(), Replay: true));

        var accepted = Assert.IsType<RepairOutcome.AcceptedWithDeviation>(outcome);
        // One pass: the warning never triggered a rewrite and never consumed the repair round.
        Assert.Single(accepted.Attempts);
        Assert.Equal(1, verifier.Calls);
        Assert.Equal(1, render.Calls);
        Assert.Single(render.ScenePrompts);

        // The warning is journaled where it was found, marked as advisory, and the step commits with it.
        var deviation = Assert.Single(sink.Events, e => e.EventKind == "DramaProseDeviation");
        Assert.Contains("advisory(prose-first): ", deviation.MetadataJson, StringComparison.Ordinal);
        Assert.Contains(accepted.Violations, violation =>
            violation.Evidence.StartsWith(ProseFirstAdvisory.AdvisoryPrefix, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ProseFirst_RepeatedClosingPassage_CommitsAsWarningWithZeroRepairRounds()
    {
        var render = new ScriptedRenderClient();
        var verifier = new ScriptedVerifierClient([Recap("her hand rests on the green felt")]);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(ProseFirstPolicy(), Replay: true));

        var accepted = Assert.IsType<RepairOutcome.AcceptedWithDeviation>(outcome);
        Assert.Single(accepted.Attempts);
        Assert.Equal(1, verifier.Calls);
        Assert.Equal(1, render.Calls);
        Assert.Single(sink.Events, e => e.EventKind == "DramaProseDeviation");
    }

    [Theory]
    [InlineData(": ", '"', '"')]
    [InlineData(" (", '"', '"')]
    [InlineData(": ", '\u201c', '\u201d')]
    public async Task ProseFirst_VerbatimReplayWording_CommitsWithoutRepair(
        string separator, char openingQuote, char closingQuote)
    {
        var finding = new VerificationViolation(
            RepairLoop.SceneAgentId,
            VerificationClass.Continuity,
            VerificationKinds.Evidence(
                VerificationKinds.MustIncludeMissing,
                "missed clause: Continue: the encounter already open is this beat's scene - continue from the " +
                "previous page, not a cut back to the party and not a restart of the moment. - the scene opens by " +
                $"replaying the previous page's closing sentence verbatim{separator}{openingQuote}{ReportedClosing}{closingQuote}"));
        var render = new ScriptedRenderClient { SceneText = ReportedClosing + " Her hand rests there." };
        var verifier = new ScriptedVerifierClient([finding]);
        var loop = new RepairLoop(render, verifier, new RecordingDebugSink());
        var request = Request(ProseFirstPolicy(), Replay: true) with { PreviousPageText = ReportedClosing };

        var accepted = Assert.IsType<RepairOutcome.AcceptedWithDeviation>(await loop.RunAsync(request));

        Assert.Single(accepted.Attempts);
        Assert.Equal(1, verifier.Calls);
        Assert.Single(render.ScenePrompts);
        Assert.Contains(accepted.Violations, ProseFirstAdvisory.IsMarked);
    }

    /// <summary>
    /// Session `9aed5daa` step 27 (2026-12-29): the replayed closing paragraph was a light paraphrase ("his hand racing
    /// faster against her pussy" -> "his fingers racing faster against Becky's soaked pussy"), so exact containment did
    /// not classify it and the Prose-first replay warning stayed blocking. The near-verbatim replay must be a warning and
    /// the step must commit with zero repair rounds.
    /// </summary>
    [Fact]
    public async Task ProseFirst_NearVerbatimReplay_CommitsAsWarningWithoutRepair()
    {
        const string previousPage =
            "Dean changed the pace suddenly, his hand racing faster against her pussy in confident assertion that read "
            + "every quiver of her responsive body, and Becky lost her own rhythm in response, her strokes faltering "
            + "into quicker, uneven pulls as the urgent need to come pulled tighter at her core.";
        const string quote =
            "Dean changed the pace suddenly, his fingers racing faster against Becky's soaked pussy in confident "
            + "assertion that read every quiver of her responsive body. Becky lost her own rhythm in response, her "
            + "strokes faltering into quicker, uneven pulls along his freed cock as the urgent need to come pulled "
            + "tighter at her core.";
        var finding = new VerificationViolation(
            RepairLoop.SceneAgentId,
            VerificationClass.Continuity,
            VerificationKinds.Evidence(
                VerificationKinds.MustIncludeMissing,
                "missed clause: Continue: the encounter already open is this beat's scene - continue from the previous " +
                "page, not a cut back to the party and not a restart of the moment. The scene opens by replaying the " +
                $"previous page's final paragraph almost verbatim: \"{quote}\" matches the previous page's closing."));
        var render = new ScriptedRenderClient { SceneText = quote + " Her hand rests there." };
        var verifier = new ScriptedVerifierClient([finding]);
        var loop = new RepairLoop(render, verifier, new RecordingDebugSink());
        var request = Request(ProseFirstPolicy(), Replay: true) with { PreviousPageText = previousPage };

        var accepted = Assert.IsType<RepairOutcome.AcceptedWithDeviation>(await loop.RunAsync(request));

        Assert.Single(accepted.Attempts);
        Assert.Equal(1, verifier.Calls);
        Assert.Equal(1, render.Calls);
        Assert.Contains(accepted.Violations, ProseFirstAdvisory.IsMarked);
    }

    [Fact]
    public async Task ProseFirst_VerbatimReplayAndPrivateWordOverrun_AreWarningsWithoutRepair()
    {
        var finding = new VerificationViolation(
            RepairLoop.SceneAgentId,
            VerificationClass.Continuity,
            VerificationKinds.Evidence(
                VerificationKinds.MustIncludeMissing,
                "missed clause: Continue: the encounter already open is this beat's scene - the scene opens by " +
                $"replaying the previous page's closing sentence verbatim: \"{ReportedClosing}\""));
        var policy = ProseFirstPolicy();
        policy.PerClass["Style"] = VerifierAction.RejectStep;
        var render = new ScriptedRenderClient
        {
            SceneText = ReportedClosing + " Her hand rests there.",
            PrivateText = DramaVerifyFixtures.Words(91),
        };
        var verifier = new ScriptedVerifierClient([finding]);
        var loop = new RepairLoop(render, verifier, new RecordingDebugSink());
        var request = Request(policy, Replay: true) with { PreviousPageText = ReportedClosing };

        var accepted = Assert.IsType<RepairOutcome.AcceptedWithDeviation>(await loop.RunAsync(request));

        Assert.Single(accepted.Attempts);
        Assert.Equal(1, verifier.Calls);
        Assert.Equal(1, render.Calls);
        Assert.Single(render.ScenePrompts);
        Assert.Contains(accepted.Violations, ProseFirstAdvisory.IsMarked);
        Assert.Contains(accepted.Violations, violation =>
            violation.Class == VerificationClass.Style
            && violation.Evidence.Contains("91 words in the private channel", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ProseFirst_RecapFlagOff_TheRecapStaysBlocking()
    {
        var render = new ScriptedRenderClient();
        var verifier = new ScriptedVerifierClient(
            [Recap("her hand rests on the green felt")],
            [Recap("her hand rests on the green felt")]);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        // The profile turns advisory REPLAY on and advisory RECAP off: the recap is repaired once, then the round is
        // exhausted and the step fails with the violation visible.
        var outcome = await loop.RunAsync(Request(ProseFirstReplayOnlyPolicy(), Replay: true));

        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Equal("DRAMA-VER-001", rejected.Code);
        Assert.Equal(2, rejected.Attempts.Count);
        Assert.Equal(2, verifier.Calls);
        Assert.Empty(sink.Events.Where(e => e.EventKind == "DramaProseDeviation"));
    }

    // --- What stays blocking ---------------------------------------------------

    [Fact]
    public async Task ProseFirst_ReplayNotInThePreviousPage_StaysBlockingAndExhaustsOneRound()
    {
        var render = new ScriptedRenderClient();
        var verifier = new ScriptedVerifierClient(
            [Replay("She rises and walks to the window")],
            [Replay("She rises and walks to the window")]);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        // The quoted prose is not already-played material from the previous page, so the finding cannot be
        // established as literary-only: it stays blocking, and the one configured round is spent on it.
        var outcome = await loop.RunAsync(Request(ProseFirstPolicy(), Replay: true));

        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Equal("DRAMA-VER-001", rejected.Code);
        Assert.Equal(2, rejected.Attempts.Count);
        Assert.Equal(2, verifier.Calls);
        Assert.Empty(sink.Events.Where(e => e.EventKind == "DramaProseDeviation"));
    }

    [Fact]
    public async Task ProseFirst_ReplayWithoutAPreviousPage_StaysBlocking()
    {
        var render = new ScriptedRenderClient();
        var verifier = new ScriptedVerifierClient(
            [Replay("She leans in and holds his gaze")],
            [Replay("She leans in and holds his gaze")]);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(ProseFirstPolicy(), Replay: false));

        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Equal("DRAMA-VER-001", rejected.Code);
        Assert.Equal(2, rejected.Attempts.Count);
    }

    [Fact]
    public async Task ProseFirst_LocationDrift_StaysBlocking()
    {
        var render = new ScriptedRenderClient();
        var verifier = new ScriptedVerifierClient([LocationDrift()], [LocationDrift()]);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(ProseFirstPolicy(), Replay: true));

        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Equal("DRAMA-VER-001", rejected.Code);
        Assert.Equal(2, rejected.Attempts.Count);
    }

    [Fact]
    public async Task ProseFirst_HardBoundary_StaysBlocking()
    {
        var render = new ScriptedRenderClient();
        var verifier = new ScriptedVerifierClient([Boundary()], [Boundary()]);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(ProseFirstPolicy(), Replay: true, boundaries:
            [DramaVerifyFixtures.LexiconBoundary("no-kissing", "kiss")]));

        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Equal("DRAMA-BND-001", rejected.Code);
    }

    [Fact]
    public async Task ProseFirst_WrongRequiredAct_StaysBlocking()
    {
        var render = new ScriptedRenderClient();
        var verifier = new ScriptedVerifierClient([WrongAct()], [WrongAct()]);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(ProseFirstPolicy(), Replay: true));

        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Equal("DRAMA-VER-001", rejected.Code);
        Assert.Equal(2, rejected.Attempts.Count);
    }

    [Fact]
    public async Task StrictProfile_TheSameReplay_StaysBlocking()
    {
        var render = new ScriptedRenderClient();
        var verifier = new ScriptedVerifierClient(
            [Replay("She leans in and holds his gaze")],
            [Replay("She leans in and holds his gaze")]);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        // The same prose under the Strict policy (no proseFirst block): blocking, repaired, then rejected.
        var outcome = await loop.RunAsync(Request(DramaVerifyFixtures.Policy(maxRepairs: 1), Replay: true));

        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Equal("DRAMA-VER-001", rejected.Code);
        Assert.Equal(2, rejected.Attempts.Count);
        Assert.Empty(sink.Events.Where(e => e.EventKind == "DramaProseDeviation"));
    }

    // --- The budget -------------------------------------------------------------

    [Fact]
    public async Task ProseFirst_TheWarningDoesNotConsumeTheRepairRound()
    {
        var render = new ScriptedRenderClient();
        var verifier = new ScriptedVerifierClient(
            [Replay("She leans in and holds his gaze"), WrongAct()],
            NoViolations);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        // Pass 1 carries the advisory warning AND a blocking wrong-act miss; the blocking miss gets the one round.
        // Pass 2 is clean, so the step passes and the warning stands journaled from pass 1.
        var outcome = await loop.RunAsync(Request(ProseFirstPolicy(), Replay: true));

        var passed = Assert.IsType<RepairOutcome.Passed>(outcome);
        Assert.Equal(2, passed.Attempts.Count);
        Assert.Equal(2, verifier.Calls);
        Assert.Contains("Preserve events, not defective sentences", render.ScenePrompts[1].UserMessage, StringComparison.Ordinal);
        Assert.DoesNotContain("word for word where you can", render.ScenePrompts[1].UserMessage, StringComparison.Ordinal);
        var deviation = Assert.Single(sink.Events, e => e.EventKind == "DramaProseDeviation");
        Assert.Contains("advisory(prose-first): ", deviation.MetadataJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProseFirst_TheOneRepairRound_IsExhaustedExactlyOnce()
    {
        var render = new ScriptedRenderClient();
        var verifier = new ScriptedVerifierClient(
            [WrongAct()],
            [WrongAct()],
            [WrongAct()]);
        var sink = new RecordingDebugSink();
        var loop = new RepairLoop(render, verifier, sink);

        var outcome = await loop.RunAsync(Request(ProseFirstPolicy(), Replay: true));

        var rejected = Assert.IsType<RepairOutcome.Rejected>(outcome);
        Assert.Equal("DRAMA-VER-001", rejected.Code);
        // Initial draft + exactly one repair round; the third scripted verdict is never spent.
        Assert.Equal(2, rejected.Attempts.Count);
        Assert.Equal(2, verifier.Calls);
    }

    // --- The classifier directly --------------------------------------------------

    [Theory]
    [InlineData('"', '"')]
    [InlineData('\u201c', '\u201d')]
    public async Task ProseFirst_QuotedContractBeforeRenderedQuote_IsAdvisory(char open, char close)
    {
        const string quote = "She leans in and holds his gaze";
        var finding = Replay(quote) with
        {
            Evidence = VerificationKinds.Evidence(
                VerificationKinds.MustIncludeMissing,
                $"missed clause: {open}Continue: the encounter already open is this beat's scene{close} - " +
                $"the scene replays the closing sentence ({open}{quote}{close}) instead of moving on"),
        };
        var render = new ScriptedRenderClient();
        var verifier = new ScriptedVerifierClient([finding]);

        var accepted = Assert.IsType<RepairOutcome.AcceptedWithDeviation>(
            await new RepairLoop(render, verifier, new RecordingDebugSink()).RunAsync(Request(ProseFirstPolicy(), Replay: true)));

        Assert.Single(accepted.Attempts);
        Assert.Equal(quote, Assert.Single(accepted.Violations, ProseFirstAdvisory.IsMarked).RenderQuote);
    }

    [Theory]
    [InlineData("becky", "Need for novelty - restless", VerificationClass.Perception, true)]
    [InlineData("ken", "Need for novelty - restless", VerificationClass.Perception, false)]
    [InlineData("becky", "She knows his secret", VerificationClass.Perception, false)]
    [InlineData("becky", " ", VerificationClass.Perception, false)]
    [InlineData("becky", "Need for novelty - restless", VerificationClass.Disclosure, false)]
    public void ParticipantInteriority_RequiresOwnSuppliedStateAndLiteraryClass(
        string subject, string stateQuote, VerificationClass type, bool advisory)
    {
        const string quote = "her restless need for novelty";
        var policy = ProseFirstPolicy() with
        {
            ProseFirst = new ProseFirstSettings(true, true, new ProseFirstNarrationSettings(true)),
        };
        var request = Request(policy, Replay: true);
        request = request with
        {
            Scene = request.Scene with
            {
                Narration = new SceneNarrationContext(new SortedDictionary<string, string>
                {
                    ["becky"] = "Need for novelty - restless",
                    ["ken"] = "Need for novelty - restless",
                }),
            },
        };
        var finding = new VerificationViolation(
            "scene", type, VerificationKinds.Evidence(VerificationKinds.ParticipantInteriority, quote),
            quote, subject, stateQuote);
        var scene = "She moves her hand; " + quote + " colors the moment.";

        Assert.Equal(advisory, ProseFirstAdvisory.IsAdvisory(request, finding, scene));
        Assert.False(ProseFirstAdvisory.IsAdvisory(
            request with { Policy = DramaVerifyFixtures.Policy() }, finding, scene));
        Assert.False(ProseFirstAdvisory.IsAdvisory(
            request with { Policy = ProseFirstPolicy() }, finding, scene));
        Assert.False(ProseFirstAdvisory.IsAdvisory(request, finding, "The cited passage is absent."));
        Assert.False(ProseFirstAdvisory.IsAdvisory(request,
            finding with { Evidence = VerificationKinds.Evidence(VerificationKinds.KnowledgeOutsideView, quote) }, scene));
    }

    /// <summary>
    /// D-603 (2026-12-29, session 9aed5daa step 14): under narration authority a listed present participant's own
    /// interiority and residue are permitted narration, so a scene privateInPublic/covertInPublic the model still
    /// reports against one of those participants is a safety-net advisory. An outsider, an unattributed finding, a
    /// scene with no narration authority and a Strict profile all stay blocking.
    /// </summary>
    [Theory]
    [InlineData(VerificationKinds.PrivateInPublic, "becky", true)]
    [InlineData(VerificationKinds.CovertInPublic, "becky", true)]
    [InlineData(VerificationKinds.PrivateInPublic, "ken", false)]
    [InlineData(VerificationKinds.PrivateInPublic, null, false)]
    [InlineData(VerificationKinds.CovertInPublic, null, false)]
    public void OverReportedSceneInteriority_IsAdvisoryOnlyForAListedPresentParticipant(
        string kind, string? subject, bool advisory)
    {
        const string quote = "her restless need for novelty";
        var policy = ProseFirstPolicy() with
        {
            ProseFirst = new ProseFirstSettings(true, true, new ProseFirstNarrationSettings(true)),
        };
        var request = Request(policy, Replay: true);
        request = request with
        {
            Scene = request.Scene with
            {
                Narration = new SceneNarrationContext(new SortedDictionary<string, string>
                {
                    ["becky"] = "Need for novelty - restless",
                }),
            },
        };
        var finding = new VerificationViolation(
            "scene",
            VerificationClass.Leak,
            VerificationKinds.Evidence(kind, "the scene narrates her private interiority"),
            quote,
            subject,
            null);
        var scene = "She moves her hand; " + quote + " colors the moment.";

        Assert.Equal(advisory, ProseFirstAdvisory.IsAdvisory(request, finding, scene));
        Assert.False(ProseFirstAdvisory.IsAdvisory(
            request with { Policy = DramaVerifyFixtures.Policy() }, finding, scene));
        Assert.False(ProseFirstAdvisory.IsAdvisory(
            request with { Scene = request.Scene with { Narration = null } }, finding, scene));
        Assert.False(ProseFirstAdvisory.IsAdvisory(request, finding, "The cited passage is absent."));
    }

    [Fact]
    public async Task ProseFirst_OverReportedSceneInteriority_CommitsAsAdvisoryWithoutRepair()
    {
        const string quote = "She leans in and holds his gaze";
        var policy = ProseFirstPolicy() with
        {
            ProseFirst = new ProseFirstSettings(true, true, new ProseFirstNarrationSettings(true)),
        };
        var request = Request(policy, Replay: true);
        request = request with
        {
            Scene = request.Scene with
            {
                Narration = new SceneNarrationContext(new SortedDictionary<string, string>
                {
                    ["becky"] = "Need for novelty - restless",
                }),
            },
        };
        var finding = new VerificationViolation(
            RepairLoop.SceneAgentId,
            VerificationClass.Leak,
            VerificationKinds.Evidence(VerificationKinds.PrivateInPublic, "the scene narrates her private interiority"),
            quote,
            "becky",
            null);
        var render = new ScriptedRenderClient();
        var verifier = new ScriptedVerifierClient([finding]);
        var sink = new RecordingDebugSink();

        var outcome = await new RepairLoop(render, verifier, sink).RunAsync(request);

        var accepted = Assert.IsType<RepairOutcome.AcceptedWithDeviation>(outcome);
        Assert.Single(accepted.Attempts);
        Assert.Equal(1, verifier.Calls);
        Assert.Equal(1, render.Calls);
        Assert.Single(render.ScenePrompts);
        Assert.Single(sink.Events, e => e.EventKind == "DramaProseDeviation");
        Assert.Contains(accepted.Violations, ProseFirstAdvisory.IsMarked);
    }

    [Fact]
    public void Replay_CannotUseAQuoteAbsentFromThisDraftOrAnAmbiguousOccurrence()
    {
        const string quote = "She leans in and holds his gaze";
        var request = Request(ProseFirstPolicy(), Replay: true);
        Assert.False(ProseFirstAdvisory.IsAdvisory(request, Replay(quote), "She says something new."));
        Assert.False(ProseFirstAdvisory.IsAdvisory(request, Replay(quote), quote + ". " + quote));
        Assert.False(ProseFirstAdvisory.IsAdvisory(request,
            Replay(quote) with { RenderQuote = "An incorrect explicit quote." }, quote));
    }

    [Fact]
    public void NearVerbatimReplay_RequiresALongVerbatimRunAndMostlyPreviousWords()
    {
        const string previous = "She leans in and holds his gaze across the table.";
        // The opening seven words are already played, but the rest is new prose: no eight-word verbatim run and not
        // enough of the quoted passage comes from the previous page, so the finding stays blocking.
        const string quote = "She leans in and holds his gaze while the music changes and the room turns.";
        var request = Request(ProseFirstPolicy(), Replay: true) with { PreviousPageText = previous };

        Assert.False(ProseFirstAdvisory.IsAdvisory(request, Replay(quote), quote + " Her hand rests there."));
    }

    [Fact]
    public void Classifier_EveryBoundaryOfTheAdvisoryDecision()
    {
        var request = Request(ProseFirstPolicy(), Replay: true);

        // A replay whose quote is already-played material: advisory.
        Assert.True(ProseFirstAdvisory.IsAdvisory(request, Replay("She leans in and holds his gaze"), ScriptedScene.Public));

        // The same finding without the previous page: blocking.
        Assert.False(ProseFirstAdvisory.IsAdvisory(Request(ProseFirstPolicy(), Replay: false), Replay("She leans in and holds his gaze"), ScriptedScene.Public));

        // A quote the previous page does not carry: blocking.
        Assert.False(ProseFirstAdvisory.IsAdvisory(request, Replay("She rises and walks to the window"), ScriptedScene.Public));

        // A place violation: never literary.
        Assert.False(ProseFirstAdvisory.IsAdvisory(request, LocationDrift(), ScriptedScene.Public));

        var quotedPlaceMiss = new VerificationViolation(
            RepairLoop.SceneAgentId,
            VerificationClass.Continuity,
            VerificationKinds.Evidence(
                VerificationKinds.MustIncludeMissing,
                "missed clause: This beat happens in Living and Dining Room: the page opens there and stays there - " +
                $"the scene instead opens elsewhere: \"{PreviousPage}\""));
        Assert.False(ProseFirstAdvisory.IsAdvisory(request, quotedPlaceMiss, ScriptedScene.Public));

        // A non-Continuity class: never advisory.
        Assert.False(ProseFirstAdvisory.IsAdvisory(request, WrongAct(), ScriptedScene.Public));

        // A recap with the recap flag off: blocking.
        Assert.False(ProseFirstAdvisory.IsAdvisory(Request(ProseFirstReplayOnlyPolicy(), Replay: true), Recap("her hand rests on the green felt"), ScriptedScene.Public));

        // A replay with the replay flag off: blocking.
        var recapOnly = DramaVerifyFixtures.Policy(maxRepairs: 1) with
        {
            ProseFirst = new ProseFirstSettings(AdvisoryReplay: false, AdvisoryRecap: true),
        };
        Assert.False(ProseFirstAdvisory.IsAdvisory(Request(recapOnly, Replay: true), Replay("She leans in and holds his gaze"), ScriptedScene.Public));

        // A Strict policy: nothing is advisory.
        Assert.False(ProseFirstAdvisory.IsAdvisory(Request(DramaVerifyFixtures.Policy(), Replay: true), Replay("She leans in and holds his gaze"), ScriptedScene.Public));
    }

    // --- The fixtures ---------------------------------------------------------------

    private static RepairRequest Request(
        VerifierPolicy policy,
        bool Replay,
        IReadOnlyList<BoundaryRuleEntry>? boundaries = null)
    {
        var contract = DramaVerifyFixtures.Contract("becky", mustInclude: ["her hand"]);
        var position = new RepairPosition.Engine(
            DramaVerifyFixtures.Position("becky", contract),
            new RenderRequest(
                "session-1",
                "step-1",
                "becky",
                "You are Becky. Answer with tagged channels only.",
                "Write the moment where your hand comes to rest on the felt.",
                "You sit at the green table with Dean; Ken is across the room.",
                DramaVerifyFixtures.Format));
        var plan = DramaVerifyFixtures.Plan(positions: [position.Plan]);
        return new RepairRequest(
            "session-1",
            plan,
            [position],
            DramaVerifyFixtures.Presence(),
            boundaries ?? [],
            policy,
            DramaVerifyFixtures.Format,
            DramaVerifyFixtures.Scene(),
            PreviousPageText: Replay ? PreviousPage : null);
    }

    private sealed class ScriptedRenderClient : IDramaRenderClient
    {
        internal string? PrivateText { get; init; }
        internal string SceneText { get; init; } = ScriptedScene.Public;
        internal List<RenderRequest> Prompts { get; } = [];
        internal List<RenderRequest> ScenePrompts { get; } = [];
        internal int Calls => Prompts.Count;

        public Task<RenderCallResult> RenderAsync(RenderRequest prompt, CancellationToken cancellationToken = default)
        {
            var raw = "<public>" + SceneText + "</public>";
            if (prompt.AgentId != RepairLoop.SceneAgentId && PrivateText is not null)
            {
                raw += "<private>" + PrivateText + "</private>";
            }
            var call = new DramaLlmCallRecord(
                "call-" + (prompt.AgentId == RepairLoop.SceneAgentId ? ScenePrompts.Count : Prompts.Count),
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

            if (string.Equals(prompt.AgentId, RepairLoop.SceneAgentId, StringComparison.Ordinal))
            {
                ScenePrompts.Add(prompt);
            }
            else
            {
                Prompts.Add(prompt);
            }

            var parse = ChannelParser.Parse(raw, prompt.Format);
            var channels = ((ChannelParseResult.Ok)parse).Channels;
            return Task.FromResult<RenderCallResult>(
                new RenderCallResult.Rendered(
                    RenderRecord.From(prompt.AgentId, channels, [call.CallId]),
                    raw,
                    call));
        }
    }

    private static class ScriptedScene
    {
        // The fixture scene satisfies the fixture contract's band and its must-include word ("her hand"), and carries
        // the boundary lexicon's term ("kiss") so the boundary test's model claim is confirmed by the matcher.
        internal const string Public =
            PreviousPage + " The almost-kiss hangs between them.";
    }

    private sealed class ScriptedVerifierClient : IDramaVerifierClient
    {
        private readonly Queue<VerificationViolation[]> _verdicts;

        internal ScriptedVerifierClient(params VerificationViolation[][] verdicts)
            => _verdicts = new Queue<VerificationViolation[]>(verdicts);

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