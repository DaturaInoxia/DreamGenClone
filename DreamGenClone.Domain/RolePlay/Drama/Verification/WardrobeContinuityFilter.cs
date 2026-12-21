namespace DreamGenClone.Domain.RolePlay.Drama.Verification;

/// <summary>
/// D-192 (2026-12-05): a verifier answer can put a NOTE in the violations array even when its own evidence says the
/// scene is consistent — the measured case is session <c>abb4649d</c> step 33, where the evidence read *"the lace is
/// recorded Worn; the scene moves it aside but does not complete removal, so this is consistent"* and was still reported
/// as a <c>wardrobeStateRegression</c>. An adjustment (moved aside, opened, pushed up/down) is not a removal and is
/// consistent with a Worn/Adjusted record; the extractor records the adjustment as a fact. This filter drops that class
/// of self-contradictory note so a correct page is never failed by it.
/// <para>
/// It is deliberately narrow: it only drops a <see cref="VerificationClass.WardrobeContinuity"/> violation whose evidence
/// is a <c>wardrobeStateRegression</c> AND explicitly says the scene only moved/opened the garment and did not complete
/// a removal. A real removal (the garment ends the beat off) is never dropped.
/// </para>
/// </summary>
public static class WardrobeContinuityFilter
{
    private static readonly string[] AdjustmentOnlyPhrases =
    [
        "does not complete removal",
        "does not complete a removal",
        "not a completed removal",
        "only moved aside",
        "only moves it aside",
        "so this is consistent",
        "is consistent with the record",
    ];

    private static readonly string[] CompletedRemovalPhrases =
    [
        "completed removal",
        "took it off",
        "taken off",
        "had no dress",
        "ends the beat off",
        "no longer on",
    ];

    /// <summary>
    /// D-208 (2026-12-07, operator session 09608e39 step 15): a garment recorded Removed that the scene explicitly puts
    /// BACK ON is a re-dress transition, not a regression. The session's return beat had the wife take her coat down and
    /// put it on to go back to the party; the verifier reported `wardrobeStateRegression`/`namedNotWorn` on the coat and
    /// failed the step after three repairs. The operator: "she should be allowed to put it on." These phrases are the
    /// explicit dressing; the claim is dropped when the evidence shows one and the state is Removed.
    /// </summary>
    private static readonly string[] ReDressPhrases =
    [
        "put it on",
        "put it back on",
        "put the coat on",
        "put the heavy coat on",
        "drew it on",
        "drew the coat on",
        "pulled it on",
        "pulled the coat on",
        "shrugged it on",
        "shrugged the coat on",
        "slipped it on",
        "slipped the coat on",
        "took down the heavy coat and put it on",
    ];

