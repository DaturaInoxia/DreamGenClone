using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors.Previews;

/// <summary>
/// One gathered candidate of the eligible-now preview: whether it is eligible, every predicate that failed, its role
/// binding, the four salience terms, and whether this run drew it (EDITORS-S2 section 3 row 1).
/// </summary>
public sealed record EligibleNowCandidate(
    string StoryletId,
    string StoryletLabel,
    bool Eligible,
    IReadOnlyList<string> Failed,
    IReadOnlyDictionary<string, string> Bindings,
    decimal IntentionStrength,
    decimal Interest,
    decimal EnvelopeFit,
    decimal TendencyBias,
    decimal Salience,
    bool Drawn);

/// <summary>
/// The eligible-now report over one snapshot: every candidate the selector gathered, in ordinal id order, plus the
/// storylet it drew (if any). "Nothing is eligible" is a normal result (no candidate is eligible, nothing drawn).
/// </summary>
public sealed record EligibleNowResult(
    IReadOnlyList<EligibleNowCandidate> Candidates,
    string? DrawnStoryletId,
    string? DrawnStoryletLabel)
{
    /// <summary>True when at least one candidate passed every predicate.</summary>
    public bool AnyEligible
    {
        get
        {
            foreach (var candidate in Candidates)
            {
                if (candidate.Eligible)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

/// <summary>
/// B-170 T-S2-48 / EDITORS-S2 section 3 row 1: "against a chosen session's latest snapshot: eligible or not, and which
/// predicate failed for each candidate binding". It runs the real selector (<see cref="StoryletSelector.TrySelect"/>)
/// over the snapshot, so the preview cannot disagree with the engine: the same eligibility, the same salience terms, and
/// the same draw. A normal empty moment (nothing eligible, nothing selectable) returns an empty report — only a
/// misconfigured catalog or state throws, with its named diagnostic.
/// </summary>
public sealed class EligibleNowPreview
{
    public EligibleNowResult Run(DramaPreviewSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.PlacementPolicy is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.placement is required for preview selection; affair placement house multipliers have no code defaults.");
        }

        if (snapshot.FinishPolicy is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.finish is required for preview selection; finish heat and refractory policy has no code defaults.");
        }

        if (snapshot.PostEncounterPolicy is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "EngineSettings.postEncounter is required for preview selection; post-encounter window bounds have no code defaults.");
        }

        var state = snapshot.State;
        var view = snapshot.View();
        var agents = DramaStepPlanner.OrderParticipants(snapshot.Setup, state.Agents.Values.ToList());
        var intentions = IntentionCalculator.Compute(agents, snapshot.Storylets, view);
        var window = IntensityExecutor.PermittedWindow(snapshot.Timeframe, state.Clock.Minute, snapshot.Settings.Intensity);
        var affairAmbient = AffairPlacement.Ambient(
            agents,
            window: null,
            traffic: null,
            concealment: ConcealmentState.InForce(state),
            placement: snapshot.PlacementPolicy);

        var selectionRequest = new SelectionRequest(
            snapshot.SelectableStorylets(),
            agents,
            intentions,
            view,
            state.Cooldowns,
            snapshot.BoundaryRules,
            snapshot.Tendencies,
            snapshot.Settings,
            snapshot.TendencyInfluenceCap,
            window,
            snapshot.ScenarioId,
            null,
            state.StepIndex,
            snapshot.SessionSeed,
            snapshot.DrawIndex(StoryletSelector.SelectStream),
            snapshot.DrawIndex(StoryletSelector.TiebreakStream),
            snapshot.Locations,
            Affair: affairAmbient,
            AdvanceResponsePolicy: snapshot.AdvanceResponsePolicy,
            FinishPolicy: snapshot.FinishPolicy,
            Setup: snapshot.Setup,
            AgentTiebreakDrawIndex: snapshot.DrawIndex(AgentPolicy.TiebreakStream));
        var outcome = DramaStepPlanner.PlanStep(new DramaStepPlanningInput(
            selectionRequest,
            snapshot.Storylets,
            snapshot.Setup,
            AgentDirected: true,
            DirectorPolicy: snapshot.DirectorPolicy)).Selection;

        var candidates = new List<EligibleNowCandidate>(outcome.Report.Candidates.Count);
        foreach (var candidate in outcome.Report.Candidates)
        {
            candidates.Add(new EligibleNowCandidate(
                candidate.StoryletId,
                snapshot.Title(candidate.StoryletId),
                candidate.Eligible,
                candidate.Failed,
                candidate.Bindings,
                candidate.IntentionStrength,
                candidate.Interest,
                candidate.EnvelopeFit,
                candidate.TendencyBias,
                candidate.Salience,
                string.Equals(outcome.Report.Drawn, candidate.StoryletId, StringComparison.Ordinal)));
        }

        var drawn = outcome.Report.Drawn;
        return new EligibleNowResult(
            candidates,
            drawn,
            drawn is null ? null : snapshot.Title(drawn));
    }
}
