using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// One preset layer a prologue character carries: the layer name and the option ids with the weights the scenario
/// authored. This is the character's own material ("wife.devoted at 0.7"), which is what makes the prologue carry a
/// person rather than a name.
/// </summary>
public sealed record ProloguePreset(string Layer, IReadOnlyList<PresetOption> Options);

/// <summary>
/// One prologue character's authored metadata, resolved from the cast member and its <c>CharacterDefinition</c>:
/// the display name and role, the authored description, voice, physical attributes, base stats, the preset options with
/// their weights (personality, sexual self, and circumstance when authored), the stated facts, and the hard limits.
/// This is what makes the prologue carry a person rather than a name. The descriptive fields are null for a character
/// with no scenario-authored entry (the generated background cast); they are not substituted.
/// </summary>
public sealed record PrologueCharacter(
    string AgentId,
    string DisplayName,
    string Role,
    string CharacterDefinitionId,
    string Voice,
    string? Description,
    CharacterPhysicalAttributes? PhysicalAttributes,
    CharacterBaseStats? BaseStats,
    IReadOnlyList<ProloguePreset> Presets,
    IReadOnlyList<PropositionSeed> StatedFacts,
    IReadOnlyList<string> HardLimits);

/// <summary>
/// The relationship state the prologue must establish: the scenario's <c>Couples</c> entry for two prologue principals,
/// its marriage preset options with weights, and its stated type/frequency (when authored).
/// </summary>
public sealed record PrologueCouple(
    string A,
    string B,
    IReadOnlyList<PresetOption> Presets,
    CoupleStated? Stated);

/// <summary>
/// The scenario-derived prologue (ARCHITECTURE-V2 section 7 stage 2): the establishing beat every session opens with.
/// It is SCHEDULED, never drawn: <see cref="Storylet"/> is the synthetic beat the orchestrator plays as step 1, and
/// <see cref="Bindings"/> is its role-to-agent binding. Everything here comes from the <see cref="ScenarioSetup"/> and
/// its catalog entries; nothing is specialised to one scenario.
/// </summary>
public sealed record Prologue(
    string StoryletId,
    StoryletEntry Storylet,
    string LocationId,
    IReadOnlyList<PrologueCharacter> Cast,
    IReadOnlyList<PrologueCouple> Couples,
    IReadOnlyDictionary<string, string> Bindings);

/// <summary>
/// B-170: builds a scenario's prologue from its own <see cref="ScenarioSetup"/> and the pinned character definitions.
/// The prologue opens where the scenario's authored opening says: <see cref="ScenarioSetup.OpeningLocationId"/> — the
/// Drama place id, or the legacy scenario location id resolved through <see cref="LocationDefinition.LegacyLocationId"/>
/// for a setup authored before place ids — or, when the opening names no place, the start location of the first
/// principal in cast order. The prologue cast is every principal who starts at that location (a principal who
/// starts elsewhere enters the story later, by play, and is deliberately absent).
/// <para>
/// The authored opening is not decoration: <see cref="ScenarioSetup.OpeningText"/> is a must-include clause, verbatim, so
/// the prologue establishes the situation the scenario authors (the couple just arrived, the party has not started)
/// instead of inventing one. <see cref="ScenarioSetup.OpeningGuidanceText"/> is the scenario's direction for the opening
/// period and is carried into the prologue's prompt direction.
/// </para>
/// <para>
/// <see cref="ScenarioSetup.PrologueAspects"/> is the scenario's declared shape of the prologue: each aspect becomes a
/// must-include clause here, and the prologue re-issues (as another Opening beat) until every declared aspect has been
/// established. The beat allowance is a safety diagnostic, not a length target: <see cref="PrologueAspectProgress"/> owns
/// that decision. No aspects declared keeps the prologue a single beat.
/// </para>
/// <para>
/// Every precondition is checked and reported as <c>DRAMA-CFG-002</c> naming the cast member, couple, location, premise,
/// or opening that is missing: a scenario that cannot open with its own people and its own opening fails fast instead of
/// opening with a generic or hand-authored beat. There is no fallback.
/// </para>
/// </summary>
public static class PrologueBuilder
{
    /// <summary>The scheduled prologue beat's id. It is not a catalog entry; the step catalog injects it.</summary>
    public const string StoryletId = "drama.prologue";

