using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// DISPLAY-ONLY explicit-nudity audience rule. An explicit display may be shown to the other man and to the wife's own
/// husband; any other visibly present person blocks it. A concealed bystander is not a visible audience. This is not the
/// encounter exposure policy and has no route: it answers only who can see the display.
/// </summary>
public static class DisplayAudience
{
    /// <summary>
    /// True when the wife and the other man are together and no visibly present third party other than the wife's
    /// husband is in their room. The husband exception is the display's own audience, never a licence to show uninvolved
    /// people. Missing presence for either principal is false, never a guess.
    /// </summary>
    public static bool Safe(ICelState state, string wifeId, string otherId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentException.ThrowIfNullOrWhiteSpace(wifeId);
        ArgumentException.ThrowIfNullOrWhiteSpace(otherId);

        var location = state.LocationOf(wifeId);
        if (location is null || !string.Equals(state.LocationOf(otherId), location, StringComparison.Ordinal))
        {
            return false;
        }

        var spouse = state.SpouseOf(wifeId);
        var concealment = ConcealmentState.InForce(state.AllFacts());
        foreach (var present in state.PresentAt(location))
        {
            if (string.Equals(present, wifeId, StringComparison.Ordinal)
                || string.Equals(present, otherId, StringComparison.Ordinal)
                || (spouse is not null && string.Equals(present, spouse, StringComparison.Ordinal)))
            {
                continue;
            }

            if (!concealment.IsConcealed(present))
            {
                return false;
            }
        }

        return true;
    }
}
