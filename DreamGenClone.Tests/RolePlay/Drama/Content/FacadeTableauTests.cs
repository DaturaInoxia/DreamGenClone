using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Domain.Scenarios;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// TABLEAU-REACH (2026-11-23): the façade theme must be able to ACT in a party night, not only to ignite. Measured: with
/// the pack at `1.6.13`, `public-facade` ignited as the dominant at step 3 (clock 00:30) and had no playable act for the
/// rest of the night, because the only route to its tableau (`at-table`) was a 60-minute clock gate and a gather the arena
/// model does not play. Three proofs:
/// <list type="number">
/// <item><b>The tableau is reachable early, and only where a table exists.</b> <c>world.at-the-table</c> is eligible at
/// clock 00:30 with the three gathered in the living room (surfaces include <c>table</c>), and ineligible in the kitchen
/// with the named failure <c>surface:table</c>.</item>
/// <item><b>The concealed act follows.</b> With the oblivious husband, the uninhibited wife and the trio at the table,
/// <c>publicfacade.under-cover</c> is eligible and the dominant's reservation selects it.</item>
/// <item><b>The adjacent mode needs no tableau.</b> With the husband one room away (present, not together),
/// <c>publicfacade.slip-aside</c> is eligible and selected — no <c>at-table</c>, no cover, no concealment. Before this
/// slice it was structurally unreachable: the placement rule required every bound role to be in HER room.</item>
/// <item><b>The reservation names why.</b> A live façade with no playable act journals <c>reservation open
/// (public-facade) why=[fact:at-table,…]</c>, so the next stall is visible without a transcript dig.</item>
/// </list>
/// </summary>
public sealed class FacadeTableauTests
{
    private const string Wife = "becky";
    private const string Other = "dean";
    private const string Husband = "ken";
    private const string PartyScenario = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const string AtTable = "world.at-the-table";
    private const string FacadeSpark = "theme.public-facade.spark";
    private const string UnderCover = "publicfacade.under-cover";
    private const string SlipAside = "publicfacade.slip-aside";
    private const string Ordinary = "wife.socialize";
    private const string LivingRoom = "living-room";
    private const string Kitchen = "kitchen";
    private const string GameRoom = "game-room";

    [Fact]
    public async Task TheTableauBeat_IsReachableAtHalfPastMidnight_InATableRoom_AndRefusedInTheKitchenBySurface()
    {
        var scenario = new Scenario { Id = PartyScenario };
        DramaPartyAssets.Link(scenario);
        var setup = await DramaPartyAssets.ProjectAsync(scenario);

        // The measured night: the façade ignites around 00:30. The old gate (`world.clock.minute >= 60`) made the table
        // physically impossible until 01:00; it is gone. The tableau now needs the arena's `gathered` fact and a table.
        var atTable = Select(setup, [Storylet(AtTable)], ThemeState.None, clockMinute: 30, room: LivingRoom, gathered: true);
        var candidate = Assert.Single(atTable.Report.Candidates);
        Assert.True(candidate.Eligible, "world.at-the-table must be eligible at 00:30 in the living room");
        Assert.Equal(AtTable, atTable.Result!.Storylet.Id);

        // The room is the gate, not the clock: the same state in the kitchen (surfaces counter/floor/wall) is refused by
        // name, and the reason survives into the journal.
        var kitchen = Select(
            setup,
            [Storylet(AtTable), Storylet(Ordinary)],
            ThemeState.None,
            clockMinute: 30,
            room: Kitchen,
            gathered: true);
        var refused = kitchen.Report.Candidates.Single(entry => entry.StoryletId == AtTable);
        Assert.False(refused.Eligible);
        Assert.Contains("surface:table", refused.Failed);
        Assert.DoesNotContain("preconditions", refused.Failed);
        Assert.Equal(Ordinary, kitchen.Result!.Storylet.Id);

        // ... and the arena fact is still required: a table room without `gathered` has no tableau.
        var notGathered = Select(setup, [Storylet(AtTable)], ThemeState.None, clockMinute: 30, room: LivingRoom, gathered: false);
        Assert.False(Assert.Single(notGathered.Report.Candidates).Eligible);
    }

