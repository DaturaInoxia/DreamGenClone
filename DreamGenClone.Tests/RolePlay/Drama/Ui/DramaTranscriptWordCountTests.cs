using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;

namespace DreamGenClone.Tests.RolePlay.Drama.Ui;

/// <summary>
/// The step details popup's word count (operator request 2026-12-02): the number is the step's own committed reader
/// prose — the same text the transcript renders — never a re-derived or substituted value. The shared scene counts once
/// (an engine position's public IS the scene), a PASSED activity's one sentence is its prose, and a step that wrote no
/// prose at all is zero.
/// </summary>
public sealed class DramaTranscriptWordCountTests
{
    [Fact]
    public void WordCount_CountsTheNarrativeAndEveryPositionsOwnText()
    {
        // Narrative: scene 3 words + close 1 = 4. The engine position adds its covert segment (1) and private (2); the
        // operator position adds its own public (2). Total 9. The scene is counted ONCE even though the engine
        // position's public was the shared scene, because an engine position journals no public of its own.
        var renders = """
        {
          "scene": "alpha beta gamma",
          "positions": [
            { "agentId": "wife", "covert": [ { "actionId": "watch", "text": "eta" } ], "private": "theta iota", "callIds": [] },
            { "agentId": "operator", "public": "epsilon zeta", "covert": [], "private": "", "callIds": [] }
          ],
          "summary": "delta"
        }
        """;
        var step = Step(DramaStepKind.Moment, renders, planJson: null);

        Assert.Equal(9, DramaTranscriptBuilder.WordCount(step));
    }

    [Fact]
    public void WordCount_AMontageCountsTheChoosersSentence()
    {
        // STEP 11 — THE CHOOSER: a PASSED activity is one sentence and no positions, so the plan's own prose is the
        // step's whole word count.
        var plan = """
        {
          "stepId": "s4", "stepIndex": 4, "clockStart": 54, "clockEnd": 112,
          "storyletId": "world.montage", "storyletVersion": 1, "sceneLocationId": "game-room",
          "arrivedAgentIds": [], "roleBindings": {}, "checks": [], "positions": [], "rung": 1,
          "tempoId": "tempo.steady", "draws": [],
          "encounterId": { "value": "enc:3:1" },
          "arenaChoice": {
            "card": {
              "activityId": "cards", "label": "Cards in the game room", "locationId": "game-room",
              "openMinute": 1290, "closeMinute": 30, "minutesToClose": 58, "spine": false,
              "verdict": "Pass", "storyFit": 0.5, "opportunity": 1.0, "novelty": 1.0, "pacing": 0.3,
              "score": 0.60, "reason": "worth a sentence, not a scene",
              "prose": "The cards came and went while the evening went on around it."
            },
            "arenas": [], "montageMinutes": 58, "decidedAtMinute": 54
          }
        }
        """;
        var step = Step(DramaStepKind.Montage, rendersJson: null, plan);

        Assert.Equal(12, DramaTranscriptBuilder.WordCount(step));
    }

    [Fact]
    public void WordCount_AStepThatWroteNoProseIsZero()
    {
        // A time skip committed no prose at all, so its count is an honest zero, not a guess.
        var step = Step(DramaStepKind.TimeSkip, rendersJson: null, planJson: null);

        Assert.Equal(0, DramaTranscriptBuilder.WordCount(step));
    }

    [Fact]
    public void WordCount_AnEmptySceneAndNoPrivate_IsZero_AndDoesNotThrow()
    {
        // Session 090d789d (2026-12-08): a step with an empty scene and a position that wrote no private crashed the
        // step-details popup with a NullReferenceException - BuildNarrative returns null for the empty scene, and
        // WordsOf called text.Length. The count is an honest zero and the click cannot crash.
        var renders = """
        {
          "scene": "",
          "positions": [ { "agentId": "wife", "covert": [], "private": "", "callIds": [] } ]
        }
        """;
        var step = Step(DramaStepKind.Moment, renders, planJson: null);

        Assert.Equal(0, DramaTranscriptBuilder.WordCount(step));
    }

    private static DramaStepRecord Step(DramaStepKind kind, string? rendersJson, string? planJson)
        => new(
            "step-1",
            "session",
            1,
            1,
            DramaStepStatus.Committed,
            kind,
            null,
            "{}",
            planJson,
            null,
            null,
            "[]",
            rendersJson,
            null,
            null,
            null,
            0,
            19,
            null,
            null,
            null,
            null,
            DateTime.UtcNow);
}
