using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using Range = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Range;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>
/// Crafted B-193 genesis inputs for the domain, client, and service tests. The Party-like setup has four cast members
/// (wife, husband, other man, background host), one intimate pair, one marriage, the 13 seed rules, and one click rule.
/// Tests replace single pieces to craft a diagnostic.
/// </summary>
internal static class GenesisTestData
{
    public const string ScenarioId = "sc-party";
    public const string Becky = "becky";
    public const string Ken = "ken";
    public const string Dean = "dean";
    public const string Host = "host";

    public const string WifePreset = "wife.devoted";
    public const string HusbandPreset = "husband.caring";
    public const string OtherManPreset = "om.charmer";
    public const string BackgroundPreset = "bg.host";
    public const string SexualSelfPreset = "sexself.balanced";
    public const string MarriagePreset = "marriage.routine";
    public const string OriginPreset = "origin.husband-best-friend";

    public static EngineSettings Engine(decimal clickSpread = 10m)
        => new(
            1,
            0,
            3,
            0.5m,
            clickSpread,
            1,
            new SectionBudgets(1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 4000),
            new ChannelFormat("[public]", "[covert]", "[private]"),
            [new ModelSeed("DramaGenesis", 0.4m, 0.9m, 2000, "none")],
            new AutoPlay(10),
            new SessionDefaults(0.5m, 1m, 1, 5, GenesisMode.Review),
            CloseExtraction: false, Commitments: CommitmentFixtures.Settings,
            // The exposureRisk block is required authored data (the Display-Exposure slice): a fixture engine that
            // runs the validator carries the pack's own starting values, not a code default.
            ExposureRisk: new ExposureRiskSettings(
                WifeWillingness: new ExposureWillingnessSettings(
                    Weights: new SortedDictionary<string, decimal>(StringComparer.Ordinal)
                    {
                        ["disposition.exhibitionism"] = 25m,
                        ["sex.libido"] = 20m,
                        ["affect.arousal"] = 20m,
                        ["affect.thrill"] = 15m,
                        ["disposition.receptivity"] = 10m,
                        ["disposition.boundaryFirmness"] = -10m,
                    },
                    TierThresholds: new ExposureTierThresholds(Freed: 20m, Bare: 45m, Undressed: 70m)),
                StateBonus: new ExposureStateBonusSettings(
                    MaxTiers: 1,
                    Threshold: 65m,
                    Weights: new SortedDictionary<string, decimal>(StringComparer.Ordinal)
                    {
                        ["affect.arousal"] = 40m,
                        ["affect.thrill"] = 35m,
                        ["need.climax"] = 25m,
                    }),
                HusbandCaution: new ExposureHusbandCautionSettings(
                    WatchfulFloor: 40m,
                    NearWatchfulCap: 2,
                    NearObliviousCap: 3,
                    BelievedFarCap: 3,
                    UnknownCap: 2),
                OtherMan: new ExposureOtherManSettings(
                    Weights: new SortedDictionary<string, decimal>(StringComparer.Ordinal)
                    {
                        ["disposition.assertiveness"] = 15m,
                        ["drive.pursuit"] = 15m,
                        ["disposition.discretion"] = -15m,
                    },
                    MaxTierDelta: 1),
                HardCeilings: new ExposureHardCeilingsSettings(
                    VisibleBystanderCap: 0,
                    WalkInUnlockedCap: 0,
                    HighTrafficCap: 3,
                    NearbyPeopleCap: 3,
                    MaxCoverDiscoverRisk: 60m)),
            AdvanceResponse: DramaFixtures.AdvanceResponsePolicy(),
            Finish: DramaFixtures.FinishPolicy(),
            Encounter: DramaFixtures.EncounterConfiguration(),
            Director: DramaFixtures.DirectorPolicy(),
            ClaimModes: DramaFixtures.ClaimModePolicy(),
            DisplayRisk: DramaFixtures.DisplayRiskPolicy(),
            Placement: DramaFixtures.PlacementPolicy(),
            PostEncounter: DramaFixtures.PostEncounterPolicy(),
            PrivateTarget: DramaFixtures.PrivateTargetPolicy(),
            Awareness: DramaFixtures.AwarenessPolicy(),
            HusbandWitness: DramaFixtures.HusbandWitnessPolicy(),
            HusbandResponse: DramaFixtures.HusbandResponsePolicy(),
            HusbandInterrupt: DramaFixtures.HusbandInterruptPolicy(),
            Routes: DramaFixtures.RoutePolicy());

