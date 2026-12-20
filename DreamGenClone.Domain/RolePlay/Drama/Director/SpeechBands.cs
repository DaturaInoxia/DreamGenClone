using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-437: the writer-facing words for the speech bands and the one composition rule of a SPEECH line. The bands are
/// concept words (never example lines, never a phrase library); the numbers stay in the state and the planner. The
/// audibility line is ROOM PHYSICS and stays watcher-blind: the shared scene is never told what a hidden watcher hears.
/// </summary>
public static class SpeechBands
{
    public static string VocalWord(int band) => band switch
    {
        0 => "wordless — breath, sighs, moans, the body only",
        1 => "sparse — a word or two, mostly sound",
        2 => "low — short phrases about the present sensation",
        3 => "engaged — direct wants and instructions",
        4 => "explicit — names the body and the act plainly",
        5 => "unrestrained — sustained explicit demands, praise and claim",
        _ => throw new ArgumentOutOfRangeException(nameof(band), band, "Vocal bands are V0-V5."),
    };

    public static string ExplicitWord(int band) => band switch
    {
        0 => "clean or oblique — no sexual words",
        1 => "suggestive, indirect",
        2 => "explicit — the body and the act named plainly",
        3 => "crude and obscene",
        _ => throw new ArgumentOutOfRangeException(nameof(band), band, "Explicitness bands are X0-X3."),
    };

    public static string HusbandWord(SpeechHusbandReference allowance, bool permitted) => !permitted
        || allowance == SpeechHusbandReference.None
            ? "stays out of the words this beat"
            : allowance switch
            {
                SpeechHusbandReference.Mention => "may be brought up, without comparison",
                SpeechHusbandReference.Compare => "may be brought up and the two men compared",
                SpeechHusbandReference.Humiliate => "may be brought up, compared, or claimed against",
                _ => "stays out of the words this beat",
            };

    /// <summary>
    /// One SPEECH line for one present speaker: how much they speak, how dirty the words are, and whether the husband
    /// may come into the words this beat. Concept bands only — the model writes the lines.
    /// </summary>
    public static string Line(string displayName, SpeechBeat beat)
        => $"{displayName} speaks now — how much: {VocalWord(beat.Vocal)}; the words: "
           + $"{ExplicitWord(beat.Explicit)}; the husband: {HusbandWord(beat.HusbandAllowance, beat.HusbandPermitted)}.";

    /// <summary>
    /// The room-physics audibility of the pair's loudest voice. The shared scene reads this line; the watcher's own
    /// hearing clause derives from the same band in the contract builder, never from this scene text.
    /// </summary>
    public static string AudibilityLine(int maxVocal) => maxVocal switch
    {
        <= 1 => "Their voices stay between them: breath and sound more than words; what is said does not carry past the room.",
        <= 3 => "They speak at conversational volume: words, but quiet ones; only someone close would make them out.",
        _ => "They are loud: the words carry past the room plainly.",
    };
}
