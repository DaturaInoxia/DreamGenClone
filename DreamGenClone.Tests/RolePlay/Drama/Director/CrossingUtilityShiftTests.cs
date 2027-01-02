using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §3): the crossing changes the ACTORS, not the rules. For a crossed pair
/// the courtship moves keep existing but lose their pull, the direct moves and her invitations gain it, and NOTHING is
/// excluded: the same candidates, the same gates, a different draw. The test reads the selector's own eligibility report.
/// </summary>
public sealed class CrossingUtilityShiftTests
{
    private const string Wife = "becky";
    private const string Other = "dean";

    [Fact]
    public void TheCrossing_LowersTheCourtshipAndRaisesTheDirectAndInvitation_WithoutRemovingAnything()
    {
        var candidates = new[]
        {
            Beat("om.flirt", "agenda:pursue", "content:om", initiator: "other"),
            Beat("om.pursue", "agenda:pursue", "content:om", initiator: "other"),
            Beat("om.proposition", "agenda:pursue", "content:om", initiator: "other"),
            Beat("om.assumes", "agenda:pursue", "content:om", initiator: "other"),
            Beat("wife.invites", "agenda:attention-seeking", "content:display"),
            Beat("wife.socialize", "agenda:socialize"),
        };

        var before = Select(candidates, crossed: false);
        var after = Select(candidates, crossed: true);

        // Nothing is removed and every candidate is still in the report (the plan's "no gate, no removal").
        Assert.Equal(before.Candidates.Count, after.Candidates.Count);
        Assert.All(after.Candidates, candidate => Assert.True(candidate.Eligible, candidate.StoryletId + ": " + string.Join(",", candidate.Failed)));

        // The courtship loses its pull: the four base moves are scaled by the documented multiplier, not zeroed.
        foreach (var id in new[] { "om.flirt", "om.pursue", "om.proposition" })
        {
            Assert.Equal(
                InterestOf(before, id) * CrossingUtility.CourtshipMultiplier,
                InterestOf(after, id));
            Assert.True(InterestOf(after, id) > 0m, id + " must keep a non-zero interest");
        }

        // The direct and invitation moves gain.
        Assert.Equal(InterestOf(before, "om.assumes") * CrossingUtility.DirectMultiplier, InterestOf(after, "om.assumes"));
        Assert.Equal(InterestOf(before, "wife.invites") * CrossingUtility.DirectMultiplier, InterestOf(after, "wife.invites"));

        // The beats that are neither are untouched.
        Assert.Equal(InterestOf(before, "wife.socialize"), InterestOf(after, "wife.socialize"));
    }

    [Fact]
    public void TheShift_IsPerPair_ACrossingWithAnotherManLeavesTheBeatAlone()
    {
        var candidates = new[] { Beat("om.flirt", "agenda:pursue", "content:om", initiator: "other") };
        var crossedWithSam = new[]
        {
            DramaFixtures.MakeFact("x-1", "crossed", 1200, ("a", Wife), ("b", "sam")),
        };

        var report = Select(candidates, crossedWithSam);
        var flirt = Assert.Single(report.Candidates);

        // Dean is not the crossed man, so his courtship keeps its full interest.
        Assert.Equal(20m, flirt.Interest);
    }

    [Fact]
    public void TheMultipliers_AreTheDocumentedOnes_AndUnknownBeatsAreUntouched()
    {
        Assert.Equal(CrossingUtility.CourtshipMultiplier, CrossingUtility.MultiplierFor("om.flirt"));
        Assert.Equal(CrossingUtility.DirectMultiplier, CrossingUtility.MultiplierFor("om.assumes"));
        Assert.Equal(CrossingUtility.DirectMultiplier, CrossingUtility.MultiplierFor("wife.invites"));
        Assert.Equal(1m, CrossingUtility.MultiplierFor("world.arrival"));
    }

