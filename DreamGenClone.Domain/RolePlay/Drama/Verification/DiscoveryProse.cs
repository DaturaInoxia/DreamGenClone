namespace DreamGenClone.Domain.RolePlay.Drama.Verification;

/// <summary>
/// D-315 (2026-12-11, session `6b17084d` step 14): the concealed-watcher contract forbids "a discovery of the affair", but
/// the rendered scene said "Ken came down the flagstone path … and stopped cold at the open side of the pergola" — the
/// lexical must-not rule looked for the words "discovery"/"affair" and found neither. The shared scene is the last place
/// the forbidden discovery can live, and the writer's own sighting vocabulary ("stopped cold", "walked in on") is what
/// realizes it.
/// <para>
/// This is deliberately narrow: only the UNQUALIFIED clause is matched (the <c>watch.*</c> family's clause carries the
/// explicit "the watch.confront beat's own discovery is the exception" and must remain a decision for that beat; the
/// <c>watch.confront</c> is the exempt beat).
/// </para>
/// </summary>
public static class DiscoveryProse
{
    /// <summary>The unqualified clause the concealed-watcher family carries.</summary>
    public const string Clause = "a discovery of the affair";

    /// <summary>The writer's own ways of staging a discovery of the affair on the page.</summary>
    public static readonly IReadOnlyList<string> Phrases =
    [
        "walked in on",
        "walks in on",
        "burst in on",
        "caught them",
        "caught him with",
        "caught her with",
        "found them together",
        "saw them together",
        "discovered them",
        "discovered him with",
        "discovered her with",
        "stopped cold",
        "stopped dead",
    ];

    /// <summary>True for the unqualified discovery clause (the concealed-watcher family), false for the qualified one.</summary>
    public static bool IsForbiddenClause(string clause)
        => string.Equals(clause.Trim(), Clause, StringComparison.OrdinalIgnoreCase);

    /// <summary>True when the text asserts a discovery of the affair in the writer's own words.</summary>
    public static bool IsAsserted(string? text) => MatchedPhrase(text) is not null;

    /// <summary>The phrase the text carried, or null.</summary>
    public static string? MatchedPhrase(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        foreach (var phrase in Phrases)
        {
            if (text.Contains(phrase, StringComparison.OrdinalIgnoreCase))
            {
                return phrase;
            }
        }

        return null;
    }
}
