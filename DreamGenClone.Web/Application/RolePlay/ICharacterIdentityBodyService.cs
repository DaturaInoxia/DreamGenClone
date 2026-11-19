using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Web.Application.RolePlay;

/// <summary>
/// The canonical texts for a character's body (B-132), in the four forms its consumers need.
///
/// <paramref name="FaceText"/> and <paramref name="BodyText"/> are the two clauses exactly as the step's elements show
/// them, so what the operator reads is what the prompt carries. <paramref name="SubjectWithFace"/> and
/// <paramref name="SubjectWithoutFace"/> are the whole-person description a prompt's subject slot takes: a cell with no
/// face reference takes the first, and a cell whose face reference image is BOUND takes the second, because a model
/// shown a face must not also be told in words what that face looks like.
///
/// <paramref name="WardrobeText"/> is the outfit the body REFERENCE image carries — the clothing a clothed reference
/// actually shows. The LoRA cell no longer uses it as the wardrobe element's text (2026-11-13: the plan's specific
/// outfit phrase is the cell's clothing and must reach the prompt), but surfaces that describe what the reference
/// supplies still read it.
///
/// <paramref name="SubjectNoun"/> is the subject noun alone — <c>a woman</c>, <c>a 40s man</c> — from the character's
/// STATED gender and age band. It exists because a bound body reference supplies the BUILD and not the subject: a cell
/// whose build comes from an image still has to say a person is in the frame, and dropping the whole subject slot
/// leaves "Photorealistic close-up photograph." instead. Never inferred: an unstated gender throws in the compiler
/// that composes it, and a template that states no gender cannot build a body reference pack at all.
/// </summary>
public sealed record CharacterBodyTexts(
    string FaceText,
    string BodyText,
    string SubjectWithFace,
    string SubjectWithoutFace,
    string WardrobeText,
    string SubjectNoun);

