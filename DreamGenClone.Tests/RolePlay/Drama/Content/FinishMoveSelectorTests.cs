using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.Cel;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// FINISH-LOCATIONS IS THE FINISH (2026-11-30). The move catalog was designed, authored, validated — and then bypassed by
/// twelve per-act finish beats with a hard-coded place rotation. These tests pin the selector that replaces the rotation:
/// <list type="number">
/// <item>a move is offered only after an act its <c>Acts:</c> field lists;</item>
/// <item>her HARD limit is absolute — no amount of dominance takes it;</item>
/// <item>a submission move needs the dominance line, and then records <c>willingness: 'comply'</c>;</item>
/// <item>her state sets the register: she reads as Tolerating/Reluctant, not Enthusiastic, when he overrode her.</item>
/// </list>
/// </summary>
public sealed class FinishMoveSelectorTests
{
    private const string Wife = "becky";
    private const string Dean = "dean";
    private static readonly FinishSettings FinishPolicy = DramaFixtures.FinishPolicy();

    /// <summary>The draw space the D-219 facts walk (the landing is a tier-weighted draw over the permitted set).</summary>
    private static readonly double[] Draws =
    [
        0.00, 0.05, 0.10, 0.15, 0.20, 0.25, 0.30, 0.35, 0.40, 0.45,
        0.50, 0.55, 0.60, 0.65, 0.70, 0.75, 0.80, 0.85, 0.90, 0.95, 0.99,
    ];

    /// <summary>The catalog parses: every move declares its acts and tier, and 17 + 6 rows are read from the pack.</summary>
    [Fact]
    public void TheMoveCatalog_IsRead_FromThePack()
    {
        var his = FinishVocabulary.Parse(ReadVocabulary(FinishVocabulary.HisListId));
        var hers = FinishVocabulary.Parse(ReadVocabulary(FinishVocabulary.HerListId));

        Assert.Equal(17, his.Count);
        Assert.Equal(6, hers.Count);

        var creampie = his.Single(move => move.Key == "Creampie");
        Assert.Contains("penetrative", creampie.Acts);
        Assert.Equal(3, creampie.Tier);
        Assert.False(creampie.Submission);

        var onFace = his.Single(move => move.Key == "On Face");
        Assert.True(onFace.Submission);
        Assert.Equal(30m, FinishMoveSelector.FacialIntensity);
        Assert.Contains("ejaculationIntensity", onFace.Requires);
    }

    /// <summary>A move whose Acts do not list the open act's family is never offered.</summary>
    [Fact]
    public void AMove_IsOfferedOnlyAfterAnActItLists()
    {
        var his = HisMoves();
        var manual = Choose(his, actFamily: "manual");
        var oral = Choose(his, actFamily: "oral");

        Assert.Contains("manual", manual.Move.Acts);
        Assert.Contains("oral", oral.Move.Acts);
        // D-220 (operator: "the mouth and the face … not different than any other body part"): the mouth is no longer the
        // oral act's own, so a handjob can land in it. What still binds is the penetration-born trio.
        Assert.DoesNotContain(manual.Move.Key, new[] { "Creampie", "In Ass", "Pull-out" });
    }

    /// <summary>A hard limit is absolute: the move is never offered, however dominant he is.</summary>
    [Fact]
    public void AHardLimit_IsNeverOverridden()
    {
        var his = HisMoves();
        var forbidden = new List<Limit> { new("on-face", Hard: true) };

        foreach (var draw in new[] { 0.0, 0.5, 0.99 })
        {
            var request = Request(his, "manual", draw, forbidden, hisAssertiveness: 100m);
            var choice = FinishMoveSelector.Select(request);
            Assert.NotEqual("On Face", choice.Move.Key);
            Assert.NotEqual("Facial Open Mouth", choice.Move.Key);
        }
    }

