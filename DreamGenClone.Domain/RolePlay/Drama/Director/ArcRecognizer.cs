using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;
using ArcRecognizerPayload = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ArcRecognizer;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// The recognition pass result: the descriptive arc instances after the pass, the milestones recognized in it (for
/// <c>DramaMilestoneRecorded</c>), the reached basin keys (<c>&lt;recognizerId&gt;:&lt;basinId&gt;</c>), and whether
/// every active instance now rests in a basin.
/// </summary>
public sealed record ArcRecognitionResult(
    IReadOnlyList<ArcInstance> Arcs,
    IReadOnlyList<MilestoneUpdate> Milestones,
    IReadOnlyList<string> BasinKeys,
    bool AllInBasins);

/// <summary>
/// B-170 T-S2-33 / ARCHITECTURE-V2 section 11 item 7: the arc recognizer. It matches each recognizer's milestone fact
/// patterns per role binding (one instance per binding), tracks re-entrant episodes, and reports the basin an instance
/// rests in — a named basin when its predicate holds, and the required <c>unnamedBasin</c> when the arc is over (its
/// episode ended) or the timeline ended without a named ending. An instance exists once at least one milestone is
/// achieved, so untouched cast combinations never appear. Descriptive only: selection, checks, and intensity never read
/// this result (I-18). Pure and deterministic: nothing is drawn and instance ids are derived from the entry id and the
/// binding, never generated.
/// </summary>
public static class ArcRecognizer
{
    /// <summary>DATA-MODEL 3.2: <c>Storylet.closesBasins</c> spells the unnamed basin as <c>&lt;recognizerId&gt;:unnamed</c>.</summary>
    public const string UnnamedBasinId = "unnamed";

