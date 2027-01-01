using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

/// <summary>
/// The pinned catalog slice one step reads (ARCHITECTURE-V2 section 7 stage 0: "Head state, pinned catalog versions,
/// resolved config"). It carries only the kinds the orchestrator consumes; every lookup fails fast with
/// <c>DRAMA-CFG-001</c> naming the kind and entry id, never a default.
/// </summary>
public sealed record DramaStepCatalog(
    EngineSettings Engine,
    ScenarioSetup Setup,
    TimeframeProfile Timeframe,
    WritingStyle Style,
    VerifierPolicy Policy,
    IReadOnlyList<StoryletEntry> Storylets,
    IReadOnlyList<ArcRecognizerEntry> Recognizers,
    IReadOnlyList<FactTypeEntry> FactTypes,
    IReadOnlyList<FactTypeEntry> LoadBearingFactTypes,
    IReadOnlyList<DriftRuleEntry> DriftRules,
    IReadOnlyList<TendencyBundleEntry> TendencyBundles,
    IReadOnlyList<BoundaryRuleEntry> BoundaryRules,
    IReadOnlyList<IntensityRungEntry> IntensityRungs,
    IReadOnlyDictionary<string, TempoBounds> Tempos,
    /// <summary>S2: the pacing table by granularity role (<c>pacing.collapse</c>/<c>pacing.normal</c>/<c>pacing.playout</c>).</summary>
    IReadOnlyDictionary<string, PacingBudget> PacingBudgets,
    /// <summary>
    /// D-142 (spec v2 §1/§7): the scene-kind table — the four rows, one per kind, with a fail-fast lookup. The per-beat
    /// derivation reads the row its kind names and never a code default.
    /// </summary>
    ActSituationTable ActSituations,
    /// <summary>
    /// D-379/D-379B: the encounter frame's budget authority — the per-kind packets and their matrix cells. The stable
    /// EncounterFrame reads one selected cell once at scene open; opportunity dimensions never replace it.
    /// </summary>
    ActBudgetPolicyTable ActBudgetPolicies,
    /// <summary>
    /// FINISH-LOCATIONS IS THE FINISH (2026-11-30): every finishing move authored in <c>finish-locations</c> and
    /// <c>finish-her-locations</c>, parsed from the pinned vocabularies. The finish selector reads this instead of the
    /// hard-coded place rotation the twelve per-act finish beats carried; both lists are required.
    /// </summary>
    IReadOnlyList<FinishMove> FinishMoves,
    /// <summary>
    /// FINISH-FACIAL MODEL (2026-12-03): the legacy facial types, keyed by state ("Eyes Closed", "Open Mouth", ...) to
    /// their authored cues and sentence. The finish contract reads this so a facial finish carries the model's own
    /// description; before this the writer got only the label "Facial Eyes Closed" and invented euphemism.
    /// </summary>
    IReadOnlyDictionary<string, string> FinishFacialTypes,
    /// <summary>
    /// D-220 (2026-12-07): the finish registers' authored words, keyed by the level the selector records — the man's
    /// <c>finish-control</c> (<c>Asks</c>/<c>Leads</c>/<c>Commands</c>) and her <c>finish-receptivity</c> (<c>Begging</c> …
    /// <c>Enduring</c>). The finish contract composes them beside the landing, so the page stages the reaction and the
    /// control instead of only willing-vs-overridden. Empty for a fixture pack without them (no clause, never an invented
    /// one).
    /// </summary>
    IReadOnlyDictionary<string, string> FinishControls,
    IReadOnlyDictionary<string, string> FinishReceptivities,
    /// <summary>
    /// WRITER-FACING BAND LEXICON (D-169, 2026-12-04): the words for the ten prose-driving agent dimensions, parsed from the
    /// pinned <c>dimension-bands</c> Vocabulary. The state keeps its numbers and the policy keeps reading them; only the
    /// writer prompt reads this. An absent vocabulary (a fixture pack with no lexicon) renders no block; a vocabulary that
    /// is present but malformed fails with <c>DRAMA-CFG-001</c> at load, never at render.
    /// </summary>
    IReadOnlyList<DimensionBandWord> DimensionBands,
    IReadOnlyDictionary<string, string> Voices,
    /// <summary>
    /// B-193 section 4.1-4.6: every pinned <c>CharacterPreset</c>'s authored description, by entry id. The SELF and
    /// prologue prompts render the genesis-selected preset and this description, so the writer reads who the character is
    /// rather than only the numbers the preset sampled (section 8.2).
    /// </summary>
    IReadOnlyDictionary<string, string> PresetDescriptions,
    /// <summary>
    /// Every pinned storylet's authored description by entry id, plus the scheduled prologue's own, so the
    /// operator-facing panels print what a storylet IS beside its id. One source: the same pinned rows the storylet
    /// list was parsed from, so a re-pinned session shows the descriptions of the versions it actually runs.
    /// </summary>
    IReadOnlyDictionary<string, string> StoryletDescriptions,
    IReadOnlyDictionary<string, decimal> LocationPrivacy,
    Prologue Prologue,
    LocationMap Locations,
    /// <summary>
    /// D-171 (2026-12-04, operator: "we also need the character description"): every pinned
    /// <c>CharacterDefinition</c> by entry id. The scene prompt's CHARACTERS block renders each present agent's
    /// appearance and body from it; the position prompts keep the private sensation stats in BODIES. Null for a
    /// caller that assembles no definitions (a fixture), which renders no block rather than an invented one.
    /// </summary>
    IReadOnlyDictionary<string, CharacterDefinition>? CharacterDefinitions = null,
    /// <summary>
    /// Every pinned storylet's authored TITLE (the catalog row's own name) by entry id, plus the prologue's authored
    /// opening title, so the operator-facing pages print the storylet's NAME where only its id was printed before
    /// (operator request 2026-12-19). Optional because a caller that assembles no catalog rows (a fixture) has no names;
    /// a page that finds no title prints the id exactly as the journal wrote it, never a guessed name.
    /// </summary>
    IReadOnlyDictionary<string, string>? StoryletTitles = null,
    EncounterPolicyResolver? EncounterPolicies = null,
    /// <summary>
    /// GROK-PROSE-FIRST (2026-12-28): the verification profile this step resolved through the one active policy path —
    /// the session settings' <c>verificationProfileId</c> (Strict <c>verifier.default</c> or Prose-first
    /// <c>verifier.prose-first</c>). Persisted with each step's verification record so journal/replay names the policy
    /// that accepted or rejected the beat.
    /// </summary>
    string PolicyProfileId = "verifier.default",
    /// <summary>
    /// GROK-PROSE-FIRST (2026-12-28): the session-settings revision this step captured when it began. An in-flight beat
    /// and all of its automatic repair rounds keep this value; the next explicitly started beat or retry reads the
    /// saved one. Persisted with each step's verification record.
    /// </summary>
    int SettingsRevision = 0,
    /// <summary>
    /// D-618 (A2-02): the pinned reason definitions the step commit evaluates (entry/exit activation, progress rules,
    /// drift). Optional for the test catalogs that pin no reasons; the real builder always fills it.
    /// </summary>
    IReadOnlyList<ReasonDefinitionEntry>? Reasons = null,
    /// <summary>
    /// D-618 Phase 3a: the pinned reason definitions' authored descriptions (id -> the catalogue entry's Description), for
    /// the writer's private motive block. Optional for the test catalogs that pin no reasons; the real builder always
    /// fills it.
    /// </summary>
    IReadOnlyDictionary<string, string>? ReasonDescriptions = null,
    /// <summary>
    /// D-619: the writer-facing origin map (id -&gt; title + public writer note) loaded from the pinned <c>OriginType</c>
    /// rows. <c>RelationshipContext</c> renders <c>RELATIONSHIPS</c> from it. Optional so a fixture that pins no origins
    /// renders no section; when a present origin pair is missing a note the prompt build fails loudly (DRAMA-CFG-001).
    /// </summary>
    IReadOnlyDictionary<string, OriginWriterNote>? OriginWriterNotes = null)
{
    /// <summary>The storylet with <paramref name="storyletId"/>, or a <c>DRAMA-CFG-001</c> diagnostic.</summary>
    public StoryletEntry RequireStorylet(string storyletId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storyletId);

        if (TryStorylet(storyletId, out var entry))
        {
            return entry;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Required catalog entry is missing: Kind='{CatalogKinds.Storylet}', EntryId='{storyletId}'.");
    }

    /// <summary>True when the pinned catalog contains the storylet (used to resolve the previous beat's tempo).</summary>
    public bool TryStorylet(string storyletId, out StoryletEntry entry)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storyletId);

        foreach (var candidate in Storylets)
        {
            if (string.Equals(candidate.Id, storyletId, StringComparison.Ordinal))
            {
                entry = candidate;
                return true;
            }
        }

        entry = null!;
        return false;
    }

    /// <summary>The tempo bounds a storylet names, or a <c>DRAMA-CFG-001</c> diagnostic.</summary>
    public TempoBounds RequireTempo(string tempoId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tempoId);

        if (Tempos.TryGetValue(tempoId, out var tempo))
        {
            return tempo;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Required catalog entry is missing: Kind='{CatalogKinds.TempoBounds}', EntryId='{tempoId}'.");
    }

    /// <summary>
    /// S2 (SCENE-FRAMING DESIGN E.1(c)): the authored pacing budget for one granularity role, or a <c>DRAMA-CFG-001</c>
    /// diagnostic. There is no code fallback: the budget a brief prints is pack data, and a pack without it is broken.
    /// </summary>
    public PacingBudget RequirePacingBudget(DramaGranularity granularity)
    {
        var id = PacingBudgetId(granularity);
        if (PacingBudgets.TryGetValue(id, out var budget))
        {
            return budget;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Required catalog entry is missing: Kind='{CatalogKinds.PacingBudget}', EntryId='{id}'. The scene brief's beat "
            + "budget is authored pack data (SCENE-FRAMING DESIGN E.1(c)); it has no code default.");
    }

    /// <summary>The pack entry id of one granularity role's pacing budget.</summary>
    public static string PacingBudgetId(DramaGranularity granularity) => granularity switch
    {
        DramaGranularity.Collapse => "pacing.collapse",
        DramaGranularity.PlayOut => "pacing.playout",
        _ => "pacing.normal",
    };

    /// <summary>
    /// D-142 (spec v2 §2/§7): the authored row for one scene kind. The table is built at load and every kind is required
    /// there, so this is a lookup, not a fallback.
    /// </summary>
    public ActSituation SituationOf(ActSituationKind kind) => ActSituations.Of(kind);

    /// <summary>The authored voice of a rendering agent's <c>CharacterDefinition</c>.</summary>
    public string RequireVoice(string agentId, string? characterDefinitionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(agentId);

        if (characterDefinitionId is not null && Voices.TryGetValue(characterDefinitionId, out var voice))
        {
            return voice;
        }

        var definition = characterDefinitionId;
        if (definition is null)
        {
            definition = "<none>";
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Agent '{agentId}' renders, but its CharacterDefinition '{definition}' has no pinned voice; every rendering "
            + "agent needs a character definition.");
    }
}

