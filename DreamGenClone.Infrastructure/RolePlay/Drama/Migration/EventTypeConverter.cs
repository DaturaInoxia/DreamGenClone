using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-1 (D): migrates the 48 legacy semantic event types (the distinct <c>EventId</c> values of
/// <c>RPThemeSemanticEventMappings</c> / <c>RPThemeSemanticStatMappings</c>) into global <c>FactType</c> entries.
/// CONTENT-S2 section 3.2: the 48 ids are carried; stat deltas are mapped to dimension deltas through the
/// stat -> dimension map (B-193 section 3.1). The CP-1 L step refined the descriptions: <see
/// cref="KnowledgeFactTypeConverter.DescribeLegacyEvent"/> supplies the curated event text (the legacy
/// <c>Description</c> is a placeholder for many ids and vague for the rest), and that text is both the entry description
/// and the extraction hint. Deterministic: same rows -> byte-identical payload JSON.
/// </summary>
public static class EventTypeConverter
{
    // Legacy stat name -> Drama agent dimension (B-193 DESIGN-SPEC section 3.1). The semantic stat mappings' TargetStat
    // values are the five legacy stats plus the encounter Tension stat. Internal because the agenda propensity
    // derivation reads the SAME map: an event's propensity and the effects it commits must name one dimension set.
    internal static readonly IReadOnlyDictionary<string, string> StatToDimension =
        new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["Desire"] = "sex.libido",
            ["Restraint"] = "disposition.impulseControl",
            ["Dominance"] = "disposition.assertiveness",
            ["Loyalty"] = "disposition.conscience",
            ["SelfRespect"] = "disposition.selfRegard",
            ["Tension"] = "affect.tension",
        };

    // CONTENT-S2 section 3.2 gives no per-event outcome class for the 49 legacy event ids. The operator approved this
    // split on 2026-11-04: events that merely perceive or reveal go to Perception / Disclosure, a reaffirmation goes to
    // Commitment, and the intimacy / vocabulary events stay Crossing (the load-bearing class that drives stat deltas).
    // The design (ARCHITECTURE-V2 section 14) calls mood and minor actions texture, and these eight legacy
    // "vocabulary" events are not outcome events at all - they describe how the other man comes across, so prose
    // mentions them in almost every beat. Everything else keeps its declared outcome class and stays load-bearing.
    private static readonly HashSet<string> TextureEventIds = new(StringComparer.Ordinal)
    {
        "otherman-charmer", "otherman-competent", "otherman-confidante", "otherman-dominant",
        "otherman-mysterious", "otherman-protector", "otherman-situational", "otherman-tease",
        "tension-spike", "focus-shift", "turn-taking", "deep-regret", "guilt-suppressed",

        // An intimacy detail, which section 14 lists as texture. A hand on a shoulder is not an escalation; the ladder
        // owns those, through intimacy-step and forbidden-touch.
        "consensual-contact",
    };
    private static readonly IReadOnlyDictionary<string, OutcomeClass> OutcomeById =
        new SortedDictionary<string, OutcomeClass>(StringComparer.Ordinal)
        {
            // Perception: a cue noticed, a near miss, being watched (the fact is an observation, not an act).
            ["near-discovery"] = OutcomeClass.Perception,
            ["husband-attentive"] = OutcomeClass.Perception,
            ["husband-arousal"] = OutcomeClass.Perception,
            ["husband-neglect-felt"] = OutcomeClass.Perception,
            ["exclusion-felt"] = OutcomeClass.Perception,
            ["secret-voyeur-watch"] = OutcomeClass.Perception,

            // Disclosure: the speaker reveals something (a lie, a cover story, a stated desire).
            ["lying-to-husband"] = OutcomeClass.Disclosure,
            ["excuse-cover"] = OutcomeClass.Disclosure,
            ["desire-spoken"] = OutcomeClass.Disclosure,
            ["wife-desire-other"] = OutcomeClass.Disclosure,
            ["wife-desire-others"] = OutcomeClass.Disclosure,

            // Commitment: a reaffirmed bond or a recovering self (checked as a commitment, not a crossing).
            ["loyalty-reaffirmed"] = OutcomeClass.Commitment,
            ["self-reclamation"] = OutcomeClass.Commitment,
            ["guilt-recommitment"] = OutcomeClass.Commitment,
        };

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10): the observability of every legacy semantic event this converter
    /// emits. The rule is whether prose can <b>show</b> the fact. The migrated vocabulary is theme text a keyword scorer
    /// once produced, and a model reading prose can only guess at a mood, so the interpretive half must not be able to
    /// reject a step as a prose-originated load-bearing fact.
    /// <para>
    /// Explicit and total: there is no default. <see cref="Observability"/> throws <c>DRAMA-SEED-001</c> for an event id
    /// this table does not classify, so a legacy event cannot enter the pack without deciding what kind of claim it is.
    /// </para>
    /// </summary>
    private static readonly IReadOnlyDictionary<string, FactObservability> ObservabilityById =
        new SortedDictionary<string, FactObservability>(StringComparer.Ordinal)
        {
            // Crossing: physical acts a scene depicts.
            ["forbidden-touch"] = FactObservability.Observable,
            ["betrayal-committed"] = FactObservability.Observable,
            ["boundary-asserted"] = FactObservability.Observable,
            ["choosing-husband"] = FactObservability.Observable,
            ["cock-reveal"] = FactObservability.Observable,
            ["cum-on-face"] = FactObservability.Observable,
            ["dual-stimulation"] = FactObservability.Observable,
            ["encounter-completed"] = FactObservability.Observable,
            ["mutual-engagement"] = FactObservability.Observable,
            ["orgasm"] = FactObservability.Observable,
            ["shared-pleasure"] = FactObservability.Observable,
            ["sexual-release"] = FactObservability.Observable,
            ["wet-pussy"] = FactObservability.Observable,
            ["wife-orgasm"] = FactObservability.Observable,
            ["seduction-push"] = FactObservability.Observable,

            // Crossing: readings of an intimate moment rather than a discrete act - the act is already an intimacy-step
            // or a forbidden-touch; what these name is consent, degradation, surrender, or a displaced feeling.
            ["consensual-corruption"] = FactObservability.Interpretive,
            ["degraded"] = FactObservability.Interpretive,
            ["emotional-surrender"] = FactObservability.Interpretive,
            ["emotional-transference"] = FactObservability.Interpretive,
            ["no-exclusion"] = FactObservability.Interpretive,
            ["resistance-breaks"] = FactObservability.Interpretive,

            // Commitment: a declared or decisive act is shown; reclaiming agency is mostly an inner change.
            ["loyalty-reaffirmed"] = FactObservability.Observable,
            ["guilt-recommitment"] = FactObservability.Observable,
            ["self-reclamation"] = FactObservability.Interpretive,

            // Disclosure: a speech act the prose shows (a stated desire, a false cover story, a direct lie) versus a
            // desire the model infers from behaviour.
            ["desire-spoken"] = FactObservability.Observable,
            ["lying-to-husband"] = FactObservability.Observable,
            ["excuse-cover"] = FactObservability.Observable,
            ["wife-desire-other"] = FactObservability.Interpretive,
            ["wife-desire-others"] = FactObservability.Interpretive,

            // Perception: a shown exclusion act, a near miss, a secret watch are events; attentiveness, neglect, arousal
            // and being left out are readings of the scene.
            ["exclusion-felt"] = FactObservability.Observable,
            ["near-discovery"] = FactObservability.Observable,
            ["secret-voyeur-watch"] = FactObservability.Observable,
            ["husband-attentive"] = FactObservability.Interpretive,
            ["husband-neglect-felt"] = FactObservability.Interpretive,
            ["husband-arousal"] = FactObservability.Interpretive,

            // Texture (async, S3). One physical texture detail is shown; the vocabulary and mood events describe how the
            // other man comes across, which is exactly the reading a model can only guess at.
            ["consensual-contact"] = FactObservability.Observable,
            ["deep-regret"] = FactObservability.Interpretive,
            ["focus-shift"] = FactObservability.Interpretive,
            ["guilt-suppressed"] = FactObservability.Interpretive,
            ["otherman-charmer"] = FactObservability.Interpretive,
            ["otherman-competent"] = FactObservability.Interpretive,
            ["otherman-confidante"] = FactObservability.Interpretive,
            ["otherman-dominant"] = FactObservability.Interpretive,
            ["otherman-mysterious"] = FactObservability.Interpretive,
            ["otherman-protector"] = FactObservability.Interpretive,
            ["otherman-situational"] = FactObservability.Interpretive,
            ["otherman-tease"] = FactObservability.Interpretive,
            ["tension-spike"] = FactObservability.Interpretive,
            ["turn-taking"] = FactObservability.Interpretive,
        };

    /// <summary>
    /// The declared observability of one legacy semantic event. An event this converter emits without a classification
    /// fails the conversion by name: the pack may not ship a claim whose kind (event or reading) the engine has not
    /// decided. Internal so a test can prove that failure without seeding a migration database.
    /// </summary>
    internal static FactObservability RequireObservability(string eventId)
    {
        if (ObservabilityById.TryGetValue(eventId, out var observability))
        {
            return observability;
        }

        throw new DramaConfigurationException(
            "DRAMA-SEED-001",
            $"EventTypeConverter: FactType '{eventId}' has no observability classification. Declare whether it names an "
            + "event prose can show (Observable) or a reading of a scene (Interpretive) - ARCHITECTURE-V2 section 14, "
            + "amended 2026-11-10.");
    }

    private const OutcomeClass DefaultOutcome = OutcomeClass.Crossing;

    /// <summary>
    /// GENESIS-PROPOSABLE (2026-11-24): the legacy semantic events that describe a character's HISTORY rather than a
    /// moment of the scene. Genesis may propose only these (the rest of the 48 stay false). The list was taken from what
    /// genesis actually proposed across the 112 recorded genesis calls in the dev database, keeping the standing facts and
    /// dropping the in-scene events and readings:
    /// <list type="bullet">
    /// <item>the EIGHT seduction archetypes (<c>otherman-*</c>) — how the other man comes across, the largest part of what
    /// genesis already proposes;</item>
    /// <item>the marriage's standing temperature (<c>husband-neglect-felt</c>, <c>husband-attentive</c>);</item>
    /// <item>her standing desire for another man (<c>wife-desire-other</c>, <c>wife-desire-others</c>);</item>
    /// <item>the two social history details genesis proposed (<c>danced</c>, <c>drink-taken</c>).</item>
    /// </list>
    /// DELIBERATELY FALSE: <c>lovers-before</c> (the engine writes it from the dyad's history), <c>theme-window</c>,
    /// <c>theme-ignited</c>, <c>prologue-aspect</c>, <c>arrived</c>, <c>noticed</c>, <c>suspected</c>,
    /// <c>hides-knows</c>, <c>intimacy-attempt</c>, <c>tension-spike</c>, <c>secret-voyeur-watch</c>,
    /// <c>loyalty-reaffirmed</c>, <c>guilt-recommitment</c>, <c>guilt-suppressed</c>, <c>boundary-asserted</c>,
    /// <c>desire-spoken</c> and <c>lying-to-husband</c>: those are engine bookkeeping or in-scene acts the extraction model
    /// or a storylet writes, never something a character asserts about the past.
    /// </summary>
    private static readonly HashSet<string> GenesisProposableEventIds = new(StringComparer.Ordinal)
    {
        "otherman-charmer", "otherman-competent", "otherman-confidante", "otherman-dominant",
        "otherman-mysterious", "otherman-protector", "otherman-situational", "otherman-tease",
        "husband-neglect-felt", "husband-attentive",
        "wife-desire-other", "wife-desire-others",
        "danced", "drink-taken",
    };

    /// <summary>
    /// Content a generated <c>FactType</c> carries BEYOND its legacy stat mapping. The crossover fix: a charged moment
    /// (<c>tension-spike</c>) must leave a mark on the two dimensions that actually gate willingness - the line she has
    /// drawn (<c>disposition.boundaryFirmness</c>) and the cost of crossing it (<c>disposition.conscience</c>) - not only
    /// on impulse control, self-regard and tension. The legacy mapping never wrote those two dimensions, and inventing a
    /// mapping row would also change the derived propensity (the derivation is a separate open decision), so they are
    /// curated here, at a few tenths per event: small enough to be a mark rather than the crossing itself, and the same
    /// order as the drift that carries them (-1/h and -0.5/h).
    /// <para>
    /// The value is deliberately NOT a dimension the legacy map names for this event: it must not silently become a term
    /// of a derived propensity the derivation already owns.
    /// </para>
    /// </summary>
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> CuratedEffects =
        new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            ["tension-spike"] =
            [
                "add(agent(a).disposition.boundaryFirmness, -0.4)",
                "add(agent(a).disposition.conscience, -0.25)",
            ],
            // D-304 (2026-12-11): the near miss is HER risk. The legacy rows moved the finder's self-regard and desire;
            // the one nearly caught pays - and the near miss is a thrill, not only a scare.
            ["near-discovery"] =
            [
                "add(agent(b).disposition.selfRegard, -2)",
                "add(agent(b).disposition.conscience, -1)",
                "add(agent(b).sex.libido, 1)",
                "add(agent(b).affect.thrill, 2)",
            ],
        };

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);

        var eventMappings = await LoadEventMappingsAsync(connection, ct).ConfigureAwait(false);
        var statMappings = await LoadStatMappingsAsync(connection, ct).ConfigureAwait(false);

        var eventIds = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var eventId in eventMappings.Keys)
        {
            eventIds.Add(eventId);
        }

        foreach (var eventId in statMappings.Keys)
        {
            eventIds.Add(eventId);
        }

        var entries = new List<ContentPackEntry>(eventIds.Count);
        foreach (var eventId in eventIds)
        {
            entries.Add(ConvertEvent(
                eventId,
                eventMappings.TryGetValue(eventId, out var eventRows) ? eventRows : [],
                statMappings.TryGetValue(eventId, out var statRows) ? statRows : []));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    // Every column except Id and ThemeId is carried so two theme rows can be compared on what they contribute. Id and
    // ThemeId are identity, not content: the converter merges all themes into one global fact type.
    private sealed record EventMappingRow(
        string Id,
        string EventId,
        string Direction,
        decimal Delta,
        decimal ConfidenceMin,
        decimal ConfidenceMax,
        string ReasonCode,
        string AttributionKey,
        int SortOrder,
        string Description);

    /// <summary>The columns of one event-mapping row that reach the generated entry. Equality is the merge key.</summary>
    private readonly record struct MappingContribution(
        string Direction,
        decimal Delta,
        decimal ConfidenceMin,
        decimal ConfidenceMax,
        string ReasonCode,
        string AttributionKey,
        int SortOrder,
        string Description);

    private sealed record StatMappingRow(string Id, string EventId, string TargetStat, string Direction, decimal Delta);

    private static async Task<SortedDictionary<string, List<EventMappingRow>>> LoadEventMappingsAsync(SqliteConnection connection, CancellationToken ct)
    {
        var byEvent = new SortedDictionary<string, List<EventMappingRow>>(StringComparer.Ordinal);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, EventId, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey, SortOrder, Description FROM RPThemeSemanticEventMappings ORDER BY Id";
        await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            var row = new EventMappingRow(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                (decimal)reader.GetDouble(3),
                (decimal)reader.GetDouble(4),
                (decimal)reader.GetDouble(5),
                reader.GetString(6),
                reader.GetString(7),
                reader.GetInt32(8),
                reader.GetString(9));
            if (!byEvent.TryGetValue(row.EventId, out var list))
            {
                list = [];
                byEvent[row.EventId] = list;
            }

            list.Add(row);
        }

        return byEvent;
    }

    private static async Task<SortedDictionary<string, List<StatMappingRow>>> LoadStatMappingsAsync(SqliteConnection connection, CancellationToken ct)
    {
        var byEvent = new SortedDictionary<string, List<StatMappingRow>>(StringComparer.Ordinal);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, EventId, TargetStat, Direction, Delta FROM RPThemeSemanticStatMappings ORDER BY Id";
        await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            var row = new StatMappingRow(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                (decimal)reader.GetDouble(4));
            if (!byEvent.TryGetValue(row.EventId, out var list))
            {
                list = [];
                byEvent[row.EventId] = list;
            }

            list.Add(row);
        }

        return byEvent;
    }

    private static ContentPackEntry ConvertEvent(
        string eventId,
        IReadOnlyList<EventMappingRow> eventRows,
        IReadOnlyList<StatMappingRow> statRows)
    {
        var description = KnowledgeFactTypeConverter.DescribeLegacyEvent(
            eventId,
            FirstDescription(eventId, eventRows));

        var effects = BuildEffects(eventId, statRows);
        if (CuratedEffects.TryGetValue(eventId, out var curated))
        {
            effects.AddRange(curated);
        }

        var sources = new List<SourceItem>();
        foreach (var group in GroupByContribution(eventRows))
        {
            sources.Add(MigrationCommon.LegacyGroup(
                "RPThemeSemanticEventMappings",
                group.Select(row => row.Id).ToArray(),
                eventId));
        }

        foreach (var row in statRows)
        {
            sources.Add(MigrationCommon.Legacy("RPThemeSemanticStatMappings", row.Id, $"{row.TargetStat} {row.Direction}"));
        }

        var outcome = OutcomeById.TryGetValue(eventId, out var classified) ? classified : DefaultOutcome;
        var category = TextureEventIds.Contains(eventId) ? FactCategory.Texture : FactCategory.LoadBearing;
        var args = new List<FactArg>
        {
            new("a", FactArgType.Agent, true),
            new("b", FactArgType.Agent, true),
        };

        // S4 (SCENE-FRAMING DESIGN D.2): `near-discovery` gains the optional evidence argument. Before it, "he heard them
        // and did not see them" and "he saw them and they did not notice" were the same fact, the extraction hint could not
        // distinguish heard from seen, and the writer could not be told to write a sound risk rather than a sight risk.
        // The evidence is also what decides whether the near miss CLOSES the scene: `saw` does, every other key (and no
        // key) only raises the risk (SceneBoundary, S4's path (vi)/(vii) rule).
        if (string.Equals(eventId, "near-discovery", StringComparison.Ordinal))
        {
            args.Add(new FactArg(DreamGenClone.Domain.RolePlay.Drama.Journal.EvidenceScale.HowArgument, FactArgType.Text, false));
            // D-304 (2026-12-11): `what` names what he almost saw; the near-catch writes the act's words.
            args.Add(new FactArg("what", FactArgType.Text, true));
        }

        // S4: a near miss forms a SUSPICION, not a discovery. Before this influence the fact moved self-regard and desire
        // and formed no belief at all, so "he almost caught them" left the husband exactly as ignorant as before. The
        // proposition is `suspected`, and its confidence is scored from this fact's own `how` evidence at commit
        // (EvidenceScale), so a sound is weaker evidence than a sighting.
        var influence = new List<FactInfluence>();
        if (string.Equals(eventId, "near-discovery", StringComparison.Ordinal))
        {
            influence.Add(new FactInfluence(
                "a",
                ["believe(perceiver, fact('suspected', {a: a, b: b}), value: true, confidence: 0.55, level: 1, pretence: '')"]));
        }

        var payload = new FactType(
            category,
            RequireObservability(eventId),
            outcome,
            args,
            effects,
            influence,
            false,
            description,
            GenesisProposable: GenesisProposableEventIds.Contains(eventId));

        return new ContentPackEntry(
            CatalogKinds.FactType,
            eventId,
            "Global",
            eventId,
            description,
            MigrationCommon.Source(sources.ToArray()),
            MigrationCommon.Serialize(payload));
    }

    /// <summary>
    /// One provenance line per distinct contribution, not one per row. <c>RPThemeSemanticEventMappings</c> is keyed by
    /// THEME, so one semantic event carries a separate row for every theme that maps it, and many themes happen to tune
    /// the same event identically. Such rows differ only in <c>Id</c> and <c>ThemeId</c>, which are identity rather than
    /// content: neither reaches the generated entry, because the description comes from the first non-empty
    /// <c>Description</c> and the effects come from <c>RPThemeSemanticStatMappings</c>. Emitting one line per row produced
    /// N duplicate-looking <c>## Source</c> lines for one global fact type. The rule is:
    /// <list type="bullet">
    /// <item>two rows for one event merge into ONE line when every content column matches (direction, delta, confidence
    /// bounds, reason code, attribution key, sort order, description);</item>
    /// <item>the line names every merged row id, in the loader's deterministic <c>ORDER BY Id</c> order, so a merged
    /// line never drops provenance;</item>
    /// <item>rows that differ in any content column keep their own line — a real difference is never hidden by a merge,
    /// even where the current payload happens not to read that column.</item>
    /// </list>
    /// </summary>
    private static List<List<EventMappingRow>> GroupByContribution(IReadOnlyList<EventMappingRow> eventRows)
    {
        var groups = new List<List<EventMappingRow>>();
        var indexByKey = new Dictionary<MappingContribution, int>();
        foreach (var row in eventRows)
        {
            var key = new MappingContribution(
                row.Direction,
                row.Delta,
                row.ConfidenceMin,
                row.ConfidenceMax,
                row.ReasonCode,
                row.AttributionKey,
                row.SortOrder,
                row.Description);
            if (!indexByKey.TryGetValue(key, out var index))
            {
                index = groups.Count;
                indexByKey[key] = index;
                groups.Add([]);
            }

            groups[index].Add(row);
        }

        return groups;
    }

    /// <summary>
    /// One effect per dimension, not one per legacy row. <c>RPThemeSemanticStatMappings</c> is keyed by THEME
    /// (<c>ThemeId</c>), so one semantic event carries a separate row for every theme that maps it; the old code deduped
    /// effects by their exact string, which collapsed identical rows but kept each DISTINCT delta as its own additive
    /// effect. The result was not a stronger effect but a summed one: <c>forbidden-touch</c> emitted libido +1, +2 and +3
    /// (+6 in total) and <c>cum-on-face</c> emitted self-regard -8 and -2 (-10) because different themes had tuned the
    /// same mapping differently. The conversion's job is to merge those themes into one global fact type, so a dimension
    /// contributes exactly one effect: the modal legacy delta across the rows (ties resolve to the smaller magnitude,
    /// because one classification must not dominate a character's arc). The dimensions keep their first-appearance order,
    /// which is the <c>ORDER BY Id</c> of the source rows, so the output stays deterministic.
    /// </summary>
    private static List<string> BuildEffects(string eventId, IReadOnlyList<StatMappingRow> statRows)
    {
        var order = new List<string>();
        var byDimension = new Dictionary<string, List<(int Sign, decimal Magnitude, string RowId)>>(StringComparer.Ordinal);
        foreach (var row in statRows)
        {
            if (!StatToDimension.TryGetValue(row.TargetStat, out var dimension))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"EventTypeConverter: RPThemeSemanticStatMappings#{row.Id} (event '{eventId}') targets unknown stat '{row.TargetStat}'.");
            }

            var sign = row.Direction switch
            {
                "increase" => 1,
                "decrease" => -1,
                _ => throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"EventTypeConverter: RPThemeSemanticStatMappings#{row.Id} (event '{eventId}') has unknown direction '{row.Direction}'."),
            };

            if (!byDimension.TryGetValue(dimension, out var group))
            {
                group = [];
                byDimension[dimension] = group;
                order.Add(dimension);
            }

            group.Add((sign, Math.Abs(row.Delta), row.Id));
        }

        var effects = new List<string>(order.Count);
        foreach (var dimension in order)
        {
            var group = byDimension[dimension];
            if (group.Exists(row => row.Sign != group[0].Sign))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"EventTypeConverter: event '{eventId}' maps '{dimension}' in both directions "
                    + $"({string.Join(", ", group.ConvertAll(row => $"#{row.RowId} {row.Sign}"))}); a fact type cannot both "
                    + "raise and lower one dimension.");
            }

            // The modal legacy delta; a tie goes to the smaller magnitude so no single mapping over-moves the dimension.
            var magnitude = group
                .GroupBy(row => row.Magnitude)
                .OrderByDescending(magnitudeGroup => magnitudeGroup.Count())
                .ThenBy(magnitudeGroup => magnitudeGroup.Key)
                .First()
                .Key;

            effects.Add($"add(agent(a).{dimension}, {MigrationCommon.FormatDecimal(group[0].Sign * magnitude)})");
        }

        return effects;
    }

    private static string FirstDescription(string eventId, IReadOnlyList<EventMappingRow> rows)
    {
        foreach (var row in rows)
        {
            if (!string.IsNullOrWhiteSpace(row.Description))
            {
                return row.Description;
            }
        }

        return $"Legacy semantic event '{eventId}'.";
    }
}
