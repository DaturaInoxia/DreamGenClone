using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-379 S3 (2026-12-15): STATE-AWARE EXPOSURE. An exposed act (the undress act and every window-gated act above it) is
/// judged where the pair ACTUALLY are, against the live place, the live visible occupancy, the encounter frame's
/// <c>privacyFloor</c>, and the committed wardrobe/exposure state:
/// <list type="bullet">
/// <item>the act's authored window arm declares that it needs an exposure window (the design's "property of the act
/// payload", never a guess in the selector);</item>
/// <item>the live place's authored <c>undressLimit</c> is the physical cap, lifted by the pair's live concealment
/// (visible-alone = hidden; a dyad cover lifts by its own kind) exactly as <see cref="SceneBriefBuilder"/> reads the
/// brief's UndressLimit;</item>
/// <item>the frame's frozen <c>privacyFloor</c> (when an encounter frame is open) is the privacy the encounter's own
/// policy demands; a place below it cannot host the exposure act until the route reaches a place that meets it;</item>
/// <item>visible occupancy ignores a concealed watcher (D-317): he is at the place but is not the pair's audience, so he
/// does not stop their window.</item>
/// </list>
/// <para>
/// This is a gate on the act's own exposure requirement, not a second router and not a hardcoded "private = naked ladder
/// / public = no encounter": the live place's limit, the frame's floor and visible occupancy are the source. A place that
/// cannot host the required depth makes the candidate ineligible with a named reason; the frame's route machinery (S2)
/// is the only thing that moves the pair to a place that can.
/// </para>
/// </summary>
public static class ExposurePolicy
{
    /// <summary>The named failure for a full-undress act in a place whose exposure cap is below full.</summary>
    public const string FullUndressFailure = "exposure:full-undress-not-allowed-here";

    /// <summary>The named failure for a bare-contact act in a place whose exposure cap is below bare.</summary>
    public const string BareContactFailure = "exposure:bare-contact-not-allowed-here";

    /// <summary>The named failure for a freed-contact act in a place whose exposure cap is below freed.</summary>
    public const string FreedContactFailure = "exposure:freed-contact-not-allowed-here";

    /// <summary>The named failure for a cloth-contact act in a place whose exposure cap is below cloth.</summary>
    public const string ClothContactFailure = "exposure:cloth-contact-not-allowed-here";

    /// <summary>The named failure when the actor-risk cap is the leg that refuses the act.</summary>
    public const string ActorRiskFailure = "exposure:actor-risk-tier";

    /// <summary>The named failure when a visible/entry hard ceiling refuses the act.</summary>
    public const string HardCeilingFailure = "exposure:hard-ceiling";

    /// <summary>The named failure for an exposure act in a place below the open encounter frame's own privacy floor.</summary>
    public const string FrameFloorFailure = "exposure:below-frame-privacy-floor";

    /// <summary>
    /// The encounter act's authored exposure cap (the <see cref="ActExposure"/> metadata), or null for a non-encounter
    /// act and for every <c>display.*</c>. Display is a separate feature: it is explicitly excluded here and its rows
    /// are forbidden from carrying exposure metadata. The runtime does not derive depth from intensity, ladder code or
    /// family.
    /// </summary>
    public static int? RequiredCap(StoryletEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.Id.StartsWith("display.", StringComparison.Ordinal))
        {
            return null;
        }

