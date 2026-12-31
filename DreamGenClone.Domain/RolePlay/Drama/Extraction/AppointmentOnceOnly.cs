using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Extraction;

/// <summary>
/// D-614 (operator, 2026-12-30, session `2c011991` steps 6-7): the appointment is once-only per pair per night - the
/// invariant <see cref="Journal.SecretMeeting"/> already holds for its engine fold ("one meeting per pair per night").
/// The prose-extraction path wrote a <c>secret-meeting</c>/<c>planned</c> every time the prose restated the appointment,
/// so a restated beat duplicated it (session `2c011991` committed the seven-o'clock garden meeting at step 6 and again
/// at step 7, with different horizons and minutes). This filter drops a prose-originated appointment whose pair already
/// has one committed, leaving the first commitment standing. Pure: no I/O, no clock, no model, no randomness.
/// </summary>
public static class AppointmentOnceOnly
{
    /// <summary>
    /// The kept facts, in order, with every prose-originated <c>secret-meeting</c>/<c>planned</c> that duplicates a
    /// committed fact of the same type for the same pair removed. The removed facts are appended to
    /// <paramref name="dropped"/> when given, so the caller can journal each discard.
    /// </summary>
    public static IReadOnlyList<ExtractedFact> FilterDuplicates(
        IReadOnlyList<ExtractedFact> facts,
        IReadOnlyList<Fact> committed,
        List<ExtractedFact>? dropped = null)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(committed);

        var kept = new List<ExtractedFact>(facts.Count);
        foreach (var fact in facts)
        {
            if (IsDuplicateAppointment(committed, fact))
            {
                dropped?.Add(fact);
                continue;
            }

            kept.Add(fact);
        }

        return kept;
    }

    private static bool IsDuplicateAppointment(IReadOnlyList<Fact> committed, ExtractedFact candidate)
    {
        if (!IsAppointmentType(candidate.FactTypeId)
            || !string.Equals(candidate.Provenance, FactProvenance.Prose, StringComparison.Ordinal))
        {
            return false;
        }

        if (!TryPair(candidate.Args, out var fa, out var fb))
        {
            return false;
        }

        foreach (var existing in committed)
        {
            if (!string.Equals(existing.FactTypeId, candidate.FactTypeId, StringComparison.Ordinal))
            {
                continue;
            }

            if (!TryPair(existing.Args, out var ea, out var eb))
            {
                continue;
            }

            if ((string.Equals(fa, ea, StringComparison.Ordinal) && string.Equals(fb, eb, StringComparison.Ordinal))
                || (string.Equals(fa, eb, StringComparison.Ordinal) && string.Equals(fb, ea, StringComparison.Ordinal)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsAppointmentType(string factTypeId)
        => string.Equals(factTypeId, "secret-meeting", StringComparison.Ordinal)
            || string.Equals(factTypeId, "planned", StringComparison.Ordinal);

    private static bool TryPair(SortedDictionary<string, object> args, out string a, out string b)
    {
        a = args.TryGetValue("a", out var av) ? av as string ?? string.Empty : string.Empty;
        b = args.TryGetValue("b", out var bv) ? bv as string ?? string.Empty : string.Empty;
        return a.Length > 0 && b.Length > 0;
    }
}