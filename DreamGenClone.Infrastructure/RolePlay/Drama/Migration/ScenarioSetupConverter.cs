using System.Text.Json;
using DreamGenClone.Application.StoryAnalysis;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-5: every registered scenario's <c>ScenarioSetup</c> entry (scope <c>Scenario:&lt;id&gt;</c>, entry id = the
/// scenario id). The engine-facing bindings (cast definitions, locations and their privacy/adjacency, start presence,
/// tendencies, session defaults, prologue aspects) come from <see cref="ScenarioConversionSpecs"/>; everything the
/// scenario row authors (cast names and roles, location prose, the opening, plot and setting) is read from that row and
/// never guessed. A missing row, a principal character, an authored location, or an opening is a named
/// <c>DRAMA-CFG-002</c> failure.
/// <para>
/// The authored opening is carried into the setup (<c>openingTitle</c>, <c>openingText</c>, <c>openingLocationId</c>,
/// <c>openingGuidanceText</c>) so the prologue can establish the authored situation instead of inventing one. It is
/// read from the same row as the premise; more than one authored opening with no selection rule is a named failure,
/// never a silent pick.
/// </para>
/// </summary>
public static class ScenarioSetupConverter
{
    /// <summary>The Party scenario id (kept for callers that address the long-standing scenario directly).</summary>
    public const string ScenarioId = ScenarioConversionSpecs.PartyScenarioId;

    /// <summary>Campground Intimacy's scenario id.</summary>
    public const string CampgroundScenarioId = ScenarioConversionSpecs.CampgroundScenarioId;

    /// <summary>
    /// A5-02: what is true of The Party's setting at EVERY beat, not only in the prologue. The authored opening is a
    /// prologue must-include only, so without this the "party has just begun" situation is gone by step 2 and the next
    /// scene writes the party as ending. Kept to one short sentence pair because it is rendered in every render prompt.
    /// <para>
    /// THE ARRIVAL PROLOGUE (2026-11-23): the anchor no longer says the couple are upstairs in the guest room — that one
    /// sentence was the setting the measured night kept writing even after the prologue, and it is the room the three
    /// were stranded in. The anchor now says what the night is: the couple have just arrived and the party is going on.
    /// </para>
    /// </summary>
    internal const string PartySettingAnchor =
        "The party has just begun; guests are arriving; Ken and Becky have just got there with their bags and are "
        + "staying the night. The party is going on in the living room, and the garden, the kitchen, the game room and "
        + "the hot tub are all part of it.";

    /// <summary>
    /// A5-02: The Campground's standing setting. Deliberately says nothing about how many days in: the timeframe starts
    /// the session at 09:00 on day 1 of the 14-day span while the authored opening says they have already been there
    /// several days (reported as an authored-field contradiction), so the anchor states only the place and the season.
    /// </summary>
    internal const string CampgroundSettingAnchor =
        "The campground in the midsummer heat: Ken and Becky have the trailer to themselves, the days are long and "
        + "unstructured, and the beach, the showers and the communal fire pit are a short walk through the trees.";

    /// <summary>
    /// FINISH-SYSTEM-DESIGN decision 12 / S1b: the scene END predicate, authored ONCE as pack data (no code constant, no
    /// new content kind). It is HER terms only until S4 (decision 16): <c>agent(other).affect.arousal</c> has no writer
    /// after genesis, so a male term would make the boundary depend on a draw that never moves.
    /// <para>
    /// The shipped numbers, which the boundary tests pin: wife arousal 25 / oversensitivity 0 does NOT close; wife arousal
    /// 20 / oversensitivity 0 DOES.
    /// </para>
    /// </summary>
    internal const string SceneSatiety =
        "agent(wife).affect.oversensitivity >= 75 or agent(wife).affect.arousal <= 20"
        // THE CHEATING GRADIENT (2026-11-23): a hand or mouth finish ENDS the encounter. The operator's model is that
        // those acts stand as complete scenes, not as rungs on the way to intercourse - so the boundary closes the scene
        // on the step that commits one, and the escalation reservation treats that finish as the scene's ceiling (see
        // StoryletSelector.EscalationReservationCeilingReached). `beats_since(...) == 0` is "committed this step", the
        // non-temporal read: a finish from an earlier beat leaves a later scene alone. Her own finish counts as well as
        // his; grinding and penetrative deliberately do not (they were never the lesser acts).
        + " or beats_since(fact('finish', {a: other, act: 'manual'}), none: 9999) == 0"
        + " or beats_since(fact('finish', {a: other, act: 'oral'}), none: 9999) == 0"
        + " or beats_since(fact('finish', {a: wife, act: 'manual'}), none: 9999) == 0"
        + " or beats_since(fact('finish', {a: wife, act: 'oral'}), none: 9999) == 0";

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(
        SqliteConnection connection,
        CancellationToken ct)
        => await ConvertAsync(connection, ScenarioConversionSpecs.All, ct).ConfigureAwait(false);

