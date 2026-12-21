using DreamGenClone.Domain.RolePlay.Drama;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// Derives a check propensity for every legacy semantic event from the semantic stat mappings themselves, so the agenda
/// family's CEL is generated from the converted data rather than authored beat by beat.
/// <para>
/// The derivation is mechanical. <c>RPThemeSemanticStatMappings</c> records, for one semantic event, which legacy stat
/// its delta moves and in which direction. <see cref="EventTypeConverter.StatToDimension"/> maps that stat to one Drama
/// agent dimension, so an event names a set of dimensions and the legacy sign of each delta. The dimensions an event
/// moves are the dimensions that predict it: an event that raises Desire is likelier for a character high in
/// <c>sex.libido</c>, and an event that lowers Restraint is likelier for a character low in
/// <c>disposition.impulseControl</c>. The sign is kept exactly as the mapping row records it - nothing is tuned.
/// </para>
/// <para>
/// The one normalisation, stated once:
/// <code>
/// q(d) = d / 100                                  (every dimension is 0-100; q is 0-1)
/// t(d) = sign(d) &gt; 0 ? q(d) : 1 - q(d)           (legacy sign: a decreased dimension predicts at 1 - q)
/// P(e) = clamp((sum over d in e of t(d)) / n(e), 0, 1)
/// </code>
/// The base offset is 0, the scale is 1/n(e), and n(e) is the number of dimensions the event moves - all three are read
/// off the mapping rows, not chosen. Every term is in [0,1], so the mean is in [0,1] and a state with every referenced
/// dimension at 50 yields exactly 0.5 (the neutral prior falls out of the normalisation). The clamp is still emitted
/// because <c>CheckResolver</c> requires a propensity in [0,1]; it never changes a value the mean can produce.
/// </para>
/// <para>
/// Delta MAGNITUDES are deliberately not used. A magnitude is a theme's tuning of how far one effect moves a stat; the
/// sign is the part that says whether high or low state predicts the event. Weighting by magnitude would import that
/// tuning into the propensity, which is the hand-authored adjustment this derivation replaces.
/// </para>
/// </summary>
public static class AgendaPropensityDerivation
{
    /// <summary>One dimension an event moves, with the legacy sign of the delta (+1 increase, -1 decrease).</summary>
    public sealed record Term(string Dimension, int Sign);

    /// <summary>One event's derived terms. <see cref="Terms"/> is empty when the event has no stat mapping.</summary>
    public sealed record EventPropensity(string EventId, IReadOnlyList<Term> Terms)
    {
        public bool IsMapped => Terms.Count > 0;

