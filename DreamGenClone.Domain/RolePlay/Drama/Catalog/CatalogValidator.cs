using System.Text.Json;
using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;
using Range = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.Range;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog;

/// <summary>
/// B-170 DATA-MODEL 3.2 / 5.7: one catalog entry handed to the cross-entry validator. The <see cref="Payload"/> is the
/// typed record produced by <see cref="PayloadSchemaValidator.Validate"/> for the given <see cref="Kind"/>;
/// <see cref="SourceJson"/> is the structured provenance array (section 10.2) checked by V-014.
/// </summary>
public sealed record CatalogEntryPayload(string Kind, string EntryId, string SourceJson, object Payload);

/// <summary>
/// B-170 DATA-MODEL 5.7: the static catalog validator (V-001..V-014). It takes the set of current catalog entries and
/// validates CEL fields (via <see cref="CelTypeChecker"/>) plus cross-entry consistency and references. Every violation
/// throws <see cref="DramaConfigurationException"/>: <c>DRAMA-CEL-002</c> for CEL/path/type problems (V-001, V-002,
/// V-003, V-009, V-010, surfaced through the type checker) and <c>DRAMA-CFG-002</c> for missing/invalid fields and
/// references (V-004..V-008, V-011..V-014). Every message names the kind, entry id, and field.
/// </summary>
public static class CatalogValidator
{
    public static void Validate(IReadOnlyList<CatalogEntryPayload> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var catalog = new Catalog(entries);
        catalog.ValidateStructure();
        catalog.ValidateEncounterPolicies();
        catalog.ValidateCel();
        catalog.ValidateProvenance();
        catalog.ValidateContractLexicon();
        catalog.ValidateMustIncludeEvents();
        catalog.ValidateRanges();
        catalog.ValidateHardLimits();
        catalog.ValidateReferences();
        catalog.ValidateScenarioCoverage();
    }

    /// <summary>
    /// V-016's predicate: does this must-include clause require another character NOT to be present or NOT to act?
    /// "no other character", "no other man", "nobody else", "no one else". This is the exclusivity class of error, not
    /// every negative sentence: a refusal clause ("the attempt does not land") and a self-directed negative ("nobody
    /// moves for a while") describe events and stay legal.
    /// </summary>
    public static bool RequiresAbsenceOfOthers(string clause)
        => !string.IsNullOrWhiteSpace(clause) && AbsenceOfOthersPattern.IsMatch(clause);

