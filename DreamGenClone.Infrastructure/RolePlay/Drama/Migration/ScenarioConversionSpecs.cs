using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// One cast binding for a scenario's Drama setup. <see cref="ExpectedLegacyRole"/> is the legacy
/// <c>CharacterRoleCatalog</c> name the scenario row must carry for this member: the definition's presets and voice
/// describe that role, so a row whose role no longer matches is a named conversion failure, never a silent remap.
/// A member whose <see cref="AgentId"/> is not a character of the scenario row is only legal for a background member,
/// which carries its authored name instead.
/// </summary>
internal sealed record ScenarioCastSpec(
    string AgentId,
    string CharacterDefinitionId,
    string ExpectedLegacyRole,
    bool Principal,
    string? BackgroundDisplayName);

/// <summary>One pair whose origin the scenario leaves open (genesis proposes it).</summary>
internal sealed record ScenarioPairSpec(string A, string B);

/// <summary>One couple and the marriage presets genesis may draw, plus any stated sex-life facts.</summary>
internal sealed record ScenarioCoupleSpec(
    string A,
    string B,
    IReadOnlyList<PresetOption> Marriage,
    CoupleStated? Stated);

/// <summary>
/// One location. When <see cref="Description"/> is null the label and description are read from the scenario row's
/// <c>Locations[]</c> entry with <see cref="LegacyLocationId"/>; when it is set the spec is the authored source (The
/// Party's prose). <see cref="LegacyLocationId"/> is the legacy id the opening and the production link resolve through
/// (a GUID where the row has one, the scenario row's own location id otherwise).
/// </summary>
internal sealed record ScenarioLocationSpec(
    string Id,
    string? Label,
    string LegacyLocationId,
    decimal Privacy,
    IReadOnlyList<string> Adjacent,
    string? Description);

/// <summary>Where one cast member is when the session opens.</summary>
internal sealed record ScenarioPresenceSpec(string AgentId, string LocationId);

/// <summary>One enabled tendency and its weight.</summary>
internal sealed record ScenarioTendencySpec(string TendencyId, decimal Weight);

/// <summary>
/// A scenario's premise as the conversion authors it (The Party, whose current setup predates the row-derived
/// premise). A null override means the converter reads plot, world and timeframe from the scenario row.
/// </summary>
internal sealed record ScenarioPremiseOverride(string Plot, string World, string TimeFrame);

/// <summary>
/// Everything the deterministic <c>ScenarioSetup</c> conversion knows that is not in the scenario row. The row remains
/// the source for the cast's own names and roles, the authored locations' prose, the opening, and the orientation; the
/// spec supplies the engine-facing bindings the row does not carry (engine roles, privacy, adjacency, presets,
/// tendencies, prologue aspects).
/// </summary>
internal sealed record ScenarioConversionSpec(
    string ScenarioId,
    string Title,
    string TimeframeId,
    string WritingStyleId,
    IReadOnlyList<ScenarioCastSpec> Cast,
    IReadOnlyList<ScenarioPairSpec> Pairs,
    IReadOnlyList<ScenarioCoupleSpec> Couples,
    IReadOnlyList<ScenarioLocationSpec> Locations,
    IReadOnlyList<ScenarioPresenceSpec> StartPresence,
    IReadOnlyList<string> OpeningStoryletIds,
    IReadOnlyList<ScenarioTendencySpec> Tendencies,
    IReadOnlyList<string> BoundaryRuleIds,
    ScenarioSessionDefaults SessionDefaults,
    IReadOnlyList<PrologueAspect> PrologueAspects,
    string Description,
    ScenarioPremiseOverride? Premise);

/// <summary>
/// The registered scenario conversions. Adding a scenario is a data addition here plus its character-definition
/// specs: the setup converter reads the scenario row and fails with a named diagnostic when the row, a principal
/// character, an authored location, or the opening is missing, so the pack can never carry a setup that points at a
/// person or place the scenario does not have.
/// </summary>
internal static class ScenarioConversionSpecs
{
    internal const string PartyScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    internal const string CampgroundScenarioId = "135a9237-bcc1-45ee-afa1-ff2f14c49e50";

    internal const string WifeRole = "wife";
    internal const string HusbandRole = "husband";
    internal const string OtherRole = "other";
    internal const string BackgroundRole = "background";

    // The Party's real character ids (scenario a3f6e87d). A setup cast member must name a character of its scenario,
    // so the three main-line agents use those ids. A background agent has no scenario character and keeps a readable id.
    private const string PartyBeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string PartyDeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string PartyKenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

