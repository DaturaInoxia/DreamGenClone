using System.Text.Json;
using ActExposure = DreamGenClone.Domain.RolePlay.Drama.Director.ActExposure;
using EncounterBinder = DreamGenClone.Domain.RolePlay.Drama.Director.EncounterBinder;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using FrameBands = DreamGenClone.Domain.RolePlay.Drama.Director.FrameBands;
using RoomGraph = DreamGenClone.Domain.RolePlay.Drama.Director.RoomGraph;
using UndressLimit = DreamGenClone.Domain.RolePlay.Drama.Director.UndressLimit;
using SoundBand = DreamGenClone.Domain.RolePlay.Drama.Director.SoundBand;
using OpportunityBand = DreamGenClone.Domain.RolePlay.Drama.Director.OpportunityBand;
using TrafficBand = DreamGenClone.Domain.RolePlay.Drama.Director.TrafficBand;
using DiscretionLevel = DreamGenClone.Domain.RolePlay.Drama.Director.DiscretionLevel;
using Range = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Range;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog;

/// <summary>The 22 catalog kind names from DATA-MODEL 3.2 (stored as <c>Kind</c> TEXT).</summary>
public static class CatalogKinds
{
    public const string DimensionDefinition = "DimensionDefinition";
    public const string FactType = "FactType";
    public const string Storylet = "Storylet";
    public const string ArcRecognizer = "ArcRecognizer";
    public const string ReasonDefinition = "ReasonDefinition";
    public const string DriftRule = "DriftRule";
    public const string BoundaryRule = "BoundaryRule";
    public const string IntensityRung = "IntensityRung";
    public const string TimeframeProfile = "TimeframeProfile";
    public const string TempoBounds = "TempoBounds";
    public const string VerifierPolicy = "VerifierPolicy";
    public const string TendencyBundle = "TendencyBundle";
    public const string EngineSettings = "EngineSettings";
    public const string WritingStyle = "WritingStyle";
    public const string RoleDefinition = "RoleDefinition";
    public const string CharacterPreset = "CharacterPreset";
    public const string CharacterDefinition = "CharacterDefinition";
    public const string OriginType = "OriginType";
    public const string CompatibilityRule = "CompatibilityRule";
    public const string GenesisRule = "GenesisRule";
    public const string Vocabulary = "Vocabulary";
    public const string ScenarioSetup = "ScenarioSetup";

    /// <summary>S2 (SCENE-FRAMING DESIGN E.1(c)): the pacing table, as a Global content kind beside <c>TempoBounds</c>.</summary>
    public const string PacingBudget = "PacingBudget";

    /// <summary>
    /// D-142 (spec v2 Ã‚Â§1, 2026-11-29): the scene-kind table Ã¢â‚¬â€ four entries (<c>facade</c>, <c>brief</c>,
    /// <c>private</c>, <c>open</c>), each carrying the act budget the kind allows before a finish is promoted, whether a
    /// finish may be promoted at all, and the privacy floor the kind needs. A second Global table beside
    /// <c>PacingBudget</c>; that kind is deliberately untouched (its <c>mode</c> is non-nullable and consumed by the
    /// brief builder and a content test).
    /// </summary>
    public const string ActSituation = "ActSituation";

    /// <summary>
    /// D-379B: ONE matrix cell of the budget policy — exactly one <c>actBudget</c> and one <c>finishAllowed</c> per
    /// row, plus the start-rung mode, the route fields and the privacy floor. The per-kind packet's selector names the
    /// cell the kind uses; no candidate list and no fallback exists.
    /// </summary>
    public const string ActBudgetPolicy = "ActBudgetPolicy";

    /// <summary>
    /// D-379B: the per-kind policy packet — the selection unit for one situation kind. It lists the kind's legal cells
    /// and carries the kind's one visible, persisted selector; the selector picks exactly one cell for the frame.
    /// </summary>
    public const string ActBudgetPolicyPacket = "ActBudgetPolicyPacket";
    public const string EncounterPolicy = "EncounterPolicy";
}

/// <summary>
/// B-170 DATA-MODEL 3.2: per-kind payload schema validation. Deserializes one payload JSON document into the typed
/// record for the given kind, verifies required fields are present and correctly typed, ranges are valid, enums are
/// valid, and list elements are valid, then returns the deserialized payload. Any violation throws
/// <see cref="DramaConfigurationException"/> with <c>DRAMA-SEED-001</c> naming the kind, entry id, and field.
/// CEL-string fields are only checked to be non-empty here (deep CEL validation is a separate task).
/// </summary>
public static class PayloadSchemaValidator
{
    private const int ActBudgetCeiling = 8;

    /// <summary>D-619: the maximum length of an OriginType's public writer note (a one-line prompt clause).</summary>
    private const int MaxOriginWriterNoteLength = 400;

    private static readonly string[] VerifierClasses =
    {
        "Crossing", "Disclosure", "Perception", "Commitment", "Presence",
        "Style", "Tempo", "Format", "Leak", "Boundary", "WardrobeContinuity",
    };

    public static object Validate(string kind, string entryId, string payloadJson)
    {
        if (string.IsNullOrWhiteSpace(kind))
            throw new ArgumentException("Kind is required.", nameof(kind));
        if (string.IsNullOrWhiteSpace(entryId))
            throw new ArgumentException("EntryId is required.", nameof(entryId));
        ArgumentNullException.ThrowIfNull(payloadJson);

        object payload;
        try
        {
            payload = kind switch
            {
                CatalogKinds.DimensionDefinition => Deserialize<DimensionDefinition>(payloadJson),
                CatalogKinds.FactType => Deserialize<FactType>(payloadJson),
                CatalogKinds.Storylet => Deserialize<Storylet>(payloadJson),
                CatalogKinds.ArcRecognizer => Deserialize<ArcRecognizer>(payloadJson),
                CatalogKinds.ReasonDefinition => Deserialize<ReasonDefinition>(payloadJson),
                CatalogKinds.DriftRule => Deserialize<DriftRule>(payloadJson),
                CatalogKinds.BoundaryRule => Deserialize<BoundaryRule>(payloadJson),
                CatalogKinds.IntensityRung => Deserialize<IntensityRung>(payloadJson),
                CatalogKinds.TimeframeProfile => Deserialize<TimeframeProfile>(payloadJson),
                CatalogKinds.TempoBounds => Deserialize<TempoBounds>(payloadJson),
                CatalogKinds.VerifierPolicy => Deserialize<VerifierPolicy>(payloadJson),
                CatalogKinds.TendencyBundle => Deserialize<TendencyBundle>(payloadJson),
                CatalogKinds.EngineSettings => Deserialize<EngineSettings>(payloadJson),
                CatalogKinds.WritingStyle => Deserialize<WritingStyle>(payloadJson),
                CatalogKinds.RoleDefinition => Deserialize<RoleDefinition>(payloadJson),
                CatalogKinds.CharacterPreset => Deserialize<CharacterPreset>(payloadJson),
                CatalogKinds.CharacterDefinition => Deserialize<CharacterDefinition>(payloadJson),
                CatalogKinds.OriginType => Deserialize<OriginType>(payloadJson),
                CatalogKinds.CompatibilityRule => Deserialize<CompatibilityRule>(payloadJson),
                CatalogKinds.GenesisRule => Deserialize<GenesisRule>(payloadJson),
                CatalogKinds.Vocabulary => Deserialize<Vocabulary>(payloadJson),
                CatalogKinds.ScenarioSetup => Deserialize<ScenarioSetup>(payloadJson),
                CatalogKinds.PacingBudget => Deserialize<PacingBudget>(payloadJson),
                CatalogKinds.ActSituation => Deserialize<ActSituation>(payloadJson),
                CatalogKinds.ActBudgetPolicy => Deserialize<ActBudgetPolicy>(payloadJson),
                CatalogKinds.ActBudgetPolicyPacket => Deserialize<ActBudgetPolicyPacket>(payloadJson),
                CatalogKinds.EncounterPolicy => Deserialize<EncounterPolicy>(payloadJson),
                _ => throw Invalid(kind, entryId, null, $"unknown catalog kind '{kind}'."),
            };
        }
        catch (DramaConfigurationException)
        {
            throw;
        }
        catch (JsonException ex)
        {
            throw Invalid(kind, entryId, FieldFrom(ex), $"payload is not valid JSON for this schema: {ex.Message}");
        }

        // D-501 (2026-12-19): historyWindow.memory and every one of its fields are REQUIRED, and a missing field must be
        // named even when its CLR default (0) would otherwise be a legal value (excerptOlderBeats may be 0). This is a
        // required-configuration failure, so it takes DRAMA-CFG-002 naming the timeframe entry and the missing field.
        if (payload is TimeframeProfile)
        {
            RequireTimeframeMemoryPresence(entryId, payloadJson);
        }

        ValidateCore(kind, entryId, payload, payloadJson);
        return payload;
    }

    /// <summary>
    /// D-501: checks the raw JSON so a missing <c>historyWindow.memory</c> or any of its four fields is a named
    /// DRAMA-CFG-002 configuration failure rather than a 0-valued default. Invalid values (negative, below the minimum,
    /// or fullRecentBeats above historyWindow.steps) are reported by <see cref="ValidateTimeframeProfile"/>.
    /// </summary>
    private static void RequireTimeframeMemoryPresence(string entryId, string payloadJson)
    {
        using var document = JsonDocument.Parse(payloadJson);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("historyWindow", out var historyWindow)
            || historyWindow.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        if (!historyWindow.TryGetProperty("memory", out var memory) || memory.ValueKind != JsonValueKind.Object)
        {
            throw MissingTimeframeMemory(entryId, null);
        }

        foreach (var field in new[] { "fullRecentBeats", "excerptOlderBeats", "excerptSentences", "excerptMaxChars" })
        {
            if (!memory.TryGetProperty(field, out var value) || value.ValueKind == JsonValueKind.Null)
            {
                throw MissingTimeframeMemory(entryId, $"historyWindow.memory.{field}");
            }
        }
    }

