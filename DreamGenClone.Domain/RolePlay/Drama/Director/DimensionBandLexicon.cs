using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// One authored dimension and its three band words (D-169, 2026-12-04). <see cref="Path"/> is the DimensionDefinition path
/// the pack names (<c>agent.need.climax</c>); <see cref="StatePath"/> is the same dimension as <see cref="AgentRuntime.Dims"/>
/// keys it (<c>need.climax</c>), which is what the prompt prints.
/// <para>
/// <see cref="WordFor"/> is the ONLY place the value→word decision is made, and it uses the engine's one three-band
/// partition as the code matcher encodes it (<c>&lt; 34 / 34-66 / &gt;= 67</c>, FINISH-SYSTEM-DESIGN B.6), never a new edge.
/// The words themselves follow the trait's own meaning: for <c>boundaryFirmness</c> and <c>conscience</c> a LOW number is
/// the UNGUARDED band, so the authored low word says so.
/// </para>
/// </summary>
public sealed record DimensionBandWord(string Path, string StatePath, string Low, string Mid, string High)
{
    /// <summary>The word for <paramref name="value"/> on the engine's partition (the trait's own meaning, not its sign).</summary>
    public string WordFor(decimal value)
        => value < DimensionBandLexicon.MidFloor ? Low
        : value < DimensionBandLexicon.HighFloor ? Mid
        : High;
}

/// <summary>
/// WRITER-FACING BAND LEXICON (D-169, 2026-12-04): the words for the ten agent dimensions that drive prose. The state keeps
/// its 0-100 numbers and <see cref="AgentPolicy"/> keeps reading them numerically; only the writer's prompt gains the words,
/// because a bare <c>need.climax 75.75</c> is inert to the prose model.
/// <para>
/// The lexicon is authored pack data (<c>Vocabulary/dimension-bands</c>): one entry per dimension, keyed by its
/// <c>DimensionDefinition</c> path, whose description carries <c>low: ... | mid: ... | high: ...</c>. This class parses it
/// strictly (a missing band, a duplicate band, an empty word or a non-agent path is <c>DRAMA-CFG-001</c>) and composes one
/// named line per rendering position's agent. A dimension the agent does not carry is SKIPPED, never defaulted.
/// </para>
/// </summary>
public static class DimensionBandLexicon
{
    /// <summary>The pinned <c>Vocabulary</c> entry id that carries the lexicon.</summary>
    public const string VocabularyId = "dimension-bands";

    /// <summary>The engine's one partition, as its code matcher encodes the low/mid edge (<c>value &lt; 34</c>).</summary>
    public const decimal MidFloor = 34m;

    /// <summary>The engine's one partition, as its code matcher encodes the mid/high edge (<c>value &gt;= 67</c>).</summary>
    public const decimal HighFloor = 67m;

    /// <summary>The dimension owner prefix a lexicon key must carry (the state keys are agent-owned).</summary>
    private const string AgentPathPrefix = "agent.";

    /// <summary>Parses the authored vocabulary into its ten banded dimensions, in authored order.</summary>
    public static IReadOnlyList<DimensionBandWord> Parse(Vocabulary vocabulary)
    {
        ArgumentNullException.ThrowIfNull(vocabulary);

        if (!string.Equals(vocabulary.ListId, VocabularyId, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Kind='Vocabulary' EntryId='{VocabularyId}' carries listId '{vocabulary.ListId}'; the writer's band lexicon "
                + "must be the 'dimension-bands' list.");
        }

        var result = new List<DimensionBandWord>(vocabulary.Entries.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in vocabulary.Entries)
        {
            var statePath = StatePathOf(entry.Key);
            if (!seen.Add(statePath))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Kind='Vocabulary' EntryId='{VocabularyId}' names dimension '{statePath}' more than once; one entry per "
                    + "dimension is required.");
            }

