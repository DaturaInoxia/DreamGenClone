using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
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

    /// <summary>
    /// D-189 / component-flow #9 (2026-12-07, session <c>c165b7da</c> step 9): the routing may only pick an ELIGIBLE
    /// beat. The old search returned the first routing id regardless of eligibility, so the already-played
    /// <c>brief.slip-away</c> was pinned, its private place resolved to nowhere (the husband was in the only private
    /// room), and the pin's empty place crashed the verifier.
    /// </summary>
    [Fact]
    public void RoutingCandidate_OnlyReturnsAnEligibleRoutingBeat()
    {
        var ineligibleRouting = Candidate("brief.slip-away", eligible: false);
        var eligibleAct = Candidate("act.gaze", eligible: true);
        var eligibleRouting = Candidate("wife.get-air", eligible: true);

        Assert.Equal(
            "wife.get-air",
            DramaStepOrchestrator.RoutingCandidateOrNull([ineligibleRouting, eligibleAct, eligibleRouting], ["alone"]));
        Assert.Null(DramaStepOrchestrator.RoutingCandidateOrNull([ineligibleRouting, eligibleAct], ["alone"]));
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