    private static readonly Regex AbsenceOfOthersPattern = new(
        @"\b(?:no other (?:character|person|man|woman|guest|agent|partner|lover)|no one else|nobody else)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private sealed class Catalog
    {
        private readonly IReadOnlyList<CatalogEntryPayload> _entries;

        private readonly SortedDictionary<string, FactType> _factTypes = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, Storylet> _storylets = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, ArcRecognizer> _recognizers = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, ReasonDefinition> _reasons = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, DriftRule> _driftRules = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, BoundaryRule> _boundaryRules = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, IntensityRung> _rungs = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, TimeframeProfile> _timeframes = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, TempoBounds> _tempos = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, PacingBudget> _pacingBudgets = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, TendencyBundle> _tendencies = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, WritingStyle> _writingStyles = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, RoleDefinition> _roles = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, CharacterPreset> _presets = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, CharacterDefinition> _characters = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, OriginType> _originTypes = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, CompatibilityRule> _compatibilityRules = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, GenesisRule> _genesisRules = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, Vocabulary> _vocabularies = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, ScenarioSetup> _scenarios = new(StringComparer.Ordinal);
        private readonly SortedDictionary<string, EncounterPolicy> _encounterPolicies = new(StringComparer.Ordinal);

        public Catalog(IReadOnlyList<CatalogEntryPayload> entries)
        {
            _entries = entries;

            foreach (var entry in entries)
            {
                switch (entry.Kind)
                {
                    case CatalogKinds.DimensionDefinition:
                    case CatalogKinds.VerifierPolicy:
                    case CatalogKinds.EngineSettings:
                        break; // indexed nowhere: no cross-entry rule reads these kinds.
                    // D-142: the scene-kind table is read by the brief, not by any cross-entry rule, so it is indexed
                    // nowhere here. The step catalog requires all four kinds at load.
                    case CatalogKinds.ActSituation:
                    // D-379/D-379B: the budget-policy cells and the per-kind packets are read by the encounter frame
                    // resolver, not by cross-entry catalog rules.
                    case CatalogKinds.ActBudgetPolicy:
                    case CatalogKinds.ActBudgetPolicyPacket:
                        break;
                    case CatalogKinds.EncounterPolicy:
                        Add(_encounterPolicies, entry);
                        break;
                    case CatalogKinds.FactType:
                        Add(_factTypes, entry);
                        break;
                    case CatalogKinds.Storylet:
                        Add(_storylets, entry);
                        break;
                    case CatalogKinds.ArcRecognizer:
                        Add(_recognizers, entry);
                        break;
                    case CatalogKinds.ReasonDefinition:
                        Add(_reasons, entry);
                        break;
                    case CatalogKinds.DriftRule:
                        Add(_driftRules, entry);
                        break;
                    case CatalogKinds.BoundaryRule:
                        Add(_boundaryRules, entry);
                        break;
                    case CatalogKinds.IntensityRung:
                        Add(_rungs, entry);
                        break;
                    case CatalogKinds.TimeframeProfile:
                        Add(_timeframes, entry);
                        break;
                    case CatalogKinds.TempoBounds:
                        Add(_tempos, entry);
                        break;
                    case CatalogKinds.PacingBudget:
                        Add(_pacingBudgets, entry);
                        break;
                    case CatalogKinds.TendencyBundle:
                        Add(_tendencies, entry);
                        break;
                    case CatalogKinds.WritingStyle:
                        Add(_writingStyles, entry);
                        break;
                    case CatalogKinds.RoleDefinition:
                        AddRole(entry);
                        break;
                    case CatalogKinds.CharacterPreset:
                        Add(_presets, entry);
                        break;
                    case CatalogKinds.CharacterDefinition:
                        Add(_characters, entry);
                        break;
                    case CatalogKinds.OriginType:
                        Add(_originTypes, entry);
                        break;
                    case CatalogKinds.CompatibilityRule:
                        Add(_compatibilityRules, entry);
                        break;
                    case CatalogKinds.GenesisRule:
                        Add(_genesisRules, entry);
                        break;
                    case CatalogKinds.Vocabulary:
                        Add(_vocabularies, entry);
                        break;
                    case CatalogKinds.ScenarioSetup:
                        Add(_scenarios, entry);
                        break;
                    default:
                        throw ConfigError("CFG-002", entry.Kind, entry.EntryId, "kind", $"unknown catalog kind '{entry.Kind}'.");
                }
            }
        }

        // --- V-004, V-005: structural checks (before CEL so a malformed entry fails fast on structure). ---

        public void ValidateStructure()
        {
            foreach (var pair in _storylets)
                ValidateStoryletStructure(pair.Key, pair.Value);
            foreach (var pair in _recognizers)
                ValidateRecognizerStructure(pair.Key, pair.Value);

            var joiningStorylet = _storylets.FirstOrDefault(pair =>
                pair.Value.Tags.Contains("advance:join", StringComparer.Ordinal));
            if (joiningStorylet.Key is not null && !_factTypes.ContainsKey("encounter-joined"))
            {
                throw ConfigError(
                    "CFG-002",
                    CatalogKinds.Storylet,
                    joiningStorylet.Key,
                    "tags",
                    "advance:join requires the pinned FactType 'encounter-joined'.");
            }
        }

        public void ValidateEncounterPolicies()
        {
            var engine = _entries.Where(entry => entry.Kind == CatalogKinds.EngineSettings)
                .Select(entry => (EngineSettings)entry.Payload).ToList();
            if (_encounterPolicies.Count == 0 && engine.All(settings => settings.Encounter is null))
                return; // Explicit pre-D-527 catalogs have no encounter-policy contract.
            var settings = engine.SingleOrDefault(value => value.Encounter is not null)?.Encounter
                ?? throw new DramaConfigurationException("DRAMA-CFG-002",
                    "V-015: EngineSettings.encounter.maxActBudget is required.");
            var resolver = new DreamGenClone.Domain.RolePlay.Drama.Director.EncounterPolicyResolver(
                _encounterPolicies.Values.ToList(), settings);
            resolver.ValidateCoverage();
        }

        private static void ValidateStoryletStructure(string id, Storylet s)
        {
            if (s.Initiator is null)
                throw ConfigError("V-004", CatalogKinds.Storylet, id, "initiator", "storylet has no initiator.");
            if (s.Initiator.World is not true && s.Intention is null)
                throw ConfigError("V-004", CatalogKinds.Storylet, id, "intention", "a non-World storylet requires an intention.");
        }

        private static void ValidateRecognizerStructure(string id, ArcRecognizer r)
        {
            if (r.Basins is null || r.Basins.Count < 2)
                throw ConfigError("V-005", CatalogKinds.ArcRecognizer, id, "basins", "an arc recognizer requires at least two basins.");
            if (r.UnnamedBasin is null)
                throw ConfigError("V-005", CatalogKinds.ArcRecognizer, id, "unnamedBasin", "an arc recognizer requires an unnamedBasin.");
        }

        // --- V-001, V-002, V-003, V-009, V-010: CEL checks (delegated to CelTypeChecker). ---

        public void ValidateCel()
        {
            foreach (var pair in _storylets)
            {
                ValidateStoryletCel(pair.Key, pair.Value);
                ValidateStoryletReasonCalls(pair.Key, pair.Value);
            }
            foreach (var pair in _recognizers)
                ValidateRecognizerCel(pair.Key, pair.Value);
            foreach (var pair in _reasons)
                ValidateReasonCel(pair.Key, pair.Value);
            foreach (var pair in _driftRules)
                ValidateDriftCel(pair.Key, pair.Value);
            foreach (var pair in _compatibilityRules)
                ValidateCompatibilityCel(pair.Key, pair.Value);
            foreach (var pair in _genesisRules)
                ValidateGenesisCel(pair.Key, pair.Value);
            foreach (var pair in _factTypes)
                ValidateFactTypeCel(pair.Key, pair.Value);
        }

        private void ValidateStoryletReasonCalls(string id, Storylet s)
        {
            foreach (var (field, source) in StoryletCelSources(s))
            {
                CelExpression expression;
                try
                {
                    expression = CelParser.Parse(source);
                }
                catch (DramaConfigurationException)
                {
                    // The ordinary CEL pass reports the parse error; this pass only validates well-formed literals.
                    continue;
                }

                foreach (var call in ReasonCalls(expression))
                {
                    if (call.Target is not CelIdentifier { Name: "reason" } || call.Arguments.Count < 2)
                    {
                        continue;
                    }

                    if (call.Arguments[0].Value is not CelIdentifier roleIdentifier
                        || roleIdentifier.Name is not { Length: > 0 } role
                        || call.Arguments[1].Value is not CelString reasonString
                        || reasonString.Value is not { Length: > 0 } reasonId)
                    {
                        continue;
                    }

                    if (!_reasons.TryGetValue(reasonId, out var reason))
                    {
                        throw new DramaConfigurationException(
                            "DRAMA-CFG-002",
                            $"Kind='{CatalogKinds.Storylet}', EntryId='{id}', Field='{field}': reason literal "
                            + $"'{reasonId}' is not a pinned ReasonDefinition.");
                    }

                    if (!string.Equals(reason.SubjectRole, role, StringComparison.Ordinal))
                    {
                        throw new DramaConfigurationException(
                            "DRAMA-CFG-002",
                            $"Kind='{CatalogKinds.Storylet}', EntryId='{id}', Field='{field}': reason literal "
                            + $"'{reasonId}' belongs to subjectRole '{reason.SubjectRole}', not '{role}'.");
                    }
                }
            }
        }

        private static IEnumerable<(string Field, string Source)> StoryletCelSources(Storylet s)
        {
            if (s.Intention is not null)
            {
                yield return ("intention.predicate", s.Intention.Predicate);
                yield return ("intention.strength", s.Intention.Strength);
            }

            for (var i = 0; i < s.Roles.Count; i++)
                yield return ($"roles[{i}].eligibility", s.Roles[i].Eligibility);
            yield return ("preconditions", s.Preconditions);
            yield return ("interest", s.Interest);
            for (var i = 0; i < s.Checks.Count; i++)
            {
                var check = s.Checks[i];
                yield return ($"checks[{i}].propensity", check.Propensity);
                for (var j = 0; j < check.Outcomes.Count; j++)
                {
                    for (var k = 0; k < check.Outcomes[j].Effects.Count; k++)
                        yield return ($"checks[{i}].outcomes[{j}].effects[{k}]", check.Outcomes[j].Effects[k]);
                }
            }

            for (var i = 0; i < s.Effects.Count; i++)
                yield return ($"effects[{i}]", s.Effects[i]);
            for (var i = 0; i < s.Contract.CovertActions.Count; i++)
            {
                for (var j = 0; j < s.Contract.CovertActions[i].Noticing.Count; j++)
                {
                    yield return (
                        $"contract.covertActions[{i}].noticing[{j}].propensity",
                        s.Contract.CovertActions[i].Noticing[j].Propensity);
                }
            }
        }

        private static IEnumerable<CelCall> ReasonCalls(CelExpression expression)
        {
            switch (expression)
            {
                case CelCall call:
                    if (call.Target is CelIdentifier { Name: "reason" })
                        yield return call;
                    if (call.Target is not null)
                    {
                        foreach (var nested in ReasonCalls(call.Target))
                            yield return nested;
                    }

                    foreach (var argument in call.Arguments)
                    {
                        foreach (var nested in ReasonCalls(argument.Value))
                            yield return nested;
                    }

                    break;
                case CelMember member:
                    foreach (var nested in ReasonCalls(member.Target))
                        yield return nested;
                    break;
                case CelUnary unary:
                    foreach (var nested in ReasonCalls(unary.Operand))
                        yield return nested;
                    break;
                case CelBinary binary:
                    foreach (var nested in ReasonCalls(binary.Left))
                        yield return nested;
                    foreach (var nested in ReasonCalls(binary.Right))
                        yield return nested;
                    break;
                case CelConditional conditional:
                    foreach (var nested in ReasonCalls(conditional.Condition))
                        yield return nested;
                    foreach (var nested in ReasonCalls(conditional.WhenTrue))
                        yield return nested;
                    foreach (var nested in ReasonCalls(conditional.WhenFalse))
                        yield return nested;
                    break;
                case CelList list:
                    foreach (var item in list.Items)
                    {
                        foreach (var nested in ReasonCalls(item))
                            yield return nested;
                    }

                    break;
                case CelObject obj:
                    foreach (var field in obj.Fields)
                    {
                        foreach (var nested in ReasonCalls(field.Value))
                            yield return nested;
                    }

                    break;
            }
        }

        private static void ValidateStoryletCel(string id, Storylet s)
        {
            var context = new CelContext(CelContextKind.Storylet, StoryletBindings(s));

            if (s.Intention is not null)
            {
                CheckCel(CatalogKinds.Storylet, id, "intention.predicate", s.Intention.Predicate, context);
                CheckCel(CatalogKinds.Storylet, id, "intention.strength", s.Intention.Strength, context);
            }

            for (var i = 0; i < s.Roles.Count; i++)
                CheckCel(CatalogKinds.Storylet, id, $"roles[{i}].eligibility", s.Roles[i].Eligibility, context);

            CheckCel(CatalogKinds.Storylet, id, "preconditions", s.Preconditions, context);
            CheckCel(CatalogKinds.Storylet, id, "interest", s.Interest, context);

            for (var i = 0; i < s.Checks.Count; i++)
            {
                var check = s.Checks[i];
                CheckCel(CatalogKinds.Storylet, id, $"checks[{i}].propensity", check.Propensity, context);
                for (var j = 0; j < check.Outcomes.Count; j++)
                {
                    var outcome = check.Outcomes[j];
                    for (var k = 0; k < outcome.Effects.Count; k++)
                        CheckCel(CatalogKinds.Storylet, id, $"checks[{i}].outcomes[{j}].effects[{k}]", outcome.Effects[k], context);
                }
            }

            for (var i = 0; i < s.Effects.Count; i++)
                CheckCel(CatalogKinds.Storylet, id, $"effects[{i}]", s.Effects[i], context);

            for (var i = 0; i < s.Contract.CovertActions.Count; i++)
            {
                var action = s.Contract.CovertActions[i];
                for (var j = 0; j < action.Noticing.Count; j++)
                    CheckCel(CatalogKinds.Storylet, id, $"contract.covertActions[{i}].noticing[{j}].propensity", action.Noticing[j].Propensity, context);
            }
        }

        private static void ValidateRecognizerCel(string id, ArcRecognizer r)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var role in r.Roles)
                names.Add(role.Name);
            var context = new CelContext(CelContextKind.ArcRecognizer, names);

            for (var i = 0; i < r.Roles.Count; i++)
                CheckCel(CatalogKinds.ArcRecognizer, id, $"roles[{i}].eligibility", r.Roles[i].Eligibility, context);

            for (var i = 0; i < r.Milestones.Count; i++)
                CheckCel(CatalogKinds.ArcRecognizer, id, $"milestones[{i}].factPattern", r.Milestones[i].FactPattern, context);

            if (r.Episode is not null)
                CheckCel(CatalogKinds.ArcRecognizer, id, "episode.end", r.Episode.End, context);

            for (var i = 0; i < r.Basins.Count; i++)
                CheckCel(CatalogKinds.ArcRecognizer, id, $"basins[{i}].predicate", r.Basins[i].Predicate, context);
        }

