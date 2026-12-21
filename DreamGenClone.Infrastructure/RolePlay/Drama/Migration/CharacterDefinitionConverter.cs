using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-5: the <c>CharacterDefinition</c> entries of every registered scenario's cast. Each entry binds the character's
/// identity, its presets, and its voice; the scenario row supplies the authored description, physical attributes, and
/// base stats, carried across unchanged.
/// <para>
/// The entry is resolved by IDENTITY: definition spec → the cast member's <c>agentId</c> → the scenario character whose
/// <c>Id</c> equals it. Names are never used (they are not unique). A principal cast member whose id matches no scenario
/// character, or any id that matches more than one, is a named <c>DRAMA-CFG-002</c> failure. A generated background cast
/// member with no scenario entry is valid and keeps the three fields null: absence is authored data, not an error. A
/// matched entry is carried exactly as authored — no field is borrowed from another character, even one with the same
/// name or template.
/// </para>
/// </summary>
public static class CharacterDefinitionConverter
{
    private sealed record CharacterSpec(
        string ScenarioId,
        string Id,
        CharacterIdentitySource Source,
        string? Ref,
        string AgentId,
        bool Principal,
        string Description,
        string Voice,
        IReadOnlyList<PresetOption> Personality,
        IReadOnlyList<PresetOption> SexualSelf,
        SpeechProfile SpeechProfile,
        IReadOnlyList<SpeechProfileOption>? SpeechOptions = null);

    /// <summary>
    /// D-437 (§0 rulings 2-4) / D-512 (2026-12-20) / D-525 (2026-12-21): the migrated cast's authored speech profiles —
    /// the shared rows the per-character specs reference, so the same legacy template carries the same range across
    /// scenarios. The cast spans the range: the wife starts wordless and climbs to direct wants, with a brief
    /// cock-adoration band; the charmer opens bold and adores her pussy; the background cast stays quiet and clean.
    /// D-512 maps the old speech values mechanically: the wife's Mention → Praise; the man's Compare → Adore (his
    /// pussy-adoration ladder stops at Adore); every old None stays None. D-525 restores the other man's husband
    /// reference as a separate axis: the charmer's old Compare returns as HusbandReference=Compare; every other
    /// character is None (the wife's husband reference is her cock-adoration Compare/Claim).
    /// </summary>
    private static class SpeechProfiles
    {
        public static readonly SpeechProfile QuietWife = new(0, 3, 0, 2, SpeechAdoration.Praise, SpeechHusbandReference.None);
        public static readonly SpeechProfile ConfidentCharmer = new(2, 5, 1, 3, SpeechAdoration.Adore, SpeechHusbandReference.Compare);
        public static readonly SpeechProfile WarmFriend = new(1, 3, 0, 2, SpeechAdoration.None, SpeechHusbandReference.None);
        public static readonly SpeechProfile PersonaHusband = new(1, 4, 1, 3, SpeechAdoration.None, SpeechHusbandReference.None);
        public static readonly SpeechProfile QuietHusband = new(0, 2, 0, 1, SpeechAdoration.None, SpeechHusbandReference.None);
        public static readonly SpeechProfile SociableHost = new(1, 3, 0, 1, SpeechAdoration.None, SpeechHusbandReference.None);
        public static readonly SpeechProfile WatchfulHost = new(2, 4, 0, 1, SpeechAdoration.None, SpeechHusbandReference.None);
        public static readonly SpeechProfile PartyTalker = new(2, 4, 0, 1, SpeechAdoration.None, SpeechHusbandReference.None);
        public static readonly SpeechProfile DiscreetGuest = new(0, 2, 0, 1, SpeechAdoration.None, SpeechHusbandReference.None);
        public static readonly SpeechProfile Reveller = new(2, 5, 1, 2, SpeechAdoration.None, SpeechHusbandReference.None);

