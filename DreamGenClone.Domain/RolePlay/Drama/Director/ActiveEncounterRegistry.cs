using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Journal;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

public sealed record ActiveEncounter(
    string EncounterId,
    int SceneNumber,
    int OpenedAtStep,
    IReadOnlySet<string> Participants,
    IReadOnlySet<string> ActiveParticipants,
    int FrameRevision);

/// <summary>Pure reconstruction and validation of encounter membership and frame revisions.</summary>
public static class ActiveEncounterRegistry
{
    public const string EncounterIdArgument = "encounterId";
    public const string FrameRevisionArgument = "seq";
    public const string JoinedFactType = "encounter-joined";
    public const string LeftFactType = "encounter-left";

    public static EncounterFrame? ReadCurrentFrame(SelectionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Scene is not { Encounter.IsOpen: true } scene)
        {
            return null;
        }

        if (request.State is not StateCelView view)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                "An open encounter requires a committed StateCelView to read its encounter frame.");
        }

        var encounter = FindByScene(view.State.Facts, scene.Encounter.Number)
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Open encounter {scene.Encounter.Number} has no durable ActiveEncounterRegistry entry.");

        var frameFact = view.State.Facts.LastOrDefault(fact =>
            string.Equals(fact.FactTypeId, EncounterFrame.FactType, StringComparison.Ordinal)
            && fact.Args.TryGetValue(EncounterFrame.Args.Scene, out var sceneNumber)
            && sceneNumber is decimal sceneValue
            && decimal.ToInt32(sceneValue) == encounter.SceneNumber);
        if (frameFact is null
            || !TryText(frameFact, EncounterIdArgument, out var frameEncounterId)
            || !string.Equals(frameEncounterId, encounter.EncounterId, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Open encounter '{encounter.EncounterId}' has no matching revisioned encounter-frame; "
                + "no policy is substituted.");
        }

        return EncounterFrame.FromFact(frameFact)
            ?? throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Open encounter '{encounter.EncounterId}' has an invalid encounter-frame.");
    }

    public static IReadOnlyList<ActiveEncounter> Build(IReadOnlyList<Fact> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var active = new Dictionary<string, EncounterBuilder>(StringComparer.Ordinal);
        var legacyOpen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, SceneBoundary.OpenFactType, StringComparison.Ordinal))
            {
                if (!TryText(fact, EncounterIdArgument, out var encounterId))
                {
                    legacyOpen.Add(LegacyKey(fact));
                    continue;
                }

                var scene = RequiredScene(fact);
                var participants = Participants(fact);
                if (participants.Count < 2)
                {
                    throw Invalid(fact, "An encounter open must name at least two participants.");
                }

                if (active.ContainsKey(encounterId))
                {
                    throw Invalid(fact, $"Encounter '{encounterId}' was opened while already active.");
                }

                ValidateMembership(active.Values, encounterId, participants, fact);
                active.Add(encounterId, new EncounterBuilder(
                    encounterId,
                    scene,
                    fact.StepIndex,
                    participants,
                    participants));
                legacyOpen.Remove(LegacyKey(fact));
                continue;
            }

            if (string.Equals(fact.FactTypeId, SceneBoundary.CloseFactType, StringComparison.Ordinal))
            {
                if (!TryText(fact, EncounterIdArgument, out var encounterId))
                {
                    legacyOpen.Remove(LegacyKey(fact));
                    continue;
                }

                var encounter = RequireActive(active, encounterId, fact);
                if (RequiredScene(fact) != encounter.SceneNumber)
                {
                    throw Invalid(fact, $"Close scene does not match encounter '{encounterId}'.");
                }

                var closeParticipants = Participants(fact).ToHashSet(StringComparer.Ordinal);
                if (!closeParticipants.SetEquals(encounter.Participants))
                {
                    throw Invalid(
                        fact,
                        $"Close participant set does not match encounter '{encounterId}' membership.");
                }

                active.Remove(encounterId);
                continue;
            }

            if (string.Equals(fact.FactTypeId, JoinedFactType, StringComparison.Ordinal))
            {
                var encounterId = RequiredText(fact, EncounterIdArgument);
                var agentId = RequiredText(fact, "agent");
                var encounter = RequireActive(active, encounterId, fact);
                if (!encounter.Participants.Add(agentId))
                {
                    throw Invalid(fact, $"Agent '{agentId}' is already a participant in encounter '{encounterId}'.");
                }

                ValidateMembership(active.Values, encounterId, [agentId], fact);
                encounter.ActiveParticipants.Add(agentId);
                continue;
            }

            if (string.Equals(fact.FactTypeId, LeftFactType, StringComparison.Ordinal))
            {
                var encounterId = RequiredText(fact, EncounterIdArgument);
                var agentId = RequiredText(fact, "agent");
                var encounter = RequireActive(active, encounterId, fact);
                if (!encounter.Participants.Contains(agentId) || !encounter.ActiveParticipants.Remove(agentId))
                {
                    throw Invalid(fact, $"Agent '{agentId}' is not an active participant in encounter '{encounterId}'.");
                }

                continue;
            }

            if (string.Equals(fact.FactTypeId, EncounterFrame.FactType, StringComparison.Ordinal)
                && TryText(fact, EncounterIdArgument, out var frameEncounterId))
            {
                var encounter = RequireActive(active, frameEncounterId, fact);
                var revision = RequiredInteger(fact, FrameRevisionArgument);
                if (revision != encounter.FrameRevision + 1)
                {
                    throw Invalid(
                        fact,
                        $"Frame revision '{revision}' must immediately follow '{encounter.FrameRevision}' "
                        + $"for encounter '{frameEncounterId}'.");
                }

                if (RequiredScene(fact) != encounter.SceneNumber)
                {
                    throw Invalid(fact, $"Frame scene does not match encounter '{frameEncounterId}'.");
                }

                encounter.FrameRevision = revision;
            }
        }

        if (legacyOpen.Count > 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                "An open scene lacks a durable EncounterId; its membership cannot be resolved. "
                + "Close or migrate the legacy scene before continuing.");
        }

        return active.Values
            .Select(builder => builder.ToRecord())
            .OrderBy(encounter => encounter.SceneNumber)
            .ThenBy(encounter => encounter.EncounterId, StringComparer.Ordinal)
            .ToArray();
    }

    public static ActiveEncounter? FindByScene(IReadOnlyList<Fact> facts, int sceneNumber)
        => Build(facts).SingleOrDefault(encounter => encounter.SceneNumber == sceneNumber);

    public static int NextFrameRevision(ActiveEncounter encounter)
    {
        ArgumentNullException.ThrowIfNull(encounter);
        if (encounter.FrameRevision < 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Open encounter '{encounter.EncounterId}' has no revisioned encounter-frame; "
                + "a successor frame cannot be written.");
        }

        return encounter.FrameRevision + 1;
    }

    public static void ValidateMembership(
        IEnumerable<ActiveEncounter> activeEncounters,
        string encounterId,
        IEnumerable<string> participants)
    {
        ArgumentNullException.ThrowIfNull(activeEncounters);
        ArgumentException.ThrowIfNullOrWhiteSpace(encounterId);
        ArgumentNullException.ThrowIfNull(participants);
        foreach (var participant in participants)
        {
            foreach (var active in activeEncounters)
            {
                if (!string.Equals(active.EncounterId, encounterId, StringComparison.Ordinal)
                    && active.ActiveParticipants.Contains(participant))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-003",
                        $"Agent '{participant}' is already active in encounter '{active.EncounterId}' and "
                        + $"cannot join or open encounter '{encounterId}'.");
                }
            }
        }
    }

    private static void ValidateMembership(
        IEnumerable<EncounterBuilder> activeEncounters,
        string encounterId,
        IEnumerable<string> participants,
        Fact fact)
    {
        foreach (var participant in participants)
        {
            foreach (var active in activeEncounters)
            {
                if (!string.Equals(active.EncounterId, encounterId, StringComparison.Ordinal)
                    && active.ActiveParticipants.Contains(participant))
                {
                    throw Invalid(
                        fact,
                        $"Agent '{participant}' is already active in encounter '{active.EncounterId}' and cannot "
                        + $"join or open encounter '{encounterId}'.");
                }
            }
        }
    }

    private static EncounterBuilder RequireActive(
        IReadOnlyDictionary<string, EncounterBuilder> active,
        string encounterId,
        Fact fact)
        => active.TryGetValue(encounterId, out var encounter)
            ? encounter
            : throw Invalid(fact, $"Encounter '{encounterId}' is not active.");

    private static int RequiredScene(Fact fact)
        => RequiredInteger(fact, "scene");

    private static int RequiredInteger(Fact fact, string key)
        => fact.Args.TryGetValue(key, out var raw) && raw is decimal value && value == decimal.Truncate(value)
            ? decimal.ToInt32(value)
            : throw Invalid(fact, $"Argument '{key}' must be an integer.");

    private static string RequiredText(Fact fact, string key)
        => TryText(fact, key, out var value)
            ? value
            : throw Invalid(fact, $"Argument '{key}' is required.");

    private static bool TryText(Fact fact, string key, out string value)
    {
        if (fact.Args.TryGetValue(key, out var raw) && raw is string text && !string.IsNullOrWhiteSpace(text))
        {
            value = text;
            return true;
        }

        value = string.Empty;
        return false;
    }

    private static IReadOnlyList<string> Participants(Fact fact)
    {
        var result = new List<string>();
        for (var index = 0; index < 26; index++)
        {
            var key = ((char)('a' + index)).ToString();
            if (!fact.Args.TryGetValue(key, out var raw))
            {
                if (index < 2)
                {
                    continue;
                }

                break;
            }

            if (raw is not string participant || string.IsNullOrWhiteSpace(participant))
            {
                throw Invalid(fact, $"Participant argument '{key}' must be a non-empty agent id.");
            }

            if (result.Contains(participant, StringComparer.Ordinal))
            {
                throw Invalid(fact, $"Participant '{participant}' is repeated.");
            }

            result.Add(participant);
        }

        return result;
    }

    private static string LegacyKey(Fact fact)
    {
        var participants = Participants(fact);
        return RequiredScene(fact).ToString(System.Globalization.CultureInfo.InvariantCulture)
            + ":" + string.Join("|", participants.OrderBy(value => value, StringComparer.Ordinal));
    }

    private static DramaConfigurationException Invalid(Fact fact, string detail)
        => new(
            "DRAMA-CFG-003",
            $"Invalid encounter lifecycle fact '{fact.FactTypeId}' id='{fact.FactId}' at step {fact.StepIndex}: {detail}");

    private sealed class EncounterBuilder(
        string encounterId,
        int sceneNumber,
        int openedAtStep,
        IEnumerable<string> participants,
        IEnumerable<string> activeParticipants)
    {
        public string EncounterId { get; } = encounterId;
        public int SceneNumber { get; } = sceneNumber;
        public int OpenedAtStep { get; } = openedAtStep;
        public HashSet<string> Participants { get; } = new(participants, StringComparer.Ordinal);
        public HashSet<string> ActiveParticipants { get; } = new(activeParticipants, StringComparer.Ordinal);
        public int FrameRevision { get; set; } = -1;

        public ActiveEncounter ToRecord()
            => new(
                EncounterId,
                SceneNumber,
                OpenedAtStep,
                new HashSet<string>(Participants, StringComparer.Ordinal),
                new HashSet<string>(ActiveParticipants, StringComparer.Ordinal),
                FrameRevision);
    }
}
