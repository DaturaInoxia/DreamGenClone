using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// D-184 (2026-12-04, session <c>3027399c</c> steps 3/4/7): the director's re-selection is PINNED, and a pinned pass does
/// not roll ignition, so its effects list is empty (not null). The merge used `??` and therefore dropped the baseline's
/// <c>theme-ignited</c> / <c>theme-window</c> effects while keeping the ignition REPORT — a theme journaled as ignited
/// whose fact never committed, so it was never live (exhibitionism at step 3 and step 7, fling at step 4). These tests pin
/// the merge: the baseline's effects survive an empty resolved list, and a resolved list that has effects still wins.
/// </summary>
public sealed class DirectedSelectionIgnitionTests
{
    private const string Ignited = "fact('theme-ignited', {theme: 'exhibitionism', slot: 'dominant', class: 'scene-transforming', step: 3}, channel: 'Private')";
    private const string Window = "fact('theme-window', {theme: 'exhibitionism', window: 'active', reservation: 'none', step: 3}, channel: 'Private')";

    [Fact]
    public void AnEmptyResolvedEffectsList_KeepsTheBaselinesIgnitionEffects()
    {
        var merged = DramaStepOrchestrator.WithIgnition(Result([]), Result([Ignited, Window]));

        Assert.Equal([Ignited, Window], merged.IgnitionEffects);
    }

    [Fact]
    public void AResolvedEffectsList_StillWins()
    {
        var merged = DramaStepOrchestrator.WithIgnition(Result(["resolved"]), Result([Ignited]));

        Assert.Equal(["resolved"], merged.IgnitionEffects);
    }

    /// <summary>
    /// D-142 §10.10 (session 52e13422): the manager's re-selection must keep the baseline's budget record. Dropping it
    /// leaves the committed plan with `budget: null`, so the act budget cannot own the beat or promote its finish.
    /// </summary>
    [Fact]
    public void AReSelection_KeepsTheBaselinesBudgetRecord()
    {
        var budget = new BudgetPromotion(
            ActKind: "brief",
            ActBudget: 2,
            ActsLanded: 1,
            Spent: false,
            FinishAllowed: true,
            FinishPromoted: false,
            FinishExempted: false);
        var merged = DramaStepOrchestrator.WithIgnition(
            Result([], budget: null),
            Result([], budget: budget));

        Assert.Same(budget, merged.Budget);
    }

    /// <summary>
    /// D-185 (2026-12-04): the manager's blocked ids are the exclusion set a fallback re-selection carries, so a beat it
    /// blocked can never be drawn — the defect was session `3027399c` step 5, which committed `act.hold` while the same
    /// plan journaled `act.hold@privacy`.
    /// </summary>
    [Fact]
    public void ManagerBlockedIds_AreDistinct_AndInJournalOrder()
    {
        var turn = new AgentTurn(
            Proposal: null,
            Verdict: null,
            Proposals: [],
            Blocked:
            [
                new AgentBlocked("becky", "act.hold", "privacy"),
                new AgentBlocked("becky", "act.hold", "cast-exclusive"),
                new AgentBlocked("dean", "om.pursue", "privacy"),
            ]);

        Assert.Equal(["act.hold", "om.pursue"], DramaStepOrchestrator.ManagerBlockedIds(turn));
        Assert.Empty(DramaStepOrchestrator.ManagerBlockedIds(turn with { Blocked = null }));
    }

    [Fact]
    public void TheIntentBuilder_NoLongerEmitsSoftPrivacyCastOrCover()
    {
        var terms = new SituationTerms(
            SituationType.Threesome,
            SituationProximity.SameRoom,
            KnowledgeState.Unaware,
            SceneStance.Unaware,
            SituationDuration.Brief,
            SituationVisibility.Covert);

        var intent = EncounterIntentBuilder.Build(terms);

        Assert.Equal([EncounterIntentBuilder.HardBoundary], intent.Conditions);
    }

    /// <summary>
    /// Slice 1 (2026-12-15): the manager no longer reports a universal `alone` condition. Slice 2 (D-385) also retires
    /// the D-189 soft-unmet substitution entirely: the exposure route is owned by the shared ExposureRoutePlanner after
    /// the pick, so a legal gaze in company keeps a clean manager verdict and is not routed to a slip.
    /// </summary>
    [Fact]
    public void AConcealedGazeInCompany_HasNoAloneUnmet_AndIsNotRouted()
    {
        var terms = new SituationTerms(
            SituationType.UnderHisNose,
            SituationProximity.SameRoom,
            KnowledgeState.Unaware,
            SceneStance.Unaware,
            SituationDuration.Brief,
            SituationVisibility.Covert);
        var intent = EncounterIntentBuilder.Build(terms);

        Assert.DoesNotContain("alone", intent.Conditions);
        var gaze = DramaFixtures.MakeStorylet(
            "act.gaze",
            tags: ["ladder"],
            band: new IntensityBand(1, 2));
        var candidate = new AgentCandidate(
            gaze,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            Interest: 1m,
            IntentionStrength: 1m,
            Salience: 1m);
        var verdict = EncounterLegalityEvaluator.EvaluateIntentMatch(
            candidate,
            new EncounterState(EncounterPhase.Act, ActAvailable: true, intent));

        Assert.True(verdict.Allowed);
        Assert.True(verdict.IntentMatch);
        Assert.True(verdict.Unmet is null || verdict.Unmet.Count == 0);
    }

