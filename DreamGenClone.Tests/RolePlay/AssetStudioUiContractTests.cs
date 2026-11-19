namespace DreamGenClone.Tests.RolePlay;

public sealed class AssetStudioUiContractTests
{
    private static readonly string Root = FindRepositoryRoot();
    private static readonly string ManagerSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Pages", "AssetStudio.razor"));
    private static readonly string DetailSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Pages", "AssetStudioView.razor"));
    private static readonly string CreateSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Pages", "AssetCreate.razor"));
    private static readonly string EditSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Pages", "AssetEdit.razor"));
    private static readonly string ReviewSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Pages", "AssetReview.razor"));
    private static readonly string EditComponentSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Editing", "ImageEditWorkspace.razor"));
    private static readonly string PromptCreatorSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Assets", "PromptAssetCreator.razor"));
    private static readonly string ApprovalFormSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Assets", "ProductionApprovalForm.razor"));
    private static readonly string ImageCardListSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Assets", "ImageCardList.razor"));
    [Fact]
    public void Manager_ListsAssetsAndLinksDedicatedManagementWorkflows()
    {
        Assert.Contains("Asset Manager", ManagerSource, StringComparison.Ordinal);
        Assert.Contains("BuildTreeAsync", ManagerSource, StringComparison.Ordinal);
        Assert.DoesNotContain("_filteredAssets", ManagerSource, StringComparison.Ordinal);
        Assert.DoesNotContain("table-responsive", ManagerSource, StringComparison.Ordinal);
        // The search box takes committed text (CommittedTextInput) instead of binding value + @oninput, which lost the
        // caret; what it is wired to is unchanged, so assert that.
        Assert.Contains("Live=\"@_assetSearch\"", ManagerSource, StringComparison.Ordinal);
        Assert.Contains("args => _assetSearch = args ?? string.Empty", ManagerSource, StringComparison.Ordinal);
        Assert.Contains("@bind=\"_assetTypeFilter\"", ManagerSource, StringComparison.Ordinal);
        Assert.Contains("@bind=\"_assetApprovalFilter\"", ManagerSource, StringComparison.Ordinal);
        Assert.Contains("@bind=\"_assetCharacterFilter\"", ManagerSource, StringComparison.Ordinal);
        Assert.DoesNotContain("CreateFromPromptAsync", ManagerSource, StringComparison.Ordinal);
        Assert.DoesNotContain("CreateFromUploadAsync", ManagerSource, StringComparison.Ordinal);
        Assert.DoesNotContain("EnqueueProfilePackAsync", ManagerSource, StringComparison.Ordinal);
        Assert.DoesNotContain("ApproveForProductionAsync", ManagerSource, StringComparison.Ordinal);
        Assert.DoesNotContain("InputFile", ManagerSource, StringComparison.Ordinal);
        Assert.Contains("href=\"/assets/create\"", ManagerSource, StringComparison.Ordinal);
        Assert.DoesNotContain("href=\"/characters/identity\"", ManagerSource, StringComparison.Ordinal);
        Assert.DoesNotContain("ReferenceBootstrapPanel", ManagerSource, StringComparison.Ordinal);
        Assert.DoesNotContain("AssetRunTray", ManagerSource, StringComparison.Ordinal);
        Assert.DoesNotContain("Character Versions", ManagerSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Operations_HaveDedicatedRoutesAndReusableComponents()
    {
        Assert.Contains("@page \"/assets/create\"", CreateSource, StringComparison.Ordinal);
        Assert.Contains("CreateAssetAsync(", CreateSource, StringComparison.Ordinal);
        Assert.Contains("_type!.Value", CreateSource, StringComparison.Ordinal);
        Assert.DoesNotContain("PromptAssetCreator", CreateSource, StringComparison.Ordinal);
        Assert.DoesNotContain("AssetUploadCreator", CreateSource, StringComparison.Ordinal);
        Assert.Contains("<PromptAssetCreator AssetId=\"@_asset.Id\"", DetailSource, StringComparison.Ordinal);
        Assert.Contains("<AssetUploadCreator AssetId=\"@_asset.Id\"", DetailSource, StringComparison.Ordinal);
        Assert.Contains("@page \"/assets/{AssetId}/images/{ImageId}/edit\"", EditSource, StringComparison.Ordinal);
        Assert.Contains("<ImageEditWorkspace Subject=\"_subject\"", EditSource, StringComparison.Ordinal);
        Assert.Contains("EditImageUrlFactory=\"EditImageUrl\"", EditSource, StringComparison.Ordinal);
        Assert.Contains("<EditIterateWorkbench", EditComponentSource, StringComparison.Ordinal);
        Assert.Contains("@page \"/assets/{AssetId}/images/{ImageId}/review\"", ReviewSource, StringComparison.Ordinal);
        Assert.Contains("<ProductionApprovalForm Image=\"_image\" AssetType=\"_asset.Type\" ApprovalChanged=\"ReloadAsync\" />", ReviewSource, StringComparison.Ordinal);
        // Naming is part of the workflow rather than a side feature: an image is named where it is LOOKED at (its own
        // card) and where it is ACCEPTED (this form), and the form has to know the container's type to require a name
        // for a location. The rule itself is read from the domain, so the form and the store cannot disagree. The
        // card's rename lives in the shared list component now.
        Assert.Contains("SetImageDisplayNameAsync", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("SceneAssetImageNaming.IsNameRequiredForApproval", ApprovalFormSource, StringComparison.Ordinal);
        // The card is the shared ImageCard, hosted by the shared list; the list supplies the route callbacks.
        Assert.Contains("EditRequested=\"() => NavigateTo(EditImageUrl(image))\"", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("ReviewRequested=\"() => NavigateTo(ReviewImageUrl(image))\"", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("/assets/{AssetId}/images/{image.Id}/edit?return=/asset-studio/{AssetId}", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("/assets/{AssetId}/images/{image.Id}/review", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("await InvokeAsync(async () =>", DetailSource, StringComparison.Ordinal);
        Assert.DoesNotContain("EnqueueEditAsync", DetailSource, StringComparison.Ordinal);
        Assert.DoesNotContain("ApproveForProductionAsync", DetailSource, StringComparison.Ordinal);
        Assert.Contains("Math.Clamp(_outputCount, 1, 8)", PromptCreatorSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// Every section on the asset-studio detail page is COLLAPSED by default (operator request 2026-11-17): the page
    /// opens as a list of section headers and the operator opens the one they came for. The sections are the native
    /// details/summary pattern the other pages use, and none of them carries an <c>open</c> attribute — the one thing
    /// that would silently un-collapse a section.
    /// </summary>
    [Fact]
    public void EverySection_CollapsesByDefault_WhenThePageOpens()
    {
        // The four sections, each a details/summary with its own header.
        Assert.Contains("<details class=\"card mb-3\">", DetailSource, StringComparison.Ordinal);
        Assert.Contains("<summary class=\"card-header py-2 fw-semibold\">This container</summary>", DetailSource, StringComparison.Ordinal);
        Assert.Contains("<summary class=\"card-header py-2 fw-semibold\">Generate or upload images</summary>", DetailSource, StringComparison.Ordinal);
        Assert.Contains("<summary class=\"fw-semibold\">Runs</summary>", DetailSource, StringComparison.Ordinal);
        Assert.Contains("<summary class=\"fw-semibold\">Images (@_images.Count)</summary>", DetailSource, StringComparison.Ordinal);

        // Collapsed by default: no section opens itself. The only way a details element starts open is an `open`
        // attribute, and the page must not carry one.
        Assert.DoesNotContain(" open>", DetailSource, StringComparison.Ordinal);
        Assert.DoesNotContain(" open=\"", DetailSource, StringComparison.Ordinal);
    }

    /// <summary>
    /// A model change WITHIN a family keeps the composition (reported live 2026-11-16: switching between two Qwen
    /// checkpoints emptied the references and the LoRAs). The guard is the family comparison in the creator's own
    /// model-change handler; the wipe may only run when the family actually changed, because a LoRA binds to a family
    /// and the slots' capability shape moves with it — while a same-family switch carries everything over, with the
    /// pickers and the render still dropping whatever the new checkpoint genuinely cannot express.
    /// </summary>
    [Fact]
    public void CompositionSurvivesAModelChangeWithinTheSameFamily()
    {
        // The handler compares the PREVIOUS family against the new one, returns before wiping on a match, and only
        // the family-change branch reaches the wipe — asserted by document order inside the handler itself.
        var handler = PromptCreatorSource.IndexOf(
            "private Task OnModelChanged(string? modelId)", StringComparison.Ordinal);
        var guard = PromptCreatorSource.IndexOf(
            "if (SelectedModelFamily() == previousFamily)", handler, StringComparison.Ordinal);
        var earlyReturn = PromptCreatorSource.IndexOf("return Task.CompletedTask;", guard, StringComparison.Ordinal);
        var wipe = PromptCreatorSource.IndexOf("_bindings = [];", guard, StringComparison.Ordinal);

        Assert.True(handler >= 0, "The creator's model-change handler must exist.");
        Assert.True(guard > handler, "The handler must compare the previous family against the new one.");
        Assert.True(earlyReturn > guard && earlyReturn < wipe,
            "A same-family change must return BEFORE the wipe, so the composition survives it.");
    }

    /// <summary>
    /// The delete guard refuses an approved image and tells the operator to stop using it first, so the action that
    /// clears that refusal has to be reachable from where the refusal is read: the review page (which is where an
    /// image gets approved in the first place) and the image's own card. The review page also has to re-read the
    /// image, or it keeps rendering "already Approved" over one that was just withdrawn.
    ///
    /// Reported live 2026-10-03: "i approved the wrong image and now want to delete it but it wont let me, how do i
    /// stop using it as referenced images."
    /// </summary>
    [Fact]
    public void AnApprovedImageCanBeTakenOutOfProduction_FromWhereItsDeletionIsRefused()
    {
        Assert.Contains("RevokeImageApprovalAsync", ApprovalFormSource, StringComparison.Ordinal);
        Assert.Contains("Stop using this image", ApprovalFormSource, StringComparison.Ordinal);
        // The card's revoke lives in the shared list component now, so the withdrawal is reachable from every list
        // that hosts it — the asset-studio detail page and the character Poses tab alike.
        Assert.Contains("RevokeImageApprovalAsync", ImageCardListSource, StringComparison.Ordinal);
        Assert.Contains("ApprovalChanged=\"ReloadAsync\"", ReviewSource, StringComparison.Ordinal);
        Assert.Contains("private async Task ReloadAsync()", ReviewSource, StringComparison.Ordinal);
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