    [Theory]
    [InlineData("facial-open-mouth", false, "on-face", true)]
    [InlineData("on-face", true, "facial-open-mouth", false)]
    [InlineData("facial-open-mouth", true, "on-face", false)]
    [InlineData("on-face", false, "facial-open-mouth", true)]
    [InlineData("facial-open-mouth", false, "no-facial-open-mouth", true)]
    [InlineData("no-facial-open-mouth", true, "facial-open-mouth", false)]
    [InlineData("on-face", false, "no-on-face", true)]
    [InlineData("no-on-face", true, "on-face", false)]
    public void AnyMatchingHardLimit_ExcludesTheMoveRegardlessOfOrder(
        string firstTag, bool firstHard, string secondTag, bool secondHard)
    {
        var his = HisMoves();
        var move = his.Single(candidate => candidate.Key == "Facial Open Mouth");
        var request = Request(his, "oral", 0.5,
            [new Limit(firstTag, firstHard), new Limit(secondTag, secondHard)],
            hisAssertiveness: 100m);

        Assert.DoesNotContain(move, FinishMoveSelector.Permitted(request));
        Assert.DoesNotContain(move, FinishSelectionPolicy.PermittedMoves(request, 0.99m, FinishPolicy));
        var error = Assert.Throws<DramaConfigurationException>(() => FinishMoveSelector.ChoiceFor(request, move));
        Assert.Equal("DRAMA-CFG-004", error.Code);
    }

    [Theory]
    [InlineData("facial-open-mouth")]
    [InlineData("no-on-face")]
    public void SoftOnlyLimit_PreservesDominanceAndChoiceBehavior(string tag)
    {
        var his = HisMoves();
        var move = his.Single(candidate => candidate.Key == "Facial Open Mouth");
        var limits = new List<Limit> { new(tag, Hard: false) };
        var gentle = Request(his, "oral", 0.5, limits, hisAssertiveness: 0m);
        var dominant = Request(his, "oral", 0.5, limits, hisAssertiveness: 100m);
        var unmatched = Request(his, "oral", 0.5, [new Limit("unrelated", Hard: true)], hisAssertiveness: 0m);

        Assert.DoesNotContain(move, FinishMoveSelector.Permitted(gentle));
        Assert.Contains(move, FinishMoveSelector.Permitted(dominant));
        Assert.Contains(move, FinishMoveSelector.Permitted(unmatched));
        var choice = FinishMoveSelector.ChoiceFor(dominant, move);
        Assert.True(choice.Overridden);
        Assert.Equal("comply", choice.Willingness);
    }

    /// <summary>
    /// A submission move needs the dominance line; below it, only the non-submission moves are offered.
    /// <para>
    /// D-219: the line decides WHAT IS OFFERED, not which landing wins — the landing is now a tier-weighted draw over the
    /// permitted set (a draw of 0.0 used to land the highest tier, which was always a submission move). So these facts
    /// walk the draw space and assert the shape of the offer, which is what the rule is.
    /// </para>
    /// </summary>
    /// <summary>
    /// D-222 (operator: "the man can be dominant or not … Asks and she gives it, vs Commands and she does it"): a
    /// submission-flavoured landing is OFFERED to every man. The dominance line decides only the register — taken
    /// (<c>comply</c>, Leads/Commands) past the line, given (<c>will</c>, Asks) below it.
    /// </summary>
    [Fact]
    public void SubmissionLandings_AreOfferedToEveryMan_TheLineSetsTheRegister()
    {
        var his = HisMoves();

        var dominant = Draws.Select(draw => FinishMoveSelector.Select(Request(his, "manual", draw, [], hisAssertiveness: 100m))).ToList();
        Assert.Contains(dominant, choice => choice.Move.Submission);
        Assert.All(dominant.Where(choice => choice.Overridden), choice => Assert.True(choice.Move.Submission));
        Assert.All(dominant.Where(choice => choice.Overridden), choice => Assert.Equal("comply", choice.Willingness));

        var gentle = Draws.Select(draw => FinishMoveSelector.Select(Request(his, "manual", draw, [], hisAssertiveness: 0m))).ToList();
        Assert.Contains(gentle, choice => choice.Move.Submission);
        Assert.All(gentle, choice => Assert.False(choice.Overridden));
        Assert.All(gentle.Where(choice => choice.Move.Submission), choice => Assert.NotEqual("comply", choice.Willingness));
    }

