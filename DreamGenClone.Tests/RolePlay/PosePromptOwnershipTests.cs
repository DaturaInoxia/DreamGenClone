using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// Who owns a pose's prompt: the pack that declared it, or the operator who rewrote it (2026-11-16).
///
/// A pack's wording is not stored as a separate copy — it is COMPOSED from stance, direction, camera and rating, so
/// "the prompt reverted to the original" always means a caller composed again for that row. The two callers that may
/// do so have to agree on which prompts are theirs to rewrite: an inline metadata edit keeps a composed prompt in step
/// with its fields, and the pose editor treats a stored prompt as the operator's only when it is NOT that composition.
///
/// They disagreed. The editor cleared its "hand written" flag on every adoption, so opening a pose whose prompt was
/// written on the card and then changing any metadata select recomposed the box, and Save stored the pack sentence over
/// the operator's text — while the row stayed marked operator-edited, so the backfill and a re-import could never
/// bring the wording back. The rule now lives in one place, and the editor is checked for asking it.
/// </summary>
public sealed class PosePromptOwnershipTests
{
    private static PoseMetadata Metadata(PoseContentRating rating) =>
        new(PoseStance.Standing, PoseFacingDirection.Front, PoseCameraAngle.EyeLevel, rating, Prompt: string.Empty);

    [Fact]
    public void ThePacksOwnWordingIsComposed()
    {
        Assert.True(PoseMetadataPrompt.IsComposedFor(
            Metadata(PoseContentRating.Nsfw), PoseMetadataPrompt.Compose(Metadata(PoseContentRating.Nsfw))));
    }

    [Fact]
    public void WordingNobodyComposedIsTheOperators()
    {
        // The exact state the editor used to mis-read: a prompt standing beside the same four fields it would have
        // been composed from, but written by hand.
        Assert.False(PoseMetadataPrompt.IsComposedFor(
            Metadata(PoseContentRating.Nsfw), "standing in a doorway, looking back over her shoulder"));
    }

    [Fact]
    public void WordingThatOnlyQuotesTheCompositionIsStillTheOperators()
    {
        // A sentence that begins with the pack's own framing is not the pack's sentence: equality is the whole test,
        // because anything looser would decide ownership by style and quietly overwrite the extra clauses.
        var composed = PoseMetadataPrompt.Compose(Metadata(PoseContentRating.Nsfw));

        Assert.False(PoseMetadataPrompt.IsComposedFor(Metadata(PoseContentRating.Nsfw), composed + " Shot on film."));
    }

    [Fact]
    public void AnUnratedPoseWithNoWordingIsComposed_SoAFieldChangeMayFillIt()
    {
        // An unrated pose composes nothing, so an empty box is exactly the composition: nobody has worded this pose
        // yet, and declaring its rating is what gives it a prompt.
        Assert.True(PoseMetadataPrompt.IsComposedFor(Metadata(PoseContentRating.Unrated), string.Empty));
        Assert.True(PoseMetadataPrompt.IsComposedFor(Metadata(PoseContentRating.Unrated), null));
    }

    [Fact]
    public void AClearedPromptBesideARatingIsNotComposed_SoAFieldChangeCannotResurrectIt()
    {
        // The operator emptied the box on a pose that HAS a rating: that is a declaration of "no wording", not a
        // prompt waiting to be composed, so changing a camera angle must not put a sentence back in it.
        Assert.False(PoseMetadataPrompt.IsComposedFor(Metadata(PoseContentRating.Nsfw), string.Empty));
        Assert.False(PoseMetadataPrompt.IsComposedFor(Metadata(PoseContentRating.Sfw), null));
    }

    [Fact]
    public void AnAdoptedPromptIsJudgedByTheSameRuleTheInlineEditUses()
    {
        // A source contract, because the panel's state is private and this repository has no component-test harness.
        // It fails on the defect: the adoption block hard-coded `_promptHandEdited = false;` and never asked the rule.
        const string adopts = "_metaPrompt = LoadedFrom.MetadataPrompt;";
        const string adoptionEnds = "// The residual is reported";

        var start = Panel.IndexOf(adopts, StringComparison.Ordinal);
        Assert.True(start >= 0, $"The pose editor no longer adopts the row's stored prompt ('{adopts}'). If that moved, "
            + "this contract has to move with it rather than be deleted.");

        var end = Panel.IndexOf(adoptionEnds, start, StringComparison.Ordinal);
        Assert.True(end > start, $"The adoption block of the pose editor cannot be found (no '{adoptionEnds}').");

        var adoption = Panel[start..end];

        Assert.Contains("PoseMetadataPrompt.IsComposedFor(", adoption, StringComparison.Ordinal);
        Assert.DoesNotContain("_promptHandEdited = false;", adoption, StringComparison.Ordinal);
    }

    private static string Panel => File.ReadAllText(Path.Combine(
        FindRepositoryRoot(), "DreamGenClone.Web", "Components", "Shared", "PoseAuthorPanel.razor"));

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "DreamGenClone.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("The repository root (holding DreamGenClone.sln) was not found.");
    }
}
