using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using Range = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Range;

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
    private static readonly string[] VerifierClasses =
    {
        "Crossing", "Disclosure", "Perception", "Commitment", "Presence",
        "Style", "Tempo", "Format", "Leak", "Boundary",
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

        ValidateCore(kind, entryId, payload);
        return payload;
    }

    private static void ValidateCore(string kind, string entryId, object payload)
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
                ValidateEngineSettings(kind, entryId, p);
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

        RequireItems(kind, entryId, "args", p.Args, (i, arg) =>
        {
            RequireString(kind, entryId, $"args[{i}].name", arg.Name);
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

        RequireString(kind, entryId, "preconditions", p.Preconditions);
        // Storylet.interest accepts a number or a CEL string at the JSON layer; StoryletInterestJsonConverter normalises
        // both to the non-empty CEL source text checked here and type-checked by CatalogValidator (V-002/V-003).
        RequireString(kind, entryId, "interest", p.Interest);
        RequireStringList(kind, entryId, "tags", p.Tags);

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

        // The scenario-relative form of the same declaration (added 2026-11-19): a destination POLICY the engine resolves
        // against the scenario's authored locations. Unknown values are rejected by name rather than ignored, because an
        // ignored relocation would silently stage the beat where the initiator is.
        if (p.Relocation is not null)
        {
            if (!string.Equals(p.Relocation, StoryletRelocations.Private, StringComparison.Ordinal))
            {
                throw Invalid(
                    kind,
                    entryId,
                    "relocation",
                    $"'{p.Relocation}' is not a known relocation; expected '{StoryletRelocations.Private}'.");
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
        RequireString(kind, entryId, "crossingSupport", p.CrossingSupport);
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

    private static void ValidateEngineSettings(string kind, string entryId, EngineSettings p)
    {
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
        });

        RequireItems(kind, entryId, "startPresence", p.StartPresence, (i, presence) =>
        {
            RequireString(kind, entryId, $"startPresence[{i}].agentId", presence.AgentId);
            RequireString(kind, entryId, $"startPresence[{i}].locationId", presence.LocationId);
        });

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