    /// <summary>
    /// Session ad34b608 step 14 (2026-12-08): the return beat's "Her private thought names what just happened..." reached
    /// the scene writer because the scene contract was the first position's contract verbatim; the page wrote her
    /// interior into the shared prose and the verifier rejected it as privateInPublic three attempts in a row.
    /// </summary>
    [Fact]
    public void TheSceneContract_DropsThePositionsPrivateThoughtClause()
    {
        var position = new BeatContract(
            "becky",
            [
                "She comes back into the room where her husband is.",
                "Her private thought names what just happened - the act, where he finished, how few minutes ago.",
            ],
            [],
            "stop when she is back",
            "tempo.steady",
            3,
            new WordRange(200, 400),
            [],
            [],
            []);

        var scene = DramaStepOrchestrator.SceneContractFor(position, new WordRange(300, 600));

        Assert.Equal("She comes back into the room where her husband is.", Assert.Single(scene.MustInclude));
        Assert.Contains(scene.MustNot, clause => clause.Contains("private thought", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(300, scene.WordTarget.Min);
        Assert.Equal(600, scene.WordTarget.Max);
    }

    /// <summary>
    /// Session 9aed5daa step 14 (2026-12-29): the engine-injected finish-residue clause ("The finish is recent and
    /// still on her ... her private thought names the act, the place, the residue and the lie") reached the scene
    /// writer because IsPrivateThoughtClause only matched "Her private thought" / "The duality is the beat"; the page
    /// wrote the hidden residue and her interiority into the shared prose and the verifier rejected it as
    /// privateInPublic three attempts in a row. The scene contract must drop the residue clause too (single- and
    /// multi-finish forms); the naming stays in the wife's private via WifeReturnResidueClause.
    /// </summary>
    [Theory]
    [InlineData("The finish is recent and still on her: 10 minutes ago Dean finished On Tits, and she left the cum where it landed. The ordinary conversation is the contrast: her private thought names the act, the place, the residue and the lie, and the surface never breaks.")]
    [InlineData("The finishes are recent and still on her: 12 minutes ago - Dean finished Creampie; Sam finished Facial. Keep each man's landing and residue distinct; never merge two men into one body. The ordinary conversation is the contrast: her private thought names each act, place, residue and the lie, and the surface never breaks.")]
    public void TheSceneContract_DropsTheEngineInjectedFinishResidueClause(string residueClause)
    {
        var position = new BeatContract(
            "becky",
            [
                "She is back beside her husband and the ordinary conversation goes on.",
                residueClause,
            ],
            [],
            "stop when she is back",
            "tempo.linger",
            3,
            new WordRange(120, 250),
            [],
            [],
            []);

        var scene = DramaStepOrchestrator.SceneContractFor(position, new WordRange(200, 400));

        Assert.Equal("She is back beside her husband and the ordinary conversation goes on.", Assert.Single(scene.MustInclude));
        Assert.Contains(scene.MustNot, clause => clause.Contains("private thought", StringComparison.OrdinalIgnoreCase));
    }

    private static EligibilityCandidate Candidate(string storyletId, bool eligible) => new(
        storyletId,
        new SortedDictionary<string, string>(StringComparer.Ordinal),
        Eligible: eligible,
        Failed: eligible ? [] : ["preconditions"],
        IntentionStrength: 0m,
        Interest: 0m,
        EnvelopeFit: 1m,
        TendencyBias: 1m,
        Salience: eligible ? 1m : 0m,
        FailedClauses: []);

    private static SelectionResult Result(
        IReadOnlyList<string> ignitionEffects,
        BudgetPromotion? budget = null)
    {
        var entry = DramaFixtures.MakeStorylet("act.hold", tags: ["ladder"]);
        return new SelectionResult(
            entry,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            1m,
            [],
            new EligibilityReport([], entry.Id),
            [],
            "living-room",
            [],
            Ignition: null,
            IgnitionEffects: ignitionEffects,
            SceneCondition: ignitionEffects.Count > 0 ? "Someone is watching." : null,
            Budget: budget);
    }
}