    /// <summary>
    /// Converts the named scenarios. The overload exists so a test can convert one scenario against a fixture database
    /// without having to insert every registered row; production conversion always passes every registered spec.
    /// </summary>
    internal static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(
        SqliteConnection connection,
        IReadOnlyList<string> scenarioIds,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(scenarioIds);

        var specs = new List<ScenarioConversionSpec>(scenarioIds.Count);
        foreach (var scenarioId in scenarioIds)
        {
            specs.Add(ScenarioConversionSpecs.Require(scenarioId));
        }

        return await ConvertAsync(connection, specs, ct).ConfigureAwait(false);
    }

    private static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(
        SqliteConnection connection,
        IReadOnlyList<ScenarioConversionSpec> specs,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(specs);

        var entries = new List<ContentPackEntry>(specs.Count);
        foreach (var spec in specs)
        {
            entries.Add(await ConvertOneAsync(connection, spec, ct).ConfigureAwait(false));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static async Task<ContentPackEntry> ConvertOneAsync(
        SqliteConnection connection,
        ScenarioConversionSpec spec,
        CancellationToken ct)
    {
        var row = await LoadRowAsync(connection, spec.ScenarioId, ct).ConfigureAwait(false);
        var opening = SelectOpening(spec.ScenarioId, row);
        var cast = BuildCast(spec, row);
        var locations = BuildLocations(spec, row);
        var presence = BuildPresence(spec, cast);
        var premise = BuildPremise(spec, row);

        // THE ARRIVAL PROLOGUE (2026-11-23): the authored opening text can be overridden by the spec, because the legacy
        // row's opening (upstairs in the guest room) is exactly the situation the measured default night could not leave.
        // The override is authored data, never a runtime special case: a scenario with no override keeps its row's
        // opening verbatim, and the prologue's PLACE needs no override (the Party's row names none, so the prologue opens
        // where the first principal starts).
        var openingText = spec.OpeningTextOverride is { } overrideText ? overrideText : opening.Text;

        var payload = new ScenarioSetup(
            TimeframeId: spec.TimeframeId,
            WritingStyleId: spec.WritingStyleId,
            Cast: cast,
            Pairs: spec.Pairs.Select(pair => new PairDefinition(pair.A, pair.B, null, [])).ToList(),
            Couples: spec.Couples
                .Select(couple => new CoupleDefinition(
                    couple.A,
                    couple.B,
                    new PresetOptions(couple.Marriage),
                    couple.Stated))
                .ToList(),
            Arrangement: null,
            Locations: locations,
            StartPresence: presence,
            OpeningStoryletIds: spec.OpeningStoryletIds,
            Tendencies: spec.Tendencies
                .Select(tendency => new TendencyWeight(tendency.TendencyId, tendency.Weight))
                .ToList(),
            BoundaryRuleIds: spec.BoundaryRuleIds,
            SessionDefaults: spec.SessionDefaults,
            SettingAnchor: SettingAnchorOf(spec),
            Premise: premise,
            OpeningTitle: opening.Title,
            OpeningText: openingText,
            OpeningLocationId: opening.LocationId,
            OpeningGuidanceText: opening.Guidance,
            PrologueAspects: spec.PrologueAspects,
            // S1b: the scene end predicate travels with the scenario, so a scenario can tune it; both registered
            // scenarios currently author the shipped her-terms-only expression.
            SceneSatiety: SceneSatiety,
            // S2: the ambient environments and the always-matching default (declared last).
            Environments: BuildEnvironments(spec),
            DefaultEnvironmentId: spec.DefaultEnvironmentId,
            // THE PARTY AS CONCURRENT ARENAS (2026-11-23): the evening's timetable. Absent (not empty) for a scenario that
            // declares none, so that scenario's payload is byte-identical to the pre-arena shape.
            Activities: BuildActivities(spec));

        return new ContentPackEntry(
            CatalogKinds.ScenarioSetup,
            spec.ScenarioId,
            "Scenario:" + spec.ScenarioId,
            spec.Title,
            spec.Description,
            Source(spec),
            MigrationCommon.Serialize(payload));
    }

    /// <summary>
    /// A5-02: the scenario's required standing setting anchor. It is authored per scenario and never derived from
    /// another field; a registered scenario with none is a named failure rather than a prompt that invents its setting.
    /// </summary>
    private static string SettingAnchorOf(ScenarioConversionSpec spec)
    {
        if (string.Equals(spec.ScenarioId, ScenarioConversionSpecs.PartyScenarioId, StringComparison.Ordinal))
        {
            return PartySettingAnchor;
        }

        if (string.Equals(spec.ScenarioId, ScenarioConversionSpecs.CampgroundScenarioId, StringComparison.Ordinal))
        {
            return CampgroundSettingAnchor;
        }

        throw ConfigError(
            $"scenario '{spec.ScenarioId}' has no authored setting anchor; every scenario's setup must carry one, and "
            + "the conversion never invents or defaults it.");
    }

    private static string Source(ScenarioConversionSpec spec)
    {
        if (string.Equals(spec.ScenarioId, ScenarioConversionSpecs.PartyScenarioId, StringComparison.Ordinal))
        {
            return MigrationCommon.Source(
                new SourceItem("generated", "CONTENT-S2.md", "section 2 The Party"),
                new SourceItem(
                    "legacy",
                    "Scenarios#" + spec.ScenarioId,
                    "Openings[0], OpeningGuidanceText, Plot.Goals and Plot.Conflicts"));
        }

        return MigrationCommon.Source(
            new SourceItem("generated", "CONTENT-MIGRATION-PLAN.md", "section 7 Campground setting content"),
            new SourceItem(
                "legacy",
                "Scenarios#" + spec.ScenarioId,
                "Characters, Locations, Openings[0], OpeningGuidanceText, Plot, Setting, DefaultPersonaCharacterId"));
    }

    /// <summary>
    /// The setup's cast. A principal must name a character of the scenario row (GEN-011 at session creation would
    /// otherwise fail later); a background member may be generated and carries the spec's authored name. The engine
    /// role is derived from the row's legacy role, and it must be the role the character definition was written for.
    /// </summary>
    private static IReadOnlyList<CastMember> BuildCast(ScenarioConversionSpec spec, ScenarioRow row)
    {
        var characters = row.Characters;
        if (characters is null || characters.Count == 0)
        {
            throw ConfigError(
                $"scenario '{spec.ScenarioId}' authors no characters, so its cast cannot be derived.");
        }

        var cast = new List<CastMember>(spec.Cast.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var member in spec.Cast)
        {
            if (!seen.Add(member.AgentId))
            {
                throw ConfigError(
                    $"scenario '{spec.ScenarioId}' declares cast member '{member.AgentId}' more than once.");
            }

            ScenarioCharacterRow? matched = null;
            foreach (var character in characters)
            {
                if (string.Equals(character.Id, member.AgentId, StringComparison.OrdinalIgnoreCase))
                {
                    matched = character;
                    break;
                }
            }

            if (matched is null)
            {
                if (member.Principal)
                {
                    throw ConfigError(
                        $"scenario '{spec.ScenarioId}' has no character '{member.AgentId}' for principal cast member "
                        + $"'{member.CharacterDefinitionId}'; the setup would bind an agent the scenario does not have.");
                }

                if (string.IsNullOrWhiteSpace(member.BackgroundDisplayName))
                {
                    throw ConfigError(
                        $"background cast member '{member.AgentId}' of scenario '{spec.ScenarioId}' has no authored "
                        + "display name and no scenario character to read one from.");
                }

                if (!string.Equals(
                        CharacterRoleCatalog.Normalize(member.ExpectedLegacyRole),
                        CharacterRoleCatalog.BackgroundCharacters,
                        StringComparison.Ordinal))
                {
                    throw ConfigError(
                        $"cast member '{member.AgentId}' of scenario '{spec.ScenarioId}' is not a background member "
                        + "but the scenario row has no character with that id.");
                }

                cast.Add(new CastMember(
                    member.AgentId,
                    member.BackgroundDisplayName.Trim(),
                    member.CharacterDefinitionId,
                    ScenarioConversionSpecs.BackgroundRole,
                    CastControl.Engine,
                    member.Principal,
                    []));
                continue;
            }

            var legacyRole = CharacterRoleCatalog.Normalize(matched.Role);
            if (!string.Equals(legacyRole, CharacterRoleCatalog.Normalize(member.ExpectedLegacyRole), StringComparison.Ordinal))
            {
                throw ConfigError(
                    $"character '{matched.Id}' of scenario '{spec.ScenarioId}' has legacy role '{matched.Role}' but cast "
                    + $"member '{member.CharacterDefinitionId}' is authored for '{member.ExpectedLegacyRole}'.");
            }

            var displayName = string.IsNullOrWhiteSpace(matched.Name) ? "(unnamed character)" : matched.Name.Trim();
            cast.Add(new CastMember(
                member.AgentId,
                displayName,
                member.CharacterDefinitionId,
                EngineRole(legacyRole, spec.ScenarioId, matched.Id),
                CastControl.Engine,
                member.Principal,
                []));
        }

        return cast;
    }

    /// <summary>
    /// OPERATOR RULING B (2026-11-30): the pack's locations[] carries only DRAMA-ONLY places - places with no asset
    /// row. Asset-backed places (everything The Party and the Campground link) are authored on their Asset Manager
    /// location nodes and projected by DramaLocationsProjector; they are no longer converted into the pack. A spec
    /// that authors a drama-only place still authors all six affordances and the owner role (RequireAffordance below):
    /// a drama-only place has no asset to carry them.
    /// </summary>
    private static IReadOnlyList<LocationDefinition> BuildLocations(ScenarioConversionSpec spec, ScenarioRow row)
    {
        var legacyLocations = row.Locations;
        var locations = new List<LocationDefinition>(spec.Locations.Count);

        foreach (var location in spec.Locations)
        {
            string label;
            string description;
            if (location.Description is not null)
            {
                label = location.Label
                    ?? throw ConfigError($"location '{location.Id}' of scenario '{spec.ScenarioId}' has no label.");
                description = location.Description;
            }
            else
            {
                ScenarioLocationRow? matched = null;
                if (legacyLocations is not null)
                {
                    foreach (var legacy in legacyLocations)
                    {
                        if (string.Equals(legacy.Id, location.LegacyLocationId, StringComparison.OrdinalIgnoreCase))
                        {
                            matched = legacy;
                            break;
                        }
                    }
                }

                if (matched is null)
                {
                    throw ConfigError(
                        $"scenario '{spec.ScenarioId}' has no location '{location.LegacyLocationId}' for setup "
                        + $"location '{location.Id}'.");
                }

                label = string.IsNullOrWhiteSpace(matched.Name)
                    ? location.Label
                        ?? throw ConfigError(
                            $"location '{matched.Id}' of scenario '{spec.ScenarioId}' has no name and the setup "
                            + $"location '{location.Id}' has no label.")
                    : matched.Name.Trim();
                description = Normalize(matched.Description);
                if (string.IsNullOrWhiteSpace(description))
                {
                    throw ConfigError(
                        $"location '{matched.Id}' of scenario '{spec.ScenarioId}' has no description; the setup "
                        + $"location '{location.Id}' has nothing to render.");
                }
            }

            locations.Add(new LocationDefinition(
                location.Id,
                label,
                location.LegacyLocationId,
                location.Privacy,
                location.Adjacent,
                description,
                // S2 (SCENE-FRAMING DESIGN E.1(a)): the six place affordances are authored on every location spec. A spec
                // that leaves one out is a named conversion failure - never a default, because a defaulted affordance is
                // a place the scene brief silently mis-reads.
                Surfaces: RequireAffordance(spec, location.Id, "surfaces", location.Surfaces),
                UndressLimit: RequireAffordance(spec, location.Id, "undressLimit", location.UndressLimit),
                Facilities: RequireAffordance(spec, location.Id, "facilities", location.Facilities),
                Sound: RequireAffordance(spec, location.Id, "sound", location.Sound),
                WalkIn: location.WalkIn
                    ?? throw ConfigError(
                        $"location '{location.Id}' of scenario '{spec.ScenarioId}' authors no walk-in reading; the place "
                        + "affordances are required and never defaulted."),
                Opportunity: RequireAffordance(spec, location.Id, "opportunity", location.Opportunity),
                // 2026-11-21: whose room the place is. Required like the six affordances, because the escalation's
                // private relocation ranks the place by suitability for the affair and an absent owner would be a guess.
                OwnerRole: RequireAffordance(spec, location.Id, "ownerRole", location.OwnerRole)));
        }

        return locations;
    }

    /// <summary>
    /// THE PARTY AS CONCURRENT ARENAS (2026-11-23). A spec with none produces a null list (the field is absent from the
    /// payload). A spec that authors a ROLE the cast does not have is a named failure here; a schedule that names a
    /// PLACE the scenario does not have is the projection's to catch (operator ruling B, 2026-11-30: the converter
    /// cannot see the linked assets, so DramaLocationsProjector validates each activity's place against the projected
    /// asset set at session creation and fails by name).
    /// </summary>
    private static IReadOnlyList<ActivityArena>? BuildActivities(ScenarioConversionSpec spec)
    {
        if (spec.Activities is null || spec.Activities.Count == 0)
        {
            return null;
        }

        var activities = new List<ActivityArena>(spec.Activities.Count);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var castRoles = new HashSet<string>(StringComparer.Ordinal);
        foreach (var member in spec.Cast)
        {
            castRoles.Add(EngineRoleOf(member));
        }

        // OPERATOR RULING B (2026-11-30): the arena's PLACE is no longer checkable here. The places are the asset
        // tree's to declare now - the pack's locations[] carries only drama-only places - and the converter cannot
        // see the linked assets. DramaLocationsProjector validates every activity's place against the projected asset
        // set at session creation and fails by name (DRAMA-CFG-002). The ROLE half of the check stays: the cast is
        // pack-authored, so a schedule expecting a role nobody can fill is still a conversion failure.
        foreach (var activity in spec.Activities)
        {
            if (!ids.Add(activity.Id))
            {
                throw ConfigError(
                    $"scenario '{spec.ScenarioId}' declares activity '{activity.Id}' more than once.");
            }

            foreach (var role in activity.ExpectedRoles)
            {
                if (string.Equals(role, "guests", StringComparison.Ordinal) || castRoles.Contains(role))
                {
                    continue;
                }

                throw ConfigError(
                    $"scenario '{spec.ScenarioId}' schedules activity '{activity.Id}' expecting '{role}', which is "
                    + "neither a cast role nor the ambient role 'guests'.");
            }

            activities.Add(new ActivityArena(
                activity.Id,
                activity.Label,
                activity.LocationId,
                activity.OpenMinute,
                activity.CloseMinute,
                activity.ExpectedRoles,
                activity.Tags,
                activity.Draw,
                activity.PassProse));
        }

        return activities;
    }

    /// <summary>The engine role a cast spec binds (the same mapping the converted setup uses).</summary>
    private static string EngineRoleOf(ScenarioCastSpec member)
    {
        if (string.Equals(member.ExpectedLegacyRole, CharacterRoleCatalog.Wife, StringComparison.Ordinal))
        {
            return "wife";
        }

        if (string.Equals(member.ExpectedLegacyRole, CharacterRoleCatalog.Husband, StringComparison.Ordinal))
        {
            return "husband";
        }

        if (string.Equals(member.ExpectedLegacyRole, CharacterRoleCatalog.TheOtherMan, StringComparison.Ordinal))
        {
            return "other";
        }

        return "background";
    }

    /// <summary>One authored affordance, or a named conversion failure when the spec leaves it out.</summary>
    private static T RequireAffordance<T>(ScenarioConversionSpec spec, string locationId, string field, T? value)
        where T : class
        => value ?? throw ConfigError(
            $"location '{locationId}' of scenario '{spec.ScenarioId}' authors no '{field}'; the place affordances are "
            + "required and never defaulted (SCENE-FRAMING DESIGN E.1(a)).");

    /// <summary>
    /// S2 (SCENE-FRAMING DESIGN E.1(b)): the scenario's environment declarations. A scenario with none, or with a default
    /// that is not the last declaration, is a named conversion failure: the frame never falls back to a silent default.
    /// </summary>
    private static IReadOnlyList<ScenarioEnvironment> BuildEnvironments(ScenarioConversionSpec spec)
    {
        var specs = spec.Environments;
        if (specs is null || specs.Count == 0)
        {
            throw ConfigError(
                $"scenario '{spec.ScenarioId}' declares no environments; every scene happens in one, and the frame does not "
                + "invent an ambient state.");
        }

        var environments = new List<ScenarioEnvironment>(specs.Count);
        foreach (var environment in specs)
        {
            environments.Add(new ScenarioEnvironment(
                environment.Id,
                environment.Label,
                environment.Traffic,
                environment.Discretion,
                environment.Opportunity,
                environment.When,
                environment.Description));
        }

        var defaultId = spec.DefaultEnvironmentId;
        if (string.IsNullOrWhiteSpace(defaultId)
            || !string.Equals(environments[^1].Id, defaultId, StringComparison.Ordinal))
        {
            throw ConfigError(
                $"scenario '{spec.ScenarioId}' declares default environment '{defaultId ?? "(none)"}', which is not its last "
                + "declared environment; the always-matching default must come last because the first match wins.");
        }

        return environments;
    }

    /// <summary>
    /// Start presence for every cast member. Every member must have a place (the prologue resolves its principals'
    /// start locations). OPERATOR RULING B (2026-11-30): the places are the asset tree's to declare now - the pack's
    /// locations[] carries only drama-only places - so the membership check that used to live here moved to the
    /// projection, which builds the real place set from the linked assets and fails by name (DRAMA-CFG-002) when a
    /// presence id names a place the scenario does not have. The cast checks stay: duplicate presence entries and
    /// cast members with no start place are pack-authored facts.
    /// </summary>
    private static IReadOnlyList<Presence> BuildPresence(
        ScenarioConversionSpec spec,
        IReadOnlyList<CastMember> cast)
    {
        var castIds = new HashSet<string>(cast.Select(member => member.AgentId), StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<Presence>(cast.Count);
        foreach (var item in spec.StartPresence)
        {
            if (!seen.Add(item.AgentId))
            {
                throw ConfigError(
                    $"scenario '{spec.ScenarioId}' declares start presence for agent '{item.AgentId}' more than once.");
            }

            if (!castIds.Contains(item.AgentId))
            {
                throw ConfigError(
                    $"scenario '{spec.ScenarioId}' declares start presence for '{item.AgentId}', which is not a cast "
                    + "member.");
            }

            result.Add(new Presence(item.AgentId, item.LocationId));
        }

        foreach (var member in cast)
        {
            if (!seen.Contains(member.AgentId))
            {
                throw ConfigError(
                    $"scenario '{spec.ScenarioId}' casts '{member.AgentId}' with no start location.");
            }
        }

        return result;
    }

    /// <summary>
    /// The premise: the spec's authored overrides where it has them (The Party), otherwise the scenario row's plot,
    /// world description and timeframe. Goals and conflicts are the row's orientation in both cases, with blank entries
    /// dropped. A derived premise that is missing any of the three parts is a named failure: the prologue needs them.
    /// </summary>
    private static ScenarioPremise? BuildPremise(ScenarioConversionSpec spec, ScenarioRow row)
    {
        var orientation = new AuthoredOrientation(Clean(row.Plot?.Goals), Clean(row.Plot?.Conflicts));
        if (spec.Premise is { } authored)
        {
            return new ScenarioPremise(
                Plot: authored.Plot,
                World: authored.World,
                TimeFrame: authored.TimeFrame,
                Goals: orientation.Goals,
                Conflicts: orientation.Conflicts);
        }

        var plot = row.Plot?.Description;
        if (string.IsNullOrWhiteSpace(plot))
        {
            throw ConfigError(
                $"scenario '{spec.ScenarioId}' authors no plot description, so its premise cannot be derived.");
        }

        var world = row.Setting?.WorldDescription;
        if (string.IsNullOrWhiteSpace(world))
        {
            throw ConfigError(
                $"scenario '{spec.ScenarioId}' authors no world description, so its premise cannot be derived.");
        }

        var worldText = world.Trim();
        var rules = Clean(row.Setting?.WorldRules);
        if (rules.Count > 0)
        {
            worldText += " Rules of the place: " + string.Join(" ", rules);
        }

        var timeFrame = row.Setting?.TimeFrame;
        if (string.IsNullOrWhiteSpace(timeFrame))
        {
            throw ConfigError(
                $"scenario '{spec.ScenarioId}' authors no timeframe, so its premise cannot be derived.");
        }

        return new ScenarioPremise(
            Plot: plot.Trim(),
            World: worldText,
            TimeFrame: timeFrame.Trim(),
            Goals: orientation.Goals,
            Conflicts: orientation.Conflicts);
    }

    private static string EngineRole(string legacyRole, string scenarioId, string characterId)
    {
        if (string.Equals(legacyRole, CharacterRoleCatalog.Wife, StringComparison.Ordinal))
        {
            return ScenarioConversionSpecs.WifeRole;
        }

        if (string.Equals(legacyRole, CharacterRoleCatalog.Husband, StringComparison.Ordinal))
        {
            return ScenarioConversionSpecs.HusbandRole;
        }

        if (string.Equals(legacyRole, CharacterRoleCatalog.TheOtherMan, StringComparison.Ordinal))
        {
            return ScenarioConversionSpecs.OtherRole;
        }

        if (string.Equals(legacyRole, CharacterRoleCatalog.BackgroundCharacters, StringComparison.Ordinal))
        {
            return ScenarioConversionSpecs.BackgroundRole;
        }

        throw ConfigError(
            $"character '{characterId}' of scenario '{scenarioId}' has unknown role '{legacyRole}'.");
    }

    private static string Normalize(string? text)
    {
        if (text is null)
        {
            return string.Empty;
        }

        return text.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
    }

    /// <summary>The scenario row's opening shape, limited to the fields the prologue carries.</summary>
    private sealed record ScenarioOpening(string? Id, string? Title, string? Text, string? LocationId);

    /// <summary>The scenario row's plot shape. Goals and conflicts are orientation, never outcomes.</summary>
    private sealed record ScenarioPlot(
        string? Title,
        string? Description,
        IReadOnlyList<string>? Goals,
        IReadOnlyList<string>? Conflicts);

    /// <summary>The scenario row's setting shape.</summary>
    private sealed record ScenarioSetting(
        string? WorldDescription,
        string? TimeFrame,
        IReadOnlyList<string>? WorldRules);

    private sealed record ScenarioCharacterRow(string Id, string? Name, string? Role);

    private sealed record ScenarioLocationRow(string Id, string? Name, string? Description);

    private sealed record ScenarioRow(
        string? OpeningGuidanceText,
        IReadOnlyList<ScenarioOpening>? Openings,
        ScenarioPlot? Plot,
        ScenarioSetting? Setting,
        IReadOnlyList<ScenarioCharacterRow>? Characters,
        IReadOnlyList<ScenarioLocationRow>? Locations);

    /// <summary>
    /// The scenario payload is PascalCase while <see cref="DramaJson.Options"/> is camelCase. The read side must accept
    /// the authored names; the catalog write side stays canonical camelCase.
    /// </summary>
    private static readonly JsonSerializerOptions ScenarioJsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>One scenario opening as the prologue receives it: no field is invented when the row leaves it out.</summary>
    private sealed record AuthoredOpening(string? Title, string Text, string? LocationId, string? Guidance);

    /// <summary>The authored orientation: non-null lists, blanks dropped, empty when the row authors none.</summary>
    private sealed record AuthoredOrientation(IReadOnlyList<string> Goals, IReadOnlyList<string> Conflicts);

    /// <summary>
    /// Reads the one scenario row the setup comes from. A missing row or invalid JSON is a named
    /// <c>DRAMA-CFG-002</c> failure: there is no fallback source.
    /// </summary>
    private static async Task<ScenarioRow> LoadRowAsync(SqliteConnection connection, string scenarioId, CancellationToken ct)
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
                $"the scenario row '{scenarioId}' was not found, so its authored cast, locations, opening and plot "
                + "cannot be read.");
        }

        try
        {
            return JsonSerializer.Deserialize<ScenarioRow>(payloadJson, ScenarioJsonOptions)
                ?? throw ConfigError($"the scenario row '{scenarioId}' has an unreadable PayloadJson.");
        }
        catch (JsonException ex)
        {
            throw ConfigError(
                $"the scenario row '{scenarioId}' has a PayloadJson that is not valid JSON: " + ex.Message);
        }
    }

