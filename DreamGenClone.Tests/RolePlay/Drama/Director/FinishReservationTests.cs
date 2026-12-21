using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// THE ENCOUNTER ENDS ON THE FINISH (2026-11-29, operator: *"the engine needs to keep the next step for the finish … I do
/// not want to see that the finish was not eligible because they are not in the same room any more … it needs to include
/// the finish"*).
/// <para>
/// When the scene's act budget is spent and no finish has landed, the beat is RESERVED for the his-finish that ends the open
/// act: every other candidate — a display, party chatter, another act — is excluded with
/// <c>finish:reserved-for-the-encounter</c>, so the encounter cannot spend its ending on something else. The reservation is
/// state-derived and releases itself when a finish lands; when no finish is eligible it changes nothing.
/// </para>
/// </summary>
public sealed class FinishReservationTests
{
    private const string Wife = "becky";
    private const string Dean = "dean";
    private const string Husband = "ken";

    /// <summary>A budget-spent scene offers ONLY the matching his-finish, even against an equally weighted party beat.</summary>
    [Fact]
    public void ABudgetSpentScene_ReservesTheBeatForHisFinish()
    {
        var outcome = Select(reserved: true);

        Assert.Equal("finish.manual.him", outcome.Result?.Storylet.Id);

        var party = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "party.smalltalk");
        Assert.False(party.Eligible);
    }

    /// <summary>Without the reservation the draw is free: her peak and party chatter are back in the pool.</summary>
    [Fact]
    public void WithoutTheReservation_TheBeatIsAnOrdinaryDraw()
    {
        var outcome = Select(reserved: false);

        var party = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "party.smalltalk");
        Assert.DoesNotContain("finish:reserved-for-the-encounter", party.Failed);
    }

    /// <summary>Her peak is never the reserved ending: only a finish that names the man counts.</summary>
    [Fact]
    public void HerPeak_IsNotTheReservedFinish()
    {
        var outcome = Select(reserved: true, withHerPeak: true);

        Assert.Equal("finish.manual.him", outcome.Result?.Storylet.Id);
        var her = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "finish.manual.her");
        Assert.False(her.Eligible);
    }


    /// <summary>
    /// A RESERVED ENDING SURVIVES THE EXCLUSION PASSES (2026-11-29, session 6ba027d3). Two act beats in a row made the
    /// alternation cap refuse every escalation beat - including `finish.grinding`, the only finish that could end the open
    /// act 2e - and the beat went to `publicfacade.slip-aside`. The scene then had no ending at all. The six exclusion
    /// passes (alternation, recency, husband rotation, stated intention, finish variation, arrival) now yield to a pending
    /// finish, so the reserved beat reaches the draw.
    /// </summary>
    [Fact]
    public void AReservedEnding_IsNotExcludedByAlternation()
    {
        var outcome = Select(reserved: true, recentEscalationBeats: 3);

        Assert.Equal("finish.manual.him", outcome.Result?.Storylet.Id);
        var finish = outcome.Report.Candidates.Single(candidate => candidate.StoryletId == "finish.manual.him");
        Assert.True(finish.Eligible, string.Join(", ", finish.Failed));
        Assert.DoesNotContain("alternation:escalation", finish.Failed);
    }
    private static SelectionOutcome Select(bool reserved, bool withHerPeak = false, int recentEscalationBeats = 0)
    {
        var storylets = new List<StoryletEntry>
        {
            // A synthetic his-finish: tagged as the pack tags it, ending act 3a (the code is read from its precondition).
            DramaFixtures.MakeStorylet(
                "finish.manual.him",
                tags: ["finish", "finish-him", "finish-renderer", "agenda:intimacy"],
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other")],
                preconditions: "true and exists(fact('intimacy-step', {a: wife, b: other, code: '3a', scene: world.scene.number}))",
                interest: "50"),
            DramaFixtures.MakeStorylet(
                "party.smalltalk",
                tags: ["agenda:attention-seeking"],
                roles: [DramaFixtures.Role("wife")],
                preconditions: "true",
                interest: "50"),
        };

        if (withHerPeak)
        {
            storylets.Add(DramaFixtures.MakeStorylet(
                "finish.manual.her",
                tags: ["finish", "finish-her", "finish-renderer", "agenda:intimacy"],
                roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other")],
                preconditions: "true and exists(fact('intimacy-step', {a: wife, b: other, code: '3b', scene: world.scene.number}))",
                interest: "50"));
        }

        var agents = new List<AgentRuntime>
        {
            DramaFixtures.Agent(Wife, "wife", arousal: 80m),
            DramaFixtures.Agent(Dean, "other"),
            DramaFixtures.Agent(Husband, "husband"),
        };

        var facts = new List<Fact>
        {
            DramaFixtures.MakeFact("open", "scene-open", clockMinute: 100, args: [("a", (object)Wife), ("b", (object)Dean), ("scene", (object)1m)]),
            DramaFixtures.MakeFact("act", "intimacy-step", clockMinute: 110, args: [("a", (object)Wife), ("b", (object)Dean), ("code", (object)"3a"), ("scene", (object)1m)]),
        };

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
            // THE EXCLUSION PASSES (2026-11-29): a run of escalation beats makes the alternation cap refuse every
            // escalation beat - including the reserved finish. The fixture can reproduce it.
            Recent: recentEscalationBeats == 0
                ? null
                : Enumerable.Range(0, recentEscalationBeats)
                    .Select(index => new RecentBeat("act.ladder." + index, "escalation", []))
                    .ToList(),
            Scene: new SceneSelectionContext(IsOpen: true, PairTogether: true, GapActive: false)
            {
                Encounter = new EncounterIdentity(1, true, 1),
                BeatsInScene = 4,
                LadderDepth = 3,
                ActsLanded = 3,
                ActBudget = 3,
                ActFinishAllowed = true,
                ActKind = "private",
                OpenActCode = "3a",
                FinishPending = reserved,
            }));
    }
}
