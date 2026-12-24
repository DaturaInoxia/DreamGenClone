using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors.Previews;

/// <summary>
/// One storylet's line in the selection distribution: its salience terms from the drawn report and how many of the
/// simulated draws selected it.
/// </summary>
public sealed record SelectionSimulatorCandidate(
    string StoryletId,
    string StoryletLabel,
    bool Eligible,
    decimal IntentionStrength,
    decimal Interest,
    decimal EnvelopeFit,
    decimal TendencyBias,
    decimal Salience,
    int Count,
    decimal Share);

/// <summary>
/// The distribution over eligible storylets after drawing <c>Draws</c> times from the snapshot (EDITORS-S2 section 3
/// row 2). <see cref="Selections"/> counts the draws that selected something; a snapshot with nothing eligible produces
/// zero selections and is a normal result.
/// </summary>
public sealed record SelectionSimulatorResult(
    int Draws,
    int Selections,
    IReadOnlyList<SelectionSimulatorCandidate> Storylets)
{
    /// <summary>True when at least one draw selected a storylet.</summary>
    public bool AnySelected => Selections > 0;
}

/// <summary>
/// B-170 T-S2-48 / EDITORS-S2 section 3 row 2: "from that snapshot, draw N times (N chosen) and show the distribution
/// over eligible storylets with salience terms". Each draw uses the same snapshot and a seed derived from the session
/// seed (<c>seed + i</c>, the rule the headless batch uses), so the same snapshot and N always produce the same
/// distribution. The draw index comes from the snapshot's own stream counters, exactly as a live step would, and the
/// salience terms come from the eligible-now report so the two previews can never disagree.
/// <para>
/// A normal "nothing eligible" snapshot returns a distribution of ineligible candidates with zero selections. A
/// misconfigured catalog throws its named diagnostic; an invalid N is a <c>DRAMA-CFG-002</c>.
/// </para>
/// </summary>
public sealed class SelectionSimulatorPreview
{
    /// <summary>The largest batch the preview will run, so a typo in N cannot freeze the editor.</summary>
    public const int MaxDraws = 1000;

    private readonly EligibleNowPreview _eligibleNow;

    public SelectionSimulatorPreview(EligibleNowPreview eligibleNow)
    {
        ArgumentNullException.ThrowIfNull(eligibleNow);
        _eligibleNow = eligibleNow;
    }

    public SelectionSimulatorResult Run(DramaPreviewSnapshot snapshot, int draws)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        if (draws < 1 || draws > MaxDraws)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Field='draws': {draws} is outside 1..{MaxDraws}.");
        }

        var baseline = _eligibleNow.Run(snapshot);

        var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var selections = 0;
        for (var index = 0; index < draws; index++)
        {
            var outcome = Select(snapshot, unchecked(snapshot.SessionSeed + (ulong)index));
            if (outcome.Result is null)
            {
                continue;
            }

            selections++;
            Increment(counts, outcome.Result.Storylet.Id);
        }

        var rows = new List<SelectionSimulatorCandidate>(baseline.Candidates.Count);
        foreach (var candidate in baseline.Candidates)
        {
            counts.TryGetValue(candidate.StoryletId, out var count);
            rows.Add(new SelectionSimulatorCandidate(
                candidate.StoryletId,
                candidate.StoryletLabel,
                candidate.Eligible,
                candidate.IntentionStrength,
                candidate.Interest,
                candidate.EnvelopeFit,
                candidate.TendencyBias,
                candidate.Salience,
                count,
                (decimal)count / draws));
        }

        return new SelectionSimulatorResult(draws, selections, rows);
    }

    private static SelectionOutcome Select(DramaPreviewSnapshot snapshot, ulong seed)
    {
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

        var request = new SelectionRequest(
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
            seed,
            snapshot.DrawIndex(StoryletSelector.SelectStream),
            snapshot.DrawIndex(StoryletSelector.TiebreakStream),
            snapshot.Locations,
            Affair: affairAmbient,
            AdvanceResponsePolicy: snapshot.AdvanceResponsePolicy,
            FinishPolicy: snapshot.FinishPolicy,
            Setup: snapshot.Setup,
            AgentTiebreakDrawIndex: snapshot.DrawIndex(AgentPolicy.TiebreakStream));
        return DramaStepPlanner.PlanStep(new DramaStepPlanningInput(
            request,
            snapshot.Storylets,
            snapshot.Setup,
            AgentDirected: true,
            DirectorPolicy: snapshot.DirectorPolicy)).Selection;
    }

    private static void Increment(SortedDictionary<string, int> counts, string key)
    {
        counts.TryGetValue(key, out var count);
        counts[key] = count + 1;
    }
}