    // Campground Intimacy's real character ids (scenario 135a9237).
    internal const string CampgroundBeckyAgent = "f58f959a-8050-4388-a219-99d2df3446a1";
    internal const string CampgroundKenAgent = "55ed2a0a-e77e-4d5c-aed1-e5aea5d75345";
    internal const string CampgroundDeanAgent = "faee1ec0-1cf3-459e-97d2-ad59717c41ba";

    internal static readonly ScenarioConversionSpec Party = new(
        PartyScenarioId,
        "The Party",
        "timeframe.the-party",
        "style.sultry",
        Cast:
        [
            new(PartyBeckyAgent, "char.becky", "Wife", Principal: true, BackgroundDisplayName: null),
            new(PartyDeanAgent, "char.dean", "OtherMan", Principal: true, BackgroundDisplayName: null),
            new(PartyKenAgent, "char.party-husband", "Husband", Principal: true, BackgroundDisplayName: null),
            new("host", "char.host", "Background Characters", Principal: false, BackgroundDisplayName: "Graham"),
            new("guest-1", "char.guest-1", "Background Characters", Principal: false, BackgroundDisplayName: "Priya"),
            new("guest-2", "char.guest-2", "Background Characters", Principal: false, BackgroundDisplayName: "Marcus"),
            new("guest-3", "char.guest-3", "Background Characters", Principal: false, BackgroundDisplayName: "Dana"),
        ],
        Pairs:
        [
            new(PartyBeckyAgent, PartyDeanAgent),
            new(PartyKenAgent, PartyDeanAgent),
        ],
        Couples:
        [
            new(
                PartyBeckyAgent,
                PartyKenAgent,
                [
                    new PresetOption("marriage.warm", 1m),
                    new PresetOption("marriage.routine", 1m),
                    new PresetOption("marriage.neglected", 1m),
                    new PresetOption("marriage.cold-war", 1m),
                    new PresetOption("marriage.status", 1m),
                    new PresetOption("marriage.recovering", 1m),
                ],
                Stated: null),
        ],
        Locations:
        [
            new("living-room", "Living room", "living-room", 20m, ["kitchen", "hallway", "garden"],
                "The party's centre: a long low room with a fireplace at one end and the good sofa angled at the other, "
                + "glass-topped tables pushed against the walls to make space. Lamps rather than overhead light, so the "
                + "corners go soft and the middle of the room is bright. You can hear the kitchen through the serving hatch "
                + "and the garden through the French doors, which stand open all evening. Everyone drifts through here; "
                + "conversations overlap and no one is ever quite alone."),
            new("kitchen", "Kitchen", "kitchen", 15m, ["living-room"],
                "Bright, tiled and working, with the party's evidence piled everywhere: bottles in ranks on the counter, "
                + "a sink of glasses nobody has washed, the good gin already gone. The extractor fan hums under the talk. "
                + "It is a room people come into for a reason and stay in to talk, and the serving hatch makes every word "
                + "carry into the living room next door."),
            new("game-room", "Game room", "game-room", 25m, ["living-room", "hallway"],
                "A billiard table under a low brass lamp against the wall, a dartboard, two deep armchairs, and a bar the "
                + "host has stocked too well. The lamp lays a bright ellipse over the green felt and leaves the rest of the "
                + "room in warm gloom. The cue rests in its rack and the windows are black. The door to the hallway does not "
                + "shut properly, and the click of balls carries."),
            new("guest-room", "Guest room", "guest-room", 75m, ["hallway"],
                "The room they are staying in: a low double bed with the covers already turned back, two overnight bags "
                + "open on the luggage rack, a chair by the window with clothes laid over it. The window sticks and has to "
                + "be pushed, and the latch has never quite held. The hallway light shows under the door, and though the "
                + "party is only a wall away it arrives as a hum rather than as words. The one room in the house whose door "
                + "you would close."),
            new("hot-tub", "Hot tub", "hot-tub", 85m, ["garden"],
                "Sunken into the decking at the far end of the garden, steam coming off it in slow ropes. The jets tick over "
                + "and the water smells faintly of the chemicals. Dark outside the circle of the tub itself, the house a lit "
                + "rectangle at the other end of the lawn. The most private place on the property, and the hardest to reach "
                + "without being seen leaving."),
            new("garden", "Garden", "garden", 90m, ["living-room", "hot-tub"],
                "Gravel, a lit path, a trellis that needs cutting back, and the cold coming up off the ground now the sun "
                + "has gone. A bench under the tree and the smoke of the firepit where someone gave up lighting it. The "
                + "music from the living room is thinner out here, and the nearest thing to a private conversation is the "
                + "corner by the trellis where the path light does not reach."),
            new("hallway", "Hallway", "hallway", 10m, ["living-room", "game-room", "guest-room"],
                "The spine of the house: narrow, carpeted, one lamp burning low at the far end, coats heaped on the newel "
                + "post. Every door on this floor opens off it, so it is where two people most often find themselves alone "
                + "for a moment without meaning to. It smells faintly of the garden coming in through the front door."),
        ],
        StartPresence:
        [
            new(PartyBeckyAgent, "guest-room"),
            new(PartyKenAgent, "guest-room"),
            new(PartyDeanAgent, "game-room"),
            new("host", "living-room"),
            new("guest-1", "living-room"),
            new("guest-2", "game-room"),
            new("guest-3", "living-room"),
        ],
        OpeningStoryletIds: ["world.arrival"],
        Tendencies:
        [
            new("tendency.brief-disappearance", 1m),
            new("tendency.public-facade", 1m),
            new("tendency.ntr-open-world", 1m),
            new("tendency.exhibitionism", 1m),
            new("tendency.public-discovery", 1m),
            new("tendency.public-facade-exhibition", 1m),
            new("tendency.threesome-exclusion", 1m),
            new("tendency.stag-vixen", 1m),
            new("tendency.wife-reawakening", 1m),
        ],
        BoundaryRuleIds: [],
        SessionDefaults: new ScenarioSessionDefaults(IntensityFloor: 1, IntensityCeiling: 5),
        PrologueAspects:
        [
            new(
                "arrival",
                "The arrival: the couple has just reached the party house and is upstairs in the guest room putting their "
                + "things away, while guests are still arriving and the party has not started."),
            new(
                "situation",
                "The situation they are in now: they are staying the night, it is still early, and they are preparing to go "
                + "downstairs and join the party."),
            new(
                "relationship",
                "The state of the marriage as it currently is: a settled, long-established couple with a sex life that "
                + "matches their stats, comfortable with each other rather than reconnecting."),
            new(
                "wants",
                "What each of them wants from the night: the husband's and the wife's own desires for the evening, grounded "
                + "in their profiles and their current state."),
        ],
        Description:
            "The Party's Drama setup: seven cast members, two open-origin pairs, one marriage on the six presets, the "
            + "party locations and start presence, nine legacy tendencies at equal weight, the authored 'Arrival' opening, "
            + "its four declared prologue aspects, and the plot goals and conflicts as orientation (never as outcomes). "
            + "Every session opens with the prologue derived from this setup and that opening.",
        Premise: new ScenarioPremiseOverride(
            Plot: "Wife and Husband are at a small party of friends and co-workers. They are staying the night in one of "
                + "the guest rooms.",
            World: "The story takes place at a house party, with areas in the house and on the property providing "
                + "distinct places for the characters to move between.",
            TimeFrame: "Over a single day: early evening, night, overnight, and into the next morning."));