            var (low, mid, high) = ParseBands(entry);
            result.Add(new DimensionBandWord(entry.Key, statePath, low, mid, high));
        }

        if (result.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Kind='Vocabulary' EntryId='{VocabularyId}' has no dimension; the writer's band lexicon is required once it "
                + "is pinned.");
        }

        return result;
    }

    /// <summary>One agent's line (<c>"Ken: need.climax=about to break; ..."</c>), or null when it carries none of the dimensions.</summary>
    public static string? Line(AgentRuntime agent, IReadOnlyList<DimensionBandWord> lexicon)
    {
        ArgumentNullException.ThrowIfNull(agent);
        ArgumentNullException.ThrowIfNull(lexicon);

        var parts = new List<string>(lexicon.Count);
        foreach (var band in lexicon)
        {
            if (agent.Dims.TryGetValue(band.StatePath, out var value))
            {
                parts.Add(band.StatePath + "=" + band.WordFor(value));
            }
        }

        return parts.Count == 0 ? null : agent.DisplayName + ": " + string.Join("; ", parts);
    }

    /// <summary>
    /// One line per RENDERING POSITION's agent, keyed by agent id (the scene prompt's shape), in the state the beat is
    /// planned against. Only the dimensions that agent actually carries are described. A position whose agent the state
    /// does not hold is <c>DRAMA-CFG-002</c>, not a skipped line: the prompt must never describe a state that does not exist.
    /// </summary>
    public static IReadOnlyDictionary<string, string> Notes(
        IReadOnlyList<PositionPlan> positions,
        DramaState state,
        IReadOnlyList<DimensionBandWord> lexicon)
    {
        ArgumentNullException.ThrowIfNull(positions);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(lexicon);

        var notes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        if (lexicon.Count == 0)
        {
            // A fixture pack with no lexicon has no words to render; the real pack always carries the vocabulary.
            return notes;
        }

        var described = new HashSet<string>(StringComparer.Ordinal);
        foreach (var position in positions)
        {
            if (!described.Add(position.AgentId))
            {
                continue;
            }

            if (!state.Agents.TryGetValue(position.AgentId, out var agent))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Rendering position '{position.AgentId}' has no agent in the state; the writer prompt cannot describe a "
                    + "state the state does not hold.");
            }

            var line = Line(agent, lexicon);
            if (line is not null)
            {
                notes[position.AgentId] = line;
            }
        }

        return notes;
    }

    /// <summary>The <c>AgentRuntime.Dims</c> key of a DimensionDefinition path (<c>agent.need.climax</c> → <c>need.climax</c>).</summary>
    private static string StatePathOf(string path)
    {
        if (string.IsNullOrWhiteSpace(path)
            || !path.StartsWith(AgentPathPrefix, StringComparison.Ordinal)
            || path.Length == AgentPathPrefix.Length)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Kind='Vocabulary' EntryId='{VocabularyId}' key '{path}' is not an agent DimensionDefinition path ('agent.*'); "
                + "the band lexicon describes agent state only.");
        }

        return path[AgentPathPrefix.Length..];
    }

    /// <summary>Parses one entry's three words; every malformed shape fails with <c>DRAMA-CFG-001</c> naming the entry.</summary>
    private static (string Low, string Mid, string High) ParseBands(VocabularyEntry entry)
    {
        var bands = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var part in entry.Description.Split(
            '|',
            StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var colon = part.IndexOf(':');
            if (colon <= 0)
            {
                throw Malformed(entry, $"the band '{part}' is not 'band: words'");
            }

            var band = part[..colon].Trim();
            var word = part[(colon + 1)..].Trim();
            if (band is not ("low" or "mid" or "high"))
            {
                throw Malformed(entry, $"'{band}' is not one of low/mid/high");
            }

            if (word.Length == 0)
            {
                throw Malformed(entry, $"band '{band}' has no words");
            }

            if (!bands.TryAdd(band, word))
            {
                throw Malformed(entry, $"band '{band}' is stated twice");
            }
        }

        foreach (var required in new[] { "low", "mid", "high" })
        {
            if (!bands.ContainsKey(required))
            {
                throw Malformed(entry, $"band '{required}' is missing");
            }
        }

        return (bands["low"], bands["mid"], bands["high"]);
    }

    private static DramaConfigurationException Malformed(VocabularyEntry entry, string reason)
        => new(
            "DRAMA-CFG-001",
            $"Kind='Vocabulary' EntryId='{VocabularyId}' entry '{entry.Key}' description '{entry.Description}': {reason}. "
            + "The authored shape is 'low: words | mid: words | high: words'.");
}
