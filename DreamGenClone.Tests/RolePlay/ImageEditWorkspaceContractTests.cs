using DreamGenClone.Web.Application.RolePlay.Editing;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// Contract for B-124's shared image create/edit primitive: one editor form, one edit path.
/// These tests exist so a fix or feature can never be added to "just one" edit screen again.
/// </summary>
public sealed class ImageEditWorkspaceContractTests
{
    private static readonly string Root = FindRepositoryRoot();

    private static readonly string WorkspaceSource = Read("Components", "Editing", "ImageEditWorkspace.razor");
    private static readonly string SceneEditorSource = Read("Components", "Pages", "SceneImageEditor.razor");
    private static readonly string AssetEditorSource = Read("Components", "Pages", "AssetEdit.razor");
    private static readonly string CharacterStudioSource = Read("Components", "Pages", "CharacterStudio.razor");
    private static readonly string SceneAdapterSource = Read("Application", "RolePlay", "Editing", "SceneImageEditWorkspaceService.cs");
    private static readonly string AssetAdapterSource = Read("Application", "RolePlay", "Editing", "SceneAssetImageEditWorkspaceService.cs");
    private static readonly string CropEngineSource = Read("Application", "RolePlay", "Editing", "ImageCropEngine.cs");

    [Fact]
    public void EveryEditSurface_RendersTheOneSharedWorkspace()
    {
        Assert.Contains("<ImageEditWorkspace Subject=", SceneEditorSource, StringComparison.Ordinal);
        Assert.Contains("<ImageEditWorkspace Subject=", AssetEditorSource, StringComparison.Ordinal);
        Assert.Contains("<ImageEditWorkspace Subject=", CharacterStudioSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// A host may ask the asset editor to put an edit's RESULT in a batch other than the source image's own: the body
    /// tab edits the approved CLOTHED image to derive the UNCLOTHED view, so the result must land in the unclothed
    /// batch. The <c>batch</c> query parameter travels to the subject's <c>CandidateBatchId</c>.
    /// </summary>
    [Fact]
    public void TheAssetEditor_RoutesAResultToTheRequestedBatch()
    {
        Assert.Contains("[SupplyParameterFromQuery(Name = \"batch\")]", AssetEditorSource, StringComparison.Ordinal);
        Assert.Contains("TargetBatchId", AssetEditorSource, StringComparison.Ordinal);
        Assert.Contains("CandidateBatchId: TargetBatchId", AssetEditorSource, StringComparison.Ordinal);
        Assert.Contains("batch={Uri.EscapeDataString(TargetBatchId)}", AssetEditorSource, StringComparison.Ordinal);
    }

    [Fact]
    public void TheDuplicateAssetEditorForm_NoLongerExists()
    {
        Assert.False(
            File.Exists(Path.Combine(Root, "DreamGenClone.Web", "Components", "Assets", "ImageEditWorkbench.razor")),
            "ImageEditWorkbench was the second edit form and must not come back.");
    }

    [Fact]
    public void Hosts_DoNotOwnTheirOwnEditPipeline()
    {
        // A host may only route; compiling, running and revision bookkeeping live in the workspace.
        Assert.DoesNotContain("EditIterateWorkbench", SceneEditorSource, StringComparison.Ordinal);
        Assert.DoesNotContain("EditIterateWorkbench", AssetEditorSource, StringComparison.Ordinal);
        Assert.DoesNotContain("ImageEditCompilationService", SceneEditorSource, StringComparison.Ordinal);
        Assert.DoesNotContain("ImageEditCompilationService", AssetEditorSource, StringComparison.Ordinal);
        Assert.DoesNotContain("CompilationService", SceneEditorSource, StringComparison.Ordinal);
        Assert.DoesNotContain("CompilationService", AssetEditorSource, StringComparison.Ordinal);
    }

    [Fact]
    public void CameraTab_PrefersTheQmaAdapterAndUsesTheSelectedModelsTrigger()
    {
        // The 2.1 QMA camera model is the default, and the 2511 adapter stays selectable in the same dropdown.
        Assert.Contains("choice.CameraTrigger == MultiAngleCameraTokens.QmaTrigger", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("MultiAngleCameraTokens.Instruction(CameraTrigger,", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains(">Camera model</label>", WorkspaceSource, StringComparison.Ordinal);
    }

    [Fact]
    public void OnlyTheWorkspace_ComposesTheIterateWorkbench()
    {
        var offenders = Directory
            .EnumerateFiles(Path.Combine(Root, "DreamGenClone.Web", "Components"), "*.razor", SearchOption.AllDirectories)
            .Where(file => File.ReadAllText(file).Contains("EditIterateWorkbench", StringComparison.Ordinal))
            .Select(file => Path.GetFileName(file))
            .Where(name => !string.Equals(name, "ImageEditWorkspace.razor", StringComparison.Ordinal))
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void BothStores_AreReachedThroughTheSameContract()
    {
        Assert.Contains("IImageEditWorkspaceService", SceneAdapterSource, StringComparison.Ordinal);
        Assert.Contains("IImageEditWorkspaceService", AssetAdapterSource, StringComparison.Ordinal);
        Assert.Contains("ImageEditSubjectKind.SceneImage", SceneAdapterSource, StringComparison.Ordinal);
        Assert.Contains("ImageEditSubjectKind.AssetImage", AssetAdapterSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// The workspace OPENS on the references its source image was made with, and the store that knows where that
    /// record lives is the adapter — so both stores answer the same question and neither keeps its own copy of the
    /// decision. Pinned here because the whole point of the feature is that the operator does not re-bind by hand.
    /// </summary>
    [Fact]
    public void BothStores_ReportTheReferencesTheirSourceImageWasMadeWith()
    {
        Assert.Contains("GetSourceReferencesAsync", SceneAdapterSource, StringComparison.Ordinal);
        Assert.Contains("GetSourceReferencesAsync", AssetAdapterSource, StringComparison.Ordinal);

        // The scene store reads its own applied-reference column; the asset store reads the job payload its row
        // preserved, through the ONE owner of that reading.
        Assert.Contains("AppliedReferenceBindingsJson", SceneAdapterSource, StringComparison.Ordinal);
        Assert.Contains("AssociationMetadataJson", AssetAdapterSource, StringComparison.Ordinal);
        Assert.Contains("SourceReferenceProvenance", SceneAdapterSource, StringComparison.Ordinal);
        Assert.Contains("SourceReferenceProvenance", AssetAdapterSource, StringComparison.Ordinal);

        // One decision, not a per-host rule: the seed owner decides, and the workspace only reports it.
        Assert.Contains("SourceReferenceSlotPrefill.ResolveAsync(", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("SourceReferenceSlotPrefill.Notice(", WorkspaceSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// The cast reaches the step from the record as well as from the identity targets: a re-bound reference names the
    /// actor it belonged to, and a binding whose actor the step does not declare has no slot — so leaving the actor out
    /// would arm a failure for the next control the operator touched.
    /// </summary>
    [Fact]
    public void TheCast_IncludesTheActorsTheSourceRecordNames()
    {
        Assert.Contains("SourceReferenceSlotPrefill.ActorKeysOf(", WorkspaceSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// A character can be picked explicitly, so an edit of an image whose people the analysis never detected still
    /// declares its per-character slots. Without it the roster could only ever be reached through a detected person.
    /// </summary>
    [Fact]
    public void ACharacterCanBeChosen_WithoutADetectedPerson()
    {
        Assert.Contains("Characters in this edit", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("_selectedCastCharacterIds", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("_identityCharacters", WorkspaceSource, StringComparison.Ordinal);
    }

    [Fact]
    public void IdentityIsACapability_NotAFork()
    {
        // Identity is a store capability the one workspace offers wherever the store implements it, so BOTH
        // stores answer it and both edit surfaces show the tab. A store that cannot bind identity packs would
        // say so with SupportsIdentity => false and the tab would simply not exist for that subject.
        Assert.Contains("SupportsIdentity => true", SceneAdapterSource, StringComparison.Ordinal);
        Assert.Contains("SupportsIdentity => true", AssetAdapterSource, StringComparison.Ordinal);
        Assert.Contains("IImageIdentityEditService", AssetAdapterSource, StringComparison.Ordinal);
        Assert.Contains("ShowIdentity=\"true\"", SceneEditorSource, StringComparison.Ordinal);
        Assert.Contains("ShowIdentity=\"true\"", AssetEditorSource, StringComparison.Ordinal);

        // The character-identity build step is not an image-edit surface: it never requests the tab.
        Assert.Contains("ShowIdentity=\"false\"", CharacterStudioSource, StringComparison.Ordinal);
        Assert.Contains("IdentityAvailable", WorkspaceSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// The editor form decides the editor model, once, for every run it starts. The identity run must carry
    /// that same choice (a second resolution inside the pipeline is how a user's chosen model gets silently
    /// swapped for a configured default), and the roster must be asked about the whole subject, because the
    /// roster's source is store-specific and the form does not know which field names it.
    /// </summary>
    [Fact]
    public void TheFormDecidesTheModel_ForIdentityToo()
    {
        Assert.Contains("RunIdentityEditAsync(Subject, selections, _selectedIdentityEditorModelId!)", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("LoadRosterAsync(Subject)", WorkspaceSource, StringComparison.Ordinal);
        Assert.DoesNotContain("LoadRosterAsync(Subject.SessionId", WorkspaceSource, StringComparison.Ordinal);

        // The tab refuses to run without a chosen checkpoint, exactly as the Edit tab's run refuses without its model.
        Assert.Contains("string.IsNullOrWhiteSpace(_selectedIdentityEditorModelId)", WorkspaceSource, StringComparison.Ordinal);

        // And neither adapter resolves one of its own for the identity run.
        Assert.Contains("EditorModelId = (editorModelId ?? string.Empty).Trim()", SceneAdapterSource, StringComparison.Ordinal);
        Assert.Contains("EditorModelId = editorModelId", AssetAdapterSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// The Identity tab must offer the checkpoints a face-only pass can actually run on, and start on the one that
    /// rendered the image. The editor form's own model is NOT that default: a correction re-decodes the whole frame, so
    /// the family that produced it is the only one that leaves everything else alone — and the operator may still pick
    /// another, because comparing checkpoints on one face is a legitimate experiment.
    /// </summary>
    [Fact]
    public void IdentityTab_StartsOnTheCheckpointThatRenderedTheImage_AndLetsItChange()
    {
        Assert.Contains("@inject IIdentityEditModelCatalog IdentityEditModels", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("Identity editor checkpoint", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("Choices=\"_identityCheckpointChoices\"", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("@bind-SelectedModelId=\"_selectedIdentityEditorModelId\"", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("await IdentityEditModels.DescribeAsync(sourceModelId)", WorkspaceSource, StringComparison.Ordinal);

        // The identity run must never quietly carry the Edit tab's model: that is the silent substitution the whole
        // change exists to end.
        Assert.DoesNotContain(
            "RunIdentityEditAsync(Subject, selections, _selectedEditorModelId!)", WorkspaceSource, StringComparison.Ordinal);

        // Which model produced the image is a per-store fact, read from the store that owns the row.
        Assert.Contains("GetSourceModelIdAsync", SceneAdapterSource, StringComparison.Ordinal);
        Assert.Contains("record.RequestedModelId", SceneAdapterSource, StringComparison.Ordinal);
        Assert.Contains("GetSourceModelIdAsync", AssetAdapterSource, StringComparison.Ordinal);
        // The asset store records only an identifier+provider snapshot and usually holds uploaded photos, so it says
        // "no producer" rather than guessing one from a string.
        Assert.Contains("Task.FromResult<string?>(null)", AssetAdapterSource, StringComparison.Ordinal);
    }

    [Fact]
    public void UnregisteredSubjectKind_FailsFast()
    {
        var resolver = new ImageEditWorkspaceServiceResolver([], []);

        var error = Assert.Throws<InvalidOperationException>(
            () => resolver.Resolve(ImageEditSubjectKind.AssetImage));

        Assert.Contains("AssetImage", error.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Crop is an operation of the same workspace, not a separate screen: every edit surface must keep
    /// offering it, with a preview the user can actually see (a full-frame window is still drawn).
    /// </summary>
    [Fact]
    public void CropIsAnOperationOfTheOneWorkspace_WithAVisiblePreview()
    {
        Assert.Contains("RunCropAsync", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("scene-crop-preview-window", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("scene-crop-preview-corner", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("CropAspectPresets", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("Measure head", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("CropRemovesNothing", WorkspaceSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// Push-in is a ONE-click crop + enhance in the crop tab: the operator sets a zoom factor and the point to
    /// zoom toward, and the workspace queues the deterministic crop, waits for it, and then runs the configured
    /// upscaler on the result. The next step continues from that result, so "closer and closer" is one click
    /// per frame instead of a manual crop/enhance/crop cycle.
    /// </summary>
    [Fact]
    public void PushIn_IsAOneClickCropPlusEnhance_InTheCropTab()
    {
        Assert.Contains("Push in + enhance", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("RunPushInAsync", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("WaitForOperationResultAsync", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("PushInZoomInput", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("PushInCenterXInput", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("PushInContinueUrl", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("OpenPushInTab", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("ImageCropMode.PushIn", WorkspaceSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// The asset adapter's first resolution of a result must respect the subject's candidate batch when it has
    /// one. Without it the resolver returned "the newest image derived from the subject image", and since the
    /// face-angle cards share the front container, each card adopted whatever the container produced last —
    /// left recording right's renders and vice versa (B-121 note 010). The tracked-result path is unaffected, so
    /// a run started in this session still reports its own image.
    /// </summary>
    [Fact]
    public void AssetResultResolution_MustStayInTheSubjectsCandidateBatch()
    {
        Assert.Contains("ResolveResultAsync", AssetAdapterSource, StringComparison.Ordinal);
        Assert.Contains("subject.CandidateBatchId", AssetAdapterSource, StringComparison.Ordinal);
        Assert.Contains("image.CandidateBatchId", AssetAdapterSource, StringComparison.Ordinal);

        // The scene adapter resolves by session instead — that one was already correct.
        Assert.Contains("image.EditSessionId, sessionId", SceneAdapterSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// Every derived image a surface produces must be stamped with THAT surface's batch — not with the batch of the
    /// image it happened to start from. The crop and the enhance were the two that inherited their source's batch,
    /// and on the face-angle cards the source is the previous view's image, so a profile's crop surfaced on the
    /// three-quarter card it was rotated from (operator report, 2026-11-11: "Profile Right Overwrites Profile Left
    /// and vice versa"). The edit, the crop and the enhance now all forward the subject's stamp.
    /// </summary>
    [Fact]
    public void EveryDerivedImage_JoinsTheSubjectsBatch_NotItsSourcesOwn()
    {
        Assert.Contains("CandidateBatchId = request.Subject.CandidateBatchId", AssetAdapterSource, StringComparison.Ordinal);

        // Crop and enhance took no batch at all before this: both must carry the subject's stamp now.
        Assert.Contains(
            "CandidateBatchId = subject.CandidateBatchId",
            MethodBlock(AssetAdapterSource, "RunCropAsync"),
            StringComparison.Ordinal);
        Assert.Contains(
            "CandidateBatchId = subject.CandidateBatchId",
            MethodBlock(AssetAdapterSource, "RunEnhanceAsync"),
            StringComparison.Ordinal);
    }

    /// <summary>
    /// A crop window is dragged in the frame the browser DRAWS. For a phone photo that is the EXIF-rotated
    /// frame, not the encoded one: the same percentages select a different region of the stored pixels. Both
    /// halves of the agreement are asserted here — the adapters hand the workspace the displayed size, and the
    /// engine auto-orients before cropping — because either half alone still cuts a window the operator never
    /// drew (reported 2026-11-11: "not cropping exactly what the user sets the size of the box to, it shifts to
    /// left").
    /// </summary>
    [Fact]
    public void CropGeometry_IsMeasuredInTheDisplayedFrame_NotTheStoredOne()
    {
        Assert.Contains("DisplayedImageSize.OfAsync", SceneAdapterSource, StringComparison.Ordinal);
        Assert.Contains("DisplayedImageSize.OfAsync", AssetAdapterSource, StringComparison.Ordinal);
        Assert.Contains("AutoOrient", CropEngineSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// A FAILED source description must not disable the editor forever. The workspace reported "work in flight" for
    /// as long as no description text arrived, so when the description job failed (2026-09-24: the provider served a
    /// different model id) every control stayed greyed out with nothing on screen, and the poll loop never stopped
    /// (debug/071). The description is context for the compiler, not a prerequisite for preparing an edit.
    /// </summary>
    [Fact]
    public void AFailedSourceDescription_IsReported_InsteadOfWaitingForever()
    {
        Assert.Contains("GetDescriptionOutcomeAsync(_session.Id)", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("The source description could not be produced", WorkspaceSource, StringComparison.Ordinal);

        // Both adapters answer it from the description job's deterministic row, never from a heuristic.
        Assert.Contains("GetDescriptionOutcomeAsync", AssetAdapterSource, StringComparison.Ordinal);
        Assert.Contains("BackgroundJobTypes.SceneAssetImageEditDescription", AssetAdapterSource, StringComparison.Ordinal);
        Assert.Contains("GetDescriptionOutcomeAsync", SceneAdapterSource, StringComparison.Ordinal);
        Assert.Contains("BackgroundJobTypes.SceneImageEditDescription", SceneAdapterSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// Scene LoRAs are picked in the ONE shared composer (this workspace renders no picker of its own) and carried by
    /// the workspace into the run, and BOTH stores forward the same selection onto the same queued payload. Before
    /// this, the request DTOs and the payload field existed but the workspace never supplied a selection and the run
    /// never read one, so an edit LoRA could not be applied at all while the catalog advertised it.
    /// </summary>
    [Fact]
    public void SceneLoras_ArePickedInTheSharedComposerAndForwardedByBothStores()
    {
        Assert.Contains("SceneLoras=\"_sceneLoras\"", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("SceneLorasChanged=\"OnSceneLorasChanged\"", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("SceneLoras: _sceneLoras.Count > 0 ? _sceneLoras : null", WorkspaceSource, StringComparison.Ordinal);

        // One picker, in the shared component: a second one here would be two controls over one value.
        Assert.DoesNotContain("<SceneLoraPicker", WorkspaceSource, StringComparison.Ordinal);

        Assert.Contains("SceneLoras = request.SceneLoras", SceneAdapterSource, StringComparison.Ordinal);
        Assert.Contains("SceneLoras = request.SceneLoras", AssetAdapterSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// The edit OPENS on the scene-LoRA stack the source image was made with — the same reason its references are
    /// seeded. Without this the picker opened empty and the edit ran with none, even though the operator had picked a
    /// stack on the surface that produced the image, so the render silently differed from what they saw.
    /// </summary>
    [Fact]
    public void TheSceneLoraStack_TheSourceImageWasMadeWith_SeedsTheEdit()
    {
        Assert.Contains("GetSourceSceneLorasAsync", SceneAdapterSource, StringComparison.Ordinal);
        Assert.Contains("GetSourceSceneLorasAsync", AssetAdapterSource, StringComparison.Ordinal);

        // Read through the ONE owner of an image's recorded inputs, not a second JSON reader.
        Assert.Contains("SceneImageRecordedInputs.Read(record.SettingsJson).SceneLoras", SceneAdapterSource, StringComparison.Ordinal);
        Assert.Contains("SceneImageRecordedInputs.Read(image.AssociationMetadataJson).SceneLoras", AssetAdapterSource, StringComparison.Ordinal);

        // And the workspace assigns it into its own selection, which is what the run carries.
        Assert.Contains("_sceneLoras = await _service.GetSourceSceneLorasAsync(Subject)", WorkspaceSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// The lineage is a property of the image, not of the visit that produced it: reopening the editor on an image
    /// that has no result yet used to hide the whole list, because it was nested inside the result block. The chain
    /// must render from its own condition, and the entry the editor is working on must say so.
    /// </summary>
    [Fact]
    public void TheLineage_ShowsOnOpenAndMarksTheImageTheEditorIsWorkingOn()
    {
        Assert.Contains("@if (_result is not null || _lineage.Count > 0)", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("@if (IsActiveLineageImage(image))", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("In editor", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("private bool IsActiveLineageImage(ImageEditLineageItem image)", WorkspaceSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// Every picture in the workspace opens the ONE shared inspector, so "view larger" means the same popup — and the
    /// same pan and zoom — as the review deck and the asset cards.
    /// </summary>
    [Fact]
    public void EveryPictureInTheWorkspace_OpensTheSharedInspector()
    {
        Assert.Contains("<ImageInspector Open=\"_inspectorOpen\"", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("Closed=\"CloseInspector\"", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("@onclick=\"OpenSourceInspector\"", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("@onclick=\"OpenResultInspector\"", WorkspaceSource, StringComparison.Ordinal);
        Assert.Contains("@onclick=\"() => OpenLineageInspector(image)\"", WorkspaceSource, StringComparison.Ordinal);
    }

    private static string Read(params string[] segments)
        => File.ReadAllText(Path.Combine([Root, "DreamGenClone.Web", .. segments]));

    /// <summary>One method's text: from its name to the next member, so an assertion cannot drift to its neighbour.</summary>
    private static string MethodBlock(string source, string name)
    {
        var start = source.IndexOf(name, StringComparison.Ordinal);
        Assert.True(start > 0, $"{name} was not found in the adapter source.");
        var next = source.IndexOf("\n    public ", start + name.Length, StringComparison.Ordinal);
        return next < 0 ? source[start..] : source[start..next];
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
