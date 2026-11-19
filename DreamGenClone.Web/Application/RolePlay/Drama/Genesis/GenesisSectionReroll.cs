using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.Random;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Genesis;

/// <summary>
/// B-193 8.2: the draft sections the review screen can re-roll one at a time. The names are the seed collections the
/// re-roll replaces, so "re-roll one section" always means "these values and nothing else".
/// </summary>
public enum GenesisReviewSection
{
    /// <summary>The cast: one preset per layer, sampled dimensions, desires, fantasies, traits, voice.</summary>
    Agents,

    /// <summary>Relationships: each dyad's origin type and vector, with its history links.</summary>
    Dyads,

    /// <summary>The marriage: each couple's type and sampled values.</summary>
    Couples,

    /// <summary>Backstory facts, with the dyads' history links re-pointed at the new facts.</summary>
    Backstory,

    /// <summary>The starting arrangement.</summary>
    Arrangement,

    /// <summary>The reason tracks' start values.</summary>
    Reasons,
}

/// <summary>The operator-facing name of a re-roll section (the review screen's card titles).</summary>
public static class GenesisReviewSectionInfo
{
    public static string Title(GenesisReviewSection section) => section switch
    {
        GenesisReviewSection.Agents => "Cast",
        GenesisReviewSection.Dyads => "Relationships",
        GenesisReviewSection.Couples => "Marriage",
        GenesisReviewSection.Backstory => "Backstory",
        GenesisReviewSection.Arrangement => "Arrangement",
        GenesisReviewSection.Reasons => "Reasons",
        _ => throw new DramaConfigurationException("DRAMA-CFG-002", $"Unknown genesis section '{section}'."),
    };

    /// <summary>The reroll stream token (a named seeded stream, DATA-MODEL 0 / rule 4).</summary>
    public static string Token(GenesisReviewSection section) => section switch
    {
        GenesisReviewSection.Agents => "agents",
        GenesisReviewSection.Dyads => "dyads",
        GenesisReviewSection.Couples => "couples",
        GenesisReviewSection.Backstory => "backstory",
        GenesisReviewSection.Arrangement => "arrangement",
        GenesisReviewSection.Reasons => "reasons",
        _ => throw new DramaConfigurationException("DRAMA-CFG-002", $"Unknown genesis section '{section}'."),
    };
}

/// <summary>
/// B-193 8.2: "re-roll one section (a new draw on that section's stream index)". The current genesis draft builder draws
/// the whole draft from one stream, so a section re-roll rebuilds a candidate draft on the section's own seeded reroll
/// stream and merges only the chosen section into the current draft. Every other section keeps its values, its
/// provenance, and its diagnostics; the session seed value never changes (the review screen edits the draft, not the
/// world's seed).
/// <para>
/// The re-roll attempt is recorded as a draw on <c>genesis.reroll.&lt;section&gt;</c>, so a second re-roll of the same
/// section draws a new attempt and the draft stays deterministic from the recorded stream positions.
/// </para>
/// </summary>
public static class GenesisSectionReroll
{
    /// <summary>The prefix of every section's reroll stream.</summary>
    public const string StreamPrefix = "genesis.reroll.";

    /// <summary>The first re-roll attempt; attempt 1 is the original draft.</summary>
    public const int FirstAttempt = 2;

    /// <summary>The named stream one section's re-roll attempts are recorded on.</summary>
    public static string StreamName(GenesisReviewSection section)
        => StreamPrefix + GenesisReviewSectionInfo.Token(section);

    /// <summary>The next attempt for <paramref name="section"/>: one past every marker already recorded on its stream.</summary>
    public static int NextAttempt(GenesisSeed seed, GenesisReviewSection section)
    {
        ArgumentNullException.ThrowIfNull(seed);

        var stream = StreamName(section);
        var lastIndex = -1;
        foreach (var draw in seed.Draws)
        {
            if (!string.Equals(draw.StreamName, stream, StringComparison.Ordinal))
            {
                continue;
            }

            if (draw.Index > int.MaxValue - FirstAttempt)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Field='draws': section '{section}' has a reroll draw index that is out of range.");
            }

            if (draw.Index > lastIndex)
            {
                lastIndex = (int)draw.Index;
            }
        }

