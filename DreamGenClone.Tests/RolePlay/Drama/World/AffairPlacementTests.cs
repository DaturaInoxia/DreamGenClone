using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama;

namespace DreamGenClone.Tests.RolePlay.Drama.World;

/// <summary>
/// 2026-11-21, defect 1: the escalation's private relocation must rank a place by SUITABILITY FOR THE AFFAIR, not by
/// privacy alone. The measured default night took the pair into the guest room (the room the wife and her husband were
/// staying in) although the scenario authors the Den (the other man's overnight room, 80) and three private bunkies (85).
/// These tests pin the authored ownership of both shipped scenarios, the scoring table, and the same-state before/after
/// proof that the destination changes.
/// </summary>
public sealed class AffairPlacementTests
{
    private const string PartySetupId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const string CampgroundSetupId = "135a9237-bcc1-45ee-afa1-ff2f14c49e50";

    // ── the authored ownership ───────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Every shipped place declares whose room it is. The two scenarios author their places deliberately: the marriage
    /// beds are <c>husband-wife</c>, the other man's own rooms are <c>other</c>, the communal rooms are <c>shared</c>,
    /// and the unowned private places (the bunkies, the trail shelter, the shed) are <c>none</c>.
    /// </summary>
    [Fact]
    public void BothShippedScenarios_AuthorEveryPlaceOwner()
    {
        var party = LoadSetup(PartySetupId);
        Assert.Equal("husband-wife", OwnerOf(party, "guest-room"));
        Assert.Equal("other", OwnerOf(party, "den"));
        Assert.Equal("none", OwnerOf(party, "bunkies"));
        Assert.Equal("shared", OwnerOf(party, "garden"));
        Assert.Equal("shared", OwnerOf(party, "hot-tub"));
        Assert.Equal("shared", OwnerOf(party, "hallway"));

        var campground = LoadSetup(CampgroundSetupId);
        Assert.Equal("husband-wife", OwnerOf(campground, "trailer-home"));
        Assert.Equal("other", OwnerOf(campground, "trailer-other"));
        Assert.Equal("none", OwnerOf(campground, "hiking-shelter"));
        Assert.Equal("none", OwnerOf(campground, "shed"));
        Assert.Equal("shared", OwnerOf(campground, "bathhouse"));
        Assert.Equal("shared", OwnerOf(campground, "showers"));

        // Every place in both scenarios carries a known owner: the validator's load is the same rule, but this pins the
        // authored values rather than only "not absent".
        foreach (var setup in new[] { party, campground })
        {
            foreach (var place in setup.Locations)
            {
                Assert.True(
                    AffairPlacement.TryParseOwner(place.OwnerRole, out _),
                    $"{place.Id} has ownerRole '{place.OwnerRole}'");
            }
        }
    }

    /// <summary>An absent owner is a load error naming the field, never a defaulted room.</summary>
    [Fact]
    public void Validator_RejectsAPlaceWithNoOwner()
    {
        var json = LoadSetupJson(PartySetupId);
        var mangled = System.Text.RegularExpressions.Regex.Replace(
            json,
            ",\"ownerRole\":\"[a-z-]+\"",
            string.Empty);
        Assert.NotEqual(json, mangled);

        var error = Assert.Throws<DramaConfigurationException>(
            () => PayloadSchemaValidator.Validate(CatalogKinds.ScenarioSetup, PartySetupId, mangled));

        Assert.Contains("ownerRole", error.Message, StringComparison.Ordinal);
    }

