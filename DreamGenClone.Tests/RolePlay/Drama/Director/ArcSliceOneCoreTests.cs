using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// ARC SLICE 1 (ruled 1C/2A/3C, 2026-12-03): the pure core — knowledge derived from facts, exposure read from the D-135
/// wardrobe fold, the frame catalogue and its selection, and the recall clause a telling is written from. Nothing here
/// touches selection or the orchestrator; these are the pieces the composition in <c>ContractBuilder</c> reads.
/// </summary>
public sealed class ArcSliceOneCoreTests
{
    private const string Husband = "ken";
    private const string Wife = "becky";

    // ── Ruling 1C: knowledge is derived, with one new mutual fact ─────────────────────────────────────────────────

    [Fact]
    public void Knowledge_IsDerivedFromTheExistingFacts_WithNoDefault()
    {
        Assert.Equal(KnowledgeState.Unaware, SituationKnowledge.Of([], Husband, Wife));
        Assert.Equal(KnowledgeState.Secret, SituationKnowledge.Of(
            [F(SituationKnowledge.KnowsSheDoesNot, 1, ("a", Husband), ("b", Wife))], Husband, Wife));
        Assert.Equal(KnowledgeState.Secret, SituationKnowledge.Of(
            [F(SituationKnowledge.HidesKnows, 1, ("a", Husband), ("b", Wife))], Husband, Wife));
        Assert.Equal(KnowledgeState.Mutual, SituationKnowledge.Of(
            [F(SituationKnowledge.MutualPretense, 1, ("a", Husband), ("b", Wife))], Husband, Wife));
        Assert.Equal(KnowledgeState.Open, SituationKnowledge.Of(
            [F(SituationKnowledge.Accepted, 1, ("a", Husband), ("b", Wife))], Husband, Wife));
        Assert.Equal(KnowledgeState.Open, SituationKnowledge.Of(
            [F(SituationKnowledge.EncouragementKnown, 1, ("a", Husband), ("b", Wife))], Husband, Wife));
    }

    [Fact]
    public void Knowledge_Precedence_OpenBeatsMutualBeatsSecret()
    {
        // A contradictory journal resolves by the design's order, not by journal order.
        Assert.Equal(KnowledgeState.Open, SituationKnowledge.Of(
            [
                F(SituationKnowledge.HidesKnows, 1, ("a", Husband), ("b", Wife)),
                F(SituationKnowledge.Accepted, 2, ("a", Husband), ("b", Wife)),
            ], Husband, Wife));

        Assert.Equal(KnowledgeState.Mutual, SituationKnowledge.Of(
            [
                F(SituationKnowledge.KnowsSheDoesNot, 1, ("a", Husband), ("b", Wife)),
                F(SituationKnowledge.MutualPretense, 2, ("a", Husband), ("b", Wife)),
            ], Husband, Wife));
    }

    [Fact]
    public void Knowledge_MatchesThePairInEitherOrder_AndIgnoresFalseFacts()
    {
        Assert.Equal(KnowledgeState.Secret, SituationKnowledge.Of(
            [F(SituationKnowledge.KnowsSheDoesNot, 1, ("a", Wife), ("b", Husband))], Husband, Wife));

        var falseFact = F(SituationKnowledge.Accepted, 1, ("a", Husband), ("b", Wife)) with { Truth = false };
        Assert.Equal(KnowledgeState.Unaware, SituationKnowledge.Of([falseFact], Husband, Wife));
    }

    // ── Wardrobe exposure (D-135 integration) ─────────────────────────────────────────────────────────────────────

    [Fact]
    public void Exposure_IsReadFromTheGarments_NotFromThePlace()
    {
        var clothedHim = Wardrobe(Husband, ("trousers", GarmentWearState.Worn), ("boxers", GarmentWearState.Worn),
            ("shirt", GarmentWearState.Worn));
        var clothedHer = Wardrobe(Wife, ("dress", GarmentWearState.Worn), ("panties", GarmentWearState.Worn));

        Assert.Equal(ContactExposure.Cloth, WardrobeExposure.Of(clothedHim, clothedHer));

        var cockOut = Wardrobe(Husband, ("trousers", GarmentWearState.Removed), ("boxers", GarmentWearState.Removed),
            ("shirt", GarmentWearState.Worn));
        Assert.Equal(ContactExposure.Freed, WardrobeExposure.Of(cockOut, clothedHer));

        var pantsAside = Wardrobe(Wife, ("dress", GarmentWearState.Adjusted), ("panties", GarmentWearState.Adjusted));
        Assert.Equal(ContactExposure.Bare, WardrobeExposure.Of(cockOut, pantsAside));

        var undressedHim = Wardrobe(Husband, ("trousers", GarmentWearState.Removed), ("shirt", GarmentWearState.Removed));
        var undressedHer = Wardrobe(Wife, ("dress", GarmentWearState.Removed), ("panties", GarmentWearState.Removed));
        Assert.Equal(ContactExposure.Undressed, WardrobeExposure.Of(undressedHim, undressedHer));
    }

