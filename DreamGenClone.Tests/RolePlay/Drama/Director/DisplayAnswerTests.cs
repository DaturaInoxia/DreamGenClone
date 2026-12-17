using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// DISPLAY-ANSWER (2026-11-29, operator): *"just for flash.pussy, he needs to answer `act.show.him` as a rung"*.
/// <para>
/// Her display is not a rung — nothing is recorded when she shows him — so the act that answers it would have to wait for
/// the ladder to walk to its code, which is how a flash turned into another display instead of his answer. Two halves are
/// pinned here: the content (the act exists at <c>2c</c>, reads the pussy reveals, and does not relocate), and the rule
/// (a <c>display-answer</c>-tagged rung may play from any anchor while that display is in force).
/// </para>
/// </summary>
public sealed class DisplayAnswerTests
{
    private const string Wife = "becky";
    private const string Dean = "dean";
    private const string Husband = "ken";

    /// <summary>The act exists, at 2c, tagged, and reads the direct flash and the upskirt chain's bare-pussy top.</summary>
    [Fact]
    public void TheAnswerAct_ExistsAt2c_AndReadsBothPussyReveals()
    {
        var act = LoadAct("act.show.him");

        Assert.Equal("2c", ActRungs.CodeOf(act));
        Assert.Contains("display-answer", act.Tags);
        Assert.Contains("ladder", act.Tags);
        Assert.Contains("flash.pussy", act.Preconditions, StringComparison.Ordinal);
        Assert.Contains("upskirt.showpussy", act.Preconditions, StringComparison.Ordinal);
        Assert.Null(act.Relocation);
        Assert.Contains(act.Effects, effect => effect.Contains("wife-desire-others") == false
            && effect.Contains("intimacy-step") && effect.Contains("2c"));
    }

    /// <summary>
    /// The ladder allows it from any lower anchor — a skip forward is legal since the operator's 2026-11-29 clarification
    /// (the ladder is a guide; the act's own stat gate is the comfort rule) — and still refuses a closed scene and the
    /// immediate repeat (ruling B, 2026-12-06: a lower act is legal, the act just played is not).
    /// </summary>
    [Fact]
    public void TheLadder_AllowsADisplayAnswerFromAnyLowerAnchor_ButNeverRepeatsOrAfterAFinish()
    {
        // From an anchor two codes below: a forward skip, legal.
        Assert.Null(LadderPolicy.Deny("2c", ["1e"], sceneFinished: false, isFinish: false));
        Assert.Null(LadderPolicy.Deny("3a", ["2c"], sceneFinished: false, isFinish: false));

        // Ruling B: a lower act is legal; the repeat is refused.
        Assert.Null(LadderPolicy.Deny("1c", ["2c"], sceneFinished: false, isFinish: false));
        Assert.StartsWith("ladder:repeat", LadderPolicy.Deny("2c", ["2c"], sceneFinished: false, isFinish: false));

        // A finish still closes the ladder.
        Assert.Equal(
            "ladder:closed-by-finish",
            LadderPolicy.Deny("2c", ["1e"], sceneFinished: true, isFinish: false));
    }

    /// <summary>
    /// The selector: with the flash in the state the act is eligible from an anchor it could not otherwise play at; without
    /// the flash it carries the ladder refusal. That is the whole operator direction.
    /// </summary>
    [Fact]
    public void TheSelector_OffersTheAnswer_OnlyWhenSheHasFlashedHim()
    {
        var withFlash = Select(flash: true);
        var answer = withFlash.Report.Candidates.Single(candidate => candidate.StoryletId == "act.show.him");
        Assert.True(answer.Eligible, $"[{string.Join(", ", answer.Failed)}]");
        Assert.DoesNotContain(answer.Failed, failure => failure.StartsWith("ladder:not-next", StringComparison.Ordinal));

        var withoutFlash = Select(flash: false);
        var hidden = withoutFlash.Report.Candidates.Single(candidate => candidate.StoryletId == "act.show.him");
        Assert.False(hidden.Eligible, "without her display there is nothing for him to answer.");
        Assert.NotEmpty(hidden.Failed);
    }

    private static SelectionOutcome Select(bool flash)
    {
        var answer = LoadAct("act.show.him");
        var storylets = new List<StoryletEntry>
        {
            new("act.show.him", 1, answer),
            DramaFixtures.MakeStorylet(
                "wife.socialize",
                tags: ["agenda:attention-seeking"],
                roles: [DramaFixtures.Role("wife")],
                preconditions: "true",
                interest: "10"),
        };

        var wife = DramaFixtures.Agent(Wife, "wife", arousal: 80m);
        wife.Dims["disposition.exhibitionism"] = 80m;
        wife.Dims["sex.libido"] = 80m;
        wife.Dims["affect.thrill"] = 70m;
        wife.Dims["disposition.receptivity"] = 70m;
        wife.Dims["disposition.boundaryFirmness"] = 30m;
        wife = wife with { LocationId = DramaFixtures.Garden };
        var agents = new List<AgentRuntime>
        {
            wife,
            DramaFixtures.Agent(Dean, "other", location: DramaFixtures.Garden),
            DramaFixtures.Agent(Husband, "husband", location: DramaFixtures.Kitchen),
        };

        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("seen", "seen", clockMinute: 95, args: [("observer", (object)Wife), ("target", (object)Husband), ("loc", (object)DramaFixtures.Kitchen)]),
            DramaFixtures.MakeFact("open", "scene-open", clockMinute: 100, args: [("a", (object)Wife), ("b", (object)Dean), ("scene", (object)1m)]),
            DramaFixtures.MakeFact("neck", "intimacy-step", clockMinute: 105, args: [("a", (object)Wife), ("b", (object)Dean), ("code", (object)"1e"), ("scene", (object)1m)]),
        };
        if (flash)
        {
            facts.Add(DramaFixtures.MakeFact(
                "flash",
                "displayed",
                clockMinute: 110,
                args:
                [
                    ("a", (object)Wife),
                    ("b", (object)Dean),
                    ("what", (object)"flash.pussy"),
                    ("deniability", (object)"unmistakable"),
                    ("aim", (object)"direct"),
                ]));
        }

        var state = DramaFixtures.State(agents: agents, facts: facts);
        var view = DramaFixtures.View(state);

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            IntentionCalculator.Compute(agents, storylets, view),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            Array.Empty<TendencyBundleEntry>(),
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            6,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            Scene: new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
            {
                Encounter = new EncounterIdentity(1, true, 1),
                BeatsInScene = 2,
                LadderDepth = 1,
            },
            Setup: DramaFixtures.ExposureSetup(),
            ExposureRisk: DramaFixtures.ExposureRisk()));
    }

    private static Storylet LoadAct(string id)
    {
        var directory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "Storylet");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(directory, id + ".md")));
        return Assert.IsType<Storylet>(PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson));
    }
}
