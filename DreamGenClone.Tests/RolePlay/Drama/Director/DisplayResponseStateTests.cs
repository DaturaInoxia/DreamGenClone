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
    [Theory]
    [InlineData("becky", "sam")]
    [InlineData("alice", "dean")]
    [InlineData("Becky", "dean")]
    [InlineData("becky", "Dean")]
    public void Map_AbsentPair_ReturnsNone(string wifeId, string viewerId)
    {
        var map = new DisplayResponseMap([
            new DisplayResponseEntry("becky", "dean", new DisplayResponseSnapshot(true)),
            new DisplayResponseEntry("alice", "sam", null!),
        ]);

        Assert.Same(DisplayResponseSnapshot.None, DisplayResponseMap.Empty.For(wifeId, viewerId));
        Assert.Same(DisplayResponseSnapshot.None, map.For(wifeId, viewerId));
        Assert.False(map.IsOwed(wifeId, viewerId));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Map_ValidMatchingEntry_PreservesTheResponse(bool owed)
    {
        var response = new DisplayResponseSnapshot(
            owed, AnswerStep: 2, How: "taken", DisplayWhat: "kneel",
            OvertureStep: owed ? null : 3, OvertureBeat: owed ? null : "om.flirt");
        var map = new DisplayResponseMap([
            new DisplayResponseEntry("becky", "sam", null!),
            new DisplayResponseEntry("becky", "dean", response),
        ]);

        Assert.Same(response, map.For("becky", "dean"));
        Assert.Equal(owed, map.IsOwed("becky", "dean"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Map_NullMatchingResponse_FailsWithThePairDiagnostic(bool throughIsOwed)
    {
        var map = new DisplayResponseMap([new DisplayResponseEntry("becky", "dean", null!)]);

        var error = Assert.Throws<DramaConfigurationException>(() =>
        {
            if (throughIsOwed)
            {
                map.IsOwed("becky", "dean");
            }
            else
            {
                map.For("becky", "dean");
            }
        });

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("wife 'becky'", error.Message, StringComparison.Ordinal);
        Assert.Contains("viewer 'dean'", error.Message, StringComparison.Ordinal);
        Assert.Contains("Response", error.Message, StringComparison.Ordinal);
    }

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

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t")]
    public void WritesAdvanceStarted_RequiresANonblankInitiatorRole(string? role)
    {
        var entry = DramaFixtures.MakeStorylet("overture");

        var error = Assert.Throws<DramaConfigurationException>(
            () => DisplayResponseState.WritesAdvanceStarted(entry, role));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("initiatorRole", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void WritesAdvanceStarted_NullInitiatorRole_FailsEvenWithoutEffects()
    {
        var error = Assert.Throws<DramaConfigurationException>(
            () => DisplayResponseState.WritesAdvanceStarted(DramaFixtures.MakeStorylet("empty"), null));

        Assert.Equal("DRAMA-CFG-002", error.Code);
    }

    [Theory]
    [InlineData("other", false)]
    [InlineData("other", true)]
    [InlineData("other2", false)]
    [InlineData("other2", true)]
    public void WritesAdvanceStarted_UsesTheExplicitRoleForTopLevelAndOutcomeEffects(string role, bool inOutcome)
    {
        var effect = $"fact('advance-started', {{a: {role}, b: wife}}, channel: 'Private')";
        var entry = DramaFixtures.MakeStorylet(
            "overture",
            effects: inOutcome ? [] : [effect],
            checks: inOutcome ? [DramaFixtures.Check("answer", outcomes: [DramaFixtures.Outcome("lands", [effect])])] : []);

        Assert.True(DisplayResponseState.WritesAdvanceStarted(entry, role));
        Assert.False(DisplayResponseState.WritesAdvanceStarted(entry, "husband"));
    }

    [Theory]
    [InlineData("other", "other2", false)]
    [InlineData("other", "other2", true)]
    [InlineData("other2", "other", false)]
    [InlineData("other2", "other", true)]
    [InlineData("other", "other_2", false)]
    [InlineData("other", "otherMan", false)]
    public void WritesAdvanceStarted_DoesNotMatchAnotherRoleToken(string soughtRole, string effectRole, bool inOutcome)
    {
        var effect = $"fact('advance-started', {{a: {effectRole}, b: wife}}, channel: 'Private')";
        var entry = DramaFixtures.MakeStorylet(
            "overture",
            effects: inOutcome ? [] : [effect],
            checks: inOutcome ? [DramaFixtures.Check("answer", outcomes: [DramaFixtures.Outcome("lands", [effect])])] : []);

        Assert.False(DisplayResponseState.WritesAdvanceStarted(entry, soughtRole));
    }

    [Fact]
    public void WritesAdvanceStarted_MatchesTheRoleAcrossCelWhitespaceButNotAnotherMapKey()
    {
        var correct = DramaFixtures.MakeStorylet(
            "correct", effects: ["fact('advance-started', {a:\tother2, b: wife}, channel: 'Private')"]);
        var wrongKey = DramaFixtures.MakeStorylet(
            "wrong-key", effects: ["fact('advance-started', {data: other2, b: wife}, channel: 'Private')"]);

        Assert.True(DisplayResponseState.WritesAdvanceStarted(correct, "other2"));
        Assert.False(DisplayResponseState.WritesAdvanceStarted(wrongKey, "other2"));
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