    public static SessionSettings Settings(GenesisMode mode = GenesisMode.Review)
        => new(
            [],
            0.5m,
            1m,
            new IntensitySettings(1, 5, null),
            new SortedDictionary<string, AgentControl>(StringComparer.Ordinal)
            {
                [Becky] = AgentControl.Engine,
                [Ken] = AgentControl.Engine,
                [Dean] = AgentControl.Engine,
                [Host] = AgentControl.Engine,
            },
            "none",
            mode,
            false);

    public static SortedDictionary<string, CharacterPreset> Presets()
    {
        var presets = new SortedDictionary<string, CharacterPreset>(StringComparer.Ordinal)
        {
            [WifePreset] = PersonalityPreset(WifePreset, "wife"),
            [HusbandPreset] = PersonalityPreset(HusbandPreset, "husband"),
            [OtherManPreset] = PersonalityPreset(OtherManPreset, "other"),
            [BackgroundPreset] = PersonalityPreset(BackgroundPreset, "background"),
            [SexualSelfPreset] = SexualSelfPresetDefinition(),
            [MarriagePreset] = MarriagePresetDefinition(),
        };

        return presets;
    }

    public static SortedDictionary<string, CharacterDefinition> Characters()
    {
        var characters = new SortedDictionary<string, CharacterDefinition>(StringComparer.Ordinal)
        {
            ["char.becky"] = Character("char.becky", WifePreset, ["permanent-harm", "non-consent"]),
            ["char.ken"] = Character("char.ken", HusbandPreset, ["non-consent"]),
            ["char.dean"] = Character("char.dean", OtherManPreset, []),
            ["char.host"] = Character("char.host", BackgroundPreset, []),
        };

        return characters;
    }

    public static SortedDictionary<string, OriginType> Origins()
    {
        var origins = new SortedDictionary<string, OriginType>(StringComparer.Ordinal)
        {
            [OriginPreset] = new OriginType(
                new OriginRanges(
                    new Range(70m, 90m),
                    new Range(70m, 90m),
                    new Range(70m, 90m),
                    new Range(70m, 90m),
                    new Range(70m, 90m),
                    null),
                ["husband-direct", "mutual-friends"],
                [],
                [],
                "They already know each other; do not stage a first introduction."),
        };

        return origins;
    }

    public static SortedDictionary<string, GenesisRule> SeedRules()
    {
        var rules = new SortedDictionary<string, GenesisRule>(StringComparer.Ordinal);
        AddRule(rules, "seed.need.attention", GenesisRuleKind.NeedSeed, "need.attention", "55");
        AddRule(rules, "seed.need.intimacy", GenesisRuleKind.NeedSeed, "need.intimacy", "50");
        AddRule(rules, "seed.need.sexual", GenesisRuleKind.NeedSeed, "need.sexual", "60");
        AddRule(rules, "seed.need.validation", GenesisRuleKind.NeedSeed, "need.validation", "45");
        AddRule(rules, "seed.need.novelty", GenesisRuleKind.NeedSeed, "need.novelty", "40");
        AddRule(rules, "seed.disposition.warmth", GenesisRuleKind.NeedSeed, "disposition.warmth", "50");
        AddRule(rules, "seed.affect.arousal", GenesisRuleKind.AffectSeed, "affect.arousal", "20");
        AddRule(rules, "seed.affect.guilt", GenesisRuleKind.AffectSeed, "affect.guilt", "15");
        AddRule(rules, "seed.affect.thrill", GenesisRuleKind.AffectSeed, "affect.thrill", "25");
        AddRule(rules, "seed.affect.tension", GenesisRuleKind.AffectSeed, "affect.tension", "30");
        AddRule(rules, "seed.affect.jealousy", GenesisRuleKind.AffectSeed, "affect.jealousy", "10");
        AddRule(rules, "seed.affect.intoxication", GenesisRuleKind.AffectSeed, "affect.intoxication", "5");
        AddRule(rules, "seed.affect.confidence", GenesisRuleKind.AffectSeed, "affect.confidence", "55");
        return rules;
    }

