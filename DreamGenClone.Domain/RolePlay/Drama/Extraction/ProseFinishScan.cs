using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Domain.RolePlay.Drama.Extraction;

/// <summary>
/// A deterministic safety net for the one prose finish the extractor kept missing (session `6b17084d` step 12): a
/// stop-at-act penetrative beat whose scene says, in a completed sentence, that HE finished inside her. Ruling A
/// (2026-12-06) says that page is the record: the finish must be committed NON-TERMINAL (<c>in-act: 1</c>) so the state
/// agrees with the reader, the beat still does not end, and the contract breach is journaled as a ladderClimax deviation.
/// <para>
/// This scans the SHARED SCENE only, never a position's interiority: a position private saying "he finished" is not the
/// reader-visible event. It requires a capitalized <c>He</c> (or "the other man") and a PAST-tense verb, so a hypothesis
/// ("if he finishes inside her") or a plan ("he will finish") does not match; the inside-her phrase must be in the same
/// clause window. Only the penetrative family is scanned, because that is the only family whose his-finish place the
/// prose names this way; the other families' releases are left to the extractor and the five aliases.
/// </para>
/// </summary>
public static class ProseFinishScan
{
    private static readonly Regex HisInsideFinish = new(
        @"\b(?:He|The other man)\s+(?:finished|came|ejaculated|spilled)\b[^.!?]{0,80}\b(?:inside|in|deep in)\s+(?:her|me)\b",
        RegexOptions.CultureInvariant);

    /// <summary>The his-finish location this scan can prove; the only place the phrase "inside her" names.</summary>
    public const string InsideHerPlace = "Inside Her";

    /// <summary>
    /// The finish fact this scene states, or null. <paramref name="bindings"/> supplies the bound other man and wife;
    /// <paramref name="actCode"/> is the beat's own intimacy code (the family is read from it, never from the place).
    /// </summary>
    public static ExtractedFact? Scan(
        string? scene,
        IReadOnlyDictionary<string, string> bindings,
        string? actCode)
    {
        ArgumentNullException.ThrowIfNull(bindings);

        if (string.IsNullOrWhiteSpace(scene)
            || actCode is null
            || !string.Equals(FinishMoveSelector.ActFamilyOf(actCode), "penetrative", StringComparison.Ordinal))
        {
            return null;
        }

        var match = HisInsideFinish.Match(scene);
        if (!match.Success
            || !bindings.TryGetValue(DramaRoles.Other, out var other)
            || !bindings.TryGetValue(DramaRoles.Wife, out var wife)
            || string.IsNullOrWhiteSpace(other)
            || string.IsNullOrWhiteSpace(wife))
        {
            return null;
        }

        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = other,
            ["b"] = wife,
            ["act"] = "penetrative",
            ["place"] = InsideHerPlace,
        };

        return new ExtractedFact(
            other,
            "finish",
            FactProvenance.Prose,
            "Public",
            PlannedCheckId: null,
            args,
            Confidence: 1m,
            EvidenceSpan: match.Value);
    }
}
