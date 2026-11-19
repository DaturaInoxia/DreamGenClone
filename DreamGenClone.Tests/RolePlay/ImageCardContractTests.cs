namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// The one-image-card contract: every list of asset images must render through the shared
/// <c>ImageCard</c> rather than a private copy, and the accept / shortlist / reject verdicts live in that card so a
/// decision taken on any surface is the same fact as one taken in the review deck.
/// </summary>
public sealed class ImageCardContractTests
{
    private static readonly string Root = FindRepositoryRoot();
    private static readonly string CardSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Shared", "ImageCard.razor"));
    private static readonly string AssetStudioViewSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Pages", "AssetStudioView.razor"));
    private static readonly string GallerySource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Pages", "SceneImageGallery.razor"));
    private static readonly string BodyViewsPanelSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "RolePlay", "BodyViewsPanel.razor"));
    private static readonly string SceneImageStudioSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Pages", "SceneImageStudio.razor"));
    private static readonly string AppSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "App.razor"));
    private static readonly string ZoomScriptSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "wwwroot", "js", "image-zoom.js"));
    private static readonly string ReviewDeckSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Pages", "ReviewDeck.razor"));
    private static readonly string RailComponentSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Shared", "ImageMetadataRail.razor"));
    private static readonly string FilterComponentSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Shared", "ImageCardStatusFilter.razor"));
    private static readonly string StatusHelperSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Shared", "ImageCardStatus.cs"));
    private static readonly string InspectorSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Shared", "ImageInspector.razor"));
    private static readonly string ImageCardListSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Assets", "ImageCardList.razor"));

    [Fact]
    public void Card_RendersTheReviewDecksThreeVerdictsThroughOneCallbackEach()
    {
        // Each verdict is a host-wired callback, so the card never invents a decision enum for its host.
        Assert.Contains("[Parameter] public EventCallback AcceptRequested { get; set; }", CardSource, StringComparison.Ordinal);
        Assert.Contains("[Parameter] public EventCallback ShortlistRequested { get; set; }", CardSource, StringComparison.Ordinal);
        Assert.Contains("[Parameter] public EventCallback RejectRequested { get; set; }", CardSource, StringComparison.Ordinal);

        Assert.Contains("AcceptRequested.InvokeAsync()", CardSource, StringComparison.Ordinal);
        Assert.Contains("ShortlistRequested.InvokeAsync()", CardSource, StringComparison.Ordinal);
        Assert.Contains("RejectRequested.InvokeAsync()", CardSource, StringComparison.Ordinal);

        // A read-only host (no callback supplied) renders no verdict buttons at all, and a host can hide them.
        Assert.Contains("@if (ShowVerdicts && AcceptRequested.HasDelegate)", CardSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Card_IsTheSingleCardAssetStudioRenders()
    {
        // The /asset-studio list is the reference surface: it renders the SHARED list component, and the list renders
        // the shared card with all three verdicts — so the studio keeps no private copy of either.
        Assert.Contains("<ImageCardList", AssetStudioViewSource, StringComparison.Ordinal);
        Assert.Contains("<ImageCard Model=\"CardModel(image)\"", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("AcceptRequested=\"() => DecideAsync(image, SceneAssetCandidateDecision.Accepted)\"",
            ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("ShortlistRequested=\"() => DecideAsync(image, SceneAssetCandidateDecision.Shortlisted)\"",
            ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("RejectRequested=\"() => DecideAsync(image, SceneAssetCandidateDecision.Rejected)\"",
            ImageCardListSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// The batch bar (operator request 2026-11-17): the filtered list can have batch commands applied — approve for
    /// use, take out of production, delete — the same pattern the pose library's bulk bar uses over its filtered
    /// list. The commands live in the SHARED list component, so the asset studio and the character Poses tab get
    /// them from one implementation, and the scope of every command is the images the two filters leave shown.
    /// </summary>
    [Fact]
    public void TheBatchBar_AppliesToTheFilteredList()
    {
        // The bar is scoped by the filters, in its own words.
        Assert.Contains("Batch — apply to all", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("@FilteredImages.Count()", ImageCardListSource, StringComparison.Ordinal);

        // The three commands, through the same service paths the per-card actions use.
        Assert.Contains("@onclick=\"ApproveShownAsync\"", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("@onclick=\"RevokeShownAsync\"", ImageCardListSource, StringComparison.Ordinal);

        // Approve records the container's own governance: the scope is settled by the container's TYPE (the same
        // settlement the review form reads), never invented here.
        Assert.Contains("SceneAssetApprovalDefaults.UseScopeFor(containerType)", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("SceneAssetApprovalDefaults.ProvenanceJson", ImageCardListSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// The batch delete confirms first (operator request 2026-11-17), and the confirm states the store's own
    /// absolute rule: an APPROVED image is never deleted — in the shown list or out of it. The confirm's count is
    /// the DELETABLE images only, a filter change closes the confirm (the scope it confirmed is no longer the shown
    /// list), and the run itself still leaves every approved image where it is.
    /// </summary>
    [Fact]
    public void TheBatchDelete_ConfirmsFirst_AndNeverDeletesAnApprovedImage()
    {
        // The button opens the confirm; the confirm's Delete runs the batch and Keep closes it.
        Assert.Contains("@onclick=\"() => _deleteConfirmOpen = true\"", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("@onclick=\"DeleteShownAsync\"", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("@onclick=\"() => _deleteConfirmOpen = false\"", ImageCardListSource, StringComparison.Ordinal);

        // The confirm states the absolute rule in its own words, and counts only the deletable images.
        Assert.Contains("Approved images are", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("never deleted", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("@DeletableShownCount", ImageCardListSource, StringComparison.Ordinal);

        // The deletable count excludes approved images — the same rule the run enforces.
        var deletable = ImageCardListSource.IndexOf("private int DeletableShownCount", StringComparison.Ordinal);
        Assert.True(deletable >= 0, "The deletable count must exist.");
        Assert.Contains(
            "image.ProductionApprovalStatus != SceneAssetProductionApprovalStatus.Approved",
            ImageCardListSource[deletable..(deletable + 300)], StringComparison.Ordinal);

        // A filter change closes the confirm: the scope the operator was about to confirm is the SHOWN list.
        Assert.Contains("_deleteConfirmOpen = false;", ImageCardListSource, StringComparison.Ordinal);
        var filterChanged = ImageCardListSource.IndexOf("private void OnTagFilterChanged", StringComparison.Ordinal);
        Assert.True(filterChanged >= 0, "The tag-filter change handler must exist.");
        Assert.Contains("_deleteConfirmOpen = false;", ImageCardListSource[filterChanged..(filterChanged + 200)], StringComparison.Ordinal);

        // The run itself still leaves every approved image where it is, and says how many.
        Assert.Contains("approved for production (take them out of production first)", ImageCardListSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// The asset card carries the ONE metadata rail (operator request 2026-11-17): a Metadata toggle opens the same
    /// <c>ImageMetadataRail</c> the studio's cards render, mapped from the asset row and reading the generation
    /// inputs from the image's OWN record. The rail's tag section stays out — the tags are already editable inline
    /// right above, and the rail would print them twice.
    /// </summary>
    [Fact]
    public void TheAssetCard_OpensTheSharedMetadataRail()
    {
        // The toggle, in the studio's own words, one image open at a time.
        Assert.Contains("@(_metadataImageId == image.Id ? \"Hide metadata\" : \"Metadata\")", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("@onclick=\"() => ToggleMetadata(image.Id)\"", ImageCardListSource, StringComparison.Ordinal);

        // The rail is the shared component, mapped from the asset row, with the generation inputs read from the
        // image's own record — never a second rail and never a re-derived recipe.
        Assert.Contains("<ImageMetadataRail Item=\"ReviewDeckMapper.MapAsset(image)\"", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("Details=\"ImageGenerationInputDetails.FromAssetImage(image)\"", ImageCardListSource, StringComparison.Ordinal);

        // The tags stay inline above the rail; the rail's own tag section is deliberately not doubled here.
        var tagsEditor = ImageCardListSource.IndexOf("<ImageTags ImageId=\"@image.Id\"", StringComparison.Ordinal);
        var rail = ImageCardListSource.IndexOf("<ImageMetadataRail", StringComparison.Ordinal);
        Assert.True(tagsEditor >= 0 && rail > tagsEditor, "The inline tag editor must stay above the metadata rail.");
        Assert.DoesNotContain("TagTarget=\"ImageTagTarget.AssetLibrary\"", ImageCardListSource[rail..], StringComparison.Ordinal);
    }

    /// <summary>
    /// The Use-as-reference ability is VISIBLE on every complete image (operator request 2026-11-17): the reload half
    /// always works, and the reference half — the approved-asset channel's own contract — refuses by name for an
    /// unapproved image instead of the button being hidden and the operator never learning the path.
    /// </summary>
    [Fact]
    public void UseAsReference_IsVisibleOnEveryCompleteImage_AndRefusesByContract()
    {
        // The button's gate is COMPLETENESS, not approval — the host callback is offered for every complete image.
        Assert.Contains(
            "UseAsReferenceRequested.HasDelegate && image.Status == SceneAssetStatus.Complete",
            ImageCardListSource, StringComparison.Ordinal);

        // The click goes through the component's own handler, which binds only when the channel's contract holds.
        Assert.Contains("EventCallback.Factory.Create(this, () => UseAsReferenceAsync(image))",
            ImageCardListSource, StringComparison.Ordinal);
        var handler = ImageCardListSource.IndexOf("private async Task UseAsReferenceAsync(SceneAssetImage image)", StringComparison.Ordinal);
        Assert.True(handler >= 0, "The use-as-reference handler must exist in the shared list.");
        var bind = ImageCardListSource.IndexOf("await UseAsReferenceRequested.InvokeAsync(image);", handler, StringComparison.Ordinal);
        var reload = ImageCardListSource.IndexOf("await LoadIntoGeneratorRequested.InvokeAsync(image);", handler, StringComparison.Ordinal);
        Assert.True(bind > handler && reload > bind,
            "The handler must bind first (the contract path) and reload-then-refuse only after the contract fails.");

        // The refusal names the one-click fix: the batch bar's approve, or the review page.
        Assert.Contains("Approve the image first — the batch bar's ", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("'Approve for use' on this list, or its review page", ImageCardListSource, StringComparison.Ordinal);

        // The unapproved button's tooltip says the same before the click.
        Assert.Contains("UnapprovedUseAsReferenceTitle", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("Binding it as a reference needs ", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("the image approved for production first", ImageCardListSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Card_ShowsThePictureAndItsStatusAndDecisionBadges()
    {
        Assert.Contains("src=\"/scene-images/@Model.FileRelativePath\"", CardSource, StringComparison.Ordinal);
        Assert.Contains("@Model.StatusText", CardSource, StringComparison.Ordinal);
        Assert.Contains("@Model.DecisionBadgeText", CardSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Gallery_RendersTheSameCardThroughItsOwnModel()
    {
        // The role-play gallery is a different entity (SceneImageRecord) but still renders the ONE card, projecting
        // through its own model helper rather than a private copy.
        Assert.Contains("<ImageCard Model=\"CardModel(img)\"", GallerySource, StringComparison.Ordinal);

        // Its verdicts are the gallery entity's own lifecycle: shortlist toggles, reject is one-way, and there is no
        // "accept" because Active is the implicit keep state — exactly like the review deck for the same entity.
        Assert.Contains("ShortlistRequested=\"() => ShortlistAsync(img)\"", GallerySource, StringComparison.Ordinal);
        Assert.Contains("RejectRequested=\"() => SetDispositionAsync(img, SceneImageAttemptDisposition.Rejected)\"",
            GallerySource, StringComparison.Ordinal);
        Assert.DoesNotContain("AcceptRequested=", GallerySource, StringComparison.Ordinal);

        // Legacy images (no production group) cannot take a disposition, so the verdicts are hidden for them.
        Assert.Contains("ShowVerdicts=\"@(img.ProductionGroupId is { Length: > 0 })\"", GallerySource, StringComparison.Ordinal);
    }

    [Fact]
    public void BodyCandidates_RenderTheSameCard()
    {
        // The characters body-view candidate deck is the shared card with the asset studio's full feature set: name,
        // tags, the three verdicts, edit/review/download/video, and prompt load — carried through the card's slots.
        Assert.Contains("<ImageCard Model=\"CandidateCardModel(candidate)\"", BodyViewsPanelSource, StringComparison.Ordinal);
        Assert.Contains("ShowName=\"true\"", BodyViewsPanelSource, StringComparison.Ordinal);
        Assert.Contains("NameChanged=\"name => RenameCandidateAsync(candidate, name)\"", BodyViewsPanelSource, StringComparison.Ordinal);
        Assert.Contains("<ImageTags ImageId=\"@candidate.Id\" Target=\"ImageTagTarget.AssetLibrary\"",
            BodyViewsPanelSource, StringComparison.Ordinal);
        Assert.Contains("AcceptRequested=\"() => AcceptCandidateAsync(key, candidate.Id)\"", BodyViewsPanelSource, StringComparison.Ordinal);
        Assert.Contains("ShortlistRequested=\"() => DecideCandidateAsync(key, candidate.Id, SceneAssetCandidateDecision.Shortlisted)\"",
            BodyViewsPanelSource, StringComparison.Ordinal);
        Assert.Contains("RejectRequested=\"() => DecideCandidateAsync(key, candidate.Id, SceneAssetCandidateDecision.Rejected)\"",
            BodyViewsPanelSource, StringComparison.Ordinal);
        Assert.Contains("EditRequested=\"() => OpenCandidateEdit(candidate)\"", BodyViewsPanelSource, StringComparison.Ordinal);
        Assert.Contains("ReviewRequested=\"() => OpenCandidateReview(candidate)\"", BodyViewsPanelSource, StringComparison.Ordinal);
        Assert.Contains("DownloadRequested=\"() => OpenCandidateDownload(candidate)\"", BodyViewsPanelSource, StringComparison.Ordinal);
        Assert.Contains("VideoRequested=\"() => OpenCandidateVideo(candidate)\"", BodyViewsPanelSource, StringComparison.Ordinal);
        Assert.Contains("LoadIntoGeneratorRequested=\"() => LoadCandidatePromptAsync(key, candidate)\"", BodyViewsPanelSource, StringComparison.Ordinal);
        Assert.Contains("AcceptTitle=\"Make this image this view's result and accept the view", BodyViewsPanelSource, StringComparison.Ordinal);

        // Undecide is an icon-only "?" so the footer stays a row of buttons; the meaning lives in the tooltip.
        Assert.Contains("title=\"Return this candidate to Undecided\"><i class=\"bi bi-question-lg\"></i></button>",
            BodyViewsPanelSource, StringComparison.Ordinal);
        Assert.DoesNotContain(">Undecide</button>", BodyViewsPanelSource, StringComparison.Ordinal);
    }

    [Fact]
    public void StudioAdditionalImages_RenderTheSameCard()
    {
        // The role-play studio's additional-images list is the shared card, with continue/regenerate through the footer
        // slot and the viewer reached through the card's view callback.
        Assert.Contains("<ImageCard Model=\"CardModel(img)\"", SceneImageStudioSource, StringComparison.Ordinal);
        Assert.Contains("EditRequested=\"() => OpenImageEditor(img)\"", SceneImageStudioSource, StringComparison.Ordinal);
        Assert.Contains("ContinueFromImageAsync(img)", SceneImageStudioSource, StringComparison.Ordinal);

        // The card's own picture click opens its zoom inspector; the studio no longer hands the click to a second,
        // zoomless overlay.
        Assert.DoesNotContain("ViewRequested=\"() => OpenViewer(img)\"", SceneImageStudioSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Card_OwnsTheFullSizeViewerEveryHostGetsForFree()
    {
        // The inspector is ONE shared component, so the card and the review deck open the identical popup rather than
        // two that look alike until one of them is changed.
        Assert.Contains("title=\"View larger\"", CardSource, StringComparison.Ordinal);
        Assert.Contains("bi bi-arrows-fullscreen", CardSource, StringComparison.Ordinal);
        Assert.Contains("<ImageInspector Open=\"_viewerOpen\"", CardSource, StringComparison.Ordinal);
        Assert.Contains("modal fade show d-block", InspectorSource, StringComparison.Ordinal);

        // The picture itself opens the same viewer, and a host that wants different behaviour still can.
        Assert.Contains("@onclick=\"OnPictureClickAsync\"", CardSource, StringComparison.Ordinal);
        Assert.Contains("if (ViewRequested.HasDelegate)", CardSource, StringComparison.Ordinal);

        // The review deck's big image opens that same inspector — its old bespoke modal is gone.
        Assert.Contains("<ImageInspector Open=\"_viewerOpen\"", ReviewDeckSource, StringComparison.Ordinal);
        Assert.DoesNotContain("class=\"modal fade show d-block\"", ReviewDeckSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// The review deck's strip is the shared card too, selecting rather than opening: the deck is choosing which
    /// candidate to look at, so the picture and the select button pick the one shown above.
    /// </summary>
    [Fact]
    public void ReviewDeck_UsesTheSharedCardAndSelectsThroughIt()
    {
        Assert.Contains("<ImageCard Model=\"CardModel(item)\"", ReviewDeckSource, StringComparison.Ordinal);
        Assert.Contains("SelectRequested=\"() => SelectCandidateAsync(item.Id)\"", ReviewDeckSource, StringComparison.Ordinal);
        Assert.Contains("IsSelected = item.Id == Current?.Id", ReviewDeckSource, StringComparison.Ordinal);

        // Rejecting is one click everywhere: a modal confirmation on an action that is itself reversible is friction,
        // and the deck's own verdict buttons already say what they do.
        Assert.DoesNotContain("JS.InvokeAsync<bool>(\"confirm\"", ReviewDeckSource, StringComparison.Ordinal);

        // The toolbar is icon-only, the way the card's footer is: no action is a word in a button.
        Assert.DoesNotContain(">Previous</button>", ReviewDeckSource, StringComparison.Ordinal);
        Assert.DoesNotContain(">Next</button>", ReviewDeckSource, StringComparison.Ordinal);
        Assert.DoesNotContain(">Compare</button>", ReviewDeckSource, StringComparison.Ordinal);
        Assert.DoesNotContain(">Shortlist</button>", ReviewDeckSource, StringComparison.Ordinal);
        Assert.DoesNotContain(">Reject</button>", ReviewDeckSource, StringComparison.Ordinal);
        Assert.DoesNotContain(">Accept</button>", ReviewDeckSource, StringComparison.Ordinal);
        Assert.DoesNotContain(">Revoke</button>", ReviewDeckSource, StringComparison.Ordinal);
        Assert.DoesNotContain("View larger", ReviewDeckSource, StringComparison.Ordinal);

        // The rail stretches to the image's row and scrolls only when its own content is taller. The rail's own markup
        // — including the audit footer — lives in ONE shared component now, so the deck keeps the wrapper and the
        // component keeps the field list; the contract is asserted against the file that owns each half.
        Assert.Contains("review-deck-body", ReviewDeckSource, StringComparison.Ordinal);
        Assert.Contains(".review-deck-rail {", ReviewDeckSource, StringComparison.Ordinal);
        Assert.Contains("<div class=\"review-deck-rail\">", ReviewDeckSource, StringComparison.Ordinal);
        Assert.Contains("review-deck-rail-footer", RailComponentSource, StringComparison.Ordinal);

        // ONE rail for every route: the deck renders the shared component once, rather than a branch per route.
        Assert.Contains("<ImageMetadataRail Item=\"Current\"", ReviewDeckSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// The status filter is one shared component and one shared vocabulary, applied in the heading of every list that
    /// renders the card — otherwise "filter by status" would mean something different on each page.
    /// </summary>
    [Fact]
    public void EveryCardList_OffersTheSharedStatusFilterInItsHeading()
    {
        // The asset-studio list lives in the shared list component now, so its filter is asserted there; the other
        // lists still own their headings and are asserted where they render.
        Assert.Contains("ImageCardStatusFilter", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("ImageCardStatusFilter", ReviewDeckSource, StringComparison.Ordinal);
        Assert.Contains("ImageCardStatusFilter", GallerySource, StringComparison.Ordinal);
        Assert.Contains("ImageCardStatusFilter", SceneImageStudioSource, StringComparison.Ordinal);
        Assert.Contains("ImageCardStatusFilter", BodyViewsPanelSource, StringComparison.Ordinal);

        // Each list derives its options from the cards it actually holds, through the one builder.
        Assert.Contains("ImageCardStatus.Build(", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("ImageCardStatus.Build(", ReviewDeckSource, StringComparison.Ordinal);

        // And the shared filter component only ever offers a view that has something in it.
        Assert.Contains("if (Options.Count > 1)", FilterComponentSource, StringComparison.Ordinal);
        Assert.Contains("new(null, \"All\", materialised.Count)", StatusHelperSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Gallery_UsesTheCardsViewerRatherThanItsOwnOverlay()
    {
        Assert.DoesNotContain("ViewRequested=", GallerySource, StringComparison.Ordinal);
        Assert.DoesNotContain("scene-image-viewer-overlay", GallerySource, StringComparison.Ordinal);
    }

    [Fact]
    public void Card_DelegatesPanAndZoomToTheSharedInspectorScript()
    {
        // The stage, its controls and the readout are the shared inspector's own markup; the maths lives in one script,
        // so there is no per-host zoom implementation to drift.
        Assert.Contains("class=\"image-inspector-stage\"", InspectorSource, StringComparison.Ordinal);
        Assert.Contains("data-zoom-image", InspectorSource, StringComparison.Ordinal);
        Assert.Contains("data-zoom-readout", InspectorSource, StringComparison.Ordinal);
        Assert.Contains("data-zoom-action=\"in\"", InspectorSource, StringComparison.Ordinal);
        Assert.Contains("data-zoom-action=\"out\"", InspectorSource, StringComparison.Ordinal);
        Assert.Contains("data-zoom-action=\"fit\"", InspectorSource, StringComparison.Ordinal);
        Assert.Contains("data-zoom-action=\"actual\"", InspectorSource, StringComparison.Ordinal);

        Assert.Contains("JS.InvokeVoidAsync(\"imageZoom.attach\", _viewport, _selfReference)", InspectorSource, StringComparison.Ordinal);
        Assert.Contains("JS.InvokeVoidAsync(\"imageZoom.detach\", _viewport)", InspectorSource, StringComparison.Ordinal);

        // The script is served with the app, alongside the other small modules.
        Assert.Contains("js/image-zoom.js", AppSource, StringComparison.Ordinal);
    }

    [Fact]
    public void InspectorScript_KeepsInspectionHonestAndNonDestructive()
    {
        // Natural pixels, scale-transformed: 100% is one image pixel per screen pixel, which is the whole point of
        // inspecting rather than looking at a thumbnail.
        Assert.Contains("image.style.width = image.naturalWidth + 'px';", ZoomScriptSource, StringComparison.Ordinal);
        Assert.Contains("transformOrigin = '0 0'", ZoomScriptSource, StringComparison.Ordinal);

        // Zoom is anchored at the cursor, so the detail under the pointer stays under the pointer.
        Assert.Contains("zoomTo: function (viewport, scale, anchorX, anchorY)", ZoomScriptSource, StringComparison.Ordinal);
        Assert.Contains("event.preventDefault();", ZoomScriptSource, StringComparison.Ordinal);

        // Ctrl/Cmd/Alt belong to the browser: inspecting an image must not block the browser's own zoom.
        Assert.Contains("if (event.ctrlKey || event.metaKey || event.altKey)", ZoomScriptSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// The action row sits DIRECTLY under the picture, above the badges, the id and the host's body content.
    ///
    /// <para>
    /// The buttons are what the operator reaches for, so they belong against the image they act on rather than below
    /// a paragraph of metadata (operator decision 2026-10-12). Asserted by DOCUMENT ORDER: the footer and the body are
    /// otherwise indistinguishable, and only their sequence says which is under the picture.
    /// </para>
    /// </summary>
    [Fact]
    public void Card_PutsItsActionRowDirectlyUnderThePicture()
    {
        var picture = CardSource.IndexOf("ratio ratio-1x1", StringComparison.Ordinal);
        var actions = CardSource.IndexOf("card-footer", StringComparison.Ordinal);
        var body = CardSource.IndexOf("card-body py-2 small", StringComparison.Ordinal);

        Assert.True(picture >= 0, "the card no longer renders a picture");
        Assert.True(actions >= 0, "the card no longer renders an action row");
        Assert.True(body >= 0, "the card no longer renders its badge body");

        Assert.True(picture < actions, "the action row must follow the picture");
        Assert.True(actions < body, "the action row must come BEFORE the badges, directly under the picture");
    }

    private static string FindRepositoryRoot()
    {
        for (var current = new DirectoryInfo(AppContext.BaseDirectory); current is not null; current = current.Parent)
        {
            if (File.Exists(Path.Combine(current.FullName, "DreamGenClone.sln")))
                return current.FullName;
        }
        throw new DirectoryNotFoundException("Could not find the DreamGenClone repository root.");
    }
}
