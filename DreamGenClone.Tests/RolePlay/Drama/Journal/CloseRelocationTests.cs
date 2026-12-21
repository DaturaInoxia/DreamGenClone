using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// THE CLOSE IS OBSERVED (D-034/D-029, 2026-11-27). The audit's scene-boundary defect: beat 16's close escalated and
/// staged the moment somewhere the plan's facts did not record, and beat 17 opened from a stale place. The close prompt
/// has always said "this is the SAME room and the SAME moment as the scene: do not relocate the close" — and nothing
/// ever asked whether it did, because the close is written after the facts are decided and was never read.
/// <para>
/// The check is deliberately narrow, because the last thing this programme needs is another noisy matcher: a close
/// relocates when it names a place that NEITHER the plan nor the scene names. Prose that touches the kitchen because
/// someone came out of it keeps working; a close that stages the moment in a different room is a NAMED deviation.
/// </para>
/// </summary>
public sealed class CloseRelocationTests
{
    private static readonly IReadOnlyList<LocationDefinition> Locations =
    [
        // The authored label is the REAL one from the Party pack: it is not what the prose writes, and that difference is
        // the bug a real night exposed (session 130e4204), so every test below exercises the id-as-words alias.
        new("living-room", "Living and Dining Room", null, 40m, ["kitchen"], "The hub."),
        new("kitchen", "Kitchen", null, 15m, ["living-room"], "Bright and tiled."),
        new("garden", "Garden", null, 90m, ["living-room"], "Gravel and a lit path."),
    ];

    [Fact]
    public void ACloseThatStagesTheMomentInAnUnmentionedPlace_IsNamed()
    {
        var relocated = CloseRelocation.Detect(
            "The garden was cold and the party went on behind the glass.",
            "He put his glass down on the table between them.",
            "living-room",
            Locations);

        Assert.NotNull(relocated);
        Assert.Equal("garden", relocated!.Id);
    }

    [Fact]
    public void ACloseThatNamesItsOwnPlace_IsNotARelocation()
    {
        Assert.Null(CloseRelocation.Detect(
            "The living room had gone quiet around them.",
            "He put his glass down.",
            "living-room",
            Locations));
    }

    [Fact]
    public void ACloseThatEchoesAPlaceTheSceneAlreadyUsed_IsNotARelocation()
    {
        // The kitchen came up on the page first; the close is answering the page, not inventing a place.
        Assert.Null(CloseRelocation.Detect(
            "The kitchen was still bright behind the open door.",
            "Someone laughed in the kitchen and the door stood open.",
            "living-room",
            Locations));
    }

    [Fact]
    public void TheNameMustBeAWholeWord()
    {
        // "Gardenia" is a flower, not a room. A substring match would make this matcher useless.
        Assert.Null(CloseRelocation.Detect(
            "She crushed a gardenia between her fingers.",
            "He put his glass down.",
            "living-room",
            Locations));
    }

    [Fact]
    public void AScenarioWithNoDeclaredPlaces_CannotRelocate()
        => Assert.Null(CloseRelocation.Detect("The garden was cold.", "He waited.", "living-room", []));

    /// <summary>
    /// The wiring: the committed step carries the named deviation, so the transcript, the analyser and the Director panel
    /// all read that the page moved on the state.
    /// </summary>
    [Fact]
    public async Task ACommittedCloseThatRelocates_JournalsTheNamedDeviation()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            storylets: [QuietBeat()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            // The close is the last queued call: it stages the moment in the KITCHEN while the beat is in the living room,
            // and the scene never mentions the kitchen. (The harness setup declares living-room, kitchen and guest-room.)
            "<public>The kitchen smelled of coffee and the plates were still on the counter.</public>");

        // The scene is supplied separately (the harness's UseScene, exactly as the contradiction tests do), so the queue
        // maps position render / verifier / extraction / close — and the close is the FOURTH response.
        harness.Completion.UseScene("<public>He put his glass down on the table between them and said nothing.</public>");

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.True(
            result.Status == DramaStepStatus.Committed,
            $"{result.FailureCode}: {result.FailureMessage}");

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        using var verification = JsonDocument.Parse(step.VerificationJson!);
        var evidence = verification.RootElement
            .GetProperty("reconciliation")
            .GetProperty("deviations")
            .EnumerateArray()
            .Select(deviation => deviation.GetProperty("evidence").GetString())
            .ToList();

