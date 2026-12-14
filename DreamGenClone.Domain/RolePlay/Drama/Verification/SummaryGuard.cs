using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Domain.RolePlay.Drama.Verification;

/// <summary>
/// D-315 (2026-12-11, session `6b17084d` step 14): the close call writes a recap, and the recap is fed into the next
/// beat's scene memory. When the beat's contract forbids a discovery ("a discovery of the affair", the concealed watcher
/// family), a recap that says "Ken walked in on…" is the only place the forbidden discovery exists, and it propagates it
/// to the next beat. The guard discards such a recap instead of committing it; the scene's own verdict still decides the
/// step's facts.
/// <para>
/// This is not a story verdict: the summary is optional (D-192) and a discarded one never fails the step. The one
/// exemption is the beat whose own contract decides the discovery — <c>watch.confront</c>, whose must-not says so
/// explicitly.
/// </para>
/// </summary>
public static class SummaryGuard
{
    public const string ForbiddenDiscoveryReason =
        "the summary asserts a discovery the beat's must-not forbids; the recap was discarded rather than fed to the next "
        + "beat's scene memory";

    /// <summary>The beats whose contract deliberately decides a discovery (the clause names watch.confront itself).</summary>
    private static readonly string[] DiscoveryDecidedBeats = ["watch.confront"];



    /// <summary>
    /// The reason the summary must be discarded, or null when it may be committed. The beat's first position carries the
    /// contract (the same rule <see cref="Extraction.FactReconciler"/> uses for the prose facts).
    /// </summary>
    public static string? Forbidden(StepPlan plan, string? summary)
    {
        ArgumentNullException.ThrowIfNull(plan);

        if (string.IsNullOrWhiteSpace(summary) || plan.Positions.Count == 0)
        {
            return null;
        }

        if (DiscoveryDecidedBeats.Contains(plan.StoryletId, StringComparer.Ordinal))
        {
            return null;
        }

        var forbidsDiscovery = plan.Positions[0].Contract.MustNot.Any(clause =>
            DeterministicVerifier.ContentWords(clause).Contains("discovery", StringComparer.OrdinalIgnoreCase));
        if (!forbidsDiscovery)
        {
            return null;
        }

        return DiscoveryProse.IsAsserted(summary) ? ForbiddenDiscoveryReason : null;
    }
}