        // D-437 (§0 ruling 11): the principals' per-session options — the standing profile first (the draw's likely
        // landing), then a character-consistent variant. The session-creation step offers these; "(Genesis draws)"
        // keeps the weighted draw.
        public static readonly IReadOnlyList<SpeechProfileOption> QuietWifeOptions =
            [new(QuietWife, 0.7m), new(new SpeechProfile(1, 4, 1, 3, SpeechAdoration.Praise, SpeechHusbandReference.None), 0.3m)];
        public static readonly IReadOnlyList<SpeechProfileOption> ConfidentCharmerOptions =
            [new(ConfidentCharmer, 0.7m), new(new SpeechProfile(1, 3, 0, 2, SpeechAdoration.Adore, SpeechHusbandReference.Compare), 0.3m)];
        public static readonly IReadOnlyList<SpeechProfileOption> WarmFriendOptions =
            [new(WarmFriend, 0.7m), new(new SpeechProfile(0, 2, 0, 1, SpeechAdoration.None, SpeechHusbandReference.None), 0.3m)];
        public static readonly IReadOnlyList<SpeechProfileOption> PersonaHusbandOptions =
            [new(PersonaHusband, 0.7m), new(new SpeechProfile(0, 2, 0, 1, SpeechAdoration.None, SpeechHusbandReference.None), 0.3m)];
        public static readonly IReadOnlyList<SpeechProfileOption> QuietHusbandOptions =
            [new(QuietHusband, 0.7m), new(new SpeechProfile(1, 3, 0, 2, SpeechAdoration.None, SpeechHusbandReference.None), 0.3m)];
    }

    /// <summary>The scenario row's shape, limited to the fields this converter carries.</summary>
    private sealed record ScenarioCharacter(
        string Id,
        string? TemplateId,
        string? Description,
        CharacterPhysicalAttributes? PhysicalAttributes,
        CharacterBaseStats? BaseStats);

    /// <summary>What one character's own scenario entry authors. Absent fields stay null; nothing is filled in.</summary>
    private sealed record AuthoredMaterial(
        string? Description,
        CharacterPhysicalAttributes? PhysicalAttributes,
        CharacterBaseStats? BaseStats);

