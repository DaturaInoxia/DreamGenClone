using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-5 (G): the Party's <c>ScenarioSetup</c> (CONTENT-S2 section 2), the one active setup in the scenario's scope. It
/// binds the cast to their character definitions, leaves the two pair origins open for genesis, fixes the marriage to the
/// six preset options, names the party locations and start presence, opens with <c>world.arrival</c>, and carries the
/// three tendencies at equal weight and the global boundary set.
/// </summary>
public static class ScenarioSetupConverter
{
    // The Party scenario this pack belongs to (CONTENT-S2 section 2).
    internal const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    private const string Wife = "wife";
    private const string HusbandRole = "husband";
    private const string Other = "other";

    // The scenario's real character ids (The Party, scenario a3f6e87d). A setup cast member must name a character of
    // its scenario, so the three main-line agents use those ids. A background agent has no scenario character and keeps
    // a readable id.
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

    private static readonly IReadOnlyList<CastMember> Cast =
    [
        Member(BeckyAgent, "Becky", "char.becky", Wife, CastControl.Engine, principal: true),
        Member(DeanAgent, "Dean", "char.dean", Other, CastControl.Engine, principal: true),
        Member(KenAgent, "Ken", "char.party-husband", HusbandRole, CastControl.Engine, principal: true),
        Member("host", "Graham", "char.host", "background", CastControl.Engine, principal: false),
        Member("guest-1", "Priya", "char.guest-1", "background", CastControl.Engine, principal: false),
        Member("guest-2", "Marcus", "char.guest-2", "background", CastControl.Engine, principal: false),
        Member("guest-3", "Dana", "char.guest-3", "background", CastControl.Engine, principal: false),
    ];

    private static readonly IReadOnlyList<LocationDefinition> Locations =
    [
        new("living-room", "Living room", "living-room", 20m, ["kitchen", "hallway", "garden"]),
        new("kitchen", "Kitchen", "kitchen", 15m, ["living-room"]),
        new("game-room", "Game room", "game-room", 25m, ["living-room", "hallway"]),
        new("guest-room", "Guest room", "guest-room", 75m, ["hallway"]),
        new("hot-tub", "Hot tub", "hot-tub", 85m, ["garden"]),
        new("garden", "Garden", "garden", 90m, ["living-room", "hot-tub"]),
        new("hallway", "Hallway", "hallway", 10m, ["living-room", "game-room", "guest-room"]),
    ];

    private static readonly IReadOnlyList<Presence> StartPresence =
    [
        new(BeckyAgent, "guest-room"),
        new(KenAgent, "guest-room"),
        new(DeanAgent, "game-room"),
        new("host", "living-room"),
        new("guest-1", "living-room"),
        new("guest-2", "game-room"),
        new("guest-3", "living-room"),
    ];

    private static readonly IReadOnlyList<string> BoundaryRuleIds = ["boundary.no-same-sex"];

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();

        var payload = new ScenarioSetup(
            TimeframeId: "timeframe.the-party",
            WritingStyleId: "style.sultry",
            Cast: Cast,
            Pairs:
            [
                new PairDefinition(BeckyAgent, DeanAgent, null, []),
                new PairDefinition(KenAgent, DeanAgent, null, []),
            ],
            Couples:
            [
                new CoupleDefinition(
                    BeckyAgent,
                    KenAgent,
                    new PresetOptions(
                    [
                        new PresetOption("marriage.warm", 1m),
                        new PresetOption("marriage.routine", 1m),
                        new PresetOption("marriage.neglected", 1m),
                        new PresetOption("marriage.cold-war", 1m),
                        new PresetOption("marriage.status", 1m),
                        new PresetOption("marriage.recovering", 1m),
                    ]),
                    null),
            ],
            Arrangement: null,
            Locations: Locations,
            StartPresence: StartPresence,
            OpeningStoryletIds: ["world.arrival"],
            Tendencies:
            [
                new TendencyWeight("tendency.brief-disappearance", 1m),
                new TendencyWeight("tendency.public-facade", 1m),
                new TendencyWeight("tendency.ntr-open-world", 1m),
            ],
            BoundaryRuleIds: BoundaryRuleIds,
            SessionDefaults: new ScenarioSessionDefaults(IntensityFloor: 1, IntensityCeiling: 5));

        var entry = new ContentPackEntry(
            CatalogKinds.ScenarioSetup,
            ScenarioId,
            "Scenario:" + ScenarioId,
            "The Party",
            "The Party's Drama setup: seven cast members, two open-origin pairs, one marriage on the six presets, the "
            + "party locations and start presence, opening with world.arrival, three tendencies at equal weight.",
            MigrationCommon.Source(new SourceItem("generated", "CONTENT-S2.md", "section 2 The Party")),
            MigrationCommon.Serialize(payload));

        return [entry];
    }

    private static CastMember Member(string agentId, string displayName, string characterDefinitionId, string role, CastControl control, bool principal)
        => new(agentId, displayName, characterDefinitionId, role, control, principal, []);
}
