namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// B-196 S2: the wardrobe authoring UI contract — the character Wardrobe tab manages this character's links and the
/// item's RP prose + garment hints, the asset inspector offers the same editors, and the lean-rules editor is its own
/// configuration page. Source-text assertions, the same contract style as <see cref="AssetStudioUiContractTests"/>.
/// </summary>
public sealed class WardrobeUiContractTests
{
    private static readonly string Root = FindRepositoryRoot();
    private static readonly string PanelSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Assets", "CharacterWardrobePanel.razor"));
    private static readonly string InspectorSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Pages", "AssetStudioView.razor"));
    private static readonly string LeanEditorSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Pages", "WardrobeLeanRules.razor"));
    private static readonly string NavSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Layout", "NavMenu.razor"));
    private static readonly string DramaSessionOptionsSource = File.ReadAllText(Path.Combine(
        Root, "DreamGenClone.Web", "Components", "Shared", "Drama", "DramaSessionOptions.razor"));

    /// <summary>
    /// D-135 (2026-12-03): the UI create path must pin the cast's wardrobe catalogue. Session
    /// <c>b94d09b1</c> was created through this component with no <c>wardrobe</c> on any cast member — the
    /// resolution lived only in the SessionHarness — so genesis recorded no outfit and the first eight steps ran
    /// with an empty clothing state. The catalogue is resolved BEFORE the location projection, exactly as the
    /// harness does it, and the projected setup is the one that carries it.
    /// </summary>
    [Fact]
    public void DramaSessionCreation_PinsTheWardrobeCatalogue()
    {
        Assert.Contains("@inject ICharacterWardrobeReadinessResolver WardrobeReadiness", DramaSessionOptionsSource, StringComparison.Ordinal);
        Assert.Contains("DramaWardrobeResolver.ResolveCatalogueAsync(", DramaSessionOptionsSource, StringComparison.Ordinal);
        Assert.Contains("withWardrobe, Assets, CancellationToken.None", DramaSessionOptionsSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Panel_ManagesLinksProseAndHints()
    {
        // The link service is the ONE owner→links path; the panel never resolves the template itself.
        Assert.Contains("@inject ICharacterWardrobeLinkService WardrobeLinks", PanelSource, StringComparison.Ordinal);
        Assert.Contains("LinkItemAsync", PanelSource, StringComparison.Ordinal);
        Assert.Contains("UnlinkItemAsync", PanelSource, StringComparison.Ordinal);
        Assert.Contains("SaveContextNoteAsync", PanelSource, StringComparison.Ordinal);
        Assert.Contains("OrderItemsForCharacter", PanelSource, StringComparison.Ordinal);

        // The item's RP prose and garment hints are authored on the tab through the narrow writer.
        Assert.Contains("SetItemAuthoringAsync", PanelSource, StringComparison.Ordinal);
        Assert.Contains("WardrobeGarmentHintCatalog.All", PanelSource, StringComparison.Ordinal);
        Assert.Contains("Garment details", PanelSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Inspector_OffersTheSameWardrobeEditors()
    {
        Assert.Contains("IsWardrobeAsset", InspectorSource, StringComparison.Ordinal);
        Assert.Contains("SetWardrobeAuthoringAsync", InspectorSource, StringComparison.Ordinal);
        Assert.Contains("WardrobeGarmentHintCatalog.All", InspectorSource, StringComparison.Ordinal);
        Assert.Contains("Save garment details", InspectorSource, StringComparison.Ordinal);
    }

    [Fact]
    public void LeanEditor_IsAConfigurationPageOverTheRules()
    {
        Assert.Contains("@page \"/wardrobe-lean-rules\"", LeanEditorSource, StringComparison.Ordinal);
        Assert.Contains("@inject IWardrobeLeanRuleService LeanRules", LeanEditorSource, StringComparison.Ordinal);
        // Role-scoped rules over canonical stats AND encounter dimensions, with a configurable threshold.
        Assert.Contains("AdaptiveStatCatalog.CanonicalStatNames", LeanEditorSource, StringComparison.Ordinal);
        Assert.Contains("BehavioralDimensionCatalog.AllDimensionNames", LeanEditorSource, StringComparison.Ordinal);
        Assert.Contains("WardrobeLeanComparison.AtOrBelow", LeanEditorSource, StringComparison.Ordinal);
        Assert.Contains("WardrobeLeanComparison.AtOrAbove", LeanEditorSource, StringComparison.Ordinal);
        Assert.Contains("WardrobeGarmentHintCatalog.All", LeanEditorSource, StringComparison.Ordinal);
    }

    [Fact]
    public void Nav_ListsTheLeanRulesEditor()
    {
        Assert.Contains("href=\"wardrobe-lean-rules\"", NavSource, StringComparison.Ordinal);
        Assert.Contains("Wardrobe lean rules", NavSource, StringComparison.Ordinal);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "DreamGenClone.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("Repository root not found.");
    }
}