    /// <summary>
    /// The scenario payload is PascalCase while <see cref="DramaJson.Options"/> is camelCase. The read side must accept
    /// the authored names; the catalog write side stays canonical camelCase.
    /// </summary>
    private static readonly JsonSerializerOptions ScenarioJsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly IReadOnlyList<CharacterSpec> Specs =
    [
        // The Party (CONTENT-S2 section 3.15). Becky and Dean bind the real legacy character templates, the husband is
        // the session persona, and the four background agents are generated scenario characters.
        new(ScenarioConversionSpecs.PartyScenarioId, "char.becky",
            CharacterIdentitySource.LegacyCharacterTemplate, "de351eb3-69d3-421a-a762-79ae8ee183ed",
            "4a3e7417-119a-4a86-a1b0-2284f9032d0b", Principal: true,
            "The wife of the Party: her stats equal the Loyal Good Wife profile (Desire 40, Restraint 85, Dominance 45, "
                + "Loyalty 95, SelfRespect 80).",
            "Warm, careful, and more tired than she lets on.",
            [new PresetOption("wife.devoted", 0.7m), new PresetOption("wife.reserved", 0.3m)],
            [new PresetOption("sexself.low-libido", 0.5m), new PresetOption("sexself.balanced", 0.5m)],
            SpeechProfiles.QuietWife,
            SpeechProfiles.QuietWifeOptions),
        new(ScenarioConversionSpecs.PartyScenarioId, "char.dean",
            CharacterIdentitySource.LegacyCharacterTemplate, "a4894571-2513-4063-9e16-ef8c4f8134ed",
            "a9e0782a-137e-4016-8e9c-d99fdc16a94e", Principal: true,
            "The other man of the Party: his stats are Desire 70, Restraint 85, Dominance 90, Loyalty 15, SelfRespect 90.",
            "Easy, amused, and used to being wanted.",
            [new PresetOption("om.charmer", 1m)],
            [new PresetOption("sexself.balanced", 0.5m), new PresetOption("sexself.high-libido", 0.5m)],
            SpeechProfiles.ConfidentCharmer,
            SpeechProfiles.ConfidentCharmerOptions),
        // E1 (2026-12-01, O-CD-7): THE SECOND OTHER MAN. Sam is a PROPER scenario character of the Party
        // (id 28d673b0-88ce-4932-a99e-65c5b4957412, role OtherMan, template 4684be8f-...), not a promoted background
        // guest: the operator confirmed the system has Becky, Ken, Dean and Sam. He is the warm, loyal counterpart to
        // Dean's charmer — the friend who listens where Dean works a room.
        new(ScenarioConversionSpecs.PartyScenarioId, "char.sam",
            CharacterIdentitySource.LegacyCharacterTemplate, "4684be8f-73d4-4599-bd9b-3369eddba7d3",
            "28d673b0-88ce-4932-a99e-65c5b4957412", Principal: true,
            "The second other man of the Party: his stats are all 50 (Desire, Restraint, Dominance, Loyalty, SelfRespect) "
            + "— an outgoing, loyal, approachable man who is easy to like.",
            "Warm, quick to laugh, and slow to be anything but kind.",
            [new PresetOption("om.nice-guy", 0.6m), new PresetOption("om.charmer", 0.4m)],
            [new PresetOption("sexself.balanced", 1m)],
            SpeechProfiles.WarmFriend,
            SpeechProfiles.WarmFriendOptions),
        new(ScenarioConversionSpecs.PartyScenarioId, "char.party-husband",            CharacterIdentitySource.Persona, "51923303-fe6a-4e65-a657-bfa1b5995f71",
            "e5043e83-e414-4ced-9f79-239623df0ab3", Principal: true,
            "The husband: the session persona, controllable by the engine or the operator (B-193 section 3.1).",
            "Attentive where he can be, elsewhere when it matters.",
            [
                new PresetOption("husband.caring", 1m), new PresetOption("husband.controlling", 1m),
                new PresetOption("husband.inexperienced", 1m), new PresetOption("husband.resentful", 1m),
                new PresetOption("husband.distracted", 1m), new PresetOption("husband.oblivious", 1m),
                new PresetOption("husband.confident", 1m), new PresetOption("husband.watchful", 1m),
                // S4: the four legacy husband archetypes are ranges over the same dimensions, and these three are the
                // rows no shipped preset covered (the fourth, the oblivious husband, is above). They are reachable, at a
                // low weight, so a Party session can draw one without the archetypes dominating the draft.
                // HUSBAND-DISPOSITION (2026-11-21): the fifth point is the humiliation-high region the two new
                // dimensions need; it is the only preset whose `disposition.humiliation` band reaches the extreme
                // register, so it is reachable at the same low weight and never dominates a draft.
                new PresetOption("husband.observer", 0.5m), new PresetOption("husband.proud", 0.5m),
                new PresetOption("husband.participant", 0.5m), new PresetOption("husband.yielding", 0.5m),
            ],
            [
                new PresetOption("sexself.low-libido", 1m), new PresetOption("sexself.balanced", 1m),
                new PresetOption("sexself.high-libido", 1m),
            ],
            SpeechProfiles.PersonaHusband,
            SpeechProfiles.PersonaHusbandOptions),
        new(ScenarioConversionSpecs.PartyScenarioId, "char.host",
            CharacterIdentitySource.ScenarioCharacter, "host", "host", Principal: false,
            "The Party's host: sociable and attentive to the guests.",
            "A good host: drinks topped up, everyone included.",
            [new PresetOption("bg.host", 1m)],
            [new PresetOption("sexself.balanced", 1m)],
            SpeechProfiles.SociableHost),
        new(ScenarioConversionSpecs.PartyScenarioId, "char.guest-1",
            CharacterIdentitySource.ScenarioCharacter, "guest-1", "guest-1", Principal: false,
            "A Party guest: sociable and not very discreet.",
            "Talks first and thinks about who is listening later.",
            [new PresetOption("bg.guest", 1m)],
            [new PresetOption("sexself.balanced", 1m)],
            SpeechProfiles.PartyTalker),
        new(ScenarioConversionSpecs.PartyScenarioId, "char.guest-2",
            CharacterIdentitySource.ScenarioCharacter, "guest-2", "guest-2", Principal: false,
            "A Party guest: perceptive and discreet.",
            "Notices everything and says almost none of it.",
            [new PresetOption("bg.observant-friend", 1m)],
            [new PresetOption("sexself.balanced", 1m)],
            SpeechProfiles.DiscreetGuest),
        new(ScenarioConversionSpecs.PartyScenarioId, "char.guest-3",
            CharacterIdentitySource.ScenarioCharacter, "guest-3", "guest-3", Principal: false,
            "A Party guest: low impulse control, and drinks.",
            "Loud, generous, and three drinks ahead of everyone.",
            [new PresetOption("bg.reveller", 1m)],
            [new PresetOption("sexself.balanced", 1m)],
            SpeechProfiles.Reveller),

        // Campground Intimacy: the wife, the husband and the other man bind the legacy templates the scenario row names;
        // the two park neighbours are generated supporting cast, so their descriptive fields stay null.
        new(ScenarioConversionSpecs.CampgroundScenarioId, "char.campground-becky",
            CharacterIdentitySource.LegacyCharacterTemplate, "de351eb3-69d3-421a-a762-79ae8ee183ed",
            ScenarioConversionSpecs.CampgroundBeckyAgent, Principal: true,
            "The wife at the campground: a good, loving woman, prone to second-guessing, in a marriage whose physical "
                + "side is rare and unsatisfying.",
            "Kind, careful, and quietly unsatisfied.",
            [new PresetOption("wife.devoted", 0.7m), new PresetOption("wife.reserved", 0.3m)],
            [new PresetOption("sexself.low-libido", 0.6m), new PresetOption("sexself.balanced", 0.4m)],
            SpeechProfiles.QuietWife,
            SpeechProfiles.QuietWifeOptions),
        new(ScenarioConversionSpecs.CampgroundScenarioId, "char.campground-ken",
            CharacterIdentitySource.LegacyCharacterTemplate, "51923303-fe6a-4e65-a657-bfa1b5995f71",
            ScenarioConversionSpecs.CampgroundKenAgent, Principal: true,
            "The husband at the campground: a quiet, reserved man who has grown complacent and stopped trying, and who "
                + "has not noticed what his marriage has become.",
            "Quiet, easy-going, and slow to notice.",
            [
                new PresetOption("husband.oblivious", 0.45m), new PresetOption("husband.distracted", 0.3m),
                new PresetOption("husband.caring", 0.25m),
            ],
            [new PresetOption("sexself.low-libido", 1m)],
            SpeechProfiles.QuietHusband,
            SpeechProfiles.QuietHusbandOptions),
        new(ScenarioConversionSpecs.CampgroundScenarioId, "char.campground-dean",
            CharacterIdentitySource.LegacyCharacterTemplate, "a4894571-2513-4063-9e16-ef8c4f8134ed",
            ScenarioConversionSpecs.CampgroundDeanAgent, Principal: true,
            "The other man at the campground: confident, flirtatious, and opportunistic; he backs off when he meets "
                + "resistance and changes tactics rather than forcing anything.",
            "Easy, amused, and used to being wanted.",
            [new PresetOption("om.charmer", 1m)],
            [new PresetOption("sexself.balanced", 0.5m), new PresetOption("sexself.high-libido", 0.5m)],
            SpeechProfiles.ConfidentCharmer,
            SpeechProfiles.ConfidentCharmerOptions),
        new(ScenarioConversionSpecs.CampgroundScenarioId, "char.campground-host",
            CharacterIdentitySource.ScenarioCharacter, "park-host", "park-host", Principal: false,
            "The campground's park host: runs the little office, knows every arrival, and keeps an eye on the loop.",
            "Practical, watchful, and fond of a long conversation at the fire.",
            [new PresetOption("bg.host", 1m)],
            [new PresetOption("sexself.balanced", 1m)],
            SpeechProfiles.WatchfulHost),
        new(ScenarioConversionSpecs.CampgroundScenarioId, "char.campground-neighbor",
            CharacterIdentitySource.ScenarioCharacter, "park-neighbor", "park-neighbor", Principal: false,
            "A retired seasonal neighbour: friendly, always tinkering, and glad of company.",
            "Easy company, a dry joke, and no hurry to be anywhere.",
            [new PresetOption("bg.observant-friend", 1m)],
            [new PresetOption("sexself.balanced", 1m)],
            SpeechProfiles.SociableHost),
    ];

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
        => await ConvertAsync(connection, null, ct).ConfigureAwait(false);