    // ── the scoring table ───────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// The four states the operator named, scored against the REAL Party pack, and the destination each one produces on
    /// the same origin (the guest room, the room the reported night ended up in).
    /// </summary>
    [Fact]
    public void TheScoringTable_ProducesTheFourOperatorDestinations()
    {
        var party = LoadSetup(PartySetupId);
        var map = LocationMap.From(party.Locations);

        // (i) the reported night: the pair are in the guest room, the husband is in the hall (one declared step from it),
        // she is not reckless. The marriage bed scores 75-25=50, below the private edge, so the affair leaves it for his
        // own room (80+18=98). This is the same state that the old `private-if-needed` policy kept in the guest room.
        var reported = new AffairContext(
            HasHusband: true,
            HusbandLocationId: "hallway",
            Window: OpportunityBand.Long,
            Traffic: TrafficBand.None,
            WifeArousal: 100m,
            WifeThrill: 40m,
            WifeDominance: 0m,
            WifeBoundaryFirmness: 5m);
        var reportScore = AffairPlacement.Score(Place(party, "guest-room"), reported, map);
        Assert.Equal(50, reportScore.Score);
        Assert.True(reportScore.MaritalRisk);
        Assert.Equal("guest-room", ScenePlacement.TryResolve(
            Ladder(), Bindings(), Agents("guest-room", "guest-room", "hallway"), map, "ladder.1d"));
        Assert.Equal("den", ScenePlacement.TryResolve(
            Ladder(),
            Bindings(),
            Agents("guest-room", "guest-room", "hallway"),
            map,
            "ladder.1d",
            affair: AffairPlacement.ForBeat(reported, Bindings())));

        // (ii) a threesome: the husband is one of THIS beat's roles (an invited participant), so the marriage bed is the
        // deliberate choice and may outscore the den: 75+28=103 > 98.
        Assert.True(
            AffairPlacement.Score(Place(party, "guest-room"), reported with { HusbandIsParticipant = true }, map).Score
            > AffairPlacement.Score(Place(party, "den"), reported, map).Score);

        // (iii) the husband is away: the house is hers, and the marriage bed is deliberate: 75+25=100 > 98.
        var away = reported with { HusbandLocationId = null };
        Assert.Equal(100, AffairPlacement.Score(Place(party, "guest-room"), away, map).Score);

        // (iv) the husband is upstairs and nearby, with a brief window: the marriage bed is a bad choice (50), the den is
        // the destination.
        var brief = reported with { Window = OpportunityBand.Brief, Traffic = TrafficBand.High };
        Assert.Equal(50, AffairPlacement.Score(Place(party, "guest-room"), brief, map).Score);
        Assert.Equal("den", ScenePlacement.TryResolve(
            Ladder(),
            Bindings(),
            Agents("guest-room", "guest-room", "hallway"),
            map,
            "ladder.1d",
            affair: AffairPlacement.ForBeat(brief, Bindings())));
    }

    /// <summary>
    /// The owner bonuses themselves, in isolation: his own room beats a neutral place, which beats a communal one, at
    /// equal privacy. That is the ranking the operator asked for ("prefer the other man's own room or a neutral/private
    /// place, then privacy").
    /// </summary>
    [Fact]
    public void Owner_RanksOtherAboveNeutralAboveShared()
    {
        var map = LocationMap.From(
        [
            new LocationDefinition("his", "His room", null, 80m, [], "His.", OwnerRole: "other"),
            new LocationDefinition("neutral", "Bunkie", null, 80m, [], "Neutral.", OwnerRole: "none"),
            new LocationDefinition("shared", "Hot tub", null, 80m, [], "Shared.", OwnerRole: "shared"),
        ]);
        var context = new AffairContext();

        Assert.Equal(98, AffairPlacement.Score(map.Require("his", "test"), context, map).Score);
        Assert.Equal(90, AffairPlacement.Score(map.Require("neutral", "test"), context, map).Score);
        Assert.Equal(80, AffairPlacement.Score(map.Require("shared", "test"), context, map).Score);
        Assert.True(
            AffairPlacement.Score(map.Require("his", "test"), context, map).Score
            > AffairPlacement.Score(map.Require("neutral", "test"), context, map).Score);
    }

    /// <summary>
    /// The reckless override: a wife escalated enough to be reckless may take her lover to the marriage bed while her
    /// husband is one door away (75+28=103), and the destination carries the door/risk reading. A calm wife cannot.
    /// </summary>
    [Fact]
    public void RecklessWife_MayChooseTheMarriageBed_WithTheDoorRisk()
    {
        var party = LoadSetup(PartySetupId);
        var map = LocationMap.From(party.Locations);
        var reckless = new AffairContext(
            HasHusband: true,
            HusbandLocationId: "hallway",
            Window: OpportunityBand.Long,
            Traffic: TrafficBand.None,
            WifeArousal: 85m,
            WifeThrill: 80m,
            WifeDominance: 70m,
            WifeBoundaryFirmness: 40m);
        var score = AffairPlacement.Score(Place(party, "guest-room"), reckless, map);

        Assert.Equal(103, score.Score);
        Assert.True(score.MaritalRisk);
        Assert.Contains(score.Reasons, reason => reason.Contains("reckless", StringComparison.Ordinal));
        Assert.Equal("guest-room", ScenePlacement.TryResolve(
            Ladder(),
            Bindings(),
            Agents("guest-room", "guest-room", "hallway"),
            map,
            "ladder.1d",
            affair: AffairPlacement.ForBeat(reckless, Bindings())));
    }