    /// <summary>
    /// D-239 (2026-12-08, session deabdb94 step 15): a page that REMOVES a garment recorded Worn or Adjusted is not a
    /// state-of-dress regression. The verifier prompt says so plainly ("A removal of a Worn or Adjusted garment is
    /// otherwise NOT a regression by itself; the page may undress further than the staging needs, and the extractor
    /// records the removal"), but the model reported "the dress is recorded Adjusted (worn) and is fully removed with no
    /// re-dress" on all three attempts and failed a wife.seek-attention beat with no staging line at all. The D-192
    /// filter kept a completed removal as a real regression, which contradicted the operator's D-228 rule; the removal is
    /// dropped unless the evidence quotes the contract's staging line that the garment stays on (the one case the rule
    /// keeps). The Removed-shown-worn regression (D-228) is untouched: its evidence says "recorded Removed", never
    /// "recorded Worn/Adjusted and removed".
    /// </summary>
    public static bool IsRemovalOfWornOrAdjustedNote(VerificationViolation violation)
    {
        ArgumentNullException.ThrowIfNull(violation);

        if (violation.Class != VerificationClass.WardrobeContinuity
            || !violation.Evidence.Contains(VerificationKinds.WardrobeStateRegression, StringComparison.Ordinal))
        {
            return false;
        }

        var recordedWornOrAdjusted =
            violation.Evidence.Contains("recorded Worn", StringComparison.OrdinalIgnoreCase)
            || violation.Evidence.Contains("recorded Adjusted", StringComparison.OrdinalIgnoreCase);
        if (!recordedWornOrAdjusted)
        {
            return false;
        }

        // D-382 (2026-12-15, session 1e56d413 step 3): the operator's rule — the recorded list is a baseline, not an
        // allowlist; a new garment is allowed, but a recorded Worn/Adjusted garment REPLACED by different clothes with no
        // shown or logical explanation is a regression. That claim is not the D-239 undressing removal this filter drops;
        // keep it.
        foreach (var phrase in ReplacementPhrases)
        {
            if (violation.Evidence.Contains(phrase, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        var removed = false;
        foreach (var phrase in RemovalOfWornPhrases)
        {
            if (violation.Evidence.Contains(phrase, StringComparison.OrdinalIgnoreCase))
            {
                removed = true;
                break;
            }
        }

        if (!removed)
        {
            return false;
        }

        // The one removal the rule keeps: the contract's staging line says the garment stays on.
        foreach (var phrase in StaysOnPhrases)
        {
            if (violation.Evidence.Contains(phrase, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The removal words a claim can use while the record is Worn/Adjusted.</summary>
    private static readonly string[] RemovalOfWornPhrases =
    [
        "removed",
        "removal",
        "stepped out of",
        "worked the dress down",
        "dragged the dress up over",
        "over her head",
        "off her hips",
        "took it off",
        "let it fall",
        "dropped it",
        "no re-dress",
    ];

    /// <summary>The staging words that make the removal a real regression (the contract said it stays on).</summary>
    private static readonly string[] StaysOnPhrases =
    [
        "stays on",
        "staged:",
        "clothed act",
        "contract says it stays",
        "contract's staging line",
    ];

    /// <summary>D-382: a recorded wear replaced by different clothes (the continuity the list protects, not the D-239
    /// undressing removal the filter drops).</summary>
    private static readonly string[] ReplacementPhrases =
    [
        "replaced by",
        "replacement",
        "different garment",
        "different clothes",
        "other clothes",
        "another garment",
    ];

    /// <summary>Drops the self-contradictory wardrobe notes; every other violation is kept in order.</summary>
    public static IReadOnlyList<VerificationViolation> DropAdjustmentNotes(IReadOnlyList<VerificationViolation> violations)
    {
        ArgumentNullException.ThrowIfNull(violations);

        var kept = new List<VerificationViolation>(violations.Count);
        foreach (var violation in violations)
        {
            if (!IsAdjustmentOnlyNote(violation)
                && !IsValidReDressNote(violation)
                && !IsRemovalOfWornOrAdjustedNote(violation)
                && !IsUncorroboratedRemovedShownWorn(violation))
            {
                kept.Add(violation);
            }
        }

        return kept;
    }

    /// <summary>True when the violation is the measured "the scene only moved it aside, so it is consistent" note.</summary>
    public static bool IsAdjustmentOnlyNote(VerificationViolation violation)
    {
        ArgumentNullException.ThrowIfNull(violation);

        if (violation.Class != VerificationClass.WardrobeContinuity
            || !violation.Evidence.Contains(VerificationKinds.WardrobeStateRegression, StringComparison.Ordinal))
        {
            return false;
        }

        var adjustment = false;
        foreach (var phrase in AdjustmentOnlyPhrases)
        {
            if (violation.Evidence.Contains(phrase, StringComparison.OrdinalIgnoreCase))
            {
                adjustment = true;
                break;
            }
        }

        if (!adjustment)
        {
            return false;
        }

        // If the evidence also names a completed removal, it is a real regression and stays.
        foreach (var phrase in CompletedRemovalPhrases)
        {
            if (violation.Evidence.Contains(phrase, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// D-208 (2026-12-07, operator session 09608e39 step 15): a garment the wardrobe records as Removed that the scene
    /// explicitly puts back on is a RE-DRESS transition, not a regression. The measured case: the wife returns from the
    /// private room to the party and "took down the heavy coat and put it on" — the verifier called it a
    /// <c>wardrobeStateRegression</c>/<c>namedNotWorn</c> and failed the return after three repairs. The operator:
    /// "she should be allowed to put it on." A claim is dropped only when its evidence carries the Removed state AND an
    /// explicit dressing phrase; a garment shown worn with no dressing stays a real regression.
    /// </summary>
    public static bool IsValidReDressNote(VerificationViolation violation)
    {
        ArgumentNullException.ThrowIfNull(violation);

        if (violation.Class != VerificationClass.WardrobeContinuity
            || (!violation.Evidence.Contains(VerificationKinds.NamedNotWorn, StringComparison.Ordinal)
                && !violation.Evidence.Contains(VerificationKinds.WardrobeStateRegression, StringComparison.Ordinal)))
        {
            return false;
        }

        if (!violation.Evidence.Contains("Removed", StringComparison.Ordinal))
        {
            return false;
        }

        var reDress = false;
        foreach (var phrase in ReDressPhrases)
        {
            if (violation.Evidence.Contains(phrase, StringComparison.OrdinalIgnoreCase))
            {
                reDress = true;
                break;
            }
        }

        if (!reDress)
        {
            return false;
        }

        // A claim that also names a completed removal of the same garment is a contradiction, not a re-dress.
        foreach (var phrase in CompletedRemovalPhrases)
        {
            if (violation.Evidence.Contains(phrase, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// D-315 follow-up (2026-12-11, session 52b3225c step 24): a Removed-shown-worn claim is kept only when the prose it
    /// quotes actually names the removed garment. The measured case: the page said "in her lace and nothing else" (the
    /// dress was Removed; the lace is the underwear) and the model verifier still wrote "dress recorded Removed, shown
    /// worn" — the page never shows the dress. The evidence shape is "&lt;prose&gt; — &lt;garment&gt; recorded Removed,
    /// shown worn ..."; if the quoted prose does not contain the garment, the claim is uncorroborated and is dropped. A
    /// real "her dress smoothed down" keeps it.
    /// </summary>
    public static bool IsUncorroboratedRemovedShownWorn(VerificationViolation violation)
    {
        ArgumentNullException.ThrowIfNull(violation);

        if (violation.Class != VerificationClass.WardrobeContinuity
            || !violation.Evidence.Contains(VerificationKinds.WardrobeStateRegression, StringComparison.Ordinal)
            || !violation.Evidence.Contains("shown worn", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var removed = violation.Evidence.IndexOf("recorded Removed", StringComparison.OrdinalIgnoreCase);
        if (removed < 0)
        {
            return false;
        }

        var dash = violation.Evidence.LastIndexOf('—', removed);
        if (dash < 0)
        {
            return false;
        }

        var prose = violation.Evidence[..dash];
        var garmentPart = violation.Evidence[(dash + 1)..removed].Trim();
        if (garmentPart.Length == 0)
        {
            return false;
        }

        var words = garmentPart.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var garment = words[^1];
        return garment.Length >= 3 && !prose.Contains(garment, StringComparison.OrdinalIgnoreCase);
    }
}