        /// <summary>
        /// A copy of this propensity with one dimension's term REPLACED by <paramref name="replacements"/>, kept at the
        /// replaced term's position so the generated CEL reads in the event's own order.
        /// <para>
        /// This exists for the curated rule that must change WHICH dimension predicts an event without hand-writing its
        /// CEL: F-003 route 1 replaces the legacy desire predictor of a husband's perception beats with the awareness pair
        /// (<c>disposition.perceptiveness</c> + <c>disposition.attentiveness</c>). The dimension must be present — replacing
        /// a term that is not there is a silent no-op, and the caller's rule would then mean nothing — so it fails by name.
        /// </para>
        /// </summary>
        public EventPropensity Replacing(string dimension, params Term[] replacements)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(dimension);
            ArgumentNullException.ThrowIfNull(replacements);
            if (replacements.Length == 0)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Semantic event '{EventId}': replacing '{dimension}' needs at least one term; an empty replacement "
                    + "would silently delete the event's predictor.");
            }

            var terms = new List<Term>(Terms);
            var index = terms.FindIndex(term => string.Equals(term.Dimension, dimension, StringComparison.Ordinal));
            if (index < 0)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Semantic event '{EventId}' has no '{dimension}' term to replace (terms: "
                    + string.Join(", ", Terms.Select(term => term.Dimension)) + ").");
            }

            terms.RemoveAt(index);
            terms.InsertRange(index, replacements);
            return new EventPropensity(EventId, terms);
        }

        /// <summary>
        /// A copy of this propensity with one term APPENDED, kept in the derivation's own mean rule (the caller is a
        /// curated extension that adds one more predictor; the formula and the clamp stay the derivation's). The dimension
        /// must not already be present — adding a second term for one dimension would double its weight silently.
        /// </summary>
        public EventPropensity WithTerm(Term term)
        {
            ArgumentNullException.ThrowIfNull(term);
            if (Terms.Any(existing => string.Equals(existing.Dimension, term.Dimension, StringComparison.Ordinal)))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Semantic event '{EventId}' already has a '{term.Dimension}' term; appending a second would double "
                    + "its weight in the mean.");
            }

            return new EventPropensity(EventId, [.. Terms, term]);
        }

        /// <summary>
        /// The generated CEL for one storylet actor role. It is the documented formula, rendered literally: the mean of
        /// the sign-corrected dimensions, clamped to [0,1]. An unmapped event has no expression at all - the caller must
        /// fail by name rather than fall back to a constant.
        /// </summary>
        public string CelFor(string role)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(role);
            if (!IsMapped)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Semantic event '{EventId}' has no RPThemeSemanticStatMappings row, so no propensity can be derived "
                    + "for it. Give the event a stat mapping or do not map an agenda beat to it.");
            }

            var terms = new List<string>(Terms.Count);
            foreach (var term in Terms)
            {
                var path = $"agent({role}).{term.Dimension}";
                terms.Add(term.Sign > 0 ? $"{path} / 100" : $"(1 - {path} / 100)");
            }

            var sum = string.Join(" + ", terms);
            var mean = Terms.Count == 1 ? sum : $"({sum}) / {Terms.Count}";
            return $"clamp({mean}, 0, 1)";
        }
    }

    /// <summary>
    /// Reads the legacy semantic mappings and derives one propensity per event id. The result covers the union of the
    /// ids in <c>RPThemeSemanticEventMappings</c> and <c>RPThemeSemanticStatMappings</c>, so an event with no stat
    /// mapping is present with no terms (and is reported, never silently replaced by a constant).
    /// </summary>
    public static async Task<IReadOnlyDictionary<string, EventPropensity>> LoadAsync(
        SqliteConnection connection,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);

        var eventIds = new SortedSet<string>(StringComparer.Ordinal);
        await using (var ids = connection.CreateCommand())
        {
            ids.CommandText =
                "SELECT EventId FROM RPThemeSemanticEventMappings "
                + "UNION SELECT EventId FROM RPThemeSemanticStatMappings ORDER BY EventId";
            await using var reader = await ids.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                eventIds.Add(reader.GetString(0));
            }
        }

        var rowsByEvent = new SortedDictionary<string, List<(string TargetStat, string Direction)>>(StringComparer.Ordinal);
        await using (var command = connection.CreateCommand())
        {
            command.CommandText =
                "SELECT EventId, TargetStat, Direction FROM RPThemeSemanticStatMappings ORDER BY EventId, Id";
            await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                var eventId = reader.GetString(0);
                if (!rowsByEvent.TryGetValue(eventId, out var rows))
                {
                    rows = [];
                    rowsByEvent[eventId] = rows;
                }

                rows.Add((reader.GetString(1), reader.GetString(2)));
            }
        }

        var derived = new SortedDictionary<string, EventPropensity>(StringComparer.Ordinal);
        foreach (var eventId in eventIds)
        {
            derived[eventId] = Derive(
                eventId,
                rowsByEvent.TryGetValue(eventId, out var rows) ? rows : []);
        }

        return derived;
    }

    /// <summary>
    /// The pure derivation for one event. Rows are in the loader's deterministic <c>ORDER BY EventId, Id</c> order, which
    /// is the order the terms keep (so the same rows always produce the same CEL). A dimension mapped in both directions
    /// is a data error, exactly as it is for the FactType effects that read the same rows.
    /// </summary>
    public static EventPropensity Derive(
        string eventId,
        IReadOnlyList<(string TargetStat, string Direction)> rows)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventId);
        ArgumentNullException.ThrowIfNull(rows);

        var order = new List<string>();
        var signs = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (targetStat, direction) in rows)
        {
            if (!EventTypeConverter.StatToDimension.TryGetValue(targetStat, out var dimension))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"AgendaPropensityDerivation: semantic event '{eventId}' targets unknown legacy stat '{targetStat}'.");
            }

            var sign = direction switch
            {
                "increase" => 1,
                "decrease" => -1,
                _ => throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"AgendaPropensityDerivation: semantic event '{eventId}' has unknown direction '{direction}'."),
            };

            if (!signs.TryGetValue(dimension, out var existing))
            {
                signs[dimension] = sign;
                order.Add(dimension);
                continue;
            }

            if (existing != sign)
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"AgendaPropensityDerivation: semantic event '{eventId}' maps '{dimension}' in both directions; one "
                    + "dimension cannot both raise and lower the propensity of one event.");
            }
        }

        var terms = new List<Term>(order.Count);
        foreach (var dimension in order)
        {
            terms.Add(new Term(dimension, signs[dimension]));
        }

        return new EventPropensity(eventId, terms);
    }
}
