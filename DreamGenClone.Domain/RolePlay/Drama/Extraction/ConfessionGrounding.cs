using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Extraction;

/// <summary>
/// Grounds a confession in the encounter that actually happened (2026-11-21, defect 3(b)). The measured night's
/// confession said "On this table" while the encounter was in the guest room: the prose invented a place, the extraction
/// recorded the confession, and nothing compared it to the committed record.
/// <para>
/// The record is the <c>scene-open</c> fact, which the boundary stamps with <c>loc</c> (the authored id of the place the
/// encounter happened in). The newest open scene is the encounter the confession is about. A confession's evidence span
/// must name that place — by label ("Guest room"), by id ("guest-room") or by every content word of the label ("guest" +
/// "room"). A span that names no place at all cannot be grounded and is refused: the contract told the writer to name
/// it, so silence is a failed beat, not a neutral one.
/// </para>
/// <para>
/// When there is no recorded place (a legacy journal, a pre-2026-11-21 session, a fixture), grounding is not judged: the
/// rule never invents a place to hold a confession to. That is not a fallback for the check — it is the absence of the
/// record the check reads.
/// </para>
/// </summary>
public static class ConfessionGrounding
{
    /// <summary>The journal code an ungrounded confession carries.</summary>
    public const string UngroundedCode = "DRAMA-EXT-016";

    /// <summary>The place the newest <c>scene-open</c> records: its id and its authored label, either of which may be null.</summary>
    public static (string? LocationId, string? Label) LatestEncounter(
        IReadOnlyList<Fact> facts,
        IReadOnlyList<LocationDefinition> locations)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(locations);

        Fact? newest = null;
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, "scene-open", StringComparison.Ordinal))
            {
                newest = fact;
            }
        }

        if (newest is null
            || !newest.Args.TryGetValue("loc", out var raw)
            || raw is not string locationId
            || string.IsNullOrWhiteSpace(locationId))
        {
            return (null, null);
        }

        string? label = null;
        foreach (var location in locations)
        {
            if (string.Equals(location.Id, locationId, StringComparison.Ordinal))
            {
                label = location.Label;
                break;
            }
        }

        return (locationId, label);
    }

    /// <summary>
    /// Whether a confession's evidence span names the recorded encounter place. A missing record or a blank span is not
    /// judged (returns true); a span that names another place is ungrounded.
    /// </summary>
    public static bool IsGrounded(string? evidenceSpan, string? locationId, string? label)
    {
        if (string.IsNullOrWhiteSpace(locationId) || string.IsNullOrWhiteSpace(evidenceSpan))
        {
            return true;
        }

        if (evidenceSpan.Contains(locationId, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(label))
        {
            if (evidenceSpan.Contains(label, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var words = label.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            var all = true;
            foreach (var word in words)
            {
                if (word.Length < 3)
                {
                    continue;
                }

                if (!ContainsWord(evidenceSpan, word))
                {
                    all = false;
                    break;
                }
            }

            if (all)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The sentence the contract adds when the beat carries her confession (the writer's instruction).</summary>
    public static string ContractClause(string? label)
    {
        var place = string.IsNullOrWhiteSpace(label) ? "the place it actually happened" : $"the {label}";
        return $"Her confession is grounded in what actually happened: she names {place} — where the encounter really was "
            + "— and what happened there. She does not move it to another room (not \"on this table\" when it was not "
            + "there) and does not invent a place. The committed encounter is the record, not her version of it.";
    }

    private static bool ContainsWord(string text, string word)
    {
        var index = 0;
        while ((index = text.IndexOf(word, index, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            var beforeOk = index == 0 || !char.IsLetterOrDigit(text[index - 1]);
            var afterIndex = index + word.Length;
            var afterOk = afterIndex >= text.Length || !char.IsLetterOrDigit(text[afterIndex]);
            if (beforeOk && afterOk)
            {
                return true;
            }

            index += word.Length;
        }

        return false;
    }
}
