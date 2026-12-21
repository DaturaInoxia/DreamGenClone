namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-186 (operator, 2026-12-04): a SITUATION is the scenario type; the MODES are the terms that define it. The
/// situations are the ten the operator listed; the modes are the cast/knowledge/stance/proximity/duration/visibility.
/// The legacy theme names (public-facade, brief, threesome-exclusion, stag-vixen) are combinations of these, not units.
/// </summary>
public enum SituationType
{
    Exhibition,
    UnderHisNose,
    Affair,
    Fling,
    Threesome,
    Cuckold,
    Stag,
    Awakening,
    Competition,
    Collection,
}

/// <summary>The husband's physical proximity: the same room, the nearby, the gone, the alibi.</summary>
public enum SituationProximity
{
    SameRoom,
    Nearby,
    Gone,
    Alibi,
}

/// <summary>How long the situation lasts: the brief, the recurring, the one night.</summary>
public enum SituationDuration
{
    Brief,
    Recurring,
    OneNight,
}

/// <summary>How visible the situation is: the covert, the public.</summary>
public enum SituationVisibility
{
    Covert,
    Public,
}

/// <summary>The terms of one situation: the situation + the six modes.</summary>
public sealed record SituationTerms(
    SituationType Situation,
    SituationProximity Proximity,
    KnowledgeState Knowledge,
    SceneStance Stance,
    SituationDuration Duration,
    SituationVisibility Visibility);

/// <summary>
/// Derives the situation from the terms. Pure and total. The mapping is the design: the exhibition by the display/the
/// audience, the under-his-nose by the husband nearby + unaware, the threesome by the cast, the cuckold/stag by the open
/// knowledge and the stance, the awakening by the wife initiating, the affair/fling by the duration, the competition/
/// collection by the several men.
/// </summary>
public static class SituationResolver
{
    public static SituationType Of(SituationTerms terms)
    {
        ArgumentNullException.ThrowIfNull(terms);

        if (terms.Knowledge == KnowledgeState.Open)
        {
            return terms.Stance is SceneStance.Participates or SceneStance.Watches
                ? SituationType.Stag
                : SituationType.Cuckold;
        }

        if (terms.Visibility == SituationVisibility.Public)
        {
            return SituationType.Exhibition;
        }

        if (terms.Proximity == SituationProximity.SameRoom || terms.Proximity == SituationProximity.Nearby)
        {
            return SituationType.UnderHisNose;
        }

        return terms.Duration switch
        {
            SituationDuration.OneNight => SituationType.Fling,
            SituationDuration.Recurring => SituationType.Affair,
            _ => SituationType.UnderHisNose,
        };
    }
}