        return ActExposure.For(entry)?.RequiredCap;
    }

    /// <summary>The failure name for a required cap that is not met by the place's effective cap.</summary>
    public static string FailureFor(int requiredCap)
        => requiredCap >= 3
            ? FullUndressFailure
            : requiredCap == 2
                ? BareContactFailure
                : requiredCap == 1
                    ? FreedContactFailure
                    : ClothContactFailure;

    /// <summary>The complete encounter exposure verdict: required tier against place, hard ceiling and actor cap.</summary>
    public sealed record ExposureGateResult(
        int RequiredCap,
        int PlaceCap,
        int ActorCap,
        int HardCap,
        bool Allowed,
        string? Failure,
        ExposureRiskReading Risk);

    /// <summary>
    /// ENCOUNTER EXPOSURE Slice 2: the one live gate. The required tier must fit the live place cap (the context),
    /// the hard visible/entry ceiling, and the actor cap (willingness + bounded state/other-man + husband caution).
    /// A missing setup/config/dimension/affordance fails by name; an exposure act is never judged from intensity,
    /// ladder code or family, and a display row is never gated here.
    /// </summary>
    public static ExposureGateResult? Evaluate(
        ICelState state,
        ScenarioSetup setup,
        LocationDefinition place,
        string sceneLocationId,
        StoryletEntry entry,
        ExposureRiskSettings riskSettings,
        string wifeId,
        string otherId,
        string husbandId,
        IReadOnlySet<string> innerCircleAgentIds,
        bool openKnowledge,
        bool openFrame = false,
        decimal? framePrivacyFloor = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(place);
        ArgumentNullException.ThrowIfNull(entry);
        if (setup is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Exposure gate: '{entry.Id}' has no scenario setup; the live environment/traffic reading has no default.");
        }

        if (riskSettings is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Exposure gate: '{entry.Id}' has no exposureRisk block; the actor-risk gate has no default.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(wifeId);
        ArgumentException.ThrowIfNullOrWhiteSpace(otherId);
        ArgumentException.ThrowIfNullOrWhiteSpace(husbandId);
        ArgumentNullException.ThrowIfNull(innerCircleAgentIds);

        var exposure = ActExposure.For(entry);
        if (exposure?.RequiredCap is not int requiredCap)
        {
            return null;
        }

        var contact = exposure.Contact;

        var context = ExposureContextReader.Read(
            state,
            setup,
            place,
            sceneLocationId,
            wifeId,
            otherId,
            innerCircleAgentIds,
            openFrame,
            framePrivacyFloor);
        var risk = ExposureRisk.Of(
            state,
            riskSettings,
            sceneLocationId,
            wifeId,
            otherId,
            husbandId,
            openKnowledge);

        // D-402 (operator 2026-12-16): the hard ceilings are the AUTHORED values. The old code hardcoded 0 for every
        // condition and ignored ExposureRiskSettings.HardCeilings, so high traffic and "nearby/traffic" became a
        // global 0 cap even at a garden with no visible bystanders. The authored caps are read per condition; a
        // high-traffic cap of 3 is the no-ceiling value, while the visible-bystander/walk-in defaults remain 0.
        // D-385 requirement 10 / D-402: publicContact is authored on the act. A Covered/Private contact under an actual
        // pair cover (the D-242 facade/cover model) is not public-contact exposure: the visible-bystander/high-traffic/
        // walk-in/nearby hard ceilings do not apply, while the place cap and actor cap still do. Without an actual pair
        // cover the public ceilings stay in force, so this cannot turn an uncovered public room into a legal bare contact.
        var hardCap = 3;
        var ceilings = riskSettings.HardCeilings;
        var publicCeilingsApply = contact == PublicContact.Open || !context.PairConcealed;
        if (publicCeilingsApply)
        {
            if (context.VisibleBystander)
            {
                hardCap = Math.Min(hardCap, ceilings.VisibleBystanderCap);
            }

            if (context.WalkIn && !context.Locked)
            {
                hardCap = Math.Min(hardCap, ceilings.WalkInUnlockedCap);
            }

            if (context.NearbyPeople)
            {
                hardCap = Math.Min(hardCap, ceilings.NearbyPeopleCap);
            }

            if (context.Traffic == TrafficBand.High)
            {
                hardCap = Math.Min(hardCap, ceilings.HighTrafficCap);
            }
        }

        var failure = (string?)null;
        if (requiredCap > context.EffectivePlaceCap)
        {
            failure = FailureFor(requiredCap);
        }
        else if (requiredCap > hardCap)
        {
            failure = HardCeilingFailure;
        }
        else if (requiredCap > risk.ActorCap)
        {
            failure = ActorRiskFailure;
        }
        else if (openFrame
            && framePrivacyFloor is { } floor
            && place.Privacy < floor)
        {
            failure = FrameFloorFailure;
        }

        return new ExposureGateResult(
            requiredCap,
            context.EffectivePlaceCap,
            risk.ActorCap,
            hardCap,
            failure is null,
            failure,
            risk);
    }
}
