using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>The facts and belief updates one commit's sightings produce.</summary>
public sealed record SightingResult(
    IReadOnlyList<Fact> Facts,
    IReadOnlyList<BeliefUpdate> Beliefs);

/// <summary>
/// Writes the engine's SIGHTING facts at commit: for every ordered pair of agents left in the same recorded scene location
/// at the end of the step, where the target is not concealed, a Private
/// <c>seen(observer=X, target=Y, loc=&lt;scene&gt;)</c> fact. This is the ONLY record of "I know where he is because I saw
/// him"; it is written by the engine, never by prose, and never by an LLM.
/// <para>
/// <b>Channel: Private.</b> A Private fact's perceivers are the agents its args name, so only the observer and the target
/// can read a sighting; the rest of the room does not learn from it. The reaction the engine needs - "did X see Y this
/// beat?" - is answered by reading the fact list directly (<see cref="BelievedPresenceBuilder"/>), which is why the fact's
/// channel governs what the CHARACTERS perceive while the engine sees everything.
/// </para>
/// <para>
/// <b>Dedupe.</b> An identical fact already committed FOR THIS STEP (same observer, target and location) is not written
/// again: a retried or re-committed step must not write its sightings a second time. Identical sightings from EARLIER
/// steps are NOT duplicates - each beat's sighting refreshes the belief's clock, which is what the decay in
/// <see cref="BelievedPresenceBuilder"/> measures.
/// </para>
/// <para>
/// <b>Concealment.</b> A concealed target is never sighted, even when co-located: that is the whole point of a cover. A
/// concealed OBSERVER still sees the uncovered room, which is how a hidden watcher knows what he watched.
/// </para>
/// <para>Pure: it reads the committed state and the commit's working locations, and generates ids through the caller's
/// sequence. No clock, no randomness.</para>
/// </summary>
public static class SightingWriter
{
    /// <summary>The fact type of a sighting.</summary>
    public const string SeenFactType = "seen";

    /// <summary>The observer argument: the agent who did the seeing.</summary>
    public const string ObserverArg = "observer";

    /// <summary>The target argument: the agent who was seen.</summary>
    public const string TargetArg = "target";

    /// <summary>The location argument: where the target was seen.</summary>
    public const string LocationArg = "loc";

    /// <summary>The provenance recorded on every sighting (the engine, never prose).</summary>
    public const string Provenance = "Engine";

    /// <summary>
    /// The sightings of one committed step. <paramref name="existingFacts"/> is the pre-step fact list,
    /// <paramref name="stepFacts"/> the facts this step already committed (so a sighting the step's own effects wrote is
    /// deduped too), <paramref name="workingLocations"/> the post-move agent map, and <paramref name="concealment"/> the
    /// concealment in force THROUGH this step.
    /// </summary>
    public static SightingResult Write(
        IReadOnlyList<Fact> existingFacts,
        IReadOnlyList<Fact> stepFacts,
        IReadOnlyDictionary<string, string?> workingLocations,
        ConcealmentState concealment,
        string sceneLocationId,
        int stepIndex,
        int clockMinute,
        Func<string> nextFactId,
        IReadOnlyDictionary<string, Belief>? beliefs = null)
    {
        ArgumentNullException.ThrowIfNull(existingFacts);
        ArgumentNullException.ThrowIfNull(stepFacts);
        ArgumentNullException.ThrowIfNull(workingLocations);
        ArgumentNullException.ThrowIfNull(concealment);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocationId);
        ArgumentNullException.ThrowIfNull(nextFactId);

        var participants = new List<string>();
        foreach (var pair in workingLocations)
        {
            if (string.Equals(pair.Value, sceneLocationId, StringComparison.Ordinal))
            {
                participants.Add(pair.Key);
            }
        }

        participants.Sort(StringComparer.Ordinal);

        var alreadyWritten = new HashSet<string>(StringComparer.Ordinal);
        foreach (var fact in existingFacts.Concat(stepFacts))
        {
            if (fact.StepIndex != stepIndex
                || !string.Equals(fact.FactTypeId, SeenFactType, StringComparison.Ordinal))
            {
                continue;
            }

            var previous = Key(fact);
            if (previous is null)
            {
                // A sighting row that does not carry observer/target/loc is malformed data, not a dedupe candidate.
                throw new DramaConfigurationException(
                    "DRAMA-JRN-001",
                    $"Committed sighting fact '{fact.FactId}' of step {fact.StepIndex} does not carry "
                    + $"{ObserverArg}/{TargetArg}/{LocationArg}; the sighting cannot be read (DRAMA-JRN-001).");
            }

            alreadyWritten.Add(previous);
        }

        var facts = new List<Fact>();
        var updates = new List<BeliefUpdate>();
        foreach (var observerId in participants)
        {
            foreach (var targetAgentId in participants)
            {
                if (string.Equals(observerId, targetAgentId, StringComparison.Ordinal))
                {
                    continue;
                }

                // A concealed target is not sighted. This is the single line that makes a hidden watcher invisible.
                if (concealment.IsConcealed(targetAgentId))
                {
                    continue;
                }

                var key = observerId + "|" + targetAgentId + "|" + sceneLocationId;
                if (!alreadyWritten.Add(key))
                {
                    continue;
                }

                var factId = nextFactId();
                var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    [ObserverArg] = observerId,
                    [TargetArg] = targetAgentId,
                    [LocationArg] = sceneLocationId,
                };

                var fact = new Fact(
                    factId,
                    SeenFactType,
                    args,
                    Provenance,
                    FactChannels.Private,
                    true,
                    clockMinute,
                    stepIndex,
                    false,
                    null,
                    null);
                facts.Add(fact);

                var propositionKey = CelFunctions.PropositionKey(SeenFactType, args);
                if (beliefs is not null && beliefs.ContainsKey($"{observerId}|{propositionKey}"))
                {
                    // The observer already holds this exact belief (same target, same place): the sighting still
                    // refreshes the decay clock, but the belief row would only restate what it already says, so it is
                    // not rewritten every beat. A moved target or a moved observer forms a new proposition.
                    continue;
                }

                updates.Add(new BeliefUpdate(
                    observerId,
                    propositionKey,
                    true,
                    1.0m,
                    2,
                    string.Empty,
                    targetAgentId,
                    factId));
            }
        }

        return new SightingResult(facts, updates);
    }

    /// <summary>The dedupe key of a sighting: observer, target, and the place seen; null when the fact is malformed.</summary>
    private static string? Key(Fact fact)
    {
        var observer = fact.Args.TryGetValue(ObserverArg, out var rawObserver) ? rawObserver as string : null;
        var target = fact.Args.TryGetValue(TargetArg, out var rawTarget) ? rawTarget as string : null;
        var location = fact.Args.TryGetValue(LocationArg, out var rawLocation) ? rawLocation as string : null;
        if (observer is null || target is null || location is null)
        {
            return null;
        }

        return observer + "|" + target + "|" + location;
    }
}