    /// <summary>Her state sets the register: overridden and only moderately aroused reads Tolerating, not Enthusiastic.</summary>
    [Fact]
    public void TheRegister_FollowsHerState()
    {
        var his = HisMoves();

        var overridden = Draws
            .Select(draw => FinishMoveSelector.Select(Request(his, "manual", draw, [], hisAssertiveness: 100m, arousal: 55m, thrill: 40m, selfRegard: 45m)))
            .First(choice => choice.Overridden);
        Assert.Equal("Tolerating", overridden.Receptivity);

        var willing = Draws
            .Select(draw => FinishMoveSelector.Select(Request(his, "manual", draw, [], hisAssertiveness: 0m, arousal: 72m)))
            .First(choice => !choice.Overridden);
        Assert.Equal("Enthusiastic", willing.Receptivity);

        // D-220: the scale's top level is reachable — she is begging, not merely enthusiastic.
        var begging = Draws
            .Select(draw => FinishMoveSelector.Select(Request(his, "manual", draw, [], hisAssertiveness: 0m, arousal: 90m)))
            .First(choice => !choice.Overridden);
        Assert.Equal("Begging", begging.Receptivity);
    }

    /// <summary>A soft limit is a preference: it holds until he can override it.</summary>
    [Fact]
    public void ASoftLimit_Holds_UntilTheOverride()
    {
        var his = HisMoves();
        var soft = new List<Limit> { new("on-ass", Hard: false) };

        var gentle = Draws.Select(draw => FinishMoveSelector.Select(Request(his, "manual", draw, soft, hisAssertiveness: 0m))).ToList();
        Assert.All(gentle, choice => Assert.NotEqual("On Ass", choice.Move.Key));
        Assert.All(gentle, choice => Assert.False(choice.Overridden));

        var dominant = Draws
            .Select(draw => FinishMoveSelector.Select(Request(his, "manual", draw, soft, hisAssertiveness: 100m)))
            .First(choice => choice.Move.Key == "On Ass");
        Assert.Equal("comply", dominant.Willingness);
    }

    /// <summary>
    /// D-288 (2026-12-09): "In Mouth No Swallow" CONTAINS the word "Swallow", and the substring test recorded
    /// `swallow: yes` on the landing that says she did NOT swallow (session a3290526 step 11).
    /// </summary>
    [Fact]
    public void InMouthNoSwallow_DoesNotRecordASwallow()
    {
        var his = HisMoves();
        var choices = new List<FinishChoice>();
        foreach (var draw in Draws)
        {
            choices.Add(FinishMoveSelector.Select(Request(his, "manual", draw, [])));
            choices.Add(FinishMoveSelector.Select(Request(his, "manual", draw, [], hisAssertiveness: 100m)));
        }

        var noSwallow = choices.First(choice => choice.Move.Key == "In Mouth No Swallow");
        Assert.False(noSwallow.Swallow);

        var swallow = choices.First(choice => choice.Move.Key == "In Mouth Swallow");
        Assert.True(swallow.Swallow);
    }

    /// <summary>The act family of a rung, read from the ladder codes.</summary>
    [Fact]
    public void TheActFamily_IsReadFromTheRung()
    {
        Assert.Equal("grinding", FinishMoveSelector.ActFamilyOf("1g"));
        Assert.Equal("grinding", FinishMoveSelector.ActFamilyOf("2e"));
        Assert.Equal("manual", FinishMoveSelector.ActFamilyOf("3a"));
        // 4c is the "grinding naked" rung (the retired ladder's own table): the act on it is act.grind.her, and the
        // grinding finishes are the ones that can end it. It was misclassified as manual, which is what let a hand act
        // live under the grind's name (D-160).
        Assert.Equal("grinding", FinishMoveSelector.ActFamilyOf("4c"));
        Assert.Equal("oral", FinishMoveSelector.ActFamilyOf("5b"));
        Assert.Equal("penetrative", FinishMoveSelector.ActFamilyOf("6b"));
    }