    [Fact]
    public void TheConcealedAct_IsEligibleAtTheTable_AndTheDominantsReservationSelectsIt()
    {
        var pool = new List<StoryletEntry>
        {
            Storylet(FacadeSpark),
            Storylet(UnderCover),
            Storylet(Ordinary),
        };

        // The act needs its tableau: without the at-table fact (concealment is 0 and no cover exists) it is not playable.
        var noTableau = Select(pool, FacadeLive(), clockMinute: 30, room: LivingRoom, gathered: true);
        Assert.False(noTableau.Report.Candidates.Single(entry => entry.StoryletId == UnderCover).Eligible);

        // With the trio at the table in the living room it is eligible, and the dominant's reservation hands it the beat.
        var atTable = Select(
            pool,
            FacadeLive(),
            clockMinute: 30,
            room: LivingRoom,
            gathered: true,
            atTable: true);
        var act = atTable.Report.Candidates.Single(entry => entry.StoryletId == UnderCover);
        Assert.True(act.Eligible, $"publicfacade.under-cover refused: [{string.Join(",", act.Failed)}]");
        Assert.Equal(UnderCover, atTable.Result!.Storylet.Id);
        var reservation = atTable.Result.Ignition!.Reservation!;
        Assert.Equal(ThemeReservationDecision.Honoured, reservation.Decision);
        Assert.Equal("dominant", reservation.ActSlot);
        Assert.Equal("theme-act:dominant:public-facade", Assert.Single(atTable.Result.Ignition.ActRecords).Label);
    }

    [Fact]
    public void TheAdjacentMode_NeedsNoTableau_AndIsReachableWithTheHusbandOneRoomAway()
    {
        // The husband is present (in the game room), she and the other man are in the living room: `not together(wife,
        // husband)` holds, which is exactly what this mode is about. No at-table, no cover, no concealment.
        var pool = new List<StoryletEntry>
        {
            Storylet(FacadeSpark),
            Storylet(SlipAside),
            Storylet(UnderCover),
            Storylet(Ordinary),
        };
        var outcome = Select(
            pool,
            FacadeLive(),
            clockMinute: 30,
            room: LivingRoom,
            gathered: true,
            husbandRoom: GameRoom);

        var slip = outcome.Report.Candidates.Single(entry => entry.StoryletId == SlipAside);
        Assert.True(slip.Eligible, $"publicfacade.slip-aside refused: [{string.Join(",", slip.Failed)}]");
        Assert.DoesNotContain(slip.Failed, failure => failure.StartsWith("presence:", StringComparison.Ordinal));
        Assert.Equal(SlipAside, outcome.Result!.Storylet.Id);
        Assert.Equal("theme-act:dominant:public-facade", Assert.Single(outcome.Result.Ignition!.ActRecords).Label);

        // The concealed act is still refused here: the adjacent mode does not smuggle the tableau in.
        Assert.False(outcome.Report.Candidates.Single(entry => entry.StoryletId == UnderCover).Eligible);
    }

    [Fact]
    public void AStalledLiveTheme_JournalsWhichClausesKeptItsActsOffTheBeat()
    {
        // The facade is live and dominant, but the tableau cannot exist (no at-table, concealment 0) and the husband is
        // attentive, so both the cover clause and the unaware clause fail. The reservation line must name them.
        var outcome = Select(
            [Storylet(FacadeSpark), Storylet(UnderCover), Storylet(Ordinary)],
            FacadeLive(),
            clockMinute: 30,
            room: LivingRoom,
            gathered: true,
            husbandAttentiveness: 90m);
        var reservation = outcome.Result!.Ignition!.Reservation!;

        Assert.Equal(ThemeReservationDecision.Open, reservation.Decision);
        Assert.Equal("public-facade", reservation.Theme);
        Assert.Contains("fact:at-table", reservation.Ineligible);
        Assert.Contains("agent(husband).disposition.attentiveness", reservation.Ineligible);
        Assert.Contains("why=[", reservation.Summary(), StringComparison.Ordinal);
        Assert.Contains("fact:at-table", reservation.Summary(), StringComparison.Ordinal);
    }

    // ── fixtures ───────────────────────────────────────────────────────────────────────────────────────────────────

    private static ThemeState FacadeLive()
        => ThemeState.None with
        {
            Live = [new LiveTheme("public-facade", ThemeSlot.Dominant, "scene-transforming", 1, "ignited", 1)],
        };

