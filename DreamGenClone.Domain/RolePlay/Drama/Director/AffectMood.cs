using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-064 part 5 (2026-11-26): GIVE THE WRITER WORDS, NOT NUMBERS. The prompt never carried her affect at all, so even after parts
/// 1-4 moved arousal, tension and thrill the prose could not reflect them - the writer had nothing to write from. A number would
/// not have helped either: "arousal 63" is not something a novelist can use, while "warm and getting warmer" is.
/// <para>
/// The bands are deliberately coarse. They describe a BODY AND A MOOD, not a measurement: what a reader would notice, in words a
/// writer can act on. Each sentence is one line and contains no digits, which is the property the test pins.
/// </para>
/// <para>
/// D-137 (2026-12-01): EVERY LINE IS NAMED, AND WRITTEN IN ITS OWN PERSON'S VOICE. The bands used to exist only for the wife,
/// so the scene prompt told the writer "she is cold to it" about the husband and "she was warm" about the other man, under a
/// heading that said HER. The voice now follows the role's sex (<see cref="DramaRoles.SexOf"/>, the one mapping the
/// verification surface also reads): feminine for the wife, masculine for the husband and every other man, and a
/// pronoun-free neutral form for a background extra whose role declares no sex. The line is prefixed with the agent's
/// display name, because an unattributed mood line is the defect: the writer cannot know whose body it describes.
/// </para>
/// </summary>
public static class AffectMood
{
    /// <summary>
    /// Each bound agent's state, one NAMED line per agent, keyed by agent id — the shape the scene prompt takes. Only
    /// agents the beat actually bound are described, so the prompt never gives the writer a state for somebody off the
    /// page.
    /// </summary>
    public static IReadOnlyDictionary<string, string> Notes(
        DramaState state,
        IReadOnlyDictionary<string, string> bindings)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(bindings);

        var notes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var agentId in bindings.Values.Distinct(StringComparer.Ordinal))
        {
            if (state.Agents.TryGetValue(agentId, out var agent))
            {
                notes[agentId] = Line(agent);
            }
        }

        return notes;
    }

    /// <summary>One named line: the display name, then the banded state in the agent's own voice. Never a number.</summary>
    public static string Line(AgentRuntime agent)
    {
        ArgumentNullException.ThrowIfNull(agent);
        return agent.DisplayName + ": " + Sentence(agent);
    }


    /// <summary>The agent's state in one line, in the voice its role declares (feminine / masculine / neutral).</summary>
    public static string Sentence(AgentRuntime agent)
    {
        ArgumentNullException.ThrowIfNull(agent);
        var male = DramaRoles.SexOf(agent.Role);
        return Arousal(Read(agent, "affect.arousal"), male)
            + " "
            + Tension(Read(agent, "affect.tension"), male)
            + " "
            + Thrill(Read(agent, "affect.thrill"), male);
    }

    /// <summary>
    /// The arousal band: what the body is doing. The masculine form describes a man's body (hard, not wet); the neutral
    /// form uses no pronoun at all.
    /// </summary>
    public static string Arousal(decimal arousal, bool? male) => male switch
    {
        // D-498: the main 34/67 boundaries match DimensionBandLexicon.MidFloor/HighFloor, so STATE RIGHT NOW and
        // STATE IN WORDS cannot contradict each other at the boundary (the old 35 and 60/75 bands produced "not
        // aroused yet" at 34.77 while the band lexicon said "warm and rising"). The 15-33 and below-15 lines remain
        // low-band prose subdivisions; they are still the low band.
        true => arousal switch
        {
            >= 67m => "He is turned on past hiding it - hard, flushed, and aware that anyone looking would know.",
            >= 34m => "He is warm and getting warmer; it would not take much now.",
            >= 15m => "He is not aroused yet; the night still has to work for it.",
            _ => "Nothing has started in him yet - he is cold to it so far.",
        },
        false => arousal switch
        {
            >= 67m => "She is turned on past hiding it - wet, flushed, and aware that anyone looking would know.",
            >= 34m => "She is warm and getting warmer; it would not take much now.",
            >= 15m => "She is not aroused yet; the night still has to work for it.",
            _ => "Nothing has started in her body - she is cold to it so far.",
        },
        _ => arousal switch
        {
            >= 67m => "Turned on past hiding it - flushed, and aware that anyone looking would know.",
            >= 34m => "Warm and getting warmer; it would not take much now.",
            >= 15m => "Not aroused yet; the night still has to work for it.",
            _ => "Nothing has started yet - cold to it so far.",
        },
    };

    /// <summary>The tension band: what the mind is doing about it.</summary>
    public static string Tension(decimal tension, bool? male) => male switch
    {
        true => tension switch
        {
            >= 60m => "Tension is high: his thoughts keep circling it and it shows in his hands.",
            >= 35m => "There is a thread of tension under everything he says.",
            _ => "He is easy in himself - nothing is wound tight.",
        },
        false => tension switch
        {
            >= 60m => "Tension is high: her thoughts keep circling it and it shows in her hands.",
            >= 35m => "There is a thread of tension under everything she says.",
            _ => "She is easy in herself - nothing is wound tight.",
        },
        _ => tension switch
        {
            >= 60m => "Tension is high: every thought keeps circling it, and it shows.",
            >= 35m => "There is a thread of tension under everything said.",
            _ => "Easy - nothing is wound tight.",
        },
    };

    /// <summary>The thrill band: how much the risk itself is doing.</summary>
    public static string Thrill(decimal thrill, bool? male) => male switch
    {
        true => thrill switch
        {
            >= 60m => "The risk itself is a pleasure to him, and he is not hiding that either.",
            >= 30m => "He is aware of the risk and it is part of the appeal.",
            _ => "The risk is a cost to him, not a draw.",
        },
        false => thrill switch
        {
            >= 60m => "The risk itself is a pleasure to her, and she is not hiding that either.",
            >= 30m => "She is aware of the risk and it is part of the appeal.",
            _ => "The risk is a cost to her, not a draw.",
        },
        _ => thrill switch
        {
            >= 60m => "The risk itself is a pleasure, and it is not hidden either.",
            >= 30m => "The risk is noticed, and it is part of the appeal.",
            _ => "The risk is a cost, not a draw.",
        },
    };

    private static decimal Read(AgentRuntime agent, string dimension)
        => RequiredDimension.Read(agent.Dims, dimension, $"agent '{agent.AgentId}'");
}