    /// <summary>
    /// D-457 (operator, 2026-12-18): the clothed grind (1g, act.grind.through-cloth) is not a finishing act. It keeps
    /// its grinding staging family, but no finish follows it; the bare grinding codes (2e/4c) remain finishable.
    /// </summary>
    [Fact]
    public void TheClothedGrind_IsNotAFinishingFamily()
    {
        Assert.Equal("grinding", FinishMoveSelector.ActFamilyOf("1g"));
        Assert.Equal(string.Empty, FinishMoveSelector.FinishFamilyOf("1g"));
        Assert.Equal("grinding", FinishMoveSelector.FinishFamilyOf("2e"));
        Assert.Equal("grinding", FinishMoveSelector.FinishFamilyOf("4c"));

        Assert.DoesNotContain("1g", FinishMoveSelector.CodesOfFamily("grinding"));
        Assert.Contains("2e", FinishMoveSelector.CodesOfFamily("grinding"));
        Assert.Contains("4c", FinishMoveSelector.CodesOfFamily("grinding"));

        var his = HisMoves();
        // The familyless 1g has no permitted finish move: the finish gate is closed for it.
        Assert.Null(FinishMoveSelector.TrySelect(new FinishMoveRequest(
            his,
            FinishMoveSelector.FinishFamilyOf("1g"),
            HerArousal: 85m,
            HerThrill: 60m,
            HerSelfRegard: 55m,
            HerAssertiveness: 40m,
            HisAssertiveness: 60m,
            HisEjaculationIntensity: 60m,
            HerLimits: [],
            Draw: 0.5)));

        // The bare grind still has its grinding finishes.
        Assert.NotNull(Choose(his, "grinding", 0.5));
    }

    /// <summary>
    /// D-465 (session 707bef99 step 10, operator: "if a model was asked to finish this scene it likely would have been
    /// cum on hand or mouth … the facial is meant for an intense ending"): the facial family and Pearl Necklace follow
    /// only oral/penetrative, are marked Intense, and require the wife's heat; the hand/ground landings are added for the
    /// manual hand finish. Hand/mouth/body remain available after a manual act at any heat.
    /// </summary>
    [Fact]
    public void IntenseFinishes_FollowOnlyOralOrPenetrative_AndTheWifeHeatGate()
    {
        var his = HisMoves();

        Assert.Equal(
            ["Facial Eyes Closed", "Facial Open Mouth", "On Face", "Pearl Necklace"],
            his.Where(move => move.Intense).Select(move => move.Key).Order(StringComparer.Ordinal).ToArray());
        foreach (var key in new[] { "On Face", "Facial Open Mouth", "Facial Eyes Closed", "Pearl Necklace" })
        {
            var move = his.Single(candidate => candidate.Key == key);
            Assert.DoesNotContain("manual", move.Acts);
            Assert.DoesNotContain("grinding", move.Acts);
            Assert.Contains("oral", move.Acts);
            Assert.Contains("penetrative", move.Acts);
        }

        var hand = his.Single(move => move.Key == "On Hand");
        Assert.Equal(["manual"], hand.Acts);
        Assert.False(hand.Submission);
        Assert.Equal(1, hand.Tier);
        Assert.False(hand.Intense);
        var ground = his.Single(move => move.Key == "On Ground");
        Assert.Equal(["manual"], ground.Acts);
        Assert.False(ground.Submission);
        Assert.Equal(1, ground.Tier);
        Assert.False(ground.Intense);

        var manual = Request(his, "manual", 0.5, [], hisAssertiveness: 100m);
        var manualLow = FinishSelectionPolicy.PermittedMoves(manual, 0.20m, FinishPolicy);
        Assert.Contains(manualLow, move => move.Key == "On Hand");
        Assert.Contains(manualLow, move => move.Key == "On Ground");
        Assert.Contains(manualLow, move => move.Key == "In Mouth Swallow");
        Assert.DoesNotContain(manualLow, move => move.Intense);
        Assert.DoesNotContain(FinishSelectionPolicy.PermittedMoves(manual, 0.99m, FinishPolicy), move => move.Intense);

        var oral = Request(his, "oral", 0.5, [], hisAssertiveness: 100m);
        var oralCold = FinishSelectionPolicy.PermittedMoves(oral, FinishPolicy.IntenseWifeHeatThreshold - 0.01m, FinishPolicy);
        Assert.Contains(oralCold, move => move.Key == "In Mouth Swallow");
        Assert.DoesNotContain(oralCold, move => move.Intense);
        var oralAtThreshold = FinishSelectionPolicy.PermittedMoves(oral, FinishPolicy.IntenseWifeHeatThreshold, FinishPolicy);
        Assert.Contains(oralAtThreshold, move => move.Key == "On Face");
        Assert.Contains(oralAtThreshold, move => move.Key == "Facial Open Mouth");
        Assert.Contains(oralAtThreshold, move => move.Key == "Pearl Necklace");

        var penetrative = Request(his, "penetrative", 0.5, [], hisAssertiveness: 100m);
        Assert.Contains(FinishSelectionPolicy.PermittedMoves(penetrative, 0.99m, FinishPolicy), move => move.Intense);
        Assert.DoesNotContain(FinishSelectionPolicy.PermittedMoves(penetrative, 0.20m, FinishPolicy), move => move.Intense);
    }