    /// <summary>
    /// The marital room is never EXCLUDED: when the scenario declares no better place, it is still the destination (the
    /// operator's "not a prohibition, a ranking"). Here the only two places are the guest room and the hallway.
    /// </summary>
    [Fact]
    public void MaritalRoom_IsNotExcluded_WhenNoBetterPlaceExists()
    {
        var map = LocationMap.From(
        [
            new LocationDefinition("guest-room", "Guest room", null, 75m, ["hallway"], "Their room.", OwnerRole: "husband-wife"),
            new LocationDefinition("hallway", "Hallway", null, 10m, ["guest-room"], "The hall.", OwnerRole: "shared"),
        ]);
        var context = new AffairContext(HasHusband: true, HusbandLocationId: "hallway");

        Assert.Equal("guest-room", AffairPlacement.Choose(map, "hallway", context, "test").LocationId);
        Assert.Equal("guest-room", ScenePlacement.TryResolve(
            DramaFixtures.MakeStorylet(
                "test.only",
                roles: [DramaFixtures.Role("wife", order: 0), DramaFixtures.Role("other", order: 1)],
                preconditions: "true",
                relocation: StoryletRelocations.PrivateIfNeeded).Payload,
            Bindings(),
            Agents("hallway", "hallway", "hallway"),
            map,
            "test.only",
            affair: AffairPlacement.ForBeat(context, Bindings())));
    }

    // ── helpers ─────────────────────────────────────────────────────────────────────────────────────────────────────

    private static ScenarioSetup LoadSetup(string id)
    {
        var payload = PayloadSchemaValidator.Validate(
            CatalogKinds.ScenarioSetup,
            id,
            LoadSetupJson(id));
        return Assert.IsType<ScenarioSetup>(payload);
    }

    private static string LoadSetupJson(string id)
    {
        var path = Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "ScenarioSetup", id + ".md");
        return ContentPackFormat.ReadEntry(File.ReadAllText(path)).PayloadJson;
    }

    private static string? OwnerOf(ScenarioSetup setup, string locationId)
        => setup.Locations.Single(location => string.Equals(location.Id, locationId, StringComparison.Ordinal)).OwnerRole;

    private static LocationDefinition Place(ScenarioSetup setup, string id)
        => setup.Locations.Single(location => string.Equals(location.Id, id, StringComparison.Ordinal));

    private static Storylet Ladder()
        => new(
            Initiator: new StoryletInitiator("wife", null),
            Intention: new StoryletIntention("agent(wife).need.intimacy > 0", "agent(wife).need.intimacy"),
            Roles:
            [
                new StoryletRole("wife", "true", true, 0),
                new StoryletRole("other", "true", true, 1),
            ],
            Preconditions: "present(wife) and present(other)",
            Interest: "10",
            Tags: ["ladder"],
            Checks: [],
            Effects: [],
            Contract: new StoryletContract([], [], "stop", [], null),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(15, 40),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(2, 4),
            Cooldown: new StoryletCooldown(null, 0, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null,
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true);

    private static IReadOnlyDictionary<string, string> Bindings()
        => new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["wife"] = "becky",
            ["other"] = "dean",
        };

    private static IReadOnlyList<AgentRuntime> Agents(string wifeAt, string otherAt, string husbandAt)
    {
        var wife = DramaFixtures.Agent("becky", "wife", location: wifeAt);
        var other = DramaFixtures.Agent("dean", "other", location: otherAt);
        var husband = DramaFixtures.Agent("ken", "husband", location: husbandAt);
        return [wife, other, husband];
    }
}
