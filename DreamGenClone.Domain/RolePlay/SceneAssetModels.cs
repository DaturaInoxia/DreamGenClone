using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Domain.RolePlay;

/// <summary>How a scene asset was produced.</summary>
public enum SceneAssetKind
{
    /// <summary>Text-to-image render by the configured image model (Juggernaut).</summary>
    PromptGenerated = 1,

    /// <summary>Directly uploaded by the user.</summary>
    Uploaded = 2,

    /// <summary>Source-image edit (Qwen) of another asset. The original is untouched.</summary>
    Edited = 3,

    /// <summary>The front (identity anchor) view of a generated profile pack.</summary>
    ProfilePackFront = 4,

    /// <summary>One of the four non-front views (3/4L, 3/4R, profL, profR) of a generated profile pack.</summary>
    ProfilePackFace = 5,

    /// <summary>An explicitly promoted approved production frame. The source file is shared.</summary>
    PromotedApprovedFrame = 6,

    /// <summary>
    /// A COPY of another container's image, imported into this one (B-197). The copy is a new row and a new file Ã¢â‚¬â€
    /// independent of the source container's lifetime Ã¢â‚¬â€ and carries the source image's id in
    /// <c>ImportedFromImageId</c>, which is also what makes a re-import skip it.
    /// </summary>
    Imported = 7
}

/// <summary>Async generation lifecycle for a scene asset.</summary>
public enum SceneAssetStatus
{
    /// <summary>Generation/editing job enqueued; model not yet called.</summary>
    Pending = 1,

    /// <summary>Bytes saved to disk; the asset is ready to view/download/reference.</summary>
    Complete = 2,

    /// <summary>Generation/editing failed; ErrorMessage holds the reason.</summary>
    Failed = 3
}

public enum SceneAssetType
{
    Location = 1,
    Wardrobe = 2,
    Prop = 3,
    Style = 4,
    CharacterFace = 5,
    CharacterBody = 6,
    ProductionFrame = 7,

    /// <summary>Owner-level character group (a whole character, not one view).</summary>
    Character = 8,

    /// <summary>
    /// One character rendered in a specific pose and wardrobe state Ã¢â‚¬â€ the reusable "character pose asset" (B-130 D8).
    /// </summary>
    /// <remarks>
    /// Appended, never inserted: the <c>SceneAssets.Type</c> column persists this enum's NAME (the reconciliation
    /// service parses it with <c>Enum.TryParse</c>), so a new member cannot disturb an existing row. A pose asset
    /// being a SceneAsset is what lets it reuse the approval / production-version / sha256 validation and the
    /// reference-binding channel the render already revalidates, instead of inventing a second reference mechanism.
    /// </remarks>
    CharacterPose = 9,

    /// <summary>
    /// A scratch container for images an operator makes in the Image Playground (B-135). It is a real asset so the
    /// playground inherits the whole existing loop Ã¢â‚¬â€ the one composer, the edit workspace, the review deck and the
    /// lineage chain Ã¢â‚¬â€ instead of growing a second pipeline, but it is its OWN type so playground scratch images never
    /// appear among production assets that carry approval and licensing meaning.
    /// </summary>
    Playground = 10,

    /// <summary>
    /// A per-character container for the character's POSE images (B-197) Ã¢â‚¬â€ the Poses tab's own store. A real asset
    /// so the tab inherits the whole existing image loop (storage, tags, the generation job handler, candidates,
    /// gates) instead of a second pipeline, but its OWN type so pose images never appear among production assets
    /// and never in the CharacterPose reference picker (that type is the bindable pose asset).
    /// </summary>
    CharacterPoses = 11
}

/// <summary>
/// The role a location node plays in the scenario's location tree (B-168).
/// </summary>
/// <remarks>
/// <see cref="World"/> is the scenario's shared environment (one per scenario); <see cref="Location"/> is a named
/// place inside it; <see cref="SubSpace"/> is a room/area inside a location. The tree is uniform Ã¢â‚¬â€ every node is the
/// same record, distinguished only by this kind and <see cref="SceneAsset.ParentAssetId"/> Ã¢â‚¬â€ so depth is not capped.
/// </remarks>
public enum LocationNodeKind
{
    /// <summary>The shared environment Ã¢â‚¬â€ vegetation, terrain, light ("grass and trees"). One per scenario.</summary>
    World = 1,

    /// <summary>A named place in the world (a trailer, a shed, a rest shelter).</summary>
    Location = 2,

    /// <summary>A room/area inside a location (living room, kitchen, interior).</summary>
    SubSpace = 3
}

/// <summary>
/// A fixed, code-owned vocabulary of what a location OFFERS the RP engine, used to choose and steer locations
/// (B-168 D7). Stored as a bitmask so it is queryable and carries no JSON.
/// </summary>
/// <remarks>
/// Deliberately a closed seed list rather than operator-extensible free text: the RP selection step needs stable keys
/// to match on, and a typo'd free-text hint would silently never match. Adding a member is a code change by design.
/// </remarks>
[Flags]
public enum LocationPathHint
{
    None = 0,

    /// <summary>A hidden vantage exists here Ã¢â‚¬â€ a game-trail gap, an alcove, a blind that never closes.</summary>
    VoyeurOpportunity = 1,

    /// <summary>Exposure is structurally likely Ã¢â‚¬â€ a latch that will not catch, a door that slides open.</summary>
    ExhibitionistOpportunity = 2,