/// <summary>
/// The body target's acquisition surface (B-122 Phase 0). One request produces exactly one image: a base in a
/// state, or one view of the body. There is deliberately no "generate all" and no sweep — the same one-at-a-time
/// contract the face pipeline uses (FR21-022), on the same build, the same step records and the same container.
/// </summary>
public interface ICharacterIdentityBodyService
{
    /// <summary>The body container for this build, created on first use.</summary>
    Task<SceneAsset> EnsureContainerAsync(string buildId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The body view settings in force for this character: the model and the render size every body view uses.
    /// They come from the persisted workflow settings (character row over global), so the studio sets them once
    /// instead of the operator typing a size per view — and an unset value stays unset rather than being guessed.
    /// </summary>
    Task<CharacterBodyViewSettings> ResolveViewSettingsAsync(
        string characterId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists the character's body view model and render size as a CHARACTER row of the workflow settings,
    /// overriding the global seed for that character only. Both are validated here: a model is required, and the
    /// size must be a <c>widthxheight</c> pair — nothing is defaulted in.
    /// </summary>
    Task SaveViewSettingsAsync(
        string characterId, string modelId, string imageSize, CancellationToken cancellationToken = default);

    /// <summary>Everything the body target has recorded for this build, in a stable order.</summary>
    Task<IReadOnlyList<CharacterIdentityBodyView>> ListViewsAsync(string buildId, CancellationToken cancellationToken = default);

    /// <summary>One view's state, or null when that request has not been started.</summary>
    Task<CharacterIdentityBodyView?> GetViewAsync(
        string buildId, CharacterIdentityBodyViewKey key, CancellationToken cancellationToken = default);

    /// <summary>The character's body card, whose line every body prompt is built from.</summary>
    Task<CharacterBodyCard?> GetBodyCardAsync(string characterId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves the character's body card under optimistic concurrency (<paramref name="expectedVersion"/> of 0
    /// creates the first row). The card is the ONLY mutable source of the body invariants, so the editor writes
    /// it here rather than to the store, and a stale version is refused instead of overwriting another editor.
    /// </summary>
    Task<CharacterBodyCard> SaveBodyCardAsync(
        CharacterBodyCard card, int expectedVersion, CancellationToken cancellationToken = default);

    /// <summary>
    /// THE canonical body text for a rendered view (B-132): the card's authored text when it has one, otherwise the
    /// text derived from its picks, plus the unclothed-only detail when <paramref name="state"/> is unclothed.
    ///
    /// Every consumer of "what this character's body is" reads this — the body-reference renders, the LoRA cell's body
    /// element, the scene prompt's appearance block. Reading the raw card line somewhere instead is what let the LoRA
    /// path keep carrying height and weight long after the render path had dropped them.
    ///
    /// Refuses when the card is incomplete, exactly as a render would: a body text assembled from a partially
    /// described body is not a smaller answer, it is a wrong one.
    /// </summary>
    Task<string> ResolveBodyTextAsync(
        string characterId, SceneImageReferenceBodyState state, CancellationToken cancellationToken = default);

    /// <summary>
    /// The canonical texts for a character's body, in the four forms its consumers need (B-132):
    /// <paramref name="FaceText"/> and <paramref name="BodyText"/> are the two clauses as the elements show them, and
    /// <paramref name="SubjectWithFace"/>/<paramref name="SubjectWithoutFace"/> are the whole-person description a
    /// prompt's subject slot takes, with and without the face.
    ///
    /// Both subject variants come back from ONE call so a host cannot assemble them from different reads and describe
    /// two different people: a cell whose face reference image is BOUND asks for the variant without the face, which is
    /// what stops the words contradicting the reference the model is being shown.
    /// </summary>
    Task<CharacterBodyTexts> ResolveBodyTextsAsync(
        string characterId, SceneImageReferenceBodyState state, CancellationToken cancellationToken = default);

    /// <summary>
    /// Composes the canonical body text from the card's CURRENT picks, without saving it — what the Body tab's
    /// "Compose from the picks" action offers, so the operator can see what their picks say before accepting it as the
    /// authored text.
    ///
    /// State-independent on purpose: this is the text that gets STORED, and the stored text describes the body rather
    /// than a state. The unclothed-only detail is added at render time by
    /// <see cref="ResolveBodyTextAsync"/>, from its one source.
    ///
    /// Refuses on a card the brief cannot be built from (an unanswered body shape or a template with no gender), with
    /// the same message a render would give: a text composed from a half-answered card would read plausibly and be
    /// wrong, which is worse than being told what is missing.
    /// </summary>
    Task<CharacterBodyTexts> ComposeBodyTextsAsync(
        CharacterBodyCard card, CancellationToken cancellationToken = default);

    /// <summary>
    /// The prompt a GENERATION of this slot would use, compiled for the family of <paramref name="modelId"/>.
    ///
    /// Only a BASE view (the front in either state) can be generated from nothing, so only a base has one. Every
    /// other view is the same body at another angle, produced by editing an accepted view, and its prompt is the
    /// edit instruction instead — see <see cref="ResolveEditInstructionAsync"/>.
    /// </summary>
    Task<string> ResolvePromptAsync(
        string buildId, CharacterIdentityBodyViewKey key, string modelId, string characterName,
        string? promptOverride = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists the operator's EDITED prompt for one view, so a reload shows what they entered instead of re-compiling
    /// the body card over it. This is the view's own prompt, not the canonical text: it travels on the view and is
    /// returned by <see cref="ResolvePromptAsync"/> ahead of a fresh compile. A blank prompt clears the override.
    /// </summary>
    Task<CharacterIdentityBodyView> SavePromptOverrideAsync(
        string buildId, CharacterIdentityBodyViewKey key, string prompt,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The instruction an EDIT of this slot from its accepted source uses: the store's own rotation instruction.
    /// A rotation is a request to change an image that already exists, not a description of a body, so the
    /// per-family prompt dialect does not apply here.
    /// </summary>
    Task<string> ResolveEditInstructionAsync(
        string buildId, CharacterIdentityBodyViewKey key, string characterName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The camera clause an ANGLE render appends to its prompt, resolved from the one template store and filled
    /// with the character name and the body line. It is the words that carry the facing direction the angle
    /// skeleton cannot (the skeleton carries limb layout only — measured 2026-09-24), so the Generate Prompt
    /// compile reads the same clause the render appends rather than spelling it a second time. Refuses for a view
    /// with no angle-render clause (the front is the base and an extended view is an edit).
    /// </summary>
    Task<string> ResolveRenderClauseAsync(
        string buildId, CharacterIdentityBodyViewKey key, string characterName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Queues a configured-model generation of one view — the only route that produces an image without a source,
    /// and what a base uses (the two states of the front). The body card must be complete first.
    ///
    /// <paramref name="pose"/> optionally conditions the render on a verified stance skeleton. It is the operator's
    /// per-request choice, not a default: pose conditioning needs a model that declares the PoseControlNet capability,
    /// and assuming it would fail on every other model.
    ///
    /// <paramref name="bodyReference"/> optionally conditions the render on an approved body reference (the shared
    /// step's Body slot). <paramref name="posePresetId"/>/<paramref name="poseSkeletonRelativePath"/> optionally
    /// condition it on a pose-library skeleton (the shared step's Pose slot). Each is optional: null means the body
    /// card and the view's own angle skeleton carry the request, exactly as before.
    ///
    /// <paramref name="characterLoras"/> optionally selects the character LoRA(s) the render applies on the resolved
    /// model (the shared step's Character LoRA picker). Optional and null means none, exactly as before.
    ///
    /// <paramref name="sceneLoras"/> optionally selects the scene LoRA(s) the render applies on the resolved model
    /// (the shared scene-LoRA picker — unlock / act / anatomy / style). Optional and null means none, exactly as before.
    /// </summary>
    /// <summary>
    /// Generates one body view. <paramref name="wardrobeReference"/> is the outfit this render must wear, as a BOUND
    /// REFERENCE IMAGE (a pack wardrobe asset or an image the app holds), or null when the outfit is only described in
    /// the prompt: a model that takes references natively needs the picture, not a sentence, and the body composition
    /// had no wardrobe slot at all until 2026-11-12.
    /// </summary>
    Task<CharacterIdentityBodyView> GenerateAsync(
        string buildId, CharacterIdentityBodyViewKey key, string modelId, string imageSize, string characterName,
        string? promptOverride = null, SceneAssetPoseConditioning? pose = null, bool useIdentity = false,
        string? identityFaceAssetId = null, SceneAssetBodyReferenceConditioning? bodyReference = null,
        string? posePresetId = null, string? poseSkeletonRelativePath = null,
        IReadOnlyList<Models.SceneImageCharacterLoraSelection>? characterLoras = null,
        IReadOnlyList<Models.SceneImageLoraSelection>? sceneLoras = null,
        ReferenceApplicationSelection? wardrobeReference = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether this character can be identity-conditioned, and with which approved reference. Lets the panel offer
    /// the option only when it can be honoured — and say why when it cannot.
    /// </summary>
    Task<BodyIdentityAvailability> ResolveIdentityAvailabilityAsync(
        string buildId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the configured body view model can be pose-conditioned, and if not, why not. Same contract as
    /// <see cref="ResolveIdentityAvailabilityAsync"/>: capability is a property of the MODEL, so the panel offers the
    /// option only for a model that declares and qualifies it, and states the reason for every other model instead
    /// of letting the operator find out through a failed render.
    /// </summary>
    Task<BodyPoseAvailability> ResolvePoseAvailabilityAsync(
        string buildId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Queues a same-image edit of the view this request is derived from (the accepted front base, or the accepted
    /// three-quarter view on that side for a profile). Refuses — naming what is missing — when that source has not
    /// been accepted, because a body view is always the same body, never a fresh attempt at it.
    /// </summary>
    Task<CharacterIdentityBodyView> EditFromAcceptedSourceAsync(
        string buildId, CharacterIdentityBodyViewKey key, string modelId, string characterName,
        string? promptOverride = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Queues an edit of an UNCLOTHED view from the APPROVED CLOTHED view of the same angle — the "remove clothes"
    /// route. It keeps the clothed/unclothed pairs aligned by angle rather than deriving the unclothed angle from the
    /// unclothed front. Refuses when the view is not unclothed, or when its clothed same-angle has not been accepted.
    /// </summary>
    Task<CharacterIdentityBodyView> EditFromClothedSourceAsync(
        string buildId, CharacterIdentityBodyViewKey key, string modelId, string characterName,
        string? promptOverride = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Records the accepted source image itself as this view's artifact, without an edit. An extended view that
    /// the configured editor model cannot rotate is exactly this case; nothing is invented to fill the slot.
    /// </summary>
    Task<CharacterIdentityBodyView> RecordSourceAsResultAsync(
        string buildId, CharacterIdentityBodyViewKey key, CancellationToken cancellationToken = default);

    /// <summary>Records a user-supplied image as one view's artifact. Nothing is inferred from the file.</summary>
    Task<CharacterIdentityBodyView> UploadAsync(
        string buildId, CharacterIdentityBodyViewKey key, string fileName, Stream content,
        CancellationToken cancellationToken = default);

    /// <summary>Records the image a queued edit produced for one view (the completion path).</summary>
    Task<CharacterIdentityBodyView> RecordResultAsync(
        string buildId, CharacterIdentityBodyViewKey key, string outputArtifactId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Accepts a view's current artifact as the reference for that slot. The base must be accepted before any
    /// other view can be produced, because every view is an edit of it.
    /// </summary>
    Task<CharacterIdentityBodyView> AcceptAsync(
        string buildId, CharacterIdentityBodyViewKey key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Accepts one CANDIDATE image as this view's result and then accepts the view, in ONE operator action.
    ///
    /// Two acts existed and were easy to confuse: deciding an image in the candidate deck (a judgement about that
    /// image) and accepting the VIEW (which is what the next step waits on). Accepting an image this view produced IS
    /// accepting the view — the judgement is about the body in that picture — so they travel together, under the same
    /// body-invariant findings gate. Accepting the clothed front therefore still completes the Front step.
    /// </summary>
    Task<CharacterIdentityBodyView> AcceptCandidateAsync(
        string buildId, CharacterIdentityBodyViewKey key, string imageId, CancellationToken cancellationToken = default);

    /// <summary>Records an explicit, attributed override for a view the checks refuse.</summary>
    Task<CharacterIdentityBodyView> RecordOverrideAsync(
        string buildId, CharacterIdentityBodyViewKey key, string reason, string author,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Records the reviewer's body-invariant findings for one view. Every check the reviewer does not state keeps
    /// its previous verdict — and an unstated check is <see cref="CharacterIdentityBodyCheckVerdict.NotReviewed"/>,
    /// which acceptance refuses, so silence can never read as a pass.
    /// </summary>
    Task<CharacterIdentityBodyView> RecordFindingsAsync(
        string buildId, CharacterIdentityBodyViewKey key,
        IReadOnlyDictionary<CharacterIdentityBodyCheck, CharacterIdentityBodyCheckVerdict> verdicts,
        string reviewer, string? note = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs B-121's ONE reference-quality analyzer over this view's image and stores its rating and notes as the
    /// view's evidence. It reports; it does not accept or refuse anything (the findings gate does that).
    /// </summary>
    Task<CharacterIdentityBodyView> AnalyzeQualityAsync(
        string buildId, CharacterIdentityBodyViewKey key, CancellationToken cancellationToken = default);
}

/// <summary>
/// Whether the configured body view model can carry a pose (OpenPose ControlNet) conditioning, and the reason when it
/// cannot. <see cref="Reason"/> is the resolver's own diagnostic, so the operator reads the same message a failed
/// render would have produced — before queueing one.
///
/// <see cref="DefaultStrength"/> is the model's CONFIGURED conditioning strength, carried here so the panel opens on
/// the value that was proven for that model. It is not a UI default: on the FLUX path the strength decides whether the
/// control image's own strokes imprint on the render, and the proven-clean value differs per model.
/// </summary>
public sealed record BodyPoseAvailability(
    bool IsAvailable,
    string? Reason,
    double? DefaultStrength = null,
    string? Strategy = null)
{
    /// <summary>
    /// Available, with the strategy the render will use. <paramref name="defaultStrength"/> is null on the
    /// reference-image route: a pose carried as an image has no ControlNet strength to configure.
    /// </summary>
    public static BodyPoseAvailability Available(double? defaultStrength, string strategy)
        => new(true, null, defaultStrength, strategy);

    public static BodyPoseAvailability Unavailable(string reason) => new(false, reason);
}
