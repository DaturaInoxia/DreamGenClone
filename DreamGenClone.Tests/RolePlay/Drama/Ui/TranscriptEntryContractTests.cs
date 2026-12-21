using DreamGenClone.Components.Shared;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Ui;

/// <summary>
/// T-S2-57 markup contract. The project has no bUnit harness, so the extraction is pinned in source: the shared
/// <c>TranscriptEntryView</c> owns the same <c>rw-interaction-text</c> wrapper the legacy workspace inlined, a single
/// <see cref="TranscriptSegmentStyle.Normal"/> segment renders as bare text exactly as the legacy
/// <c>@interaction.Content</c> did, and the legacy workspace now calls the component instead of inlining the block.
/// </summary>
public sealed class TranscriptEntryContractTests
{
    private static readonly string WebRoot = Path.Combine(TestRepositoryRoot.Find(), "DreamGenClone.Web");

    private static string ReadComponent()
        => File.ReadAllText(Path.Combine(WebRoot, "Components", "Shared", "TranscriptEntryView.razor"));

    private static string ReadLegacyWorkspace()
        => File.ReadAllText(Path.Combine(WebRoot, "Components", "Pages", "RolePlayWorkspace.razor"));

    [Fact]
    public void TranscriptEntryView_RendersTheLegacyBlockWrapper()
    {
        var source = ReadComponent();

        Assert.Contains("<div class=\"rw-interaction-text\">", source, StringComparison.Ordinal);
        Assert.Contains("@foreach (var segment in Entry.Segments)", source, StringComparison.Ordinal);
        Assert.Contains("@segment.Text", source, StringComparison.Ordinal);
    }

    [Fact]
    public void TranscriptEntryView_RendersANormalSegmentAsBareText()
    {
        var source = ReadComponent();

        var normalStart = source.IndexOf(
            "if (segment.Style == TranscriptSegmentStyle.Normal)", StringComparison.Ordinal);
        var covertStart = source.IndexOf(
            "else if (segment.Style == TranscriptSegmentStyle.Covert)", StringComparison.Ordinal);
        Assert.True(normalStart >= 0, "TranscriptEntryView must branch on the segment style.");
        Assert.True(covertStart > normalStart, "The Normal branch must precede the Covert branch.");

        var normalBranch = source[normalStart..covertStart];
        Assert.Contains("@segment.Text", normalBranch, StringComparison.Ordinal);
        // No element or decoration around the text: the legacy rw-interaction-text block rendered @interaction.Content
        // directly, so a Normal segment must render exactly that.
        Assert.DoesNotContain("<", normalBranch, StringComparison.Ordinal);
        Assert.DoesNotContain("class=", normalBranch, StringComparison.Ordinal);
    }

    [Fact]
    public void TranscriptEntryView_MarksCovertAndPrivateSegments()
    {
        var source = ReadComponent();

        Assert.Contains("rw-transcript-covert", source, StringComparison.Ordinal);
        Assert.Contains("rw-transcript-private", source, StringComparison.Ordinal);
        Assert.Contains("segment.Style == TranscriptSegmentStyle.Covert", source, StringComparison.Ordinal);
        Assert.Contains("segment.Style == TranscriptSegmentStyle.Private", source, StringComparison.Ordinal);
    }

    [Fact]
    public void TranscriptEntryView_PreservesTheLegacyPerEntryPresentation()
    {
        var source = ReadComponent();

        Assert.Contains("rw-generating-indicator", source, StringComparison.Ordinal);
        Assert.Contains("<CommittedTextInput", source, StringComparison.Ordinal);
        Assert.Contains("rw-error-inline", source, StringComparison.Ordinal);
        Assert.Contains("public TranscriptEntry Entry", source, StringComparison.Ordinal);
    }

    [Fact]
    public void RolePlayWorkspace_UsesTheSharedEntryViewForTheTextBody()
    {
        var source = ReadLegacyWorkspace();

        Assert.Contains("<TranscriptEntryView Entry=", source, StringComparison.Ordinal);
        Assert.Contains("IsGenerating=\"@_generatingIds.Contains(interactionId)\"", source, StringComparison.Ordinal);
        Assert.Contains("EditText=\"@GetEditText(interactionId)\"", source, StringComparison.Ordinal);
        Assert.Contains("ErrorMessage=\"@GetRetryError(interactionId)\"", source, StringComparison.Ordinal);

        // The inlined text-body block is gone; the surrounding chrome (header, toolbar, alternatives, read cursor) is
        // deliberately still in the page.
        Assert.DoesNotContain("<div class=\"rw-interaction-text\">", source, StringComparison.Ordinal);
        Assert.Contains("rw-interaction-header", source, StringComparison.Ordinal);
        Assert.Contains("rw-interaction-toolbar", source, StringComparison.Ordinal);
        Assert.Contains("rw-read-cursor", source, StringComparison.Ordinal);
    }
}