        var attempt = FirstAttempt + lastIndex + 1;
        if (attempt < FirstAttempt)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Field='draws': the section '{section}' has too many re-roll attempts to record.");
        }

        return attempt;
    }

    /// <summary>
    /// The session seed a section's re-roll draws from: a new attempt on the section's reroll stream, derived from the
    /// session seed (never a new session seed).
    /// </summary>
    public static long RerollSeedValue(long sessionSeedValue, GenesisReviewSection section, int attempt)
    {
        if (attempt < FirstAttempt)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Field='attempt': a section re-roll attempt must be at least {FirstAttempt}.");
        }

        var streamSeed = RandomStreams.StreamSeed((ulong)sessionSeedValue, StreamName(section));
        return unchecked((long)RandomStreams.AttemptSeed(streamSeed, attempt));
    }

    /// <summary>
    /// Replaces only <paramref name="section"/>'s values in <paramref name="current"/> with the values
    /// <paramref name="redraft"/> drew, keeps every other collection, merges the section's provenance, records the re-roll
    /// attempt as a marker draw, and recomputes the diagnostics against <paramref name="input"/>.
    /// </summary>
    public static GenesisSeed Apply(
        GenesisInput input,
        GenesisSeed current,
        GenesisSeed redraft,
        GenesisReviewSection section,
        int attempt)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(redraft);

        var agents = current.Agents;
        var dyads = current.Dyads;
        var couples = current.Couples;
        var backstory = current.Backstory;
        var arrangement = current.Arrangement;
        var reasons = current.Reasons;

        var provenance = new SortedDictionary<string, GenesisProvenance>(StringComparer.Ordinal);
        foreach (var pair in current.Provenance)
        {
            provenance[pair.Key] = pair.Value;
        }

        switch (section)
        {
            case GenesisReviewSection.Agents:
                agents = redraft.Agents;
                MergeProvenance(provenance, redraft.Provenance, "agent.");
                break;

            case GenesisReviewSection.Dyads:
                // Re-point each re-rolled pair at the facts the current backstory already holds; the relationships change,
                // the history does not.
                dyads = RelinkHistory(redraft.Dyads, current.Backstory, current.Provenance);
                MergeProvenance(provenance, redraft.Provenance, "dyad.");
                break;

            case GenesisReviewSection.Couples:
                couples = redraft.Couples;
                MergeProvenance(provenance, redraft.Provenance, "couple.");
                break;

            case GenesisReviewSection.Backstory:
                backstory = redraft.Backstory;
                dyads = RelinkHistory(current.Dyads, redraft.Backstory, redraft.Provenance);
                MergeProvenance(provenance, redraft.Provenance, "backstory.");
                break;

            case GenesisReviewSection.Arrangement:
                arrangement = redraft.Arrangement;
                MergeProvenance(provenance, redraft.Provenance, "arrangement");
                break;

            case GenesisReviewSection.Reasons:
                reasons = redraft.Reasons;
                MergeProvenance(provenance, redraft.Provenance, "reason.");
                break;

            default:
                throw new DramaConfigurationException("DRAMA-CFG-002", $"Unknown genesis section '{section}'.");
        }

        var draws = new List<RngDraw>(current.Draws);
        if (section == GenesisReviewSection.Dyads)
        {
            // The merged dyads were rebuilt on this section's reroll stream (candidateInput.SeedValue), so their
            // attraction spreads are the redraft's draws, not the draft's. Replace the records so every merged
            // attraction keeps exactly one journaled draw, and the marker below says which reroll stream it came from.
            draws.RemoveAll(draw => string.Equals(draw.StreamName, GenesisAttraction.Stream, StringComparison.Ordinal));
            draws.AddRange(redraft.Draws.Where(draw =>
                string.Equals(draw.StreamName, GenesisAttraction.Stream, StringComparison.Ordinal)));
        }

        var stream = StreamName(section);
        var index = attempt - FirstAttempt;
        var streamSeed = RandomStreams.StreamSeed((ulong)current.SeedValue, stream);
        draws.Add(new RngDraw(
            stream,
            index,
            RandomStreams.Uniform(RandomStreams.Draw(streamSeed, index)),
            "reroll:" + GenesisReviewSectionInfo.Token(section)));

        var callIds = new List<string>(current.GenesisLlmCallIds);
        foreach (var callId in redraft.GenesisLlmCallIds)
        {
            if (!callIds.Contains(callId, StringComparer.Ordinal))
            {
                callIds.Add(callId);
            }
        }

        var merged = current with
        {
            Agents = agents,
            Dyads = dyads,
            Couples = couples,
            Backstory = backstory,
            Arrangement = arrangement,
            Reasons = reasons,
            Provenance = provenance,
            GenesisLlmCallIds = callIds,
            Draws = draws,
        };

        return merged with { Diagnostics = GenesisDraftBuilder.SeedDiagnostics(input, merged) };
    }

    private static IReadOnlyList<DyadSeed> RelinkHistory(
        IReadOnlyList<DyadSeed> dyads,
        IReadOnlyList<PropositionSeed> backstory,
        SortedDictionary<string, GenesisProvenance> provenance)
    {
        var relinked = new List<DyadSeed>(dyads.Count);
        foreach (var dyad in dyads)
        {
            relinked.Add(dyad with
            {
                HistoryPropositionIds = GenesisHistory.ForPair(backstory, provenance, dyad.A, dyad.B),
            });
        }

        return relinked;
    }

    private static void MergeProvenance(
        SortedDictionary<string, GenesisProvenance> target,
        SortedDictionary<string, GenesisProvenance> source,
        string prefix)
    {
        var replaced = new List<string>();
        foreach (var key in target.Keys)
        {
            if (key.StartsWith(prefix, StringComparison.Ordinal))
            {
                replaced.Add(key);
            }
        }

        foreach (var key in replaced)
        {
            target.Remove(key);
        }

        foreach (var pair in source)
        {
            if (pair.Key.StartsWith(prefix, StringComparison.Ordinal))
            {
                target[pair.Key] = pair.Value;
            }
        }
    }
}
