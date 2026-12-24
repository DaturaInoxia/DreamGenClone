using System.Collections.Frozen;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

public sealed record ActiveEncounter(
    EncounterId EncounterId,
    int SceneNumber,
    int OpenedAtStep,
    EncounterFrame Frame,
    EncounterParticipantSet Participants,
    int ActsLanded,
    IReadOnlySet<string> FinishedOtherManIds,
    IReadOnlyDictionary<string, OpenAct> OpenActByMan);

/// <summary>Resolves every currently open encounter from its committed, encounter-keyed journal facts.</summary>
public static class ActiveEncounterRegistry
{
    public const string JoinedFactType = "encounter-joined";

    public const string LeftFactType = "encounter-left";

    /// <summary>
    /// Validates a committed v2 journal transition using the same lifecycle fold consumed by encounter selection.
    /// Legacy facts without durable ids are intentionally excluded: they remain readable as v1 replay history but are
    /// never upgraded or rewritten by this validator.
    /// </summary>
    public static IReadOnlyList<ActiveEncounter> ValidateCommittedState(
        IReadOnlyList<Fact> facts,
        IReadOnlyDictionary<string, AgentRuntime> agents,
        int headStepIndex,
        int maxOtherMen,
        EncounterId expectedEncounterId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(expectedEncounterId);

        var lifecycleFacts = facts
            .Where(IsLifecycleFact)
            .Where(fact => fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var value)
                && value is string)
            .ToList();
        if (!lifecycleFacts.Any(fact => string.Equals(
            EncounterIdValue(fact),
            expectedEncounterId.Value,
            StringComparison.Ordinal)))
        {
            throw Invalid(
                $"Committed plan encounter '{expectedEncounterId.Value}' has no matching scene lifecycle fact.");
        }

