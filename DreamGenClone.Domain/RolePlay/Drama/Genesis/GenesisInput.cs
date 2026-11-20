using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Genesis;

/// <summary>
/// The pure input of B-193 8.1 steps 1-5: the resolved scenario setup, every catalog entry genesis reads, the
/// pinned catalog versions, the session seed, and the session settings. <see cref="BoundRoleIds"/> is the set of
/// roles bound by the scenario's storylets and arc recognizers (the GEN-002 check); the Web layer computes it from
/// those catalog entries exactly as <c>CatalogValidator</c> does for V-013.
/// </summary>
public sealed record GenesisInput(
    string SessionId,
    string ScenarioId,
    int SetupVersion,
    SortedDictionary<string, SortedDictionary<string, int>> PinnedCatalog,
    long SeedValue,
    GenesisSeedMode Mode,
    ScenarioSetup Setup,
    SessionSettings Session,
    SortedDictionary<string, CharacterDefinition> Characters,
    SortedDictionary<string, CharacterPreset> Presets,
    SortedDictionary<string, OriginType> OriginTypes,
    SortedDictionary<string, GenesisRule> GenesisRules,
    SortedDictionary<string, CompatibilityRule> CompatibilityRules,
    SortedDictionary<string, FactType> FactTypes,
    SortedDictionary<string, RoleDefinition> Roles,
    SortedDictionary<string, ReasonDefinition> Reasons,
    EngineSettings Engine,
    IReadOnlyList<string> BoundRoleIds);

/// <summary>
/// B-193 3.1 / DATA-MODEL 5.1: the agent dimensions genesis must seed. <c>need.*</c> and <c>affect.*</c> are
/// computed by <c>NeedSeedRule</c> / <c>AffectSeedRule</c> entries, not sampled from a preset; the rest are supplied
/// by the selected presets. The list is deliberately the S2 subset only.
/// </summary>
public static class GenesisDimensions
{
    public static readonly IReadOnlyList<string> RequiredAgentDimensions = new[]
    {
        "need.attention", "need.intimacy", "need.sexual", "need.validation", "need.novelty",
        "disposition.warmth", "disposition.impulseControl", "disposition.assertiveness",
        "disposition.conscience", "disposition.guiltProneness", "disposition.discretion",
        "disposition.riskTolerance", "disposition.attentiveness", "disposition.perceptiveness",
        "disposition.jealousy", "disposition.compersion", "disposition.receptivity",
        "disposition.boundaryFirmness", "disposition.attachment", "disposition.sociability",
        "drive.pursuit", "drive.persistence", "sex.libido",
        // Appeal is the stable, other-directed half of attraction (10.1): a personality preset authors it, and the
        // directional derivation reads it as the target of every dyad.
        "appeal",
        "affect.arousal", "affect.guilt", "affect.thrill", "affect.tension", "affect.jealousy",
        "affect.intoxication", "affect.confidence",
    };

    /// <summary>The nine directed dyad dimensions of B-193 3.2.</summary>
    public static readonly IReadOnlyList<string> DirectedDyadDimensions = new[]
    {
        "trust", "closeness", "attraction", "resentment", "power", "commitment",
        "love", "respect", "rivalry",
    };

    /// <summary>The four symmetric dyad dimensions of B-193 3.2 (stored under the ordinal-sorted pair key).</summary>
    public static readonly IReadOnlyList<string> SymmetricDyadDimensions = DimensionRegistry.SymmetricDyadDimensions;

    public static bool IsAgentDimension(string path)
        => RequiredAgentDimensions.Contains(path, StringComparer.Ordinal);

    public static bool IsDirectedDyadDimension(string dimension)
        => DirectedDyadDimensions.Contains(dimension, StringComparer.Ordinal);

    public static bool IsSymmetricDyadDimension(string dimension)
        => DimensionRegistry.IsSymmetricDyadDimension(dimension);
}

/// <summary>B-193 6.1: the display bands of the click matrix. They are never read by selection.</summary>
public enum ClickBand
{
    Low,
    Mid,
    High,
}

/// <summary>B-193 6.1: the click matrix bands (Low 10-30, Mid 35-65, High 70-90).</summary>
public static class GenesisClickBands
{
    public const decimal MidFloor = 35m;
    public const decimal HighFloor = 70m;

    public static ClickBand Band(decimal attraction)
    {
        if (attraction >= HighFloor)
        {
            return ClickBand.High;
        }

        if (attraction >= MidFloor)
        {
            return ClickBand.Mid;
        }

        return ClickBand.Low;
    }
}

/// <summary>B-193 3.3: the four sex-life types (<c>intimacy.type</c>).</summary>
public static class GenesisIntimacyTypes
{
    public static readonly IReadOnlyList<string> All = new[]
    {
        "vanillaPlain", "routine", "deadBedroom", "activeRegular",
    };

    public static bool IsValid(string type) => All.Contains(type, StringComparer.Ordinal);
}

/// <summary>Small deterministic collection helpers shared by the genesis stages.</summary>
public static class GenesisCollections
{
    public static SortedDictionary<string, decimal> NewDecimalMap()
        => new(StringComparer.Ordinal);

    public static SortedDictionary<string, string> NewStringMap()
        => new(StringComparer.Ordinal);

    public static SortedDictionary<string, int> NewIntMap()
        => new(StringComparer.Ordinal);

    public static SortedDictionary<string, SortedDictionary<string, int>> NewVersionMap()
        => new(StringComparer.Ordinal);

    /// <summary>Ordinal comparison of two ids, used to key symmetric dyads and couples.</summary>
    public static int CompareIds(string left, string right)
        => string.CompareOrdinal(left, right);

    public static string OrderedKey(string a, string b)
        => CompareIds(a, b) <= 0 ? a + "|" + b : b + "|" + a;

    public static string DirectedKey(string a, string b)
        => a + "|" + b;
}
