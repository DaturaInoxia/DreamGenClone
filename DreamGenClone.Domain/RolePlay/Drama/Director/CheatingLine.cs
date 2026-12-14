namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// POST-CROSSING (2026-12-09, `POST-CROSSING-PLAN` §2.1): THE CHEATING LINE IS THE SCENARIO'S, THE STATE IS THE FIRST
/// GENITAL CONTACT.
/// <para>
/// The two questions this file keeps apart. The <b>state</b> (<c>crossed</c>) is always written at the first genital
/// contact — a hand, a mouth or penetration — so the pair's model does not pretend nothing happened after a handjob.
/// The <b>line</b> is where the marriage's own story says cheating begins, authored per scenario. When the line sits higher
/// than the contact, the state is still truthfully "they have been sexual" and the characters argue about what it means:
/// "it was only a handjob". That argument is a beat, never a contradiction.
/// </para>
/// <para>
/// It is deliberately NOT a gate and NOT a state: no selection pass, verifier or boundary reads it, and it is written to
/// the journal as a <c>cheating-line</c> fact at genesis only so the wife's rationalisation and guilt beats can read it.
/// </para>
/// </summary>
public static class CheatingLine
{
    /// <summary>The fact the scenario's authored line commits at genesis.</summary>
    public const string FactType = "cheating-line";

    /// <summary>Where the line sits when the scenario authors nothing — the plan's default (A).</summary>
    public const string Default = "manual";

    public const string Flirt = "flirt";
    public const string Kiss = "kiss";
    public const string Manual = "manual";
    public const string Oral = "oral";
    public const string Penetrative = "penetrative";

    /// <summary>The authored values, lowest first. The order is also the "how far the line is" ranking.</summary>
    public static readonly IReadOnlyList<string> Values = [Flirt, Kiss, Manual, Oral, Penetrative];

    /// <summary>True for one of the authored values; an unknown value is a configuration failure at load, never a default.</summary>
    public static bool IsKnown(string? line)
        => line is not null && Values.Contains(line, StringComparer.Ordinal);

    /// <summary>
    /// The scenario's authored line, or <see cref="Default"/> when the setup authors none. This is the plan's authored
    /// default (2026-12-09), not a silent fallback for a state input: a scenario that says nothing gets the documented
    /// line, and a scenario that authors an unknown value fails at load (<c>PayloadSchemaValidator</c>).
    /// </summary>
    public static string Resolve(string? authored) => IsKnown(authored) ? authored! : Default;

    /// <summary>
    /// Whether a genital contact at <paramref name="contact"/> has crossed the authored line. Used only by the
    /// rationalisation/guilt beats' gates (a content decision), never by an act gate: <paramref name="contact"/> is
    /// <c>manual</c>/<c>oral</c>/<c>penetrative</c> and a line the contact does not reach means the characters can still
    /// tell themselves it was not cheating.
    /// </summary>
    public static bool Reached(string line, string contact)
    {
        var lineIndex = IndexOf(line);
        var contactIndex = IndexOf(contact);
        return lineIndex >= 0 && contactIndex >= 0 && contactIndex >= lineIndex;
    }

    private static int IndexOf(string? value)
    {
        if (value is null)
        {
            return -1;
        }

        for (var i = 0; i < Values.Count; i++)
        {
            if (string.Equals(Values[i], value, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }
}