    public static SortedDictionary<string, CompatibilityRule> ClickRules(decimal amount = 20m)
    {
        var rules = new SortedDictionary<string, CompatibilityRule>(StringComparer.Ordinal)
        {
            ["click.6"] = new CompatibilityRule(
                "agent(b).disposition.warmth >= 0",
                [new CompatibilityEffect("attraction", amount.ToString(System.Globalization.CultureInfo.InvariantCulture))]),
        };

        return rules;
    }

    public static SortedDictionary<string, ReasonDefinition> Reasons(bool include = true)
    {
        var reasons = new SortedDictionary<string, ReasonDefinition>(StringComparer.Ordinal);
        if (include)
        {
            // 2026-11-23: `crossingSupport` is retired with the field (no runtime read it); the fixture no longer supplies one.
            reasons["reason.attention"] = new ReasonDefinition(
                "wife",
                "agent(self).need.attention > 0",
                "agent(self).need.attention <= 0",
                [],
                null);
        }

        return reasons;
    }

    public static GenesisInput Input(
        long seedValue = 42,
        bool openPair = false,
        decimal clickSpread = 10m,
        decimal clickAmount = 20m,
        bool includeReasons = true,
        SortedDictionary<string, GenesisRule>? genesisRules = null,
        SortedDictionary<string, CompatibilityRule>? compatibilityRules = null,
        SortedDictionary<string, CharacterPreset>? presets = null,
        SortedDictionary<string, CharacterDefinition>? characters = null)
    {
        var setup = Setup(openPair);
        return new GenesisInput(
            "session-1",
            ScenarioId,
            1,
            new SortedDictionary<string, SortedDictionary<string, int>>(StringComparer.Ordinal),
            seedValue,
            GenesisSeedMode.Review,
            setup,
            Settings(),
            characters ?? Characters(),
            presets ?? Presets(),
            Origins(),
            genesisRules ?? SeedRules(),
            compatibilityRules ?? ClickRules(clickAmount),
            new SortedDictionary<string, FactType>(StringComparer.Ordinal),
            new SortedDictionary<string, RoleDefinition>(StringComparer.Ordinal),
            Reasons(includeReasons),
            Engine(clickSpread),
            ["wife", "husband", "other"]);
    }

    public static ScenarioSetup Setup(bool openPair = false)
        => new(
            "timeframe.party",
            "style.party",
            [
                new CastMember(Becky, Becky, "char.becky", "wife", CastControl.Engine, true, []),
                new CastMember(Ken, Ken, "char.ken", "husband", CastControl.Engine, true, []),
                new CastMember(Dean, Dean, "char.dean", "other", CastControl.Engine, true, []),
                new CastMember(Host, Host, "char.host", "background", CastControl.Engine, false, []),
            ],
            [
                new PairDefinition(Becky, Dean, openPair ? null : OriginPreset, []),
            ],
            [
                new CoupleDefinition(Becky, Ken, new PresetOptions([new PresetOption(MarriagePreset, 1m)]), null),
            ],
            "none",
            [
                new LocationDefinition(
                    "living-room", "Living room", null, 40m, [], "A room used by the tests.",
                    Surfaces: ["floor", "seat", "wall"],
                    UndressLimit: "partial",
                    Facilities: [],
                    Sound: "muffled",
                    WalkIn: true,
                    Opportunity: "some",
                    OwnerRole: "shared"),
            ],
            [
                new Presence(Becky, "living-room"),
                new Presence(Ken, "living-room"),
                new Presence(Dean, "living-room"),
            ],
            [],
            [],
            [],
            null,
            "A small party of friends and co-workers; the evening is just beginning.",
            // The prologue is derived from the setup, so a fixture setup needs its premise and the authored opening it
            // must establish.
            new ScenarioPremise(
                "A small party of friends and co-workers, staying the night.",
                "A house with a garden and a hot tub.",
                "An evening, a night, and a morning."),
            OpeningTitle: "Arrival",
            OpeningText: "The couple has just arrived at the party house, and the party has not started yet.",
            OpeningLocationId: null,
            OpeningGuidanceText: "Introduce the characters and the situation; state the marriage as it currently is.",
            Environments:
            [
                new ScenarioEnvironment("party", "The party", "high", "critical", "long", "true"),
            ],
            DefaultEnvironmentId: "party",
            MaxOtherMen: 1);