    private static DramaConfigurationException MissingTimeframeMemory(string entryId, string? field)
    {
        var fieldName = field ?? "historyWindow.memory";
        return new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='{CatalogKinds.TimeframeProfile}', EntryId='{entryId}', Field='{fieldName}': is required "
            + "(fullRecentBeats, excerptOlderBeats, excerptSentences, excerptMaxChars); a timeframe without writer-memory "
            + "tier settings is not valid and has no code default.");
    }

    private static void ValidateCore(string kind, string entryId, object payload, string payloadJson)
    {
        switch (payload)
        {
            case DimensionDefinition p:
                ValidateDimensionDefinition(kind, entryId, p);
                break;
            case FactType p:
                ValidateFactType(kind, entryId, p);
                break;
            case Storylet p:
                RequireMinuteRange(kind, entryId, "duration", p.Duration);
                RequireMinuteRange(kind, entryId, "gap", p.Gap);
                ValidateStorylet(kind, entryId, p);
                break;
            case ArcRecognizer p:
                ValidateArcRecognizer(kind, entryId, p);
                break;
            case ReasonDefinition p:
                ValidateReasonDefinition(kind, entryId, p);
                break;
            case DriftRule p:
                ValidateDriftRule(kind, entryId, p);
                break;
            case BoundaryRule p:
                ValidateBoundaryRule(kind, entryId, p);
                break;
            case IntensityRung p:
                ValidateIntensityRung(kind, entryId, p);
                break;
            case TimeframeProfile p:
                ValidateTimeframeProfile(kind, entryId, p);
                break;
            case TempoBounds p:
                ValidateTempoBounds(kind, entryId, p);
                break;
            case VerifierPolicy p:
                ValidateVerifierPolicy(kind, entryId, p);
                break;
            case TendencyBundle p:
                ValidateTendencyBundle(kind, entryId, p);
                break;
            case EngineSettings p:
                ValidateEngineSettings(kind, entryId, p, payloadJson);
                break;
            case WritingStyle p:
                ValidateWritingStyle(kind, entryId, p);
                break;
            case RoleDefinition p:
                ValidateRoleDefinition(kind, entryId, p);
                break;
            case CharacterPreset p:
                ValidateCharacterPreset(kind, entryId, p);
                break;
            case CharacterDefinition p:
                ValidateCharacterDefinition(kind, entryId, p);
                break;
            case OriginType p:
                ValidateOriginType(kind, entryId, p);
                break;
            case CompatibilityRule p:
                ValidateCompatibilityRule(kind, entryId, p);
                break;
            case GenesisRule p:
                ValidateGenesisRule(kind, entryId, p);
                break;
            case Vocabulary p:
                ValidateVocabulary(kind, entryId, p);
                break;
            case ScenarioSetup p:
                ValidateScenarioSetup(kind, entryId, p);
                break;
            case PacingBudget p:
                ValidatePacingBudget(kind, entryId, p);
                break;
            case ActSituation p:
                ValidateActSituation(kind, entryId, p);
                break;
            case ActBudgetPolicy p:
                ValidateActBudgetPolicy(kind, entryId, p);
                break;
            case EncounterPolicy p:
                ValidateEncounterPolicy(kind, entryId, p);
                break;
            case ActBudgetPolicyPacket p:
                ValidateActBudgetPolicyPacket(kind, entryId, p);
                break;
            default:
                throw Invalid(kind, entryId, null, "payload deserialized to an unexpected type.");
        }
    }

    private static void ValidateDimensionDefinition(string kind, string entryId, DimensionDefinition p)
    {
        RequireString(kind, entryId, "path", p.Path);

        if (p.Type == DimensionType.Number)
        {
            if (p.Min is null)
                throw Invalid(kind, entryId, "min", "is required when type is Number.");
            if (p.Max is null)
                throw Invalid(kind, entryId, "max", "is required when type is Number.");
            if (p.Precision is null)
                throw Invalid(kind, entryId, "precision", "is required when type is Number.");
            if (p.Min.Value > p.Max.Value)
                throw Invalid(kind, entryId, "min", $"min {p.Min.Value} exceeds max {p.Max.Value}.");
            if (p.Precision.Value < 0)
                throw Invalid(kind, entryId, "precision", "must be non-negative.");
        }

        if (p.Type == DimensionType.Enum)
        {
            if (p.EnumValues is null)
                throw Invalid(kind, entryId, "enumValues", "is required when type is Enum.");
            RequireStringList(kind, entryId, "enumValues", p.EnumValues);
            if (p.EnumValues.Count == 0)
                throw Invalid(kind, entryId, "enumValues", "must contain at least one value.");
        }

        if (p.Owner == DimensionOwner.Dyad && p.Symmetric is null)
            throw Invalid(kind, entryId, "symmetric", "is required when owner is Dyad.");

        if (p.WritableBy is null)
            throw Invalid(kind, entryId, "writableBy", "is required.");

        RequireString(kind, entryId, "label", p.Label);
        RequireString(kind, entryId, "help", p.Help);
        RequireString(kind, entryId, "example", p.Example);
    }

    private static void ValidateFactType(string kind, string entryId, FactType p)
    {
        // ARCHITECTURE-V2 section 14 (amended 2026-11-10): every fact type declares its observability. A missing value is
        // rejected by name rather than defaulting to the enum's zero value (Observable), because that default would let
        // an unclassified interpretive type reject a step.
        if (p.Observability is null)
            throw Invalid(
                kind,
                entryId,
                "observability",
                "is required: every fact type declares whether it names an event prose can show (Observable) or a "
                + "reading of a scene (Interpretive), and only an Observable type may reject a step as a prose-originated "
                + "load-bearing fact (ARCHITECTURE-V2 section 14, amended 2026-11-10).");

        if (p.Category == FactCategory.LoadBearing && p.OutcomeClass is null)
            throw Invalid(kind, entryId, "outcomeClass", "is required when category is LoadBearing.");

        // ARCHITECTURE-V2 section 16.1 rule 4 (amended 2026-11-10): a presence effect is what makes the committer apply a
        // committed fact to agent locations, so the declaration has to be coherent with the type or the world model would
        // either move nobody (a Move type with no destination argument) or move somebody for a fact that is not about
        // presence at all.
        if (p.PresenceEffect is { } presenceEffect)
        {
            if (p.Category != FactCategory.LoadBearing || p.OutcomeClass != OutcomeClass.Presence)
                throw Invalid(
                    kind,
                    entryId,
                    "presenceEffect",
                    $"'{presenceEffect}' is only valid on a LoadBearing fact type whose outcomeClass is Presence.");

            if (!p.Args.Any(arg => string.Equals(arg.Name, "a", StringComparison.Ordinal) && arg.Type == FactArgType.Agent))
                throw Invalid(kind, entryId, "presenceEffect", "requires an Agent argument named 'a': that is who moves.");

            if (presenceEffect == PresenceEffect.Move
                && !p.Args.Any(arg => string.Equals(arg.Name, "loc", StringComparison.Ordinal) && arg.Type == FactArgType.Location))
                throw Invalid(kind, entryId, "presenceEffect", "Move requires a Location argument named 'loc': that is the destination.");
        }

        // GENESIS-PROPOSABLE (2026-11-24): genesis may only propose a fact about a character's history, so a proposable
        // type must name a character and must not move one. The flag itself is a boolean (a non-boolean JSON value fails
        // deserialization before this check); these two clauses are the semantic half the type can enforce. The engine
        // types and the in-scene events leave the flag false, which is what removes them from the proposal surface.
        if (p.GenesisProposable)
        {
            if (!p.Args.Any(arg => arg.Type == FactArgType.Agent
                    && (string.Equals(arg.Name, "a", StringComparison.Ordinal)
                        || string.Equals(arg.Name, "b", StringComparison.Ordinal))))
            {
                throw Invalid(
                    kind,
                    entryId,
                    "genesisProposable",
                    "requires an Agent argument named 'a' or 'b': a genesis backstory fact is about a character.");
            }

            if (p.PresenceEffect is not null)
            {
                throw Invalid(
                    kind,
                    entryId,
                    "genesisProposable",
                    "is not valid on a fact type that declares a presence effect: genesis proposes history, it does not move or arrive a character.");
            }
        }

        RequireItems(kind, entryId, "args", p.Args, (i, arg) =>
        {
            RequireString(kind, entryId, $"args[{i}].name", arg.Name);

            // B1b (D-161, 2026-12-02): a Tag may declare the authored set it accepts. The set must be non-empty, and an
            // arg that is not a Tag must not carry one Ã¢â‚¬â€ both are catalog faults that would otherwise surface as a silent
            // free-text value at runtime.
            if (arg.Values is not null)
            {
                RequireStringList(kind, entryId, $"args[{i}].values", arg.Values);
                if (arg.Values.Count == 0)
                {
                    throw Invalid(kind, entryId, $"args[{i}].values", "must name at least one value when declared.");
                }

                if (arg.Type != FactArgType.Tag)
                {
                    throw Invalid(kind, entryId, $"args[{i}].values", "is only meaningful for a Tag argument.");
                }
            }
        });

        RequireCelList(kind, entryId, "effects", p.Effects);

        RequireItems(kind, entryId, "influence", p.Influence, (i, influence) =>
        {
            RequireString(kind, entryId, $"influence[{i}].perceiver", influence.Perceiver);
            RequireCelList(kind, entryId, $"influence[{i}].effects", influence.Effects);
        });

        RequireString(kind, entryId, "extractionHint", p.ExtractionHint);
    }

    private static void ValidateStorylet(string kind, string entryId, Storylet p)
    {
        ValidateInitiator(kind, entryId, p.Initiator);

        var isWorld = p.Initiator.World is true;
        if (!isWorld && p.Intention is null)
            throw Invalid(kind, entryId, "intention", "is required unless the initiator is world.");
        if (p.Intention is not null)
        {
            RequireString(kind, entryId, "intention.predicate", p.Intention.Predicate);
            RequireString(kind, entryId, "intention.strength", p.Intention.Strength);
        }

        RequireItems(kind, entryId, "roles", p.Roles, (i, role) =>
        {
            RequireString(kind, entryId, $"roles[{i}].name", role.Name);
            RequireString(kind, entryId, $"roles[{i}].eligibility", role.Eligibility);
        });
        EncounterBinder.Project(entryId, p);

        RequireString(kind, entryId, "preconditions", p.Preconditions);

        var requiresParticipantSpec = p.GroupScene is true
            || entryId.StartsWith("group.", StringComparison.Ordinal)
            || entryId.StartsWith("compete.", StringComparison.Ordinal)
            || entryId.StartsWith("rival.", StringComparison.Ordinal)
            || entryId.StartsWith("act.group.", StringComparison.Ordinal)
            || string.Equals(entryId, "display.multi-viewer", StringComparison.Ordinal)
            || string.Equals(entryId, "om.ask-to-join", StringComparison.Ordinal);
        if (p.ParticipantSpec is null)
        {
            if (requiresParticipantSpec)
            {
                throw Invalid(kind, entryId, "participantSpec", "is required for this multi-participant storylet.");
            }
        }
        else
        {
            ValidateParticipantSpec(kind, entryId, p.ParticipantSpec);
        }

        // STEP 10 (TIME-AND-OCCASIONS Ã‚Â§3.1): only the WORLD ends a day. A character's action does not close the calendar,
        // so a beat that declares `dayEnd` must be world-initiated; the check is at load, not at play.
        if (p.DayEnd is true && p.Initiator.World is not true)
        {
            throw Invalid(kind, entryId, "dayEnd", "a day-ending beat must be world-initiated (initiator.world = true); a character's action cannot end the day.");
        }
        // Storylet.interest accepts a number or a CEL string at the JSON layer; StoryletInterestJsonConverter normalises
        // both to the non-empty CEL source text checked here and type-checked by CatalogValidator (V-002/V-003).
        RequireString(kind, entryId, "interest", p.Interest);
        RequireStringList(kind, entryId, "tags", p.Tags);

        var isJoinBeat = p.Tags.Contains("advance:join", StringComparer.Ordinal);
        if (isJoinBeat)
        {
            if (string.IsNullOrWhiteSpace(p.JoinPath))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{kind}', EntryId='{entryId}', Field='joinPath': is required on an advance:join storylet.");
            }

            if (p.JoinPath.Any(char.IsWhiteSpace) || p.JoinPath.Contains('\''))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{kind}', EntryId='{entryId}', Field='joinPath': must be an authored token without whitespace or a single quote.");
            }
        }
        else if (p.JoinPath is not null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{kind}', EntryId='{entryId}', Field='joinPath': is only allowed on an advance:join storylet.");
        }

        // Slice 2: encounter exposure metadata is required on encounter acts and forbidden everywhere else (display
        // especially). The runtime reader is ActExposure; this load check keeps a missing/misplaced field from reaching it.
        var isEncounterAct = ActExposure.IsEncounterAct(p);
        if (!isEncounterAct && (p.ExposureTier is not null || p.PublicContact is not null))
        {
            throw Invalid(
                kind,
                entryId,
                "exposureTier",
                "is only allowed on an encounter act; a display or other non-encounter row cannot carry it.");
        }

        if (isEncounterAct)
        {
            if (p.ExposureTier is null || p.PublicContact is null)
            {
                throw Invalid(
                    kind,
                    entryId,
                    "exposureTier",
                    "an encounter act must author both exposureTier and publicContact; no runtime default exists.");
            }

            ActExposure.For(p, entryId);
        }

        RequireItems(kind, entryId, "checks", p.Checks, (i, check) =>
        {
            RequireString(kind, entryId, $"checks[{i}].id", check.Id);
            RequireString(kind, entryId, $"checks[{i}].subjectRole", check.SubjectRole);
            RequireString(kind, entryId, $"checks[{i}].propensity", check.Propensity);
            RequireItems(kind, entryId, $"checks[{i}].outcomes", check.Outcomes, (j, outcome) =>
            {
                RequireString(kind, entryId, $"checks[{i}].outcomes[{j}].id", outcome.Id);
                RequireCelList(kind, entryId, $"checks[{i}].outcomes[{j}].effects", outcome.Effects);
                ValidateOutcomeContract(kind, entryId, $"checks[{i}].outcomes[{j}].contract", outcome.Contract);
            });
        });

        RequireCelList(kind, entryId, "effects", p.Effects);
        ValidateStoryletContract(kind, entryId, "contract", p.Contract);
        RequireString(kind, entryId, "tempo", p.Tempo);

        if (p.IntensityBand is null)
            throw Invalid(kind, entryId, "intensityBand", "is required.");
        if (p.IntensityBand.Min > p.IntensityBand.Max)
            throw Invalid(kind, entryId, "intensityBand", $"min {p.IntensityBand.Min} exceeds max {p.IntensityBand.Max}.");

        ValidateCooldown(kind, entryId, "cooldown", p.Cooldown);

        RequireItems(kind, entryId, "milestones", p.Milestones, (i, milestone) =>
        {
            RequireString(kind, entryId, $"milestones[{i}].recognizerId", milestone.RecognizerId);
            RequireString(kind, entryId, $"milestones[{i}].milestoneId", milestone.MilestoneId);
            RequireOptionalString(kind, entryId, $"milestones[{i}].onOutcome", milestone.OnOutcome);
        });

        RequireOptionalStringList(kind, entryId, "closesBasins", p.ClosesBasins);

        // ARCHITECTURE-V2 section 16.1 rule 2 (amended 2026-11-10): a storylet may declare the place its beat happens in.
        // The declaration is one of the scenario's locations, which is scenario data rather than a catalog entry, so the
        // id is checked against the scenario setup when the step resolves it (a named DRAMA-CFG-002 there). An empty
        // string is not a declaration and is rejected here rather than read as "no location".
        RequireOptionalString(kind, entryId, "location", p.Location);

        // THEMES-IGNITE (2026-11-21): a theme entry declares its class, its stage and (for a transforming theme) the
        // condition a mid-scene ignition adds. An ordinary storylet declares none of them, so a class can never be
        // silently ignored on a beat the ignition engine does not read.
        var isTheme = p.Tags.Contains("content:theme", StringComparer.Ordinal);
        if (!isTheme)
        {
            if (p.ThemeClass is not null || p.ThemeStage is not null || p.ThemeCondition is not null)
            {
                throw Invalid(
                    kind,
                    entryId,
                    "themeClass",
                    "is only allowed on a content:theme entry; this storylet is not one.");
            }
        }
        else
        {
            RequireString(kind, entryId, "themeClass", p.ThemeClass);
            if (p.ThemeClass is not ("scene-opening" or "scene-transforming" or "ambient"))
            {
                throw Invalid(
                    kind,
                    entryId,
                    "themeClass",
                    $"'{p.ThemeClass}' is not one of scene-opening, scene-transforming, ambient.");
            }

            RequireString(kind, entryId, "themeStage", p.ThemeStage);
            if (p.ThemeStage is not ("spark" or "pattern" or "risk" or "peak" or "after"))
            {
                throw Invalid(
                    kind,
                    entryId,
                    "themeStage",
                    $"'{p.ThemeStage}' is not one of spark, pattern, risk, peak, after.");
            }

            if (string.Equals(p.ThemeClass, "scene-transforming", StringComparison.Ordinal))
            {
                RequireString(kind, entryId, "themeCondition", p.ThemeCondition);
            }
            else
            {
                RequireOptionalString(kind, entryId, "themeCondition", p.ThemeCondition);
            }
        }

        // The scenario-relative form of the same declaration (added 2026-11-19): a destination POLICY the engine resolves
        // against the scenario's authored locations. Unknown values are rejected by name rather than ignored, because an
        // ignored relocation would silently stage the beat where the initiator is.
        if (p.Relocation is not null)
        {
            if (!StoryletRelocations.IsKnownPolicy(p.Relocation))
            {
                throw Invalid(
                    kind,
                    entryId,
                    "relocation",
                    $"'{p.Relocation}' is not a known relocation; expected "
                    + $"'{StoryletRelocations.Private}', '{StoryletRelocations.PrivateIfNeeded}', "
                    + $"'{StoryletRelocations.PrivateRoom}', '{StoryletRelocations.Covered}', "
                    + $"'{StoryletRelocations.BelievedPlace}' or '{StoryletRelocations.AnticipatedPlace}'.");
            }

            if (p.Location is not null)
            {
                throw Invalid(
                    kind,
                    entryId,
                    "relocation",
                    "a storylet declares its scene one way: either 'location' (a place id) or 'relocation' "
                    + "(a destination policy), not both.");
            }
        }

        // D-123 (2026-11-28): the beat's stop point. Unknown values are rejected by name, because an ignored
        // finish-in-act would silently be verified as a stop-at-act beat.
        if (!StoryletStopPoints.IsKnown(p.StopPoint))
        {
            throw Invalid(
                kind,
                entryId,
                "stopPoint",
                $"'{p.StopPoint}' is not a known stop point; expected '{StoryletStopPoints.StopAtAct}' or "
                + $"'{StoryletStopPoints.FinishInAct}'.");
        }
        // D-123 (2026-11-28): an act's MECHANICS, as data. Six optional strings; at least one must be present and none may be
        // blank - a declared-but-empty mechanics object would compose a clause with nothing in it.
        if (p.Mechanics is not null)
        {
            var declared = 0;
            foreach (var (field, value) in new[]
                     {
                         ("mechanics.hands", p.Mechanics.Hands),
                         ("mechanics.body", p.Mechanics.Body),
                         ("mechanics.sound", p.Mechanics.Sound),
                         ("mechanics.response", p.Mechanics.Response),
                         ("mechanics.pacing", p.Mechanics.Pacing),
                         ("mechanics.stopHint", p.Mechanics.StopHint),
                     })
            {
                if (value is null)
                {
                    continue;
                }

                RequireString(kind, entryId, field, value);
                declared++;
            }

            if (declared == 0)
            {
                throw Invalid(
                    kind,
                    entryId,
                    "mechanics",
                    "declares no elements; give at least one of hands, body, sound, response, pacing, stopHint.");
            }
        }

        // THE PARTY AS CONCURRENT ARENAS (2026-11-23): the arena is the scenario-relative SCENE declaration for content
        // shared by every scenario. It names an activity arena, not a place, so the cross-check is "some scenario's
        // schedule declares this arena" (CatalogValidator, which sees both). A beat has one destination: arena, location
        // and relocation are mutually exclusive.
        if (p.Arena is not null)
        {
            RequireString(kind, entryId, "arena", p.Arena);
            if (p.Location is not null || p.Relocation is not null)
            {
                throw Invalid(
                    kind,
                    entryId,
                    "arena",
                    "a storylet declares its scene one way: 'arena' (an activity of the scenario's schedule), 'location' "
                    + "(a place id) or 'relocation' (a destination policy), never more than one.");
            }
        }

        // TABLEAU-REACH (2026-11-23): a declared place affordance is checked against the one surface vocabulary the
        // locations declare, so "table" cannot be misspelt into a gate that silently never passes.
        if (p.RequiresSurface is not null)
        {
            RequireString(kind, entryId, "requiresSurface", p.RequiresSurface);
            if (!FrameBands.KnownSurfaces.Contains(p.RequiresSurface, StringComparer.Ordinal))
            {
                throw Invalid(
                    kind,
                    entryId,
                    "requiresSurface",
                    $"'{p.RequiresSurface}' is not a known surface ({string.Join(", ", FrameBands.KnownSurfaces)}).");
            }
        }

        // GROUP SCENES (2026-11-23): three or more principals in one room. The declaration is all-or-nothing: a beat
        // that is a group beat must name its participants (at least three role names, wife first), and a beat that is
        // not one may not carry the declaration. The role-level checks (they must be rendering roles and one of them the
        // wife) need the payload's roles, so they live in GroupSceneRules' caller Ã¢â‚¬â€ CatalogValidator Ã¢â‚¬â€ where a named
        // failure can cite the offending role.
        if (p.GroupScene is true)
        {
            if (p.GroupParticipants is not { Count: >= 3 } participants)
            {
                throw Invalid(
                    kind,
                    entryId,
                    "groupParticipants",
                    "a group scene names at least three participants (the wife and two men at minimum).");
            }

            RequireStringList(kind, entryId, "groupParticipants", participants);
        }
        else if (p.GroupParticipants is not null)
        {
            throw Invalid(kind, entryId, "groupParticipants", "is only allowed with groupScene: true.");
        }

        // THE CHEATING GRADIENT (2026-11-23): the authored betrayal weight and the act words are one record. An act-bearing
        // beat declares both; an ordinary beat declares neither. A weight outside 1-100, or words without a weight, is a
        // content error by name rather than a silent zero (a zero would make the act unrecorded and unjustifiable).
        if (p.BetrayalGravity is { } gravity)
        {
            if (gravity is < 1 or > 100)
            {
                throw Invalid(kind, entryId, "betrayalGravity", $"is {gravity}; the scale is 1-100 (intercourse is 80).");
            }

            RequireString(kind, entryId, "betrayalWhat", p.BetrayalWhat);
        }
        else if (p.BetrayalWhat is not null)
        {
            throw Invalid(kind, entryId, "betrayalWhat", "is only allowed with betrayalGravity.");
        }
    }

    private static void ValidateInitiator(string kind, string entryId, StoryletInitiator? initiator)
    {
        if (initiator is null)
            throw Invalid(kind, entryId, "initiator", "is required.");
        if (initiator.World is not null && initiator.World.Value is false)
            throw Invalid(kind, entryId, "initiator.world", "must be true when present.");
        var hasRole = initiator.Role is not null;
        var hasWorld = initiator.World is true;
        if (hasRole == hasWorld)
            throw Invalid(kind, entryId, "initiator", "must have exactly one of 'role' or 'world' (with world: true).");
        if (hasRole)
            RequireString(kind, entryId, "initiator.role", initiator.Role);
    }

    private static void ValidateOutcomeContract(string kind, string entryId, string field, OutcomeContract? contract)
    {
        if (contract is null)
            throw Invalid(kind, entryId, field, "is required.");
        RequireStringList(kind, entryId, $"{field}.mustInclude", contract.MustInclude);
        RequireStringList(kind, entryId, $"{field}.mustNot", contract.MustNot);
    }

    private static void ValidateStoryletContract(string kind, string entryId, string field, StoryletContract? contract)
    {
        if (contract is null)
            throw Invalid(kind, entryId, field, "is required.");
        RequireStringList(kind, entryId, $"{field}.mustInclude", contract.MustInclude);
        RequireStringList(kind, entryId, $"{field}.mustNot", contract.MustNot);
        RequireString(kind, entryId, $"{field}.stopCondition", contract.StopCondition);
        RequireItems(kind, entryId, $"{field}.covertActions", contract.CovertActions, (i, action) =>
        {
            RequireString(kind, entryId, $"{field}.covertActions[{i}].id", action.Id);
            RequireString(kind, entryId, $"{field}.covertActions[{i}].actorRole", action.ActorRole);
            RequireString(kind, entryId, $"{field}.covertActions[{i}].description", action.Description);
            RequireItems(kind, entryId, $"{field}.covertActions[{i}].noticing", action.Noticing, (j, noticing) =>
            {
                RequireString(kind, entryId, $"{field}.covertActions[{i}].noticing[{j}].observer", noticing.Observer);
                RequireString(kind, entryId, $"{field}.covertActions[{i}].noticing[{j}].propensity", noticing.Propensity);
            });
        });

        // The per-rung instruction sets (iteration 7): a key is a rung on the 1..5 scale, and a set that is declared must
        // say something - an empty list would silently fall back to the tender set, which is the defect it exists to fix.
        if (contract.MustIncludeByRung is { } byRung)
        {
            foreach (var pair in byRung)
            {
                if (pair.Key < 1 || pair.Key > 5)
                {
                    throw Invalid(kind, entryId, $"{field}.mustIncludeByRung", $"rung {pair.Key} is outside 1..5.");
                }

                RequireStringList(kind, entryId, $"{field}.mustIncludeByRung.{pair.Key}", pair.Value);
            }
        }
    }

    private static void ValidateCooldown(string kind, string entryId, string field, StoryletCooldown? cooldown)
    {
        if (cooldown is null)
            throw Invalid(kind, entryId, field, "is required.");
        if (cooldown.Minutes is null && cooldown.Steps is null)
            throw Invalid(kind, entryId, field, "requires at least one of 'minutes' or 'steps'.");
        if (cooldown.Minutes is not null && cooldown.Minutes.Value < 0)
            throw Invalid(kind, entryId, $"{field}.minutes", "must be non-negative.");
        if (cooldown.Steps is not null && cooldown.Steps.Value < 0)
            throw Invalid(kind, entryId, $"{field}.steps", "must be non-negative.");
        if (cooldown.Scope is null)
            throw Invalid(kind, entryId, $"{field}.scope", "is required.");
        if (cooldown.Scope is TagScope { Tag: var tag })
            RequireString(kind, entryId, $"{field}.scope.tag", tag);
    }

    private static void ValidateParticipantSpec(string kind, string entryId, StoryletParticipantSpec? participantSpec)
    {
        if (participantSpec is null)
        {
            return;
        }

        var otherMen = participantSpec.OtherMen;
        if (otherMen is null)
        {
            throw Invalid(kind, entryId, "participantSpec.otherMen", "is required when participantSpec is present.");
        }

        if (otherMen.Mode is null || !Enum.IsDefined(otherMen.Mode.Value))
        {
            throw Invalid(kind, entryId, "participantSpec.otherMen.mode", "is required and must be a supported mode.");
        }

        if (otherMen.Scope is null || !Enum.IsDefined(otherMen.Scope.Value))
        {
            throw Invalid(kind, entryId, "participantSpec.otherMen.scope", "is required and must be a supported scope.");
        }

        if (otherMen.Min is null)
        {
            throw Invalid(kind, entryId, "participantSpec.otherMen.min", "is required.");
        }

        if (otherMen.SymmetricSlots is null)
        {
            throw Invalid(kind, entryId, "participantSpec.otherMen.symmetricSlots", "is required.");
        }

        if (otherMen.RequiresJoinConsent is null)
        {
            throw Invalid(kind, entryId, "participantSpec.otherMen.requiresJoinConsent", "is required.");
        }

        var min = otherMen.Min.Value;
        var max = otherMen.Max;
        if (min < 0 || max is < 0 or > 9)
        {
            throw Invalid(kind, entryId, "participantSpec.otherMen.max", "must be between 0 and 9 when supplied.");
        }

        switch (otherMen.Mode.Value)
        {
            case ParticipantBindingMode.None when min != 0 || max != 0:
                throw Invalid(kind, entryId, "participantSpec.otherMen", "mode None requires min=0 and max=0.");
            case ParticipantBindingMode.Exact when max is null || min != max.Value || min is < 1 or > 2:
                throw Invalid(kind, entryId, "participantSpec.otherMen", "mode Exact requires min=max and a cardinality of 1 or 2.");
            case ParticipantBindingMode.AtLeast or ParticipantBindingMode.AllCurrent when min < 1:
                throw Invalid(kind, entryId, "participantSpec.otherMen.min", "must be at least 1 for AtLeast and AllCurrent modes.");
            case ParticipantBindingMode.AtLeast or ParticipantBindingMode.AllCurrent when max is not null && max < min:
                throw Invalid(kind, entryId, "participantSpec.otherMen.max", "must not be less than min.");
        }

        if (otherMen.SymmetricSlots is true
            && (otherMen.Mode != ParticipantBindingMode.Exact || min != 2))
        {
            throw Invalid(kind, entryId, "participantSpec.otherMen.symmetricSlots", "is only valid for Exact(2).");
        }

        if (participantSpec.Husband is null || !Enum.IsDefined(participantSpec.Husband.Value))
        {
            throw Invalid(kind, entryId, "participantSpec.husband", "is required and must be a supported requirement.");
        }

        if (participantSpec.AllowInSharedEncounter is null)
        {
            throw Invalid(kind, entryId, "participantSpec.allowInSharedEncounter", "is required.");
        }

        if (participantSpec.BudgetCost is null || participantSpec.BudgetCost <= 0)
        {
            throw Invalid(kind, entryId, "participantSpec.budgetCost", "is required and must be greater than zero.");
        }
    }

    private static void ValidateArcRecognizer(string kind, string entryId, ArcRecognizer p)
    {
        RequireItems(kind, entryId, "roles", p.Roles, (i, role) =>
        {
            RequireString(kind, entryId, $"roles[{i}].name", role.Name);
            RequireString(kind, entryId, $"roles[{i}].eligibility", role.Eligibility);
        });

        RequireItems(kind, entryId, "milestones", p.Milestones, (i, milestone) =>
        {
            RequireString(kind, entryId, $"milestones[{i}].id", milestone.Id);
            RequireString(kind, entryId, $"milestones[{i}].label", milestone.Label);
            RequireString(kind, entryId, $"milestones[{i}].factPattern", milestone.FactPattern);
        });

        if (p.Episode is not null)
        {
            RequireString(kind, entryId, "episode.start", p.Episode.Start);
            RequireString(kind, entryId, "episode.end", p.Episode.End);
        }

        if (p.Basins is null)
            throw Invalid(kind, entryId, "basins", "is required.");
        if (p.Basins.Count < 2)
            throw Invalid(kind, entryId, "basins", "must contain at least two basins.");
        RequireItems(kind, entryId, "basins", p.Basins, (i, basin) =>
        {
            RequireString(kind, entryId, $"basins[{i}].id", basin.Id);
            RequireString(kind, entryId, $"basins[{i}].label", basin.Label);
            RequireString(kind, entryId, $"basins[{i}].ending", basin.Ending);
            RequireString(kind, entryId, $"basins[{i}].predicate", basin.Predicate);
            RequireStringList(kind, entryId, $"basins[{i}].closingTags", basin.ClosingTags);
        });

        if (p.UnnamedBasin is null)
            throw Invalid(kind, entryId, "unnamedBasin", "is required.");
        RequireString(kind, entryId, "unnamedBasin.label", p.UnnamedBasin.Label);
        RequireStringList(kind, entryId, "unnamedBasin.closingTags", p.UnnamedBasin.ClosingTags);
    }

    private static void ValidateReasonDefinition(string kind, string entryId, ReasonDefinition p)
    {
        RequireString(kind, entryId, "subjectRole", p.SubjectRole);
        RequireString(kind, entryId, "entry", p.Entry);
        RequireString(kind, entryId, "exit", p.Exit);

        RequireItems(kind, entryId, "progress", p.Progress, (i, progress) =>
        {
            RequireString(kind, entryId, $"progress[{i}].factTypeId", progress.FactTypeId);
            RequireOptionalString(kind, entryId, $"progress[{i}].condition", progress.Condition);
            RequireString(kind, entryId, $"progress[{i}].amount", progress.Amount);
        });

        RequireOptionalString(kind, entryId, "driftPerHour", p.DriftPerHour);
    }

    private static void ValidateDriftRule(string kind, string entryId, DriftRule p)
    {
        RequireString(kind, entryId, "applies", p.Applies);
        RequireCelList(kind, entryId, "perHour", p.PerHour);
    }

    private static void ValidateBoundaryRule(string kind, string entryId, BoundaryRule p)
    {
        if (p.Scope is null)
            throw Invalid(kind, entryId, "scope", "is required.");
        if (p.Scope is ScenarioBoundaryScope { Scenario: var scenario })
            RequireString(kind, entryId, "scope.scenario", scenario);
        if (p.Scope is CharacterBoundaryScope { Character: var character })
            RequireString(kind, entryId, "scope.character", character);

        switch (p.Kind)
        {
            case BoundaryKind.Tag:
                RequireStringList(kind, entryId, "tags", p.Tags);
                break;
            case BoundaryKind.Predicate:
                RequireString(kind, entryId, "predicate", p.Predicate);
                break;
            case BoundaryKind.Lexicon:
                RequireStringList(kind, entryId, "lexicon", p.Lexicon);
                break;
        }

        // BOUNDARY-PROSE (2026-11-22): the rule's prose half. A Tag rule may carry a lexicon too (the tag filter and the
        // prose filter are one rule), so a present lexicon is validated for any kind. An absent one is the pre-existing
        // tag/predicate-only rule and stays valid.
        if (p.Lexicon is not null)
            RequireStringList(kind, entryId, "lexicon", p.Lexicon);

        if (p.Clause is not null)
            RequireString(kind, entryId, "clause", p.Clause);

        if (p.Sex is not null
            && !string.Equals(p.Sex, BoundaryRule.SameSex, StringComparison.Ordinal)
            && !string.Equals(p.Sex, BoundaryRule.OppositeSex, StringComparison.Ordinal))
        {
            throw Invalid(
                kind,
                entryId,
                "sex",
                $"must be '{BoundaryRule.SameSex}', '{BoundaryRule.OppositeSex}', or absent; got '{p.Sex}'.");
        }
    }

    private static void ValidateIntensityRung(string kind, string entryId, IntensityRung p)
    {
        if (p.Rung <= 0)
            throw Invalid(kind, entryId, "rung", "must be a positive integer (rungs are 1..n).");
        RequireString(kind, entryId, "label", p.Label);

        if (p.Directives is null)
            throw Invalid(kind, entryId, "directives", "is required.");
        RequireString(kind, entryId, "directives.scene", p.Directives.Scene);
        RequireString(kind, entryId, "directives.prose", p.Directives.Prose);
        RequireString(kind, entryId, "directives.voice", p.Directives.Voice);
        RequireString(kind, entryId, "directives.tone", p.Directives.Tone);
        RequireString(kind, entryId, "directives.focus", p.Directives.Focus);
        RequireString(kind, entryId, "directives.heat", p.Directives.Heat);

        RequireStringList(kind, entryId, "rulesOfThumb", p.RulesOfThumb);
        RequireStringList(kind, entryId, "avoid", p.Avoid);
        RequireString(kind, entryId, "imageNarrativePhase", p.ImageNarrativePhase);

        // D-437 (§0 ruling 1): every rung states its explicit-dialogue ceiling; the ruled map is data in the pack.
        if (p.SpeechExplicitnessCeiling is not { } ceiling)
            throw Invalid(kind, entryId, "speechExplicitnessCeiling", "is required (X0-X3): the pack must state the rung's explicit-dialogue ceiling.");
        if (ceiling < 0 || ceiling > 3)
            throw Invalid(kind, entryId, "speechExplicitnessCeiling", $"{ceiling} is outside the X0-X3 bands.");
    }

    private static void ValidateTimeframeProfile(string kind, string entryId, TimeframeProfile p)
    {
        if (p.Start is null)
            throw Invalid(kind, entryId, "start", "is required.");
        if (p.Start.DayIndex < 0)
            throw Invalid(kind, entryId, "start.dayIndex", "must be non-negative.");
        if (p.Start.MinuteOfDay < 0 || p.Start.MinuteOfDay >= 1440)
            throw Invalid(kind, entryId, "start.minuteOfDay", "must be between 0 and 1439.");

        if (p.SpanMinutes <= 0)
            throw Invalid(kind, entryId, "spanMinutes", "must be positive.");

        // STEP 10 (TIME-AND-OCCASIONS Ã‚Â§3.2): a span declares what one chapter of play is, and how many the span holds.
        // Required, never defaulted: the chapter unit is the scenario's SHAPE (one night versus a fourteen-day stay), and
        // a code default would be the engine guessing the shape the design says the content must declare.
        if (string.IsNullOrWhiteSpace(p.ChapterUnit))
            throw Invalid(kind, entryId, "chapterUnit", "is required ('night' or 'day'): the span must declare what one chapter of play is.");
        if (!TimeframeProfile.ChapterUnits.Contains(p.ChapterUnit, StringComparer.Ordinal))
            throw Invalid(kind, entryId, "chapterUnit", $"'{p.ChapterUnit}' is not a chapter unit (expected one of {string.Join(", ", TimeframeProfile.ChapterUnits)}).");

        var declaredDays = TimeframeProfile.DaysFor(p.SpanMinutes);
        if (p.Days is null)
            throw Invalid(kind, entryId, "days", "is required: the span must declare how many chapters (days) it holds.");
        if (p.Days.Value != declaredDays)
            throw Invalid(kind, entryId, "days", $"{p.Days.Value} does not match the span: {p.SpanMinutes} minutes is {declaredDays} day(s).");
        if (string.Equals(p.ChapterUnit, TimeframeProfile.ChapterUnitNight, StringComparison.Ordinal) && p.Days.Value != 1)
            throw Invalid(kind, entryId, "days", $"a 'night' chapter unit is a single chapter, but the span declares {p.Days.Value} day(s); a multi-day span declares chapterUnit 'day'.");

        RequireItems(kind, entryId, "intensityEnvelope", p.IntensityEnvelope, (i, point) =>
        {
            if (point.FromFraction < 0m || point.ToFraction > 1m)
                throw Invalid(kind, entryId, $"intensityEnvelope[{i}].fromFraction", "must be a fraction of the span between 0 and 1.");
            if (point.FromFraction > point.ToFraction)
                throw Invalid(kind, entryId, $"intensityEnvelope[{i}].fromFraction", $"fromFraction {point.FromFraction} exceeds toFraction {point.ToFraction}.");
            if (point.MaxRung <= 0)
                throw Invalid(kind, entryId, $"intensityEnvelope[{i}].maxRung", "must be positive.");
        });

        if (p.HistoryWindow is null)
            throw Invalid(kind, entryId, "historyWindow", "is required.");
        if (p.HistoryWindow.Steps < 0)
            throw Invalid(kind, entryId, "historyWindow.steps", "must be non-negative.");
        if (p.HistoryWindow.Hours < 0)
            throw Invalid(kind, entryId, "historyWindow.hours", "must be non-negative.");

        // D-501: writer-memory tiers. Every field is required and validated; there is no fallback for a missing or
        // out-of-range value. The presence check (DRAMA-CFG-002) runs before ValidateCore; these checks name invalid
        // values with the catalog validator's usual diagnostic.
        if (p.HistoryWindow.Memory is null)
            throw MissingTimeframeMemory(entryId, null);
        if (p.HistoryWindow.Memory.FullRecentBeats < 1)
            throw Invalid(kind, entryId, "historyWindow.memory.fullRecentBeats", "must be at least 1.");
        if (p.HistoryWindow.Memory.ExcerptOlderBeats < 0)
            throw Invalid(kind, entryId, "historyWindow.memory.excerptOlderBeats", "must be non-negative.");
        if (p.HistoryWindow.Memory.ExcerptSentences < 1)
            throw Invalid(kind, entryId, "historyWindow.memory.excerptSentences", "must be at least 1.");
        if (p.HistoryWindow.Memory.ExcerptMaxChars < 1)
            throw Invalid(kind, entryId, "historyWindow.memory.excerptMaxChars", "must be at least 1.");
        if (p.HistoryWindow.Memory.FullRecentBeats > p.HistoryWindow.Steps)
            throw Invalid(
                kind,
                entryId,
                "historyWindow.memory.fullRecentBeats",
                $"{p.HistoryWindow.Memory.FullRecentBeats} exceeds historyWindow.steps {p.HistoryWindow.Steps}.");
    }

    private static void RequireMinuteRange(string kind, string entryId, string field, MinuteRange range)
    {
        if (range is null)
            throw Invalid(kind, entryId, field, "is required.");
        if (range.Min < 0)
            throw Invalid(kind, entryId, $"{field}.min", "must be non-negative.");
        if (range.Max < range.Min)
            throw Invalid(kind, entryId, $"{field}.max", $"max {range.Max} is below min {range.Min}.");
    }

    private static void ValidateTempoBounds(string kind, string entryId, TempoBounds p)
    {
        if (!Enum.IsDefined(p.Mode))
            throw Invalid(kind, entryId, "mode", $"'{p.Mode}' is not a tempo mode.");

        if (p.WordTarget is null)
            throw Invalid(kind, entryId, "wordTarget", "is required.");
        if (p.WordTarget.Min < 0)
            throw Invalid(kind, entryId, "wordTarget.min", "must be non-negative.");
        if (p.WordTarget.Min > p.WordTarget.Max)
            throw Invalid(kind, entryId, "wordTarget.min", $"min {p.WordTarget.Min} exceeds max {p.WordTarget.Max}.");
    }

    private static void ValidateVerifierPolicy(string kind, string entryId, VerifierPolicy p)
    {
        if (p.MaxRepairs < 0)
            throw Invalid(kind, entryId, "maxRepairs", "must be non-negative.");

        if (p.PerClass is null)
            throw Invalid(kind, entryId, "perClass", "is required.");
        foreach (var className in VerifierClasses)
        {
            if (!p.PerClass.ContainsKey(className))
                throw Invalid(kind, entryId, "perClass", $"must contain a policy for class '{className}'.");
        }

        if (p.Deterministic is null)
            throw Invalid(kind, entryId, "deterministic", "is required.");
        if (p.Deterministic.WordBandTolerancePercent < 0)
            throw Invalid(kind, entryId, "deterministic.wordBandTolerancePercent", "must be non-negative.");

        // GROK-PROSE-FIRST (2026-12-28): the prose-first block is optional (absent = Strict), but when it is present
        // both flags are required: a missing flag is a named validation error, never a silent false.
        if (p.ProseFirst is not null)
        {
            if (p.ProseFirst.AdvisoryReplay is null)
                throw Invalid(kind, entryId, "proseFirst.advisoryReplay", "is required when the proseFirst block is present.");
            if (p.ProseFirst.AdvisoryRecap is null)
                throw Invalid(kind, entryId, "proseFirst.advisoryRecap", "is required when the proseFirst block is present.");
            // D-603 (2026-12-29): the opt-in narration extension is explicit; when present its flag is required, and
            // its absence keeps the older external-only narration contract.
            if (p.ProseFirst.Narration is { AllowParticipantInteriority: null })
                throw Invalid(kind, entryId, "proseFirst.narration.allowParticipantInteriority", "is required when the narration extension is present.");
        }
    }

    private static void ValidateTendencyBundle(string kind, string entryId, TendencyBundle p)
    {
        RequireItems(kind, entryId, "tagWeights", p.TagWeights, (i, weight) =>
        {
            RequireString(kind, entryId, $"tagWeights[{i}].tag", weight.Tag);
        });
        RequireStringList(kind, entryId, "recognizers", p.Recognizers);
        RequireOptionalString(kind, entryId, "scenarioDistinction", p.ScenarioDistinction);
    }

    private static void ValidateEngineSettings(string kind, string entryId, EngineSettings p, string payloadJson)
    {
        if (p.Routes is null)
            throw Invalid(kind, entryId, "routes", "is required; encounter route policy has no code default.");
        if (p.Routes.PrivateRoomMinAdmittedBand is < 1 or > 8)
            throw Invalid(kind, entryId, "routes.privateRoomMinAdmittedBand", "must be in 1..8.");
        if (p.Routes.WillingSlipMinAdmittedBand is < 1 or > 8)
            throw Invalid(kind, entryId, "routes.willingSlipMinAdmittedBand", "must be in 1..8.");
        if (p.Routes.MinPartyBeatsBeforeWillingRoute < 0)
            throw Invalid(kind, entryId, "routes.minPartyBeatsBeforeWillingRoute", "must be non-negative.");
        RequireRouteAlignment(kind, entryId, "routes.coverRouteAlignment", p.Routes.CoverRouteAlignment);
        RequireRouteAlignment(kind, entryId, "routes.talkSlipRouteAlignment", p.Routes.TalkSlipRouteAlignment);
        RequireRouteAlignment(kind, entryId, "routes.willingSlipRouteAlignment", p.Routes.WillingSlipRouteAlignment);
        RequireRouteAlignment(kind, entryId, "routes.privateRoomRouteAlignment", p.Routes.PrivateRoomRouteAlignment);

        // D-034/D-045 (2026-11-28): the pack must SAY whether the close goes through the extractor. A missing field is a
        // configuration error with a named message, never a silent default.
        if (p.CloseExtraction is null)
            throw Invalid(
                kind,
                entryId,
                "closeExtraction",
                "is required: the engine must state whether the close's prose goes through the same extractor as the "
                + "scene (true) or is prose only (false).");
        if (p.SnapshotEveryK <= 0)
            throw Invalid(kind, entryId, "snapshotEveryK", "must be positive.");
        if (p.PromptRetentionSteps < 0)
            throw Invalid(kind, entryId, "promptRetentionSteps", "must be non-negative.");
        if (p.SuggestionsTopK < 0)
            throw Invalid(kind, entryId, "suggestionsTopK", "must be non-negative.");
        RequireUnitInterval(kind, entryId, "tendencyInfluenceCap", p.TendencyInfluenceCap);
        if (p.GenesisClickSpread < 0m)
            throw Invalid(kind, entryId, "genesisClickSpread", "must be non-negative.");
        if (p.MaxRepairsGenesis < 0)
            throw Invalid(kind, entryId, "maxRepairsGenesis", "must be non-negative.");

        if (p.SectionBudgets is null)
            throw Invalid(kind, entryId, "sectionBudgets", "is required.");
        RequireNonNegative(kind, entryId, "sectionBudgets.system", p.SectionBudgets.System);
        RequireNonNegative(kind, entryId, "sectionBudgets.self", p.SectionBudgets.Self);
        RequireNonNegative(kind, entryId, "sectionBudgets.location", p.SectionBudgets.Location);
        RequireNonNegative(kind, entryId, "sectionBudgets.history", p.SectionBudgets.History);
        RequireNonNegative(kind, entryId, "sectionBudgets.beliefs", p.SectionBudgets.Beliefs);
        RequireNonNegative(kind, entryId, "sectionBudgets.contract", p.SectionBudgets.Contract);
        RequireNonNegative(kind, entryId, "sectionBudgets.style", p.SectionBudgets.Style);
        RequireNonNegative(kind, entryId, "sectionBudgets.format", p.SectionBudgets.Format);
        RequireNonNegative(kind, entryId, "sectionBudgets.anchor", p.SectionBudgets.Anchor);
        RequireNonNegative(kind, entryId, "sectionBudgets.frame", p.SectionBudgets.Frame);

        if (p.ChannelFormat is null)
            throw Invalid(kind, entryId, "channelFormat", "is required.");
        RequireString(kind, entryId, "channelFormat.publicTag", p.ChannelFormat.PublicTag);
        RequireString(kind, entryId, "channelFormat.covertTag", p.ChannelFormat.CovertTag);
        RequireString(kind, entryId, "channelFormat.privateTag", p.ChannelFormat.PrivateTag);

        RequireItems(kind, entryId, "modelSeeds", p.ModelSeeds, (i, seed) =>
        {
            RequireString(kind, entryId, $"modelSeeds[{i}].role", seed.Role);
            if (seed.Temperature < 0m)
                throw Invalid(kind, entryId, $"modelSeeds[{i}].temperature", "must be non-negative.");
            RequireUnitInterval(kind, entryId, $"modelSeeds[{i}].topP", seed.TopP);
            if (seed.MaxTokens <= 0)
                throw Invalid(kind, entryId, $"modelSeeds[{i}].maxTokens", "must be positive.");
            RequireString(kind, entryId, $"modelSeeds[{i}].thinking", seed.Thinking);
        });

        if (p.AutoPlay is null)
            throw Invalid(kind, entryId, "autoPlay", "is required.");
        if (p.AutoPlay.MaxSteps < 0)
            throw Invalid(kind, entryId, "autoPlay.maxSteps", "must be non-negative.");

        if (p.SessionDefaults is null)
            throw Invalid(kind, entryId, "sessionDefaults", "is required.");
        RequireUnitInterval(kind, entryId, "sessionDefaults.tendencyInfluence", p.SessionDefaults.TendencyInfluence);
        if (p.SessionDefaults.CrossingPropensityScale < 0m)
            throw Invalid(kind, entryId, "sessionDefaults.crossingPropensityScale", "must be non-negative.");
        if (p.SessionDefaults.IntensityFloor < 0)
            throw Invalid(kind, entryId, "sessionDefaults.intensityFloor", "must be non-negative.");
        if (p.SessionDefaults.IntensityCeiling < 0)
            throw Invalid(kind, entryId, "sessionDefaults.intensityCeiling", "must be non-negative.");
        if (p.SessionDefaults.IntensityFloor > p.SessionDefaults.IntensityCeiling)
            throw Invalid(kind, entryId, "sessionDefaults.intensityFloor", $"intensityFloor {p.SessionDefaults.IntensityFloor} exceeds intensityCeiling {p.SessionDefaults.IntensityCeiling}.");

        if (p.AdvanceResponse is null)
            throw Invalid(
                kind,
                entryId,
                "advanceResponse",
                "is required: one authored verdict-floor row per act band; there is no code default.");
        if (p.AdvanceResponse.Bands is null || p.AdvanceResponse.Bands.Count == 0)
            throw Invalid(
                kind,
                entryId,
                "advanceResponse.bands",
                "is required: one verdict-floor row per act band; there is no calculated fallback.");
        ValidateAdvanceResponseBands(kind, entryId, p.AdvanceResponse.Bands);
        if (p.AdvanceResponse.Formula is null)
            throw Invalid(kind, entryId, "advanceResponse.formula", "is required; willingness has no code formula.");
        if (p.AdvanceResponse.DeferralMinutes is null or <= 0)
            throw Invalid(kind, entryId, "advanceResponse.deferralMinutes", "must be greater than zero; no code interval is used.");
        if (p.AdvanceResponse.NonActBand is not { } nonActBand || nonActBand < 1)
            throw Invalid(kind, entryId, "advanceResponse.nonActBand", "is required and must be at least 1; no code band default is used.");
        if (!p.AdvanceResponse.Bands.Any(row => row.Band == nonActBand))
            throw Invalid(kind, entryId, "advanceResponse.nonActBand", $"must match an authored band in advanceResponse.bands (got {nonActBand}).");

        if (p.Finish is null)
            throw Invalid(kind, entryId, "finish", "is required; the intense-finish heat threshold and refractory policy have no code defaults.");
        RequireUnitInterval(kind, entryId, "finish.intenseWifeHeatThreshold", p.Finish.IntenseWifeHeatThreshold);
        if (p.Finish.RefractoryBase is not { } refractoryBase || refractoryBase <= 0m)
            throw Invalid(kind, entryId, "finish.refractoryBase", "is required and must be positive.");
        if (p.Finish.RefractoryRecoverySlope is not { } refractoryRecoverySlope || refractoryRecoverySlope < 0m)
            throw Invalid(kind, entryId, "finish.refractoryRecoverySlope", "is required and must be non-negative.");
        if (p.Finish.RefractoryMinBeats is not { } refractoryMinBeats || refractoryMinBeats < 0m)
            throw Invalid(kind, entryId, "finish.refractoryMinBeats", "is required and must be non-negative.");
        if (p.Finish.RefractoryMaxBeats is not { } refractoryMaxBeats || refractoryMaxBeats < refractoryMinBeats)
            throw Invalid(kind, entryId, "finish.refractoryMaxBeats", "is required and must be at least finish.refractoryMinBeats.");

        if (p.PostEncounter is null)
            throw Invalid(kind, entryId, "postEncounter", "is required; post-encounter window bounds have no code defaults.");
        if (p.PostEncounter.MaxBeats < 1)
            throw Invalid(kind, entryId, "postEncounter.maxBeats", "must be at least 1.");
        if (p.PostEncounter.WorldBeatsBeforeRealization < 0)
            throw Invalid(kind, entryId, "postEncounter.worldBeatsBeforeRealization", "must be non-negative.");
        if (p.PostEncounter.WorldBeatsBeforeRealization > p.PostEncounter.MaxBeats)
            throw Invalid(kind, entryId, "postEncounter.worldBeatsBeforeRealization", "must not exceed postEncounter.maxBeats.");

        if (p.Director is null)
            throw Invalid(kind, entryId, "director", "is required; director utility and urgency bounds have no code defaults.");
        RequireBoundedDecimal(kind, entryId, "director.husbandAlignedUtility", p.Director.HusbandAlignedUtility, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.husbandUnalignedUtility", p.Director.HusbandUnalignedUtility, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.husbandWatchingScale", p.Director.HusbandWatchingScale, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.husbandFacilitateOpenScale", p.Director.HusbandFacilitateOpenScale, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.husbandFacilitateCovertScale", p.Director.HusbandFacilitateCovertScale, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.husbandParticipatingScale", p.Director.HusbandParticipatingScale, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.husbandCoupleScale", p.Director.HusbandCoupleScale, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.husbandConfrontScale", p.Director.HusbandConfrontScale, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.husbandMaxUtility", p.Director.HusbandMaxUtility, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.displayBaseUtility", p.Director.DisplayBaseUtility, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.displayExhibitionismScale", p.Director.DisplayExhibitionismScale, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.displayMinUtility", p.Director.DisplayMinUtility, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.displayMaxUtility", p.Director.DisplayMaxUtility, 0m, 2m);
        if (p.Director.DisplayMinUtility > p.Director.DisplayMaxUtility)
            throw Invalid(kind, entryId, "director.displayMinUtility", "must not exceed director.displayMaxUtility.");
        RequireBoundedDecimal(kind, entryId, "director.urgencyMin", p.Director.UrgencyMin, 0m, 2m);
        RequireBoundedDecimal(kind, entryId, "director.urgencyMax", p.Director.UrgencyMax, 0m, 2m);
        if (p.Director.UrgencyMin > p.Director.UrgencyMax)
            throw Invalid(kind, entryId, "director.urgencyMin", "must not exceed director.urgencyMax.");
        if (p.Director.MaxOpenActContinuationBeats is not { } maxOpenActContinuationBeats || maxOpenActContinuationBeats < 0)
            throw Invalid(kind, entryId, "director.maxOpenActContinuationBeats", "is required and must be non-negative.");
        if (p.Director.RecentActFamilyWindow is not { } recentActFamilyWindow || recentActFamilyWindow < 0)
            throw Invalid(kind, entryId, "director.recentActFamilyWindow", "is required and must be non-negative.");
        if (p.Director.RecentActFamilyPenalty is not { } recentActFamilyPenalty || recentActFamilyPenalty <= 0m || recentActFamilyPenalty > 1m)
            throw Invalid(kind, entryId, "director.recentActFamilyPenalty", "is required and must be in (0, 1].");
        if (p.Director.RecentActFamilyPenaltyFloor is not { } recentActFamilyPenaltyFloor || recentActFamilyPenaltyFloor <= 0m || recentActFamilyPenaltyFloor > recentActFamilyPenalty)
            throw Invalid(kind, entryId, "director.recentActFamilyPenaltyFloor", "is required and must be in (0, director.recentActFamilyPenalty].");
        if (p.Director.ActBandFitSpread is not { } actBandFitSpread || actBandFitSpread < 0m || actBandFitSpread > 0.25m)
            throw Invalid(kind, entryId, "director.actBandFitSpread", "is required and must be in [0, 0.25].");
        if (p.Director.ActBandFitFloor is not { } actBandFitFloor || actBandFitFloor <= 0m || actBandFitFloor > 1m)
            throw Invalid(kind, entryId, "director.actBandFitFloor", "is required and must be in (0, 1].");
        if (p.Director.RecentRouteOpenerDamping is not { } recentRouteOpenerDamping || recentRouteOpenerDamping <= 0m || recentRouteOpenerDamping > 1m)
            throw Invalid(kind, entryId, "director.recentRouteOpenerDamping", "is required and must be in (0, 1].");
        if (p.Director.HesitantMaxWifeArousal is not { } hesitantMaxWifeArousal || hesitantMaxWifeArousal < 0m || hesitantMaxWifeArousal > 100m)
            throw Invalid(kind, entryId, "director.hesitantMaxWifeArousal", "is required and must be in [0, 100].");

        if (p.ClaimModes is null)
            throw Invalid(kind, entryId, "claimModes", "is required; claim-mode weights and bonuses have no code defaults.");
        if (p.ClaimModes.AttachmentCeiling <= 0m)
            throw Invalid(kind, entryId, "claimModes.attachmentCeiling", "must be positive.");
        if (p.ClaimModes.FacadeThemeBonus < 0m)
            throw Invalid(kind, entryId, "claimModes.facadeThemeBonus", "must be non-negative.");
        if (p.ClaimModes.StagThemeBonus < 0m)
            throw Invalid(kind, entryId, "claimModes.stagThemeBonus", "must be non-negative.");
        if (p.ClaimModes.HusbandJoinsBonus < 0m)
            throw Invalid(kind, entryId, "claimModes.husbandJoinsBonus", "must be non-negative.");
        if (p.ClaimModes.HusbandWatchesBonus < 0m)
            throw Invalid(kind, entryId, "claimModes.husbandWatchesBonus", "must be non-negative.");
        if (p.ClaimModes.PermittedArrangementWeight <= 0m)
            throw Invalid(kind, entryId, "claimModes.permittedArrangementWeight", "must be positive.");
        if (p.ClaimModes.PermittedNoArrangementWeight <= 0m)
            throw Invalid(kind, entryId, "claimModes.permittedNoArrangementWeight", "must be positive.");

        if (p.DisplayRisk is null)
            throw Invalid(kind, entryId, "displayRisk", "is required; display risk and thrill policy has no code defaults.");
        RequireBoundedDecimal(kind, entryId, "displayRisk.knownAttentiveFloor", p.DisplayRisk.KnownAttentiveFloor, 0m, 100m);
        if (p.DisplayRisk.AttentiveNearRisk < 0m)
            throw Invalid(kind, entryId, "displayRisk.attentiveNearRisk", "must be non-negative.");
        if (p.DisplayRisk.ObliviousNearRisk < 0m)
            throw Invalid(kind, entryId, "displayRisk.obliviousNearRisk", "must be non-negative.");
        if (p.DisplayRisk.BelievedNearThrillBonus < 0m)
            throw Invalid(kind, entryId, "displayRisk.believedNearThrillBonus", "must be non-negative.");

        if (p.Placement is null)
            throw Invalid(kind, entryId, "placement", "is required; affair placement house multipliers have no code defaults.");
        if (p.Placement.QuietHouseMultiplier <= 0m)
            throw Invalid(kind, entryId, "placement.quietHouseMultiplier", "must be positive.");
        if (p.Placement.NormalHouseMultiplier <= 0m)
            throw Invalid(kind, entryId, "placement.normalHouseMultiplier", "must be positive.");

        if (p.PrivateTarget is null)
            throw Invalid(kind, entryId, "privateTarget", "is required; position private word and sentence targets have no code defaults.");
        if (p.PrivateTarget.MinWords < 1)
            throw Invalid(kind, entryId, "privateTarget.minWords", "must be at least 1.");
        if (p.PrivateTarget.MaxWords < p.PrivateTarget.MinWords)
            throw Invalid(kind, entryId, "privateTarget.maxWords", "must be at least privateTarget.minWords.");
        if (p.PrivateTarget.MaxSentences < 1)
            throw Invalid(kind, entryId, "privateTarget.maxSentences", "must be at least 1.");

        if (p.Awareness is null)
            throw Invalid(kind, entryId, "awareness", "is required; husband awareness gain policy has no code defaults.");
        RequireBoundedDecimal(kind, entryId, "awareness.attentivenessPerNoticed", p.Awareness.AttentivenessPerNoticed, 0m, 100m);
        RequireBoundedDecimal(kind, entryId, "awareness.perceptivenessPerNoticed", p.Awareness.PerceptivenessPerNoticed, 0m, 100m);
        RequireBoundedDecimal(kind, entryId, "awareness.attentivenessPerNearDiscovery", p.Awareness.AttentivenessPerNearDiscovery, 0m, 100m);
        RequireBoundedDecimal(kind, entryId, "awareness.perceptivenessPerNearDiscovery", p.Awareness.PerceptivenessPerNearDiscovery, 0m, 100m);
        RequireBoundedDecimal(kind, entryId, "awareness.maxAttentivenessGainPerStep", p.Awareness.MaxAttentivenessGainPerStep, 0m, 100m);
        RequireBoundedDecimal(kind, entryId, "awareness.maxPerceptivenessGainPerStep", p.Awareness.MaxPerceptivenessGainPerStep, 0m, 100m);

        if (p.HusbandWitness is null)
            throw Invalid(kind, entryId, "husbandWitness", "is required; husband public-surface witness policy has no code defaults.");
        RequireBoundedDecimal(kind, entryId, "husbandWitness.perceptivenessWeight", p.HusbandWitness.PerceptivenessWeight, 0m, 1m);
        RequireBoundedDecimal(kind, entryId, "husbandWitness.attentivenessWeight", p.HusbandWitness.AttentivenessWeight, 0m, 1m);
        if (p.HusbandWitness.PerceptivenessWeight + p.HusbandWitness.AttentivenessWeight != 1m)
            throw Invalid(kind, entryId, "husbandWitness", "perceptivenessWeight + attentivenessWeight must equal 1.");
        RequireBoundedDecimal(kind, entryId, "husbandWitness.attentiveFloor", p.HusbandWitness.AttentiveFloor, 0m, 100m);

        if (p.HusbandResponse is null)
            throw Invalid(kind, entryId, "husbandResponse", "is required; husband response thresholds shared by the witness, display and watcher have no code defaults.");
        RequireBoundedDecimal(kind, entryId, "husbandResponse.confrontJealousy", p.HusbandResponse.ConfrontJealousy, 0m, 100m);
        RequireBoundedDecimal(kind, entryId, "husbandResponse.confrontTension", p.HusbandResponse.ConfrontTension, 0m, 100m);
        RequireBoundedDecimal(kind, entryId, "husbandResponse.confrontDiscretion", p.HusbandResponse.ConfrontDiscretion, 0m, 100m);
        RequireBoundedDecimal(kind, entryId, "husbandResponse.giveSpaceCompersionFloor", p.HusbandResponse.GiveSpaceCompersionFloor, 0m, 100m);
        RequireBoundedDecimal(kind, entryId, "husbandResponse.giveSpaceVoyeurismCeiling", p.HusbandResponse.GiveSpaceVoyeurismCeiling, 0m, 100m);
        RequireBoundedDecimal(kind, entryId, "husbandResponse.joinCompersion", p.HusbandResponse.JoinCompersion, 0m, 100m);
        RequireBoundedDecimal(kind, entryId, "husbandResponse.joinAssertiveness", p.HusbandResponse.JoinAssertiveness, 0m, 100m);
        RequireBoundedDecimal(kind, entryId, "husbandResponse.watchVoyeurism", p.HusbandResponse.WatchVoyeurism, 0m, 100m);
        RequireBoundedDecimal(kind, entryId, "husbandResponse.watchRiskTolerance", p.HusbandResponse.WatchRiskTolerance, 0m, 100m);

        if (p.HusbandInterrupt is null)
            throw Invalid(kind, entryId, "husbandInterrupt", "is required; oblivious-husband interrupt policy has no code defaults.");
        RequireBoundedDecimal(kind, entryId, "husbandInterrupt.baseChance", p.HusbandInterrupt.BaseChance, 0m, 1m);
        RequireBoundedDecimal(kind, entryId, "husbandInterrupt.walkInChance", p.HusbandInterrupt.WalkInChance, 0m, 1m);
        RequireBoundedDecimal(kind, entryId, "husbandInterrupt.trafficChance", p.HusbandInterrupt.TrafficChance, 0m, 1m);
        RequireBoundedDecimal(kind, entryId, "husbandInterrupt.encounterRiskChance", p.HusbandInterrupt.EncounterRiskChance, 0m, 1m);
        RequireBoundedDecimal(kind, entryId, "husbandInterrupt.obliviousPerceptivenessCeiling", p.HusbandInterrupt.ObliviousPerceptivenessCeiling, 0m, 100m);

        RequireExposureRiskPresence(entryId, payloadJson);

        var exposureRisk = p.ExposureRisk!;
        if (exposureRisk.WifeWillingness is null)
            throw Invalid(kind, entryId, "exposureRisk.wifeWillingness", "is required.");
        RequireWeights(kind, entryId, "exposureRisk.wifeWillingness.weights", exposureRisk.WifeWillingness.Weights);
        if (exposureRisk.WifeWillingness.TierThresholds is null)
            throw Invalid(kind, entryId, "exposureRisk.wifeWillingness.tierThresholds", "is required.");
        var thresholds = exposureRisk.WifeWillingness.TierThresholds;
        if (thresholds.Freed < 0m || thresholds.Bare < thresholds.Freed || thresholds.Undressed < thresholds.Bare)
            throw Invalid(kind, entryId, "exposureRisk.wifeWillingness.tierThresholds", "must be ordered 0 <= freed <= bare <= undressed.");
        if (exposureRisk.StateBonus is null)
            throw Invalid(kind, entryId, "exposureRisk.stateBonus", "is required.");
        if (exposureRisk.StateBonus.MaxTiers < 0)
            throw Invalid(kind, entryId, "exposureRisk.stateBonus.maxTiers", "must be non-negative.");
        if (exposureRisk.StateBonus.Threshold < 0m || exposureRisk.StateBonus.Threshold > 100m)
            throw Invalid(kind, entryId, "exposureRisk.stateBonus.threshold", "must be in 0..100.");
        RequireWeights(kind, entryId, "exposureRisk.stateBonus.weights", exposureRisk.StateBonus.Weights);
        if (exposureRisk.HusbandCaution is null)
            throw Invalid(kind, entryId, "exposureRisk.husbandCaution", "is required.");
        if (exposureRisk.HusbandCaution.WatchfulFloor < 0m || exposureRisk.HusbandCaution.WatchfulFloor > 100m)
            throw Invalid(kind, entryId, "exposureRisk.husbandCaution.watchfulFloor", "must be in 0..100.");
        RequireTierCap(kind, entryId, "exposureRisk.husbandCaution.nearWatchfulCap", exposureRisk.HusbandCaution.NearWatchfulCap);
        RequireTierCap(kind, entryId, "exposureRisk.husbandCaution.nearObliviousCap", exposureRisk.HusbandCaution.NearObliviousCap);
        RequireTierCap(kind, entryId, "exposureRisk.husbandCaution.believedFarCap", exposureRisk.HusbandCaution.BelievedFarCap);
        RequireTierCap(kind, entryId, "exposureRisk.husbandCaution.unknownCap", exposureRisk.HusbandCaution.UnknownCap);
        if (exposureRisk.OtherMan is null)
            throw Invalid(kind, entryId, "exposureRisk.otherMan", "is required.");
        if (exposureRisk.OtherMan.MaxTierDelta < 0 || exposureRisk.OtherMan.MaxTierDelta > 1)
            throw Invalid(kind, entryId, "exposureRisk.otherMan.maxTierDelta", "must be in 0..1.");
        RequireWeights(kind, entryId, "exposureRisk.otherMan.weights", exposureRisk.OtherMan.Weights);
        if (exposureRisk.HardCeilings is null)
            throw Invalid(kind, entryId, "exposureRisk.hardCeilings", "is required.");
        RequireTierCap(kind, entryId, "exposureRisk.hardCeilings.visibleBystanderCap", exposureRisk.HardCeilings.VisibleBystanderCap);
        RequireTierCap(kind, entryId, "exposureRisk.hardCeilings.walkInUnlockedCap", exposureRisk.HardCeilings.WalkInUnlockedCap);
        RequireTierCap(kind, entryId, "exposureRisk.hardCeilings.highTrafficCap", exposureRisk.HardCeilings.HighTrafficCap);
        RequireTierCap(kind, entryId, "exposureRisk.hardCeilings.nearbyPeopleCap", exposureRisk.HardCeilings.NearbyPeopleCap);
        if (exposureRisk.HardCeilings.MaxCoverDiscoverRisk is not { } maxCoverDiscoverRisk
            || maxCoverDiscoverRisk < 0m
            || maxCoverDiscoverRisk > 100m)
        {
            throw Invalid(
                kind,
                entryId,
                "exposureRisk.hardCeilings.maxCoverDiscoverRisk",
                "is required and must be between 0 and 100.");
        }

        RequireFacadeVoiceFields(kind, entryId, p, payloadJson);
    }

    /// <summary>
    /// D-568: when the payload's speech block IS present, its four facade-voice fields are required, must be integral
    /// numbers, and must sit in their authored bands (ceiling/intensity 0-3, amount 0-5). A payload without a speech
    /// block is untouched — the block itself stays optional and its existing validation is unchanged.
    /// </summary>
    private static void RequireFacadeVoiceFields(string kind, string entryId, EngineSettings p, string payloadJson)
    {
        using var document = JsonDocument.Parse(payloadJson);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("speech", out var speech)
            || speech.ValueKind != JsonValueKind.Object)
            return;

        RequireFacadeInt(kind, entryId, speech, "facadeConversationCeiling", "is required when the speech block is present and must be an integral number in 0-3.");
        RequireFacadeInt(kind, entryId, speech, "facadeWhisperCeiling", "is required when the speech block is present and must be an integral number in 0-3.");
        RequireFacadeInt(kind, entryId, speech, "facadeWhisperAmount", "is required when the speech block is present and must be an integral number in 0-5.");
        RequireFacadeInt(kind, entryId, speech, "facadeNonSpokenIntensity", "is required when the speech block is present and must be an integral number in 0-3.");

        if (p.Speech is not { } settings)
            return;
        if (settings.FacadeConversationCeiling is not { } conversationCeiling || conversationCeiling < 0 || conversationCeiling > 3)
            throw Invalid(kind, entryId, "speech.facadeConversationCeiling", "must be in 0..3.");
        if (settings.FacadeWhisperCeiling is not { } whisperCeiling || whisperCeiling < 0 || whisperCeiling > 3)
            throw Invalid(kind, entryId, "speech.facadeWhisperCeiling", "must be in 0..3.");
        if (settings.FacadeWhisperAmount is not { } whisperAmount || whisperAmount < 0 || whisperAmount > 5)
            throw Invalid(kind, entryId, "speech.facadeWhisperAmount", "must be in 0..5.");
        if (settings.FacadeNonSpokenIntensity is not { } nonSpokenIntensity || nonSpokenIntensity < 0 || nonSpokenIntensity > 3)
            throw Invalid(kind, entryId, "speech.facadeNonSpokenIntensity", "must be in 0..3.");
    }

    private static void RequireFacadeInt(string kind, string entryId, JsonElement speech, string property, string reason)
    {
        if (!speech.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.Number)
            throw Invalid(kind, entryId, $"speech.{property}", reason);
        if (!value.TryGetInt64(out _))
            throw Invalid(kind, entryId, $"speech.{property}", "must be an integral number, not a fraction.");
    }

    private static void RequireExposureRiskPresence(string entryId, string payloadJson)
    {
        using var document = JsonDocument.Parse(payloadJson);
        var root = document.RootElement;
        if (!root.TryGetProperty("exposureRisk", out var exposureRisk) || exposureRisk.ValueKind != JsonValueKind.Object)
            throw MissingExposureStateBonus(entryId, "exposureRisk");
        if (!exposureRisk.TryGetProperty("stateBonus", out var stateBonus) || stateBonus.ValueKind != JsonValueKind.Object)
            throw MissingExposureStateBonus(entryId, "exposureRisk.stateBonus");
        if (!stateBonus.TryGetProperty("maxTiers", out var maxTiers) || maxTiers.ValueKind == JsonValueKind.Null)
            throw MissingExposureStateBonus(entryId, "exposureRisk.stateBonus.maxTiers");
        if (exposureRisk.TryGetProperty("otherMan", out var otherMan)
            && otherMan.ValueKind == JsonValueKind.Object
            && (!otherMan.TryGetProperty("maxTierDelta", out var maxTierDelta) || maxTierDelta.ValueKind == JsonValueKind.Null))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{CatalogKinds.EngineSettings}', EntryId='{entryId}', Field='exposureRisk.otherMan.maxTierDelta': "
                + "is required; the other-man exposure tier delta has no code default.");
        }
    }

    private static DramaConfigurationException MissingExposureStateBonus(string entryId, string field) =>
        new("DRAMA-CFG-002",
            $"Kind='{CatalogKinds.EngineSettings}', EntryId='{entryId}', Field='{field}': is required; "
            + "the exposure state-bonus maximum has no code default.");

    private static void ValidateAdvanceResponseBands(
        string kind,
        string entryId,
        IReadOnlyList<AdvanceResponseBand> bands)
    {
        var expected = 1;
        var previousAccept = -1m;
        var previousCompromise = -1m;
        var previousDefer = -1m;
        foreach (var row in bands)
        {
            if (row.Band != expected)
                throw Invalid(
                    kind,
                    entryId,
                    "advanceResponse.bands",
                    $"must contain exactly one contiguous row per act band starting at 1; expected band {expected}, "
                    + $"found {row.Band}. A missing or duplicate band is a configuration failure, not a default.");
            if (row.DeferFloor < 0m
                || row.CompromiseFloor <= row.DeferFloor
                || row.AcceptFloor <= row.CompromiseFloor)
            {
                throw Invalid(
                    kind,
                    entryId,
                    $"advanceResponse.bands[{row.Band}]",
                    "must satisfy 0 <= deferFloor < compromiseFloor < acceptFloor.");
            }

            if (row.AcceptFloor < previousAccept
                || row.CompromiseFloor < previousCompromise
                || row.DeferFloor < previousDefer)
            {
                throw Invalid(
                    kind,
                    entryId,
                    $"advanceResponse.bands[{row.Band}]",
                    "must not lower a floor below the previous band: a higher band never becomes easier.");
            }

            previousAccept = row.AcceptFloor;
            previousCompromise = row.CompromiseFloor;
            previousDefer = row.DeferFloor;
            expected++;
        }
    }

    private static void RequireWeights(
        string kind,
        string entryId,
        string field,
        IReadOnlyDictionary<string, decimal> weights)
    {
        if (weights is null || weights.Count == 0)
            throw Invalid(kind, entryId, field, "must be a non-empty dimension->weight map.");
        foreach (var pair in weights)
        {
            RequireString(kind, entryId, field + "." + pair.Key, pair.Key);
            if (pair.Value == 0m)
                throw Invalid(kind, entryId, field + "." + pair.Key, "a zero weight is not an authored term.");
        }
    }

    private static void RequireTierCap(string kind, string entryId, string field, int value)
    {
        if (value < 0 || value > 3)
            throw Invalid(kind, entryId, field, "a tier cap must be in 0..3 (cloth..undressed).");
    }

    private static void ValidateWritingStyle(string kind, string entryId, WritingStyle p)
    {
        RequireStringList(kind, entryId, "directives", p.Directives);
        RequireString(kind, entryId, "perspective", p.Perspective);
        RequireString(kind, entryId, "tense", p.Tense);
        RequireStringList(kind, entryId, "avoid", p.Avoid);

        // The per-rung directive sets (iteration 8): a rung on the 1..5 scale, and a declared set must say something -
        // an empty list would silently fall back to the style's own text, which is the conflict the map exists to fix.
        if (p.DirectivesByRung is { } byRung)
        {
            foreach (var pair in byRung)
            {
                if (pair.Key < 1 || pair.Key > 5)
                {
                    throw Invalid(kind, entryId, "directivesByRung", $"rung {pair.Key} is outside 1..5.");
                }

                RequireStringList(kind, entryId, $"directivesByRung.{pair.Key}", pair.Value);
            }
        }
    }

    private static void ValidateRoleDefinition(string kind, string entryId, RoleDefinition p)
    {
        RequireString(kind, entryId, "roleId", p.RoleId);
        RequireStringList(kind, entryId, "agendaTags", p.AgendaTags);
        RequireStringList(kind, entryId, "transgressionAgendaTags", p.TransgressionAgendaTags);

        if (p.PresetLayers is null)
            throw Invalid(kind, entryId, "presetLayers", "is required.");

        RequireItems(kind, entryId, "dimensionRanges", p.DimensionRanges, (i, range) =>
        {
            RequireDimensionRange(kind, entryId, $"dimensionRanges[{i}]", range);
        });
    }

    private static void ValidateCharacterPreset(string kind, string entryId, CharacterPreset p)
    {
        RequireStringList(kind, entryId, "roles", p.Roles);

        RequireItems(kind, entryId, "ranges", p.Ranges, (i, range) =>
        {
            RequireDimensionRange(kind, entryId, $"ranges[{i}]", range);
        });

        RequireOptionalStringList(kind, entryId, "traitTags", p.TraitTags);
        RequireOptionalStringList(kind, entryId, "attractions", p.Attractions);
        RequireOptionalPoolAndCount(kind, entryId, "desires", p.Desires);
        RequireOptionalPoolAndCount(kind, entryId, "fantasies", p.Fantasies);
        RequireOptionalStringList(kind, entryId, "softLimits", p.SoftLimits);

        if (p.Couple is not null)
            ValidateCouplePreset(kind, entryId, "couple", p.Couple);

        RequireOptionalString(kind, entryId, "voice", p.Voice);
    }

    private static void ValidateCouplePreset(string kind, string entryId, string field, CouplePreset couple)
    {
        RequireStringList(kind, entryId, $"{field}.types", couple.Types);
        RequireRange(kind, entryId, $"{field}.frequency", couple.Frequency);
        RequireRange(kind, entryId, $"{field}.variety", couple.Variety);
        RequireRange(kind, entryId, $"{field}.initiativeBalance", couple.InitiativeBalance);
        RequireRoleRanges(kind, entryId, $"{field}.satisfaction", couple.Satisfaction);
        RequireRoleRanges(kind, entryId, $"{field}.love", couple.Love);
        RequireRoleRanges(kind, entryId, $"{field}.commitment", couple.Commitment);
        RequireRoleRanges(kind, entryId, $"{field}.resentment", couple.Resentment);
    }

    private static void ValidateCharacterDefinition(string kind, string entryId, CharacterDefinition p)
    {
        if (p.Identity is null)
            throw Invalid(kind, entryId, "identity", "is required.");
        RequireOptionalString(kind, entryId, "identity.ref", p.Identity.Ref);

        if (p.Presets is null)
            throw Invalid(kind, entryId, "presets", "is required.");
        ValidatePresetOptions(kind, entryId, "presets.personality", p.Presets.Personality);
        ValidatePresetOptions(kind, entryId, "presets.sexualSelf", p.Presets.SexualSelf);
        if (p.Presets.Circumstance is not null)
            ValidatePresetOptions(kind, entryId, "presets.circumstance", p.Presets.Circumstance);

        RequireOptionalItems(kind, entryId, "narrow", p.Narrow, (i, range) =>
        {
            RequireDimensionRange(kind, entryId, $"narrow[{i}]", range);
        });

        RequireStringList(kind, entryId, "hardLimits", p.HardLimits);

        RequireItems(kind, entryId, "statedFacts", p.StatedFacts, (i, seed) =>
        {
            ValidatePropositionSeed(kind, entryId, $"statedFacts[{i}]", seed);
        });

        RequireString(kind, entryId, "voice", p.Voice);

        // D-437 (§0 ruling 3) / D-512 / D-525: every cast member carries an authored speech profile; a missing one is a
        // named load failure, never an inferred default. The bands are bounded ranges; the adoration and husband-reference
        // bands are enums (D-525: the other man's restored husband-reference ladder).
        if (p.SpeechProfile is not { } speech)
            throw Invalid(kind, entryId, "speechProfile", "is required: every character authors a speech profile (vocal range, explicit range, adoration band, husband-reference band).");
        ValidateSpeechProfile(kind, entryId, speech);

        // D-437 (§0 ruling 11): optional weighted options. When authored, genesis draws one per session; an empty list
        // is treated as absent (the standing profile governs), and every option's profile is validated like the
        // standing one.
        if (p.SpeechOptions is { Count: > 0 })
        {
            RequireItems(kind, entryId, "speechOptions", p.SpeechOptions, (i, option) =>
            {
                if (option is null)
                    throw Invalid(kind, entryId, $"speechOptions[{i}]", "is required.");
                if (option.Profile is null)
                    throw Invalid(kind, entryId, $"speechOptions[{i}].profile", "is required.");
                ValidateSpeechProfile(kind, entryId, option.Profile);
                if (option.Weight <= 0m)
                    throw Invalid(kind, entryId, $"speechOptions[{i}].weight", $"{option.Weight} must be positive.");
            });
        }
        else if (p.SpeechOptions is not null)
        {
            throw Invalid(kind, entryId, "speechOptions", "an authored options list may not be empty: remove the field to let the standing profile govern.");
        }
    }

    private static void ValidateSpeechProfile(string kind, string entryId, SpeechProfile p)
    {
        if (p.VocalMin < SpeechProfile.VocalFloor || p.VocalMin > SpeechProfile.VocalCeiling)
            throw Invalid(kind, entryId, "speechProfile.vocalMin", $"{p.VocalMin} is outside the V0-V5 bands.");
        if (p.VocalMax < SpeechProfile.VocalFloor || p.VocalMax > SpeechProfile.VocalCeiling)
            throw Invalid(kind, entryId, "speechProfile.vocalMax", $"{p.VocalMax} is outside the V0-V5 bands.");
        if (p.VocalMin > p.VocalMax)
            throw Invalid(kind, entryId, "speechProfile.vocalMin", $"{p.VocalMin} exceeds vocalMax {p.VocalMax}.");
        if (p.ExplicitMin < SpeechProfile.ExplicitFloor || p.ExplicitMin > SpeechProfile.ExplicitCeiling)
            throw Invalid(kind, entryId, "speechProfile.explicitMin", $"{p.ExplicitMin} is outside the X0-X3 bands.");
        if (p.ExplicitMax < SpeechProfile.ExplicitFloor || p.ExplicitMax > SpeechProfile.ExplicitCeiling)
            throw Invalid(kind, entryId, "speechProfile.explicitMax", $"{p.ExplicitMax} is outside the X0-X3 bands.");
        if (p.ExplicitMin > p.ExplicitMax)
            throw Invalid(kind, entryId, "speechProfile.explicitMin", $"{p.ExplicitMin} exceeds explicitMax {p.ExplicitMax}.");
        if (!Enum.IsDefined(p.Adoration))
            throw Invalid(kind, entryId, "speechProfile.adoration", $"{p.Adoration} is not an adoration band (none, praise, adore, compare, claim).");
        if (!Enum.IsDefined(p.HusbandReference))
            throw Invalid(kind, entryId, "speechProfile.husbandReference", $"{p.HusbandReference} is not a husband-reference band (none, mention, compare, claim).");
    }

    private static void ValidateOriginType(string kind, string entryId, OriginType p)
    {
        if (p.Ranges is null)
            throw Invalid(kind, entryId, "ranges", "is required.");
        RequireRange(kind, entryId, "ranges.access", p.Ranges.Access);
        RequireRange(kind, entryId, "ranges.familiarity", p.Ranges.Familiarity);
        RequireRange(kind, entryId, "ranges.stakes", p.Ranges.Stakes);
        RequireOptionalRange(kind, entryId, "ranges.trustWithHusband", p.Ranges.TrustWithHusband);
        RequireOptionalRange(kind, entryId, "ranges.closenessWithHusband", p.Ranges.ClosenessWithHusband);
        RequireOptionalRange(kind, entryId, "ranges.power", p.Ranges.Power);

        RequireStringList(kind, entryId, "discoveryChannels", p.DiscoveryChannels);

        RequireItems(kind, entryId, "impliedRelations", p.ImpliedRelations, (i, relation) =>
        {
            RequireString(kind, entryId, $"impliedRelations[{i}].label", relation.Label);
            RequireString(kind, entryId, $"impliedRelations[{i}].relation", relation.Relation);
        });

        RequireItems(kind, entryId, "backstoryFacts", p.BackstoryFacts, (i, fact) =>
        {
            RequireString(kind, entryId, $"backstoryFacts[{i}].factTypeId", fact.FactTypeId);
            if (fact.Args is null)
                throw Invalid(kind, entryId, $"backstoryFacts[{i}].args", "is required.");
        });

        // D-619: the writer-facing relationship note is optional, but when present it must be a usable one-line note,
        // not a blank string or an unbounded essay.
        if (p.WriterNote is not null)
        {
            if (string.IsNullOrWhiteSpace(p.WriterNote))
                throw Invalid(kind, entryId, "writerNote", "must be a non-empty string when present.");
            if (p.WriterNote.Length > MaxOriginWriterNoteLength)
                throw Invalid(kind, entryId, "writerNote", $"must be at most {MaxOriginWriterNoteLength} characters.");
        }
    }

    private static void ValidateCompatibilityRule(string kind, string entryId, CompatibilityRule p)
    {
        RequireString(kind, entryId, "applies", p.Applies);
        RequireItems(kind, entryId, "effects", p.Effects, (i, effect) =>
        {
            RequireString(kind, entryId, $"effects[{i}].dimension", effect.Dimension);
            RequireString(kind, entryId, $"effects[{i}].amount", effect.Amount);
        });
    }

    private static void ValidateGenesisRule(string kind, string entryId, GenesisRule p)
    {
        if (p.RuleKind is GenesisRuleKind.NeedSeed or GenesisRuleKind.AffectSeed)
        {
            RequireString(kind, entryId, "target", p.Target);
            RequireString(kind, entryId, "value", p.Value);
        }
        else
        {
            RequireString(kind, entryId, "predicate", p.Predicate);
            RequireString(kind, entryId, "code", p.Code);
            RequireString(kind, entryId, "message", p.Message);
            if (p.Resolutions is null || p.Resolutions.Count == 0)
                throw Invalid(kind, entryId, "resolutions", "must contain at least one resolution.");
            RequireStringList(kind, entryId, "resolutions", p.Resolutions);
        }
    }

    private static void ValidateVocabulary(string kind, string entryId, Vocabulary p)
    {
        RequireString(kind, entryId, "listId", p.ListId);
        RequireItems(kind, entryId, "entries", p.Entries, (i, entry) =>
        {
            RequireString(kind, entryId, $"entries[{i}].key", entry.Key);
            RequireString(kind, entryId, $"entries[{i}].label", entry.Label);
            RequireString(kind, entryId, $"entries[{i}].description", entry.Description);
        });
    }

    private static void ValidateScenarioSetup(string kind, string entryId, ScenarioSetup p)
    {
        RequireString(kind, entryId, "timeframeId", p.TimeframeId);
        RequireString(kind, entryId, "writingStyleId", p.WritingStyleId);

        // A5-02: what is true of the setting at every beat, not only the prologue. Required: there is no default and no
        // derivation from another field, so a setup that omits it is a named schema failure instead of a setting the
        // writer has to invent.
        RequireString(kind, entryId, "settingAnchor", p.SettingAnchor);

        // FINISH-SYSTEM-DESIGN decision 12 / S1b: the scene END predicate is pack data and optional. It is validated
        // here for SHAPE (a non-blank expression when present) and type-checked against the dimension registry by
        // CatalogValidator, so a thesaurus of misspelled dimensions fails at load, not mid-session.
        RequireOptionalString(kind, entryId, "sceneSatiety", p.SceneSatiety);

        // POST-CROSSING (2026-12-09): the scenario's authored cheating line is the STORY, never a gate. Absent is the
        // plan's default (`manual`); a present value must be one of the authored values, because a typo would otherwise
        // become a line no rationalisation beat can ever read and the "it was only a handjob" story would silently never
        // play.
        if (p.CheatingLine is not null && !DreamGenClone.Domain.RolePlay.Drama.Director.CheatingLine.IsKnown(p.CheatingLine))
        {
            throw Invalid(
                kind,
                entryId,
                "cheatingLine",
                "must be one of flirt, kiss, manual, oral, penetrative (or absent for the default manual).");
        }

        RequireItems(kind, entryId, "cast", p.Cast, (i, member) =>
        {
            RequireString(kind, entryId, $"cast[{i}].agentId", member.AgentId);
            RequireString(kind, entryId, $"cast[{i}].characterDefinitionId", member.CharacterDefinitionId);
            RequireString(kind, entryId, $"cast[{i}].role", member.Role);
            RequireItems(kind, entryId, $"cast[{i}].statedFacts", member.StatedFacts, (j, seed) =>
            {
                ValidatePropositionSeed(kind, entryId, $"cast[{i}].statedFacts[{j}]", seed);
            });
        });
        RequireItems(kind, entryId, "pairs", p.Pairs, (i, pair) =>
        {
            RequireString(kind, entryId, $"pairs[{i}].a", pair.A);
            RequireString(kind, entryId, $"pairs[{i}].b", pair.B);
            RequireOptionalString(kind, entryId, $"pairs[{i}].originTypeId", pair.OriginTypeId);
            RequireItems(kind, entryId, $"pairs[{i}].statedFacts", pair.StatedFacts, (j, seed) =>
            {
                ValidatePropositionSeed(kind, entryId, $"pairs[{i}].statedFacts[{j}]", seed);
            });
        });

        RequireItems(kind, entryId, "couples", p.Couples, (i, couple) =>
        {
            RequireString(kind, entryId, $"couples[{i}].a", couple.A);
            RequireString(kind, entryId, $"couples[{i}].b", couple.B);
            ValidatePresetOptions(kind, entryId, $"couples[{i}].marriage", couple.Marriage);
            if (couple.Stated is not null)
            {
                RequireOptionalString(kind, entryId, $"couples[{i}].stated.type", couple.Stated.Type);
            }
        });

        RequireOptionalString(kind, entryId, "arrangement", p.Arrangement);

        RequireItems(kind, entryId, "locations", p.Locations, (i, location) =>
        {
            RequireString(kind, entryId, $"locations[{i}].id", location.Id);
            RequireString(kind, entryId, $"locations[{i}].label", location.Label);
            RequireOptionalString(kind, entryId, $"locations[{i}].legacyLocationId", location.LegacyLocationId);
            if (location.Privacy < 0m || location.Privacy > 100m)
                throw Invalid(kind, entryId, $"locations[{i}].privacy", "must be between 0 and 100.");
            RequireStringList(kind, entryId, $"locations[{i}].adjacent", location.Adjacent);
            RequireOptionalString(kind, entryId, $"locations[{i}].voyeurDescription", location.VoyeurDescription);
            ValidatePlaceAffordances(kind, entryId, i, location);
        });

        RequireItems(kind, entryId, "startPresence", p.StartPresence, (i, presence) =>
        {
            RequireString(kind, entryId, $"startPresence[{i}].agentId", presence.AgentId);
            RequireString(kind, entryId, $"startPresence[{i}].locationId", presence.LocationId);
        });

        // The cast cross-reference rule (2026-12-01): every relationship, marriage and start presence is about the setup's
        // OWN cast. Removing a cast row used to leave these rows behind, and the setup then looked valid here and failed
        // much later inside genesis (GEN-011) with raw agent ids Ã¢â‚¬â€ so this is the right layer to refuse it, before a
        // session can be created against content that cannot start.
        var dangling = ScenarioSetupReferences.FindDanglingReferences(p);
        if (dangling.Count > 0)
        {
            throw Invalid(kind, entryId, dangling[0].Field, ScenarioSetupReferences.Describe(p, dangling));
        }

        RequireStringList(kind, entryId, "openingStoryletIds", p.OpeningStoryletIds);

        RequireItems(kind, entryId, "tendencies", p.Tendencies, (i, tendency) =>
        {
            RequireString(kind, entryId, $"tendencies[{i}].tendencyId", tendency.TendencyId);
        });

        RequireStringList(kind, entryId, "boundaryRuleIds", p.BoundaryRuleIds);

        if (p.SessionDefaults is not null)
        {
            if (p.SessionDefaults.IntensityFloor is not null && p.SessionDefaults.IntensityFloor.Value < 0)
                throw Invalid(kind, entryId, "sessionDefaults.intensityFloor", "must be non-negative.");
            if (p.SessionDefaults.IntensityCeiling is not null && p.SessionDefaults.IntensityCeiling.Value < 0)
                throw Invalid(kind, entryId, "sessionDefaults.intensityCeiling", "must be non-negative.");
            if (p.SessionDefaults.IntensityFloor is not null && p.SessionDefaults.IntensityCeiling is not null
                && p.SessionDefaults.IntensityFloor.Value > p.SessionDefaults.IntensityCeiling.Value)
                throw Invalid(kind, entryId, "sessionDefaults.intensityFloor", "exceeds sessionDefaults.intensityCeiling.");
        }

        // The authored opening is optional in the payload (a scenario may author none), but a present value is never
        // blank: an omitted field is the only way to say "absent". The prologue enforces that an opening exists.
        RequireOptionalString(kind, entryId, "openingTitle", p.OpeningTitle);
        RequireOptionalString(kind, entryId, "openingText", p.OpeningText);
        RequireOptionalString(kind, entryId, "openingLocationId", p.OpeningLocationId);
        RequireOptionalString(kind, entryId, "openingGuidanceText", p.OpeningGuidanceText);

        // The premise's orientation lists are optional and may be empty; a present entry is never blank.
        if (p.Premise is not null)
        {
            RequireOptionalStringList(kind, entryId, "premise.goals", p.Premise.Goals);
            RequireOptionalStringList(kind, entryId, "premise.conflicts", p.Premise.Conflicts);
        }

        // The prologue's declared aspects are optional (a scenario may need only one establishing beat), but a present
        // aspect always names a non-blank code and a non-blank description. Code uniqueness is enforced where the
        // prologue is built (PrologueBuilder, DRAMA-CFG-002), because a duplicate code makes completion ambiguous.
        if (p.PrologueAspects is not null)
        {
            RequireItems(kind, entryId, "prologueAspects", p.PrologueAspects, (i, aspect) =>
            {
                RequireString(kind, entryId, $"prologueAspects[{i}].code", aspect.Code);
                RequireString(kind, entryId, $"prologueAspects[{i}].description", aspect.Description);
            });
        }

        // S2 (SCENE-FRAMING DESIGN E.1(a)): every place declares all six affordances. A missing one is a load error, not a
        // default: a defaulted surface or undress limit is a place the brief silently mis-reads.
        ValidateEnvironments(kind, entryId, p);

        // THE PARTY AS CONCURRENT ARENAS (2026-11-23): the activity schedule is OPTIONAL (a scenario may declare no
        // timetable, and then nothing about arenas exists), but a declared one is fully checked Ã¢â‚¬â€ an arena with a blank
        // id, an equal open/close pair or a draw outside 0..1 would make "is this live?" ambiguous at play time.
        ValidateActivities(kind, entryId, p);

        ScenarioCastValidator.Validate(p, entryId);
    }

    /// <summary>
    /// THE PARTY AS CONCURRENT ARENAS: the authored activity schedule. Minutes are wall-clock minutes of the day the
    /// timeframe starts at (0..1439), a window whose close is before its open wraps midnight, and an EQUAL pair is
    /// rejected (a zero-length window is a typo, and "always available" is what the private rooms are Ã¢â‚¬â€ they are not
    /// arenas). Expected roles and tags are non-blank strings; the draw is a 0..1 pull. Location existence and the
    /// role vocabulary are cross-references, checked by <see cref="CatalogValidator"/>.
    /// </summary>
    private static void ValidateActivities(string kind, string entryId, ScenarioSetup p)
    {
        if (p.Activities is null)
        {
            return;
        }

        if (p.Activities.Count == 0)
        {
            throw Invalid(
                kind,
                entryId,
                "activities",
                "must name at least one arena when declared; omit the field for a scenario with no schedule.");
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        RequireItems(kind, entryId, "activities", p.Activities, (i, arena) =>
        {
            RequireString(kind, entryId, $"activities[{i}].id", arena.Id);
            RequireString(kind, entryId, $"activities[{i}].label", arena.Label);
            RequireString(kind, entryId, $"activities[{i}].locationId", arena.LocationId);
            if (!ids.Add(arena.Id))
            {
                throw Invalid(kind, entryId, $"activities[{i}].id", $"'{arena.Id}' is declared twice.");
            }

            if (arena.OpenMinute < 0 || arena.OpenMinute > 1439)
            {
                throw Invalid(kind, entryId, $"activities[{i}].openMinute", "must be a minute of the day (0..1439).");
            }

            if (arena.CloseMinute < 0 || arena.CloseMinute > 1439)
            {
                throw Invalid(kind, entryId, $"activities[{i}].closeMinute", "must be a minute of the day (0..1439).");
            }

            if (arena.OpenMinute == arena.CloseMinute)
            {
                throw Invalid(
                    kind,
                    entryId,
                    $"activities[{i}].closeMinute",
                    "equals openMinute: a zero-length window is a typo, and a place that is always available (the private "
                    + "rooms) is not an arena.");
            }

            RequireStringList(kind, entryId, $"activities[{i}].expectedRoles", arena.ExpectedRoles);
            RequireStringList(kind, entryId, $"activities[{i}].tags", arena.Tags);
            if (arena.Draw < 0m || arena.Draw > 1m)
            {
                throw Invalid(kind, entryId, $"activities[{i}].draw", "must be between 0 and 1.");
            }

            // STEP 11 (TIME-AND-OCCASIONS Ã‚Â§3.4): the ONE SENTENCE a PASS writes for this activity. It is REQUIRED: a
            // montage is prose the content authored, and an activity with no fragment can only ever be skipped, which
            // would silently remove the chooser's middle verdict from half a schedule.
            RequireString(kind, entryId, $"activities[{i}].passProse", arena.PassProse);
        });
    }

    /// <summary>
    /// S2: the six place affordances. Every one is REQUIRED, each band must be one of the authored values, each surface and
    /// facility must be a known tag, and a place that cannot be entered declares no facilities it does not have.
    /// </summary>
    private static void ValidatePlaceAffordances(string kind, string entryId, int index, LocationDefinition location)
    {
        ValidatePlaceAffordanceSet(
            $"locations[{index}]",
            location,
            (field, reason) => Invalid(kind, entryId, field, reason));
    }

    /// <summary>
    /// THE ONE PLACE-AFFORDANCE RULE SET (operator ruling B, 2026-11-30): the six affordances and the owner role are
    /// required wherever a Drama place comes from - a pack <c>locations[i]</c> entry OR an Asset Manager location node
    /// projected by <c>DramaLocationsProjector</c> - so the presence and vocabulary rules live here once and every
    /// source shares them. The caller supplies the diagnostic: the pack validator names the pack entry
    /// (DRAMA-SEED-001); the projection names the asset node (DRAMA-CFG-002). A defaulted affordance is a place the
    /// brief silently mis-reads; there is no default.
    /// </summary>
    public static void ValidatePlaceAffordanceSet(
        string prefix,
        LocationDefinition location,
        Func<string, string, DramaConfigurationException> invalid)
    {
        if (location.Surfaces is null)
        {
            throw invalid($"{prefix}.surfaces", "is required: a place with no surfaces cannot host a body.");
        }

        if (location.Surfaces.Count == 0)
        {
            throw invalid($"{prefix}.surfaces", "must name at least one surface.");
        }

        RequireStringListItems($"{prefix}.surfaces", location.Surfaces, invalid);
        for (var i = 0; i < location.Surfaces.Count; i++)
        {
            if (!FrameBands.KnownSurfaces.Contains(location.Surfaces[i], StringComparer.Ordinal))
            {
                throw invalid(
                    $"{prefix}.surfaces[{i}]",
                    $"'{location.Surfaces[i]}' is not a known surface ({string.Join(", ", FrameBands.KnownSurfaces)}).");
            }
        }

        if (location.Facilities is null)
        {
            throw invalid(
                $"{prefix}.facilities",
                "is required: declare an empty list when the place offers nothing (a corridor offers nothing).");
        }

        for (var i = 0; i < location.Facilities.Count; i++)
        {
            if (!FrameBands.KnownFacilities.Contains(location.Facilities[i], StringComparer.Ordinal))
            {
                throw invalid(
                    $"{prefix}.facilities[{i}]",
                    $"'{location.Facilities[i]}' is not a known facility ({string.Join(", ", FrameBands.KnownFacilities)}).");
            }
        }

        RequireBandValue<UndressLimit>($"{prefix}.undressLimit", location.UndressLimit, FrameBands.TryParseUndress, invalid);
        RequireBandValue<SoundBand>($"{prefix}.sound", location.Sound, FrameBands.TryParseSound, invalid);
        RequireBandValue<OpportunityBand>($"{prefix}.opportunity", location.Opportunity, FrameBands.TryParseOpportunity, invalid);

        if (location.WalkIn is null)
        {
            throw invalid(
                $"{prefix}.walkIn",
                "is required: whether someone can come in unannounced is a place affordance, not a default.");
        }

        // 2026-11-21: whose room the place is. Required and a known owner, because the escalation's private relocation
        // ranks a place by suitability for the affair (his own room, a neutral private place, the marriage bed) and an
        // absent owner would make the ranking guess.
        if (!AffairPlacement.TryParseOwner(location.OwnerRole, out _))
        {
            throw invalid(
                $"{prefix}.ownerRole",
                $"is required and must be one of husband-wife, other, shared, none (found "
                + $"'{location.OwnerRole ?? "(absent)"}').");
        }

        // D-239: the room graph is OPTIONAL per place (a pre-existing scenario authors none), but it is all-or-nothing:
        // a place that authors cover zones without the vantages/sightlines they are seen from is half a room and would
        // make the reader guess the missing half. Empty lists are real authored values (a corridor has no cover zone).
        ValidateRoomGraph(prefix, location, invalid);

        // D-263 (2026-12-08): the encounter risk is REQUIRED for a private-enough place. The private relocation can
        // choose it; a missing risk would rank it as harmless, which is the exact defect the attribute exists to fix.
        if (location.Privacy >= LocationMap.PrivateEnoughPrivacy && location.EncounterRisk is null)
        {
            throw invalid(
                $"{prefix}.encounterRisk",
                "is required for a place at or above the private edge (privacy >= 67): say what being caught there "
                + "would cost (0 = explainable, 100 = unexplainable).");
        }

        if (location.EncounterRisk is < 0m or > 100m)
        {
            throw invalid($"{prefix}.encounterRisk", "must be between 0 and 100.");
        }
    }

    /// <summary>
    /// D-239: the authored room graph - cover zones, vantages and sightlines. A place either authors none of the three
    /// (the documented absence: the old affordances alone speak) or all three. Every id is checked, every sightline's
    /// endpoints resolve, and the vocabularies are the narrow authored ones (<see cref="RoomGraph"/>); an unknown value
    /// is a named failure, never a default. This is shared by the pack path and the asset projection, so both callers
    /// name their own source.
    /// </summary>
    public static void ValidateRoomGraph(
        string prefix,
        LocationDefinition location,
        Func<string, string, DramaConfigurationException> invalid)
    {
        if (!RoomGraph.HasAny(location))
        {
            return;
        }

        if (!RoomGraph.IsComplete(location))
        {
            throw invalid(
                $"{prefix}.coverZones",
                "the room graph is authored in three parts (coverZones, vantages, sightlines); author all three or none.");
        }

        var endpointIds = new HashSet<string>(StringComparer.Ordinal);
        var zones = location.CoverZones!;
        for (var i = 0; i < zones.Count; i++)
        {
            var zone = zones[i];
            var field = $"{prefix}.coverZones[{i}]";
            if (string.IsNullOrWhiteSpace(zone.Id))
            {
                throw invalid($"{field}.id", "is required.");
            }

            if (!endpointIds.Add(zone.Id))
            {
                throw invalid($"{field}.id", $"'{zone.Id}' is already used by another cover zone or vantage.");
            }

            if (string.IsNullOrWhiteSpace(zone.Label))
            {
                throw invalid($"{field}.label", "is required.");
            }

            if (string.IsNullOrWhiteSpace(zone.Kind))
            {
                throw invalid($"{field}.kind", "is required (e.g. table, bar, counter, sofa, chair-back, bed, curtain).");
            }

            RequireRoomValue($"{field}.height", zone.Height, RoomGraph.CoverHeights, invalid);
            RequireRoomValue($"{field}.opacity", zone.Opacity, RoomGraph.Opacities, invalid);
            RequireRoomValue($"{field}.fixed", zone.Fixed, RoomGraph.Fixities, invalid);
            if (zone.Covers is null || zone.Covers.Count == 0)
            {
                throw invalid($"{field}.covers", "must name at least one part it hides.");
            }

            if (zone.MaxCoveredParticipants is null or <= 0)
            {
                throw invalid(
                    $"{field}.maxCoveredParticipants",
                    "is required and must be greater than zero.");
            }

            if (zone.DiscoverRisk is not { } discoverRisk || discoverRisk < 0m || discoverRisk > 100m)
            {
                throw invalid(
                    $"{field}.discoverRisk",
                    "is required and must be between 0 and 100.");
            }

            for (var j = 0; j < zone.Covers.Count; j++)
            {
                RequireRoomValue($"{field}.covers[{j}]", zone.Covers[j], RoomGraph.CoveredParts, invalid);
            }

            if (string.IsNullOrWhiteSpace(zone.Position))
            {
                throw invalid($"{field}.position", "is required: the room's own terms for where the object is.");
            }
        }

        var vantages = location.Vantages!;
        for (var i = 0; i < vantages.Count; i++)
        {
            var vantage = vantages[i];
            var field = $"{prefix}.vantages[{i}]";
            if (string.IsNullOrWhiteSpace(vantage.Id))
            {
                throw invalid($"{field}.id", "is required.");
            }

            if (!endpointIds.Add(vantage.Id))
            {
                throw invalid($"{field}.id", $"'{vantage.Id}' is already used by another cover zone or vantage.");
            }

            if (string.IsNullOrWhiteSpace(vantage.Label))
            {
                throw invalid($"{field}.label", "is required.");
            }

            if (string.IsNullOrWhiteSpace(vantage.Kind))
            {
                throw invalid($"{field}.kind", "is required (e.g. chair, stool, door, window, hearth, bench).");
            }

            RequireRoomValue($"{field}.height", vantage.Height, RoomGraph.VantageHeights, invalid);
            if (vantage.OccupiedBy is null)
            {
                throw invalid(
                    $"{field}.occupiedBy",
                    "is required: declare an empty list for a position no cast role is assigned.");
            }

            for (var j = 0; j < vantage.OccupiedBy.Count; j++)
            {
                RequireRoomValue($"{field}.occupiedBy[{j}]", vantage.OccupiedBy[j], RoomGraph.VantageRoles, invalid);
            }

            if (string.IsNullOrWhiteSpace(vantage.Facing))
            {
                throw invalid($"{field}.facing", "is required: the room's own terms for which way they face.");
            }

            if (string.IsNullOrWhiteSpace(vantage.Position))
            {
                throw invalid($"{field}.position", "is required: the room's own terms for where they are.");
            }
        }

        var seenPairs = new HashSet<string>(StringComparer.Ordinal);
        var sightlineIds = new HashSet<string>(StringComparer.Ordinal);
        var sightlines = location.Sightlines!;
        for (var i = 0; i < sightlines.Count; i++)
        {
            var sightline = sightlines[i];
            var field = $"{prefix}.sightlines[{i}]";
            if (string.IsNullOrWhiteSpace(sightline.Id))
            {
                throw invalid($"{field}.id", "is required.");
            }

            if (!sightlineIds.Add(sightline.Id))
            {
                throw invalid($"{field}.id", $"'{sightline.Id}' is declared twice.");
            }

            if (RoomGraph.VantageOf(location, sightline.From) is null)
            {
                throw invalid(
                    $"{field}.from",
                    $"'{sightline.From}' is not a vantage of this place; a sightline starts at a vantage.");
            }

            if (RoomGraph.VantageOf(location, sightline.To) is null && RoomGraph.Zone(location, sightline.To) is null)
            {
                throw invalid(
                    $"{field}.to",
                    $"'{sightline.To}' is neither a vantage nor a cover zone of this place.");
            }

            if (!seenPairs.Add($"{sightline.From}\u001f{sightline.To}"))
            {
                throw invalid(
                    $"{field}.from",
                    $"a sightline from '{sightline.From}' to '{sightline.To}' is already declared; one row per pair.");
            }

            if (sightline.BlockedBy is null)
            {
                throw invalid($"{field}.blockedBy", "is required: declare an empty list when nothing is between.");
            }

            for (var j = 0; j < sightline.BlockedBy.Count; j++)
            {
                if (RoomGraph.Zone(location, sightline.BlockedBy[j]) is null)
                {
                    throw invalid(
                        $"{field}.blockedBy[{j}]",
                        $"'{sightline.BlockedBy[j]}' is not a cover zone of this place.");
                }
            }

            RequireRoomValue($"{field}.state", sightline.State, RoomGraph.SightlineStates, invalid);
            if (string.IsNullOrWhiteSpace(sightline.Reveals))
            {
                throw invalid($"{field}.reveals", "is required: say what is visible along the line.");
            }
        }
    }

    private static void RequireRoomValue(
        string field,
        string? value,
        IReadOnlyList<string> allowed,
        Func<string, string, DramaConfigurationException> invalid)
    {
        if (string.IsNullOrWhiteSpace(value) || !allowed.Contains(value, StringComparer.Ordinal))
        {
            throw invalid(field, $"must be one of {string.Join(", ", allowed)} (found '{value ?? "(absent)"}').");
        }
    }

    /// <summary>
    /// The blank-item rule for a required string list, expressed through the caller's diagnostic so the pack path and
    /// the asset path produce the same reasons with their own codes.
    /// </summary>
    private static void RequireStringListItems(
        string field,
        IReadOnlyList<string> list,
        Func<string, string, DramaConfigurationException> invalid)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i] is null)
            {
                throw invalid($"{field}[{i}]", "is required.");
            }

            if (string.IsNullOrWhiteSpace(list[i]))
            {
                throw invalid($"{field}[{i}]", "must be a non-empty string.");
            }
        }
    }

    /// <summary>The band rule (required, and one of the authored values), through the caller's diagnostic.</summary>
    private static void RequireBandValue<T>(
        string field,
        string? value,
        BandParser<T> parse,
        Func<string, string, DramaConfigurationException> invalid)
        where T : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw invalid(field, "is required: a missing band is a load error, not a default.");
        }

        if (!parse(value, out _))
        {
            throw invalid(
                field,
                $"'{value}' is not one of the authored values ({string.Join(", ", Enum.GetNames<T>().Select(n => n.ToLowerInvariant()))}).");
        }
    }

    /// <summary>
    /// S2: the environment declarations. At least one, unique ids, each band authored, each <c>when</c> non-blank (its CEL
    /// is type-checked by the catalog validator), and a <c>defaultEnvironmentId</c> that names the LAST declared entry whose
    /// predicate is a literal <c>true</c> Ã¢â‚¬â€ which is what makes "no environment matched" impossible by construction rather
    /// than by a runtime fallback.
    /// </summary>
    private static void ValidateEnvironments(string kind, string entryId, ScenarioSetup p)
    {
        if (p.Environments is null || p.Environments.Count == 0)
        {
            throw Invalid(
                kind,
                entryId,
                "environments",
                "is required: a scenario must declare the ambient states its scenes happen in (SCENE-FRAMING DESIGN E.1(b)).");
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        RequireItems(kind, entryId, "environments", p.Environments, (i, environment) =>
        {
            RequireString(kind, entryId, $"environments[{i}].id", environment.Id);
            RequireString(kind, entryId, $"environments[{i}].label", environment.Label);
            RequireString(kind, entryId, $"environments[{i}].when", environment.When);
            RequireBand<TrafficBand>(kind, entryId, $"environments[{i}].traffic", environment.Traffic, FrameBands.TryParseTraffic);
            RequireBand<DiscretionLevel>(kind, entryId, $"environments[{i}].discretion", environment.Discretion, FrameBands.TryParseDiscretion);
            RequireBand<OpportunityBand>(kind, entryId, $"environments[{i}].opportunity", environment.Opportunity, FrameBands.TryParseOpportunity);
            if (!ids.Add(environment.Id))
            {
                throw Invalid(kind, entryId, $"environments[{i}].id", $"'{environment.Id}' is declared twice.");
            }
        });

        if (string.IsNullOrWhiteSpace(p.DefaultEnvironmentId))
        {
            throw Invalid(
                kind,
                entryId,
                "defaultEnvironmentId",
                "is required: the default environment is an explicit declaration, never a silent fallback.");
        }

        var defaultIndex = -1;
        for (var i = 0; i < p.Environments.Count; i++)
        {
            if (string.Equals(p.Environments[i].Id, p.DefaultEnvironmentId, StringComparison.Ordinal))
            {
                defaultIndex = i;
                break;
            }
        }

        if (defaultIndex < 0)
        {
            throw Invalid(
                kind,
                entryId,
                "defaultEnvironmentId",
                $"'{p.DefaultEnvironmentId}' is not a declared environment.");
        }

        if (defaultIndex != p.Environments.Count - 1)
        {
            throw Invalid(
                kind,
                entryId,
                "defaultEnvironmentId",
                $"'{p.DefaultEnvironmentId}' must be the LAST declared environment: the engine picks the first matching "
                + "environment in declaration order, so the always-matching default has to come last.");
        }

        if (!string.Equals(p.Environments[defaultIndex].When.Trim(), "true", StringComparison.OrdinalIgnoreCase))
        {
            throw Invalid(
                kind,
                entryId,
                "defaultEnvironmentId",
                $"'{p.DefaultEnvironmentId}' must declare 'when' = true, so a match always exists and no beat can find "
                + "itself in no environment at all.");
        }
    }

    /// <summary>S2: the pacing table. Three entries, one per granularity role, all bounds coherent.</summary>
    private static void ValidatePacingBudget(string kind, string entryId, PacingBudget p)
    {
        if (!Enum.IsDefined(p.Mode))
        {
            throw Invalid(kind, entryId, "mode", $"'{p.Mode}' is not a drama granularity.");
        }

        if (p.TargetBeats is null)
        {
            throw Invalid(kind, entryId, "targetBeats", "is required.");
        }

        if (p.TargetBeats.Min < 1)
        {
            throw Invalid(kind, entryId, "targetBeats.min", "must be at least 1: a scene with no beat is not a scene.");
        }

        if (p.TargetBeats.Min > p.TargetBeats.Max)
        {
            throw Invalid(kind, entryId, "targetBeats.min", $"min {p.TargetBeats.Min} exceeds max {p.TargetBeats.Max}.");
        }

        if (p.StagesPerBeat is null)
        {
            throw Invalid(kind, entryId, "stagesPerBeat", "is required.");
        }

        if (p.StagesPerBeat.Min < 1 || p.StagesPerBeat.Min > p.StagesPerBeat.Max)
        {
            throw Invalid(
                kind,
                entryId,
                "stagesPerBeat",
                $"min {p.StagesPerBeat.Min} / max {p.StagesPerBeat.Max} must satisfy 1 <= min <= max.");
        }

        if (!Enum.IsDefined(p.Density))
        {
            throw Invalid(kind, entryId, "density", $"'{p.Density}' is not a pacing density.");
        }

        if (p.WordScale <= 0m)
        {
            throw Invalid(kind, entryId, "wordScale", "must be positive.");
        }
    }

    /// <summary>
    /// D-142 (spec v2 Ã‚Â§1/Ã‚Â§7): the scene-kind table. Four entries, one per kind; budget bounded to 0..6 (the operator's
    /// bound: at most six act beats before a finish is promoted), privacy floor 0..100, and the coherence rule that a
    /// kind which allows no finish cannot carry a budget that would spend acts waiting for one.
    /// <para>
    /// Every field is rejected by NAME when missing rather than defaulting: <see cref="ActSituation"/> declares its
    /// properties required, so a payload without one throws a JsonException that this validator turns into
    /// <c>DRAMA-SEED-001</c> naming the file and the field. A default here would silently mean "no acts, no finish".
    /// </para>
    /// </summary>
    private static void ValidateActBudgetPolicy(string kind, string entryId, ActBudgetPolicy p)
    {
        if (!Enum.IsDefined(p.SituationKind))
        {
            throw Invalid(kind, entryId, "situationKind", $"'{p.SituationKind}' is not a scene kind (facade, brief, private, open).");
        }

        if (!Enum.IsDefined(p.DurationIntent))
        {
            throw Invalid(kind, entryId, "durationIntent", $"'{p.DurationIntent}' is not a duration intent (urgent, ordinary, lingering).");
        }

        if (!Enum.IsDefined(p.StartRungMode))
        {
            throw Invalid(kind, entryId, "startRungMode", $"'{p.StartRungMode}' is not a start-rung mode (any, state, low, high).");
        }

        if (string.IsNullOrWhiteSpace(p.Variation))
        {
            throw Invalid(kind, entryId, "variation", "a variation axis is required (low, mid, high, or an authored id).");
        }

        var expectedId = ActBudgetPolicy.EntryIdOf(p.SituationKind, p.Variation);
        if (!string.Equals(entryId, expectedId, StringComparison.Ordinal))
        {
            throw Invalid(
                kind,
                entryId,
                "variation",
                $"the entry id must be '{expectedId}' for situation '{p.SituationKind}' and variation '{p.Variation}'.");
        }

        ValidateActBudgetCeiling(kind, entryId, p.ActBudget);

        if (p.PrivacyFloor < 0 || p.PrivacyFloor > 100)
        {
            throw Invalid(kind, entryId, "privacyFloor", "must be between 0 and 100.");
        }

        if (p.RouteRequired && !p.MayRouteToPrivate)
        {
            throw Invalid(kind, entryId, "routeRequired", "a required route cannot be disabled by mayRouteToPrivate=false.");
        }

        if (p.SituationKind == ActSituationKind.Open && (p.RouteRequired || p.MayRouteToPrivate || p.ActBudget > 0))
        {
            throw Invalid(kind, entryId, "actBudget", "the open kind permits contact only: no budget and no private route.");
        }
    }

    private static void ValidateActBudgetPolicyPacket(string kind, string entryId, ActBudgetPolicyPacket p)
    {
        if (!Enum.IsDefined(p.SituationKind))
        {
            throw Invalid(kind, entryId, "situationKind", $"'{p.SituationKind}' is not a scene kind (facade, brief, private, open).");
        }

        var expectedId = ActBudgetPolicyPacket.EntryIdOf(p.SituationKind);
        if (!string.Equals(entryId, expectedId, StringComparison.Ordinal))
        {
            throw Invalid(
                kind,
                entryId,
                "situationKind",
                $"the entry id must be '{expectedId}' for situation '{p.SituationKind}'.");
        }

        if (p.PolicyIds is null || p.PolicyIds.Count == 0)
        {
            throw Invalid(kind, entryId, "policyIds", "a packet lists at least one policy cell id.");
        }

        if (p.PolicyIds.Distinct(StringComparer.Ordinal).Count() != p.PolicyIds.Count)
        {
            throw Invalid(kind, entryId, "policyIds", "the policy cell ids must be unique within the packet.");
        }

        if (string.IsNullOrWhiteSpace(p.DefaultSelector))
        {
            throw Invalid(kind, entryId, "defaultSelector", "the packet's one persisted selector is required.");
        }

        if (!p.PolicyIds.Contains(p.DefaultSelector, StringComparer.Ordinal))
        {
            throw Invalid(
                kind,
                entryId,
                "defaultSelector",
                $"the selector '{p.DefaultSelector}' must be one of the packet's own policy cells.");
        }
    }

    private static void ValidateActSituation(string kind, string entryId, ActSituation p)
    {
        if (!Enum.IsDefined(p.Kind))
        {
            throw Invalid(kind, entryId, "kind", $"'{p.Kind}' is not a scene kind (facade, brief, private, open).");
        }

        var expectedId = ActSituation.EntryIdOf(p.Kind);
        if (!string.Equals(entryId, expectedId, StringComparison.Ordinal))
        {
            throw Invalid(
                kind,
                entryId,
                "kind",
                $"'{p.Kind}' must be the entry '{expectedId}': the table is read by kind, so the id and the kind cannot disagree.");
        }

        ValidateActBudgetCeiling(kind, entryId, p.ActBudget);

        if (p.PrivacyFloor < 0 || p.PrivacyFloor > 100)
        {
            throw Invalid(kind, entryId, "privacyFloor", $"{p.PrivacyFloor} is outside 0..100 (privacy is a 0-100 dimension).");
        }

        if (p.FinishAllowed && p.ActBudget < 1)
        {
            throw Invalid(
                kind,
                entryId,
                "finishAllowed",
                "requires actBudget >= 1: a finish needs the matching act's rung, and an act budget of 0 means no act is "
                + "ever recorded in this kind of scene, so the promoted finish could never be eligible.");
        }
    }

    private delegate bool BandParser<T>(string? value, out T parsed)
        where T : struct, Enum;

    private static void ValidateEncounterPolicy(string kind, string entryId, EncounterPolicy p)
    {
        if (!string.Equals(entryId, p.Id, StringComparison.Ordinal))
        {
            throw Invalid(kind, entryId, "id", "must match the catalog entry id.");
        }

        // Upper budget ceiling is owned exclusively by persisted EngineSettings.encounter.maxActBudget
        // (enforced by EncounterPolicyResolver and CatalogValidator V-015), never a hardcoded C# cap.
        DreamGenClone.Domain.RolePlay.Drama.Director.EncounterPolicyResolver.ValidateRow(p);
    }

    private static void ValidateActBudgetCeiling(string kind, string entryId, int actBudget)
    {
        if (actBudget < 0 || actBudget > ActBudgetCeiling)
        {
            throw Invalid(kind, entryId, "actBudget", $"budget {actBudget} is outside 0..{ActBudgetCeiling}.");
        }
    }

    private static void RequireBand<T>(string kind, string entryId, string field, string? value, BandParser<T> parse)
        where T : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw Invalid(kind, entryId, field, "is required: a missing band is a load error, not a default.");
        }

        if (!parse(value, out _))
        {
            throw Invalid(
                kind,
                entryId,
                field,
                $"'{value}' is not one of the authored values ({string.Join(", ", Enum.GetNames<T>().Select(n => n.ToLowerInvariant()))}).");
        }
    }


    private static void ValidatePresetOptions(string kind, string entryId, string field, PresetOptions? options)
    {
        if (options is null)
            throw Invalid(kind, entryId, field, "is required.");
        if (options.Options is null || options.Options.Count == 0)
            throw Invalid(kind, entryId, field, "must contain at least one option.");
        RequireItems(kind, entryId, $"{field}.options", options.Options, (i, option) =>
        {
            RequireString(kind, entryId, $"{field}.options[{i}].presetId", option.PresetId);
        });
    }

    private static void RequireOptionalPoolAndCount(string kind, string entryId, string field, PoolAndCount? pool)
    {
        if (pool is null)
            return;
        RequireItems(kind, entryId, $"{field}.pool", pool.Pool, (i, weight) =>
        {
            RequireString(kind, entryId, $"{field}.pool[{i}].tag", weight.Tag);
        });
        RequireCountRange(kind, entryId, $"{field}.count", pool.Count);
    }

    private static void RequireCountRange(string kind, string entryId, string field, CountRange? count)
    {
        if (count is null)
            throw Invalid(kind, entryId, field, "is required.");
        if (count.Min < 0)
            throw Invalid(kind, entryId, field, "min must be non-negative.");
        if (count.Min > count.Max)
            throw Invalid(kind, entryId, field, $"min {count.Min} exceeds max {count.Max}.");
    }

    private static void RequireRoleRanges(string kind, string entryId, string field, IReadOnlyList<RoleRange>? list)
    {
        RequireItems(kind, entryId, field, list, (i, roleRange) =>
        {
            RequireString(kind, entryId, $"{field}[{i}].role", roleRange.Role);
            RequireRangeBounds(kind, entryId, $"{field}[{i}].range", roleRange.Range);
        });
    }

    private static void ValidatePropositionSeed(string kind, string entryId, string field, PropositionSeed seed)
    {
        RequireString(kind, entryId, $"{field}.factTypeId", seed.FactTypeId);
        if (seed.Args is null)
            throw Invalid(kind, entryId, $"{field}.args", "is required.");
        if (seed.Channel is null)
            throw Invalid(kind, entryId, $"{field}.channel", "is required.");
        if (seed.Channel != "Backstory")
            throw Invalid(kind, entryId, $"{field}.channel", "must be 'Backstory'.");
    }

    private static void RequireString(string kind, string entryId, string field, string? value)
    {
        if (value is null)
            throw Invalid(kind, entryId, field, "is required.");
        if (string.IsNullOrWhiteSpace(value))
            throw Invalid(kind, entryId, field, "must be a non-empty string.");
    }

    private static void RequireOptionalString(string kind, string entryId, string field, string? value)
    {
        if (value is not null && string.IsNullOrWhiteSpace(value))
            throw Invalid(kind, entryId, field, "must be a non-empty string when present.");
    }

    private static void RequireStringList(string kind, string entryId, string field, IReadOnlyList<string>? list)
    {
        if (list is null)
            throw Invalid(kind, entryId, field, "is required.");
        for (var i = 0; i < list.Count; i++)
        {
            RequireString(kind, entryId, $"{field}[{i}]", list[i]);
        }
    }

    private static void RequireOptionalStringList(string kind, string entryId, string field, IReadOnlyList<string>? list)
    {
        if (list is null)
            return;
        for (var i = 0; i < list.Count; i++)
        {
            RequireString(kind, entryId, $"{field}[{i}]", list[i]);
        }
    }

    private static void RequireCelList(string kind, string entryId, string field, IReadOnlyList<string>? list)
    {
        if (list is null)
            throw Invalid(kind, entryId, field, "is required.");
        for (var i = 0; i < list.Count; i++)
        {
            RequireString(kind, entryId, $"{field}[{i}]", list[i]);
        }
    }

    private static void RequireItems<T>(string kind, string entryId, string field, IReadOnlyList<T>? list, Action<int, T> validateItem)
        where T : class
    {
        if (list is null)
            throw Invalid(kind, entryId, field, "is required.");
        for (var i = 0; i < list.Count; i++)
        {
            var item = list[i];
            if (item is null)
                throw Invalid(kind, entryId, $"{field}[{i}]", "must not be null.");
            validateItem(i, item);
        }
    }

    private static void RequireOptionalItems<T>(string kind, string entryId, string field, IReadOnlyList<T>? list, Action<int, T> validateItem)
        where T : class
    {
        if (list is null)
            return;
        for (var i = 0; i < list.Count; i++)
        {
            var item = list[i];
            if (item is null)
                throw Invalid(kind, entryId, $"{field}[{i}]", "must not be null.");
            validateItem(i, item);
        }
    }

    private static void RequireRange(string kind, string entryId, string field, Range? range)
    {
        if (range is null)
            throw Invalid(kind, entryId, field, "is required.");
        RequireRangeBounds(kind, entryId, field, range);
    }

    private static void RequireOptionalRange(string kind, string entryId, string field, Range? range)
    {
        if (range is not null)
            RequireRangeBounds(kind, entryId, field, range);
    }

    private static void RequireRangeBounds(string kind, string entryId, string field, Range range)
    {
        if (range.Min > range.Max)
            throw Invalid(kind, entryId, field, $"min {range.Min} exceeds max {range.Max}.");
    }

    private static void RequireDimensionRange(string kind, string entryId, string field, DimensionRange range)
    {
        RequireString(kind, entryId, $"{field}.path", range.Path);
        if (range.Min > range.Max)
            throw Invalid(kind, entryId, field, $"min {range.Min} exceeds max {range.Max}.");
    }

    private static void RequireUnitInterval(string kind, string entryId, string field, decimal value)
    {
        if (value < 0m || value > 1m)
            throw Invalid(kind, entryId, field, $"must be between 0 and 1 (found {value}).");
    }

    private static void RequireRouteAlignment(string kind, string entryId, string field, decimal value)
    {
        if (value < 0m || value > 2m)
            throw Invalid(kind, entryId, field, $"must be in 0..2 (found {value}).");
    }

    private static void RequireBoundedDecimal(string kind, string entryId, string field, decimal value, decimal min, decimal max)
    {
        if (value < min || value > max)
            throw Invalid(kind, entryId, field, $"must be in {min}..{max} (found {value}).");
    }

    private static void RequireNonNegative(string kind, string entryId, string field, int value)
    {
        if (value < 0)
            throw Invalid(kind, entryId, field, "must be non-negative.");
    }

    private static T Deserialize<T>(string json)
    {
        var result = JsonSerializer.Deserialize<T>(json, DramaJson.Options);
        if (result is null)
            throw new JsonException("Expected a JSON object, found null.");
        return result;
    }

    private static string? FieldFrom(JsonException ex)
    {
        var path = ex.Path;
        if (string.IsNullOrEmpty(path))
            return null;
        if (path.StartsWith("$.", StringComparison.Ordinal))
            return path[2..];
        return path;
    }

    private static DramaConfigurationException Invalid(string kind, string entryId, string? field, string reason)
    {
        var location = field is null
            ? $"Kind='{kind}', EntryId='{entryId}'"
            : $"Kind='{kind}', EntryId='{entryId}', Field='{field}'";
        return new DramaConfigurationException("DRAMA-SEED-001", $"{location}: {reason}");
    }
}
