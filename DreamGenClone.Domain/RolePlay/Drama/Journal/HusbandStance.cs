using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// D-124 / D-090 (C3, 2026-12-01): THE HUSBAND'S STANCE IS ONE MONOTONIC STATE, NOT A PER-BEAT LABEL.
/// <para>
/// Measured `b8141d12` beats 3 / 11 / 12: the journal said he <c>refuses</c>, then nine beats later the unaware act
/// wrote <c>unaware</c> with no beat in between showing a change — "the page follows the acts, not the man". D-124's
/// first slice (2026-11-28) made the beats that change the stance record it, and guarded the unaware act against every
/// non-unaware stance; that content was then dropped by the 2026-11-30 pack regeneration (D-149) and is restored at the
/// converters in C3.
/// </para>
/// <para>
/// This file is the ONE reader/writer rule. The stance is a single night-scoped value read newest-wins
/// (<see cref="Current"/>), and the KNOWLEDGE part of it is a ladder — <c>unaware</c> &lt; <c>suspects</c> &lt;
/// <c>knows-and-ignores</c> &lt; <c>confronts</c> — that never goes down: he cannot un-notice. The participation stances
/// (<c>watches</c>, <c>refuses</c>, <c>joins</c>, <c>passive-allow</c>, <c>permits</c>, <c>prefers-not-to-know</c>)
/// describe what he does about what he knows, sit OFF the ladder, and neither raise nor lower it.
/// </para>
/// <para>
/// The commit boundary applies <see cref="Regresses"/> to PROSE-EXTRACTED stance claims only
/// (<see cref="Code"/>): the extraction is a model and can write a stance the night has moved past. A beat's own
/// authored stance effect is the beat that changes the state, which is exactly what D-124 asks for, so it is never
/// filtered.
/// </para>
/// </summary>
public static class HusbandStance
{
    /// <summary>The fact that records his position.</summary>
    public const string FactType = "husband-stance";

    /// <summary>The initial stance: a husband who has not noticed anything yet.</summary>
    public const string Unaware = "unaware";

    /// <summary>The named code journaled when a prose-extracted stance would move the night backwards.</summary>
    public const string Code = "DRAMA-STANCE-001";

    /// <summary>The knowledge rungs, lowest first. Off-ladder stances return null from <see cref="KnowledgeLevel"/>.</summary>
    private static readonly string[] KnowledgeLadder = [Unaware, "suspects", "knows-and-ignores", "confronts"];

    /// <summary>The rung a stance occupies, or null for a participation stance (off the ladder).</summary>
    public static int? KnowledgeLevel(string? stance)
    {
        if (string.IsNullOrWhiteSpace(stance))
        {
            return null;
        }

        var index = Array.FindIndex(KnowledgeLadder, level => string.Equals(level, stance, StringComparison.Ordinal));
        return index < 0 ? null : index;
    }

    /// <summary>
    /// The night's current stance: the newest <c>husband-stance</c> fact in commit order, or <see cref="Unaware"/> when
    /// none is recorded. The default is the model's INITIAL value (a husband who has not noticed), not a silent fallback
    /// for a missing input: every session starts unaware by design (D-124).
    /// </summary>
    public static string Current(IEnumerable<Fact> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);

        var stance = Unaware;
        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, FactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue("stance", out var value)
                && value is string tag
                && tag.Length > 0)
            {
                stance = tag;
            }
        }

        return stance;
    }

    /// <summary>
    /// Whether a proposed stance would move the night BACKWARDS. Two rules, both from the measured flip:
    /// (1) once anything but <c>unaware</c> is recorded, he cannot become unaware in the same night — he cannot
    /// un-notice; (2) on the knowledge ladder a lower rung may not follow a higher one. A participation stance never
    /// regresses anything (it is off the ladder), and the same stance is not a change.
    /// </summary>
    public static bool Regresses(string current, string proposed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(current);
        ArgumentException.ThrowIfNullOrWhiteSpace(proposed);

        if (string.Equals(current, proposed, StringComparison.Ordinal))
        {
            return false;
        }

        if (string.Equals(proposed, Unaware, StringComparison.Ordinal))
        {
            return true;
        }

        if (KnowledgeLevel(current) is not { } from || KnowledgeLevel(proposed) is not { } to)
        {
            return false;
        }

        return to < from;
    }

    /// <summary>
    /// The one-line prompt statement of the state, named in the D-137 style: <c>Ken's stance right now: unaware.</c>
    /// The writer must know what the man knows before it writes what he does.
    /// </summary>
    public static string Note(string displayName, string stance)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentException.ThrowIfNullOrWhiteSpace(stance);
        return displayName + "'s stance right now: " + stance + ".";
    }
}