    [Fact]
    public void TheD555Sets_CoverTheWifeMirror_DisplayFamily_AndNonLadderFlirts()
    {
        foreach (var id in new[] { "wife.flirt", "wife.leading-question", "wife.lead", "wife.pursue.patient", "wife.proposition" })
        {
            Assert.Equal(CrossingUtility.CourtshipMultiplier, CrossingUtility.MultiplierFor(id));
        }

        foreach (var id in new[] { "act.gaze", "act.gaze.other", "act.hand-brush", "act.hand-brush.other.hungry" })
        {
            Assert.Equal(CrossingUtility.CourtshipMultiplier, CrossingUtility.MultiplierFor(id));
        }

        foreach (var id in new[]
                 {
                     "display.flash.ass", "display.flash.pussy", "display.kneel", "display.unaware", "wife.invites",
                     "wife.performs-for-him",
                 })
        {
            Assert.Equal(CrossingUtility.DirectMultiplier, CrossingUtility.MultiplierFor(id));
        }

        // Not invitations: the wife-unaware register, the facade display beats, and the ladder acts.
        foreach (var id in new[]
                 {
                     "display.kneel.unaware", "display.bend.unaware", "display.upskirt.unaware",
                     "facade.facade-display", "publicfacade.display-unseen", "act.kiss", "act.touch.clothed.other",
                 })
        {
            Assert.Equal(1m, CrossingUtility.MultiplierFor(id));
        }
    }

    [Fact]
    public void TheCrossingMultiplier_IsCarriedOnTheReportCandidate_ForTheLiveAgentUtility()
    {
        var candidates = new[] { Beat("om.flirt", "agenda:pursue", "content:om", initiator: "other") };
        var before = Select(candidates, crossed: false);
        var after = Select(candidates, crossed: true);

        Assert.Equal(1m, Assert.Single(before.Candidates).CrossingBias);
        Assert.Equal(CrossingUtility.CourtshipMultiplier, Assert.Single(after.Candidates).CrossingBias);
    }

    [Fact]
    public void PinnedSelection_ReportStillCarriesTheCrossedPairUtility()
    {
        var candidates = new[]
        {
            Beat("om.assumes", "agenda:pursue", "content:om", initiator: "other"),
            Beat(
                "act.manual.mutual",
                "ladder",
                "agenda:intimacy",
                initiator: "wife",
                effects: ["fact('intimacy-step', {a: wife, b: other, code: '3c', scene: world.scene.number}, channel: 'Private')"]),
        };
        var facts = new[]
        {
            DramaFixtures.MakeFact("x-1", "crossed", 1200, ("a", Wife), ("b", Other)),
        };

        var report = Select(candidates, facts, pinnedId: "om.assumes", pinnedInitiator: Other);

        var direct = Assert.Single(report.Candidates, candidate => candidate.StoryletId == "om.assumes");
        var act = Assert.Single(report.Candidates, candidate => candidate.StoryletId == "act.manual.mutual");
        Assert.Equal(CrossingUtility.DirectMultiplier, direct.CrossingBias);
        Assert.Equal(1m, act.CrossingBias);
    }

    // ── fixtures ───────────────────────────────────────────────────────────────────────────────────────────────────

    private static StoryletEntry Beat(string id, params string[] tags)
        => Beat(id, tags, "wife");

    private static StoryletEntry Beat(
        string id,
        string tag1,
        string tag2,
        string initiator,
        IReadOnlyList<string>? effects = null)
        => Beat(id, [tag1, tag2], initiator, effects);

    private static StoryletEntry Beat(
        string id,
        string[] tags,
        string initiator,
        IReadOnlyList<string>? effects = null)
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: initiator,
            intentionPredicate: "agent(" + initiator + ").need.attention > 0",
            intentionStrength: "agent(" + initiator + ").need.attention",
            interest: "20",
            tags: tags,
            effects: effects,
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)]);

    private static decimal InterestOf(EligibilityReport report, string id)
        => Assert.Single(report.Candidates, candidate => candidate.StoryletId == id).Interest;

    private static EligibilityReport Select(IReadOnlyList<StoryletEntry> storylets, bool crossed)
        => Select(
            storylets,
            crossed ? [DramaFixtures.MakeFact("x-1", "crossed", 1200, ("a", Wife), ("b", Other))] : []);

    private static EligibilityReport Select(
        IReadOnlyList<StoryletEntry> storylets,
        IReadOnlyList<Fact> facts,
        string? pinnedId = null,
        string? pinnedInitiator = null)
    {
        var agents = DramaFixtures.DefaultAgents();
        var state = DramaFixtures.State(agents: agents, facts: facts);
        var view = DramaFixtures.View(state);
        var intentions = IntentionCalculator.Compute(agents, storylets, view);

        var request = new SelectionRequest(
            storylets,
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            pinnedId,
            1,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            PickedInitiatorAgentId: pinnedInitiator,
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            RoutePolicy: DramaFixtures.RoutePolicy());

        var outcome = StoryletSelector.TrySelect(request);
        Assert.NotNull(outcome.Result);
        return outcome.Result!.Report;
    }
}