    /// <summary>No sightlines or earshot in Ã¢â‚¬â€ the place cannot be seen or heard into.</summary>
    FullySecludedPrivate = 4,

    /// <summary>Low risk, private, controlled Ã¢â‚¬â€ the place is safe to be in.</summary>
    SafeSecure = 8,

    /// <summary>High chance of being seen or heard.</summary>
    PublicRisk = 16,

    /// <summary>Tight space, forced proximity.</summary>
    CloseQuarters = 32,

    /// <summary>Two spaces see each other directly (the trailer-to-trailer sliding doors).</summary>
    OpenSightline = 64,

    /// <summary>Sound carries between spaces ("everything within earshot").</summary>
    AudibleNeighbours = 128
}

/// <summary>
/// The display labels and help text for every <see cref="LocationPathHint"/>, so the chip editor and the RP selection
/// step read one catalog rather than two drifting lists.
/// </summary>
public static class LocationPathHintCatalog
{
    public sealed record Entry(LocationPathHint Hint, string Label, string Description);

    public static IReadOnlyList<Entry> All { get; } =
    [
        new(LocationPathHint.VoyeurOpportunity, "Voyeur opportunity",
            "A hidden vantage exists here Ã¢â‚¬â€ a game-trail gap, an alcove, a blind that never closes."),
        new(LocationPathHint.ExhibitionistOpportunity, "Exhibitionist opportunity",
            "Exposure is structurally likely Ã¢â‚¬â€ a latch that will not catch, a door that slides open."),
        new(LocationPathHint.FullySecludedPrivate, "Fully secluded / private",
            "No sightlines or earshot in Ã¢â‚¬â€ the place cannot be seen or heard into."),
        new(LocationPathHint.SafeSecure, "Safe and secure",
            "Low risk, private, controlled Ã¢â‚¬â€ the place is safe to be in."),
        new(LocationPathHint.PublicRisk, "Public risk",
            "High chance of being seen or heard."),
        new(LocationPathHint.CloseQuarters, "Close quarters",
            "Tight space, forced proximity."),
        new(LocationPathHint.OpenSightline, "Open sightline",
            "Two spaces see each other directly."),
        new(LocationPathHint.AudibleNeighbours, "Audible neighbours",
            "Sound carries between spaces.")
    ];

    /// <summary>The hints a bitmask carries, in catalog order.</summary>
    public static IReadOnlyList<LocationPathHint> ToList(LocationPathHint? hints)
    {
        if (hints is not { } value
            || value == LocationPathHint.None)
        {
            return [];
        }

        return All.Where(entry => value.HasFlag(entry.Hint)).Select(entry => entry.Hint).ToList();
    }

    /// <summary>Builds a bitmask from a set of hints. An empty set yields <see cref="LocationPathHint.None"/>.</summary>
    public static LocationPathHint ToMask(IEnumerable<LocationPathHint> hints)
    {
        var mask = LocationPathHint.None;
        foreach (var hint in hints)
        {
            if (!Enum.IsDefined(hint) || hint == LocationPathHint.None)
            {
                throw new InvalidOperationException($"'{hint}' is not a location path hint.");
            }

            mask |= hint;
        }

        return mask;
    }

    /// <summary>
    /// Validates a stored mask, refusing any bit that is not a known hint instead of silently ignoring it.
    /// </summary>
    public static LocationPathHint Validate(LocationPathHint mask)
    {
        var known = LocationPathHint.None;
        foreach (var entry in All)
        {
            known |= entry.Hint;
        }

        if ((mask & ~known) != 0)
        {
            throw new InvalidOperationException(
                $"Location path hints contain an unknown flag ({mask & ~known}). The vocabulary is fixed in code, so "
                + "this value was not produced by this app.");
        }

        return mask;
    }
}

/// <summary>
/// A fixed, code-owned vocabulary of what a WARDROBE item offers the RP engine and the Studio (B-196). Stored as a
/// bitmask so it is queryable and carries no JSON.
/// </summary>
/// <remarks>
/// Deliberately a closed seed list rather than operator-extensible free text, for the same reason
/// <see cref="LocationPathHint"/> is: the stat-driven lean needs stable keys to match on, and a typo'd free-text hint
/// would silently never match. Adding a member is a code change by design.
///
/// <para>
/// Three axes in one bitmask, because a garment carries them independently: a situation (what it is FOR), a coverage
/// (how much it shows) and an exhibition-support flag. "Sleepwear + Modest" is the oversized shirt; "Everyday +
/// Revealing" is the low-cut sundress. A garment with no coverage bit is neutral Ã¢â‚¬â€ it matches neither lean and is
/// never excluded by one.
/// </para>
/// </remarks>
[Flags]
public enum WardrobeGarmentHint
{
    None = 0,

    // Ã¢â€â‚¬Ã¢â€â‚¬ Situation axis: what the garment is FOR Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    /// <summary>Casual daily wear.</summary>
    Everyday = 1,

    /// <summary>Dressed up Ã¢â‚¬â€ events, evenings out.</summary>
    Formal = 2,

    /// <summary>Pool, lake, beach.</summary>
    Swimwear = 4,

    /// <summary>Night, bedroom.</summary>
    Sleepwear = 8,

    /// <summary>Workout, running, sport.</summary>
    Athletic = 16,

    /// <summary>Rugged, outdoor work, manual labour.</summary>
    Workwear = 32,