    /// <summary>
    /// The scheduled prologue beat's own description, printed where a catalog storylet's authored description is printed
    /// (the Director panel's storylet row). The prologue is DERIVED from the scenario, so its description is stated
    /// here once instead of being invented per caller.
    /// </summary>
    public const string Description =
        "The scenario's derived establishing beat: the authored opening text, the cast as they already are, the "
        + "place, and the couple's state - established, never advanced.";

    /// <summary>The prologue's own tempo id. The step catalog injects its bounds, so no scenario has to declare one.</summary>
    public const string TempoId = "tempo.prologue";

    /// <summary>
    /// The prologue's tempo: one establishing scene, long enough to introduce people, a place, AND the couple's situation
    /// before the story starts. It is a floor and a ceiling, not a target; the prologue's completion is decided by its declared
    /// aspects, never by a word count.
    /// <para>
    /// A3 (2026-11-28, session 4b579265): the band is the OPERATOR'S ruling - 1,500-2,500 words - and not the tempo table's
    /// 550-800. The audit's prologue was asked for 935-1,932 and wrote 682, then failed; the reason it could not reach even the
    /// old floor was that the render cap was 1,200 tokens (about 900 words, raised to 4,000 in the same release). With the
    /// cap raised the writer produces 840-1,120 in one pass and reaches the band's tolerated floor through the ordinary repair
    /// path, which is what makes this band reachable at all.
    /// </para>
    /// </summary>
    public static TempoBounds Tempo => new(TempoMode.Scene, new WordRange(750, 1250));

    public static Prologue Build(ScenarioSetup setup, IReadOnlyDictionary<string, CharacterDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(definitions);

        var premise = setup.Premise
            ?? throw ConfigError("the prologue needs the scenario's premise (plot, world, and time frame).");

        if (string.IsNullOrWhiteSpace(setup.OpeningText))
        {
            throw ConfigError(
                "the prologue needs the scenario's authored opening text; the establishing situation comes from the "
                + "scenario's own opening, and the prologue will not invent one.");
        }

        var openingText = setup.OpeningText.Trim();
        var aspects = ValidateAspects(setup.PrologueAspects);

        var principals = new List<CastMember>();
        foreach (var member in setup.Cast)
        {
            if (member.Principal)
            {
                principals.Add(member);
            }
        }

        if (principals.Count == 0)
        {
            throw ConfigError("the scenario declares no principal cast member, so there is nobody to open the story with.");
        }

        var first = principals[0];

        // The authored opening decides where the prologue happens when it names a place; otherwise the old rule (where
        // the first principal starts) applies. A named place must match a setup location, never be guessed.
        var locationId = string.IsNullOrWhiteSpace(setup.OpeningLocationId)
            ? StartLocationOf(setup, first)
            : ResolveOpeningLocation(setup, setup.OpeningLocationId);
        var location = FindLocation(setup, locationId)
            ?? throw ConfigError(
                $"field 'locations': the prologue opens at '{locationId}' (where '{first.DisplayName}' starts) and the "
                + "setup declares no such location.");

        if (string.IsNullOrWhiteSpace(location.Description))
        {
            throw ConfigError(
                $"field 'locations[id={location.Id}].description': the prologue sets its scene there and the description is empty.");
        }

        var cast = new List<CastMember>();
        foreach (var member in principals)
        {
            if (string.Equals(StartLocationOf(setup, member), locationId, StringComparison.Ordinal))
            {
                cast.Add(member);
            }
        }

        if (cast.Count < 2)
        {
            var where = string.IsNullOrWhiteSpace(setup.OpeningLocationId)
                ? $"'{first.DisplayName}' starts at '{locationId}' and no other principal starts there"
                : $"the authored opening names '{locationId}' and fewer than two principals start there";
            throw ConfigError(
                $"field 'startPresence': the principals share no start location for the prologue. {where}, so the "
                + "prologue has nobody to put in the scene.");
        }

        var prologueCast = new List<PrologueCharacter>(cast.Count);
        foreach (var member in cast)
        {
            prologueCast.Add(Character(member, definitions));
        }

        var roles = RoleKeys(prologueCast);
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < prologueCast.Count; i++)
        {
            bindings[roles[i]] = prologueCast[i].AgentId;
        }

