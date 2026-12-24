using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>The actor-risk reading: willingness, bounded state/other-man terms, and the husband-caution cap.</summary>
public sealed record ExposureRiskReading(
    int WifeCap,
    int StateBonus,
    int OtherManDelta,
    int HusbandCap,
    int ActorCap,
    int WifeScore,
    string BeliefSource,
    string? BelievedHusbandLocation,
    bool HusbandKnownAttentive,
    bool OpenKnowledge);

/// <summary>
/// ENCOUNTER EXPOSURE Slice 2 actor leg. Required tier must fit the wife's willingness (configured weights/thresholds),
/// the bounded state/other-man terms, and the husband-caution cap derived from her BELIEF about his presence and the
/// husband personality she knows. Secret stance facts are never read. <c>KnowledgeState.Open</c> alone turns off the
/// husband term; <c>husband-allows</c>/<c>accepted</c> do not. Missing config or a missing required dimension fails
/// <c>DRAMA-CFG-002</c>; no default or zero substitution is used.
/// </summary>
public static class ExposureRisk
{
    public static ExposureRiskReading Of(
        ICelState state,
        ExposureRiskSettings settings,
        string sceneLocationId,
        string wifeId,
        string otherId,
        string husbandId,
        bool openKnowledge)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (settings is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "exposureRisk: the actor-risk block is absent; the encounter gate has no code default.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(wifeId);
        ArgumentException.ThrowIfNullOrWhiteSpace(otherId);
        ArgumentException.ThrowIfNullOrWhiteSpace(husbandId);

        if (settings.StateBonus.MaxTiers < 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"exposureRisk.stateBonus.maxTiers must be non-negative; configured value was "
                + $"{settings.StateBonus.MaxTiers}.");
        }

        if (settings.OtherMan.MaxTierDelta < 0 || settings.OtherMan.MaxTierDelta > 1)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"exposureRisk.otherMan.maxTierDelta must be 0 or 1; configured value was "
                + $"{settings.OtherMan.MaxTierDelta}.");
        }

        var wifeScore = Weighted(state, wifeId, settings.WifeWillingness.Weights);
        var wifeCap = TierFor(
            wifeScore,
            settings.WifeWillingness.TierThresholds);

        var stateScore = Weighted(state, wifeId, settings.StateBonus.Weights);
        var stateBonus = stateScore >= settings.StateBonus.Threshold
            ? settings.StateBonus.MaxTiers
            : 0;

        var otherScore = Weighted(state, otherId, settings.OtherMan.Weights);
        var otherDelta = 0;
        if (otherScore > 0m)
        {
            otherDelta = settings.OtherMan.MaxTierDelta;
        }
        else if (otherScore < 0m)
        {
            otherDelta = -settings.OtherMan.MaxTierDelta;
        }

        var concealment = ConcealmentState.InForce(state.AllFacts());
        var belief = BelievedPresenceBuilder.ForOne(
            state,
            sceneLocationId,
            wifeId,
            husbandId,
            state.StepIndex + 1,
            concealment);

        var believedNear = belief.LocationId is not null
            && string.Equals(belief.LocationId, sceneLocationId, StringComparison.Ordinal)
            && belief.Confidence > 0m;

        var perceptiveness = Dimension(state, husbandId, "disposition.perceptiveness");
        var attentiveness = Dimension(state, husbandId, "disposition.attentiveness");
        var husbandKnownAttentive = (perceptiveness + attentiveness) / 2m >= settings.HusbandCaution.WatchfulFloor;

        int husbandCap;
        if (openKnowledge)
        {
            husbandCap = 3;
        }
        else if (believedNear)
        {
            husbandCap = husbandKnownAttentive
                ? settings.HusbandCaution.NearWatchfulCap
                : settings.HusbandCaution.NearObliviousCap;
        }
        else if (string.Equals(belief.Source, PresenceSources.Unknown, StringComparison.Ordinal))
        {
            husbandCap = settings.HusbandCaution.UnknownCap;
        }
        else
        {
            husbandCap = settings.HusbandCaution.BelievedFarCap;
        }

        var actorCap = Clamp(wifeCap + stateBonus + otherDelta, 0, 3);
        actorCap = Math.Min(actorCap, husbandCap);

        return new ExposureRiskReading(
            wifeCap,
            stateBonus,
            otherDelta,
            husbandCap,
            actorCap,
            (int)Math.Round(wifeScore),
            belief.Source,
            belief.LocationId,
            husbandKnownAttentive,
            openKnowledge);
    }

    private static decimal Weighted(
        ICelState state,
        string agentId,
        IReadOnlyDictionary<string, decimal> weights)
    {
        if (weights is null || weights.Count == 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"exposureRisk: the weights for agent '{agentId}' are empty; the authored weights are required.");
        }

        var score = 0m;
        foreach (var pair in weights)
        {
            if (string.IsNullOrWhiteSpace(pair.Key))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"exposureRisk: an empty dimension name is not a valid weight for agent '{agentId}'.");
            }

            score += pair.Value * Dimension(state, agentId, pair.Key) / 100m;
        }

        return score;
    }

    private static int TierFor(decimal score, ExposureTierThresholds thresholds)
    {
        if (score < thresholds.Freed)
        {
            return 0;
        }

        if (score < thresholds.Bare)
        {
            return 1;
        }

        if (score < thresholds.Undressed)
        {
            return 2;
        }

        return 3;
    }

    private static decimal Dimension(ICelState state, string agentId, string dimension)
    {
        try
        {
            return state.AgentDimension(agentId, dimension);
        }
        catch (DramaConfigurationException ex) when (string.Equals(ex.Code, "DRAMA-CEL-003", StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"exposureRisk: agent '{agentId}' is missing the configured dimension '{dimension}'; the actor-risk "
                + "reading has no default.");
        }
    }

    private static int Clamp(int value, int min, int max)
        => value < min ? min : value > max ? max : value;
}