    /// <summary>
    /// Converts the specs of the named scenarios (every spec when <paramref name="scenarioIds"/> is null). The overload
    /// lets a test convert one scenario against a fixture database without inserting every registered row; production
    /// conversion passes null.
    /// </summary>
    internal static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(
        SqliteConnection connection,
        IReadOnlyList<string>? scenarioIds,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();

        var selected = SelectSpecs(scenarioIds);
        var charactersByScenario = new Dictionary<string, IReadOnlyList<ScenarioCharacter>>(StringComparer.Ordinal);
        foreach (var spec in selected)
        {
            if (!charactersByScenario.ContainsKey(spec.ScenarioId))
            {
                charactersByScenario[spec.ScenarioId] = await LoadScenarioCharactersAsync(connection, spec.ScenarioId, ct)
                    .ConfigureAwait(false);
            }
        }

        var entries = new List<ContentPackEntry>(selected.Count);
        foreach (var spec in selected)
        {
            entries.Add(Convert(spec, charactersByScenario[spec.ScenarioId]));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static IReadOnlyList<CharacterSpec> SelectSpecs(IReadOnlyList<string>? scenarioIds)
    {
        if (scenarioIds is null || scenarioIds.Count == 0)
        {
            return Specs;
        }

        var wanted = new HashSet<string>(scenarioIds, StringComparer.Ordinal);
        var selected = new List<CharacterSpec>(Specs.Count);
        foreach (var spec in Specs)
        {
            if (wanted.Contains(spec.ScenarioId))
            {
                selected.Add(spec);
            }
        }

        if (selected.Count == 0)
        {
            throw ConfigError(
                "none of the requested scenarios (" + string.Join(", ", scenarioIds) + ") has a character-definition "
                + "conversion.");
        }

        return selected;
    }

    /// <summary>
    /// Reads the scenario row's <c>Characters</c> array. The row is configuration, not a fallback source: when it or
    /// its array is missing there is nothing to convert and the run fails with the documented diagnostic.
    /// </summary>
    private static async Task<IReadOnlyList<ScenarioCharacter>> LoadScenarioCharactersAsync(
        SqliteConnection connection,
        string scenarioId,
        CancellationToken ct)
    {
        string? payloadJson;
        await using (var select = connection.CreateCommand())
        {
            select.CommandText = "SELECT PayloadJson FROM Scenarios WHERE Id = $scenarioId;";
            select.Parameters.AddWithValue("$scenarioId", scenarioId);
            payloadJson = await select.ExecuteScalarAsync(ct).ConfigureAwait(false) as string;
        }

        if (string.IsNullOrWhiteSpace(payloadJson))
        {
            throw ConfigError(
                $"the scenario row '{scenarioId}' was not found, so the cast's authored description, physical "
                + "attributes, and base stats cannot be read.");
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(payloadJson);
        }
        catch (JsonException ex)
        {
            throw ConfigError(
                $"the scenario row '{scenarioId}' has a PayloadJson that is not valid JSON: " + ex.Message);
        }

        using (document)
        {
            if (!document.RootElement.TryGetProperty("Characters", out var array)
                || array.ValueKind != JsonValueKind.Array)
            {
                throw ConfigError(
                    $"the scenario row '{scenarioId}' has no 'Characters' array, so the cast's authored material "
                    + "cannot be read.");
            }

            var characters = new List<ScenarioCharacter>();
            foreach (var element in array.EnumerateArray())
            {
                var character = element.Deserialize<ScenarioCharacter>(ScenarioJsonOptions);
                if (character is null || string.IsNullOrWhiteSpace(character.Id))
                {
                    throw ConfigError($"the scenario row '{scenarioId}' has a character entry with no 'Id'.");
                }

                characters.Add(character);
            }

            return characters;
        }
    }

    private static ContentPackEntry Convert(
        CharacterSpec spec,
        IReadOnlyList<ScenarioCharacter> scenarioCharacters)
    {
        var authored = ResolveAuthored(spec, scenarioCharacters);

        var payload = new CharacterDefinition(
            Identity: new CharacterIdentity(spec.Source, spec.Ref),
            Presets: new CharacterPresets(
                Personality: new PresetOptions(spec.Personality),
                SexualSelf: new PresetOptions(spec.SexualSelf),
                Circumstance: null),
            Narrow: null,
            HardLimits: [],
            StatedFacts: [],
            Voice: spec.Voice,
            Description: authored.Description,
            PhysicalAttributes: authored.PhysicalAttributes,
            BaseStats: authored.BaseStats,
            SpeechProfile: spec.SpeechProfile,
            SpeechOptions: spec.SpeechOptions);

        return new ContentPackEntry(
            CatalogKinds.CharacterDefinition,
            spec.Id,
            "Global",
            spec.Id,
            spec.Description,
            Source(spec),
            MigrationCommon.Serialize(payload));
    }

    private static string Source(CharacterSpec spec)
    {
        if (string.Equals(spec.ScenarioId, ScenarioConversionSpecs.PartyScenarioId, StringComparison.Ordinal))
        {
            return MigrationCommon.Source(new SourceItem("generated", "CONTENT-S2.md", "section 3.15 " + spec.Id));
        }

        return MigrationCommon.Source(
            new SourceItem("generated", "CONTENT-MIGRATION-PLAN.md", "section 7 Campground cast " + spec.Id),
            new SourceItem(
                "legacy",
                "Scenarios#" + spec.ScenarioId,
                "Characters[].Description, PhysicalAttributes, BaseStats"));
    }

    /// <summary>
    /// Carries exactly the fields the character's own scenario entry has. The id is the identity: the spec names the
    /// scenario character in <see cref="CharacterSpec.AgentId"/>, so that is what is matched — never <c>Name</c>, which
    /// is not unique.
    /// </summary>
    private static AuthoredMaterial ResolveAuthored(
        CharacterSpec spec,
        IReadOnlyList<ScenarioCharacter> scenarioCharacters)
    {
        var matches = new List<ScenarioCharacter>(1);
        foreach (var character in scenarioCharacters)
        {
            if (string.Equals(character.Id, spec.AgentId, StringComparison.OrdinalIgnoreCase))
            {
                matches.Add(character);
            }
        }

        if (matches.Count == 0)
        {
            if (spec.Principal)
            {
                throw ConfigError(
                    $"cast member '{spec.AgentId}' for character definition '{spec.Id}' is a principal and the "
                    + $"scenario row '{spec.ScenarioId}' has no character with that id.");
            }

            // A generated background character has no scenario-authored entry; that is a valid character, and its
            // description, physical attributes, and base stats stay null rather than being invented.
            return new AuthoredMaterial(null, null, null);
        }

        if (matches.Count > 1)
        {
            throw ConfigError(
                $"cast member '{spec.AgentId}' for character definition '{spec.Id}' matches {matches.Count} "
                + $"characters in the scenario row '{spec.ScenarioId}'; the id must identify exactly one character.");
        }

        var matched = matches[0];
        if (!string.IsNullOrWhiteSpace(matched.TemplateId)
            && !string.IsNullOrWhiteSpace(spec.Ref)
            && !string.Equals(matched.TemplateId, spec.Ref, StringComparison.OrdinalIgnoreCase))
        {
            throw ConfigError(
                $"scenario character '{matched.Id}' has TemplateId '{matched.TemplateId}' but character definition "
                + $"'{spec.Id}' declares identity.ref '{spec.Ref}'; the id does not identify the person the definition "
                + "describes.");
        }

        return new AuthoredMaterial(matched.Description, matched.PhysicalAttributes, matched.BaseStats);
    }

    private static DramaConfigurationException ConfigError(string reason)
        => new("DRAMA-CFG-002", "CharacterDefinition: " + reason);
}
