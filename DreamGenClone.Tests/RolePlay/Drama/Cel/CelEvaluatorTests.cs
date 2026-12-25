using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Cel;

public sealed class CelEvaluatorTests
{
    private static readonly IReadOnlyDictionary<string, object> Bindings =
        new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["x"] = "becky",
            ["y"] = "dean",
            ["z"] = "sam",
        };

    private static object Eval(string source, FakeCelState state)
        => CelEvaluator.Evaluate(CelParser.Parse(source), state, Bindings);

    private static decimal EvalNumber(string source, FakeCelState state)
        => (decimal)Eval(source, state);

    private static bool EvalBool(string source, FakeCelState state)
        => (bool)Eval(source, state);

    public static IEnumerable<object[]> ArithmeticCases()
    {
        yield return new object[] { "1 + 2", 3m };
        yield return new object[] { "5 - 3", 2m };
        yield return new object[] { "4 * 2.5", 10m };
        yield return new object[] { "7 / 2", 3.5m };
        yield return new object[] { "-3 + 10", 7m };
        yield return new object[] { "(1 + 2) * 3", 9m };
    }

    [Theory]
    [MemberData(nameof(ArithmeticCases))]
    public void Arithmetic(string source, decimal expected)
        => Assert.Equal(expected, EvalNumber(source, new FakeCelState()));

    [Fact]
    public void NumbersStayDecimal()
        => Assert.IsType<decimal>(Eval("1.5 + 2.5", new FakeCelState()));

    [Fact]
    public void DivisionByZero_ThrowsDramaCel003()
    {
        var ex = Assert.Throws<DramaConfigurationException>(() => Eval("10 / 0", new FakeCelState()));
        Assert.Equal("DRAMA-CEL-003", ex.Code);
    }

    [Fact]
    public void Comparison_ReturnsBool()
    {
        var state = new FakeCelState();
        state.SetAgentDimension("becky", "need.intimacy", 60m);

        Assert.True(EvalBool("agent(x).need.intimacy > 50", state));
        Assert.True(EvalBool("agent(x).need.intimacy >= 60", state));
        Assert.False(EvalBool("agent(x).need.intimacy < 60", state));
    }

    [Fact]
    public void CameraHere_RequiresTheHoldersOwnCameraAtTheirPlace()
    {
        var state = new FakeCelState();
        state.AddAgent("ken");
        state.SetPresence("ken", "garden");
        state.AddFact(
            "camera-planted",
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["holder"] = "ken",
                ["loc"] = "garden",
            },
            1000);

        Assert.True(EvalBool("camera_here('ken')", state));

        state.RemovePresence("ken");
        Assert.False(EvalBool("camera_here('ken')", state));
    }

    [Fact]
    public void AndOrNot_ShortCircuitAndEvaluate()
    {
        Assert.True(EvalBool("true and true", new FakeCelState()));
        Assert.False(EvalBool("true and false", new FakeCelState()));
        Assert.True(EvalBool("false or true", new FakeCelState()));
        Assert.False(EvalBool("not true", new FakeCelState()));
        Assert.True(EvalBool("not false", new FakeCelState()));
    }

    [Fact]
    public void Conditional_SelectsBranch()
    {
        Assert.Equal(1m, EvalNumber("true ? 1 : 2", new FakeCelState()));
        Assert.Equal(2m, EvalNumber("false ? 1 : 2", new FakeCelState()));
    }

    public static IEnumerable<object[]> ArithmeticFunctionCases()
    {
        yield return new object[] { "min(3, 1, 2)", 1m };
        yield return new object[] { "max(3, 1, 2)", 3m };
        yield return new object[] { "clamp(150, 0, 100)", 100m };
        yield return new object[] { "clamp(-5, 0, 100)", 0m };
        yield return new object[] { "clamp(50, 0, 100)", 50m };
        yield return new object[] { "abs(-5)", 5m };
        yield return new object[] { "abs(5)", 5m };
    }

    [Theory]
    [MemberData(nameof(ArithmeticFunctionCases))]
    public void ArithmeticFunctions(string source, decimal expected)
        => Assert.Equal(expected, EvalNumber(source, new FakeCelState()));

    [Fact]
    public void AgentDyadCoupleReasonBelief_ReadState()
    {
        var state = new FakeCelState();
        state.SetAgentDimension("becky", "need.intimacy", 42m);
        state.SetDyadDimension("becky", "dean", "trust", 30m);
        state.SetCoupleItem("becky", "ken", "frequency", null, 55m);
        state.SetCoupleItem("becky", "ken", "type", null, "routine");
        state.SetReason("becky", "neglect", "progress", 20m);
        state.SetBelief("ken", "kissed(a=becky,b=dean)", "confidence", 0.75m);

        Assert.Equal(42m, EvalNumber("agent(x).need.intimacy", state));
        Assert.Equal(30m, EvalNumber("dyad(x, y).trust", state));
        Assert.Equal(55m, EvalNumber("couple(x, 'ken').intimacy.frequency", state));
        Assert.Equal("routine", (string)Eval("couple(x, 'ken').intimacy.type", state));
        Assert.Equal(20m, EvalNumber("reason(x, 'neglect').progress", state));
        Assert.Equal(0.75m, EvalNumber("belief('ken', 'kissed', {a: x, b: y}).confidence", state));
    }

    [Fact]
    public void WorldClockAndSession_ReadState()
    {
        var state = new FakeCelState { ClockMinute = 130 };
        state.SetSession("tendencyInfluence", 0.4m);

        Assert.Equal(130m, EvalNumber("world.clock.minute", state));
        Assert.Equal(2m, EvalNumber("world.clock.hour", state));
        Assert.Equal(0.4m, EvalNumber("session.tendencyInfluence", state));
    }

    [Fact]
    public void Recent_ReadsState()
    {
        var state = new FakeCelState { RecentTensionValue = 66m };
        state.AddRecentTag("tension-spike");

        Assert.Equal(66m, EvalNumber("recent.tension", state));
        Assert.True(EvalBool("recent.tag('tension-spike')", state));
        Assert.False(EvalBool("recent.tag('calm')", state));
    }

    [Fact]
    public void ArcMilestone_ReadsState()
    {
        var state = new FakeCelState();
        state.AddAchieved("becky", "crossing");

        Assert.True(EvalBool("arc(x).milestone('crossing').achieved", state));
        Assert.False(EvalBool("arc(x).milestone('other').achieved", state));
    }

    [Fact]
    public void ExistsCountSince_QueryFacts()
    {
        var state = new FakeCelState { ClockMinute = 100 };
        state.AddFact("kissed", Args(("a", "becky"), ("b", "dean")), 80);

        Assert.True(EvalBool("exists(fact('kissed', {a: x, b: y}))", state));
        Assert.False(EvalBool("exists(fact('kissed', {a: x, b: z}))", state));
        Assert.Equal(1m, EvalNumber("count(fact('kissed', {a: x, b: y}))", state));
        Assert.Equal(20m, EvalNumber("since(fact('kissed', {a: x, b: y}), none: 999)", state));
        Assert.Equal(999m, EvalNumber("since(fact('kissed', {a: x, b: z}), none: 999)", state));
    }

    [Fact]
    public void Since_RequiresNoneNamedArgument()
    {
        var ex = Assert.Throws<DramaConfigurationException>(
            () => Eval("since(fact('kissed', {a: x, b: y}))", new FakeCelState()));
        Assert.Equal("DRAMA-CEL-003", ex.Code);
    }

    [Fact]
    public void TogetherAloneSeesPresent_UsePresence()
    {
        var state = new FakeCelState();
        state.SetPresence("becky", "living-room");
        state.SetPresence("dean", "living-room");

        Assert.True(EvalBool("together(x, y)", state));
        Assert.True(EvalBool("alone(x, y)", state));
        Assert.True(EvalBool("sees(x, y)", state));
        Assert.True(EvalBool("present(x)", state));
        Assert.False(EvalBool("present(z)", state));

        state.SetPresence("sam", "living-room");
        Assert.False(EvalBool("alone(x, y)", state));
    }

    /// <summary>
    /// S4b (2026-11-20): <c>hidden(agent)</c> answers the IN-FORCE concealment, not the existence of any concealment
    /// fact. The fact store is append-only, so <c>exists(fact('concealed', ...))</c> stays true after a
    /// <c>cover: 'none'</c> release; only the newest fact wins. The follow beat's gate must read the same answer the
    /// sighting writer and the watcher pass read.
    /// </summary>
    [Fact]
    public void Hidden_ReadsTheInForceConcealment_NotTheFactExistence()
    {
        var state = new FakeCelState();
        state.SetPresence("ken", "hallway");
        Assert.False(EvalBool("hidden('ken')", state));

        state.AddFact("concealed", Args(("agent", "ken"), ("cover", "dark")), 100);
        Assert.True(EvalBool("hidden('ken')", state));

        // The release is a NEWER fact, so the existence query would still be true while the concealment is not.
        state.AddFact("concealed", Args(("agent", "ken"), ("cover", "none")), 120);
        Assert.False(EvalBool("hidden('ken')", state));
        Assert.True(EvalBool("exists(fact('concealed', {agent: 'ken'}))", state));

        var unknown = Assert.Throws<DramaConfigurationException>(() => Eval("hidden('nobody')", state));
        Assert.Equal("DRAMA-CEL-003", unknown.Code);
    }

    [Fact]
    public void Together_TruthTable_SameRoomDifferentRoomsOffStageAndUnknown()
    {
        var state = new FakeCelState();
        state.SetPresence("becky", "living-room");
        state.SetPresence("dean", "living-room");
        state.SetPresence("sam", "kitchen");
        state.AddAgent("offstage");

        Assert.True(EvalBool("together(x, y)", state));
        Assert.False(EvalBool("together(x, z)", state));
        Assert.False(EvalBool("together(x, 'offstage')", state));

        var unknownSecond = Assert.Throws<DramaConfigurationException>(
            () => Eval("together(x, 'nobody')", state));
        Assert.Equal("DRAMA-CEL-003", unknownSecond.Code);

        var unknownFirst = Assert.Throws<DramaConfigurationException>(
            () => Eval("together('nobody', y)", state));
        Assert.Equal("DRAMA-CEL-003", unknownFirst.Code);
    }

    [Fact]
    public void OverlapAndHas_OperateOnLists()
    {
        Assert.Equal(2m, EvalNumber("overlap(['a', 'b', 'c'], ['b', 'c', 'd'])", new FakeCelState()));
        Assert.True(EvalBool("has(['a', 'b'], 'b')", new FakeCelState()));
        Assert.False(EvalBool("has(['a', 'b'], 'z')", new FakeCelState()));
    }

    [Fact]
    public void Spouse_ReturnsBindingAndMarriedGuardsIt()
    {
        var state = new FakeCelState();
        state.SetSpouse("becky", "ken");

        Assert.Equal("ken", (string)Eval("spouse(x)", state));
        Assert.True(EvalBool("married(x)", state));
        Assert.False(EvalBool("married(y)", state));
    }

    [Fact]
    public void Spouse_OfUnmarried_ThrowsDramaCel003()
    {
        var ex = Assert.Throws<DramaConfigurationException>(() => Eval("spouse(y)", new FakeCelState()));
        Assert.Equal("DRAMA-CEL-003", ex.Code);
    }

    [Fact]
    public void LocationWater_IsTrueInTheHotTub_AndFalseInTheGarden()
    {
        // D-481 (D-475 follow-up): the clothed-touch content needs the venue, not just the privacy number; the hot tub's
        // privacy (85) is the same band as the garden/den, so `location(wife).water` is the CEL route.
        var state = new FakeCelState();
        state.SetPresence("becky", "hot-tub");
        Assert.True(EvalBool("location(x).water", state));

        state.SetPresence("becky", "garden");
        Assert.False(EvalBool("location(x).water", state));
    }

    [Fact]
    public void EncounterFunctions_Track1Man2Man3ManLifecycle_OpenJoinLeaveFinishAndClose()
    {
        var state = new FakeCelState();
        state.SetPresence("becky", "den");
        state.SetPresence("dean", "den");
        state.SetPresence("sam", "den");
        state.SetPresence("mike", "den");
        state.SetPresence("ken", "den");
        state.SetPresence("guest", "kitchen");
        state.SetSpouse("becky", "ken");
        state.AddFactAtStep("concealed", Args(("agent", "ken"), ("cover", "dark")), 90, 0);

        // Before any encounter opens: inner circle for no_visible_outsiders(becky, dean) is {becky, dean};
        // sam and mike are visible outsiders.
        Assert.False(EvalBool("in_encounter(x)", state));
        Assert.False(EvalBool("in_encounter(y)", state));
        Assert.Equal(0m, EvalNumber("encounter_participants_count(x)", state));
        Assert.False(EvalBool("participant_finished(y)", state));
        Assert.False(EvalBool("no_visible_outsiders(x, y)", state));

        // 1-man encounter opens (v2 durable encounter id + participants).
        state.AddFactAtStep(
            "scene-open",
            Args(("encounter", "enc:1:1"), ("scene", 1m), ("participants", "becky;dean")),
            100,
            1);

        Assert.True(EvalBool("in_encounter(x)", state));
        Assert.True(EvalBool("in_encounter(y)", state));
        Assert.False(EvalBool("in_encounter(z)", state));
        Assert.Equal(2m, EvalNumber("encounter_participants_count(x)", state));
        Assert.Equal(2m, EvalNumber("encounter_participants_count(y)", state));
        Assert.Equal(0m, EvalNumber("encounter_participants_count(z)", state));
        Assert.False(EvalBool("no_visible_outsiders(x, y)", state));

        // 2-man encounter via encounter-joined (sam joins); mike is still a visible outsider.
        state.AddFactAtStep(
            "encounter-joined",
            Args(("encounter", "enc:1:1"), ("scene", 1m), ("agent", "sam"), ("by", "becky"), ("path", "invitation")),
            110,
            2);

        Assert.True(EvalBool("in_encounter(z)", state));
        Assert.Equal(3m, EvalNumber("encounter_participants_count(x)", state));
        Assert.Equal(3m, EvalNumber("encounter_participants_count(z)", state));
        Assert.False(EvalBool("no_visible_outsiders(x, y)", state));

        // 3-man encounter via second encounter-joined (mike joins); concealed ken is NOT a visible outsider (DQ-10a).
        state.AddFactAtStep(
            "encounter-joined",
            Args(("encounter", "enc:1:1"), ("scene", 1m), ("agent", "mike"), ("by", "becky"), ("path", "invitation")),
            120,
            3);

        Assert.True(EvalBool("in_encounter('mike')", state));
        Assert.Equal(4m, EvalNumber("encounter_participants_count(x)", state));
        Assert.True(EvalBool("no_visible_outsiders(x, y)", state));

        // A visible guest entering blocks no_visible_outsiders; leaving restores it.
        state.SetPresence("guest", "den");
        Assert.False(EvalBool("no_visible_outsiders(x, y)", state));
        state.SetPresence("guest", "kitchen");
        Assert.True(EvalBool("no_visible_outsiders(x, y)", state));

        // Non-terminal in-act finish does not count; terminal finish marks only dean (and partner becky), not sam/mike.
        state.AddFactAtStep(
            "finish",
            Args(("encounter", "enc:1:1"), ("scene", 1m), ("a", "dean"), ("b", "becky"), ("in-act", 1m)),
            125,
            4);
        Assert.False(EvalBool("participant_finished(y)", state));

        state.AddFactAtStep(
            "finish",
            Args(("encounter", "enc:1:1"), ("scene", 1m), ("a", "dean"), ("b", "becky")),
            130,
            5);
        // 'a' is the finisher; 'b' is the partner/recipient and must NOT be marked finished.
        Assert.True(EvalBool("participant_finished(y)", state));
        Assert.False(EvalBool("participant_finished(x)", state));
        Assert.False(EvalBool("participant_finished(z)", state));
        Assert.False(EvalBool("participant_finished('mike')", state));
        Assert.True(EvalBool("in_encounter(y)", state));
        Assert.Equal(4m, EvalNumber("encounter_participants_count(x)", state));

        // Partial departure via encounter-left: mike leaves encounter (drops count to 3, no longer in encounter).
        state.AddFactAtStep(
            "encounter-left",
            Args(("encounter", "enc:1:1"), ("scene", 1m), ("agent", "mike"), ("reason", "departed")),
            140,
            6);
        Assert.False(EvalBool("in_encounter('mike')", state));
        Assert.Equal(0m, EvalNumber("encounter_participants_count('mike')", state));
        Assert.Equal(3m, EvalNumber("encounter_participants_count(x)", state));
        // Still visibly in the room after leaving -> visible outsider!
        Assert.False(EvalBool("no_visible_outsiders(x, y)", state));
        state.SetPresence("mike", "kitchen");
        Assert.True(EvalBool("no_visible_outsiders(x, y)", state));

        // Sam finishes ('a' = finisher, 'b' = partner).
        state.AddFactAtStep(
            "finish",
            Args(("encounter", "enc:1:1"), ("scene", 1m), ("a", "sam"), ("b", "becky")),
            150,
            7);
        Assert.True(EvalBool("participant_finished(z)", state));
        Assert.False(EvalBool("participant_finished(x)", state));

        // Scene closes: everyone exits the open encounter and participant_finished resets to false.
        state.AddFactAtStep(
            "scene-close",
            Args(("encounter", "enc:1:1"), ("scene", 1m), ("participants", "becky;dean;sam;mike")),
            160,
            8);
        Assert.False(EvalBool("in_encounter(x)", state));
        Assert.False(EvalBool("in_encounter(y)", state));
        Assert.False(EvalBool("in_encounter(z)", state));
        Assert.Equal(0m, EvalNumber("encounter_participants_count(x)", state));
        Assert.False(EvalBool("participant_finished(y)", state));
        Assert.False(EvalBool("participant_finished(z)", state));
    }

    [Fact]
    public void EncounterFunctions_SupportV1SceneNumber_AndStepBoundary_AndHusbandInnerCircle()
    {
        var state = new FakeCelState();
        state.SetPresence("becky", "den");
        state.SetPresence("dean", "den");
        state.SetPresence("ken", "den");
        state.SetSpouse("becky", "ken");

        // Wife finishing (finish.her: a=becky, b=dean) marks wife finished, NOT the other man.
        state.AddFactAtStep("scene-open", Args(("a", "becky"), ("b", "dean"), ("scene", 1m)), 100, 1);
        state.AddFactAtStep("finish", Args(("a", "becky"), ("b", "dean"), ("scene", 1m)), 105, 2);
        Assert.True(EvalBool("participant_finished(x)", state));
        Assert.False(EvalBool("participant_finished(y)", state));

        // Husband is visibly present with no frame -> visible outsider blocks no_visible_outsiders.
        Assert.False(EvalBool("no_visible_outsiders(x, y)", state));

        // Encounter frame recording husband as KnownWatcher brings spouse into inner circle without inflating participant count.
        state.AddFactAtStep(
            "encounter-frame",
            Args(("scene", 1m), ("husbandRole", "KnownWatcher")),
            106,
            2);
        Assert.True(EvalBool("no_visible_outsiders(x, y)", state));
        Assert.Equal(2m, EvalNumber("encounter_participants_count(x)", state));
        Assert.False(EvalBool("in_encounter('ken')", state));

        // Successor frame changing husbandRole to Outsider removes spouse from inner circle again.
        state.AddFactAtStep(
            "encounter-frame",
            Args(("scene", 1m), ("husbandRole", "Outsider")),
            108,
            3);
        Assert.False(EvalBool("no_visible_outsiders(x, y)", state));

        // Close v1 scene 1 and open v1 scene 2; prior finish from scene 1 does not carry over.
        state.AddFactAtStep("scene-close", Args(("a", "becky"), ("b", "dean"), ("scene", 1m)), 110, 4);
        state.AddFactAtStep("scene-open", Args(("a", "becky"), ("b", "dean"), ("scene", 2m)), 120, 5);
        Assert.True(EvalBool("in_encounter(y)", state));
        Assert.False(EvalBool("participant_finished(y)", state));

        // A finish stamped scene 2 at an earlier step (< openedAtStep 5) does not match.
        state.AddFactAtStep("finish", Args(("a", "dean"), ("b", "becky"), ("scene", 2m)), 115, 4);
        Assert.False(EvalBool("participant_finished(y)", state));

        // A finish at step >= openedAtStep 5 matches.
        state.AddFactAtStep("finish", Args(("a", "dean"), ("b", "becky"), ("scene", 2m)), 125, 5);
        Assert.True(EvalBool("participant_finished(y)", state));
    }

    [Fact]
    public void EncounterFunctions_UnknownAgent_ThrowsDramaCel003()
    {
        var state = new FakeCelState();
        state.SetPresence("becky", "den");
        state.AddAgent("offstage");

        Assert.False(EvalBool("no_visible_outsiders(x, 'offstage')", state));

        Assert.Equal("DRAMA-CEL-003", Assert.Throws<DramaConfigurationException>(
            () => Eval("no_visible_outsiders('nobody', x)", state)).Code);
        Assert.Equal("DRAMA-CEL-003", Assert.Throws<DramaConfigurationException>(
            () => Eval("no_visible_outsiders(x, 'nobody')", state)).Code);
        Assert.Equal("DRAMA-CEL-003", Assert.Throws<DramaConfigurationException>(
            () => Eval("encounter_participants_count('nobody')", state)).Code);
        Assert.Equal("DRAMA-CEL-003", Assert.Throws<DramaConfigurationException>(
            () => Eval("in_encounter('nobody')", state)).Code);
        Assert.Equal("DRAMA-CEL-003", Assert.Throws<DramaConfigurationException>(
            () => Eval("participant_finished('nobody')", state)).Code);
    }

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] pairs)
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in pairs)
        {
            result.Add(key, value);
        }

        return result;
    }
}
