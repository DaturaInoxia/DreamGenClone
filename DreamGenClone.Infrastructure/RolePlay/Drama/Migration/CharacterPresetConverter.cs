using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;
using Range = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Range;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-3 (D): the personality <c>CharacterPreset</c> entries for the Party cast (B-193 DESIGN-SPEC section 4.2-4.4).
/// Each preset's ranges come from its legacy source profile(s) through the section 3.1 stat -> dimension map using the
/// section 4.1 range rule: centre +/- 10 for a single source, [min(centres) - 5, max(centres) + 5] for a merged preset,
/// clamped to 0-100. Deterministic: the same profile rows produce byte-identical payloads.
/// </summary>
public static class CharacterPresetConverter
{
    private sealed record PresetSpec(
        string PresetId,
        string Role,
        IReadOnlyList<string> LegacyNames,
        IReadOnlyList<string> TraitTags,
        string Description);

    // B-193 section 4.2 (wife), 4.3 (husband) and 4.4 (other man). The merged presets list several legacy sources.
    private static readonly IReadOnlyList<PresetSpec> Specs =
    [
        new("wife.devoted", "role.wife", ["Loyal Good Wife"], ["kindness", "steadiness"],
            "Devoted; betrayal distresses her."),
        new("wife.reserved", "role.wife", ["Shy / Reserved Wife", "Prude Wife"], ["reserve", "propriety"],
            "Guarded; needs trust and safety first."),
        new("wife.curious", "role.wife", ["Curious / Exploring Wife"], ["curiosity", "playfulness"],
            "Wonders what else there is."),
        new("wife.drifting", "role.wife", ["Drifting Wife"], ["passivity", "ease"],
            "Not looking, not resisting; carried by circumstance."),
        new("wife.confident", "role.wife", ["Empowered / Confident Wife"], ["confidence", "humor"],
            "Knows what she wants; enjoys attention."),
        new("wife.calculating", "role.wife", ["Manipulative / Calculated Wife", "Trophy Wife / Status-Conscious Wife"], ["control", "poise"],
            "Deliberate; sex as leverage."),
        new("wife.uninhibited", "role.wife", ["Nymphomaniac Wife", "Slut Wife / Hotwife"], ["boldness", "sensuality"],
            "Acts on desire; low restraint."),
        new("wife.conflicted", "role.wife", ["Religious / Guilt-Ridden Wife"], ["earnestness", "faith"],
            "Can cross; the guilt is devastating."),
        new("husband.caring", "role.husband", ["Caring / Supportive Husband"], ["attentiveness", "warmth"],
            "Attentive and warm."),
        new("husband.controlling", "role.husband", ["Controlling Husband"], ["control", "jealousy"],
            "Needs to direct; jealous."),
        new("husband.inexperienced", "role.husband", ["Young / Inexperienced Husband"], ["eagerness", "inexperience"],
            "Eager, unsure, easily outshone."),
        new("husband.resentful", "role.husband", ["Resentful / Bitter Husband"], ["bitterness", "withdrawal"],
            "Holds grievances; withdraws."),
        new("husband.distracted", "role.husband", ["Workaholic Husband"], ["distraction", "duty"],
            "Cares, but his mind is elsewhere."),
        new("husband.oblivious", "role.husband", ["Oblivious / Inattentive Husband"], ["inattention", "distance"],
            "Misses cues."),
        new("husband.confident", "role.husband", ["Fantasy-Driven / Hotwife Husband"], ["confidence", "security"],
            "Secure; not threatened by other men."),
        new("husband.watchful", "role.husband", ["Suspicious Husband"], ["perceptiveness", "jealousy"],
            "Perceptive and jealous; the suspicious belief is reachable, never a start state."),
        new("om.charmer", "role.other-man", ["The Charmer"], ["charm", "wit"],
            "Charm is the whole strategy; makes the room feel easy."),
        new("om.dominant", "role.other-man", ["The Bull", "The Confident Cocky Guy"], ["dominance", "cockiness"],
            "Takes the lead without asking."),
        new("om.rival", "role.other-man", ["The Rival"], ["rivalry", "possessiveness"],
            "Wants what the husband has, and wants him to know it."),
        new("om.nice-guy", "role.other-man", ["The Nice Guy"], ["kindness", "patience"],
            "Listens, helps, and waits."),
        new("om.vulnerable", "role.other-man", ["The Vulnerable / Needy Guy"], ["vulnerability", "neediness"],
            "Shows the wound and lets her see it."),
        new("om.experienced", "role.other-man", ["The Experienced Older Man"], ["experience", "poise"],
            "Unhurried; knows what he is doing."),
        new("om.eager", "role.other-man", ["The Young Eager Guy"], ["eagerness", "energy"],
            "Wants it and cannot hide it."),
        new("om.awkward", "role.other-man", ["The Nerd"], ["awkwardness", "intelligence"],
            "Smart, anxious, and sincere."),
    ];

