using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// The service is the one search path the UI and the picker share, so its filters and its refusals are pinned
/// here rather than left to the components.
/// </summary>
public sealed class PoseLibraryServiceTests
{
    [Fact]
    public async Task CreateLibrary_IsSearchableImmediately()
    {
        using var fixture = new PoseLibraryTestFixture();

        var library = await fixture.Service.CreateLibraryAsync("Handshakes", "Contact greetings");

        Assert.Equal("handshakes", library.Id);
        Assert.False(library.IsSystem);

        var libraries = await fixture.Service.ListLibrariesAsync();
        Assert.Contains(libraries, entry => entry.Id == "handshakes");

        await fixture.Repository.UpsertAsync(new PosePreset
        {
            Id = "handshake-1",
            Name = "Handshake",
            Category = "contact",
            LibraryId = library.Id,
            Keywords = "handshake grip",
            KeypointsJson = OpenPosePoseJson.Serialize(
                OpenPosePoseJson.Parse(OpenPosePoseJsonTests.PackDocument(), "search sample"))
        });

        var results = await fixture.Service.SearchAsync(new PoseLibraryQuery(LibraryId: library.Id));
        Assert.Single(results);
        Assert.Equal("Handshake", results[0].Name);

        var byKeyword = await fixture.Service.SearchAsync(new PoseLibraryQuery("grip"));
        Assert.Single(byKeyword);
    }

    [Fact]
    public async Task CreateLibrary_WithAnExistingName_IsRefusedInsteadOfReused()
    {
        using var fixture = new PoseLibraryTestFixture();
        await fixture.Service.CreateLibraryAsync("Handshakes", string.Empty);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.CreateLibraryAsync("handshakes", string.Empty));

