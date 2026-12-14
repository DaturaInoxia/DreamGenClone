using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// THE DISPLAY FAMILY (D-260, operator ruling 2026-12-08): the wife's display is the encounter's invitation, and it
/// REPEATS - once per family per encounter, never a loop of the same one. The family is the prefix the <c>displayed</c>
/// fact already records in <c>what</c>: <c>kneel</c>, <c>kneel.unaware</c> and <c>kneel.daring</c> are one family (the
/// kneel); <c>upskirt</c> and <c>upskirt.daring</c> are another. The per-<c>what</c> fact stops the SAME display
/// repeating; this reading lets a DIFFERENT family show again in the same encounter.
/// <para>
/// The engine records <c>displayed {a: wife, b: other, what: ...}</c> per variant, so before this reading existed the
/// only repeat gate was D-194's once-per-encounter <c>DisplayConsumed</c> - one display per encounter whatever its
/// family. This class is the narrower reading the operator ruled: the fact is per <c>what</c>, and the encounter's cap
/// is per family. It reads committed facts only; it never derives a family from a storylet id.
/// </para>
/// </summary>
public static class DisplayFamilies
{
    /// <summary>
    /// The display family a <c>displayed</c> fact's <c>what</c> names: everything before the first dot, so
    /// <c>kneel.daring</c> reads <c>kneel</c>. A value with no dot is its own family. Null/blank is not a family: the
    /// caller skips it rather than inventing one.
    /// </summary>
    public static string? FamilyOf(string? what)
    {
        if (string.IsNullOrWhiteSpace(what))
        {
            return null;
        }

        var dot = what.IndexOf('.');
        return dot > 0 ? what[..dot] : what;
    }

    /// <summary>
    /// The display family a storylet SHOWS: read from its own <c>fact('displayed', {..., what: '...'})</c> effect, so the
    /// selection and the committed fact agree on one value. Null for a storylet that writes no display fact (a non-display
    /// entry, or a malformed one - the pack validity test owns that shape, not the selection).
    /// </summary>
    public static string? FamilyOfStorylet(Storylet payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        foreach (var effect in payload.Effects)
        {
            if (!effect.Contains("'displayed'", StringComparison.Ordinal))
            {
                continue;
            }

            var match = System.Text.RegularExpressions.Regex.Match(
                effect,
                "what:\\s*'([^']*)'",
                System.Text.RegularExpressions.RegexOptions.CultureInvariant);
            if (match.Success)
            {
                return FamilyOf(match.Groups[1].Value);
            }
        }

        return null;
    }

    /// <summary>
    /// The display families the wife has already shown since the pair's last <c>scene-close</c> - the same encounter
    /// boundary the orchestrator's previous <c>DisplayConsumedThisEncounter</c> reading used. <paramref name="wifeAgentId"/>
    /// null means the caller cannot tell whose display it was: every committed <c>displayed</c> fact then counts, which
    /// only ever reduces the pool to the family cap the operator ruled.
    /// </summary>
    public static IReadOnlySet<string> ConsumedThisEncounter(IReadOnlyList<Fact> facts, string? wifeAgentId)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var lastClose = 0;
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, "scene-close", StringComparison.Ordinal) && fact.StepIndex > lastClose)
            {
                lastClose = fact.StepIndex;
            }
        }

        var families = new HashSet<string>(StringComparer.Ordinal);
        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, "displayed", StringComparison.Ordinal) || fact.StepIndex <= lastClose)
            {
                continue;
            }

            if (wifeAgentId is not null
                && fact.Args.TryGetValue("a", out var actor)
                && actor is string actorId
                && !string.Equals(actorId, wifeAgentId, StringComparison.Ordinal))
            {
                continue;
            }

            if (fact.Args.TryGetValue("what", out var what)
                && what is string value
                && FamilyOf(value) is { } family)
            {
                families.Add(family);
            }
        }

        return families;
    }
}