    public static TimeframeProfile Timeframe()
        => new(
            new TimeOfDay(0, 1140),
            480,
            EndBehavior.Close,
            [],
            new HistoryWindow(10, 6, new MemoryWindow(1, 4, 2, 400)),
            TimeframeProfile.ChapterUnitNight,
            1);

    private static CharacterPreset PersonalityPreset(string id, string role)
    {
        var ranges = new List<DimensionRange>();
        foreach (var path in NonSeedDimensions)
        {
            ranges.Add(new DimensionRange(path, 40m, 60m));
        }

        return new CharacterPreset(
            PresetLayer.Personality,
            [role],
            ranges,
            ["kindness", "steadiness"],
            ["confidence", "humor"],
            null,
            null,
            null,
            null,
            "voice " + id);
    }

    private static CharacterPreset SexualSelfPresetDefinition()
        => new(
            PresetLayer.SexualSelf,
            ["wife", "husband", "other", "background"],
            [new DimensionRange("sex.libido", 40m, 60m)],
            null,
            ["confidence"],
            new PoolAndCount(
                [new TagWeight("kissing", 1m), new TagWeight("hands", 1m), new TagWeight("slow", 1m)],
                new CountRange(1, 2)),
            new PoolAndCount(
                [new TagWeight("being-watched", 1m), new TagWeight("praise", 1m)],
                new CountRange(1, 1)),
            ["public-display"],
            null,
            "voice sexself");

    private static CharacterPreset MarriagePresetDefinition()
        => new(
            PresetLayer.Marriage,
            ["wife", "husband"],
            [],
            null,
            null,
            null,
            null,
            null,
            new CouplePreset(
                ["routine", "activeRegular"],
                new Range(30m, 50m),
                new Range(40m, 60m),
                new Range(40m, 60m),
                [new RoleRange("wife", new Range(40m, 60m)), new RoleRange("husband", new Range(40m, 60m))],
                [new RoleRange("wife", new Range(60m, 80m)), new RoleRange("husband", new Range(60m, 80m))],
                [new RoleRange("wife", new Range(70m, 90m)), new RoleRange("husband", new Range(70m, 90m))],
                [new RoleRange("wife", new Range(5m, 15m)), new RoleRange("husband", new Range(5m, 15m))]),
            "voice marriage");

    private static CharacterDefinition Character(string id, string personalityPreset, IReadOnlyList<string> hardLimits)
        => new(
            new CharacterIdentity(CharacterIdentitySource.Persona, id),
            new CharacterPresets(
                new PresetOptions([new PresetOption(personalityPreset, 1m)]),
                new PresetOptions([new PresetOption(SexualSelfPreset, 1m)]),
                null),
            null,
            hardLimits,
            [],
            "voice " + id,
            Description: null,
            PhysicalAttributes: null,
            BaseStats: null);

    private static void AddRule(
        SortedDictionary<string, GenesisRule> rules,
        string id,
        GenesisRuleKind kind,
        string target,
        string value)
        => rules[id] = new GenesisRule(kind, target, value, null, null, null, null);

    /// <summary>B-193 3.1 dimensions that a preset supplies; need.* and affect.* come from the seed rules.</summary>
    public static readonly IReadOnlyList<string> NonSeedDimensions =
    [
        "disposition.warmth",
        "disposition.impulseControl",
        "disposition.assertiveness",
        "disposition.conscience",
        "disposition.guiltProneness",
        "disposition.discretion",
        "disposition.riskTolerance",
        "disposition.attentiveness",
        "disposition.perceptiveness",
        "disposition.jealousy",
        "disposition.compersion",
        "disposition.receptivity",
        "disposition.boundaryFirmness",
        "disposition.attachment",
        "disposition.sociability",
        "drive.pursuit",
        "drive.persistence",
        // ARCHITECTURE-V2 10.1: the personality preset authors how attractive the character is to others.
        "appeal",
    ];
}
