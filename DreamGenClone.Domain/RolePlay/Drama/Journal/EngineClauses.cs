using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// A4 (2026-11-26, night <c>9f025383</c>): which must-include clauses the ENGINE added, as opposed to the ones a storylet's author
/// wrote. The distinction is the whole point - a model "missed clause" verdict is unreliable in two different ways, and they need
/// different answers:
/// <list type="bullet">
/// <item>an AUTHORED clause is interpretive ("hands on bare skin, and the map he makes of it"). Whether the prose satisfies it is
/// a judgement call, and the model is the only reader that can make it. Its verdict stands, and the beat publishes with the
/// deviation.</item>
/// <item>an ENGINE clause is a checkable instruction ("State whether it landed…", "IN THE FIRST TWO SENTENCES…"). The engine wrote
/// it, so the engine can confirm it - and on the measured night it failed two of them on prose that satisfied them (beat 18: the
/// clause asks the page to say whether the display landed, and the prose says "and he looked").</item>
/// </list>
/// <para>
/// The list is deliberately literal and pinned by a test: if the wording of an engine clause changes, the test fails rather than
/// the corroboration silently going quiet. That is the trade this accepts over a marker smuggled through the contract, which would
/// have to be stripped before the writer sees it and would then be invisible to the very check that needs it.
/// </para>
/// </summary>
public static class EngineClauses
{
    /// <summary>The phrase every B2 arrival clause carries, wherever the agent name puts it.</summary>
    private const string ArrivalClauseMarker = "during the beat: show the";

    /// <summary>The openings that identify a clause the engine itself appends.</summary>
    private static readonly string[] Openings =
    [
        // B4: the display's landed clause.
        "State whether it landed",
        // B7: the opening's state-derived situation clause.
        "IN THE FIRST TWO SENTENCES",
        // B10: the abandonment clause.
        "is NOT discharged in this one",
    ];

    /// <summary>Whether the engine appended this clause.</summary>
    public static bool IsEngineAdded(string clause)
    {
        ArgumentNullException.ThrowIfNull(clause);

        var trimmed = clause.TrimStart();
        foreach (var opening in Openings)
        {
            if (trimmed.Contains(opening, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        // The arrival clause is formatted with the agent name first ("Ken comes into this room from elsewhere in the
        // house…"), so its identifying words sit mid-clause and get their own rule.
        return trimmed.Contains(ArrivalClauseMarker, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The openings, for the test that pins them to the builders' actual output.</summary>
    public static IReadOnlyList<string> KnownOpenings => Openings;
}