    /// <summary>
    /// D-465: the heat actor is the WIFE (the scene's initiator), not the finish storylet's other-man initiator; the
    /// privacy is the recorded scene's, not the wife's current-place privacy. A different actor or place produces a
    /// different heat, so this test catches both substitutions.
    /// </summary>
    [Fact]
    public void WifeHeat_ReadsTheWifeAsActor_AtTheRecordedScenePrivacy()
    {
        var state = new FakeCelState { StepIndex = 10 };
        state.SetAgentDimension(Wife, "affect.arousal", 90m);
        state.SetAgentDimension(Wife, "affect.guilt", 10m);
        state.SetAgentDimension(Wife, "affect.tension", 5m);
        state.SetAgentDimension(Dean, "affect.arousal", 15m);
        state.SetAgentDimension(Dean, "affect.guilt", 40m);
        state.SetAgentDimension(Dean, "affect.tension", 35m);
        state.SetLocationPrivacy(Wife, 10m);
        state.SetLocationPrivacy(Dean, 10m);
        state.AddFact("intimacy-step", FactArgs(("a", Wife), ("b", Dean)), clockMinute: 100);
        state.AddFact("intimacy-step", FactArgs(("a", Wife), ("b", Dean)), clockMinute: 110);
        state.AddFact("intimacy-step", FactArgs(("a", Wife), ("b", Dean)), clockMinute: 120);

        var wife = DramaFixtures.Agent(Wife, DramaRoles.Wife);
        var other = DramaFixtures.Agent(Dean, DramaRoles.Other);
        const decimal recordedScenePrivacy = 80m;

        var heat = FinishSelectionPolicy.WifeHeat(state, Wife, Dean, recordedScenePrivacy);
        var expected = IntensityExecutor.Heat(IntensityExecutor.ReadContext(state, Wife, Dean, recordedScenePrivacy));
        var otherActor = IntensityExecutor.Heat(IntensityExecutor.ReadContext(state, Dean, Wife, recordedScenePrivacy));
        var atWifesCurrentPlace = IntensityExecutor.Heat(IntensityExecutor.ReadContext(state, Wife, Dean, 10m));

        Assert.Equal(expected, heat);
        Assert.NotEqual(otherActor, heat);
        Assert.NotEqual(atWifesCurrentPlace, heat);
    }

    [Fact]
    public void PolicyChoice_RejectsAKeyOutsideTheHeatGatedMenu_AndAcceptsAnAllowedOne()
    {
        var his = HisMoves();
        var oral = Request(his, "oral", 0.5, [], hisAssertiveness: 100m);
        var low = FinishSelectionPolicy.PermittedMoves(oral, 0.20m, FinishPolicy);

        var error = Assert.Throws<DramaConfigurationException>(
            () => FinishSelectionPolicy.ChoiceFor(oral, low, "On Face", FinishPolicy));
        Assert.Equal("DRAMA-FINISH-001", error.Code);
        Assert.Contains("not in the allowed menu", error.Message, StringComparison.Ordinal);

        var high = FinishSelectionPolicy.PermittedMoves(oral, 0.90m, FinishPolicy);
        var chosen = FinishSelectionPolicy.ChoiceFor(oral, high, "On Face", FinishPolicy);
        Assert.Equal("On Face", chosen.Move.Key);
        Assert.Equal("oral", chosen.ActFamily);
    }

