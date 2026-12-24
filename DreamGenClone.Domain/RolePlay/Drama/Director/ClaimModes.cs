using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>Axis A of D-063: what she decides. The enum order is the tie-break order for equal weights.</summary>
public enum ClaimMode
{
    /// <summary>No. A loyal wife may also tell her husband about the advance and let his reaction inform her.</summary>
    Refuse,

    /// <summary>Mention the advance and watch what he does with it - a probe, not a permission ask.</summary>
    TestHim,

    /// <summary>Be alone with him, behind the husband's back - her willingness, on her own account.</summary>
    Secret,

    /// <summary>Tell the husband something true that hides the intent.</summary>
    Facade,

    /// <summary>Act on an arrangement or a permission he has actually given.</summary>
    Permitted,

    /// <summary>Bring him in - threesome or cuckold.</summary>
    Include,
}

/// <summary>One mode and the weight this cast gives it.</summary>
public sealed record ClaimModeWeight(ClaimMode Mode, decimal Weight);

/// <summary>
/// D-063: the plan for one claim beat - the ordered weights, the mode she is planned to reach, and the one-line disposition
/// note the writer is given so the prose is written from THIS cast's numbers rather than from a trope.
/// </summary>
public sealed record ClaimModePlan(
    IReadOnlyList<ClaimModeWeight> Ordered,
    ClaimMode Planned,
    string DispositionNote);

/// <summary>What the policy reads. Every value is a live state reading; nothing here is a trope.</summary>
public sealed record ClaimModeInput(
    decimal Conscience,
    decimal BoundaryFirmness,
    decimal Attachment,
    decimal Receptivity,
    decimal Exhibitionism,
    decimal Libido,
    string? Arrangement,
    bool FacadeThemeLive = false,
    bool StagThemeLive = false,
    bool HusbandWatches = false,
    bool HusbandJoins = false);

/// <summary>
/// D-063 (2026-11-26, session <c>be1a52d0</c>): CLAIM MODES. Beat 9's demand contained *"Ken hears it from you before the
/// coffee's on"* and the engine recorded only <c>decided{answer: agreed, demand: commit}</c> - the husband axis was never
/// recorded, and the mode she chose was never a value at all.
/// <para>
/// This is the policy that makes it one: the weights come from HER dimensions plus the arrangement and the live themes, never
/// from a trope. The measured proof is that the two casts already played give different orders - <c>be1a52d0</c>'s Becky
/// (conscience 30.6, attachment 10.8, libido 86.1) ranks <c>secret</c> far above everything, while a loyal cast (conscience and
/// attachment both high) ranks <c>refuse</c>/<c>test-him</c> above it. Same engine, same night, different marriage.
/// </para>
/// <para>
/// <b>Reachability:</b> <c>arrangement: none</c> means NO STANDING PERMISSION, not that permission is impossible - every mode is
/// reachable and the weights decide. <c>permitted</c> and <c>include</c> are gated at PLAN time on the husband axis having moved
/// on the page (a <c>husband-stance</c> of <c>watches</c>/<c>joins</c>/<c>passive-allow</c>), which is the handoff's own proposal
/// for its open question 1.
/// </para>
/// </summary>
public static class ClaimModes
{
    /// <summary>Attachment below this means she does not feel the betrayal, so secrecy needs no reason (D-063 section 2).</summary>
    public const decimal AttachmentAnchor = 25m;

    /// <summary>The arrangement value that means "no standing permission" rather than "permission is impossible".</summary>
    public const string NoArrangement = "none";