        private void ValidateReasonCel(string id, ReasonDefinition r)
        {
            // D-618: a reason entry/exit may use the cast roles (e.g. `exists(fact('facilitated', {a: husband}))`), matched
            // at runtime by the role bindings the reason pass supplies alongside `self`.
            var context = new CelContext(CelContextKind.Reason, Bind("self", r.SubjectRole, "wife", "husband", "other"));

            CheckCel(CatalogKinds.ReasonDefinition, id, "entry", r.Entry, context);
            CheckCel(CatalogKinds.ReasonDefinition, id, "exit", r.Exit, context);

            for (var i = 0; i < r.Progress.Count; i++)
            {
                var progress = r.Progress[i];
                // D-621 Slice 3 (D-618 G12): ReasonEvaluation.BindingWithFact binds the triggering fact's declared args
                // at runtime; the validator must expose the same arg names for progress conditions/amounts.
                var progressBindings = new HashSet<string>(context.Bindings, StringComparer.Ordinal);
                var progressTypes = new Dictionary<string, CelType>(StringComparer.Ordinal);
                if (_factTypes.TryGetValue(progress.FactTypeId, out var progressFactType))
                {
                    foreach (var arg in progressFactType.Args)
                    {
                        progressBindings.Add(arg.Name);
                        progressTypes[arg.Name] = CelTypeOf(arg.Type);
                    }
                }

                var progressContext = new CelContext(context.Kind, progressBindings)
                {
                    BindingTypes = progressTypes,
                };
                if (progress.Condition is not null)
                    CheckCel(CatalogKinds.ReasonDefinition, id, $"progress[{i}].condition", progress.Condition, progressContext);
                CheckCel(CatalogKinds.ReasonDefinition, id, $"progress[{i}].amount", progress.Amount, progressContext);
            }

            if (r.DriftPerHour is not null)
                CheckCel(CatalogKinds.ReasonDefinition, id, "driftPerHour", r.DriftPerHour, context);
        }

        private static CelType CelTypeOf(FactArgType type)
            => type switch
            {
                FactArgType.Number => CelType.Number,
                FactArgType.Text => CelType.String,
                FactArgType.Tag => CelType.Enum,
                _ => CelType.Object,
            };

        private static void ValidateDriftCel(string id, DriftRule d)
        {
            HashSet<string> bindings;
            if (d.Owner == DriftOwner.Agent)
                bindings = Bind("self", "other");
            else
                bindings = Bind("a", "b");
            var context = new CelContext(CelContextKind.DriftRule, bindings);

            CheckCel(CatalogKinds.DriftRule, id, "applies", d.Applies, context);
            for (var i = 0; i < d.PerHour.Count; i++)
                CheckCel(CatalogKinds.DriftRule, id, $"perHour[{i}]", d.PerHour[i], context);
        }

        private static void ValidateCompatibilityCel(string id, CompatibilityRule c)
        {
            var context = new CelContext(CelContextKind.CompatibilityRule, Bind("a", "b"));

            CheckCel(CatalogKinds.CompatibilityRule, id, "applies", c.Applies, context);
            for (var i = 0; i < c.Effects.Count; i++)
                CheckCel(CatalogKinds.CompatibilityRule, id, $"effects[{i}].amount", c.Effects[i].Amount, context);
        }

        private static void ValidateGenesisCel(string id, GenesisRule g)
        {
            switch (g.RuleKind)
            {
                case GenesisRuleKind.NeedSeed:
                case GenesisRuleKind.AffectSeed:
                {
                    var context = new CelContext(CelContextKind.GenesisRule, Bind("self"));
                    if (g.Value is null)
                        throw ConfigError("CFG-002", CatalogKinds.GenesisRule, id, "value", "is required for NeedSeed/AffectSeed rules.");
                    CheckCel(CatalogKinds.GenesisRule, id, "value", g.Value, context);
                    break;
                }
                default:
                {
                    var context = new CelContext(CelContextKind.GenesisRule, Bind("cast"));
                    if (g.Predicate is null)
                        throw ConfigError("CFG-002", CatalogKinds.GenesisRule, id, "predicate", "is required for Contradiction/Requirement rules.");
                    CheckCel(CatalogKinds.GenesisRule, id, "predicate", g.Predicate, context);
                    break;
                }
            }
        }