    /// <summary>Around the home, relaxed.</summary>
    Loungewear = 64,

    /// <summary>Lingerie and similar.</summary>
    Intimate = 128,

    // Ã¢â€â‚¬Ã¢â€â‚¬ Coverage axis: how much it shows (orthogonal to situation) Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    /// <summary>Covering, concealing Ã¢â‚¬â€ the "comfortable and not revealing" pole.</summary>
    Modest = 256,

    /// <summary>Shows skin, low coverage, tight or sheer.</summary>
    Revealing = 512,

    // Ã¢â€â‚¬Ã¢â€â‚¬ Exhibition-support axis Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬

    /// <summary>Built for flashing / peek views / easy access (wrap fronts, loose legs).</summary>
    ExhibitionFriendly = 1024
}

/// <summary>
/// The display labels and help text for every <see cref="WardrobeGarmentHint"/>, so the chip editor and the stat-lean
/// evaluator read one catalog rather than two drifting lists.
/// </summary>
public static class WardrobeGarmentHintCatalog
{
    public sealed record Entry(WardrobeGarmentHint Hint, string Label, string Description);

    public static IReadOnlyList<Entry> All { get; } =
    [
        new(WardrobeGarmentHint.Everyday, "Everyday",
            "Casual daily wear."),
        new(WardrobeGarmentHint.Formal, "Formal",
            "Dressed up Ã¢â‚¬â€ events, evenings out."),
        new(WardrobeGarmentHint.Swimwear, "Swimwear",
            "Pool, lake, beach."),
        new(WardrobeGarmentHint.Sleepwear, "Sleepwear",
            "Night, bedroom."),
        new(WardrobeGarmentHint.Athletic, "Athletic",
            "Workout, running, sport."),
        new(WardrobeGarmentHint.Workwear, "Workwear",
            "Rugged, outdoor work, manual labour."),
        new(WardrobeGarmentHint.Loungewear, "Loungewear",
            "Around the home, relaxed."),
        new(WardrobeGarmentHint.Intimate, "Intimate",
            "Lingerie and similar."),
        new(WardrobeGarmentHint.Modest, "Modest",
            "Covering, concealing Ã¢â‚¬â€ comfortable and not revealing."),
        new(WardrobeGarmentHint.Revealing, "Revealing",
            "Shows skin, low coverage, tight or sheer."),
        new(WardrobeGarmentHint.ExhibitionFriendly, "Exhibition-friendly",
            "Built for flashing, peek views or easy access Ã¢â‚¬â€ wrap fronts, loose legs.")
    ];

    /// <summary>The hints a bitmask carries, in catalog order.</summary>
    public static IReadOnlyList<WardrobeGarmentHint> ToList(WardrobeGarmentHint? hints)
    {
        if (hints is not { } value
            || value == WardrobeGarmentHint.None)
        {
            return [];
        }

        return All.Where(entry => value.HasFlag(entry.Hint)).Select(entry => entry.Hint).ToList();
    }

    /// <summary>
    /// The display label for one hint Ã¢â‚¬â€ the ONE place the prose rendering reads, so a prompt never shows an enum
    /// member name ("ExhibitionFriendly") where the operator-facing label ("Exhibition-friendly") belongs.
    /// </summary>
    public static string LabelOf(WardrobeGarmentHint hint) =>
        All.FirstOrDefault(entry => entry.Hint == hint)?.Label
        ?? throw new InvalidOperationException($"'{hint}' is not a wardrobe garment hint.");

    /// <summary>Builds a bitmask from a set of hints. An empty set yields <see cref="WardrobeGarmentHint.None"/>.</summary>
    public static WardrobeGarmentHint ToMask(IEnumerable<WardrobeGarmentHint> hints)
    {
        var mask = WardrobeGarmentHint.None;
        foreach (var hint in hints)
        {
            if (!Enum.IsDefined(hint) || hint == WardrobeGarmentHint.None)
            {
                throw new InvalidOperationException($"'{hint}' is not a wardrobe garment hint.");
            }

            mask |= hint;
        }

        return mask;
    }

    /// <summary>
    /// Validates a stored mask, refusing any bit that is not a known hint instead of silently ignoring it.
    /// </summary>
    public static WardrobeGarmentHint Validate(WardrobeGarmentHint mask)
    {
        var known = WardrobeGarmentHint.None;
        foreach (var entry in All)
        {
            known |= entry.Hint;
        }

        if ((mask & ~known) != 0)
        {
            throw new InvalidOperationException(
                $"Wardrobe garment hints contain an unknown flag ({mask & ~known}). The vocabulary is fixed in code, "
                + "so this value was not produced by this app.");
        }

        return mask;
    }
}

/// <summary>
/// Which image-naming rules an asset container's TYPE carries.
///
/// <para>
/// The predicate lives here, in the domain, so the approval gate and the form that submits to it cannot disagree
/// about whether a name is required: two copies of "is this a location?" is precisely how a form ends up offering
/// an action the store then refuses.
/// </para>
/// </summary>
public static class SceneAssetImageNaming
{
    /// <summary>
    /// Whether an image must carry an operator-entered name before it can be approved for production.
    ///
    /// <para>
    /// True for a LOCATION and nothing else. A location is a container of several accepted images Ã¢â‚¬â€ four elevations,
    /// an interior Ã¢â‚¬â€ and the name is the only thing that tells them apart in a reference picker, so an unnamed one
    /// cannot be retrieved and must not be approvable. A face, a build or a wardrobe item has its own identifying
    /// contract already, so the rule does not apply to it and nothing about those flows changes.
    /// </para>
    /// </summary>
    public static bool IsNameRequiredForApproval(SceneAssetType type) => type == SceneAssetType.Location;
}