        var couples = Couples(setup, prologueCast);
        var storylet = Storylet(prologueCast, roles, couples, premise, location, setup.OpeningTitle, openingText, aspects);

        return new Prologue(StoryletId, storylet, locationId, prologueCast, couples, bindings);
    }

    /// <summary>
    /// The scenario's declared prologue aspects, checked before anything is built: every code and description is
    /// non-blank and no code repeats. A duplicate code would make "is this aspect established?" ambiguous, so it is a
    /// named <c>DRAMA-CFG-002</c> failure rather than a silent last-wins.
    /// </summary>
    private static IReadOnlyList<PrologueAspect> ValidateAspects(IReadOnlyList<PrologueAspect>? declared)
    {
        if (declared is null || declared.Count == 0)
        {
            return [];
        }

        var aspects = new List<PrologueAspect>(declared.Count);
        var codes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var aspect in declared)
        {
            if (aspect is null)
            {
                throw ConfigError("field 'prologueAspects': an aspect entry is null.");
            }

            if (string.IsNullOrWhiteSpace(aspect.Code))
            {
                throw ConfigError("field 'prologueAspects': an aspect has a blank 'code'.");
            }

            if (string.IsNullOrWhiteSpace(aspect.Description))
            {
                throw ConfigError(
                    $"field 'prologueAspects': aspect '{aspect.Code}' has a blank 'description'; the writer needs to know "
                    + "what to establish.");
            }

            if (!codes.Add(aspect.Code))
            {
                throw ConfigError(
                    $"field 'prologueAspects': two aspects use the code '{aspect.Code}'; a code must be unique so "
                    + "completion can be decided.");
            }

            aspects.Add(aspect);
        }

        return aspects;
    }

    /// <summary>
    /// Resolves the place the authored opening names. <see cref="ScenarioSetup.OpeningLocationId"/> is read as the
    /// Drama place id first — the same id start presence, activities and every storylet's location read use, and the
    /// only id the editor can offer for a place that has no legacy row — and then, for a setup authored before that
    /// rule, as the legacy scenario location id a place maps onto through
    /// <see cref="LocationDefinition.LegacyLocationId"/>. An ambiguous legacy mapping is a named failure, never a pick.
    /// </summary>
    private static string ResolveOpeningLocation(ScenarioSetup setup, string openingLocation)
    {
        foreach (var location in setup.Locations)
        {
            if (string.Equals(location.Id, openingLocation, StringComparison.Ordinal))
            {
                return location.Id;
            }
        }

        LocationDefinition? match = null;
        foreach (var location in setup.Locations)
        {
            if (!string.Equals(location.LegacyLocationId, openingLocation, StringComparison.Ordinal))
            {
                continue;
            }

            if (match is not null)
            {
                throw ConfigError(
                    $"field 'locations': both '{match.Id}' and '{location.Id}' claim legacy location '{openingLocation}', "
                    + "which the authored opening names; the location mapping is ambiguous.");
            }

            match = location;
        }

        return match?.Id
            ?? throw ConfigError(
                $"field 'locations': the authored opening names '{openingLocation}' and no setup location has that "
                + "place id or maps onto it through 'legacyLocationId', so the prologue cannot open there.");
    }

    private static string StartLocationOf(ScenarioSetup setup, CastMember member)
    {
        foreach (var presence in setup.StartPresence)
        {
            if (string.Equals(presence.AgentId, member.AgentId, StringComparison.Ordinal))
            {
                return presence.LocationId;
            }
        }

        throw ConfigError(
            $"field 'startPresence': cast member '{member.DisplayName}' (agent '{member.AgentId}') has no start location, "
            + "so the prologue cannot tell where they are.");
    }

    private static LocationDefinition? FindLocation(ScenarioSetup setup, string locationId)
    {
        foreach (var location in setup.Locations)
        {
            if (string.Equals(location.Id, locationId, StringComparison.Ordinal))
            {
                return location;
            }
        }

        return null;
    }

    private static PrologueCharacter Character(
        CastMember member,
        IReadOnlyDictionary<string, CharacterDefinition> definitions)
    {
        if (string.IsNullOrWhiteSpace(member.CharacterDefinitionId))
        {
            throw ConfigError(
                $"cast member '{member.DisplayName}' has no 'characterDefinitionId', so the prologue cannot describe them.");
        }

        if (!definitions.TryGetValue(member.CharacterDefinitionId, out var definition))
        {
            throw ConfigError(
                $"cast member '{member.DisplayName}' names character definition '{member.CharacterDefinitionId}', which the "
                + "pinned catalog does not contain.");
        }

        var presets = new List<ProloguePreset>
        {
            new("personality", definition.Presets.Personality.Options),
            new("sexualSelf", definition.Presets.SexualSelf.Options),
        };
        if (definition.Presets.Circumstance is { } circumstance)
        {
            presets.Add(new ProloguePreset("circumstance", circumstance.Options));
        }

        return new PrologueCharacter(
            member.AgentId,
            member.DisplayName,
            member.Role,
            member.CharacterDefinitionId,
            definition.Voice,
            definition.Description,
            definition.PhysicalAttributes,
            definition.BaseStats,
            presets,
            definition.StatedFacts,
            definition.HardLimits);
    }

    /// <summary>
    /// One role key per prologue character. The cast's own role name is the key; if the prologue puts two principals with
    /// the same role name in the scene, the second is keyed "role#2" so a role never resolves to the wrong person.
    /// </summary>
    private static IReadOnlyList<string> RoleKeys(IReadOnlyList<PrologueCharacter> cast)
    {
        var keys = new List<string>(cast.Count);
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (var character in cast)
        {
            var key = character.Role;
            var suffix = 1;
            while (!used.Add(key))
            {
                suffix++;
                key = character.Role + "#" + suffix.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            keys.Add(key);
        }

        return keys;
    }

    private static IReadOnlyList<PrologueCouple> Couples(ScenarioSetup setup, IReadOnlyList<PrologueCharacter> cast)
    {
        var couples = new List<PrologueCouple>();
        foreach (var couple in setup.Couples)
        {
            if (!Contains(cast, couple.A) || !Contains(cast, couple.B))
            {
                continue;
            }

            couples.Add(new PrologueCouple(couple.A, couple.B, couple.Marriage.Options, couple.Stated));
        }

        if (couples.Count == 0 && cast.Count == 2)
        {
            throw ConfigError(
                $"field 'couples': the prologue cast is '{cast[0].DisplayName}' and '{cast[1].DisplayName}' and the setup "
                + "declares no couple for them, so the prologue cannot establish the state of their relationship.");
        }

        return couples;
    }

    private static bool Contains(IReadOnlyList<PrologueCharacter> cast, string agentId)
    {
        foreach (var character in cast)
        {
            if (string.Equals(character.AgentId, agentId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static StoryletEntry Storylet(
        IReadOnlyList<PrologueCharacter> cast,
        IReadOnlyList<string> roles,
        IReadOnlyList<PrologueCouple> couples,
        ScenarioPremise premise,
        LocationDefinition location,
        string? openingTitle,
        string openingText,
        IReadOnlyList<PrologueAspect> aspects)
    {
        var opening = string.IsNullOrWhiteSpace(openingTitle)
            ? "Establish the situation exactly as the scenario's authored opening does: " + openingText
            : "Establish the situation exactly as the scenario's authored opening '" + openingTitle + "' does: " + openingText;

        var mustInclude = new List<string>(4 + couples.Count + aspects.Count)
        {
            "Show these people as they already are, in the place they are in now, before anything happens: "
            + string.Join(", ", cast.Select(character => character.DisplayName)) + ".",
            "Establish the place: " + location.Label + " - " + location.Description,
            opening,
            "Establish the world around it: " + premise.World + " The span: " + premise.TimeFrame,
        };

        foreach (var couple in couples)
        {
            var names = Names(cast, couple.A, couple.B);
            var state = "draw on the kind of relationship this is from the material above";
            if (couple.Stated is { } stated)
            {
                state = stated.Type is { } type
                    ? "their relationship is '" + type + "'"
                    : "the relationship is stated but its type is not authored";
                if (stated.Frequency is { } frequency)
                {
                    state += " at frequency " + frequency.ToString(System.Globalization.CultureInfo.InvariantCulture);
                }
            }

            mustInclude.Add("Establish the state of the relationship between " + names + ": " + state + ".");
        }

        foreach (var aspect in aspects)
        {
            mustInclude.Add(PrologueAspectProgress.Clause(aspect));
        }

        // The prologue must contain interaction, not parallel interiority: the scene is the exchange, and a beat of two
        // people thinking alongside each other does not establish anything about them.
        mustInclude.Add(
            "Show at least one exchange between " + NamesList(cast) + " on the page: something one of them says that the "
            + "other answers, or a thing one of them does that the other responds to. They are not merely thinking "
            + "alongside each other.");

        mustInclude.Add("Establish, do not advance: this beat introduces what is already true and changes nothing.");

        var storyletRoles = new List<StoryletRole>(cast.Count);
        for (var i = 0; i < cast.Count; i++)
        {
            storyletRoles.Add(new StoryletRole(roles[i], "true", true, i));
        }

        var payload = new Storylet(
            Initiator: new StoryletInitiator(null, true),
            Intention: null,
            Roles: storyletRoles,
            Preconditions: "true",
            Interest: "1",
            Tags: [],
            Checks: [],
            Effects: [],
            Contract: new StoryletContract(
                mustInclude,
                [
                    "an event that changes the situation",
                    "a decision, a confession, or a turning point",
                ],
                "Stop once these people, this place, and their situation are on the page.",
                []),
            Tempo: TempoId,
            Duration: new MinuteRange(10, 20),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 2),
            Cooldown: new StoryletCooldown(null, 1, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return new StoryletEntry(StoryletId, 1, payload);
    }

    private static string NamesList(IReadOnlyList<PrologueCharacter> cast)
    {
        var names = new List<string>(cast.Count);
        foreach (var character in cast)
        {
            names.Add(character.DisplayName);
        }

        if (names.Count == 0)
        {
            return "the people in the scene";
        }

        if (names.Count == 1)
        {
            return names[0];
        }

        if (names.Count == 2)
        {
            return names[0] + " and " + names[1];
        }

        var joined = string.Join(", ", names.GetRange(0, names.Count - 1));
        return joined + " and " + names[names.Count - 1];
    }

    private static string Names(IReadOnlyList<PrologueCharacter> cast, string a, string b)
    {
        string? first = null;
        string? second = null;
        foreach (var character in cast)
        {
            if (string.Equals(character.AgentId, a, StringComparison.Ordinal))
            {
                first = character.DisplayName;
            }
            else if (string.Equals(character.AgentId, b, StringComparison.Ordinal))
            {
                second = character.DisplayName;
            }
        }

        if (first is null || second is null)
        {
            throw ConfigError(
                $"field 'couples': the couple '{a}' + '{b}' is not fully inside the prologue cast, so the beat cannot name "
                + "them.");
        }

        return first + " and " + second;
    }

    private static DramaConfigurationException ConfigError(string reason)
        => new("DRAMA-CFG-002", "Prologue: " + reason);
}