    // B-193 section 3.1: the legacy stat (CharacterStats or EncounterStats key) -> the Drama dimension(s).
    private static readonly IReadOnlyDictionary<string, string[]> StatToDimensions =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            // B-193 4.6 gives sex.libido to the cross-role sexual-self presets, and a character may
            // declare a dimension from only one preset layer (GEN-007), so the personality layer maps Desire to need.sexual.
            // A stat map never reaches the needs or the affects: the genesis seed rules own those, and a preset that
            // ranges a dimension cannot coexist with a seed for it (GEN-007). Desire therefore maps to nothing here.
            ["Desire"] = [],
            ["Restraint"] = ["disposition.impulseControl"],
            ["Dominance"] = ["disposition.assertiveness"],
            ["Loyalty"] = ["disposition.conscience"],
            ["SelfRespect"] = ["disposition.selfRegard"],
            ["DiscoveryCaution"] = ["disposition.discretion"],
            ["Exhibitionism"] = ["disposition.exhibitionism"],
            ["EmotionalEngagement"] = ["disposition.attachment"],
            ["PostEncounterGuilt"] = ["disposition.guiltProneness"],
            ["BoundaryFirmness"] = ["disposition.boundaryFirmness"],
            ["SeductionReceptivity"] = ["disposition.receptivity"],
            ["Awareness"] = ["disposition.perceptiveness"],
            ["Voyeurism"] = ["disposition.voyeurism"],
            ["RiskTolerance"] = ["disposition.riskTolerance"],
            ["Attentiveness"] = ["disposition.attentiveness"],
            ["Acceptance"] = ["disposition.compersion"],
            ["Encouragement"] = ["disposition.compersion"],
            // B-193 section 3.1 does not name these two husband encounter stats; the conversion reads Participation as
            // compersion (the lifestyle-participation half of Acceptance/Encouragement) and IntimacyAvailability as the
            // husband's available intimacy, both flagged for operator review in the guided editor.
            ["Participation"] = ["disposition.compersion"],
            ["IntimacyAvailability"] = ["disposition.attachment"],
            ["HusbandAwareness"] = ["disposition.discretion"],
            ["MarriageContextUse"] = ["disposition.manipulativeness"],
            ["DiscoveryRisk"] = ["disposition.riskTolerance"],
            ["PersistencePastLimits"] = ["drive.persistence"],
        };

    // B-193 section 4.6: the seven cross-role sexual-self presets (plus `sexself.balanced`, new). Each holds a libido
    // range, desire/fantasy pools over the `sexual-tags` vocabulary, and attraction tags.
    private sealed record SexualSelfSpec(
        string PresetId,
        string Description,
        decimal LibidoMin,
        decimal LibidoMax,
        IReadOnlyList<string> DesireTags,
        IReadOnlyList<string> FantasyTags,
        IReadOnlyList<string> Attractions,
        IReadOnlyList<DimensionRange> ExtraRanges);

    private static readonly IReadOnlyList<SexualSelfSpec> SexualSelfSpecs =
    [
        new("sexself.low-libido", "Dutiful / Asexual: sex is a duty, not a pull.", 10m, 30m,
            ["touching", "praise"], ["touching", "praise"], ["kindness"], []),
        new("sexself.balanced", "Steady libido; interested when the moment is right.", 35m, 65m,
            ["kissing", "touching", "oral"], ["teasing", "praise"], ["kindness", "humor"], []),
        new("sexself.high-libido", "Nymphomaniac: desire is always close to the surface.", 70m, 90m,
            ["kissing", "intercourse", "oral", "touching"], ["teasing", "power-exchange"], ["confidence", "power"], []),
        new("sexself.exhibitionist", "Slut Wife / Hotwife: being seen is the point.", 70m, 90m,
            ["being-watched", "intercourse"], ["being-watched", "praise"], ["confidence"],
            [new DimensionRange("disposition.exhibitionism", 70m, 90m)]),
        new("sexself.sharing", "Vixen / Stag: enjoys their partner being desired.", 60m, 85m,
            ["watching", "intercourse"], ["watching", "being-watched"], ["confidence"],
            [new DimensionRange("disposition.compersion", 70m, 90m)]),
        new("sexself.voyeur", "Hidden Voyeur: watching is the pleasure.", 60m, 80m,
            ["watching", "teasing"], ["watching", "teasing"], ["experience"],
            [new DimensionRange("disposition.voyeurism", 70m, 90m)]),
        new("sexself.cuckold", "Cuckold: aroused by a partner being taken.", 60m, 80m,
            ["watching", "teasing"], ["watching", "intercourse"], ["power"],
            [new DimensionRange("disposition.compersion", 70m, 90m)]),
        new("sexself.swinger", "Swinger: an open, shared sex life.", 70m, 90m,
            ["watching", "intercourse"], ["watching", "being-watched", "intercourse"], ["confidence", "humor"],
            [new DimensionRange("disposition.compersion", 80m, 95m), new DimensionRange("disposition.exhibitionism", 60m, 85m)]),
    ];

    // B-193 section 4.5: the four generated background presets (the supporting cast does not exist in legacy data).
    private sealed record BackgroundSpec(
        string PresetId,
        string Description,
        IReadOnlyList<DimensionRange> Ranges,
        IReadOnlyList<string> TraitTags);

    private static readonly IReadOnlyList<BackgroundSpec> BackgroundSpecs =
    [
        new("bg.host", "Sociable and attentive to the guests.",
            [new DimensionRange("disposition.sociability", 70m, 90m), new DimensionRange("disposition.attentiveness", 70m, 90m)],
            ["kindness", "steadiness"]),
        new("bg.guest", "Sociable, and not discreet.",
            [new DimensionRange("disposition.sociability", 70m, 90m), new DimensionRange("disposition.discretion", 10m, 30m)],
            ["playfulness", "curiosity"]),
        new("bg.observant-friend", "Perceptive and discreet.",
            [new DimensionRange("disposition.perceptiveness", 70m, 90m), new DimensionRange("disposition.discretion", 70m, 90m)],
            ["ease", "poise"]),
        new("bg.reveller", "Low impulse control, and drinks.",
            [new DimensionRange("disposition.impulseControl", 10m, 30m), new DimensionRange("disposition.sociability", 60m, 85m)],
            ["boldness", "playfulness"]),
    ];

    // B-193 section 4.7: the six marriage presets. Bands are 0-100; the couple sets the sex-life type and ranges.
    private sealed record MarriageSpec(
        string PresetId,
        string Description,
        IReadOnlyList<string> Types,
        Range Frequency,
        Range Variety,
        Range Initiative,
        Range Satisfaction,
        Range Love,
        Range Commitment,
        Range Resentment);

    private static readonly IReadOnlyList<MarriageSpec> MarriageSpecs =
    [
        new("marriage.warm", "High love and commitment, a living sex life, satisfaction mid-high.",
            ["activeRegular", "routine"],
            new Range(60m, 85m), new Range(35m, 65m), new Range(45m, 60m),
            new Range(70m, 90m), new Range(75m, 95m), new Range(75m, 90m), new Range(0m, 15m)),
        new("marriage.routine", "Love mid-high, a routine sex life, satisfaction mid.",
            ["routine"],
            new Range(35m, 60m), new Range(20m, 45m), new Range(45m, 60m),
            new Range(40m, 60m), new Range(55m, 75m), new Range(60m, 80m), new Range(5m, 25m)),
        new("marriage.neglected", "Her needs are high and unmet; his attentiveness is low.",
            ["deadBedroom", "vanillaPlain"],
            new Range(5m, 25m), new Range(5m, 25m), new Range(20m, 40m),
            new Range(10m, 30m), new Range(45m, 65m), new Range(50m, 70m), new Range(30m, 55m)),
        new("marriage.cold-war", "Resentment both ways; low closeness and a dead bedroom.",
            ["deadBedroom"],
            new Range(5m, 20m), new Range(5m, 20m), new Range(20m, 40m),
            new Range(5m, 25m), new Range(25m, 45m), new Range(40m, 60m), new Range(65m, 85m)),
        new("marriage.status", "Love is low; the commitment is to the lifestyle.",
            ["routine"],
            new Range(35m, 60m), new Range(25m, 50m), new Range(45m, 65m),
            new Range(45m, 65m), new Range(20m, 40m), new Range(60m, 80m), new Range(10m, 30m)),
        new("marriage.recovering", "Past neglect is backstory; his attentiveness is rising, her trust is not.",
            ["routine"],
            new Range(25m, 50m), new Range(15m, 40m), new Range(40m, 60m),
            new Range(35m, 55m), new Range(55m, 75m), new Range(65m, 85m), new Range(20m, 40m)),
    ];

    // S4 (SCENE-FRAMING DESIGN F.4; AWARENESS-PROFILES-FIT D.7/E.5): the four legacy husband ARCHETYPES are four REGIONS
    // of the existing dimension space, not four switches. The legacy `HusbandAwarenessProfiles` rows (Aware / Accept /
    // Voyeur / Particip / Encourag / Risk) are the same table this preset layer ranges, and the four rows become the four
    // presets below — ranges over `disposition.perceptiveness` (awareness), `compersion` (acceptance + encouragement),
    // `voyeurism`, `riskTolerance`, `assertiveness` (participation) and `jealousy` (the inverse of acceptance). Nothing in
    // the engine reads a preset id: genesis SAMPLES these ranges, and the watcher's response is then chosen from the
    // sampled numbers (WatcherPass), so two sessions of one archetype can take different responses when the draw lands at
    // different points of the same region. `husband.oblivious` already exists and IS the first row; the other three are
    // authored here because no shipped preset carried their combination (a Swinger full participant is high-compersion and
    // LOW-voyeurism, which no stat-derived preset produced). HUSBAND-DISPOSITION adds a fifth point (`husband.yielding`):
    // the same mechanism, ranged over the two new dimensions so the "wants it for her and takes the sting of it" region
    // exists without any code branching on it.
    private sealed record ArchetypeSpec(
        string PresetId,
        string BasePresetId,
        string Description,
        IReadOnlyList<DimensionRange> Ranges,
        IReadOnlyList<string> TraitTags,
        string Role = "role.husband");

    private static readonly IReadOnlyList<ArchetypeSpec> ArchetypeSpecs =
    [
        // Curious Observer: aware 85, accept 70, voyeur 80, participate 20, risk 40 — mostly observational.
        new("husband.observer", "husband.caring", "Curious observer: aware, interested, and mostly watching.",
            [
                new DimensionRange("disposition.perceptiveness", 75m, 95m),
                new DimensionRange("disposition.compersion", 55m, 72m),
                new DimensionRange("disposition.voyeurism", 70m, 90m),
                new DimensionRange("disposition.assertiveness", 40m, 60m),
                new DimensionRange("disposition.riskTolerance", 30m, 50m),
                new DimensionRange("disposition.jealousy", 25m, 45m),
                // HUSBAND-DISPOSITION: he leaves the door open, and the mild register is available to him.
                Hu(10, 30), Ec(25, 45),
            ],
            ["observance", "curiosity"]),
        // Proud Hotwife Partner: aware 95, accept 90, voyeur 85, participate 70, encourage 80, risk 65.
        new("husband.proud", "husband.confident", "Proud partner: high acceptance, enthusiastic, and not threatened.",
            [
                new DimensionRange("disposition.perceptiveness", 85m, 100m),
                new DimensionRange("disposition.compersion", 75m, 95m),
                new DimensionRange("disposition.voyeurism", 75m, 95m),
                new DimensionRange("disposition.assertiveness", 55m, 75m),
                new DimensionRange("disposition.riskTolerance", 55m, 72m),
                new DimensionRange("disposition.jealousy", 10m, 30m),
                // HUSBAND-DISPOSITION: he makes it happen, and watching is the reward — not degradation.
                Hu(5, 25), Ec(70, 90),
            ],
            ["security", "pride"]),
        // Swinger, Full Participant: aware 100, accept 100, voyeur 10, participate 100, encourage 90, risk 75.
        new("husband.participant", "husband.confident", "Full participant: fully accepting and taking part, not watching from outside.",
            [
                new DimensionRange("disposition.perceptiveness", 85m, 100m),
                new DimensionRange("disposition.compersion", 85m, 100m),
                new DimensionRange("disposition.voyeurism", 5m, 25m),
                new DimensionRange("disposition.assertiveness", 65m, 85m),
                new DimensionRange("disposition.riskTolerance", 73m, 92m),
                new DimensionRange("disposition.jealousy", 5m, 20m),
                // HUSBAND-DISPOSITION: he wants it and joins in, but humiliation is not the register he is in.
                Hu(10, 30), Ec(60, 80),
            ],
            ["participation", "openness"]),
        // HUSBAND-DISPOSITION (2026-11-21): the fourth husband-side point the two new dimensions need — high
        // encouragement AND a high humiliation band. The existing four points cover "not in the game" (oblivious),
        // "watching" (observer), "proud of it" (proud) and "taking part" (participant); none of them is the man who
        // wants it for her, watches, and takes the sting of it, so their combination is authored here as ranges.
        new("husband.yielding", "husband.caring", "Yielding partner: wants it for her, watches, and takes the sting of it.",
            [
                new DimensionRange("disposition.perceptiveness", 55m, 75m),
                new DimensionRange("disposition.compersion", 45m, 65m),
                new DimensionRange("disposition.voyeurism", 70m, 90m),
                new DimensionRange("disposition.assertiveness", 20m, 40m),
                new DimensionRange("disposition.riskTolerance", 40m, 60m),
                new DimensionRange("disposition.jealousy", 30m, 50m),
                Hu(55, 85), Ec(55, 80),
            ],
            ["devotion", "yielding"]),
        // THE AFFAIR AND THE FLING (2026-11-23): the ONE history profile of THEME-MODEL §4 — "the old flame: history,
        // nostalgia, the body she knew, the road not taken" (themes 3 and 5). It is an ARCHETYPE of the charmer (the same
        // region, warmer and slower) rather than a new legacy profile: the personality layer is a region of the dimension
        // space, and this region's defining fact is not a number at all — it is `lovers-before`, which genesis writes for
        // a wife/other dyad whose other man carries this preset (see Journal/DyadHistory). That is what makes the Affair
        // reachable at the Party with the husband in the house: pin the cast (`--other-personality om.old-flame`) and
        // the night starts with the history in place, in any scenario.
        new("om.old-flame", "om.charmer", "The old flame: he already knows her, and she already knows him.",
            [
                new DimensionRange("disposition.warmth", 60m, 80m),
                new DimensionRange("disposition.attachment", 45m, 60m),
                new DimensionRange("disposition.assertiveness", 50m, 70m),
                new DimensionRange("disposition.jealousy", 20m, 40m),
                new DimensionRange("disposition.manipulativeness", 45m, 65m),
                // No need.* range: the genesis seed rules own the needs (GEN-007 forbids a preset and a seed ranging the
                // same dimension), so his appetite for her is the seed's, not this preset's.
            ],
            ["nostalgia", "history"],
            Role: "role.other-man"),
    ];

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);

        var profiles = await LoadProfilesAsync(connection, ct).ConfigureAwait(false);
        var entries = new List<ContentPackEntry>(Specs.Count + SexualSelfSpecs.Count + BackgroundSpecs.Count + MarriageSpecs.Count);
        foreach (var spec in Specs)
        {
            entries.Add(Convert(spec, profiles));
        }

        foreach (var spec in SexualSelfSpecs)
        {
            entries.Add(SexualSelf(spec));
        }

        foreach (var spec in BackgroundSpecs)
        {
            entries.Add(Background(spec));
        }

        // S4: the four husband archetypes as ranges over the existing dimensions (three new presets; `husband.oblivious`
        // is the fourth and already exists).
        foreach (var spec in ArchetypeSpecs)
        {
            entries.Add(Archetype(spec, profiles));
        }

        foreach (var spec in MarriageSpecs)
        {
            entries.Add(Marriage(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private sealed record ProfileRow(
        string Id,
        string Name,
        IReadOnlyDictionary<string, int> CharacterStats,
        IReadOnlyDictionary<string, int> EncounterStats);

    private static async Task<SortedDictionary<string, ProfileRow>> LoadProfilesAsync(SqliteConnection connection, CancellationToken ct)
    {
        var byName = new SortedDictionary<string, ProfileRow>(StringComparer.Ordinal);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name, CharacterStatsJson, EncounterStatsJson FROM CharacterProfiles WHERE IsSeeded = 1 ORDER BY Id";
        await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            var row = new ProfileRow(
                reader.GetString(0),
                reader.GetString(1),
                ParseStats(reader.GetString(2)),
                ParseStats(reader.GetString(3)));
            byName[row.Name] = row;
        }

        return byName;
    }

    private static IReadOnlyDictionary<string, int> ParseStats(string json)
    {
        var parsed = JsonSerializer.Deserialize<Dictionary<string, int>>(json, DramaJson.Options);
        if (parsed is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"CharacterPresetConverter: a CharacterProfiles stats column is not a JSON object of integers.");
        }

        var byName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in parsed)
        {
            byName[pair.Key] = pair.Value;
        }

        return byName;
    }

    private static ContentPackEntry Convert(PresetSpec spec, SortedDictionary<string, ProfileRow> profiles)
    {
        var dimensionRanges = RangesOf(spec, profiles);

        var payload = new CharacterPreset(
            Layer: PresetLayer.Personality,
            Roles: [spec.Role],
            Ranges: MergeExtras(spec.PresetId, dimensionRanges),
            TraitTags: spec.TraitTags,
            Attractions: null,
            Desires: null,
            Fantasies: null,
            SoftLimits: null,
            Couple: null,
            Voice: null);

        var sourceItems = ProfilesOf(spec, profiles)
            .Select(source => new SourceItem("legacy", "CharacterProfiles#" + source.Id, source.Name))
            .ToArray();

        return new ContentPackEntry(
            CatalogKinds.CharacterPreset,
            spec.PresetId,
            "Global",
            spec.PresetId,
            spec.Description,
            MigrationCommon.Source(sourceItems),
            MigrationCommon.Serialize(payload));
    }

    private static ContentPackEntry SexualSelf(SexualSelfSpec spec)
    {
        var ranges = new List<DimensionRange>(spec.ExtraRanges.Count + 1)
        {
            new DimensionRange("sex.libido", spec.LibidoMin, spec.LibidoMax),
        };
        ranges.AddRange(spec.ExtraRanges);

        var payload = new CharacterPreset(
            Layer: PresetLayer.SexualSelf,
            Roles: [],
            Ranges: ranges,
            TraitTags: null,
            Attractions: spec.Attractions,
            Desires: new PoolAndCount(Weights(spec.DesireTags), new CountRange(1, 2)),
            Fantasies: new PoolAndCount(Weights(spec.FantasyTags), new CountRange(1, 2)),
            SoftLimits: null,
            Couple: null,
            Voice: null);

        return new ContentPackEntry(
            CatalogKinds.CharacterPreset,
            spec.PresetId,
            "Global",
            spec.PresetId,
            spec.Description,
            MigrationCommon.Source(new SourceItem("generated", "B-193-DESIGN-SPEC.md", "section 4.6 " + spec.PresetId)),
            MigrationCommon.Serialize(payload));
    }


    // B-193 4.2-4.4: the dispositions and drives the legacy stats cannot reach. Each personality preset authors its own
    // band, following the preset descriptions (a caring husband is warm and conscientious; a charmer is sociable with a
    // loose conscience; an oblivious husband is neither perceptive nor jealous). These merge with the stat-derived
    // ranges; a dimension the stats already source keeps its stat-derived range.
    private static DimensionRange W(decimal a, decimal b) => new("disposition.warmth", a, b);
    private static DimensionRange Co(decimal a, decimal b) => new("disposition.conscience", a, b);
    private static DimensionRange So(decimal a, decimal b) => new("disposition.sociability", a, b);
    private static DimensionRange J(decimal a, decimal b) => new("disposition.jealousy", a, b);
    private static DimensionRange Pu(decimal a, decimal b) => new("drive.pursuit", a, b);
    private static DimensionRange R(decimal a, decimal b) => new("disposition.riskTolerance", a, b);
    private static DimensionRange Ic(decimal a, decimal b) => new("disposition.impulseControl", a, b);
    private static DimensionRange As(decimal a, decimal b) => new("disposition.assertiveness", a, b);
    private static DimensionRange At(decimal a, decimal b) => new("disposition.attentiveness", a, b);
    private static DimensionRange Pc(decimal a, decimal b) => new("disposition.perceptiveness", a, b);
    private static DimensionRange Cm(decimal a, decimal b) => new("disposition.compersion", a, b);
    private static DimensionRange Ps(decimal a, decimal b) => new("drive.persistence", a, b);
    // HUSBAND-DISPOSITION (2026-11-21): the two husband-side readings of an arrangement he enables. They are authored
    // here as RANGES only — no archetype name is branched on anywhere in the engine; genesis samples them and the
    // facilitate.* / humiliate.* beats read the sampled numbers.
    private static DimensionRange Hu(decimal a, decimal b) => new("disposition.humiliation", a, b);
    private static DimensionRange Ec(decimal a, decimal b) => new("disposition.encouragement", a, b);

    // AWAKENING COMPLETE (2026-11-23, THEME-MODEL §2 #5): the three dimensions theme 5 was missing. `standards` is her
    // selectivity in a partner (high = only certain men, low = anyone), `need.climax` her need to come and `need.toGive`
    // her need to make a man come. They are authored as WIFE PRESET RANGES so the transformation has somewhere to go: the
    // devoted/reserved presets start far from the awakening acts' bands and the uninhibited one starts inside them, and
    // the commit-stage AwakeningDrift pass is what moves a sampled wife from one region to the other across nights.
    private static DimensionRange Sd(decimal a, decimal b) => new("disposition.standards", a, b);
    private static DimensionRange Nc(decimal a, decimal b) => new("need.climax", a, b);
    private static DimensionRange Ng(decimal a, decimal b) => new("need.toGive", a, b);

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<DimensionRange>> AwakeningByPresetId =
        new SortedDictionary<string, IReadOnlyList<DimensionRange>>(StringComparer.Ordinal)
        {
            // Loyal and highly selective; her own pleasure is a low band and giving one is a duty-ish one.
            ["wife.devoted"] = [Sd(70, 90), Nc(25, 35), Ng(25, 35)],
            // Guarded: the narrowest partner set of any wife, and the lowest appetite for her own or his finish.
            ["wife.reserved"] = [Sd(75, 95), Nc(15, 28), Ng(15, 28)],
            ["wife.curious"] = [Sd(45, 65), Nc(45, 60), Ng(40, 55)],
            ["wife.drifting"] = [Sd(40, 60), Nc(35, 50), Ng(30, 45)],
            ["wife.confident"] = [Sd(55, 75), Nc(55, 70), Ng(45, 60)],
            ["wife.calculating"] = [Sd(60, 80), Nc(35, 50), Ng(25, 40)],
            // Already far along: low selectivity and the two needs in their top band. This is the wife for whom the
            // transformation has little left to do — the acts are reachable from night one.
            ["wife.uninhibited"] = [Sd(10, 30), Nc(65, 85), Ng(55, 75)],
            ["wife.conflicted"] = [Sd(60, 80), Nc(30, 45), Ng(25, 40)],
        };

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<DimensionRange>> ExtrasByPresetId =
        new SortedDictionary<string, IReadOnlyList<DimensionRange>>(StringComparer.Ordinal)
        {
            ["wife.devoted"] = [W(65, 85), Co(70, 90), So(40, 60), J(25, 45), Pu(25, 45), R(20, 40), Ic(70, 90), As(25, 45), At(55, 75), Pc(50, 70), Cm(20, 40), Ps(40, 60)],
            ["wife.reserved"] = [W(35, 55), Co(65, 85), So(20, 40), J(30, 50), Pu(20, 40), R(15, 35), Ic(65, 85), As(20, 40), At(45, 65), Pc(45, 65), Cm(15, 35), Ps(30, 50)],
            ["wife.curious"] = [W(50, 70), Co(45, 65), So(50, 70), J(25, 45), Pu(45, 65), R(40, 60), Ic(45, 65), As(40, 60), At(50, 70), Pc(55, 75), Cm(35, 55), Ps(45, 65)],
            ["wife.drifting"] = [W(40, 60), Co(50, 70), So(45, 65), J(35, 55), Pu(40, 60), R(35, 55), Ic(40, 60), As(35, 55), At(45, 65), Pc(45, 65), Cm(30, 50), Ps(40, 60)],
            ["wife.confident"] = [W(50, 70), Co(40, 60), So(55, 75), J(20, 40), Pu(55, 75), R(50, 70), Ic(50, 70), As(60, 80), At(50, 70), Pc(50, 70), Cm(40, 60), Ps(55, 75)],
            ["wife.calculating"] = [W(25, 45), Co(30, 50), So(50, 70), J(40, 60), Pu(60, 80), R(55, 75), Ic(60, 80), As(65, 85), At(45, 65), Pc(65, 85), Cm(25, 45), Ps(60, 80)],
            ["wife.uninhibited"] = [W(55, 75), Co(25, 45), So(60, 80), J(15, 35), Pu(60, 80), R(65, 85), Ic(20, 40), As(55, 75), At(40, 60), Pc(40, 60), Cm(55, 75), Ps(50, 70)],
            ["wife.conflicted"] = [W(45, 65), Co(75, 95), So(40, 60), J(30, 50), Pu(30, 50), R(30, 50), Ic(45, 65), As(35, 55), At(45, 65), Pc(50, 70), Cm(25, 45), Ps(45, 65)],
            ["husband.caring"] = [W(70, 90), Co(65, 85), So(55, 75), J(20, 40), Pu(25, 45), R(30, 50), Ic(60, 80), As(45, 65), At(70, 90), Pc(55, 75), Cm(60, 80), Ps(50, 70), Hu(20, 40), Ec(35, 55)],
            ["husband.controlling"] = [W(25, 45), Co(40, 60), So(40, 60), J(70, 90), Pu(60, 80), R(45, 65), Ic(40, 60), As(70, 90), At(60, 80), Pc(50, 70), Cm(10, 30), Ps(60, 80), Hu(15, 35), Ec(0, 15)],
            ["husband.inexperienced"] = [W(50, 70), Co(45, 65), So(40, 60), J(30, 50), Pu(35, 55), R(40, 60), Ic(45, 65), As(30, 50), At(35, 55), Pc(30, 50), Cm(30, 50), Ps(30, 50), Hu(25, 45), Ec(15, 35)],
            ["husband.resentful"] = [W(20, 40), Co(45, 65), So(30, 50), J(60, 80), Pu(50, 70), R(40, 60), Ic(45, 65), As(65, 85), At(30, 50), Pc(40, 60), Cm(5, 25), Ps(55, 75), Hu(45, 70), Ec(0, 10)],
            ["husband.distracted"] = [W(45, 65), Co(45, 65), So(40, 60), J(20, 40), Pu(20, 40), R(35, 55), Ic(50, 70), As(35, 55), At(20, 40), Pc(30, 50), Cm(30, 50), Ps(35, 55), Hu(15, 35), Ec(5, 20)],
            ["husband.oblivious"] = [W(45, 65), Co(40, 60), So(45, 65), J(10, 30), Pu(15, 35), R(30, 50), Ic(50, 70), As(25, 45), At(10, 30), Pc(10, 30), Cm(20, 40), Ps(20, 40), Hu(0, 15), Ec(0, 15)],
            ["husband.confident"] = [W(50, 70), Co(45, 65), So(60, 80), J(10, 30), Pu(55, 75), R(55, 75), Ic(55, 75), As(60, 80), At(45, 65), Pc(45, 65), Cm(70, 90), Ps(60, 80), Hu(5, 25), Ec(55, 80)],
            ["husband.watchful"] = [W(30, 50), Co(45, 65), So(30, 50), J(70, 90), Pu(60, 80), R(35, 55), Ic(50, 70), As(60, 80), At(70, 90), Pc(70, 90), Cm(10, 30), Ps(60, 80), Hu(15, 35), Ec(10, 30)],
            ["om.charmer"] = [W(55, 75), Co(25, 45), So(70, 90), J(20, 40), Pu(60, 80), R(55, 75), Ic(45, 65), As(60, 80), At(40, 60), Pc(55, 75), Cm(30, 50), Ps(55, 75)],
            ["om.dominant"] = [W(35, 55), Co(25, 45), So(60, 80), J(40, 60), Pu(70, 90), R(65, 85), Ic(40, 60), As(75, 95), At(40, 60), Pc(45, 65), Cm(20, 40), Ps(65, 85)],
            ["om.rival"] = [W(25, 45), Co(30, 50), So(50, 70), J(65, 85), Pu(65, 85), R(60, 80), Ic(40, 60), As(65, 85), At(50, 70), Pc(50, 70), Cm(15, 35), Ps(70, 90)],
            ["om.nice-guy"] = [W(70, 90), Co(55, 75), So(40, 60), J(20, 40), Pu(25, 45), R(25, 45), Ic(60, 80), As(35, 55), At(55, 75), Pc(45, 65), Cm(40, 60), Ps(40, 60)],
            ["om.vulnerable"] = [W(55, 75), Co(50, 70), So(35, 55), J(30, 50), Pu(20, 40), R(20, 40), Ic(45, 65), As(25, 45), At(45, 65), Pc(40, 60), Cm(35, 55), Ps(30, 50)],
            ["om.experienced"] = [W(55, 75), Co(45, 65), So(55, 75), J(20, 40), Pu(45, 65), R(45, 65), Ic(60, 80), As(55, 75), At(60, 80), Pc(60, 80), Cm(45, 65), Ps(50, 70)],
            ["om.eager"] = [W(50, 70), Co(35, 55), So(55, 75), J(35, 55), Pu(65, 85), R(55, 75), Ic(30, 50), As(50, 70), At(35, 55), Pc(35, 55), Cm(35, 55), Ps(65, 85)],
            ["om.awkward"] = [W(45, 65), Co(55, 75), So(20, 40), J(40, 60), Pu(15, 35), R(25, 45), Ic(55, 75), As(20, 40), At(40, 60), Pc(45, 65), Cm(35, 55), Ps(30, 50)],
        };

    // ARCHITECTURE-V2 10.1: agent.appeal is how attractive the character is to others - appearance, presence, and
    // sexual confidence as the persona carries them. The personality layer is its author: it already carries charm,
    // dominance, awkwardness, and inexperience, and a fourth preset layer for one number would add a selector and a
    // schema change without a better answer. Appeal is fixed at genesis (no S2 drift rule writes it); what responds to
    // another person is the dyad's directional attraction, which is derived from these ranges and driftable.
    private static DimensionRange Ap(decimal a, decimal b) => new("appeal", a, b);

    private static readonly IReadOnlyDictionary<string, DimensionRange> AppealByPresetId =
        new SortedDictionary<string, DimensionRange>(StringComparer.Ordinal)
        {
            ["wife.devoted"] = Ap(55, 80),
            ["wife.reserved"] = Ap(35, 60),
            ["wife.curious"] = Ap(55, 80),
            ["wife.drifting"] = Ap(40, 65),
            ["wife.confident"] = Ap(65, 90),
            ["wife.calculating"] = Ap(70, 92),
            ["wife.uninhibited"] = Ap(65, 90),
            ["wife.conflicted"] = Ap(40, 65),
            ["husband.caring"] = Ap(40, 65),
            ["husband.controlling"] = Ap(45, 68),
            ["husband.inexperienced"] = Ap(30, 52),
            ["husband.resentful"] = Ap(28, 48),
            ["husband.distracted"] = Ap(30, 50),
            ["husband.oblivious"] = Ap(25, 45),
            ["husband.confident"] = Ap(55, 80),
            ["husband.watchful"] = Ap(45, 65),
            ["om.charmer"] = Ap(72, 92),
            ["om.dominant"] = Ap(68, 88),
            ["om.rival"] = Ap(58, 78),
            ["om.nice-guy"] = Ap(40, 60),
            ["om.vulnerable"] = Ap(40, 60),
            ["om.experienced"] = Ap(65, 85),
            ["om.eager"] = Ap(55, 75),
            ["om.awkward"] = Ap(25, 45),
            ["bg.host"] = Ap(50, 68),
            ["bg.guest"] = Ap(45, 65),
            ["bg.observant-friend"] = Ap(55, 70),
            ["bg.reveller"] = Ap(45, 65),
        };

    // The five required dimensions the legacy stats never reach for any role: no profile carries a stat for guilt
    // proneness, discretion, receptivity, boundary firmness or attachment on every role, so each role gets an authored
    // baseline. A preset extra or a stat-derived range still wins where either exists.
    private static DimensionRange Gp(decimal a, decimal b) => new("disposition.guiltProneness", a, b);
    private static DimensionRange Dc(decimal a, decimal b) => new("disposition.discretion", a, b);
    private static DimensionRange Rp(decimal a, decimal b) => new("disposition.receptivity", a, b);
    private static DimensionRange Bf(decimal a, decimal b) => new("disposition.boundaryFirmness", a, b);
    private static DimensionRange Ac(decimal a, decimal b) => new("disposition.attachment", a, b);

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<DimensionRange>> RoleBaseExtras =
        new SortedDictionary<string, IReadOnlyList<DimensionRange>>(StringComparer.Ordinal)
        {
            ["wife"] = [Gp(55, 75), Dc(50, 70), Rp(45, 65), Bf(50, 70), Ac(55, 75)],
            ["husband"] = [Gp(40, 60), Dc(40, 60), Rp(40, 60), Bf(50, 70), Ac(55, 75), Hu(20, 40), Ec(25, 45)],
            ["other"] = [Gp(30, 50), Dc(40, 60), Rp(55, 75), Bf(30, 50), Ac(40, 60)],
            // A background agent is engine-played and has no stats at all, so it authors the full set of dispositions
            // and drives rather than the five the main-line roles add on top of their per-preset bands.
            ["bg"] = [W(50, 60), Co(45, 55), So(55, 75), J(20, 35), Pu(35, 50), R(35, 50), Ic(50, 65), As(40, 55), At(45, 60), Pc(45, 60), Cm(30, 45), Ps(40, 55), Gp(40, 55), Dc(40, 55), Rp(45, 60), Bf(45, 60), Ac(40, 55)],
        };

    /// <summary>
    /// DEVOTED-RECEPTIVITY (2026-11-22): the presets whose STAT-DERIVED range is replaced outright, applied after every
    /// other layer so it wins against the legacy profile's own band.
    /// <para>
    /// <b>Why an override and not another extra.</b> <see cref="MergeExtras"/> only ADDS a dimension a preset does not
    /// already carry, and <c>wife.devoted</c> already carries <c>disposition.receptivity</c>: the "Loyal Good Wife"
    /// profile's <c>SeductionReceptivity</c> stat is 10, so the section 4.1 range rule gives [0, 20] (centre +/- 10,
    /// clamped). A second authored extra would therefore have been silently ignored — the same class of defect as a
    /// payload edit that never reaches genesis. An override states the intent where the precedence lives.
    /// </para>
    /// <para>
    /// <b>Why the range changes at all.</b> The measured night (<c>wife.devoted</c> + <c>sexself.balanced</c>, session
    /// <c>ba0ef9a9</c>) drew receptivity <b>2.72</b>. Receptivity is read as a probability by four theme propensities
    /// (<c>agent(wife).disposition.receptivity / 100</c>) and as a floor by three reason definitions
    /// (<c>&gt;= 40</c>, <c>&gt;= 45</c>, <c>&gt;= 50</c>), so 2.72 makes every one of those permanently unreachable: a
    /// devoted wife was not merely reluctant, she was authored a-sexual. "Devoted" is a loyalty disposition, not an
    /// appetite one; the operator's band for her is <b>20-28</b> (midpoint 24), which keeps her the least receptive wife
    /// (the role baseline is 45-65, <c>wife.reserved</c> is 0-15) while leaving the theme and reason gates reachable.
    /// </para>
    /// <para>
    /// <b>What is deliberately NOT changed.</b> <c>wife.reserved</c> keeps its 0-15 band: the measurement shows it stays
    /// the "needs trust and safety first" profile, and the operator asked that the decision on it be left to them.
    /// </para>
    /// </summary>
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<DimensionRange>> RangeOverridesByPresetId =
        new SortedDictionary<string, IReadOnlyList<DimensionRange>>(StringComparer.Ordinal)
        {
            ["wife.devoted"] = [Rp(20, 28)],
        };

    private static string RoleOf(string presetId)
    {
        var prefix = presetId.Split('.')[0];
        return string.Equals(prefix, "om", StringComparison.Ordinal) ? "other" : prefix;
    }
    private static List<DimensionRange> MergeExtras(string presetId, List<DimensionRange> ranges)
    {
        if (AppealByPresetId.TryGetValue(presetId, out var appeal)
            && !ranges.Exists(range => string.Equals(range.Path, appeal.Path, StringComparison.Ordinal)))
        {
            ranges.Add(appeal);
        }

        if (ExtrasByPresetId.TryGetValue(presetId, out var extras))
        {
            foreach (var extra in extras)
            {
                if (!ranges.Exists(range => string.Equals(range.Path, extra.Path, StringComparison.Ordinal)))
                {
                    ranges.Add(extra);
                }
            }
        }

        // AWAKENING COMPLETE (2026-11-23): the three theme-5 dimensions are wife-preset ranges, so genesis samples them
        // and the transformation the drift causes has a starting region to leave. They are added after the per-preset
        // extras and before the role baseline (a later layer still wins by the one merge rule).
        if (AwakeningByPresetId.TryGetValue(presetId, out var awakening))
        {
            foreach (var extra in awakening)
            {
                if (!ranges.Exists(range => string.Equals(range.Path, extra.Path, StringComparison.Ordinal)))
                {
                    ranges.Add(extra);
                }
            }
        }

        if (RoleBaseExtras.TryGetValue(RoleOf(presetId), out var baseExtras))
        {
            foreach (var extra in baseExtras)
            {
                if (!ranges.Exists(range => string.Equals(range.Path, extra.Path, StringComparison.Ordinal)))
                {
                    ranges.Add(extra);
                }
            }
        }

        // DEVOTED-RECEPTIVITY (2026-11-22): a preset override REPLACES the winning range (see
        // RangeOverridesByPresetId). It is applied last, so it beats the legacy stat-derived band and the role baseline;
        // it is deliberately per-preset so no other profile's range moves.
        if (RangeOverridesByPresetId.TryGetValue(presetId, out var overrides))
        {
            foreach (var authored in overrides)
            {
                var index = ranges.FindIndex(range => string.Equals(range.Path, authored.Path, StringComparison.Ordinal));
                if (index >= 0)
                {
                    ranges[index] = authored;
                }
                else
                {
                    ranges.Add(authored);
                }
            }
        }

        return ranges;
    }
    private static ContentPackEntry Marriage(MarriageSpec spec)
    {
        var payload = new CharacterPreset(
            Layer: PresetLayer.Marriage,
            Roles: ["role.wife", "role.husband"],
            Ranges: [],
            TraitTags: null,
            Attractions: null,
            Desires: null,
            Fantasies: null,
            SoftLimits: null,
            Couple: new CouplePreset(
                Types: spec.Types,
                Frequency: spec.Frequency,
                Variety: spec.Variety,
                InitiativeBalance: spec.Initiative,
                Satisfaction: [new RoleRange("wife", spec.Satisfaction), new RoleRange("husband", spec.Satisfaction)],
                Love: [new RoleRange("wife", spec.Love), new RoleRange("husband", spec.Love)],
                Commitment: [new RoleRange("wife", spec.Commitment), new RoleRange("husband", spec.Commitment)],
                Resentment: [new RoleRange("wife", spec.Resentment), new RoleRange("husband", spec.Resentment)]),
            Voice: null);

        return new ContentPackEntry(
            CatalogKinds.CharacterPreset,
            spec.PresetId,
            "Global",
            spec.PresetId,
            spec.Description,
            MigrationCommon.Source(new SourceItem("generated", "B-193-DESIGN-SPEC.md", "section 4.7 " + spec.PresetId)),
            MigrationCommon.Serialize(payload));
    }

    /// <summary>
    /// The legacy profile rows a preset spec names, in the order it names them. A name that is not seeded is a named
    /// failure: a preset whose provenance is missing would silently lose half its ranges.
    /// </summary>
    private static List<ProfileRow> ProfilesOf(PresetSpec spec, SortedDictionary<string, ProfileRow> profiles)
    {
        var sources = new List<ProfileRow>();
        foreach (var name in spec.LegacyNames)
        {
            if (!profiles.TryGetValue(name, out var profile))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"CharacterPresetConverter: preset '{spec.PresetId}' references the legacy profile '{name}', which is not seeded.");
            }

            sources.Add(profile);
        }

        return sources;
    }

    /// <summary>
    /// The stat-derived ranges of one preset, BEFORE its authored extras: the legacy profile(s) the spec names, through the
    /// section 3.1 stat map and the section 4.1 range rule. Shared by <see cref="Convert"/> and by the S4 archetypes, which
    /// are the base preset's body of traits with the archetype's own dimensions replaced.
    /// </summary>
    private static List<DimensionRange> RangesOf(
        PresetSpec spec,
        SortedDictionary<string, ProfileRow> profiles)
    {
        var sources = ProfilesOf(spec, profiles);

        var centres = new SortedDictionary<string, List<decimal>>(StringComparer.Ordinal);
        foreach (var source in sources)
        {
            CollectCentres(source.CharacterStats, centres);
            CollectCentres(source.EncounterStats, centres);
        }

        var dimensionRanges = new List<DimensionRange>(centres.Count);
        foreach (var pair in centres)
        {
            dimensionRanges.Add(RangeOf(pair.Key, pair.Value));
        }

        return dimensionRanges;
    }

    private static ContentPackEntry Archetype(
        ArchetypeSpec spec,
        SortedDictionary<string, ProfileRow> profiles)
    {
        // The archetype is a REGION of the same space: take the base preset's full, validated trait set (every required
        // dimension comes from it), then replace the archetype's own dimensions with the authored band. That keeps the
        // preset complete for genesis (GEN-003 requires a source for every required dimension) while the six dimensions
        // that decide the watcher's response are the archetype's own.
        var baseSpec = Specs.FirstOrDefault(candidate =>
            string.Equals(candidate.PresetId, spec.BasePresetId, StringComparison.Ordinal))
            ?? throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"CharacterPresetConverter: archetype '{spec.PresetId}' names base preset '{spec.BasePresetId}', which is "
                + "not one of the personality presets.");

        var ranges = MergeExtras(baseSpec.PresetId, RangesOf(baseSpec, profiles));
        foreach (var authored in spec.Ranges)
        {
            var index = ranges.FindIndex(range => string.Equals(range.Path, authored.Path, StringComparison.Ordinal));
            if (index >= 0)
            {
                ranges[index] = authored;
            }
            else
            {
                ranges.Add(authored);
            }
        }

        var payload = new CharacterPreset(
            Layer: PresetLayer.Personality,
            Roles: [spec.Role],
            Ranges: MergeExtras(spec.PresetId, ranges),
            TraitTags: spec.TraitTags,
            Attractions: null,
            Desires: null,
            Fantasies: null,
            SoftLimits: null,
            Couple: null,
            Voice: null);

        return new ContentPackEntry(
            CatalogKinds.CharacterPreset,
            spec.PresetId,
            "Global",
            spec.PresetId,
            spec.Description,
            MigrationCommon.Source(new SourceItem("generated", "AWARENESS-PROFILES-FIT.md", "D.7 " + spec.PresetId)),
            MigrationCommon.Serialize(payload));
    }

    private static ContentPackEntry Background(BackgroundSpec spec)
    {
        var payload = new CharacterPreset(
            Layer: PresetLayer.Personality,
            Roles: ["role.background"],
            Ranges: MergeExtras(spec.PresetId, new List<DimensionRange>(spec.Ranges)),
            TraitTags: spec.TraitTags,
            Attractions: null,
            Desires: null,
            Fantasies: null,
            SoftLimits: null,
            Couple: null,
            Voice: null);

        return new ContentPackEntry(
            CatalogKinds.CharacterPreset,
            spec.PresetId,
            "Global",
            spec.PresetId,
            spec.Description,
            MigrationCommon.Source(new SourceItem("generated", "B-193-DESIGN-SPEC.md", "section 4.5 " + spec.PresetId)),
            MigrationCommon.Serialize(payload));
    }

    private static IReadOnlyList<TagWeight> Weights(IReadOnlyList<string> tags)
        => tags.Select(tag => new TagWeight(tag, 1m)).ToList();

    private static void CollectCentres(
        IReadOnlyDictionary<string, int> stats,
        SortedDictionary<string, List<decimal>> centres)
    {
        foreach (var pair in stats)
        {
            if (!StatToDimensions.TryGetValue(pair.Key, out var dimensions))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"CharacterPresetConverter: the legacy stat '{pair.Key}' has no B-193 section 3.1 dimension.");
            }

            foreach (var dimension in dimensions)
            {
                if (!centres.TryGetValue(dimension, out var values))
                {
                    values = [];
                    centres[dimension] = values;
                }

                values.Add(pair.Value);
            }
        }
    }

    private static DimensionRange RangeOf(string dimension, IReadOnlyList<decimal> sourceValues)
    {
        var lowest = sourceValues[0];
        var highest = sourceValues[0];
        foreach (var value in sourceValues)
        {
            lowest = Smaller(lowest, value);
            highest = Larger(highest, value);
        }

        // B-193 section 4.1: +/-10 around a single source's centre, /-5 around a merged preset's outer centres.
        var padding = 5m;
        if (sourceValues.Count == 1)
        {
            padding = 10m;
        }

        return new DimensionRange(
            dimension,
            ClampUnit(lowest - padding),
            ClampUnit(highest + padding));
    }

    private static decimal ClampUnit(decimal value)
    {
        if (value < 0m)
        {
            return 0m;
        }

        if (value > 100m)
        {
            return 100m;
        }

        return value;
    }

    private static decimal Smaller(decimal left, decimal right)
    {
        if (left < right)
        {
            return left;
        }

        return right;
    }

    private static decimal Larger(decimal left, decimal right)
    {
        if (left > right)
        {
            return left;
        }

        return right;
    }
}
