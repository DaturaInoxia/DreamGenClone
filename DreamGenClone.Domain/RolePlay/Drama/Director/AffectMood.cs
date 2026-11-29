using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-064 part 5 (2026-11-26): GIVE THE WRITER WORDS, NOT NUMBERS. The prompt never carried her affect at all, so even after parts
/// 1-4 moved arousal, tension and thrill the prose could not reflect them - the writer had nothing to write from. A number would
/// not have helped either: "arousal 63" is not something a novelist can use, while "already aroused and it is not hiding" is.
/// <para>
/// The bands are deliberately coarse. They describe a BODY AND A MOOD, not a measurement: what a reader would notice, in words a
/// writer can act on. Each sentence is one line and contains no digits, which is the property the test pins.
/// </para>
/// </summary>
public static class AffectMood
{
    /// <summary>Her state in one line, from arousal, tension and thrill. Never a number.</summary>
    public static string Sentence(AgentRuntime agent)
    {
        ArgumentNullException.ThrowIfNull(agent);

        return Arousal(Read(agent, "affect.arousal"))
            + " "
            + Tension(Read(agent, "affect.tension"))
            + " "
            + Thrill(Read(agent, "affect.thrill"));
    }

    /// <summary>The arousal band: what her body is doing.</summary>
    public static string Arousal(decimal arousal) => arousal switch
    {
        >= 75m => "She is turned on past hiding it - wet, flushed, and aware that anyone looking would know.",
        >= 60m => "She is already aroused and it is not hiding - she is wet and knows it.",
        >= 35m => "She is warm and getting warmer; it would not take much now.",
        >= 15m => "She is not aroused yet; the night still has to work for it.",
        _ => "Nothing has started in her body - she is cold to it so far.",
    };

    /// <summary>The tension band: what her mind is doing about it.</summary>
    public static string Tension(decimal tension) => tension switch
    {
        >= 60m => "Tension is high: her thoughts keep circling it and it shows in her hands.",
        >= 35m => "There is a thread of tension under everything she says.",
        _ => "She is easy in herself - nothing is wound tight.",
    };

    /// <summary>The thrill band: how much the risk itself is doing.</summary>
    public static string Thrill(decimal thrill) => thrill switch
    {
        >= 60m => "The risk itself is a pleasure to her, and she is not hiding that either.",
        >= 30m => "She is aware of the risk and it is part of the appeal.",
        _ => "The risk is a cost to her, not a draw.",
    };

    private static decimal Read(AgentRuntime agent, string dimension)
        => agent.Dims.TryGetValue(dimension, out var value) ? value : 0m;
}
