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
/// stat -> dimension map (B-193 section 3.1). Missing descriptions are synthesized deterministically here and refined by
/// the CP-1 L step. Deterministic: same rows -> byte-identical payload JSON.
/// </summary>
public static class EventTypeConverter
{
    // Legacy stat name -> Drama agent dimension (B-193 DESIGN-SPEC section 3.1). The semantic stat mappings' TargetStat
    // values are the five legacy stats plus the encounter Tension stat.
    private static readonly IReadOnlyDictionary<string, string> StatToDimension =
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

    private const OutcomeClass DefaultOutcome = OutcomeClass.Crossing;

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

    private sealed record EventMappingRow(string Id, string EventId, string Description);

    private sealed record StatMappingRow(string Id, string EventId, string TargetStat, string Direction, decimal Delta);

    private static async Task<SortedDictionary<string, List<EventMappingRow>>> LoadEventMappingsAsync(SqliteConnection connection, CancellationToken ct)
    {
        var byEvent = new SortedDictionary<string, List<EventMappingRow>>(StringComparer.Ordinal);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, EventId, Description FROM RPThemeSemanticEventMappings ORDER BY Id";
        await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            var row = new EventMappingRow(reader.GetString(0), reader.GetString(1), reader.GetString(2));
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
        var description = FirstDescription(eventId, eventRows);

        var effects = new List<string>();
        var seenEffects = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in statRows)
        {
            var effect = BuildEffect(eventId, row);
            if (seenEffects.Add(effect))
            {
                effects.Add(effect);
            }
        }

        var sources = new List<SourceItem>();
        foreach (var row in eventRows)
        {
            sources.Add(MigrationCommon.Legacy("RPThemeSemanticEventMappings", row.Id, eventId));
        }

        foreach (var row in statRows)
        {
            sources.Add(MigrationCommon.Legacy("RPThemeSemanticStatMappings", row.Id, $"{row.TargetStat} {row.Direction}"));
        }

        var outcome = OutcomeById.TryGetValue(eventId, out var classified) ? classified : DefaultOutcome;
        var category = TextureEventIds.Contains(eventId) ? FactCategory.Texture : FactCategory.LoadBearing;
        var payload = new FactType(
            category,
            outcome,
            [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true)],
            effects,
            [],
            false,
            description);

        return new ContentPackEntry(
            CatalogKinds.FactType,
            eventId,
            "Global",
            eventId,
            description,
            MigrationCommon.Source(sources.ToArray()),
            MigrationCommon.Serialize(payload));
    }

    private static string BuildEffect(string eventId, StatMappingRow row)
    {
        if (!StatToDimension.TryGetValue(row.TargetStat, out var dimension))
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"EventTypeConverter: RPThemeSemanticStatMappings#{row.Id} (event '{eventId}') targets unknown stat '{row.TargetStat}'.");
        }

        var sign = row.Direction switch
        {
            "increase" => 1m,
            "decrease" => -1m,
            _ => throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"EventTypeConverter: RPThemeSemanticStatMappings#{row.Id} (event '{eventId}') has unknown direction '{row.Direction}'."),
        };

        return $"add(agent(a).{dimension}, {MigrationCommon.FormatDecimal(sign * row.Delta)})";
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
