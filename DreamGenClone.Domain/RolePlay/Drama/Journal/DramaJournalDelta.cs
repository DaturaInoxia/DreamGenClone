using System.Text.Json;
using System.Text.Json.Serialization;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// B-170 DATA-MODEL 2.5: one journaled dimension change (<c>{path: {before, after}}</c>). The path is the canonical
/// <see cref="DimensionUpdate.Path"/>.
/// </summary>
public sealed record JournalDimensionDelta(decimal Before, decimal After);

/// <summary>
/// B-170 DATA-MODEL 2.5 / T-S2-40: the complete, replayable step delta a committed journal row records in
/// <c>DramaSteps.DeltasJson</c>. It is what <see cref="StateCommitter.ApplyDelta"/> needs to turn the previous state
/// into exactly the state the orchestrator committed: the merged dimension updates, the belief and cooldown updates,
/// presence moves, the post-step arc instances, and the post-step completion.
/// <para>
/// The dimension map is the shape DATA-MODEL 2.5 documents (<c>{path: {before, after}}</c>); beliefs, cooldowns, moves,
/// arcs, and completion are the rest of the delta the state committer applies and the data model's state carries.
/// The committed facts are not duplicated here: they are the row's <c>FactsJson</c>, which <see cref="Replay"/> reads.
/// </para>
/// </summary>
public sealed record DramaJournalDelta(
    SortedDictionary<string, JournalDimensionDelta> Dimensions,
    IReadOnlyList<BeliefUpdate> Beliefs,
    IReadOnlyList<CooldownUpdate> Cooldowns,
    IReadOnlyList<MoveUpdate> Moves,
    Completion? Completion,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<ArcInstance>? Arcs = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    CastAdmissionDelta? CastAdmission = null,
    /// <summary>D-618: reason track updates (progress/active) the reason pass produced; null for pre-D-618 rows.</summary>
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<ReasonTrackUpdate>? ReasonUpdates = null)
{
    /// <summary>
    /// Builds the journal delta from the parts <see cref="StateCommitter.Commit"/> reports. Duplicate dimension paths are
    /// an engine bug, never a value to collapse silently: the committer's merge already produced one update per path.
    /// </summary>
    public static DramaJournalDelta Create(
        IReadOnlyList<DimensionUpdate> dimensionUpdates,
        IReadOnlyList<BeliefUpdate> beliefs,
        IReadOnlyList<CooldownUpdate> cooldowns,
        IReadOnlyList<MoveUpdate> moves,
        Completion? completion,
        IReadOnlyList<ArcInstance>? arcs = null,
        CastAdmissionDelta? castAdmission = null,
        IReadOnlyList<ReasonTrackUpdate>? reasonUpdates = null)
    {
        ArgumentNullException.ThrowIfNull(dimensionUpdates);
        ArgumentNullException.ThrowIfNull(beliefs);
        ArgumentNullException.ThrowIfNull(cooldowns);
        ArgumentNullException.ThrowIfNull(moves);

        var dimensions = new SortedDictionary<string, JournalDimensionDelta>(StringComparer.Ordinal);
        foreach (var update in dimensionUpdates)
        {
            if (!dimensions.TryAdd(update.Path, new JournalDimensionDelta(update.Before, update.After)))
            {
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"The step delta names dimension path '{update.Path}' twice; a journaled delta carries each path once.");
            }
        }

        return new DramaJournalDelta(dimensions, beliefs, cooldowns, moves, completion, arcs, castAdmission, reasonUpdates);
    }

    /// <summary>Serializes the delta with the shared canonical <see cref="DramaJson"/> options.</summary>
    public static string Serialize(DramaJournalDelta delta)
    {
        ArgumentNullException.ThrowIfNull(delta);
        return JsonSerializer.Serialize(delta, DramaJson.Options);
    }

    /// <summary>
    /// Reads the delta a committed step journaled. A missing or unreadable delta is a journal integrity failure
    /// (<c>DRAMA-JRN-001</c>) naming the step, because replay cannot reproduce the step's state without it.
    /// </summary>
    public static DramaJournalDelta Parse(string? json, int stepIndex)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {stepIndex} has no DeltasJson; replay cannot rebuild its state delta (DRAMA-JRN-001).");
        }

        DramaJournalDelta? delta;
        try
        {
            delta = JsonSerializer.Deserialize<DramaJournalDelta>(json, DramaJson.Options);
        }
        catch (JsonException exception)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {stepIndex} has an unreadable DeltasJson ({exception.Message}); replay cannot rebuild its state "
                + "delta (DRAMA-JRN-001).");
        }

        if (delta is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {stepIndex} has an empty DeltasJson; replay cannot rebuild its state delta (DRAMA-JRN-001).");
        }

        if (delta.Dimensions is null
            || delta.Beliefs is null
            || delta.Cooldowns is null
            || delta.Moves is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {stepIndex} has a DeltasJson that is not a complete journal delta (a required part is missing); "
                + "replay cannot rebuild its state delta (DRAMA-JRN-001).");
        }

        if (delta.CastAdmission is { } admission
            && (admission.AddedCastMembers is null
                || admission.AddedAgents is null
                || admission.AddedDyads is null
                || admission.AddedReasons is null
                || admission.AddedPairs is null
                || admission.AddedPresetRefs is null
                || admission.AddedSpeechProfiles is null))
        {
            throw new DramaConfigurationException(
                "DRAMA-JRN-001",
                $"Step {stepIndex} has an incomplete castAdmission delta (a required collection is missing); "
                + "replay cannot rebuild its state delta (DRAMA-JRN-001).");
        }

        return delta;
    }

    /// <summary>
    /// The <see cref="StateDelta"/> <see cref="StateCommitter.ApplyDelta"/> applies. It carries the journaled dimensions,
    /// beliefs, cooldowns, arcs, cast admission and MOVES, and deliberately NO facts: facts are events, and a presence
    /// fact is a fact whose movement the COMMITTER already resolved into <see cref="Moves"/> (ARCHITECTURE-V2 section
    /// 16.1 rule 4). Replay appends the row's <c>FactsJson</c> after applying this delta, so the fact list can never
    /// re-derive a movement. Milestone updates are observability only and never change state.
    /// </summary>
    public StateDelta ToStateDelta()
    {
        var updates = new List<DimensionUpdate>(Dimensions.Count);
        foreach (var pair in Dimensions)
        {
            updates.Add(new DimensionUpdate(pair.Key, pair.Value.Before, pair.Value.After));
        }

        return new StateDelta(updates, [], Beliefs, [], Cooldowns, Moves, Arcs, CastAdmission, ReasonUpdates);
    }
}