    /// <summary>
    /// Selects the opening the prologue must open on. No opening, an opening without text, or several openings with no
    /// selection rule are named <c>DRAMA-CFG-002</c> failures: the converter never picks one silently. The opening's own
    /// <c>LocationId</c> is what is carried; the legacy <c>DefaultStartingLocationId</c> is a session default, not the
    /// opening's place, so it is not substituted here.
    /// </summary>
    private static AuthoredOpening SelectOpening(string scenarioId, ScenarioRow row)
    {
        if (row.Openings is null || row.Openings.Count == 0)
        {
            throw ConfigError(
                $"the scenario '{scenarioId}' authors no opening; the prologue opens on the scenario's authored opening "
                + "and will not invent one.");
        }

        if (row.Openings.Count > 1)
        {
            var ids = string.Join(
                ", ",
                row.Openings.Select(opening => string.IsNullOrWhiteSpace(opening.Id) ? "(no id)" : opening.Id));
            throw ConfigError(
                $"the scenario '{scenarioId}' authors {row.Openings.Count} openings ({ids}) and no selection rule names "
                + "one; the converter will not pick one silently.");
        }

        var selected = row.Openings[0];
        if (string.IsNullOrWhiteSpace(selected.Text))
        {
            throw ConfigError(
                $"the scenario '{scenarioId}' opening "
                + $"'{OrNone(selected.Id)}' has no text; the prologue's establishing situation comes from it.");
        }

        return new AuthoredOpening(
            Title: string.IsNullOrWhiteSpace(selected.Title) ? null : selected.Title.Trim(),
            Text: selected.Text.Trim(),
            LocationId: string.IsNullOrWhiteSpace(selected.LocationId) ? null : selected.LocationId.Trim(),
            Guidance: string.IsNullOrWhiteSpace(row.OpeningGuidanceText) ? null : row.OpeningGuidanceText.Trim());
    }

    private static IReadOnlyList<string> Clean(IReadOnlyList<string>? lines)
    {
        if (lines is null || lines.Count == 0)
        {
            return [];
        }

        var kept = new List<string>(lines.Count);
        foreach (var line in lines)
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                kept.Add(line.Trim());
            }
        }

        return kept;
    }

    private static string OrNone(string? value) => string.IsNullOrWhiteSpace(value) ? "(no id)" : value;

    private static DramaConfigurationException ConfigError(string reason) => new("DRAMA-CFG-002", reason);
}