    /// <summary>
    /// One selection run over the REAL party scenario's places (which carry the surface affordances) and the real pack's
    /// storylets. The cast is the measured one: an uninhibited wife, an oblivious (or attentive) husband.
    /// </summary>
    private static SelectionOutcome Select(
        IReadOnlyList<StoryletEntry> storylets,
        ThemeState themes,
        int clockMinute,
        string room,
        bool gathered,
        bool atTable = false,
        decimal husbandAttentiveness = 10m,
        string? husbandRoom = null)
        => Select(PartySetup(), storylets, themes, clockMinute, room, gathered, atTable, husbandAttentiveness, husbandRoom);

    private static SelectionOutcome Select(
        ScenarioSetup setup,
        IReadOnlyList<StoryletEntry> storylets,
        ThemeState themes,
        int clockMinute,
        string room,
        bool gathered,
        bool atTable = false,
        decimal husbandAttentiveness = 10m,
        string? husbandRoom = null)
    {
        var privacy = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var place in setup.Locations)
        {
            privacy[place.Id] = place.Privacy;
        }

        var husbandAt = husbandRoom ?? room;
        var agents = new List<AgentRuntime>
        {
            Located(
                DramaFixtures.Agent(Wife, "wife", arousal: 60m, location: room),
                ("affect.thrill", 60m),
                ("affect.confidence", 50m),
                ("disposition.exhibitionism", 60m),
                ("disposition.receptivity", 50m),
                ("disposition.boundaryFirmness", 40m),
                ("disposition.riskTolerance", 50m),
                ("need.novelty", 50m),
                ("need.intimacy", 50m)),
            Located(
                DramaFixtures.Agent(Other, "other", location: room),
                ("affect.arousal", 50m),
                ("affect.thrill", 40m),
                ("drive.pursuit", 60m),
                ("need.intimacy", 50m)),
            Located(
                DramaFixtures.Agent(Husband, "husband", location: husbandAt),
                ("disposition.attentiveness", husbandAttentiveness),
                ("disposition.compersion", 40m),
                ("disposition.humiliation", 30m),
                ("affect.tension", 10m)),
        };
        var dyad = new DyadRuntime(
            Wife,
            Other,
            null,
            new SortedDictionary<string, decimal>(StringComparer.Ordinal)
            {
                ["trust"] = 40m,
                ["attraction"] = 60m,
                ["concealment"] = 0m,
                ["opportunity"] = 50m,
            });

        var facts = new List<Fact>();
        if (gathered)
        {
            facts.Add(DramaFixtures.MakeFact(
                "gathered-1", "gathered", clockMinute: clockMinute, ("a", Wife), ("b", Other), ("c", Husband)));
        }

        if (atTable)
        {
            facts.Add(DramaFixtures.MakeFact(
                "at-table-1", "at-table", clockMinute: clockMinute, ("a", Wife), ("b", Other), ("c", Husband)));
        }

        foreach (var theme in themes.Live)
        {
            facts.Add(DramaFixtures.MakeFact(
                "ignited-" + theme.Theme,
                "theme-ignited",
                clockMinute: clockMinute,
                ("theme", theme.Theme),
                ("slot", "dominant"),
                ("class", theme.ThemeClass),
                ("step", (decimal)theme.IgnitedStep)));
        }

        var state = DramaFixtures.State(agents: agents, dyads: [dyad], facts: facts, clockMinute: clockMinute, stepIndex: 3);
        var view = DramaFixtures.View(state, locationPrivacy: privacy);
        var intentions = IntentionCalculator.Compute(agents, storylets, view);

        return StoryletSelector.TrySelect(new SelectionRequest(
            storylets,
            agents,
            intentions,
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            Array.Empty<BoundaryRuleEntry>(),
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            null,
            3,
            42UL,
            0,
            0,
            setup.Locations,
            new SceneSelectionContext(IsOpen: false, PairTogether: false, GapActive: false),
            Affair: null,
            Themes: themes));
    }

    private static AgentRuntime Located(AgentRuntime agent, params (string Path, decimal Value)[] dimensions)
    {
        var dims = new SortedDictionary<string, decimal>(agent.Dims, StringComparer.Ordinal);
        foreach (var (path, value) in dimensions)
        {
            dims[path] = value;
        }

        return agent with { Dims = dims };
    }

    private static ScenarioSetup PartySetup()
    {
        var path = Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "ScenarioSetup", PartyScenario + ".md");
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
        return (ScenarioSetup)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    private static StoryletEntry Storylet(string id)
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "content", "drama", "Storylet", id + ".md")));
        var payload = PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
        return new StoryletEntry(entry.EntryId, 1, (Storylet)payload);
    }
}