    public static ArcRecognitionResult Recognize(
        IReadOnlyList<ArcInstance> existing,
        IReadOnlyList<ArcRecognizerEntry> recognizers,
        IReadOnlyList<AgentRuntime> agents,
        IReadOnlyList<Fact> facts,
        ICelState state,
        IReadOnlyList<MilestoneUpdate> explicitMilestones,
        bool timelineEnded)
    {
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentNullException.ThrowIfNull(recognizers);
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(explicitMilestones);

        var ordered = new List<ArcRecognizerEntry>(recognizers);
        ordered.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));

        var recognized = new List<MilestoneUpdate>();
        var instances = new List<ArcInstance>();

        foreach (var entry in ordered)
        {
            var slots = new List<(string Name, string Eligibility)>();
            foreach (var role in entry.Payload.Roles)
            {
                slots.Add((role.Name, role.Eligibility));
            }

            slots.Sort((left, right) => string.CompareOrdinal(left.Name, right.Name));

            var search = RoleBinder.Enumerate(slots, new SortedDictionary<string, string>(StringComparer.Ordinal), agents, state);
            foreach (var bindings in search.Bindings)
            {
                var instanceId = InstanceId(entry.Id, bindings);
                var previous = Find(existing, instanceId);

                var milestones = previous is null
                    ? new SortedDictionary<string, string>(StringComparer.Ordinal)
                    : new SortedDictionary<string, string>(previous.Milestones, StringComparer.Ordinal);

                var recordedNow = new HashSet<string>(StringComparer.Ordinal);

                foreach (var milestone in entry.Payload.Milestones)
                {
                    if (milestones.ContainsKey(milestone.Id) && !milestone.Repeatable)
                    {
                        continue;
                    }

                    var explicitUpdate = FindMilestone(explicitMilestones, entry.Id, milestone.Id);
                    if (explicitUpdate is not null)
                    {
                        milestones[milestone.Id] = explicitUpdate.FactId;
                        recordedNow.Add(milestone.Id);
                        continue;
                    }

                    var pattern = CelParser.Parse(milestone.FactPattern);
                    if (!Holds(pattern, bindings, state))
                    {
                        continue;
                    }

                    var evidence = Evidence(facts, pattern);
                    if (evidence is null)
                    {
                        // The pattern holds without naming a committed fact (for example `not exists(...)`): the milestone
                        // is recognized from the pattern every pass, so there is no evidence fact to index.
                        continue;
                    }

                    milestones[milestone.Id] = evidence;
                    recordedNow.Add(milestone.Id);
                }

                if (previous is null && milestones.Count == 0)
                {
                    continue;
                }

                var episode = 1;
                if (previous is not null)
                {
                    episode = previous.Episode;
                }

                var basin = previous?.Basin;

                var episodeStart = entry.Payload.Episode?.Start;
                if (episodeStart is not null && basin is not null && recordedNow.Contains(episodeStart))
                {
                    episode++;
                    basin = null;
                }

                var named = NamedBasin(entry.Payload, bindings, state);
                if (named is not null)
                {
                    basin = named;
                }
                else if (basin is null && (timelineEnded || EpisodeEnded(entry.Payload, bindings, state)))
                {
                    basin = UnnamedBasinId;
                }

                foreach (var milestoneId in recordedNow)
                {
                    recognized.Add(new MilestoneUpdate(entry.Id, milestoneId, milestones[milestoneId]));
                }

                instances.Add(new ArcInstance(
                    instanceId,
                    entry.Id,
                    new SortedDictionary<string, string>(bindings, StringComparer.Ordinal),
                    episode,
                    milestones,
                    basin));
            }
        }

        var basinKeys = new List<string>();
        var allInBasins = instances.Count > 0;
        foreach (var instance in instances)
        {
            if (instance.Basin is null)
            {
                allInBasins = false;
                continue;
            }

            basinKeys.Add($"{instance.RecognizerId}:{instance.Basin}");
        }

        basinKeys.Sort(StringComparer.Ordinal);
        return new ArcRecognitionResult(instances, recognized, basinKeys, allInBasins);
    }

    /// <summary>The deterministic instance id: the recognizer plus the ordinal-sorted role-to-agent pairs, e.g.
    /// <c>arc.session:other-man=dean|wife=becky</c>. One instance per binding, never generated.</summary>
    public static string InstanceId(string recognizerId, IReadOnlyDictionary<string, string> bindings)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recognizerId);
        ArgumentNullException.ThrowIfNull(bindings);

        var parts = new List<string>(bindings.Count);
        foreach (var pair in bindings)
        {
            parts.Add($"{pair.Key}={pair.Value}");
        }

        parts.Sort(StringComparer.Ordinal);
        return $"{recognizerId}:{string.Join('|', parts)}";
    }

    private static ArcInstance? Find(IReadOnlyList<ArcInstance> existing, string instanceId)
    {
        foreach (var instance in existing)
        {
            if (string.Equals(instance.InstanceId, instanceId, StringComparison.Ordinal))
            {
                return instance;
            }
        }

        return null;
    }

    private static MilestoneUpdate? FindMilestone(IReadOnlyList<MilestoneUpdate> milestones, string recognizerId, string milestoneId)
    {
        foreach (var update in milestones)
        {
            if (string.Equals(update.RecognizerId, recognizerId, StringComparison.Ordinal)
                && string.Equals(update.MilestoneId, milestoneId, StringComparison.Ordinal))
            {
                return update;
            }
        }

        return null;
    }

    private static string? NamedBasin(ArcRecognizerPayload recognizer, SortedDictionary<string, string> bindings, ICelState state)
    {
        foreach (var basin in recognizer.Basins)
        {
            if (Holds(CelParser.Parse(basin.Predicate), bindings, state))
            {
                return basin.Id;
            }
        }

        return null;
    }

    private static bool EpisodeEnded(ArcRecognizerPayload recognizer, SortedDictionary<string, string> bindings, ICelState state)
    {
        if (recognizer.Episode is null)
        {
            return false;
        }

        return Holds(CelParser.Parse(recognizer.Episode.End), bindings, state);
    }

    private static bool Holds(CelExpression expression, SortedDictionary<string, string> bindings, ICelState state)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in bindings)
        {
            values[pair.Key] = pair.Value;
        }

        var value = CelEvaluator.Evaluate(expression, state, values);
        if (value is bool holds)
        {
            return holds;
        }

        throw new DramaConfigurationException(
            "DRAMA-CEL-003",
            $"Kind='ArcRecognizer': expected Bool, got {value.GetType().Name}.");
    }

    /// <summary>
    /// The fact the milestone was recognized on: the latest committed fact of a type the pattern names. The milestone map
    /// is an index for the inspector — recognition itself is re-derived from facts on every pass.
    /// </summary>
    private static string? Evidence(IReadOnlyList<Fact> facts, CelExpression pattern)
    {
        var typeIds = new HashSet<string>(StringComparer.Ordinal);
        CollectFactTypes(pattern, typeIds);
        if (typeIds.Count == 0)
        {
            return null;
        }

        for (var i = facts.Count - 1; i >= 0; i--)
        {
            if (typeIds.Contains(facts[i].FactTypeId))
            {
                return facts[i].FactId;
            }
        }

        return null;
    }

    private static void CollectFactTypes(CelExpression expression, HashSet<string> typeIds)
    {
        switch (expression)
        {
            case CelCall call:
                if (call.Target is CelIdentifier identifier
                    && identifier.Name == "fact"
                    && call.Arguments.Count > 0
                    && call.Arguments[0].Value is CelString factType)
                {
                    typeIds.Add(factType.Value);
                }

                foreach (var argument in call.Arguments)
                {
                    CollectFactTypes(argument.Value, typeIds);
                }

                CollectFactTypes(call.Target, typeIds);
                break;

            case CelMember member:
                CollectFactTypes(member.Target, typeIds);
                break;

            case CelBinary binary:
                CollectFactTypes(binary.Left, typeIds);
                CollectFactTypes(binary.Right, typeIds);
                break;

            case CelUnary unary:
                CollectFactTypes(unary.Operand, typeIds);
                break;

            case CelConditional conditional:
                CollectFactTypes(conditional.Condition, typeIds);
                CollectFactTypes(conditional.WhenTrue, typeIds);
                CollectFactTypes(conditional.WhenFalse, typeIds);
                break;

            case CelList list:
                foreach (var item in list.Items)
                {
                    CollectFactTypes(item, typeIds);
                }

                break;

            case CelObject obj:
                foreach (var field in obj.Fields)
                {
                    CollectFactTypes(field.Value, typeIds);
                }

                break;

            default:
                break;
        }
    }
}
