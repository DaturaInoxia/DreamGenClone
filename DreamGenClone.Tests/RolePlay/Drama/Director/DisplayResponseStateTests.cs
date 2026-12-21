using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-508: a taken display is not advance acceptance. The other man's own later non-contact overture is what clears the
/// response he owes; no other actor's, earlier, mismatched, prose or malformed record can substitute for it.
/// </summary>
public sealed class DisplayResponseStateTests
{
    [Fact]
    public void NoDisplayAnswer_IsNotOwed()
        => Assert.False(DisplayResponseState.Read([], "becky", "dean").Owed);

    [Fact]
    public void Taken_IsOwed()
    {
        var state = DisplayResponseState.Read(
            [Displayed(step: 2), Answer("taken", step: 2)], "becky", "dean");

        Assert.True(state.Owed);
        Assert.Equal("taken", state.How);
        Assert.Equal("kneel", state.DisplayWhat);
        Assert.Equal(2, state.AnswerStep);
    }

    [Fact]
    public void Refused_IsNotOwedAndNotAccepted()
    {
        var state = DisplayResponseState.Read(
            [Displayed(step: 2), Answer("refused", step: 2)], "becky", "dean");

        Assert.False(state.Owed);
    }

    [Fact]
    public void LaterOverture_ClearsOwed()
    {
        var state = DisplayResponseState.Read(
            [Displayed(step: 2), Answer("taken", step: 2), Started(step: 3)], "becky", "dean");

        Assert.False(state.Owed);
        Assert.Equal(3, state.OvertureStep);
        Assert.Equal("om.flirt", state.OvertureBeat);
    }

    [Fact]
    public void EarlierOverture_DoesNotClear()
    {
        var state = DisplayResponseState.Read(
            [Started(step: 1), Displayed(step: 2), Answer("taken", step: 2)], "becky", "dean");

        Assert.True(state.Owed);
        Assert.Null(state.OvertureStep);
    }

    [Fact]
    public void WifesOverture_DoesNotClear()
    {
        var state = DisplayResponseState.Read(
            [Displayed(step: 2), Answer("taken", step: 2), Started(step: 3, a: "becky", b: "dean")],
            "becky", "dean");

        Assert.True(state.Owed);
    }

    [Fact]
    public void ProseOverture_DoesNotClear()
    {
        var started = Started(step: 3) with { Provenance = FactProvenance.Prose };
        var state = DisplayResponseState.Read(
            [Displayed(step: 2), Answer("taken", step: 2), started], "becky", "dean");

        Assert.True(state.Owed);
    }

    [Fact]
    public void MismatchedDisplayWhat_IsNotOwed()
    {
        var answer = Answer("taken", step: 2, what: "bend");
        var state = DisplayResponseState.Read(
            [Displayed(step: 2), answer], "becky", "dean");

        Assert.False(state.Owed);
        Assert.Equal("bend", state.DisplayWhat);
    }

    [Fact]
    public void NewerDisplayAnswer_SupersedesEarlierExchange()
    {
        var state = DisplayResponseState.Read(
            [
                Displayed(step: 2),
                Answer("taken", step: 2),
                Started(step: 3),
                Displayed(step: 4, what: "bend"),
                Answer("taken", step: 4, what: "bend"),
            ],
            "becky", "dean");

        Assert.True(state.Owed);
        Assert.Equal("bend", state.DisplayWhat);
    }

    [Fact]
    public void MalformedOverture_FailsLoudly()
    {
        var missingBeat = DramaFixtures.MakeFact(
            "f-started", DisplayResponseState.AdvanceStartedFactType, 3,
            ("a", "dean"), ("b", "becky"), ("kind", DisplayResponseState.Overture)) with { StepIndex = 3 };

        Assert.Throws<DramaConfigurationException>(() => DisplayResponseState.Read(
            [Displayed(step: 2), Answer("taken", step: 2), missingBeat], "becky", "dean"));
    }

    private static Fact Displayed(int step, string what = "kneel")
        => DramaFixtures.MakeFact(
            "f-display-" + step,
            "displayed",
            step,
            ("a", "becky"),
            ("b", "dean"),
            ("what", what)) with { StepIndex = step };

    private static Fact Answer(string how, int step, string what = "kneel")
        => DramaFixtures.MakeFact(
            "f-answer-" + step + "-" + how,
            DisplayResponseState.DisplayAnsweredFactType,
            step,
            ("a", "becky"),
            ("b", "dean"),
            ("what", what),
            ("how", how)) with { StepIndex = step };

    private static Fact Started(int step, string a = "dean", string b = "becky")
        => DramaFixtures.MakeFact(
            "f-started-" + step,
            DisplayResponseState.AdvanceStartedFactType,
            step,
            ("a", a),
            ("b", b),
            ("kind", a == "dean" ? DisplayResponseState.Overture : DisplayResponseState.Formal),
            ("beat", a == "dean" ? "om.flirt" : "wife.proposition")) with { StepIndex = step };
}