        private static void ValidateFactTypeCel(string id, FactType f)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var arg in f.Args)
                names.Add(arg.Name);
            var context = new CelContext(CelContextKind.FactTypeEffects, names);

            for (var i = 0; i < f.Effects.Count; i++)
                CheckCel(CatalogKinds.FactType, id, $"effects[{i}]", f.Effects[i], context);

            for (var i = 0; i < f.Influence.Count; i++)
            {
                var influence = f.Influence[i];
                for (var j = 0; j < influence.Effects.Count; j++)
                    CheckCel(CatalogKinds.FactType, id, $"influence[{i}].effects[{j}]", influence.Effects[j], context);
            }
        }

        // --- V-014: provenance. ---

        public void ValidateProvenance()
        {
            foreach (var entry in _entries)
                ValidateSourceJson(entry.Kind, entry.EntryId, entry.SourceJson);
        }

        private static void ValidateSourceJson(string kind, string entryId, string sourceJson)
        {
            if (string.IsNullOrWhiteSpace(sourceJson))
                return;

            List<SourceItemJson> items;
            try
            {
                items = JsonSerializer.Deserialize<List<SourceItemJson>>(sourceJson, DramaJson.Options);
            }
            catch (JsonException ex)
            {
                throw ConfigError("V-014", kind, entryId, "sourceJson", $"is not a valid source array: {ex.Message}");
            }

            if (items is null)
                throw ConfigError("V-014", kind, entryId, "sourceJson", "must be a JSON array of source items.");

            for (var i = 0; i < items.Count; i++)
                ValidateSourceItem(kind, entryId, i, items[i]);
        }

        private static void ValidateSourceItem(string kind, string entryId, int index, SourceItemJson item)
        {
            var field = $"source[{index}]";

            if (string.IsNullOrWhiteSpace(item.Type))
                throw ConfigError("V-014", kind, entryId, $"{field}.type", "is required.");
            if (string.IsNullOrWhiteSpace(item.Ref))
                throw ConfigError("V-014", kind, entryId, $"{field}.ref", "is required.");

            switch (item.Type)
            {
                case "legacy":
                    if (!item.Ref.Contains('#'))
                        throw ConfigError("V-014", kind, entryId, $"{field}.ref", $"legacy source '{item.Ref}' does not name a table + row id (expected 'Table#<id>').");
                    break;
                case "corpus":
                    if (!item.Ref.Contains('#'))
                        throw ConfigError("V-014", kind, entryId, $"{field}.ref", $"corpus source '{item.Ref}' does not name a file + section.");
                    break;
                case "generated":
                    break; // generated methods are free-form ("conversion prompt ... v1", "supporting cast for ...").
                default:
                    throw ConfigError("V-014", kind, entryId, $"{field}.type", $"unknown source type '{item.Type}' (expected 'legacy', 'corpus', or 'generated').");
            }
        }

        // --- V-016: a must-include is an EVENT, so it may not require an ABSENCE. ---

        /// <summary>
        /// V-016: the verifier checks a must-include by looking for the EVENT in the prose. A clause that requires the
        /// absence of another character ("no other character takes either part", "nobody else is present") can never be
        /// satisfied by a scene with bystanders, so a public room becomes unwritable for a low-rung beat. Such an
        /// absence belongs in <c>mustNot</c>, where the prose check is "this must not happen". This is a class guard,
        /// not a clause guard: every storylet contract, every outcome contract and every per-rung set is checked.
        /// </summary>
        public void ValidateMustIncludeEvents()
        {
            foreach (var pair in _storylets)
            {
                var storylet = pair.Value;
                ValidateMustIncludeEvents(CatalogKinds.Storylet, pair.Key, "contract.mustInclude", storylet.Contract.MustInclude);
                if (storylet.Contract.MustIncludeByRung is { Count: > 0 } byRung)
                {
                    foreach (var rung in byRung)
                    {
                        ValidateMustIncludeEvents(
                            CatalogKinds.Storylet,
                            pair.Key,
                            $"contract.mustIncludeByRung[{rung.Key}]",
                            rung.Value);
                    }
                }

                for (var i = 0; i < storylet.Checks.Count; i++)
                {
                    var check = storylet.Checks[i];
                    for (var j = 0; j < check.Outcomes.Count; j++)
                    {
                        ValidateMustIncludeEvents(
                            CatalogKinds.Storylet,
                            pair.Key,
                            $"checks[{i}].outcomes[{j}].contract.mustInclude",
                            check.Outcomes[j].Contract.MustInclude);
                    }
                }
            }
        }

        private static void ValidateMustIncludeEvents(
            string kind,
            string id,
            string field,
            IReadOnlyList<string> clauses)
        {
            for (var i = 0; i < clauses.Count; i++)
            {
                if (RequiresAbsenceOfOthers(clauses[i]))
                {
                    throw ConfigError(
                        "V-016",
                        kind,
                        id,
                        $"{field}[{i}]",
                        $"a must-include is an event the prose must contain, but this clause requires the ABSENCE of "
                        + $"another character ('{clauses[i]}'); an absence belongs in mustNot, and bystanders must stay "
                        + "legal in a public room.");
                }
            }
        }

        // --- V-006: contract text matching the arc-direction-lexicon vocabulary. ---

        public void ValidateContractLexicon()
        {
            var keys = ArcDirectionLexiconKeys();
            if (keys.Count == 0)
                return;

            foreach (var pair in _storylets)
                ValidateStoryletContractLexicon(pair.Key, pair.Value, keys);
        }

        private IReadOnlyCollection<string> ArcDirectionLexiconKeys()
        {
            foreach (var vocabulary in _vocabularies.Values)
            {
                if (vocabulary.ListId == "arc-direction-lexicon")
                    return vocabulary.Entries.Select(e => e.Key).ToHashSet(StringComparer.Ordinal);
            }

            return Array.Empty<string>();
        }

        private static void ValidateStoryletContractLexicon(string id, Storylet s, IReadOnlyCollection<string> keys)
        {
            ValidateContractText(CatalogKinds.Storylet, id, "contract.mustInclude", s.Contract.MustInclude, keys);
            ValidateContractText(CatalogKinds.Storylet, id, "contract.mustNot", s.Contract.MustNot, keys);
            ValidateContractTextSingle(CatalogKinds.Storylet, id, "contract.stopCondition", s.Contract.StopCondition, keys);

            for (var i = 0; i < s.Checks.Count; i++)
            {
                var check = s.Checks[i];
                for (var j = 0; j < check.Outcomes.Count; j++)
                {
                    var outcome = check.Outcomes[j];
                    ValidateContractText(CatalogKinds.Storylet, id, $"checks[{i}].outcomes[{j}].contract.mustInclude", outcome.Contract.MustInclude, keys);
                    ValidateContractText(CatalogKinds.Storylet, id, $"checks[{i}].outcomes[{j}].contract.mustNot", outcome.Contract.MustNot, keys);
                }
            }
        }

        private static void ValidateContractText(string kind, string id, string field, IReadOnlyList<string> strings, IReadOnlyCollection<string> keys)
        {
            for (var i = 0; i < strings.Count; i++)
                ValidateContractTextSingle(kind, id, $"{field}[{i}]", strings[i], keys);
        }

        private static void ValidateContractTextSingle(string kind, string id, string field, string text, IReadOnlyCollection<string> keys)
        {
            foreach (var key in keys)
            {
                if (text.Contains(key, StringComparison.Ordinal))
                    throw ConfigError("V-006", kind, id, field, $"contract text contains the arc-direction-lexicon term '{key}'.");
            }
        }

        // --- V-008: preset/role ranges inside the registry and the role range. ---

        public void ValidateRanges()
        {
            var roleRanges = new SortedDictionary<string, SortedDictionary<string, Range>>(StringComparer.Ordinal);
            foreach (var pair in _roles)
                roleRanges[pair.Key] = ValidateRoleRanges(pair.Key, pair.Value);

            foreach (var pair in _presets)
            {
                ValidatePresetRanges(pair.Key, pair.Value, roleRanges);
                ValidatePresetPools(pair.Key, pair.Value);
            }
        }

        /// <summary>
        /// V-015: a preset's weighted pool must satisfy the number of tags its draw asks for. A pool of one tag with a
        /// draw of 1..2 fails at genesis only when the RNG happens to pick two, which is a GEN-007 that depends on the
        /// session seed - no fixed-seed test can catch it. Checking the pool against its own draw range makes the
        /// content invalid when the pack is validated instead.
        /// </summary>
        private static void ValidatePresetPools(string id, CharacterPreset preset)
        {
            ValidatePool(id, "desires", preset.Desires);
            ValidatePool(id, "fantasies", preset.Fantasies);
        }

        private static void ValidatePool(string id, string field, PoolAndCount? pool)
        {
            if (pool is null)
            {
                return;
            }

            if (pool.Count.Min < 1)
            {
                throw ConfigError(
                    "V-015",
                    CatalogKinds.CharacterPreset,
                    id,
                    $"{field}.count.min",
                    $"a draw must ask for at least one tag; it asks for {pool.Count.Min}.");
            }

            if (pool.Count.Max > pool.Pool.Count)
            {
                throw ConfigError(
                    "V-015",
                    CatalogKinds.CharacterPreset,
                    id,
                    $"{field}.count.max",
                    $"the draw can ask for {pool.Count.Max} distinct tags but the pool holds {pool.Pool.Count}; "
                    + "the pool needs more tags or the draw a smaller maximum.");
            }
        }

        private static SortedDictionary<string, Range> ValidateRoleRanges(string id, RoleDefinition role)
        {
            var map = new SortedDictionary<string, Range>(StringComparer.Ordinal);
            for (var i = 0; i < role.DimensionRanges.Count; i++)
            {
                var range = role.DimensionRanges[i];
                var field = $"dimensionRanges[{i}]";

                var spec = ResolveWritableSpec(range.Path);
                if (spec is null)
                    throw ConfigError("V-008", CatalogKinds.RoleDefinition, id, $"{field}.path", $"path '{range.Path}' is not a writable registry dimension.");
                if (range.Min > range.Max)
                    throw ConfigError("V-008", CatalogKinds.RoleDefinition, id, field, $"min {range.Min} exceeds max {range.Max}.");
                if (range.Min < spec.Min || range.Max > spec.Max)
                    throw ConfigError("V-008", CatalogKinds.RoleDefinition, id, field, $"range [{range.Min}, {range.Max}] is outside the registry bounds [{spec.Min}, {spec.Max}].");
                if (!map.TryAdd(range.Path, new Range(range.Min, range.Max)))
                    throw ConfigError("V-008", CatalogKinds.RoleDefinition, id, $"{field}.path", $"duplicate dimension range for path '{range.Path}'.");
            }

            return map;
        }

        private static void ValidatePresetRanges(string id, CharacterPreset preset, SortedDictionary<string, SortedDictionary<string, Range>> roleRanges)
        {
            for (var i = 0; i < preset.Ranges.Count; i++)
            {
                var range = preset.Ranges[i];
                var field = $"ranges[{i}]";

                var spec = ResolveWritableSpec(range.Path);
                if (spec is null)
                    throw ConfigError("V-008", CatalogKinds.CharacterPreset, id, $"{field}.path", $"path '{range.Path}' is not a writable registry dimension.");
                if (range.Min > range.Max)
                    throw ConfigError("V-008", CatalogKinds.CharacterPreset, id, field, $"min {range.Min} exceeds max {range.Max}.");
                if (range.Min < spec.Min || range.Max > spec.Max)
                    throw ConfigError("V-008", CatalogKinds.CharacterPreset, id, field, $"range [{range.Min}, {range.Max}] is outside the registry bounds [{spec.Min}, {spec.Max}].");

                foreach (var roleId in preset.Roles)
                {
                    if (roleRanges.TryGetValue(roleId, out var roleMap) && roleMap.TryGetValue(range.Path, out var roleRange))
                    {
                        if (range.Min < roleRange.Min || range.Max > roleRange.Max)
                            throw ConfigError("V-008", CatalogKinds.CharacterPreset, id, field, $"range [{range.Min}, {range.Max}] for '{range.Path}' is outside role '{roleId}' range [{roleRange.Min}, {roleRange.Max}].");
                    }
                }
            }
        }

        // --- V-011: a character's hard limit must not be listed in a preset. ---

        public void ValidateHardLimits()
        {
            var hardLimits = new HashSet<string>(StringComparer.Ordinal);
            foreach (var character in _characters.Values)
            {
                foreach (var tag in character.HardLimits)
                    hardLimits.Add(tag);
            }

            if (hardLimits.Count == 0)
                return;

            foreach (var pair in _presets)
            {
                var softLimits = pair.Value.SoftLimits;
                if (softLimits is null)
                    continue;

                for (var i = 0; i < softLimits.Count; i++)
                {
                    var tag = softLimits[i];
                    if (hardLimits.Contains(tag))
                        throw ConfigError("V-011", CatalogKinds.CharacterPreset, pair.Key, $"softLimits[{i}]", $"tag '{tag}' is a character hard limit; hard limits belong to characters only.");
                }
            }
        }

        // --- V-007: references to unknown entries. ---

        public void ValidateReferences()
        {
            foreach (var pair in _storylets)
                ValidateStoryletReferences(pair.Key, pair.Value);

            foreach (var pair in _recognizers)
            {
                for (var i = 0; i < pair.Value.Roles.Count; i++)
                    RequireRole(CatalogKinds.ArcRecognizer, pair.Key, $"roles[{i}].name", pair.Value.Roles[i].Name);
            }

            foreach (var pair in _reasons)
            {
                RequireRole(CatalogKinds.ReasonDefinition, pair.Key, "subjectRole", pair.Value.SubjectRole);
                for (var i = 0; i < pair.Value.Progress.Count; i++)
                    RequireFactType(CatalogKinds.ReasonDefinition, pair.Key, $"progress[{i}].factTypeId", pair.Value.Progress[i].FactTypeId);
            }

            foreach (var pair in _tendencies)
            {
                for (var i = 0; i < pair.Value.Recognizers.Count; i++)
                    RequireEntry(_recognizers, CatalogKinds.TendencyBundle, pair.Key, $"recognizers[{i}]", pair.Value.Recognizers[i], "arc recognizer");
            }

            foreach (var pair in _characters)
                ValidateCharacterReferences(pair.Key, pair.Value);

            foreach (var pair in _originTypes)
            {
                for (var i = 0; i < pair.Value.BackstoryFacts.Count; i++)
                    RequireFactType(CatalogKinds.OriginType, pair.Key, $"backstoryFacts[{i}].factTypeId", pair.Value.BackstoryFacts[i].FactTypeId);
            }

            foreach (var pair in _compatibilityRules)
            {
                for (var i = 0; i < pair.Value.Effects.Count; i++)
                    RequireDyadDimension(CatalogKinds.CompatibilityRule, pair.Key, $"effects[{i}].dimension", pair.Value.Effects[i].Dimension);
            }

            ValidateRungReferences();

            foreach (var pair in _scenarios)
                ValidateScenarioReferences(pair.Key, pair.Value);

            ValidateStoryletArenas();
        }

        /// <summary>
        /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): every storylet that declares <c>arena</c> must name an arena that
        /// at least one scenario's schedule declares. The cross-check is pack-level because an arena id lives in a
        /// ScenarioSetup and the storylet is Global: a beat "in the cards" is correct in a scenario that declares the
        /// cards and ineligible in one that does not, but a beat naming an arena NO scenario declares can never fire
        /// anywhere — the silent dead entry this check exists to prevent.
        /// </summary>
        private void ValidateStoryletArenas()
        {
            var declared = new HashSet<string>(StringComparer.Ordinal);
            foreach (var setup in _scenarios.Values)
            {
                if (setup.Activities is null)
                {
                    continue;
                }

                foreach (var arena in setup.Activities)
                {
                    declared.Add(arena.Id);
                }
            }

            foreach (var pair in _storylets)
            {
                if (pair.Value.Arena is null)
                {
                    continue;
                }

                if (!declared.Contains(pair.Value.Arena))
                {
                    throw ConfigError(
                        "V-007",
                        CatalogKinds.Storylet,
                        pair.Key,
                        "arena",
                        $"'{pair.Value.Arena}' is not an activity any scenario declares.");
                }
            }
        }

        private void ValidateStoryletReferences(string id, Storylet s)
        {
            if (s.Initiator.Role is not null)
                RequireRole(CatalogKinds.Storylet, id, "initiator.role", s.Initiator.Role);

            for (var i = 0; i < s.Roles.Count; i++)
                RequireRole(CatalogKinds.Storylet, id, $"roles[{i}].name", s.Roles[i].Name);

            for (var i = 0; i < s.Checks.Count; i++)
                RequireRole(CatalogKinds.Storylet, id, $"checks[{i}].subjectRole", s.Checks[i].SubjectRole);

            for (var i = 0; i < s.Contract.CovertActions.Count; i++)
            {
                var action = s.Contract.CovertActions[i];
                RequireRole(CatalogKinds.Storylet, id, $"contract.covertActions[{i}].actorRole", action.ActorRole);
                for (var j = 0; j < action.Noticing.Count; j++)
                {
                    var observer = action.Noticing[j].Observer;
                    if (observer == "AnyPresent")
                        continue;
                    RequireRole(CatalogKinds.Storylet, id, $"contract.covertActions[{i}].noticing[{j}].observer", observer);
                }
            }

            RequireEntry(_tempos, CatalogKinds.Storylet, id, "tempo", s.Tempo, "tempo bounds");

            for (var i = 0; i < s.Milestones.Count; i++)
                RequireEntry(_recognizers, CatalogKinds.Storylet, id, $"milestones[{i}].recognizerId", s.Milestones[i].RecognizerId, "arc recognizer");

            ValidateGroupScene(id, s);
        }

        /// <summary>
        /// GROUP SCENES (2026-11-23): the participant declaration is checked against the beat's own roles.
        /// <list type="bullet">
        /// <item>every participant must be one of the beat's roles AND a rendering role — a group participant the writer
        /// never writes a position for would be named in the contract and absent from the beat;</item>
        /// <item>the wife must be a participant: the model's group shape is her at the centre (wife + two men, or wife +
        /// other + husband), and a "group" without her is a different scene this capability does not claim;</item>
        /// <item><c>exclusivePair</c> is refused: the pair clause says the intimacy is between two people, which is
        /// exactly what three participants falsify.</item>
        /// </list>
        /// </summary>
        private void ValidateGroupScene(string id, Storylet s)
        {
            if (!GroupSceneRules.IsDeclared(s))
            {
                return;
            }

            var roles = new SortedDictionary<string, StoryletRole>(StringComparer.Ordinal);
            foreach (var role in s.Roles)
            {
                roles[role.Name] = role;
            }

            var participants = GroupSceneRules.Participants(s);
            for (var i = 0; i < participants.Count; i++)
            {
                if (!roles.TryGetValue(participants[i], out var role))
                {
                    throw ConfigError(
                        "V-004",
                        CatalogKinds.Storylet,
                        id,
                        $"groupParticipants[{i}]",
                        $"'{participants[i]}' is not a role of this beat.");
                }

                if (!role.Renders)
                {
                    throw ConfigError(
                        "V-004",
                        CatalogKinds.Storylet,
                        id,
                        $"groupParticipants[{i}]",
                        $"'{participants[i]}' is a group participant but the beat does not render it; a participant the "
                        + "writer never stages cannot be in the room.");
                }
            }

            if (participants.Distinct(StringComparer.Ordinal).Count() != participants.Count)
            {
                throw ConfigError(
                    "V-004",
                    CatalogKinds.Storylet,
                    id,
                    "groupParticipants",
                    "names a role more than once.");
            }

            if (!participants.Contains("wife", StringComparer.Ordinal))
            {
                throw ConfigError(
                    "V-004",
                    CatalogKinds.Storylet,
                    id,
                    "groupParticipants",
                    "must include the wife: the group shape is her at the centre.");
            }

            if (s.ExclusivePair is true)
            {
                throw ConfigError(
                    "V-004",
                    CatalogKinds.Storylet,
                    id,
                    "exclusivePair",
                    "a group scene cannot be an exclusivePair beat: the pair clause contradicts three participants in "
                    + "the room.");
            }

            // The scene's contract is the FIRST rendering position's contract (the orchestrator's one-writer rule), so
            // the first rendering role must be a participant. Otherwise the group clause would live on a witness's
            // position and the scene render — the only writer of the public channel — would never carry it.
            StoryletRole? first = null;
            foreach (var role in s.Roles)
            {
                if (!role.Renders)
                {
                    continue;
                }

                if (first is null || role.Order < first.Order)
                {
                    first = role;
                }
            }

            if (first is not null && !participants.Contains(first.Name, StringComparer.Ordinal))
            {
                throw ConfigError(
                    "V-004",
                    CatalogKinds.Storylet,
                    id,
                    "groupParticipants",
                    $"the first rendering role '{first.Name}' is not a participant; the scene's contract is built from it, "
                    + "so the group clause would never reach the scene render.");
            }
        }

        private void ValidateCharacterReferences(string id, CharacterDefinition c)
        {
            RequirePreset(CatalogKinds.CharacterDefinition, id, "presets.personality", c.Presets.Personality);
            RequirePreset(CatalogKinds.CharacterDefinition, id, "presets.sexualSelf", c.Presets.SexualSelf);
            if (c.Presets.Circumstance is not null)
                RequirePreset(CatalogKinds.CharacterDefinition, id, "presets.circumstance", c.Presets.Circumstance);

            for (var i = 0; i < c.StatedFacts.Count; i++)
                RequireFactType(CatalogKinds.CharacterDefinition, id, $"statedFacts[{i}].factTypeId", c.StatedFacts[i].FactTypeId);
        }

        private void ValidateRungReferences()
        {
            var maxRung = 0;
            foreach (var rung in _rungs.Values)
            {
                if (rung.Rung > maxRung)
                    maxRung = rung.Rung;
            }

            if (maxRung == 0)
                return;

            foreach (var pair in _storylets)
            {
                if (pair.Value.IntensityBand.Min < 1)
                    throw ConfigError("V-007", CatalogKinds.Storylet, pair.Key, "intensityBand.min", $"rung {pair.Value.IntensityBand.Min} does not exist (rungs are 1..{maxRung}).");
                if (pair.Value.IntensityBand.Max > maxRung)
                    throw ConfigError("V-007", CatalogKinds.Storylet, pair.Key, "intensityBand.max", $"rung {pair.Value.IntensityBand.Max} does not exist (rungs are 1..{maxRung}).");
            }

            foreach (var pair in _timeframes)
            {
                for (var i = 0; i < pair.Value.IntensityEnvelope.Count; i++)
                {
                    var point = pair.Value.IntensityEnvelope[i];
                    if (point.MaxRung > maxRung)
                        throw ConfigError("V-007", CatalogKinds.TimeframeProfile, pair.Key, $"intensityEnvelope[{i}].maxRung", $"rung {point.MaxRung} does not exist (rungs are 1..{maxRung}).");
                }
            }
        }

        private void ValidateScenarioReferences(string id, ScenarioSetup s)
        {
            RequireEntry(_timeframes, CatalogKinds.ScenarioSetup, id, "timeframeId", s.TimeframeId, "timeframe profile");
            RequireEntry(_writingStyles, CatalogKinds.ScenarioSetup, id, "writingStyleId", s.WritingStyleId, "writing style");

            // FINISH-SYSTEM-DESIGN decision 12 (S1b): the scene satiety predicate is pack data. It must parse, its
            // operators and types must check (V-001/V-002), and every dimension it names must resolve - so a predicate
            // that reads a dimension no beat writes is a LOAD failure, not a scene that silently never closes. The role
            // bindings are the pair's, because the expression is authored in roles (`agent(wife)...`).
            if (s.SceneSatiety is not null)
            {
                CheckCel(
                    CatalogKinds.ScenarioSetup,
                    id,
                    "sceneSatiety",
                    s.SceneSatiety,
                    new CelContext(CelContextKind.Storylet, Bind("wife", "other")));
            }

            // S2 (SCENE-FRAMING DESIGN E.1(b)): each environment predicate is CEL over committed state, so it must parse,
            // type-check and resolve every dimension/fact type it names — a `when` that reads a path no beat writes is a
            // LOAD failure, not an environment that silently never applies.
            if (s.Environments is not null)
            {
                for (var i = 0; i < s.Environments.Count; i++)
                {
                    CheckCel(
                        CatalogKinds.ScenarioSetup,
                        id,
                        $"environments[{i}].when",
                        s.Environments[i].When,
                        new CelContext(CelContextKind.Storylet, Bind()));
                }
            }

            for (var i = 0; i < s.Cast.Count; i++)
            {
                var member = s.Cast[i];
                RequireRole(CatalogKinds.ScenarioSetup, id, $"cast[{i}].role", member.Role);
                RequireEntry(_characters, CatalogKinds.ScenarioSetup, id, $"cast[{i}].characterDefinitionId", member.CharacterDefinitionId, "character definition");
                for (var j = 0; j < member.StatedFacts.Count; j++)
                    RequireFactType(CatalogKinds.ScenarioSetup, id, $"cast[{i}].statedFacts[{j}].factTypeId", member.StatedFacts[j].FactTypeId);
            }

            for (var i = 0; i < s.Pairs.Count; i++)
            {
                var pair = s.Pairs[i];
                if (pair.OriginTypeId is not null)
                    RequireEntry(_originTypes, CatalogKinds.ScenarioSetup, id, $"pairs[{i}].originTypeId", pair.OriginTypeId, "origin type");
                for (var j = 0; j < pair.StatedFacts.Count; j++)
                    RequireFactType(CatalogKinds.ScenarioSetup, id, $"pairs[{i}].statedFacts[{j}].factTypeId", pair.StatedFacts[j].FactTypeId);
            }

            for (var i = 0; i < s.Couples.Count; i++)
                RequirePreset(CatalogKinds.ScenarioSetup, id, $"couples[{i}].marriage", s.Couples[i].Marriage);

            for (var i = 0; i < s.OpeningStoryletIds.Count; i++)
                RequireEntry(_storylets, CatalogKinds.ScenarioSetup, id, $"openingStoryletIds[{i}]", s.OpeningStoryletIds[i], "storylet");

            for (var i = 0; i < s.Tendencies.Count; i++)
                RequireEntry(_tendencies, CatalogKinds.ScenarioSetup, id, $"tendencies[{i}].tendencyId", s.Tendencies[i].TendencyId, "tendency bundle");

            for (var i = 0; i < s.BoundaryRuleIds.Count; i++)
                RequireEntry(_boundaryRules, CatalogKinds.ScenarioSetup, id, $"boundaryRuleIds[{i}]", s.BoundaryRuleIds[i], "boundary rule");

            // THE PARTY AS CONCURRENT ARENAS (2026-11-23; the place check moved to the projection 2026-11-30, operator
            // ruling B): every expected role is either a cast role or the one ambient role the engine resolves
            // (`guests` -> the background cast); one expecting a role nobody can fill would silently never be
            // populated — a schedule that cannot happen. The PLACE half of the check now lives in
            // DramaLocationsProjector: the pack's locations[] no longer carries the asset-backed places a schedule
            // names (the asset tree owns them), so the pack validator cannot see the place set — the projection, which
            // builds the set from the linked assets, fails fast by name there instead.
            if (s.Activities is not null)
            {
                var castRoles = new HashSet<string>(StringComparer.Ordinal);
                foreach (var member in s.Cast)
                {
                    castRoles.Add(member.Role);
                }

                for (var i = 0; i < s.Activities.Count; i++)
                {
                    var arena = s.Activities[i];

                    for (var j = 0; j < arena.ExpectedRoles.Count; j++)
                    {
                        var role = arena.ExpectedRoles[j];
                        if (string.Equals(role, "guests", StringComparison.Ordinal)
                            || castRoles.Contains(role))
                        {
                            continue;
                        }

                        throw ConfigError(
                            "V-013",
                            CatalogKinds.ScenarioSetup,
                            id,
                            $"activities[{i}].expectedRoles[{j}]",
                            $"'{role}' is neither a cast role nor the ambient role 'guests'.");
                    }
                }
            }
        }

        // --- V-012, V-013: scenario coverage. ---

        public void ValidateScenarioCoverage()
        {
            foreach (var pair in _scenarios)
            {
                ValidateStartingCast(pair.Key, pair.Value);
                ValidateAgendaCoverage(pair.Key, pair.Value);
            }
        }

        private void ValidateStartingCast(string id, ScenarioSetup s)
        {
            if (s.Cast.Count == 0)
                throw ConfigError("V-013", CatalogKinds.ScenarioSetup, id, "cast", "scenario setup requires a starting cast.");

            var castRoles = new HashSet<string>(StringComparer.Ordinal);
            foreach (var member in s.Cast)
                castRoles.Add(member.Role);

            var boundRoles = new HashSet<string>(StringComparer.Ordinal);
            foreach (var storylet in _storylets.Values)
            {
                if (storylet.Initiator.Role is not null)
                    boundRoles.Add(storylet.Initiator.Role);
                foreach (var role in storylet.Roles)
                    boundRoles.Add(role.Name);
            }

            foreach (var recognizer in _recognizers.Values)
            {
                foreach (var role in recognizer.Roles)
                    boundRoles.Add(role.Name);
            }

            foreach (var role in boundRoles)
            {
                // MULTIPLE OTHER MEN (2026-11-23): a bound role is filled when the cast has that role OR a member of the
                // other-man pool. `other` and `other2` are the same pool, so a storylet slot of either name is satisfied
                // by any other man the scenario casts.
                if (!castRoles.Any(castRole => DramaRoles.CastFills(castRole, role)))
                    throw ConfigError("V-013", CatalogKinds.ScenarioSetup, id, "cast", $"bound role '{role}' is not filled by any cast member.");
            }
        }

        private void ValidateAgendaCoverage(string id, ScenarioSetup s)
        {
            foreach (var member in s.Cast)
            {
                if (!member.Principal)
                    continue;

                var agendas = new HashSet<string>(StringComparer.Ordinal);
                foreach (var storylet in _storylets.Values)
                {
                    // MULTIPLE OTHER MEN (2026-11-23): an `other`-initiated storylet is an agenda a second other man can
                    // also initiate, so the pool is matched as one role here.
                    if (!DramaRoles.SlotMatches(storylet.Initiator.Role, member.Role))
                        continue;
                    foreach (var tag in storylet.Tags)
                    {
                        if (tag.StartsWith("agenda:", StringComparison.Ordinal))
                            agendas.Add(tag);
                    }
                }

                if (agendas.Count < 2)
                    throw ConfigError("V-012", CatalogKinds.ScenarioSetup, id, "cast", $"principal agent '{member.AgentId}' (role '{member.Role}') can initiate only {agendas.Count} agenda(s); at least two are required.");

                // The role definition lives under the pool's base role: a second suitor uses role.other-man's agendas.
                var roleKey = DramaRoles.IsOtherMan(member.Role) ? DramaRoles.Other : member.Role;
                var roleDefinition = _roles[roleKey];
                var transgression = new HashSet<string>(roleDefinition.TransgressionAgendaTags, StringComparer.Ordinal);

                var nonTransgression = 0;
                foreach (var agenda in agendas)
                {
                    if (!transgression.Contains(agenda))
                        nonTransgression++;
                }

                if (nonTransgression == 0)
                    throw ConfigError("V-012", CatalogKinds.ScenarioSetup, id, "cast", $"principal agent '{member.AgentId}' (role '{member.Role}') has no agenda outside transgressionAgendaTags.");
            }
        }

        // --- shared helpers. ---

        private static void Add<T>(SortedDictionary<string, T> map, CatalogEntryPayload entry)
            where T : class
        {
            if (entry.Payload is not T payload)
                throw ConfigError("CFG-002", entry.Kind, entry.EntryId, "payload", $"payload is not a {typeof(T).Name} record.");
            if (!map.TryAdd(entry.EntryId, payload))
                throw ConfigError("CFG-002", entry.Kind, entry.EntryId, "entryId", $"duplicate catalog entry '{entry.EntryId}' for kind '{entry.Kind}'.");
        }

        private void AddRole(CatalogEntryPayload entry)
        {
            if (entry.Payload is not RoleDefinition role)
                throw ConfigError("CFG-002", entry.Kind, entry.EntryId, "payload", "payload is not a RoleDefinition record.");
            if (!_roles.TryAdd(role.RoleId, role))
                throw ConfigError("CFG-002", entry.Kind, entry.EntryId, "roleId", $"duplicate role '{role.RoleId}'.");
        }

        private static HashSet<string> Bind(params string[] names) => new(names, StringComparer.Ordinal);

        private static HashSet<string> StoryletBindings(Storylet s)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            if (s.Initiator is not null && s.Initiator.Role is not null)
                names.Add(s.Initiator.Role);
            foreach (var role in s.Roles)
                names.Add(role.Name);
            return names;
        }

        private static NumericSpec? ResolveWritableSpec(string path)
        {
            var members = path.Split('.');
            var spec = DimensionRegistry.ResolveNumericSpec("agent", members);
            if (spec is null)
                spec = DimensionRegistry.ResolveNumericSpec("dyad", members);
            if (spec is null)
                spec = DimensionRegistry.ResolveNumericSpec("couple", members);
            if (spec is null)
                spec = DimensionRegistry.ResolveNumericSpec("location", members);
            if (spec is null)
                spec = DimensionRegistry.ResolveNumericSpec("reason", members);
            return spec;
        }

        private static void RequireEntry<T>(SortedDictionary<string, T> map, string kind, string id, string field, string referencedId, string referencedKind)
        {
            if (!map.ContainsKey(referencedId))
                throw ConfigError("V-007", kind, id, field, $"references unknown {referencedKind} '{referencedId}'.");
        }

        private void RequireRole(string kind, string id, string field, string roleId)
        {
            // MULTIPLE OTHER MEN (2026-11-23): `other2`/`other3` are pool SLOTS over the one `role.other-man`
            // definition; a scenario casting or a storylet declaring one resolves through the base role.
            var key = DramaRoles.IsOtherMan(roleId) ? DramaRoles.Other : roleId;
            if (!_roles.ContainsKey(key))
                throw ConfigError("V-007", kind, id, field, $"references unknown role '{roleId}'.");
        }

        private void RequireFactType(string kind, string id, string field, string factTypeId)
        {
            if (!_factTypes.ContainsKey(factTypeId))
                throw ConfigError("V-007", kind, id, field, $"references unknown fact type '{factTypeId}'.");
        }

        private static void RequireDyadDimension(string kind, string id, string field, string dimension)
        {
            if (DimensionRegistry.Resolve("dyad", new[] { dimension }) is null)
                throw ConfigError("V-007", kind, id, field, $"references unknown dyad dimension '{dimension}'.");
        }

        private void RequirePreset(string kind, string id, string field, PresetOptions options)
        {
            for (var i = 0; i < options.Options.Count; i++)
                RequireEntry(_presets, kind, id, $"{field}.options[{i}].presetId", options.Options[i].PresetId, "character preset");
        }

        private static void CheckCel(string kind, string entryId, string field, string source, CelContext context)
        {
            CelExpression expression;
            try
            {
                expression = CelParser.Parse(source);
            }
            catch (DramaConfigurationException ex)
            {
                throw CelError(kind, entryId, field, ex);
            }

            try
            {
                CelTypeChecker.Check(expression, context);
            }
            catch (DramaConfigurationException ex)
            {
                throw CelError(kind, entryId, field, ex);
            }
        }

        private static DramaConfigurationException CelError(string kind, string entryId, string field, DramaConfigurationException inner)
            => new(inner.Code, $"Kind='{kind}', EntryId='{entryId}', Field='{field}': {Detail(inner)}");

        private static string Detail(DramaConfigurationException ex)
        {
            var message = ex.Message;
            var colon = message.IndexOf(':');
            if (colon < 0 || colon + 2 >= message.Length)
                return message;
            return message.Substring(colon + 2);
        }

        private static DramaConfigurationException ConfigError(string rule, string kind, string entryId, string field, string reason)
            => new("DRAMA-CFG-002", $"{rule}: Kind='{kind}', EntryId='{entryId}', Field='{field}': {reason}");

        private sealed record SourceItemJson(string? Type, string? Ref, string? Detail);
    }
}