    /// <summary>The ordered weights and the planned mode for this cast.</summary>
    public static ClaimModePlan Compute(ClaimModeInput input, ClaimModeSettings settings)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (settings is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "ClaimModes: EngineSettings.claimModes is required; claim-mode weights and bonuses have no code defaults.");
        }

        var ownAccount = settings.AttachmentCeiling - input.Attachment;
        if (ownAccount < 0m)
        {
            ownAccount = 0m;
        }

        var arrangement = HasStandingPermission(input.Arrangement);

        var facadeBonus = 0m;
        if (input.FacadeThemeLive)
        {
            facadeBonus = settings.FacadeThemeBonus;
        }

        var stagBonus = 0m;
        if (input.StagThemeLive)
        {
            stagBonus = settings.StagThemeBonus;
        }

        var husbandJoinsBonus = 0m;
        if (input.HusbandJoins)
        {
            husbandJoinsBonus = settings.HusbandJoinsBonus;
        }

        var husbandWatchesBonus = 0m;
        if (input.HusbandWatches)
        {
            husbandWatchesBonus = settings.HusbandWatchesBonus;
        }

        var permittedWeight = settings.PermittedNoArrangementWeight;
        if (arrangement)
        {
            permittedWeight = settings.PermittedArrangementWeight;
        }

        var weights = new List<ClaimModeWeight>(6)
        {
            // Secrecy is the willingness mode: appetite and the thrill of the risk carry it, a conscience holds it back, and a
            // strong attachment is what makes it cost something.
            new(ClaimMode.Secret,
                (input.Libido * 0.40m) + (input.Receptivity * 0.30m) + (input.Exhibitionism * 0.20m)
                + (ownAccount * 0.30m) - (input.Conscience * 0.40m)),

            // The facade is the exhibitionist's mode: a lie that can be enjoyed in public.
            new(ClaimMode.Facade,
                (input.Exhibitionism * 0.30m) + (ownAccount * 0.15m) - (input.Conscience * 0.20m)
                + facadeBonus),

            // Bringing him in is the husband axis's mode, and its weight is what a stag theme or a watching husband adds.
            // The husband axis is what makes this mode the one she reaches: a joining husband outweighs any appetite term,
            // and a watching one lifts it without overtaking secrecy on its own.
            new(ClaimMode.Include,
                (input.Exhibitionism * 0.30m) + stagBonus
                + husbandJoinsBonus + husbandWatchesBonus),

            // Probing him is the conscience mode: she does not decide alone, she finds out what he would think.
            new(ClaimMode.TestHim,
                (input.Conscience * 0.30m) + (input.BoundaryFirmness * 0.30m) + (input.Attachment * 0.20m)),

            // Refusal is the boundary mode, and it also carries the loyalty that will not be bought by appetite.
            new(ClaimMode.Refuse,
                (input.Conscience * 0.25m) + (input.BoundaryFirmness * 0.45m) + (input.Attachment * 0.15m)),

            // A standing arrangement never zeroes the others and is never zero itself (D-063 section 2, rule 4).
            new(ClaimMode.Permitted, permittedWeight),
        };

        // Highest weight first; equal weights fall to the enum order, which is a fixed, documented tie-break.
        weights.Sort((left, right) =>
        {
            var byWeight = right.Weight.CompareTo(left.Weight);
            return byWeight != 0 ? byWeight : left.Mode.CompareTo(right.Mode);
        });

        var planned = Planned(weights, input);
        return new ClaimModePlan(weights, planned, Disposition(planned, input));
    }

    private static bool HasStandingPermission(string? arrangement)
        => !string.IsNullOrWhiteSpace(arrangement)
            && !string.Equals(arrangement, NoArrangement, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The planned mode: the heaviest ELIGIBLE one. <c>permitted</c> needs a standing arrangement and <c>include</c> needs the
    /// husband axis to have moved on the page - a weight is not permission.
    /// </summary>
    private static ClaimMode Planned(IReadOnlyList<ClaimModeWeight> ordered, ClaimModeInput input)
    {
        foreach (var weight in ordered)
        {
            if (weight.Mode == ClaimMode.Permitted && !HasStandingPermission(input.Arrangement))
            {
                continue;
            }

            if (weight.Mode == ClaimMode.Include && !(input.HusbandWatches || input.HusbandJoins))
            {
                continue;
            }

            return weight.Mode;
        }

        return ClaimMode.Refuse;
    }

    /// <summary>
    /// The one line the writer is given. It says what this marriage's numbers mean, so the prose stops making an appetite wife
    /// hesitate for permission and stops giving a loyal wife a decision she has not made.
    /// </summary>
    private static string Disposition(ClaimMode planned, ClaimModeInput input)
    {
        var willing = planned is ClaimMode.Secret or ClaimMode.Facade or ClaimMode.Include or ClaimMode.Permitted;
        if (willing)
        {
            var risk = input.Exhibitionism >= 60m || input.Receptivity >= 70m
                ? "If she hesitates at all, it is about who sees, not about whether it is wrong."
                : "If she hesitates, it is about what it costs her afterwards, not about whether she is allowed.";
            return "She is already willing - do not make her hesitate for permission or guilt. " + risk;
        }

        if (planned == ClaimMode.TestHim)
        {
            return "She is not willing yet. Her first move is to find out what her husband would think, and his answer decides "
                + "the night. Show her putting it to him and show the one concrete thing he does with it.";
        }

        return "She is not willing. Her boundary is firm and her conscience is loud: she does not decide alone, and this beat is "
            + "her finding out - or refusing - rather than her agreeing.";
    }

    /// <summary>The mode as the fact vocabulary spells it (D-063 section 3.1).</summary>
    public static string Tag(ClaimMode mode) => mode switch
    {
        ClaimMode.Refuse => "refuse",
        ClaimMode.TestHim => "test-him",
        ClaimMode.Secret => "secret",
        ClaimMode.Facade => "facade",
        ClaimMode.Permitted => "permitted",
        ClaimMode.Include => "include",
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown claim mode."),
    };

    /// <summary>
    /// D-063/D-154: whether a theme family is live, read from the journal's own vocabulary. The engine journals
    /// <c>theme-ignited {theme: '…'}</c> (<see cref="ThemeIgnition.IgnitedFactType"/>, THEMES-IGNITE 2026-11-21); the
    /// claim-mode policy reads that fact, never a naming convention. Measured defect (session <c>882f9755</c>, step 6):
    /// the previous reading scanned fact ids for the prefix <c>"theme."</c> - with a dot - which the hyphenated
    /// vocabulary can never match, so a live stag-vixen theme lifted the include mode by nothing and a sanctioned night
    /// planned her refusal. One reader, shared by nothing else: the flags are this policy's own input.
    /// </summary>
    public static bool ThemeLive(IEnumerable<Fact> facts, string family)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentException.ThrowIfNullOrWhiteSpace(family);

        foreach (var fact in facts)
        {
            if (string.Equals(fact.FactTypeId, ThemeIgnition.IgnitedFactType, StringComparison.Ordinal)
                && fact.Args.TryGetValue("theme", out var value)
                && value is string theme
                && string.Equals(theme, family, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