/// <summary>
/// B-170 T-S2-39 / ARCHITECTURE-V2 section 7 stage 0: loads the session's pinned catalog with scope inheritance (A-20:
/// <c>Scenario:&lt;id&gt;</c> overrides <c>Global</c>) and verifies every entry the session pinned at genesis is still
/// the version that was pinned. A missing required entry is <c>DRAMA-CFG-001</c>; a version drift is also
/// <c>DRAMA-CFG-001</c> (the session's pinned catalog is authoritative; re-pinning is an explicit operator action).
/// </summary>
public sealed class DramaStepCatalogBuilder
{
    private const string GlobalScope = "Global";
    private const string EngineSettingsId = "engine";
    private const string VerifierPolicyId = "verifier.default";

    private readonly IDramaCatalogStore _store;

    public DramaStepCatalogBuilder(IDramaCatalogStore store)
    {
        _store = store;
    }

    /// <summary>
    /// D-527 Phase 6 Slice 6C (I-68): extracts committed <see cref="DramaStepKind.CastAdmission"/> deltas in journal
    /// order so callers can compute the step-scoped effective <see cref="ScenarioSetup"/> via
    /// <see cref="DramaStepPlanner.EffectiveSetupAt"/> without mutating step-0 <c>ResolvedSetupJson</c>.
    /// </summary>
    public static IReadOnlyList<(int StepIndex, CastAdmissionDelta Admission)> ExtractCastAdmissions(
        IReadOnlyList<DramaStepRecord>? committedSteps)
    {
        if (committedSteps is null || committedSteps.Count == 0)
        {
            return [];
        }

        var admissions = new List<(int StepIndex, CastAdmissionDelta Admission)>();
        foreach (var step in committedSteps)
        {
            if (step.Status != DramaStepStatus.Committed || step.Kind != DramaStepKind.CastAdmission)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(step.DeltasJson))
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"Committed CastAdmission step {step.StepIndex} has no DeltasJson (DRAMA-JRN-001).");
            }

            var delta = DramaJournalDelta.Parse(step.DeltasJson, step.StepIndex);
            if (delta.CastAdmission is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"Committed CastAdmission step {step.StepIndex} has no castAdmission payload in DeltasJson (DRAMA-JRN-001).");
            }

            admissions.Add((step.StepIndex, delta.CastAdmission));
        }

        return admissions;
    }

    public Task<DramaStepCatalog> LoadAsync(
        DramaSessionRecord session,
        SessionSettings settings,
        CancellationToken cancellationToken = default)
        => LoadAsync(session, settings, committedSteps: null, targetStepIndex: null, cancellationToken);

    /// <summary>
    /// D-527 Phase 6 Slice 6C (I-68): loads the pinned catalog slice for <paramref name="targetStepIndex"/>, folding
    /// committed <see cref="DramaStepKind.CastAdmission"/> steps with <c>StepIndex &lt;= targetStepIndex</c> through
    /// <see cref="DramaStepPlanner.EffectiveSetupAt"/> so step-0 <c>ResolvedSetupJson</c> stays immutable, steps
    /// <c>&gt;= m</c> see the expanded cast, and historical inspection/replay at steps <c>&lt; m</c> sees the original
    /// cast.
    /// </summary>
    public async Task<DramaStepCatalog> LoadAsync(
        DramaSessionRecord session,
        SessionSettings settings,
        IReadOnlyList<DramaStepRecord>? committedSteps,
        int? targetStepIndex = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(settings);

        var scenarioId = session.ScenarioId;
        var pinned = ParsePinned(session);

        var engineEntries = await LoadScopedAsync(CatalogKinds.EngineSettings, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.EngineSettings, engineEntries.Values);
        var engine = ParseRequired<EngineSettings>(CatalogKinds.EngineSettings, EngineSettingsId, engineEntries);

        var baseSetup = await LoadScenarioSetupAsync(session, pinned, cancellationToken);
        var admissions = ExtractCastAdmissions(committedSteps);
        var effectiveStepIndex = ResolveEffectiveStepIndex(session, committedSteps, targetStepIndex);
        var setup = admissions.Count > 0
            ? DramaStepPlanner.EffectiveSetupAt(baseSetup, admissions, effectiveStepIndex)
            : baseSetup;

        var timeframeEntries = await LoadScopedAsync(CatalogKinds.TimeframeProfile, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.TimeframeProfile, timeframeEntries.Values);
        var timeframe = ParseRequired<TimeframeProfile>(CatalogKinds.TimeframeProfile, setup.TimeframeId, timeframeEntries);

        var styleEntries = await LoadScopedAsync(CatalogKinds.WritingStyle, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.WritingStyle, styleEntries.Values);
        var style = ParseRequired<WritingStyle>(CatalogKinds.WritingStyle, setup.WritingStyleId, styleEntries);

        var policyEntries = await LoadScopedAsync(CatalogKinds.VerifierPolicy, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.VerifierPolicy, policyEntries.Values);
        // GROK-PROSE-FIRST (2026-12-28): the session's verification profile is resolved through this ONE path. The
        // selection lives in the session settings (verificationProfileId); a session whose settings predate the field
        // deserializes to 'verifier.default' (the compatibility ruling), an empty selection fails by name, and a
        // selection that names no loaded catalog entry fails with the named DRAMA-CFG-001 diagnostic - never a
        // substituted policy. When the session pins VerifierPolicy entries, its profile must be one of them, so the
        // pinned version stays authoritative for the profile the session runs.
        var profileId = settings.VerificationProfileId;
        if (string.IsNullOrWhiteSpace(profileId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{session.SessionId}' SessionSettings field 'verificationProfileId' is required: every session "
                + "runs exactly one verification profile (Strict 'verifier.default' or Prose-first 'verifier.prose-first').");
        }

        if (pinned.TryGetValue(CatalogKinds.VerifierPolicy, out var pinnedPolicies)
            && pinnedPolicies.Count > 0
            && !pinnedPolicies.ContainsKey(profileId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Session '{session.SessionId}' pins {CatalogKinds.VerifierPolicy} entries but not its selected "
                + $"verification profile '{profileId}'; the profile must be pinned with the session so its version is "
                + "authoritative (re-pin is an explicit operator action).");
        }

        var policy = ParseRequired<VerifierPolicy>(CatalogKinds.VerifierPolicy, profileId, policyEntries);

        var storyletEntries = await LoadScopedAsync(CatalogKinds.Storylet, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.Storylet, storyletEntries.Values);

        var recognizerEntries = await LoadScopedAsync(CatalogKinds.ArcRecognizer, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.ArcRecognizer, recognizerEntries.Values);

        var factTypeEntries = await LoadScopedAsync(CatalogKinds.FactType, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.FactType, factTypeEntries.Values);
        var factTypes = ParseAll<FactType>(CatalogKinds.FactType, factTypeEntries);

        // D-621 R2-02: the required husbandWitness policy makes HusbandWitness emit `witness-response` on a public
        // surface beat. A pinned catalog that carries the engine settings must define that fact type; check it at
        // load with the same named fact-type diagnostic the commit would raise, not mid-step.
        if (engine.HusbandWitness is not null && !factTypes.ContainsKey("witness-response"))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Kind='{CatalogKinds.FactType}', EntryId='witness-response': the pinned catalog does not define the "
                + "fact type required by EngineSettings.husbandWitness (the plan-time husband witness).");
        }

        var driftEntries = await LoadScopedAsync(CatalogKinds.DriftRule, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.DriftRule, driftEntries.Values);

        // D-618 (A2-02): the reason definitions the commit evaluates after its facts land.
        var reasonEntries = await LoadScopedAsync(CatalogKinds.ReasonDefinition, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.ReasonDefinition, reasonEntries.Values);
        var reasonDefinitions = new List<ReasonDefinitionEntry>();
        foreach (var pair in ParseAll<ReasonDefinition>(CatalogKinds.ReasonDefinition, reasonEntries))
        {
            reasonDefinitions.Add(new ReasonDefinitionEntry(pair.Key, pair.Value));
        }

        var reasonDescriptions = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in reasonEntries)
        {
            reasonDescriptions[pair.Key] = pair.Value.Description;
        }

        // D-619: the writer-facing origin map. The shared scene writer gets the present cast's seeded dyad origins as
        // the entry title plus the authored public note; the technical description is never shown to the writer.
        var originEntries = await LoadScopedAsync(CatalogKinds.OriginType, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.OriginType, originEntries.Values);
        var originWriterNotes = new SortedDictionary<string, OriginWriterNote>(StringComparer.Ordinal);
        foreach (var entry in originEntries.Values)
        {
            var origin = Parse<OriginType>(CatalogKinds.OriginType, entry);
            originWriterNotes[entry.EntryId] = new OriginWriterNote(
                entry.EntryId,
                entry.Title ?? string.Empty,
                origin.WriterNote);
        }

        var tendencyEntries = await LoadScopedAsync(CatalogKinds.TendencyBundle, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.TendencyBundle, tendencyEntries.Values);

        // BOUNDARY-PROSE (2026-11-22): a character-scoped rule is stored under its own character scope, so the two
        // custom scopes the setup's cast can name (agent id and character definition id) are loaded beside Global and
        // Scenario. A rule for a character not in this scenario is never loaded, and BoundaryRuleApplicability decides
        // the rest; nothing is applied just because it sits in the catalog.
        var characterScopes = new List<string>();
        foreach (var member in setup.Cast)
        {
            characterScopes.Add("Character:" + member.AgentId);
            characterScopes.Add("Character:" + member.CharacterDefinitionId);
        }

        var boundaryEntries = await LoadScopedAsync(
            CatalogKinds.BoundaryRule,
            scenarioId,
            cancellationToken,
            characterScopes);
        RequirePinned(pinned, CatalogKinds.BoundaryRule, boundaryEntries.Values);
        // The set of rules in force. BOUNDARY-PROSE (2026-11-22): a GLOBAL rule always applies - it is the operator's
        // standing limit and a scenario cannot remove it by declaring a shorter boundaryRuleIds list. The measured
        // session 196885ea declared none, so the global no-same-sex rule never reached the writer's contract and a
        // closing paragraph staged a kiss between two men. Scoped rules apply when their scope matches this scenario /
        // this cast. The scenario's own boundaryRuleIds is therefore ADDITIVE documentation/pinning, not a filter.
        var boundaryRules = new SortedDictionary<string, BoundaryRule>(StringComparer.Ordinal);
        foreach (var pair in ParseAll<BoundaryRule>(CatalogKinds.BoundaryRule, boundaryEntries))
        {
            if (BoundaryRuleApplicability.Applies(pair.Value, scenarioId, setup.Cast))
            {
                boundaryRules[pair.Key] = pair.Value;
            }
        }

        var rungEntries = await LoadScopedAsync(CatalogKinds.IntensityRung, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.IntensityRung, rungEntries.Values);

        var tempoEntries = await LoadScopedAsync(CatalogKinds.TempoBounds, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.TempoBounds, tempoEntries.Values);

        // S2 (SCENE-FRAMING DESIGN E.1(c)): the pacing table. It is a Global kind with no storylet, exactly like TempoBounds,
        // and it is REQUIRED: the brief has no code fallback for a beat budget.
        var pacingEntries = await LoadScopedAsync(CatalogKinds.PacingBudget, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.PacingBudget, pacingEntries.Values);
        var pacingMap = BuildPacingBudgets(pacingEntries);
        foreach (var granularity in new[] { DramaGranularity.Collapse, DramaGranularity.Normal, DramaGranularity.PlayOut })
        {
            var pacingId = DramaStepCatalog.PacingBudgetId(granularity);
            if (!pacingMap.ContainsKey(pacingId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Required catalog entry is missing: Kind='{CatalogKinds.PacingBudget}', EntryId='{pacingId}'. Every "
                    + "granularity role needs its authored budget (SCENE-FRAMING DESIGN E.1(c)).");
            }
        }

        // D-142 (spec v2 §1/§7): the scene-kind table. A Global kind with no storylet, exactly like the pacing table, and
        // REQUIRED: all four kinds must be authored, because the per-beat derivation has no code fallback for any of them.
        var situationEntries = await LoadScopedAsync(CatalogKinds.ActSituation, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.ActSituation, situationEntries.Values);
        // From fails fast on a missing kind (and on an entry whose id and payload kind disagree), so the table is total.
        var situationTable = ActSituationTable.From(BuildActSituations(situationEntries));

        // D-379/D-379B: the budget authority for the stable encounter frame. Like every other engine table, it is pinned
        // and required: the per-kind packets must all be authored, and each packet's one persisted selector names its
        // kind's cell. There is no code default when a packet or cell is missing.
        var budgetPolicyEntries = await LoadScopedAsync(CatalogKinds.ActBudgetPolicy, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.ActBudgetPolicy, budgetPolicyEntries.Values);
        RequirePinnedKind(pinned, CatalogKinds.ActBudgetPolicy);
        var budgetPacketEntries = await LoadScopedAsync(CatalogKinds.ActBudgetPolicyPacket, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.ActBudgetPolicyPacket, budgetPacketEntries.Values);
        RequirePinnedKind(pinned, CatalogKinds.ActBudgetPolicyPacket);
        var budgetPolicyTable = ActBudgetPolicyTable.From(
            BuildActBudgetPolicies(budgetPolicyEntries),
            BuildActBudgetPolicyPackets(budgetPacketEntries));
        var encounterPolicyEntries = await LoadScopedAsync(CatalogKinds.EncounterPolicy, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.EncounterPolicy, encounterPolicyEntries.Values);
        RequirePinnedKind(pinned, CatalogKinds.EncounterPolicy);
        var encounterPolicies = new EncounterPolicyResolver(
            ParseAll<EncounterPolicy>(CatalogKinds.EncounterPolicy, encounterPolicyEntries).Values.ToList(),
            engine.Encounter ?? throw new DramaConfigurationException("DRAMA-CFG-002",
                "EngineSettings.encounter.maxActBudget is required."));
        encounterPolicies.ValidateCoverage();
        foreach (var kind in new[] { ActSituationKind.Facade, ActSituationKind.Brief, ActSituationKind.Private, ActSituationKind.Open })
        {
            if (!budgetPacketEntries.ContainsKey(ActBudgetPolicyPacket.EntryIdOf(kind)))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Required catalog entry is missing: Kind='{CatalogKinds.ActBudgetPolicyPacket}', "
                    + $"EntryId='{ActBudgetPolicyPacket.EntryIdOf(kind)}'. Every scene kind needs its authored packet; "
                    + "the encounter frame has no budget default.");
            }
        }

        var characterEntries = await LoadScopedAsync(CatalogKinds.CharacterDefinition, scenarioId, cancellationToken);
        await EnsureReferencedEntriesLoadedAsync(
            CatalogKinds.CharacterDefinition,
            setup.Cast.Select(member => member.CharacterDefinitionId),
            characterEntries,
            cancellationToken);
        RequirePinned(pinned, CatalogKinds.CharacterDefinition, characterEntries.Values);

        // The prologue is DERIVED from the scenario's own step-0 setup and character definitions (ARCHITECTURE-V2
        // section 7): it is scheduled as step 1, never drawn, so its beat is derived from baseSetup (whose cast and
        // startPresence are 1:1 exact; mid-session admitted actors—including off-stage arrivals—enter after step 0).
        var characterDefinitions = ParseAll<CharacterDefinition>(CatalogKinds.CharacterDefinition, characterEntries);
        var prologue = PrologueBuilder.Build(baseSetup, characterDefinitions);

        // B-193 section 8.2: the preset descriptions the prompt needs, from the same pinned catalog the session runs on.
        // The selection itself lives in the genesis seed and is resolved per step by the orchestrator.
        var presetEntries = await LoadScopedAsync(CatalogKinds.CharacterPreset, scenarioId, cancellationToken);
        if (admissions.Count > 0)
        {
            var admittedPresetIds = new List<string>();
            foreach (var admission in admissions)
            {
                if (admission.StepIndex > effectiveStepIndex)
                {
                    continue;
                }

                foreach (var refs in admission.Admission.AddedPresetRefs.Values)
                {
                    admittedPresetIds.Add(refs.Personality);
                    admittedPresetIds.Add(refs.SexualSelf);
                    if (refs.Circumstance is { } circumstanceId)
                    {
                        admittedPresetIds.Add(circumstanceId);
                    }
                }
            }

            await EnsureReferencedEntriesLoadedAsync(
                CatalogKinds.CharacterPreset,
                admittedPresetIds,
                presetEntries,
                cancellationToken);
        }

        RequirePinned(pinned, CatalogKinds.CharacterPreset, presetEntries.Values);
        var presetDescriptions = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in presetEntries.Values)
        {
            presetDescriptions[entry.EntryId] = entry.Description;
        }

        // The pinned storylets' authored descriptions, by entry id: the same pinned rows the storylet list below is
        // parsed from, so the operator-facing panels read one source and a re-pin moves the descriptions with the ids.
        // The scheduled prologue is not a catalog entry; its own description is stated once beside the pins.
        var storyletDescriptions = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in storyletEntries.Values)
        {
            storyletDescriptions[entry.EntryId] = entry.Description;
        }

        storyletDescriptions[PrologueBuilder.StoryletId] = PrologueBuilder.Description;

        // The pinned storylets' authored titles, the same pinned rows' own names. The scheduled prologue is not a
        // catalog entry; its title is the scenario's authored opening title, and a setup without one leaves the
        // prologue's id alone.
        var storyletTitles = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in storyletEntries.Values)
        {
            if (!string.IsNullOrWhiteSpace(entry.Title))
            {
                storyletTitles[entry.EntryId] = entry.Title;
            }
        }

        if (!string.IsNullOrWhiteSpace(setup.OpeningTitle))
        {
            storyletTitles[PrologueBuilder.StoryletId] = setup.OpeningTitle.Trim();
        }

        var storyletList = new List<StoryletEntry>(BuildStorylets(storyletEntries)) { prologue.Storylet };
        var rungList = BuildRungs(rungEntries);
        var tempoMap = new SortedDictionary<string, TempoBounds>(StringComparer.Ordinal);
        foreach (var pair in BuildTempos(tempoEntries))
        {
            tempoMap[pair.Key] = pair.Value;
        }

        tempoMap[PrologueBuilder.TempoId] = PrologueBuilder.Tempo;
        var voices = BuildVoices(characterDefinitions);
        var privacy = BuildPrivacy(setup);

        foreach (var entry in storyletList)
        {
            if (!tempoMap.ContainsKey(entry.Payload.Tempo))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='{CatalogKinds.Storylet}', EntryId='{entry.Id}' field 'tempo': no pinned "
                    + $"'{CatalogKinds.TempoBounds}' entry '{entry.Payload.Tempo}'.");
            }
        }

        foreach (var boundaryId in setup.BoundaryRuleIds)
        {
            if (!boundaryEntries.ContainsKey(boundaryId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='{CatalogKinds.ScenarioSetup}', EntryId='{scenarioId}' field 'boundaryRuleIds': no pinned "
                    + $"'{CatalogKinds.BoundaryRule}' entry '{boundaryId}'.");
            }
        }

        if (engine.SnapshotEveryK < 1)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{CatalogKinds.EngineSettings}', EntryId='{EngineSettingsId}' field 'snapshotEveryK': "
                + $"{engine.SnapshotEveryK} must be at least 1.");
        }

        // FINISH-LOCATIONS IS THE FINISH (2026-11-30): the move catalog, parsed once per step from the pinned
        // vocabularies. Both lists are REQUIRED — the finish selector has no code fallback for a missing move list.
        var vocabularyEntries = await LoadScopedAsync(CatalogKinds.Vocabulary, scenarioId, cancellationToken);
        RequirePinned(pinned, CatalogKinds.Vocabulary, vocabularyEntries.Values);
        var vocabularies = ParseAll<Vocabulary>(CatalogKinds.Vocabulary, vocabularyEntries);
        var finishMoves = BuildFinishMoves(vocabularies, storyletList);
        var finishFacialTypes = BuildFinishFacialTypes(vocabularies, finishMoves.Count > 0);
        var finishControls = BuildRegister(vocabularies, "finish-control");
        var finishReceptivities = BuildRegister(vocabularies, "finish-receptivity");
        var dimensionBands = BuildDimensionBands(vocabularies);

        return new DramaStepCatalog(
            engine,
            setup,
            timeframe,
            style,
            policy,
            storyletList,
            BuildRecognizers(recognizerEntries),
            BuildFactTypes(factTypes),
            LoadBearingFactTypes(factTypes),
            BuildDriftRules(driftEntries),
            BuildTendencies(tendencyEntries),
            BuildBoundaryRules(boundaryRules),
            rungList,
            tempoMap,
            pacingMap,
            situationTable,
            budgetPolicyTable,
            finishMoves,
            finishFacialTypes,
            finishControls,
            finishReceptivities,
            dimensionBands,
            voices,
            presetDescriptions,
            storyletDescriptions,
            privacy,
            prologue,
            LocationMap.From(setup.Locations),
            CharacterDefinitions: characterDefinitions,
            StoryletTitles: storyletTitles,
            EncounterPolicies: encounterPolicies,
            PolicyProfileId: profileId,
            SettingsRevision: settings.SettingsRevision,
            Reasons: reasonDefinitions,
            ReasonDescriptions: reasonDescriptions,
            OriginWriterNotes: originWriterNotes);
    }

    private static int ResolveEffectiveStepIndex(
        DramaSessionRecord session,
        IReadOnlyList<DramaStepRecord>? committedSteps,
        int? targetStepIndex)
    {
        if (targetStepIndex is { } explicitStep)
        {
            return explicitStep;
        }

        if (session.HeadStepIndex >= 0)
        {
            return session.HeadStepIndex;
        }

        var maxStep = 0;
        if (committedSteps is not null)
        {
            foreach (var step in committedSteps)
            {
                if (step.StepIndex > maxStep)
                {
                    maxStep = step.StepIndex;
                }
            }
        }

        return maxStep;
    }

    private async Task EnsureReferencedEntriesLoadedAsync(
        string kind,
        IEnumerable<string> entryIds,
        SortedDictionary<string, DramaCatalogEntry> target,
        CancellationToken cancellationToken)
    {
        foreach (var entryId in entryIds)
        {
            if (string.IsNullOrWhiteSpace(entryId) || target.ContainsKey(entryId))
            {
                continue;
            }

            var current = await _store.GetCurrentAsync(kind, entryId, cancellationToken);
            if (current is null || current.Status != DramaCatalogStatus.Active)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Required catalog entry is missing or inactive: Kind='{kind}', EntryId='{entryId}'.");
            }

            target[current.EntryId] = current;
        }
    }

    private async Task<ScenarioSetup> LoadScenarioSetupAsync(
        DramaSessionRecord session,
        SortedDictionary<string, SortedDictionary<string, int>> pinned,
        CancellationToken cancellationToken)
    {
        // A projected session carries the locations it started with. The catalogue setup remains pinned for everything
        // else, but its locations are not authoritative for this session.
        if (!string.IsNullOrWhiteSpace(session.ResolvedSetupJson))
        {
            var resolved = JsonSerializer.Deserialize<ScenarioSetup>(session.ResolvedSetupJson, DramaJson.Options);
            if (resolved is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Session '{session.SessionId}' has an unreadable projected ScenarioSetup snapshot.");
            }

            return resolved;
        }

        var scenarioId = session.ScenarioId;
        var scope = "Scenario:" + scenarioId;
        var entries = await _store.QueryAsync(CatalogKinds.ScenarioSetup, scope, DramaCatalogStatus.Active, cancellationToken);
        RequirePinned(pinned, CatalogKinds.ScenarioSetup, entries);

        DramaCatalogEntry? found = null;
        foreach (var entry in entries)
        {
            if (!string.Equals(entry.Scope, scope, StringComparison.Ordinal))
            {
                continue;
            }

            if (found is not null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Scenario '{scenarioId}' has more than one active '{CatalogKinds.ScenarioSetup}' entry; exactly one is required.");
            }

            found = entry;
        }

        if (found is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Required catalog entry is missing: Kind='{CatalogKinds.ScenarioSetup}', Scope='{scope}'.");
        }

        return Parse<ScenarioSetup>(CatalogKinds.ScenarioSetup, found);
    }

    private async Task<SortedDictionary<string, DramaCatalogEntry>> LoadScopedAsync(
        string kind,
        string scenarioId,
        CancellationToken cancellationToken,
        IReadOnlyList<string>? extraScopes = null)
    {
        var result = new SortedDictionary<string, DramaCatalogEntry>(StringComparer.Ordinal);

        var global = await _store.QueryAsync(kind, GlobalScope, DramaCatalogStatus.Active, cancellationToken);
        foreach (var entry in global)
        {
            if (!result.ContainsKey(entry.EntryId))
            {
                result[entry.EntryId] = entry;
            }
        }

        var scenario = await _store.QueryAsync(kind, "Scenario:" + scenarioId, DramaCatalogStatus.Active, cancellationToken);
        foreach (var entry in scenario)
        {
            result[entry.EntryId] = entry;
        }

        if (extraScopes is not null)
        {
            foreach (var scope in extraScopes)
            {
                var extra = await _store.QueryAsync(kind, scope, DramaCatalogStatus.Active, cancellationToken);
                foreach (var entry in extra)
                {
                    result[entry.EntryId] = entry;
                }
            }
        }

        return result;
    }

    private static SortedDictionary<string, SortedDictionary<string, int>> ParsePinned(DramaSessionRecord session)
    {
        var pinned = JsonSerializer.Deserialize<SortedDictionary<string, SortedDictionary<string, int>>>(
            session.PinnedCatalogJson,
            DramaJson.Options);
        if (pinned is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{session.SessionId}' has no readable PinnedCatalogJson.");
        }

        return pinned;
    }

    private static void RequirePinned(
        SortedDictionary<string, SortedDictionary<string, int>> pinned,
        string kind,
        IEnumerable<DramaCatalogEntry> entries)
    {
        if (!pinned.TryGetValue(kind, out var versions))
        {
            return;
        }

        foreach (var entry in entries)
        {
            if (!versions.TryGetValue(entry.EntryId, out var version))
            {
                continue;
            }

            if (version != entry.Version)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Session pins {kind}/{entry.EntryId} at version {version}, but the active entry is version "
                    + $"{entry.Version}; a pinned catalog version is authoritative (re-pin is an explicit operator action).");
            }
        }
    }

    /// <summary>
    /// D-379 S1 pin correction: the policy cells and packets are the encounter frame's budget authority, so a real
    /// session must carry them. A session with a non-empty pin and no policy/packet kind is an incomplete pin and fails
    /// by name; a truly empty pin map is the existing no-pin test fixture (DramaStepHarness) and is left alone.
    /// </summary>
    private static void RequirePinnedKind(
        SortedDictionary<string, SortedDictionary<string, int>> pinned,
        string kind)
    {
        if (pinned.Count == 0 || pinned.ContainsKey(kind))
        {
            return;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Session pins no '{kind}' entries. The encounter frame's budget authority must be pinned with the session; "
            + "an active-catalog policy cannot replace a missing session pin (D-379 S1).");
    }

    private static T ParseRequired<T>(
        string kind,
        string entryId,
        SortedDictionary<string, DramaCatalogEntry> entries)
        where T : class
    {
        if (entries.TryGetValue(entryId, out var entry))
        {
            return Parse<T>(kind, entry);
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-001",
            $"Required catalog entry is missing: Kind='{kind}', EntryId='{entryId}'.");
    }

    private static T Parse<T>(string kind, DramaCatalogEntry entry)
        where T : class
    {
        var payload = PayloadSchemaValidator.Validate(kind, entry.EntryId, entry.PayloadJson);
        if (payload is T typed)
        {
            return typed;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='{kind}', EntryId='{entry.EntryId}': payload is not a {typeof(T).Name}.");
    }

    private static SortedDictionary<string, T> ParseAll<T>(
        string kind,
        SortedDictionary<string, DramaCatalogEntry> entries)
        where T : class
    {
        var parsed = new SortedDictionary<string, T>(StringComparer.Ordinal);
        foreach (var pair in entries)
        {
            parsed[pair.Key] = Parse<T>(kind, pair.Value);
        }

        return parsed;
    }

    private static IReadOnlyList<StoryletEntry> BuildStorylets(SortedDictionary<string, DramaCatalogEntry> entries)
    {
        var result = new List<StoryletEntry>(entries.Count);
        foreach (var entry in entries.Values)
        {
            result.Add(new StoryletEntry(
                entry.EntryId,
                entry.Version,
                Parse<Storylet>(CatalogKinds.Storylet, entry)));
        }

        return result;
    }

    private static IReadOnlyList<ArcRecognizerEntry> BuildRecognizers(SortedDictionary<string, DramaCatalogEntry> entries)
    {
        var result = new List<ArcRecognizerEntry>(entries.Count);
        foreach (var entry in entries.Values)
        {
            result.Add(new ArcRecognizerEntry(
                entry.EntryId,
                entry.Version,
                Parse<DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRecognizer>(CatalogKinds.ArcRecognizer, entry)));
        }

        return result;
    }

    private static IReadOnlyList<FactTypeEntry> BuildFactTypes(SortedDictionary<string, FactType> factTypes)
    {
        var result = new List<FactTypeEntry>(factTypes.Count);
        foreach (var pair in factTypes)
        {
            result.Add(new FactTypeEntry(pair.Key, pair.Value));
        }

        return result;
    }

    private static IReadOnlyList<FactTypeEntry> LoadBearingFactTypes(SortedDictionary<string, FactType> factTypes)
    {
        var result = new List<FactTypeEntry>();
        foreach (var pair in factTypes)
        {
            if (pair.Value.Category == FactCategory.LoadBearing)
            {
                result.Add(new FactTypeEntry(pair.Key, pair.Value));
            }
        }

        return result;
    }

    private static IReadOnlyList<DriftRuleEntry> BuildDriftRules(SortedDictionary<string, DramaCatalogEntry> entries)
    {
        var result = new List<DriftRuleEntry>(entries.Count);
        foreach (var entry in entries.Values)
        {
            result.Add(new DriftRuleEntry(entry.EntryId, Parse<DriftRule>(CatalogKinds.DriftRule, entry)));
        }

        return result;
    }

    private static IReadOnlyList<TendencyBundleEntry> BuildTendencies(SortedDictionary<string, DramaCatalogEntry> entries)
    {
        var result = new List<TendencyBundleEntry>(entries.Count);
        foreach (var entry in entries.Values)
        {
            result.Add(new TendencyBundleEntry(entry.EntryId, Parse<TendencyBundle>(CatalogKinds.TendencyBundle, entry)));
        }

        return result;
    }

    private static IReadOnlyList<BoundaryRuleEntry> BuildBoundaryRules(SortedDictionary<string, BoundaryRule> rules)
    {
        var result = new List<BoundaryRuleEntry>(rules.Count);
        foreach (var pair in rules)
        {
            result.Add(new BoundaryRuleEntry(pair.Key, pair.Value));
        }

        return result;
    }

    private static IReadOnlyList<IntensityRungEntry> BuildRungs(SortedDictionary<string, DramaCatalogEntry> entries)
    {
        var result = new List<IntensityRungEntry>(entries.Count);
        foreach (var entry in entries.Values)
        {
            var rung = Parse<IntensityRung>(CatalogKinds.IntensityRung, entry);
            result.Add(new IntensityRungEntry(rung.Rung, rung));
        }

        result.Sort((left, right) => left.Rung.CompareTo(right.Rung));
        return result;
    }

    private static IReadOnlyDictionary<string, TempoBounds> BuildTempos(SortedDictionary<string, DramaCatalogEntry> entries)
    {
        var result = new SortedDictionary<string, TempoBounds>(StringComparer.Ordinal);
        foreach (var entry in entries.Values)
        {
            result[entry.EntryId] = Parse<TempoBounds>(CatalogKinds.TempoBounds, entry);
        }

        return result;
    }

    private static IReadOnlyDictionary<string, PacingBudget> BuildPacingBudgets(
        SortedDictionary<string, DramaCatalogEntry> entries)
    {
        var result = new SortedDictionary<string, PacingBudget>(StringComparer.Ordinal);
        foreach (var entry in entries.Values)
        {
            result[entry.EntryId] = Parse<PacingBudget>(CatalogKinds.PacingBudget, entry);
        }

        return result;
    }

    /// <summary>D-379: the act-budget policy table, parsed once at load.</summary>
    private static IReadOnlyDictionary<string, ActBudgetPolicy> BuildActBudgetPolicies(
        SortedDictionary<string, DramaCatalogEntry> entries)
    {
        var result = new SortedDictionary<string, ActBudgetPolicy>(StringComparer.Ordinal);
        foreach (var entry in entries.Values)
        {
            result[entry.EntryId] = Parse<ActBudgetPolicy>(CatalogKinds.ActBudgetPolicy, entry);
        }

        return result;
    }

    /// <summary>D-379B: the per-kind policy packets, parsed once at load.</summary>
    private static IReadOnlyDictionary<string, ActBudgetPolicyPacket> BuildActBudgetPolicyPackets(
        SortedDictionary<string, DramaCatalogEntry> entries)
    {
        var result = new SortedDictionary<string, ActBudgetPolicyPacket>(StringComparer.Ordinal);
        foreach (var entry in entries.Values)
        {
            result[entry.EntryId] = Parse<ActBudgetPolicyPacket>(CatalogKinds.ActBudgetPolicyPacket, entry);
        }

        return result;
    }

    /// <summary>D-142: the scene-kind table, by entry id, parsed once at load.</summary>
    private static IReadOnlyDictionary<string, ActSituation> BuildActSituations(
        SortedDictionary<string, DramaCatalogEntry> entries)
    {
        var result = new SortedDictionary<string, ActSituation>(StringComparer.Ordinal);
        foreach (var entry in entries.Values)
        {
            result[entry.EntryId] = Parse<ActSituation>(CatalogKinds.ActSituation, entry);
        }

        return result;
    }

    /// <summary>
    /// THE FINISHING MOVES (2026-11-30): both authored lists, parsed. A missing list is <c>DRAMA-CFG-001</c> — the selector
    /// cannot offer an ending without it, and a code fallback would be exactly the drift that produced the per-act beats.
    /// </summary>
    /// <summary>
    /// FINISH-FACIAL MODEL (2026-12-03): the six authored facial states, keyed by state name. Required when the pack
    /// carries the ending renderer, exactly like the move lists: the finish contract composes this model and has no code
    /// fallback. A fixture with no renderer needs neither.
    /// </summary>
    private static IReadOnlyDictionary<string, string> BuildFinishFacialTypes(
        SortedDictionary<string, Vocabulary> vocabularies,
        bool required)
    {
        if (!vocabularies.TryGetValue("finish-facial", out var vocabulary))
        {
            if (required)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    "Required catalog entry is missing: Kind='Vocabulary', EntryId='finish-facial'. The finish contract "
                    + "composes the facial model; it has no code fallback.");
            }

            return new SortedDictionary<string, string>(StringComparer.Ordinal);
        }

        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in vocabulary.Entries)
        {
            result[entry.Key] = entry.Description;
        }

        return result;
    }

    /// <summary>
    /// D-220 (2026-12-07): a finish REGISTER vocabulary, keyed by the level the selector records (<c>Asks</c>/<c>Leads</c>/
    /// <c>Commands</c>, <c>Begging</c> … <c>Enduring</c>), to its authored description. Optional: a fixture pack without it
    /// renders no register clause rather than an invented one; when it IS present the finish contract composes the level's
    /// own words, so the page can only stage a register the pack authored.
    /// </summary>
    private static IReadOnlyDictionary<string, string> BuildRegister(
        SortedDictionary<string, Vocabulary> vocabularies,
        string vocabularyId)
    {
        if (!vocabularies.TryGetValue(vocabularyId, out var vocabulary))
        {
            return new SortedDictionary<string, string>(StringComparer.Ordinal);
        }

        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in vocabulary.Entries)
        {
            result[entry.Key] = entry.Description;
        }

        return result;
    }

    /// <summary>
    /// WRITER-FACING BAND LEXICON (D-169, 2026-12-04): the ten prose-driving dimensions' band words, parsed once at load.
    /// The vocabulary is optional only in the sense that a fixture pack without it renders no block; an entry that IS
    /// pinned must parse, so a malformed band line is <c>DRAMA-CFG-001</c> here, never a silent absence at render.
    /// </summary>
    private static IReadOnlyList<DimensionBandWord> BuildDimensionBands(
        SortedDictionary<string, Vocabulary> vocabularies)
    {
        if (!vocabularies.TryGetValue(DimensionBandLexicon.VocabularyId, out var vocabulary))
        {
            return [];
        }

        return DimensionBandLexicon.Parse(vocabulary);
    }

    private static IReadOnlyList<FinishMove> BuildFinishMoves(
        SortedDictionary<string, Vocabulary> vocabularies,
        IReadOnlyList<StoryletEntry> storylets)
    {
        // A pack that carries the ending renderer MUST carry the move catalog it renders. A fixture with no finish storylet
        // needs neither, and is the pre-move selector: the requirement is scoped to the pack that uses it, so no fallback
        // ever invents an ending.
        var hasRenderer = false;
        foreach (var storylet in storylets)
        {
            if (storylet.Payload.Tags.Contains("finish-renderer", StringComparer.Ordinal))
            {
                hasRenderer = true;
                break;
            }
        }

        if (!hasRenderer)
        {
            return [];
        }

        var moves = new List<FinishMove>();
        foreach (var listId in new[] { FinishVocabulary.HisListId, FinishVocabulary.HerListId })
        {
            if (!vocabularies.TryGetValue(listId, out var vocabulary))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Required catalog entry is missing: Kind='{CatalogKinds.Vocabulary}', EntryId='{listId}'. The finish "
                    + "selector reads the move catalog; it has no code fallback.");
            }

            moves.AddRange(FinishVocabulary.Parse(vocabulary));
        }

        return moves;
    }

    private static IReadOnlyDictionary<string, string> BuildVoices(SortedDictionary<string, CharacterDefinition> definitions)    {
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in definitions)
        {
            result[pair.Key] = pair.Value.Voice;
        }

        return result;
    }

    private static IReadOnlyDictionary<string, decimal> BuildPrivacy(ScenarioSetup setup)
    {
        var result = new SortedDictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var location in setup.Locations)
        {
            result[location.Id] = location.Privacy;
        }

        return result;
    }
}
