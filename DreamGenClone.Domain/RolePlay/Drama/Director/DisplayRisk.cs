using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// The wife's own risk/thrill reading for a display. It is derived from what SHE believes about her husband's presence
/// (<see cref="BelievedPresenceBuilder"/>) and from the husband personality she knows (his perceptiveness and
/// attentiveness). It never reads his private knowledge, his stance, a fact only he perceives, or a hidden location.
/// The reading is display-only: encounter exposure and routing do not consume it.
/// </summary>
public sealed record DisplayRiskReading(
    bool HusbandBelievedNear,
    string BeliefSource,
    decimal BeliefConfidence,
    string? BelievedLocationId,
    bool HusbandKnownAttentive,
    decimal Risk,
    decimal ThrillBonus);

/// <summary>
/// DISPLAY-ONLY risk/thrill reader (D-1 - D-7, Slice 1). The display's tension comes from her belief that her husband is
/// near enough to notice, not from the engine's omniscient truth. A concealed husband whose location she cannot see does
/// not become a risk simply because the engine knows where he is; if she last saw him in this room, that last-known
/// belief is hers and counts. The husband's known attentiveness is the personality half; no knowledge fact or private
/// stance is an input. The bounded bonus is a display effect, not an exposure cap.
/// </summary>
public static class DisplayRisk
{
    /// <summary>The risk reading itself. <paramref name="beatIndex"/> is the beat whose view she acts on.</summary>
    public static DisplayRiskReading Of(
        DramaState state,
        string sceneLocationId,
        string wifeId,
        string husbandId,
        int beatIndex,
        DisplayRiskSettings settings)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(wifeId);
        ArgumentException.ThrowIfNullOrWhiteSpace(husbandId);
        if (settings is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "DisplayRisk: EngineSettings.displayRisk is required; display risk and thrill policy has no code defaults.");
        }

        if (!state.Agents.TryGetValue(wifeId, out var wife))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Display risk: wife agent '{wifeId}' is not in the session state.");
        }

        if (!state.Agents.TryGetValue(husbandId, out var husband))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Display risk: husband agent '{husbandId}' is not in the session state.");
        }

        var concealment = ConcealmentState.InForce(state, beatIndex);
        var belief = BelievedPresenceBuilder.ForOne(
            state,
            sceneLocationId,
            wife,
            husband,
            beatIndex,
            concealment);

        var believedNear = belief.LocationId is not null
            && string.Equals(belief.LocationId, sceneLocationId, StringComparison.Ordinal)
            && belief.Confidence > 0m;

        // Her knowledge of his personality: the awareness pair the display's own sighting model already uses.
        var attentive = (ReadDimension(husband, "disposition.perceptiveness")
            + ReadDimension(husband, "disposition.attentiveness")) / 2m >= settings.KnownAttentiveFloor;

        var risk = 0m;
        var thrillBonus = 0m;
        if (believedNear)
        {
            if (attentive)
            {
                risk = settings.AttentiveNearRisk;
            }
            else
            {
                risk = settings.ObliviousNearRisk;
            }

            thrillBonus = settings.BelievedNearThrillBonus;
        }

        return new DisplayRiskReading(
            believedNear,
            belief.Source,
            belief.Confidence,
            belief.LocationId,
            attentive,
            risk,
            thrillBonus);
    }

    private static decimal ReadDimension(AgentRuntime agent, string dimension)
    {
        if (agent.Dims.TryGetValue(dimension, out var value))
        {
            return value;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Display risk: agent '{agent.AgentId}' has no dimension '{dimension}'.");
    }
}
