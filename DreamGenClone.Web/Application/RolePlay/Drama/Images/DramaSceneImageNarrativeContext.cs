using System.Text.Json;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Projection;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Images;

/// <summary>
/// B-170 T-S2-42 / DATA-MODEL 9.3: the Drama implementation of <see cref="ISceneImageNarrativeContext"/>. The committed
/// step recorded its intensity rung in <c>StepPlan.Rung</c>; this reads that rung's pinned catalog payload and returns
/// <c>IntensityRung.imageNarrativePhase</c>, the explicit compatibility value the image pipeline expects for a Drama
/// session. It never references the legacy role-play narrative-phase enum (I-10); the image handler parses the name.
/// </summary>
public sealed class DramaSceneImageNarrativeContext : ISceneImageNarrativeContext
{
    private readonly IDramaSessionStore _sessions;
    private readonly IDramaJournalStore _journal;
    private readonly IDramaCatalogStore _catalog;

    public DramaSceneImageNarrativeContext(
        IDramaSessionStore sessions,
        IDramaJournalStore journal,
        IDramaCatalogStore catalog)
    {
        _sessions = sessions;
        _journal = journal;
        _catalog = catalog;
    }

    public async Task<string> GetExplicitnessPhaseNameAsync(
        string sessionId,
        string interactionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(interactionId);

        if (!DramaProjectionIds.TryGetStepId(interactionId, out var stepId))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{sessionId}' interaction '{interactionId}' is not a Drama projection interaction; its "
                + "explicitness phase cannot be resolved.");
        }

        var step = await _journal.LoadStepAsync(sessionId, stepId, cancellationToken);
        if (step is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{sessionId}' interaction '{interactionId}' names step '{stepId}', but that step is not in the "
                + "journal.");
        }

        if (step.Status != DramaStepStatus.Committed)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{sessionId}' step '{stepId}' is {step.Status}; only a committed step has an image-explicitness "
                + "rung.");
        }

        if (step.PlanJson is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{sessionId}' step '{stepId}' has no StepPlan, so its intensity rung is unknown.");
        }

        var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson, DramaJson.Options);
        if (plan is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{sessionId}' step '{stepId}' has an unreadable StepPlan.");
        }

        var session = await _sessions.GetSessionAsync(sessionId, cancellationToken);
        if (session is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Drama session '{sessionId}' does not exist; its explicitness rung cannot be resolved.");
        }

        var pinned = ParsePinned(session);
        if (!pinned.TryGetValue(CatalogKinds.IntensityRung, out var rungVersions))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Required catalog entry is missing: Kind='{CatalogKinds.IntensityRung}', Session='{sessionId}'. The "
                + "session's pinned catalog names no intensity rung.");
        }

        IntensityRung? resolved = null;
        string? resolvedEntryId = null;
        foreach (var pair in rungVersions)
        {
            var entry = await FindPinnedVersionAsync(pair.Key, pair.Value, cancellationToken);
            if (entry is null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-001",
                    $"Session '{sessionId}' pins {CatalogKinds.IntensityRung}/{pair.Key} at version {pair.Value}, but "
                    + "that catalog version does not exist.");
            }

            var payload = PayloadSchemaValidator.Validate(CatalogKinds.IntensityRung, entry.EntryId, entry.PayloadJson);
            if (payload is not IntensityRung rung)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='{CatalogKinds.IntensityRung}', EntryId='{entry.EntryId}': payload is not an IntensityRung.");
            }

            if (rung.Rung != plan.Rung)
            {
                continue;
            }

            if (resolved is not null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Session '{sessionId}' pins more than one {CatalogKinds.IntensityRung} entry for rung {plan.Rung}; "
                    + "exactly one is required.");
            }

            resolved = rung;
            resolvedEntryId = entry.EntryId;
        }

        if (resolved is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Required catalog entry is missing: Kind='{CatalogKinds.IntensityRung}', Rung='{plan.Rung}' for "
                + $"session '{sessionId}'.");
        }

        if (string.IsNullOrWhiteSpace(resolved.ImageNarrativePhase))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{CatalogKinds.IntensityRung}', EntryId='{resolvedEntryId}' field 'imageNarrativePhase': "
                + "required; the image pipeline needs the rung's explicitness phase.");
        }

        if (!SceneImageNarrativePhaseNames.IsDeclaredName(resolved.ImageNarrativePhase))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='{CatalogKinds.IntensityRung}', EntryId='{resolvedEntryId}' field 'imageNarrativePhase': "
                + $"'{resolved.ImageNarrativePhase}' is not a declared narrative-phase name.");
        }

        return resolved.ImageNarrativePhase;
    }

    private async Task<DramaCatalogEntry?> FindPinnedVersionAsync(
        string entryId,
        int version,
        CancellationToken cancellationToken)
    {
        var history = await _catalog.GetHistoryAsync(CatalogKinds.IntensityRung, entryId, cancellationToken);
        foreach (var entry in history)
        {
            if (entry.Version == version)
            {
                return entry;
            }
        }

        return null;
    }

    private static SortedDictionary<string, SortedDictionary<string, int>> ParsePinned(DramaSessionRecord session)
    {
        var pinned = JsonSerializer.Deserialize<SortedDictionary<string, SortedDictionary<string, int>>>(
            session.PinnedCatalogJson,
            DramaJson.Options);
        if (pinned is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Session '{session.SessionId}' has no readable PinnedCatalogJson; its explicitness rung cannot be resolved.");
        }

        return pinned;
    }
}