        Assert.Contains("already exists", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateLibrary_WithNoName_IsRefused()
    {
        using var fixture = new PoseLibraryTestFixture();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.CreateLibraryAsync("   ", string.Empty));

        Assert.Contains("needs a name", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Search_ByKeyword_MatchesNameKeywordsAndCategory()
    {
        using var fixture = new PoseLibraryTestFixture();
        await fixture.ImportPoseAsync("kneeling", "NSFW_Kneeling/512768/NSFW_kneeling007.json", keywords: "crouch low");

        Assert.Single(await fixture.Service.SearchAsync(new PoseLibraryQuery("kneeling")));
        Assert.Single(await fixture.Service.SearchAsync(new PoseLibraryQuery("crouch")));
        Assert.Single(await fixture.Service.SearchAsync(new PoseLibraryQuery("007")));
        Assert.Empty(await fixture.Service.SearchAsync(new PoseLibraryQuery("standing")));
    }

    [Fact]
    public async Task Search_ByApproval_MatchesTheStoredFlag()
    {
        using var fixture = new PoseLibraryTestFixture();
        var first = await fixture.ImportPoseAsync(
            "kneeling", "NSFW_Kneeling/512768/NSFW_kneeling007.json", keywords: "crouch");
        var second = await fixture.ImportPoseAsync(
            "standing", "NSFW_standing/512768/NSFW_standing028.json", keywords: "upright");

        await fixture.Service.SetApprovedForUseAsync([first.Id], approved: true);

        var approved = await fixture.Service.SearchAsync(new PoseLibraryQuery(ApprovedForUse: true));
        Assert.Single(approved);
        Assert.Equal(first.Id, approved[0].Id);

        var unapproved = await fixture.Service.SearchAsync(new PoseLibraryQuery(ApprovedForUse: false));
        Assert.Single(unapproved);
        Assert.Equal(second.Id, unapproved[0].Id);

        // Null is "do not filter": both poses come back.
        Assert.Equal(2, (await fixture.Service.SearchAsync(new PoseLibraryQuery())).Count);
    }

    [Fact]
    public async Task ListCategories_ReportsWhatIsActuallyPresent()
    {
        using var fixture = new PoseLibraryTestFixture();
        await fixture.ImportPoseAsync("kneeling", "NSFW_Kneeling/512768/NSFW_kneeling007.json");
        await fixture.ImportPoseAsync("standing", "NSFW_standing/512768/NSFW_standing028.json");

        var categories = await fixture.Service.ListCategoriesAsync();

        Assert.Equal(new[] { "kneeling", "standing" }, categories.ToArray());
    }

    [Fact]
    public async Task ReadSkeleton_UnknownPreset_IsRefused()
    {
        using var fixture = new PoseLibraryTestFixture();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.ReadSkeletonAsync("no-such-preset"));

        Assert.Contains("no-such-preset", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadSkeleton_MissingFile_NamesThePresetAndTheFix()
    {
        using var fixture = new PoseLibraryTestFixture();
        await fixture.Repository.UpsertAsync(new PosePreset
        {
            Id = "ghost",
            Name = "Ghost pose",
            Category = "standing",
            LibraryId = PoseLibraryIds.Authored,
            KeypointsJson = "[]",
            SkeletonPngPath = "library/ghost.png"
        });

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.ReadSkeletonAsync("ghost"));

        Assert.Contains("Ghost pose", error.Message, StringComparison.Ordinal);
        Assert.Contains("missing", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadSkeleton_ReturnsTheRenderedBytes_AndSkeletonUrlPointsAtThem()
    {
        using var fixture = new PoseLibraryTestFixture();
        await fixture.ImportPoseAsync("standing", "NSFW_standing/512768/NSFW_standing028.json");
        var preset = (await fixture.Repository.ListAsync()).Single();

        var bytes = await fixture.Service.ReadSkeletonAsync(preset.Id);

        Assert.True(bytes.Length > 0);

        // One skeleton folder per pack, so two packs may each hold a same-named file without colliding.
        var url = fixture.Service.SkeletonUrl(preset);
        Assert.NotNull(url);
        Assert.StartsWith("/pose-library/library/openpose-nsfw/", url!, StringComparison.Ordinal);
        Assert.EndsWith(".png", url!, StringComparison.Ordinal);
    }

    [Fact]
    public void Slug_ProducesAStableId()
    {
        Assert.Equal("my-new-library", PoseLibraryService.Slug("  My New / Library  "));
    }

    [Fact]
    public async Task ApplyTag_AddsAndRemovesOnTheStoredRow()
    {
        using var fixture = new PoseLibraryTestFixture();
        var preset = await fixture.ImportPoseAsync(
            "kneeling", "NSFW_Kneeling/512768/NSFW_kneeling007.json", keywords: "crouch low");

        var added = await fixture.Service.ApplyTagAsync([preset.Id], addTag: "favourite", removeTag: null);
        Assert.Equal("crouch low favourite", added.Single().Keywords);

        // The row as stored, not the copy the caller held: the write went through the curation path.
        Assert.Equal("crouch low favourite", (await fixture.Repository.GetAsync(preset.Id))!.Keywords);

        // A tag already present is not added again.
        var again = await fixture.Service.ApplyTagAsync([preset.Id], addTag: "favourite", removeTag: null);
        Assert.Equal("crouch low favourite", again.Single().Keywords);

        var removed = await fixture.Service.ApplyTagAsync([preset.Id], addTag: null, removeTag: "crouch");
        Assert.Equal("low favourite", removed.Single().Keywords);
        Assert.Equal("low favourite", (await fixture.Repository.GetAsync(preset.Id))!.Keywords);
    }

    [Fact]
    public async Task ApplyTag_OverManyPoses_EditsEachRow()
    {
        using var fixture = new PoseLibraryTestFixture();
        var first = await fixture.ImportPoseAsync(
            "kneeling", "NSFW_Kneeling/512768/NSFW_kneeling007.json", keywords: "crouch");
        var second = await fixture.ImportPoseAsync(
            "standing", "NSFW_standing/512768/NSFW_standing028.json", keywords: "upright");

        var updated = await fixture.Service.ApplyTagAsync(
            [first.Id, second.Id], addTag: "favourite", removeTag: null);

        Assert.Equal(2, updated.Count);
        Assert.Equal("crouch favourite", updated[0].Keywords);
        Assert.Equal("upright favourite", updated[1].Keywords);
        Assert.Equal("crouch favourite", (await fixture.Repository.GetAsync(first.Id))!.Keywords);
        Assert.Equal("upright favourite", (await fixture.Repository.GetAsync(second.Id))!.Keywords);
    }

    [Fact]
    public async Task ApplyTag_RefusesBothOperationsAtOnce_AndAMissingPose()
    {
        using var fixture = new PoseLibraryTestFixture();
        var preset = await fixture.ImportPoseAsync(
            "kneeling", "NSFW_Kneeling/512768/NSFW_kneeling007.json", keywords: "crouch");

        var both = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.ApplyTagAsync([preset.Id], "favourite", "crouch"));
        Assert.Contains("never both", both.Message, StringComparison.Ordinal);

        var neither = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.ApplyTagAsync([preset.Id], "  ", null));
        Assert.Contains("needs the tag", neither.Message, StringComparison.Ordinal);

        var missing = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.ApplyTagAsync(["no-such-pose"], "favourite", null));
        Assert.Contains("no-such-pose", missing.Message, StringComparison.Ordinal);
        Assert.Contains("not in the library", missing.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ApplyTag_RefusesATagWithSpacesInside()
    {
        using var fixture = new PoseLibraryTestFixture();
        var preset = await fixture.ImportPoseAsync(
            "kneeling", "NSFW_Kneeling/512768/NSFW_kneeling007.json", keywords: "crouch");

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.ApplyTagAsync([preset.Id], "tall blonde", null));

        // The keywords are matched one word at a time, so a tag with a space inside would store as two words and
        // then never match the tag it was asked to remove. The refusal names the hyphenated form instead.
        Assert.Contains("one word", error.Message, StringComparison.Ordinal);
        Assert.Equal("crouch", (await fixture.Repository.GetAsync(preset.Id))!.Keywords);
    }

    [Fact]
    public async Task SetApprovedForUse_WritesOnlyTheFlag()
    {
        using var fixture = new PoseLibraryTestFixture();
        var preset = await fixture.ImportPoseAsync(
            "kneeling", "NSFW_Kneeling/512768/NSFW_kneeling007.json", keywords: "crouch low");

        var approved = await fixture.Service.SetApprovedForUseAsync([preset.Id], approved: true);
        Assert.True(approved.Single().ApprovedForUse);

        var stored = await fixture.Repository.GetAsync(preset.Id);
        Assert.True(stored!.ApprovedForUse);
        Assert.Equal("crouch low", stored.Keywords);

        var unapproved = await fixture.Service.SetApprovedForUseAsync([preset.Id], approved: false);
        Assert.False(unapproved.Single().ApprovedForUse);
        Assert.False((await fixture.Repository.GetAsync(preset.Id))!.ApprovedForUse);
    }

    [Fact]
    public async Task SetApprovedForUse_OverManyPoses_AndRefusesAMissingPose()
    {
        using var fixture = new PoseLibraryTestFixture();
        var first = await fixture.ImportPoseAsync(
            "kneeling", "NSFW_Kneeling/512768/NSFW_kneeling007.json", keywords: "crouch");
        var second = await fixture.ImportPoseAsync(
            "standing", "NSFW_standing/512768/NSFW_standing028.json", keywords: "upright");

        var approved = await fixture.Service.SetApprovedForUseAsync([first.Id, second.Id], approved: true);
        Assert.All(approved, pose => Assert.True(pose.ApprovedForUse));
        Assert.True((await fixture.Repository.GetAsync(first.Id))!.ApprovedForUse);
        Assert.True((await fixture.Repository.GetAsync(second.Id))!.ApprovedForUse);

        var missing = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.SetApprovedForUseAsync(["no-such-pose"], approved: true));
        Assert.Contains("not in the library", missing.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ListTags_ReturnsEveryTagInUse_DistinctAndSorted()
    {
        using var fixture = new PoseLibraryTestFixture();
        await fixture.ImportPoseAsync(
            "kneeling", "NSFW_Kneeling/512768/NSFW_kneeling007.json", keywords: "crouch low");
        await fixture.ImportPoseAsync(
            "standing", "NSFW_standing/512768/NSFW_standing028.json", keywords: "upright low");

        var tags = await fixture.Service.ListTagsAsync();

        // One entry per distinct word across the whole library, sorted for the picker, however many poses carry it.
        Assert.Equal(new[] { "crouch", "low", "upright" }, tags.ToArray());
    }

    [Fact]
    public async Task SetPoseMetadata_SetsDirectionAndCamera_RecomposesAComposedPrompt_AndMarksTheRowOperatorEdited()
    {
        using var fixture = new PoseLibraryTestFixture();
        var preset = await fixture.ImportPoseAsync(
            "kneeling", "NSFW_Kneeling/512768/NSFW_kneeling007.json", keywords: "crouch");

        // A row whose prompt IS the composed form of its fields — the state a pack-declared row is stored in.
        var stored = await fixture.Repository.GetAsync(preset.Id);
        stored!.Stance = PoseStance.Kneeling;
        stored.Direction = PoseFacingDirection.Front;
        stored.CameraAngle = PoseCameraAngle.EyeLevel;
        stored.ContentRating = PoseContentRating.Nsfw;
        stored.MetadataPrompt = PoseMetadataPrompt.Compose(new PoseMetadata(
            stored.Stance, stored.Direction, stored.CameraAngle, stored.ContentRating, string.Empty));
        await fixture.Repository.UpsertAsync(stored);

        var updated = await fixture.Service.SetPoseMetadataAsync(
            [preset.Id], null, PoseFacingDirection.ThreeQuarterLeft, PoseCameraAngle.FromAbove, null);

        var row = Assert.Single(updated);
        Assert.Equal(PoseFacingDirection.ThreeQuarterLeft, row.Direction);
        Assert.Equal(PoseCameraAngle.FromAbove, row.CameraAngle);
        Assert.True(row.MetadataOperatorEdited);

        // The prompt follows the fields it was composed from, so the wording on the card and the wording the test
        // render sends stay the same string.
        var expected = PoseMetadataPrompt.Compose(new PoseMetadata(
            PoseStance.Kneeling, PoseFacingDirection.ThreeQuarterLeft, PoseCameraAngle.FromAbove,
            PoseContentRating.Nsfw, string.Empty));
        Assert.Equal(expected, row.MetadataPrompt);
        Assert.Contains("three-quarter view", row.MetadataPrompt, StringComparison.Ordinal);
        Assert.Contains("viewed from above", row.MetadataPrompt, StringComparison.Ordinal);

        var reloaded = await fixture.Repository.GetAsync(preset.Id);
        Assert.Equal(expected, reloaded!.MetadataPrompt);
        Assert.True(reloaded.MetadataOperatorEdited);
    }

    [Fact]
    public async Task SetPoseMetadata_LeavesAHandWrittenPromptAndTheReviewFlagAlone()
    {
        using var fixture = new PoseLibraryTestFixture();
        var preset = await fixture.ImportPoseAsync(
            "kneeling", "NSFW_Kneeling/512768/NSFW_kneeling007.json", keywords: "crouch");

        var stored = await fixture.Repository.GetAsync(preset.Id);
        stored!.MetadataPrompt = "my own wording";
        stored.MetadataNeedsReview = true;
        stored.MetadataReviewNote = "the measurement disagrees";
        await fixture.Repository.UpdateMetadataAsync(stored);

        var updated = await fixture.Service.SetPoseMetadataAsync(
            [preset.Id], null, PoseFacingDirection.Back, null, null);

        // The operator's words are not the compose function's to overwrite, and the review flag is a measurement's
        // output about the WHOLE declaration — an inline edit answers one field of it, so it stays.
        var row = Assert.Single(updated);
        Assert.Equal("my own wording", row.MetadataPrompt);
        Assert.True(row.MetadataNeedsReview);
        Assert.Equal("the measurement disagrees", row.MetadataReviewNote);
        Assert.True(row.MetadataOperatorEdited);
    }

    [Fact]
    public async Task SetPoseMetadata_NoChange_WritesNothingAndLeavesTheRowUnclaimed()
    {
        using var fixture = new PoseLibraryTestFixture();
        var preset = await fixture.ImportPoseAsync(
            "kneeling", "NSFW_Kneeling/512768/NSFW_kneeling007.json", keywords: "crouch");

        var updated = await fixture.Service.SetPoseMetadataAsync(
            [preset.Id], null, (await fixture.Repository.GetAsync(preset.Id))!.Direction, null, null);

        // The row already held what was asked, so the edit did nothing — and must not have claimed it away from
        // the pack backfill by marking it operator-edited.
        Assert.False((Assert.Single(updated)).MetadataOperatorEdited);
        Assert.False((await fixture.Repository.GetAsync(preset.Id))!.MetadataOperatorEdited);
    }

    [Fact]
    public async Task SetPoseMetadata_RefusesNoChange_AndAMissingPose()
    {
        using var fixture = new PoseLibraryTestFixture();
        var preset = await fixture.ImportPoseAsync(
            "kneeling", "NSFW_Kneeling/512768/NSFW_kneeling007.json", keywords: "crouch");

        var nothing = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.SetPoseMetadataAsync([preset.Id], null, null, null, null));
        Assert.Contains("needs a stance, a direction, a camera angle, a rating or a face angle", nothing.Message, StringComparison.Ordinal);

        var missing = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.SetPoseMetadataAsync(["no-such-pose"], null, PoseFacingDirection.Front, null, null));
        Assert.Contains("no-such-pose", missing.Message, StringComparison.Ordinal);
        Assert.Contains("not in the library", missing.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SetPoseMetadata_SetsTheFaceAngle_AndLeavesThePromptAlone()
    {
        using var fixture = new PoseLibraryTestFixture();
        var preset = await fixture.ImportPoseAsync(
            "kneeling", "NSFW_Kneeling/512768/NSFW_kneeling007.json", keywords: "crouch");

        var stored = await fixture.Repository.GetAsync(preset.Id);
        stored!.Direction = PoseFacingDirection.Front;
        stored.ContentRating = PoseContentRating.Nsfw;
        stored.MetadataPrompt = PoseMetadataPrompt.Compose(new PoseMetadata(
            stored.Stance, stored.Direction, stored.CameraAngle, stored.ContentRating, string.Empty));
        await fixture.Repository.UpsertAsync(stored);
        var promptBefore = (await fixture.Repository.GetAsync(preset.Id))!.MetadataPrompt;

        var updated = await fixture.Service.SetPoseMetadataAsync(
            [preset.Id], null, null, null, null, PoseFaceAngle.ProfileLeft);

        var row = Assert.Single(updated);
        Assert.Equal(PoseFaceAngle.ProfileLeft, row.FaceAngle);
        Assert.True(row.MetadataOperatorEdited);

        // The face angle selects which face reference is sent; it is not a prompt clause, so even a COMPOSED
        // prompt is not rewritten by it — the skeleton already carries the head's own geometry.
        Assert.Equal(promptBefore, row.MetadataPrompt);
        Assert.Equal(PoseFaceAngle.ProfileLeft, (await fixture.Repository.GetAsync(preset.Id))!.FaceAngle);
    }

    [Fact]
    public async Task SetPosePrompt_WritesTheOperatorsWordsVerbatim_AndMarksTheRowOperatorEdited()
    {
        using var fixture = new PoseLibraryTestFixture();
        var preset = await fixture.ImportPoseAsync(
            "kneeling", "NSFW_Kneeling/512768/NSFW_kneeling007.json", keywords: "crouch");

        var updated = await fixture.Service.SetPosePromptAsync([preset.Id], "kneeling on a wooden floor");

        var row = Assert.Single(updated);
        Assert.Equal("kneeling on a wooden floor", row.MetadataPrompt);
        Assert.True(row.MetadataOperatorEdited);
        Assert.Equal("kneeling on a wooden floor", (await fixture.Repository.GetAsync(preset.Id))!.MetadataPrompt);
    }

    [Fact]
    public async Task SetPosePrompt_Unchanged_WritesNothingAndLeavesTheRowUnclaimed()
    {
        using var fixture = new PoseLibraryTestFixture();
        var preset = await fixture.ImportPoseAsync(
            "kneeling", "NSFW_Kneeling/512768/NSFW_kneeling007.json", keywords: "crouch");

        // The row's prompt as stored, re-sent unchanged — the state of a box that was focused and blurred without
        // a change. It must not mark the row, or the pack backfill would stop filling a pose nobody edited.
        var stored = (await fixture.Repository.GetAsync(preset.Id))!.MetadataPrompt;
        var updated = await fixture.Service.SetPosePromptAsync([preset.Id], stored);

        Assert.False((Assert.Single(updated)).MetadataOperatorEdited);
        Assert.False((await fixture.Repository.GetAsync(preset.Id))!.MetadataOperatorEdited);
    }

    [Fact]
    public async Task SetPosePrompt_OverManyPoses_AndRefusesAMissingPose()
    {
        using var fixture = new PoseLibraryTestFixture();
        var first = await fixture.ImportPoseAsync(
            "kneeling", "NSFW_Kneeling/512768/NSFW_kneeling007.json", keywords: "crouch");
        var second = await fixture.ImportPoseAsync(
            "standing", "NSFW_standing/512768/NSFW_standing028.json", keywords: "upright");

        var updated = await fixture.Service.SetPosePromptAsync(
            [first.Id, second.Id], "the same wording for both");

        Assert.All(updated, pose => Assert.Equal("the same wording for both", pose.MetadataPrompt));
        Assert.Equal("the same wording for both", (await fixture.Repository.GetAsync(first.Id))!.MetadataPrompt);
        Assert.Equal("the same wording for both", (await fixture.Repository.GetAsync(second.Id))!.MetadataPrompt);

        var missing = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.SetPosePromptAsync(["no-such-pose"], "wording"));
        Assert.Contains("not in the library", missing.Message, StringComparison.Ordinal);
    }
}