/// <summary>
/// What an image's production-approval record is filled with when the operator does not fill it in.
///
/// <para>
/// These fields are BOOKKEEPING, not a decision: nothing in the app parses the provenance or compatibility JSON, and
/// the use scope is a statement about the container the image already belongs to. Requiring an operator to type them
/// for every picture Ã¢â‚¬â€ four elevations and an interior of one shed Ã¢â‚¬â€ is ceremony that produced junk values ("adfs",
/// "BA") rather than governance, which is worse than a truthful default.
/// </para>
///
/// <para>
/// The defaults are explicit and visible in the form, and every one of them can be changed before approving. Nothing
/// here is a substitute for a value the operator was asked to supply: the use scope is derived ONLY where the type
/// makes it unambiguous, and left empty where it does not, so the form still requires a real choice rather than
/// inventing one.
/// </para>
/// </summary>
public static class SceneAssetApprovalDefaults
{
    /// <summary>
    /// The provenance recorded for an image approved straight from the review form. It says what actually happened Ã¢â‚¬â€
    /// an operator approved it in the app Ã¢â‚¬â€ rather than claiming a source that was never supplied.
    /// </summary>
    public const string ProvenanceJson = "{\"source\":\"operator-approved\"}";

    /// <summary>No consent claim is made or needed for an image the operator rendered themselves.</summary>
    public const string Consent = nameof(SceneAssetConsentState.NotApplicable);

    /// <summary>No licence claim is made or needed for an image the operator rendered themselves.</summary>
    public const string License = nameof(SceneAssetLicenseState.NotApplicable);

    /// <summary>The licence label that goes with <see cref="License"/>.</summary>
    public const string LicenseLabel = "NA";

    /// <summary>An unclassified content policy. Editable, and recorded rather than implied.</summary>
    public const string ContentPolicyKey = "general";

    /// <summary>An empty compatibility map: this image has no declared compatibility constraints.</summary>
    public const string CompatibilityJson = "{}";

    /// <summary>
    /// The use scope an image of this container type is approved for, or null when the type does not settle it.
    ///
    /// <para>
    /// A prop is <see cref="SceneAssetApprovedUseScope.ProductionSource"/> and nothing else: the one thing an approved
    /// prop image IS in this app is a reference source for a render, which is the same scope
    /// <c>ProductionWorkloadService</c> and the wardrobe's "use as reference" write. Leaving it null made the review
    /// form refuse a laundry basket until the operator found a scope picker inside a collapsed disclosure Ã¢â‚¬â€ ceremony
    /// over a field no consumer reads for a prop (2026-10-17).
    /// </para>
    ///
    /// <para>
    /// Null is the honest answer for a style or a playground container: a style reference is not settled by its
    /// container, and playground scratch images carry no production meaning, so the form asks instead of guessing Ã¢â‚¬â€
    /// and an approval cannot proceed until it is answered.
    /// </para>
    /// </summary>
    public static SceneAssetApprovedUseScope? UseScopeFor(SceneAssetType type) => type switch
    {
        SceneAssetType.Location => SceneAssetApprovedUseScope.Location,
        SceneAssetType.Wardrobe => SceneAssetApprovedUseScope.CharacterWardrobe,
        SceneAssetType.CharacterFace => SceneAssetApprovedUseScope.CharacterIdentity,
        SceneAssetType.CharacterBody => SceneAssetApprovedUseScope.CharacterBody,
        SceneAssetType.Prop => SceneAssetApprovedUseScope.ProductionSource,
        // A character-poses image's one production use is as a reference for a render Ã¢â‚¬â€ the same answer a prop
        // gets. Leaving it null made every pose image's approval (and the batch approve over a filtered list)
        // stop at a scope picker no consumer reads for this container.
        SceneAssetType.CharacterPoses => SceneAssetApprovedUseScope.ProductionSource,
        _ => null
    };
}

public enum SceneAssetCandidateDecision
{
    Undecided = 0,
    Accepted = 1,
    Rejected = 2,
    Shortlisted = 3,
    Revoked = 4
}

public enum SceneAssetProductionApprovalStatus
{
    Draft = 1,
    Approved = 2,
    Superseded = 3,
    Revoked = 4
}

public enum SceneAssetConsentState
{
    Unknown = 1,
    Confirmed = 2,
    NotApplicable = 3
}

public enum SceneAssetLicenseState
{
    Unknown = 1,
    Confirmed = 2,
    NotApplicable = 3
}

[Flags]
public enum SceneAssetApprovedUseScope
{
    CharacterIdentity = 1,
    CharacterBody = 2,
    CharacterWardrobe = 4,
    Location = 8,
    Control = 16,
    ProductionSource = 32,
    CharacterLoraTraining = 64
}

