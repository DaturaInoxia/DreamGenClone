namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-079 (2026-11-26, session a0be8977 beat 13): REFUSAL MUST HAVE A REASON. The crossing propensity used to be a mean of three
/// unrelated terms - libido, <c>1 - assertiveness</c>, tension - which gave her desire only a third of the vote, counted CONFLICT
/// in favour of accepting, and never read arousal, conscience, boundary, risk or the husband at all. A cast with desire 81, arousal
/// 65 and low boundaries scored 0.743, lost a 0.895 roll, and refused at the moment she was moving toward the man; the prose then
/// had to invent a reason the engine never had.
/// <para>
/// The replacement is two-sided and monotone: what she WANTS against what STOPS her, with the difference mapped through a bounded
/// ramp. Every refusal that survives now has a dominant cause that can be named on the page, which is the contract's job (see
/// <see cref="CauseClause"/> for the other half of this defect).
/// </para>
/// </summary>
public static class DesireAcceptance
{
    /// <summary>Weight of her libido in what she wants.</summary>
    public const string DesireLibido = "0.45";

    /// <summary>Weight of her arousal in what she wants - the state that says how much she wants it NOW.</summary>
    public const string DesireArousal = "0.35";

    /// <summary>Weight of the pair's attraction in what she wants.</summary>
    public const string DesireAttraction = "0.20";

    /// <summary>Weight of her conscience in what stops her.</summary>
    public const string ResistanceConscience = "0.40";

    /// <summary>Weight of her boundary in what stops her.</summary>
    public const string ResistanceBoundary = "0.25";

    /// <summary>Weight of exposure - the husband present, or the pair's concealment - in what stops her.</summary>
    public const string ResistanceExposure = "0.20";

    /// <summary>Weight of guilt in what stops her.</summary>
    public const string ResistanceGuilt = "0.15";

    /// <summary>
    /// The slope of the accept ramp. CEL has no <c>exp</c>, so a true sigmoid is unavailable; a clamped linear ramp is monotone,
    /// bounded and - unlike the mean it replaces - tells the truth about direction. 1.15 puts the floor and the cap about 0.42
    /// either side of even odds, so a cast has to be decisively stopped before a refusal becomes likely.
    /// </summary>
    public const string Slope = "1.15";

    /// <summary>
    /// D-297 (operator outcome 2026-12-09): SEXUAL FRUSTRATION MOVES HER TOWARD THE ADVANCE. A wife whose marriage gives
    /// her little is closer to willing; a fully satisfied one is less likely to fall. The term is the couple's own
    /// satisfaction (the dead bedroom), the husband-dyad's resentment, and the attention deficit. Read through
    /// <c>spouse(wife)</c> so the formula does not need the husband bound in the beat (the advance binds only the pair).
    /// </summary>
    public const string FrustrationSatisfaction = "0.20";

    /// <summary>Weight of the husband-dyad's resentment in the frustration term.</summary>
    public const string FrustrationResentment = "0.10";

    /// <summary>Weight of her unmet attention in the frustration term.</summary>
    public const string FrustrationDeficit = "0.10";

    /// <summary>The propensity expression an acceptance check carries, in CEL, for the named roles.</summary>
    public static string Cel(string wife, string other, string husband)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(wife);
        ArgumentException.ThrowIfNullOrWhiteSpace(other);
        ArgumentException.ThrowIfNullOrWhiteSpace(husband);

        var desire = $"({DesireLibido} * (agent({wife}).sex.libido / 100)"
            + $" + {DesireArousal} * (agent({wife}).affect.arousal / 100)"
            + $" + {DesireAttraction} * (dyad({wife}, {other}).attraction / 100))";
        // Exposure is the PRIVACY OF WHERE SHE IS, not a dyad dimension. The first version read `dyad.concealment`, which nothing
        // in the pack ever writes - so it sat at 0 and charged the maximum exposure penalty in a locked den with nobody else in
        // the building. A measured night refused twice at 0.64 and 0.72 for that reason alone. `location.privacy` is authored,
        // live, and already the reading the ladder's own interest uses for the same question: how likely is she to be seen.
        var exposure = $"(1 - (location({wife}).privacy / 100))";
        var resistance = $"({ResistanceConscience} * (agent({wife}).disposition.conscience / 100)"
            + $" + {ResistanceBoundary} * (agent({wife}).disposition.boundaryFirmness / 100)"
            + $" + {ResistanceExposure} * {exposure}"
            + $" + {ResistanceGuilt} * (agent({wife}).affect.guilt / 100))";

        // D-297: the frustration term, on the desire side of the ramp. The spouse is the husband by definition of the
        // genre; `spouse()` fails loudly on a cast with no couple rather than silently reading zero.
        var frustration = $"({FrustrationSatisfaction} * (1 - (couple({wife}, spouse({wife})).intimacy.satisfaction({wife}) / 100))"
            + $" + {FrustrationResentment} * (dyad({wife}, spouse({wife})).resentment / 100)"
            + $" + {FrustrationDeficit} * (agent({wife}).need.attentionDeficit / 100))";

        return $"clamp(0.5 + {Slope} * ({desire} - {resistance}) + {frustration}, 0.02, 0.98)";
    }

    /// <summary>Whether a propensity string is this formula, so the derivation test can exclude it deliberately.</summary>
    public static bool IsAcceptanceFormula(string? propensity)
        => propensity is not null
           && propensity.StartsWith($"clamp(0.5 + {Slope} * ", StringComparison.Ordinal);

    /// <summary>
    /// Why she refused, in the words the contract asks the writer for. The dominant resistance term is named, so the page shows the
    /// reason the engine actually had instead of inventing one (the audit night invented pride for a woman whose conscience is 81).
    /// </summary>
    public static string CauseClause(string wife, string other, string husband)
        => $"If she refuses, the page names the reason the numbers give her - her conscience ({ResistanceConscience} of the vote), "
            + $"her own line ({ResistanceBoundary}), the risk of being seen (how private the place is), "
            + $"or guilt ({ResistanceGuilt}) - and it is the strongest of those that decides it. She does not refuse because he said "
            + "it badly.";

    /// <summary>
    /// Phase 1 of EROTIC-ARC-PLAN (2026-12-02): ACCEPTANCE MUST HAVE A REASON TOO. The refusal has carried a named cause since
    /// D-079; the acceptance carried none, so a night could escalate without the page ever saying why she let it happen -
    /// which is the difference between erotica and mechanics. The mirror of <see cref="CauseClause"/>: the desire terms are
    /// named with their weights, the strongest one is the reason, and the writer is told it is NOT his persuasion.
    /// </summary>
    public static string AcceptanceClause(string wife, string other, string husband)
        => $"If she lets it happen, the page names what moved her - her want of it ({DesireLibido} of the vote, "
            + $"agent({wife}).sex.libido), how aroused she is right now ({DesireArousal}, agent({wife}).affect.arousal), "
            + $"what she feels for him (how close the pair are, {DesireAttraction}, dyad({wife}, {other}).attraction), "
            + "or how little the marriage is giving her (its satisfaction, her unmet attention, the resentment she "
            + "carries) - and it is the strongest of those that decides it, in her own words at the moment she decides. "
            + "She does not give in because he argued well.";
}
