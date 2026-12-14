namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-186 (operator, 2026-12-05): the manager's intent, DERIVED FROM THE SITUATION/TERMS — not from an arc/theme label.
/// The situation (the scenario type) supplies the goal/with/outcome/secrecy; the modes (the proximity/knowledge/stance/
/// duration/visibility) supply the conditions. The intent is declarative data, never a beat list.
/// </summary>
public static class EncounterIntentBuilder
{
    /// <summary>The hard conditions — the only vetoes: the genuine boundary/limit/consent. A beat is refused only here.</summary>
    public const string HardBoundary = "boundary";

    /// <summary>The soft conditions — reported and routed (the cover/the slip/the move), never a veto.</summary>
    public const string SoftPrivacy = "privacy";
    public const string SoftCast = "cast-exclusive";
    public const string SoftAlone = "alone";
    public const string SoftCover = "cover";

    /// <summary>
    /// Builds the intent from the situation terms. The job of the intent: what the encounter is for, with whom, the
    /// outcome, the secrecy, the urgency, and the conditions (hard vs soft). It names no storylet.
    /// </summary>
    public static EncounterIntent Build(SituationTerms terms)
    {
        ArgumentNullException.ThrowIfNull(terms);

        var (goal, with, outcome) = terms.Situation switch
        {
            SituationType.Exhibition => ("display", DramaRoleNames.Other, "landing"),
            SituationType.UnderHisNose => ("encounter", DramaRoleNames.Other, "finish"),
            SituationType.Affair => ("encounter", DramaRoleNames.Other, "finish"),
            SituationType.Fling => ("encounter", DramaRoleNames.Other, "finish"),
            SituationType.Threesome => ("encounter", DramaRoleNames.Other, "join"),
            SituationType.Cuckold => ("encounter", DramaRoleNames.Other, "finish"),
            SituationType.Stag => ("encounter", DramaRoleNames.Other, "join"),
            SituationType.Awakening => ("encounter", DramaRoleNames.Other, "finish"),
            SituationType.Competition => ("encounter", DramaRoleNames.Other, "finish"),
            SituationType.Collection => ("encounter", DramaRoleNames.Other, "finish"),
            _ => ("encounter", DramaRoleNames.Other, "finish"),
        };

        var secrecy = terms.Knowledge switch
        {
            KnowledgeState.Unaware => "concealed",
            KnowledgeState.Secret => "concealed",
            KnowledgeState.Mutual => "concealed",
            KnowledgeState.Open => "shared",
            _ => "concealed",
        };
        if (terms.Visibility == SituationVisibility.Public)
        {
            secrecy = "seen";
        }

        // The urgency is the situation's window: the brief/direct proximity is now; a recurring/one-night is not.
        var urgency = terms.Proximity switch
        {
            SituationProximity.SameRoom => 1m,
            SituationProximity.Nearby => 0.9m,
            SituationProximity.Gone => 0.7m,
            _ => 0.5m,
        };

        // The hard boundary is always present (the genuine limits/consent are checked from the state by the manager);
        // the soft conditions say what the engine must route around.
        var conditions = new List<string> { HardBoundary };
        if (terms.Visibility == SituationVisibility.Covert
            && (terms.Proximity == SituationProximity.SameRoom || terms.Proximity == SituationProximity.Nearby))
        {
            conditions.Add(SoftPrivacy);
            conditions.Add(SoftAlone);
        }
        if (terms.Knowledge == KnowledgeState.Unaware)
        {
            conditions.Add(SoftCover);
        }
        if (terms.Situation == SituationType.Threesome || terms.Situation == SituationType.Cuckold
            || terms.Situation == SituationType.Stag)
        {
            conditions.Add(SoftCast);
        }

        return new EncounterIntent(goal, with, outcome, secrecy, urgency, conditions);
    }
}