        var husbandRoles = new SortedDictionary<string, EncounterHusbandRole>(StringComparer.Ordinal);
        var husbands = agents.Values
            .Where(agent => string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal))
            .ToList();
        if (husbands.Count > 1)
        {
            throw Invalid($"Encounter validation found {husbands.Count} husband-role agents.");
        }

        foreach (var fact in lifecycleFacts.Where(fact =>
            string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal)))
        {
            var id = RequiredEncounterId(fact);
            var frame = EncounterFrame.LatestFor(lifecycleFacts, id);
            if (frame?.Axes is not { } axes)
            {
                throw Invalid($"Open encounter '{id.Value}' requires an encounter-frame with resolved axes.");
            }

            husbandRoles[id.Value] = axes.HusbandRole;
        }

        return Build(lifecycleFacts, agents, headStepIndex, maxOtherMen, husbandRoles);
    }

    public static IReadOnlyList<ActiveEncounter> Build(
        IReadOnlyList<Fact> facts,
        IReadOnlyDictionary<string, AgentRuntime> agents,
        int headStepIndex,
        int maxOtherMen,
        IReadOnlyDictionary<string, EncounterHusbandRole> husbandRolesByEncounter)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(husbandRolesByEncounter);
        if (headStepIndex < 0)
        {
            throw Invalid($"Head step '{headStepIndex}' must be non-negative.");
        }

        if (maxOtherMen < 1)
        {
            throw Invalid($"Configured maximum other-man count '{maxOtherMen}' must be positive.");
        }

        var committedFacts = facts
            .Select((fact, appendIndex) => (Fact: fact, AppendIndex: appendIndex))
            .Where(item => item.Fact.StepIndex <= headStepIndex)
            .OrderBy(item => item.Fact.StepIndex)
            .ThenBy(item => LifecycleOrder(item.Fact))
            .ThenBy(item => item.AppendIndex)
            .Select(item => item.Fact)
            .ToList();
        var records = new Dictionary<EncounterId, EncounterRecord>();
        var membershipChanges = new Dictionary<EncounterId, List<(int Step, int Sequence)>>();
        for (var index = 0; index < committedFacts.Count; index++)
        {
            var fact = committedFacts[index];

            if (string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal))
            {
                var id = RequiredEncounterId(fact);
                var sceneNumber = SceneNumber(fact);
                if (id != EncounterId.ForOpening(fact.StepIndex, sceneNumber))
                {
                    throw Invalid(
                        $"Fact '{fact.FactId}' opens scene {sceneNumber} at step {fact.StepIndex} with mismatched "
                        + $"encounter id '{id.Value}'.");
                }

                if (records.ContainsKey(id))
                {
                    throw Invalid($"Encounter id '{id.Value}' is opened more than once.");
                }

                var participantIds = ParticipantIds(fact);
                var participants = CreateParticipants(
                    id,
                    participantIds,
                    agents,
                    maxOtherMen,
                    husbandRolesByEncounter);
                records.Add(id, new EncounterRecord(id, sceneNumber, fact.StepIndex, participants));
                membershipChanges.Add(id, []);
                continue;
            }

            if (string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal))
            {
                var id = RequiredEncounterId(fact);
                if (!records.TryGetValue(id, out var closing) || !closing.IsOpen)
                {
                    throw Invalid($"Fact '{fact.FactId}' closes unknown or already closed encounter '{id.Value}'.");
                }

                if (SceneNumber(fact) != closing.SceneNumber)
                {
                    throw Invalid(
                        $"Fact '{fact.FactId}' scene does not match encounter '{id.Value}' scene "
                        + $"{closing.SceneNumber}.");
                }

                closing.IsOpen = false;
                continue;
            }

            if (string.Equals(fact.FactTypeId, JoinedFactType, StringComparison.Ordinal)
                || string.Equals(fact.FactTypeId, LeftFactType, StringComparison.Ordinal))
            {
                var id = RequiredEncounterId(fact);
                if (!records.TryGetValue(id, out var record) || !record.IsOpen)
                {
                    throw Invalid($"Fact '{fact.FactId}' mutates unknown or closed encounter '{id.Value}'.");
                }

                if (SceneNumber(fact) != record.SceneNumber)
                {
                    throw Invalid(
                        $"Fact '{fact.FactId}' scene does not match encounter '{id.Value}' scene {record.SceneNumber}.");
                }

                var agentId = RequiredText(fact, "agent");
                if (!agents.TryGetValue(agentId, out var agent))
                {
                    throw Invalid($"Fact '{fact.FactId}' names missing agent '{agentId}'.");
                }

                var active = record.Participants.ActiveOtherManIds.ToHashSet(StringComparer.Ordinal);
                var finished = record.Participants.FinishedOtherManIds.ToHashSet(StringComparer.Ordinal);
                var departed = record.Participants.DepartedOtherManIds.ToHashSet(StringComparer.Ordinal);
                var closesAtStep = facts.Any(candidate =>
                    string.Equals(candidate.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal)
                    && candidate.StepIndex == fact.StepIndex
                    && RequiredEncounterId(candidate) == id);
                if (string.Equals(fact.FactTypeId, JoinedFactType, StringComparison.Ordinal))
                {
                    var byId = RequiredText(fact, "by");
                    _ = RequiredText(fact, "path");
                    if (!string.Equals(byId, record.Participants.WifeId, StringComparison.Ordinal))
                    {
                        throw Invalid(
                            $"Fact '{fact.FactId}' must name encounter wife '{record.Participants.WifeId}' as joiner.");
                    }

                    if (!DramaRoles.IsOtherMan(agent.Role)
                        || active.Contains(agentId)
                        || finished.Contains(agentId)
                        || departed.Contains(agentId)
                        || record.Participants.ThirdParticipantIds.Contains(agentId)
                        || string.Equals(agentId, record.Participants.WifeId, StringComparison.Ordinal)
                        || string.Equals(agentId, record.Participants.HusbandId, StringComparison.Ordinal))
                    {
                        throw Invalid($"Fact '{fact.FactId}' cannot add agent '{agentId}' to encounter '{id.Value}'.");
                    }

                    active.Add(agentId);
                }
                else
                {
                    if (!active.Remove(agentId))
                    {
                        throw Invalid($"Fact '{fact.FactId}' cannot remove inactive other man '{agentId}'.");
                    }

                    departed.Add(agentId);
                }

                if (active.Count == 0 && record.IsOpen && !closesAtStep)
                {
                    throw Invalid(
                        $"Fact '{fact.FactId}' leaves encounter '{id.Value}' open with no active other man.");
                }

                record.Participants = record.Participants.WithMembership(active, finished, departed);
                if (!closesAtStep)
                {
                    membershipChanges[id].Add((fact.StepIndex, 0));
                }
                continue;
            }

            if (string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal)
                || string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
                || string.Equals(fact.FactTypeId, EncounterFrame.FactType, StringComparison.Ordinal))
            {
                if (fact.Args.TryGetValue(EncounterFrame.Args.Scene, out var sceneValue)
                    && sceneValue is decimal scene
                    && scene > 0m)
                {
                    _ = RequiredEncounterId(fact);
                }
            }

            if (string.Equals(fact.FactTypeId, EncounterFrame.FactType, StringComparison.Ordinal))
            {
                var id = RequiredEncounterId(fact);
                if (!records.TryGetValue(id, out var record))
                {
                    throw Invalid($"Frame fact '{fact.FactId}' references unknown encounter '{id.Value}'.");
                }

                if (SceneNumber(fact) != record.SceneNumber)
                {
                    throw Invalid($"Frame fact '{fact.FactId}' scene does not match encounter '{id.Value}'.");
                }

                var frame = EncounterFrame.FromFact(fact)!;
                if (frame.MaterialChangeSeq is not { } revision || revision < 0)
                {
                    throw Invalid($"Frame fact '{fact.FactId}' has no valid material-change revision.");
                }

                if (revision == 0 && fact.StepIndex == record.OpenedAtStep)
                {
                    if (record.HasOpeningFrame)
                    {
                        throw Invalid($"Encounter '{id.Value}' has more than one revision-0 opening frame.");
                    }

                    record.HasOpeningFrame = true;
                }
                else
                {
                    if (revision != record.FrameRevision + 1)
                    {
                        throw Invalid(
                            $"Frame fact '{fact.FactId}' revision {revision} does not succeed revision "
                            + $"{record.FrameRevision} for encounter '{id.Value}'.");
                    }

                    record.FrameRevision = revision;
                }
            }

            if (string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal)
                && fact.Truth
                && string.Equals(fact.Provenance, StateCommitter.Provenance, StringComparison.Ordinal))
            {
                var id = RequiredEncounterId(fact);
                if (!records.TryGetValue(id, out var record))
                {
                    throw Invalid($"Act fact '{fact.FactId}' references unknown encounter '{id.Value}'.");
                }

                if (SceneNumber(fact) != record.SceneNumber)
                {
                    throw Invalid($"Act fact '{fact.FactId}' scene does not match encounter '{id.Value}'.");
                }

                if (record.IsOpen)
                {
                    EncounterBudgetAccountant.RecordStepCost(
                        record.ActStepCosts,
                        fact,
                        $"encounter '{id.Value}'");
                }
            }
            else if (string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal)
                && fact.Truth
                && !IsInActFinish(fact))
            {
                var id = RequiredEncounterId(fact);
                if (!records.TryGetValue(id, out var record))
                {
                    throw Invalid($"Finish fact '{fact.FactId}' references unknown encounter '{id.Value}'.");
                }

                if (SceneNumber(fact) != record.SceneNumber)
                {
                    throw Invalid($"Finish fact '{fact.FactId}' scene does not match encounter '{id.Value}'.");
                }

                if (record.IsOpen)
                {
                    var finisher = RequiredText(fact, "a");
                    if (record.Participants.ActiveOtherManIds.Contains(finisher))
                    {
                        record.Participants = record.Participants.WithMembership(
                            record.Participants.ActiveOtherManIds.Where(id => id != finisher),
                            record.Participants.FinishedOtherManIds.Append(finisher),
                            record.Participants.DepartedOtherManIds);
                    }
                }
            }
        }

        var result = new List<ActiveEncounter>();
        foreach (var record in records.Values.Where(item => item.IsOpen).OrderBy(item => item.SceneNumber))
        {
            var openingFrame = committedFacts
                .Where(fact => string.Equals(fact.FactTypeId, EncounterFrame.FactType, StringComparison.Ordinal)
                    && string.Equals(EncounterIdValue(fact), record.EncounterId.Value, StringComparison.Ordinal)
                    && fact.StepIndex == record.OpenedAtStep)
                .Select(EncounterFrame.FromFact)
                .Where(candidate => candidate is not null)
                .Select(candidate => candidate!)
                .FirstOrDefault(candidate => candidate.MaterialChangeSeq == 0)
                ?? throw Invalid($"Encounter '{record.EncounterId.Value}' opens without revision-0 frame.");
            if (openingFrame.SceneNumber != record.SceneNumber
                || openingFrame.EncounterNumber != record.SceneNumber)
            {
                throw Invalid(
                    $"Opening frame for encounter '{record.EncounterId.Value}' must match scene {record.SceneNumber}.");
            }

            var frame = EncounterFrame.LatestFor(committedFacts, record.EncounterId)
                ?? throw Invalid($"Open encounter '{record.EncounterId.Value}' has no encounter frame.");
            if (frame.SceneNumber != record.SceneNumber
                || frame.EncounterNumber != record.SceneNumber
                || frame.MaterialChangeSeq is not { } revision)
            {
                throw Invalid($"Latest frame for encounter '{record.EncounterId.Value}' has invalid identity/revision.");
            }

            if (revision != record.FrameRevision)
            {
                throw Invalid(
                    $"Latest frame revision {revision} for encounter '{record.EncounterId.Value}' does not match "
                    + $"its {record.FrameRevision} committed membership change(s).");
            }

            var changes = membershipChanges[record.EncounterId]
                .GroupBy(change => change.Step)
                .ToList();
            foreach (var changeGroup in changes)
            {
                var successorCount = committedFacts
                    .Where(fact => string.Equals(fact.FactTypeId, EncounterFrame.FactType, StringComparison.Ordinal)
                        && string.Equals(EncounterIdValue(fact), record.EncounterId.Value, StringComparison.Ordinal)
                        && fact.StepIndex == changeGroup.Key)
                    .Select(EncounterFrame.FromFact)
                    .Where(candidate => candidate is not null)
                    .Select(candidate => candidate!)
                    .Count(candidate => candidate.MaterialChangeSeq > 0
                        && (candidate.Axes is not null || candidate.RouteCompletedAtStep != changeGroup.Key));
                if (successorCount < changeGroup.Count())
                {
                    throw Invalid(
                        $"Encounter '{record.EncounterId.Value}' has {changeGroup.Count()} membership changes at step "
                        + $"{changeGroup.Key} but {successorCount} corresponding successor frame(s).");
                }
            }

            var participants = record.Participants;
            var openActs = new SortedDictionary<string, OpenAct>(StringComparer.Ordinal);
            var scopedFacts = committedFacts.Where(fact => string.Equals(
                EncounterIdValue(fact),
                record.EncounterId.Value,
                StringComparison.Ordinal)).ToList();
            foreach (var otherId in participants.ActiveOtherManIds)
            {
                if (ActContinuity.Open(scopedFacts, participants.WifeId, otherId) is { } openAct)
                {
                    openActs[otherId] = openAct;
                }
            }

            result.Add(new ActiveEncounter(
                record.EncounterId,
                record.SceneNumber,
                record.OpenedAtStep,
                frame,
                participants,
                EncounterBudgetAccountant.SumValues(record.ActStepCosts),
                participants.FinishedOtherManIds.ToFrozenSet(StringComparer.Ordinal),
                openActs));
        }

        EnsureNoOverlappingActiveParticipants(result);
        return result;
    }

    private static EncounterParticipantSet CreateParticipants(
        EncounterId id,
        IReadOnlyList<string> participantIds,
        IReadOnlyDictionary<string, AgentRuntime> agents,
        int maxOtherMen,
        IReadOnlyDictionary<string, EncounterHusbandRole> husbandRolesByEncounter)
    {
        if (!husbandRolesByEncounter.TryGetValue(id.Value, out var husbandRole))
        {
            throw Invalid($"Encounter '{id.Value}' has no resolved husband role.");
        }

        var participants = participantIds.Select(agentId =>
        {
            if (!agents.TryGetValue(agentId, out var agent))
            {
                throw Invalid($"Encounter '{id.Value}' references missing agent '{agentId}'.");
            }

            return agent;
        }).ToList();
        var wifeIds = participants
            .Where(agent => string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal))
            .Select(agent => agent.AgentId)
            .ToList();
        if (wifeIds.Count != 1)
        {
            throw Invalid($"Encounter '{id.Value}' must name exactly one wife; found {wifeIds.Count}.");
        }

        var husbandIds = agents.Values
            .Where(agent => string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal))
            .Select(agent => agent.AgentId)
            .ToList();
        if (husbandIds.Count > 1)
        {
            throw Invalid($"Encounter '{id.Value}' has multiple husband-role agents.");
        }

        var husbandId = husbandIds.SingleOrDefault();
        var husbandIsParticipant = husbandId is not null && participantIds.Contains(husbandId, StringComparer.Ordinal);
        if (husbandRole == EncounterHusbandRole.Participant != husbandIsParticipant)
        {
            throw Invalid($"Encounter '{id.Value}' husband role conflicts with its participant facts.");
        }

        var others = participants
            .Where(agent => DramaRoles.IsOtherMan(agent.Role))
            .Select(agent => agent.AgentId)
            .ToList();
        var third = participants
            .Where(agent => !string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal)
                && !DramaRoles.IsOtherMan(agent.Role)
                && !string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal))
            .Select(agent => agent.AgentId)
            .ToList();

        return new EncounterParticipantSet(
            wifeIds[0],
            others,
            [],
            [],
            husbandRole,
            husbandId,
            third,
            maxOtherMen);
    }

    public static IReadOnlyList<string> ParticipantIds(Fact fact)
    {
        if (fact.Args.TryGetValue("participants", out var raw))
        {
            if (raw is not string text)
                throw Invalid($"Fact '{fact.FactId}' participants must be a canonical semicolon-separated string.");
            var declared = text.Split(';').ToList();
            if (declared.Count < 2 || declared.Any(string.IsNullOrWhiteSpace)
                || declared.Distinct(StringComparer.Ordinal).Count() != declared.Count)
                throw Invalid($"Fact '{fact.FactId}' has invalid encounter participants '{text}'.");
            return declared;
        }
        var ids = new List<string>();
        for (var code = (int)'a'; code <= (int)'z'; code++)
        {
            var key = ((char)code).ToString();
            if (fact.Args.TryGetValue(key, out var value) && value is string agentId)
            {
                if (string.IsNullOrWhiteSpace(agentId) || ids.Contains(agentId, StringComparer.Ordinal))
                {
                    throw Invalid($"Fact '{fact.FactId}' has an empty or duplicate participant '{agentId}'.");
                }

                ids.Add(agentId);
            }
        }

        if (ids.Count < 2)
        {
            throw Invalid($"Fact '{fact.FactId}' must name at least two encounter participants.");
        }

        return ids;
    }

    private static EncounterId RequiredEncounterId(Fact fact)
    {
        var value = RequiredText(fact, EncounterFrame.Args.Encounter);
        var id = EncounterId.Parse(value);
        if (fact.Args.TryGetValue(EncounterFrame.Args.Scene, out var rawScene)
            && rawScene is decimal scene
            && scene > 0m
            && scene != decimal.Truncate(scene))
        {
            throw Invalid($"Fact '{fact.FactId}' has a non-integral scene number '{scene}'.");
        }

        return id;
    }

    private static string? EncounterIdValue(Fact fact)
        => fact.Args.TryGetValue(EncounterFrame.Args.Encounter, out var value) && value is string id
            ? id
            : null;

    private static int SceneNumber(Fact fact)
    {
        if (!fact.Args.TryGetValue(EncounterFrame.Args.Scene, out var value)
            || value is not decimal number
            || number < 1m
            || number != decimal.Truncate(number)
            || number > int.MaxValue)
        {
            throw Invalid($"Fact '{fact.FactId}' has no valid positive integral scene number.");
        }

        return (int)number;
    }

    private static string RequiredText(Fact fact, string key)
        => fact.Args.TryGetValue(key, out var value) && value is string text && !string.IsNullOrWhiteSpace(text)
            ? text
            : throw Invalid($"Fact '{fact.FactId}' requires non-empty '{key}'.");

    private static bool IsInActFinish(Fact fact)
        => fact.Args.TryGetValue("in-act", out var value) && value is decimal numeric && numeric == 1m;

    private static bool IsLifecycleFact(Fact fact)
        => string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal)
            || string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal)
            || string.Equals(fact.FactTypeId, JoinedFactType, StringComparison.Ordinal)
            || string.Equals(fact.FactTypeId, LeftFactType, StringComparison.Ordinal)
            || string.Equals(fact.FactTypeId, EncounterFrame.FactType, StringComparison.Ordinal)
            || string.Equals(fact.FactTypeId, SceneBoundary.IntimacyStepFactType, StringComparison.Ordinal)
            || string.Equals(fact.FactTypeId, SceneBoundary.FinishFactType, StringComparison.Ordinal);

    private static int LifecycleOrder(Fact fact)
    {
        if (string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal))
        {
            return 0;
        }

        if (string.Equals(fact.FactTypeId, EncounterFrame.FactType, StringComparison.Ordinal))
        {
            var revision = fact.Args.TryGetValue(EncounterFrame.Args.MaterialChangeSeq, out var rawRevision)
                && rawRevision is decimal numeric
                ? (int)numeric
                : -1;
            return revision == 0 ? 1 : 3;
        }

        if (string.Equals(fact.FactTypeId, JoinedFactType, StringComparison.Ordinal)
            || string.Equals(fact.FactTypeId, LeftFactType, StringComparison.Ordinal))
        {
            return 2;
        }

        if (string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal))
        {
            return 4;
        }

        return 4;
    }

    private static void EnsureNoOverlappingActiveParticipants(IReadOnlyList<ActiveEncounter> encounters)
    {
        var owners = new Dictionary<string, EncounterId>(StringComparer.Ordinal);
        foreach (var encounter in encounters)
        {
            foreach (var participantId in encounter.Participants.InnerCircleAgentIds)
            {
                if (owners.TryGetValue(participantId, out var existing))
                {
                    throw Invalid(
                        $"Agent '{participantId}' is active in both encounters '{existing.Value}' and "
                        + $"'{encounter.EncounterId.Value}'.");
                }

                owners.Add(participantId, encounter.EncounterId);
            }
        }
    }

    private static DramaConfigurationException Invalid(string detail) => new("DRAMA-CFG-003", detail);

    private sealed class EncounterRecord(
        EncounterId encounterId,
        int sceneNumber,
        int openedAtStep,
        EncounterParticipantSet participants)
    {
        public EncounterId EncounterId { get; } = encounterId;

        public int SceneNumber { get; } = sceneNumber;

        public int OpenedAtStep { get; } = openedAtStep;

        public EncounterParticipantSet Participants { get; set; } = participants;

        public bool IsOpen { get; set; } = true;

        public int FrameRevision { get; set; }

        public bool HasOpeningFrame { get; set; }

        public Dictionary<int, int> ActStepCosts { get; } = [];
    }
}