    internal static readonly ScenarioConversionSpec Campground = new(
        CampgroundScenarioId,
        "Campground Intimacy",
        "timeframe.campground",
        "style.sultry",
        Cast:
        [
            new(CampgroundBeckyAgent, "char.campground-becky", "Wife", Principal: true, BackgroundDisplayName: null),
            new(CampgroundKenAgent, "char.campground-ken", "Husband", Principal: true, BackgroundDisplayName: null),
            new(CampgroundDeanAgent, "char.campground-dean", "OtherMan", Principal: true, BackgroundDisplayName: null),
            new("park-host", "char.campground-host", "Background Characters", Principal: false, BackgroundDisplayName: "Marnie"),
            new("park-neighbor", "char.campground-neighbor", "Background Characters", Principal: false, BackgroundDisplayName: "Ron"),
        ],
        Pairs:
        [
            new(CampgroundBeckyAgent, CampgroundDeanAgent),
            new(CampgroundKenAgent, CampgroundDeanAgent),
        ],
        Couples:
        [
            new(
                CampgroundBeckyAgent,
                CampgroundKenAgent,
                [
                    // The scenario states a dead bedroom: only the presets that permit that sex life may be drawn.
                    new PresetOption("marriage.neglected", 3m),
                    new PresetOption("marriage.cold-war", 1m),
                ],
                // "Sex only a few times a year" and "never truly been satisfied" are the scenario's stated facts; they
                // override the drawn preset's frequency and sex-life type (GEN-007).
                new CoupleStated("deadBedroom", 12m)),
        ],
        Locations:
        [
            // The descriptions are the scenario row's own prose, read by legacyLocationId; only the engine-facing
            // privacy and adjacency are authored here. The trailer pair face each other across open grass, so each is
            // adjacent to the other and to the park's shared places.
            new("hiking-shelter", null, "474f618a-b2b5-4d03-9adc-086fb87b9221", 88m,
                ["bathhouse", "beach", "trailer-home"], null),
            new("trailer-home", null, "c93ac681-3530-4216-a5de-f04546cb5a28", 90m,
                ["trailer-other", "showers", "fire-pit", "shed", "activity-area"], null),
            new("trailer-other", null, "5d7e2ecb-c6d3-4e07-84e7-ef9871973e53", 90m,
                ["trailer-home", "showers", "fire-pit", "shed", "activity-area"], null),
            new("bathhouse", null, "0009064f-4678-47e3-be9c-57354398685f", 92m,
                ["trailer-home", "hiking-shelter"], null),
            new("showers", null, "47a84ff1-1dc9-460e-a536-114afb0eac74", 75m,
                ["trailer-home", "trailer-other", "activity-area", "fire-pit"], null),
            new("beach", null, "f62ef93dba6b7d550f80cb50af99691a", 30m,
                ["trailer-home", "hiking-shelter", "activity-area"], null),
            new("shed", null, "f2895a25a3d890d6cb03381a3908385b", 70m,
                ["trailer-home", "trailer-other", "activity-area"], null),
            new("fire-pit", null, "d17ebfb57bffa2233b91b0403331a367", 10m,
                ["showers", "activity-area", "trailer-home"], null),
            new("activity-area", null, "839dfcb797c0f798776df658dd77f088", 10m,
                ["showers", "fire-pit", "beach", "trailer-home"], null),
        ],
        StartPresence:
        [
            new(CampgroundBeckyAgent, "trailer-home"),
            new(CampgroundKenAgent, "trailer-home"),
            new(CampgroundDeanAgent, "trailer-other"),
            new("park-host", "fire-pit"),
            new("park-neighbor", "activity-area"),
        ],
        OpeningStoryletIds: ["world.arrival"],
        Tendencies:
        [
            new("tendency.brief-disappearance", 1m),
            new("tendency.public-facade", 1m),
            new("tendency.ntr-open-world", 1m),
            new("tendency.exhibitionism", 1m),
            new("tendency.public-discovery", 1m),
            new("tendency.public-facade-exhibition", 1m),
            new("tendency.threesome-exclusion", 1m),
            new("tendency.stag-vixen", 1m),
            new("tendency.wife-reawakening", 1m),
        ],
        BoundaryRuleIds: [],
        SessionDefaults: new ScenarioSessionDefaults(IntensityFloor: 1, IntensityCeiling: 5),
        PrologueAspects:
        [
            new(
                "stay",
                "They are several days into a stay of at least two weeks at the trailer, with at least another week "
                + "stretching ahead of them."),
            new(
                "heat",
                "The midsummer heat is the weather of the place: thick, still air, the trailer's window unit rattling, "
                + "the pines holding the warmth after dark."),
            new(
                "relationship",
                "The state of the marriage as it is now: a settled, long-established couple whose physical life is routine "
                + "and rare, Ken content and complacent, Becky quietly unsatisfied and second-guessing herself."),
            new(
                "days",
                "The lazy rhythm of their days: late mornings with coffee, afternoons out of the sun, long warm evenings "
                + "and nights that do not cool down."),
        ],
        Description:
            "Campground Intimacy's Drama setup: five cast members (the wife, the husband, the other man, and two park "
            + "neighbours), two open-origin pairs, one marriage on the two presets that permit the scenario's stated dead "
            + "bedroom, the nine authored campground locations (their prose carried from the scenario) with privacy and "
            + "adjacency, the start presence, nine legacy tendencies at equal weight, the authored midsummer opening and its "
            + "four declared prologue aspects, and the plot goals and conflicts as orientation (never as outcomes).",
        Premise: null);

    internal static IReadOnlyList<ScenarioConversionSpec> All => [Party, Campground];

    internal static ScenarioConversionSpec Require(string scenarioId)
    {
        foreach (var spec in All)
        {
            if (string.Equals(spec.ScenarioId, scenarioId, StringComparison.Ordinal))
            {
                return spec;
            }
        }

        throw new DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException(
            "DRAMA-CFG-002",
            $"ScenarioSetup: no scenario conversion is registered for scenario '{scenarioId}'.");
    }
}