    [Fact]
    public void ChoiceFor_RejectsAChosenMoveOutsideThePermittedMenu()
    {
        var his = HisMoves();
        var request = Request(his, "manual", 0.5, []);
        var onFace = his.Single(move => move.Key == "On Face");

        var error = Assert.Throws<DramaConfigurationException>(() => FinishMoveSelector.ChoiceFor(request, onFace));

        Assert.Equal("DRAMA-CFG-004", error.Code);
        Assert.Contains("not permitted", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Select_RejectsInvalidTierAndOutOfRangeOrNaNDraw_AndAcceptsUpperBoundDrawOne()
    {
        var badTierMove = new FinishMove(
            FinishVocabulary.HisListId,
            "Invalid Tier",
            ["manual"],
            "nothing",
            Tier: 0,
            Submission: false,
            Control: "him",
            AliasOf: null,
            Facial: null);
        var badTierError = Assert.Throws<DramaConfigurationException>(
            () => FinishMoveSelector.Select(Request([badTierMove], "manual", 0.5, [])));
        Assert.Equal("DRAMA-CFG-002", badTierError.Code);
        Assert.Contains("Tier", badTierError.Message, StringComparison.Ordinal);

        var his = HisMoves();
        foreach (var badDraw in new[] { double.NaN, -0.01d, 1.01d })
        {
            var drawError = Assert.Throws<DramaConfigurationException>(
                () => FinishMoveSelector.Select(Request(his, "manual", badDraw, [])));
            Assert.Equal("DRAMA-CFG-003", drawError.Code);
            Assert.Contains("Draw", drawError.Message, StringComparison.Ordinal);
        }

        // Draw == 1.0 is legal and resolves to the final weighted bucket without clamping silently.
        var top = FinishMoveSelector.Select(Request(his, "manual", 1.0d, []));
        Assert.NotNull(top);
        Assert.Contains("manual", top.Move.Acts);

        // TrySelect returns null when no move is permitted, without catching DRAMA-CFG-002/003 config errors.
        Assert.Null(FinishMoveSelector.TrySelect(Request(his, string.Empty, 0.5, [])));
        var propagated = Assert.Throws<DramaConfigurationException>(
            () => FinishMoveSelector.TrySelect(Request([badTierMove], "manual", 0.5, [])));
        Assert.Equal("DRAMA-CFG-002", propagated.Code);
    }

    private static SortedDictionary<string, object> FactArgs(params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            values[key] = value;
        }

        return values;
    }

    private static FinishChoice Choose(IReadOnlyList<FinishMove> moves, string actFamily, double draw = 0.0)
        => FinishMoveSelector.Select(new FinishMoveRequest(
            moves,
            actFamily,
            HerArousal: 85m,
            HerThrill: 60m,
            HerSelfRegard: 55m,
            HerAssertiveness: 40m,
            HisAssertiveness: 60m,
            HisEjaculationIntensity: 60m,
            HerLimits: [],
            Draw: draw));

    private static FinishMoveRequest Request(
        IReadOnlyList<FinishMove> moves,
        string actFamily,
        double draw,
        IReadOnlyList<Limit> limits,
        decimal hisAssertiveness = 60m,
        decimal arousal = 85m,
        decimal thrill = 60m,
        decimal selfRegard = 55m)
        => new(
            moves,
            actFamily,
            HerArousal: arousal,
            HerThrill: thrill,
            HerSelfRegard: selfRegard,
            HerAssertiveness: 40m,
            HisAssertiveness: hisAssertiveness,
            HisEjaculationIntensity: 60m,
            HerLimits: limits,
            Draw: draw);

    private static IReadOnlyList<FinishMove> HisMoves()
        => FinishVocabulary.Parse(ReadVocabulary(FinishVocabulary.HisListId));

    private static Vocabulary ReadVocabulary(string listId)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Vocabulary");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, listId + ".md")));
        return Assert.IsType<Vocabulary>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