    [Fact]
    public void Exposure_WithNoGarmentState_IsNull_NotNaked()
    {
        Assert.Null(WardrobeExposure.Of(CharacterWardrobe.Empty(Husband), CharacterWardrobe.Empty(Wife)));
        Assert.Null(WardrobeExposure.Of(null, null));
    }

    [Fact]
    public void Exposure_Ids_MatchTheStagingVocabulary()
    {
        Assert.Equal("cloth", WardrobeExposure.Id(ContactExposure.Cloth));
        Assert.Equal("freed", WardrobeExposure.Id(ContactExposure.Freed));
        Assert.Equal("bare", WardrobeExposure.Id(ContactExposure.Bare));
        Assert.Equal("undressed", WardrobeExposure.Id(ContactExposure.Undressed));
    }

    // ── Ruling 2A: the frame catalogue and its selection ─────────────────────────────────────────────────────────

    [Fact]
    public void Frames_AreSelectedByKnowledgeStanceAndRung()
    {
        var watch = ActFrames.Select(KnowledgeState.Open, SceneStance.Watches, "4c", FramePhase.During);
        Assert.NotNull(watch);
        Assert.Equal("watch", watch!.Id);
        Assert.Equal("watched", watch.WritesFactType);
        Assert.Equal("him", watch.Pov);

        Assert.Equal("excluded", ActFrames.Select(KnowledgeState.Open, SceneStance.Excluded, "7a", FramePhase.During)!.Id);
        // D-534: a covered pair's husband is in the room but cannot perceive them: the hidden frame, not the watch.
        var hidden = ActFrames.Select(KnowledgeState.Open, SceneStance.Hidden, "4c", FramePhase.During);
        Assert.NotNull(hidden);
        Assert.Equal("hidden", hidden!.Id);
        Assert.Null(hidden.WritesFactType);
        Assert.Equal("her", hidden.Pov);
        Assert.Contains("cover hides them from him", hidden.Clause, StringComparison.Ordinal);
        Assert.Contains("does not watch", hidden.Clause, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("conceal", ActFrames.Select(KnowledgeState.Unaware, SceneStance.Unaware, "1c", FramePhase.During)!.Id);
        // Concealment is about the room, not his pose: it selects with no stance at all (the orchestrator's current wiring).
        Assert.Equal("conceal", ActFrames.Select(KnowledgeState.Secret, null, "1c", FramePhase.During)!.Id);
        // EVERY rung carries a frame — a warm-up kiss included (operator, 2026-12-03).
        Assert.Equal("watch", ActFrames.Select(KnowledgeState.Open, SceneStance.Watches, "1c", FramePhase.During)!.Id);
        Assert.Equal("tell", ActFrames.Select(KnowledgeState.Mutual, null, "7a", FramePhase.After)!.Id);
    }

    [Fact]
    public void Frames_DoNotApply_WhenThereIsNoRungOrNoFrameForTheStance()
    {
        // A participating husband is in it: no frame.
        Assert.Null(ActFrames.Select(KnowledgeState.Open, SceneStance.Participates, "4c", FramePhase.During));
        // A beat with no rung (a finish) gets no frame.
        Assert.Null(ActFrames.Select(KnowledgeState.Open, SceneStance.Watches, null, FramePhase.During));
        // A during frame never lands on an after beat (the after beat gets the tell), and the tell never lands on an act.
        Assert.Equal("tell", ActFrames.Select(KnowledgeState.Open, SceneStance.Watches, "4c", FramePhase.After)!.Id);
        Assert.NotEqual("tell", ActFrames.Select(KnowledgeState.Open, SceneStance.Watches, "4c", FramePhase.During)?.Id);
    }

    [Fact]
    public void Stance_IsDerivedFromKnowledgeAndPlace()
    {
        // He is in the act itself: he participates, not watches.
        Assert.Equal(SceneStance.Participates, SituationStance.Of(KnowledgeState.Open, husbandInScene: true, husbandInTheAct: true, husbandCanSeePair: true));
        // Unaware: no frame, wherever he is.
        Assert.Equal(SceneStance.Unaware, SituationStance.Of(KnowledgeState.Unaware, husbandInScene: true, husbandInTheAct: false, husbandCanSeePair: false));
        Assert.Equal(SceneStance.Unaware, SituationStance.Of(KnowledgeState.Unaware, husbandInScene: false, husbandInTheAct: false, husbandCanSeePair: false));
        // He knows and is in the room and can perceive the pair: he watches.
        Assert.Equal(SceneStance.Watches, SituationStance.Of(KnowledgeState.Open, husbandInScene: true, husbandInTheAct: false, husbandCanSeePair: true));
        // D-534: he knows and is in the room, but the cover hides the pair from him: he is in the room, not watching.
        Assert.Equal(SceneStance.Hidden, SituationStance.Of(KnowledgeState.Open, husbandInScene: true, husbandInTheAct: false, husbandCanSeePair: false));
        Assert.Equal(SceneStance.Hidden, SituationStance.Of(KnowledgeState.Secret, husbandInScene: true, husbandInTheAct: false, husbandCanSeePair: false));
        // He knows and is kept out: excluded.
        Assert.Equal(SceneStance.Excluded, SituationStance.Of(KnowledgeState.Secret, husbandInScene: false, husbandInTheAct: false, husbandCanSeePair: false));
    }

    [Fact]
    public void StagingGarments_WithNothingRecorded_DeclareNothing()
    {
        Assert.Empty(StagingGarments.For(ContactExposure.Bare, null, null, null));
        Assert.Empty(StagingGarments.For(
            ContactExposure.Bare,
            null,
            CharacterWardrobe.Empty(Husband),
            CharacterWardrobe.Empty(Wife)));
    }

    // ── §14: the telling recalls the record ──────────────────────────────────────────────────────────────────────

    [Fact]
    public void Recall_NamesWhatTheSessionActuallyPlayed()
    {
        var clause = EncounterRecall.Clause(
        [
            F("act-in-progress", 7, ("code", "4c"), ("what", "grinding herself on his cock"), ("scene", 2m)),
            F("finish", 7, ("place", "across her arse"), ("scene", 2m)),
        ]);

        Assert.NotNull(clause);
        Assert.Contains("grinding herself on his cock", clause, StringComparison.Ordinal);
        Assert.Contains("4c", clause, StringComparison.Ordinal);
        Assert.Contains("across her arse", clause, StringComparison.Ordinal);
        Assert.Contains("must match that record", clause, StringComparison.Ordinal);
    }

    [Fact]
    public void Recall_WithNoEncounter_IsNull()
    {
        Assert.Null(EncounterRecall.Clause([]));
        Assert.Null(EncounterRecall.Clause([F("finish", 3, ("place", "across her thighs"))]));
    }

    [Fact]
    public void Recall_IntimacyStepWithCodeOnly_NamesTheActCodeWithoutInventingProse()
    {
        var clause = EncounterRecall.Clause(
        [
            F("intimacy-step", 6, ("code", "3b"), ("scene", 1m)),
        ]);

        Assert.NotNull(clause);
        Assert.Contains("she carried out act code 3b", clause, StringComparison.Ordinal);
        Assert.DoesNotContain("(code 3b)", clause, StringComparison.Ordinal);
        Assert.DoesNotContain("the act", clause, StringComparison.Ordinal);
        Assert.Contains("scene 1", clause, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("act-in-progress", null, null)]
    [InlineData("intimacy-step", "", "   ")]
    public void Recall_CorruptActFactMissingBothWhatAndCode_FailsCfg003(string factType, string? what, string? code)
    {
        var args = new List<(string Key, object Value)>();
        if (what is not null)
        {
            args.Add(("what", what));
        }

        if (code is not null)
        {
            args.Add(("code", code));
        }

        var error = Assert.Throws<DramaConfigurationException>(
            () => EncounterRecall.Clause([F(factType, 5, [.. args])]));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains(factType, error.Message, StringComparison.Ordinal);
        Assert.Contains("neither 'what' nor 'code'", error.Message, StringComparison.Ordinal);
    }

    // ── helpers ──────────────────────────────────────────────────────────────────────────────────────────────────

    private static Fact F(string factType, int step, params (string Key, object Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            values[key] = value;
        }

        return new Fact(
            $"{factType}:{step}",
            factType,
            values,
            Provenance: "Engine",
            Channel: "Private",
            Truth: true,
            ClockMinute: step * 10,
            StepIndex: step,
            IsMilestone: false,
            PlannedCheckId: null,
            EvidenceSpan: null);
    }

    private static CharacterWardrobe Wardrobe(string agent, params (string Article, GarmentWearState State)[] articles)
        => new(
            agent,
            articles.Select(article => new WornGarment(
                agent,
                article.Article,
                article.Article,
                AssetId: null,
                article.State,
                Detail: null,
                SinceStep: 0,
                EvidenceSpan: null)).ToList());
}