        Assert.Contains(evidence, line => line is not null
            && line.StartsWith(ProseDeviationCodes.CloseRelocation, StringComparison.Ordinal));
        Assert.Contains(evidence, line => line is not null
            && line.Contains("Kitchen", StringComparison.Ordinal));
    }

    // ── D-029: the SCENE itself ───────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// D-029 (2026-11-28): the audit read a scene that moved the pair from the living room to the garden while the plan kept
    /// the original place, and the next beat placed everyone from a stale map. A scene that names a declared place other
    /// than the beat place, and never names the beat place, is that move.
    /// </summary>
    [Fact]
    public void ASceneThatStagesTheBeatElsewhere_IsNamed()
    {
        var relocated = CloseRelocation.DetectScene(
            "The garden was cold and the party went on behind the glass.",
            "living-room",
            Locations);

        Assert.NotNull(relocated);
        Assert.Equal("garden", relocated!.Id);
        Assert.Contains("DRAMA-STG-022", CloseRelocation.SceneEvidence(relocated, "living-room", "x"), StringComparison.Ordinal);
    }

    [Fact]
    public void ASceneThatNamesItsOwnPlace_CannotHaveMoved()
    {
        // The kitchen comes up because someone came out of it; the living room is named, so the reader knows where this is.
        Assert.Null(CloseRelocation.DetectScene(
            "In the living room the talk went on; someone came in from the kitchen with a bottle.",
            "living-room",
            Locations));
    }

    [Fact]
    public void ASceneThatNamesNoPlaceAtAll_IsNotEvidenceOfAMove()
        => Assert.Null(CloseRelocation.DetectScene(
            "He put his glass down and said nothing at all.",
            "living-room",
            Locations));

    [Fact]
    public void TheSceneRule_MatchesWholeWordsOnly()
        => Assert.Null(CloseRelocation.DetectScene(
            "She crushed a gardenia between her fingers.",
            "living-room",
            Locations));

    /// <summary>
    /// A place MENTIONED later is not a place moved to. Measured: a 3-beat night produced two "relocations" that were a
    /// kitchen named in passing on beats staged in the hallway and the living room. The rule reads the OPENING, which is
    /// where an establishing clause puts the scene.
    /// </summary>
    [Fact]
    public void APlaceMentionedAfterTheOpening_IsNotAMove()
    {
        // The opening is the establishing clause; the kitchen comes up two sentences later, which is a mention.
        var scene = "He put his glass down on the good table and said nothing at all, and she let the silence sit there "
            + "between them while the fire settled. Nobody was in a hurry to be the first one to speak. Down the hall, "
            + "somebody laughed in the kitchen and a door closed softly somewhere behind them.";

        Assert.Null(CloseRelocation.DetectScene(scene, "living-room", Locations));
    }

    [Fact]
    public void ASceneThatOPENSElsewhere_IsNamed()
    {
        var scene = "The garden was cold and the party went on behind the glass, and she stood at the far end of it.";

        Assert.NotNull(CloseRelocation.DetectScene(scene, "living-room", Locations));
    }

    /// <summary>
    /// From a real night (session <c>130e4204</c>, 2026-11-28): the scene below is in the living room and says so, but the
    /// authored label is "Living and Dining Room", so a label-only match read it as a relocation to the kitchen it merely
    /// passed through. Four of that night four relocations were this shape.
    /// </summary>
    [Fact]
    public void ASceneThatNamesItsPlaceInTheWordsTheProseUses_CannotHaveMoved()
    {
        var scene = "Ken came back through the kitchen doorway with a bottle in his hand and the cooler cold still on his "
            + "fingers, and he crossed the living room to where Becky stood with Dean and Priya and Dana.";

        Assert.Null(CloseRelocation.DetectScene(scene, "living-room", Locations));
    }

    [Fact]
    public void TheIdReadAsWordsIsAnAlias_ForTheOtherPlaceToo()
    {
        // The beat is in the kitchen; the scene opens in "the living room", which is the id read as words and NOT the
        // authored label. Recognising the alias for one side only would miss half the moves.
        var scene = "The living room had thinned out by then, and the fire was down to its last log and two orange coals.";

        var relocated = CloseRelocation.DetectScene(scene, "kitchen", Locations);

        Assert.NotNull(relocated);
        Assert.Equal("living-room", relocated!.Id);
    }

    private static StoryletEntry QuietBeat()
        => DramaFixtures.MakeStorylet(
            "wife.sits-quietly",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", order: 1, renders: false)],
            tags: ["agenda:socialize"],
            location: DramaFixtures.LivingRoom);
}