/// <summary>
/// A persisted, app-wide generated asset (prompt-generated, uploaded, or edited). Files live under
/// the git-ignored scene-image root and are served at <c>/scene-images/assets/...</c>. This is the
/// reusable asset library that character identity packs, locations, and wardrobe packs build on.
/// </summary>
public sealed class SceneAsset
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>User-settable display label.</summary>
    public string Name { get; set; } = string.Empty;

    public SceneAssetKind Kind { get; set; } = SceneAssetKind.PromptGenerated;

    public SceneAssetStatus Status { get; set; } = SceneAssetStatus.Pending;

    public SceneAssetType? Type { get; set; }

    /// <summary>True when this row is an asset container; image lifecycle data lives in child rows.</summary>
    public bool IsContainerOnly { get; set; }

    public string? AssociationMetadataJson { get; set; }

    /// <summary>The generation or edit prompt that produced this asset (empty for uploads).</summary>
    public string Prompt { get; set; } = string.Empty;

    /// <summary>Parent asset when this is an edit revision.</summary>
    public string? SourceAssetId { get; set; }

    /// <summary>Snapshot of the resolved model used to produce this asset (informational).</summary>
    public string? ModelSnapshotJson { get; set; }

    public string? FileRelativePath { get; set; }

    public string MediaType { get; set; } = string.Empty;

    public int? Width { get; set; }
    public int? Height { get; set; }
    public long ByteLength { get; set; }

    /// <summary>Uppercase SHA-256 of the stored bytes.</summary>
    public string Sha256 { get; set; } = string.Empty;

    /// <summary>Face view when this asset is one view of a generated profile pack.</summary>
    public SceneImageReferenceFaceView? FaceView { get; set; }

    /// <summary>Canonical body-slot contract; null for non-body assets and extended body views.</summary>
    public SceneImageReferenceBodyView? BodyView { get; set; }

    /// <summary>Required exactly when this asset is a full-body reference.</summary>
    public SceneImageReferenceBodyState? BodyState { get; set; }

    /// <summary>Serialized <see cref="ReferenceViewDescriptor"/>; carries the fine-grained/extended view data.</summary>
    public string? ViewDescriptorJson { get; set; }

    /// <summary>Identity pack this asset belongs to when generated by a profile pack run.</summary>
    public string? IdentityPackId { get; set; }

    /// <summary>Character the generated profile pack belongs to (characterProfileId).</summary>
    public string? CharacterProfileId { get; set; }

    /// <summary>
    /// Parent asset when this row is a child container in a location hierarchy (world container Ã¢â€ â€™ scenario-location
    /// container). Null on a root container. Spots are named images INSIDE a location container, never a third level.
    /// </summary>
    public string? ParentAssetId { get; set; }

    /// <summary>
    /// The scenario location id this container is the CURRENT container for, or null when the location is ad-hoc
    /// (invented by the RP engine and linked only through the momentÃ¢â€ â€™location link). The name is only the lookup key;
    /// this id is the relation.
    /// </summary>
    public string? ScenarioLocationId { get; set; }

    /// <summary>The scenario that owns <see cref="ScenarioLocationId"/>.</summary>
    public string? ScenarioId { get; set; }

    /// <summary>
    /// The node's role in the location tree (B-168), or null when this asset is not a location.
    /// </summary>
    /// <remarks>
    /// A location is a NODE, not a template and not inline scenario text: the same record carries the narrative the
    /// RP Session injects, the image prompt the Studio renders from, and the views it holds. Nodes nest through
    /// <see cref="ParentAssetId"/> to any depth (world Ã¢â€ â€™ location Ã¢â€ â€™ sub-space).
    /// </remarks>
    public LocationNodeKind? LocationNodeKind { get; set; }

    /// <summary>
    /// The RP narrative for this asset Ã¢â‚¬â€ the register the RP Session injects.
    ///
    /// <para>
    /// For a location node (B-168) it is "what the place is", what is heard, what it feels like. For a wardrobe item
    /// (B-196) it is "what the garment is, how it fits, how it moves, when it is worn". One column, one meaning Ã¢â‚¬â€ the
    /// RP-facing prose for this asset, whatever its type.
    /// </para>
    ///
    /// <para>
    /// Deliberately separate from <see cref="Prompt"/> (the Studio-facing rendering brief): the two are aligned but
    /// different registers, and one is never pressed into the other's job.
    /// </para>
    /// </summary>
    public string? NarrativeDescription { get; set; }

    /// <summary>
    /// The fixed path-hint bitmask Ã¢â‚¬â€ what this place offers the RP engine for choosing/steering locations (D7).
    /// </summary>
    public LocationPathHint? PathHints { get; set; }

    /// <summary>
    /// The fixed garment-hint bitmask for a WARDROBE item (B-196) Ã¢â‚¬â€ situation, coverage and exhibition-support axes in
    /// one closed vocabulary. Null when the item declares none. Never mixed with <see cref="PathHints"/>: the two
    /// vocabularies are different enums and per-type validation must not cross.
    /// </summary>
    public WardrobeGarmentHint? WardrobeHints { get; set; }

    /// <summary>The RP narrative for the hidden (voyeur) vantage of this node, or null when it declares none.</summary>
    public string? VoyeurNarrativeDescription { get; set; }

    /// <summary>The Krea-compatible image prompt for the hidden (voyeur) vantage of this node.</summary>
    public string? VoyeurImagePrompt { get; set; }

    /// <summary>
    /// Manual order among siblings under the same parent (B-168). Null means "not set": the tree falls back to name
    /// order, so rows written before this existed need no migration value.
    /// </summary>
    public int? SortOrder { get; set; }

    /// <summary>
    /// Whether this location participates in a Drama session. World nodes are never projected; a location or
    /// sub-space is included when its scenario links it (or a linked parent owns it) and this flag is true.
    /// </summary>
    public bool DramaInclude { get; set; } = true;

    /// <summary>
    /// The stable Drama location id used by presence, storylets and the opening's legacy-location mapping. Null means
    /// "derive a deterministic slug from the node name" at projection time.
    /// </summary>
    public string? DramaLocationId { get; set; }

    /// <summary>
    /// Explicit 0Ã¢â‚¬â€œ100 Drama privacy score. Null means "project from <see cref="PathHints"/>"; an explicit value always
    /// wins, so the operator owns the gameplay meaning.
    /// </summary>
    public int? DramaPrivacy { get; set; }

    /// <summary>
    /// Explicit adjacent Drama location ids as a JSON array. Null means "derive from the parent/children tree"; the
    /// engine does not consume adjacency yet, but the value is carried for the editor and future movement work.
    /// </summary>
    public string? DramaAdjacentJson { get; set; }

    /// <summary>
    /// The place's Drama surfaces as a JSON array (what the body can be put against or on). Null means "not authored";
    /// a Drama-included place with no authored affordances is a named projection failure, never a default (operator
    /// ruling B, 2026-11-30: the Asset Manager is the single author of a Drama place).
    /// </summary>
    public string? DramaSurfacesJson { get; set; }

    /// <summary>How far the place lets them undress (<c>full</c>/<c>partial</c>/<c>none</c>). Null means "not authored".</summary>
    public string? DramaUndressLimit { get; set; }

    /// <summary>
    /// The place's Drama facilities as a JSON array (<c>water</c>, <c>shower</c>, <c>mirror</c>, <c>blind</c>,
    /// <c>lock</c>). Null means "not authored"; an authored empty list is a place that offers nothing (a corridor).
    /// </summary>
    public string? DramaFacilitiesJson { get; set; }

    /// <summary>How far a sound carries (<c>quiet</c>/<c>muffled</c>/<c>carries</c>). Null means "not authored".</summary>
    public string? DramaSound { get; set; }

    /// <summary>
    /// Whether someone can come in unannounced. Null means "not authored" (it is a place affordance, not a default);
    /// false is an authored "no".
    /// </summary>
    public bool? DramaWalkIn { get; set; }

    /// <summary>The place's own window band (<c>brief</c>/<c>some</c>/<c>long</c>/<c>open</c>). Null means "not authored".</summary>
    public string? DramaOpportunity { get; set; }

    /// <summary>
    /// Whose room this is (<c>husband-wife</c>/<c>other</c>/<c>shared</c>/<c>none</c>). Null means "not authored"; the
    /// escalation's private relocation ranks places by ownership, so an absent owner is a named projection failure.
    /// </summary>
    public string? DramaOwnerRole { get; set; }

    /// <summary>
    /// D-135 (2026-12-03): the garment hints this Drama place calls for (a hot tub: <c>Swimwear</c>; a bedroom:
    /// <c>Sleepwear</c>), stored as the <see cref="WardrobeGarmentHint"/> mask's name(s) ("Swimwear", "Swimwear,
    /// Revealing"). Null means the place authors no expectation Ã¢â‚¬â€ documented absence: it ranks nothing and never
    /// triggers a re-dress. The asset row is the single author of a Drama place (ruling B), so this lives here.
    /// </summary>
    public string? DramaGarmentHints { get; set; }

    /// <summary>
    /// D-239 (2026-12-08): the place's cover zones as JSON (the furniture/architecture that can hide a body or a body
    /// part: id, label, kind, height, opacity, fixed, covers, position, note). Null means "not authored"; the three
    /// room-graph parts are authored together or not at all, and the projection refuses half a graph. An authored empty
    /// array is a real value (a corridor with nothing to hide behind).
    /// </summary>
    public string? DramaCoverJson { get; set; }

    /// <summary>
    /// D-239: the place's vantage points as JSON (the positions a person sees from: id, label, kind, height, occupiedBy,
    /// facing, position, note). Null means "not authored"; an authored empty array is a real value.
    /// </summary>
    public string? DramaVantagesJson { get; set; }

    /// <summary>
    /// D-239: the place's sightlines as JSON (from a vantage to a cover zone or vantage, blockedBy, state, reveals,
    /// note). Null means "not authored"; an authored empty array is a real value.
    /// </summary>
    public string? DramaSightlinesJson { get; set; }

    /// <summary>
    /// D-263 (2026-12-08): the encounter-risk score for the wife + other-man pair being in this place together (0 =
    /// completely explainable, 100 = unexplainable). Stored on the asset row like the affordances; REQUIRED for a place
    /// whose privacy is at/above the private edge (the projection names the asset), absent on a public place. Never a
    /// default.
    /// </summary>
    public int? DramaEncounterRisk { get; set; }

    /// <summary>D-263: the authored reason for <see cref="DramaEncounterRisk"/> (the real-world explanation cost).</summary>
    public string? DramaRiskNote { get; set; }

    public string? SourceApprovalDecisionId { get; set; }

    public string? SourceSceneImageId { get; set; }

    public string? SourceSha256 { get; set; }

    public string? SourceProvenanceJson { get; set; }

    public string? CandidateBatchId { get; set; }

    public SceneAssetCandidateDecision? CandidateDecision { get; set; }

    public string? CandidateNotes { get; set; }

    public string? CandidateSourceAssetId { get; set; }

    /// <summary>
    /// Production governance is nullable so historical assets never acquire implicit approval.
    /// </summary>
    public SceneAssetProductionApprovalStatus? ProductionApprovalStatus { get; set; }

    public SceneAssetConsentState? ConsentState { get; set; }

    public SceneAssetLicenseState? LicenseState { get; set; }

    public string? LicenseLabel { get; set; }

    public SceneAssetApprovedUseScope? ApprovedUseScope { get; set; }

    public string? ContentPolicyKey { get; set; }

    public string? CompatibilityMetadataJson { get; set; }

    public int? ProductionVersion { get; set; }

    public string? SupersedesAssetId { get; set; }

    public DateTime? ProductionApprovedUtc { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? StartedUtc { get; set; }
    public DateTime? CompletedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// An immutable generated, uploaded, or edited image owned by a reusable scene asset. It records the prompt that
/// produced it, the compiler that authored that prompt (<see cref="PromptCompilerId"/>) and the negative it was
/// rendered with, so a candidate can always be explained after the fact.
/// </summary>
public sealed class SceneAssetImage
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string AssetId { get; set; } = string.Empty;

    /// <summary>
    /// What the operator calls this image, in their own words Ã¢â‚¬â€ "Front", "Left side", "Interior".
    ///
    /// <para>
    /// This is how a reference is RETRIEVED, not a note about it. A location container holds several accepted
    /// images (four elevations, an interior), and an id is no way to tell them apart in a dropdown, so the name is
    /// the label every picker shows. It is required before a location image may be approved for production, which
    /// is why there is no derived default: a name nobody typed would be a label nobody can act on.
    /// </para>
    ///
    /// <para>
    /// Null on rows written before naming existed, and on non-location images that were never named. Such an image
    /// keeps the older labelling rather than being given an invented one.
    /// </para>
    /// </summary>
    public string? DisplayName { get; set; }

    /// <summary>
    /// The image this row was IMPORTED from, when it was (B-197): the source image's id in its own container Ã¢â‚¬â€
    /// a Playground container today. Written once at import; the dedupe reads it (re-importing the same container
    /// adds only what is new), and the copy's independence is the point: the source container can be deleted
    /// without touching this row or its file.
    /// </summary>
    public string? ImportedFromImageId { get; set; }

    public SceneAssetKind Kind { get; set; }
    public SceneAssetStatus Status { get; set; }

    /// <summary>
    /// What a vision model found IN this image, when it is a LOCATION image that has been read (B-160) Ã¢â‚¬â€ its prose
    /// description and its named anchors with rough frame positions.
    /// </summary>
    /// <remarks>
    /// Stored per IMAGE, not per production group, because the reading is a fact about the picture: every group that
    /// binds this location reuses it. It arrives by way of
    /// <see cref="LocationImageAnalysisJson"/> and is treated as a PROPOSAL Ã¢â‚¬â€ it pre-fills the operator's reference
    /// directions, which remain the single owner of what the prompt says.
    /// </remarks>
    public string? LocationAnalysisJson { get; set; }

    /// <summary>
    /// The checksum of the version this analysis read. Compared against the image's current checksum, it is what makes
    /// a superseded reading visible as STALE instead of silently describing a picture that is no longer this one.
    /// </summary>
    public string? LocationAnalyzedSha256 { get; set; }

    /// <summary>When the analysis ran, so a reader can judge how old it is.</summary>
    public DateTime? LocationAnalyzedUtc { get; set; }

    public string Prompt { get; set; } = string.Empty;
    public string? SourceImageId { get; set; }
    public string? ModelSnapshotJson { get; set; }
    public string? AssociationMetadataJson { get; set; }
    public string? FileRelativePath { get; set; }
    public string MediaType { get; set; } = string.Empty;
    public int? Width { get; set; }
    public int? Height { get; set; }
    public long ByteLength { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public string? SourceProvenanceJson { get; set; }
    public SceneAssetProductionApprovalStatus? ProductionApprovalStatus { get; set; }
    public SceneAssetConsentState? ConsentState { get; set; }
    public SceneAssetLicenseState? LicenseState { get; set; }
    public string? LicenseLabel { get; set; }
    public SceneAssetApprovedUseScope? ApprovedUseScope { get; set; }
    public string? ContentPolicyKey { get; set; }
    public string? CompatibilityMetadataJson { get; set; }
    public int? ProductionVersion { get; set; }
    public string? CandidateBatchId { get; set; }
    public SceneAssetCandidateDecision? CandidateDecision { get; set; }
    public string? CandidateNotes { get; set; }

    /// <summary>
    /// The instruction the image editor ACTUALLY received for this row, when it differs from <see cref="Prompt"/>.
    ///
    /// <para>
    /// The reference role clause Ã¢â‚¬â€ the <c>&lt;imageN&gt;</c> tags and the sentences naming each reference Ã¢â‚¬â€ is appended
    /// at SEND time, from the references that survived validation, and never rewrote the queued prompt. Without this
    /// column the row could not answer what the model actually read (reported 2026-10-15). Null for a row no editor
    /// ran on Ã¢â‚¬â€ an upload, or a render that carried no references.
    /// </para>
    /// </summary>
    public string? SentInstructionSnapshot { get; set; }

    /// <summary>
    /// The eye-gate result measured for this image, as <see cref="SceneAssetImageValidation"/> JSON.
    /// It belongs to the image, not to the build that produced it: every candidate passes or fails on
    /// its own (B-121 note 001).
    /// </summary>
    public string? ValidationResultJson { get; set; }

    /// <summary>
    /// The front-pipeline steps that produced this image, as <see cref="SceneAssetImagePipeline"/> JSON.
    /// Done-or-skipped is a property of the image itself: one de-clothe/crop/enhance run produces several
    /// attempts, and only the approved one's chain says what was actually done to it (B-121 note 002).
    /// </summary>
    public string? PipelineStepsJson { get; set; }

    /// <summary>
    /// The negative prompt this image was rendered with, or null when its prompt was never compiled by a prompt
    /// compiler. Null is the honest value for a legacy or uploaded image: it records that no negative was authored,
    /// which is a different fact from "the author decided the negative should be empty" (the empty string).
    /// </summary>
    public string? NegativePrompt { get; set; }

    /// <summary>
    /// The prompt compiler that authored <see cref="Prompt"/>, or null when the stored text is still a semantic
    /// description awaiting compilation at render time.
    ///
    /// This is the discriminator the render path reads. It exists so that "compile this description for the model"
    /// and "this text IS the model-ready prompt" are two STATED cases rather than a guess about the text's shape Ã¢â‚¬â€
    /// and so a compiled prompt is never compiled twice.
    /// </summary>
    public string? PromptCompilerId { get; set; }

    /// <summary>
    /// The image's searchable tags, as a JSON array of catalog strings (<c>prefix:value</c>, e.g. <c>stance:kneeling</c>),
    /// or null for a row written before tags existed.
    ///
    /// <para>
    /// Tags live on the image and NOT in <see cref="AssociationMetadataJson"/> because they are edited by hand:
    /// metadata is the record of what the render DID, and an operator adding "sex:missionary" to a picture is a
    /// statement about the picture that a re-render must not overwrite. The column is written only by the tag writer
    /// (the completion step and the tag editor), so an ordinary save cannot erase it.
    /// </para>
    /// </summary>
    public string? TagsJson { get; set; }

    /// <summary>
    /// The sampler seed this render ACTUALLY used, or null for a row written before the seed was recorded.
    ///
    /// <para>
    /// Recorded whichever way the seed was chosen. A run can PIN one (a catalog position declares a seed, so a re-run
    /// reproduces the image) or ask for a fresh one (exploration), and in both cases the number that reached the
    /// sampler is written here Ã¢â‚¬â€ which is what turns a good result into something reproducible instead of a one-off.
    /// </para>
    ///
    /// <para>
    /// Null therefore means "not recorded", never "no seed": every render has one, because the workflow builder draws
    /// a random value when it is given none.
    /// </para>
    /// </summary>
    public long? Seed { get; set; }

    /// <summary>
    /// The native gates' measurements and verdicts for this image (B-135 P3), as a JSON array of
    /// <c>ImageGateResult</c> Ã¢â‚¬â€ sanitisation always, pose agreement when the render carried a pose. Each result
    /// records a pass/fail and the measured number; none of them ever blocks or changes the image. Null on rows
    /// rendered before the gates were wired, and empty when no gate ran for a render the gates do not apply to.
    /// </summary>
    public string? GateResultsJson { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? StartedUtc { get; set; }
    public DateTime? CompletedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// The eye-gate outcome for one image, stored on that image. <see cref="Verdict"/> is the gate decision;
/// the measured values and the raw tool output are kept so the decision can be re-checked later without
/// running the tool again.
/// </summary>
public sealed record SceneAssetImageValidation(
    CharacterIdentityValidationVerdict Verdict,
    double? IrisDyPercent,
    double? EyeDyPercent,
    double? InterocularPixels,
    double? HeadHeightPx,
    double ThresholdPercent,
    string? BlockReason,
    string? RawToolOutput,
    DateTime MeasuredUtc);

/// <summary>
/// Which steps of the front pipeline (de-clothe Ã¢â€ â€™ crop Ã¢â€ â€™ enhance) produced one approved image, with the
/// artifact each step contributed to that image's chain. A step the image's own lineage does not contain is
/// recorded as <see cref="CharacterIdentityBuildStepStatus.Skipped"/> with no artifact: it was not run for
/// this image, and recording that is the point (B-121 note 002).
///
/// <see cref="LineageNote"/> is set when the descent could not be resolved at all Ã¢â‚¬â€ the image was approved as the
/// canonical front by explicit choice, but the steps cannot be claimed either way. It carries the reason so the
/// image says "descent unverified" instead of quietly reading as "the operator skipped three edits".
/// </summary>
public sealed record SceneAssetImagePipeline(
    string FrontArtifactId,
    IReadOnlyList<SceneAssetImagePipelineStep> Steps,
    DateTime RecordedUtc,
    string? LineageNote = null);

/// <summary>
/// One step of a <see cref="SceneAssetImagePipeline"/>. <see cref="Outcome"/> is
/// <see cref="CharacterIdentityBuildStepStatus.Complete"/> or
/// <see cref="CharacterIdentityBuildStepStatus.Skipped"/> Ã¢â‚¬â€ the two answers the user asked to be recorded.
/// <see cref="ArtifactId"/> is null for a skipped step: it produced nothing.
/// </summary>
public sealed record SceneAssetImagePipelineStep(
    CharacterIdentityBuildStep Step,
    CharacterIdentityBuildStepStatus Outcome,
    string InputArtifactId,
    string? ArtifactId);
