using System.Text.Json;
using DreamGenClone.Application.RolePlay;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Journal;
using DreamGenClone.Web.Application.RolePlay.Drama.Projection;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Images;

/// <summary>
/// D-135 section 3.7: the Drama implementation of <see cref="ISceneImageWardrobeContext"/>. It maps a projected
/// interaction id to the committed step that produced it (the same <see cref="DramaProjectionIds"/> mapping the
/// explicitness port uses), replays the journal to that step, and folds the garment facts into per-character state of
/// dress. The authored wardrobe prose is joined from the session's pinned setup, so the studio knows what each garment
/// IS without a second wardrobe read.
/// </summary>
public sealed class DramaSceneImageWardrobeContext : ISceneImageWardrobeContext
{
    private readonly IDramaSessionStore _sessions;
    private readonly IDramaJournalStore _journal;
    private readonly DramaReplayer _replayer;

    public DramaSceneImageWardrobeContext(
        IDramaSessionStore sessions,
        IDramaJournalStore journal,
        DramaReplayer replayer)
    {
        _sessions = sessions;
        _journal = journal;
        _replayer = replayer;
    }

    public async Task<IReadOnlyList<SceneImageWardrobeState>?> GetWornStateAsync(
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
                $"Session '{sessionId}' interaction '{interactionId}' is not a Drama projection interaction; its wardrobe "
                + "state cannot be resolved.");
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
                $"Session '{sessionId}' step '{stepId}' is {step.Status}; only a committed step has a wardrobe state.");
        }

        var replay = await _replayer.ReplayToAsync(sessionId, step.StepIndex, cancellationToken);
        var session = await _sessions.GetSessionAsync(sessionId, cancellationToken);
        if (session is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Drama session '{sessionId}' does not exist; its wardrobe state cannot be resolved.");
        }

        var setup = ParseSetup(session);
        var folded = WardrobeStateFold.Build(replay.State.Facts, setup);

        var states = new List<SceneImageWardrobeState>(replay.State.Agents.Count);
        foreach (var agent in replay.State.Agents.Values)
        {
            if (!agent.Principal)
            {
                continue;
            }

            var worn = WardrobeStateFold.For(folded, agent.AgentId);
            var articles = new List<SceneImageWardrobeArticle>(worn.Articles.Count);
            foreach (var article in worn.Articles)
            {
                articles.Add(new SceneImageWardrobeArticle(
                    article.Article,
                    article.Garment,
                    article.Detail,
                    article.State.ToString(),
                    article.Description));
            }

            states.Add(new SceneImageWardrobeState(agent.AgentId, agent.DisplayName, articles));
        }

        return states;
    }

    private static ScenarioSetup ParseSetup(DramaSessionRecord session)
    {
        if (string.IsNullOrWhiteSpace(session.ResolvedSetupJson))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Drama session '{session.SessionId}' has no resolved scenario setup; its wardrobe prose cannot be "
                + "resolved.");
        }

        var setup = JsonSerializer.Deserialize<ScenarioSetup>(session.ResolvedSetupJson, DramaJson.Options);
        if (setup is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Drama session '{session.SessionId}' has an unreadable resolved scenario setup.");
        }

        return setup;
    }
}
