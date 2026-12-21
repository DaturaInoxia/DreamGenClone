using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.RolePlay;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Editing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DreamGenClone.Tests.RolePlay;

public sealed class CharacterIdentityBuildServiceTests
{
    [Fact]
    public async Task CreateBuild_CreatesSevenSteps_AllNotStarted()
    {
        var (service, _, dbPath) = CreateService();
        try
        {
            var build = await service.CreateBuildAsync("char-1", null, CharacterIdentityTargetKind.Face);
            var steps = await service.ListStepsAsync(build.Id);

            Assert.Equal(7, steps.Count);
            Assert.All(steps, s => Assert.Equal(CharacterIdentityBuildStepStatus.NotStarted, s.Status));
            Assert.Equal(CharacterIdentityBuildStep.Front, build.CurrentStep);
            Assert.Equal(CharacterIdentityBuildStatus.InProgress, build.Status);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task CompleteStep_AdvancesThroughOrder_AndCompletes()
    {
        var (service, _, dbPath) = CreateService();
        try
        {
            var build = await service.CreateBuildAsync("char-1", null, CharacterIdentityTargetKind.Face);

            build = await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Front, null, "front-1");
            Assert.Equal(CharacterIdentityBuildStep.Validate, build.CurrentStep);

            build = await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Validate, "front-1", "validated-1");
            Assert.Equal(CharacterIdentityBuildStep.GarmentRemoval, build.CurrentStep);

            await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.GarmentRemoval, "validated-1", "de-clothed-1");
            await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Crop, "de-clothed-1", "cropped-1");
            await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Enhance, "cropped-1", "enhanced-1");
            await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Angles, "enhanced-1", "angles-1");
            build = await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Promote, "angles-1", "pack-1");

            Assert.Equal(CharacterIdentityBuildStatus.Complete, build.Status);

            var steps = await service.ListStepsAsync(build.Id);
            Assert.All(steps, s => Assert.Equal(CharacterIdentityBuildStepStatus.Complete, s.Status));
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task OutOfOrder_FailsFast()
    {
        var (service, _, dbPath) = CreateService();
        try
        {
            var build = await service.CreateBuildAsync("char-1", null, CharacterIdentityTargetKind.Face);

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Validate, "x", "y"));
            Assert.Contains("out of order", ex.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Front", ex.Message, StringComparison.Ordinal);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task Skip_IsRecorded_AndAdvances()
    {
        var (service, _, dbPath) = CreateService();
        try
        {
            var build = await service.CreateBuildAsync("char-1", null, CharacterIdentityTargetKind.Face);

            build = await service.SkipStepAsync(build.Id, CharacterIdentityBuildStep.Front);
            Assert.Equal(CharacterIdentityBuildStep.Validate, build.CurrentStep);

            var steps = await service.ListStepsAsync(build.Id);
            var front = steps.Single(s => s.Step == CharacterIdentityBuildStep.Front);
            Assert.Equal(CharacterIdentityBuildStepStatus.Skipped, front.Status);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task Resume_DoesNotRepeatCompletedSteps()
    {
        var (service, repo, dbPath) = CreateService();
        try
        {
            var build = await service.CreateBuildAsync("char-1", null, CharacterIdentityTargetKind.Face);
            await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Front, null, "front-1");
            await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Validate, "front-1", "validated-1");

            // Simulate a restart: reload from persistence.
            var reloaded = await service.GetBuildAsync(build.Id);
            Assert.NotNull(reloaded);
            Assert.Equal(CharacterIdentityBuildStep.GarmentRemoval, reloaded!.CurrentStep);

            var steps = await service.ListStepsAsync(build.Id);
            Assert.Equal(CharacterIdentityBuildStepStatus.Complete, steps.Single(s => s.Step == CharacterIdentityBuildStep.Front).Status);
            Assert.Equal(CharacterIdentityBuildStepStatus.Complete, steps.Single(s => s.Step == CharacterIdentityBuildStep.Validate).Status);
            Assert.Equal(CharacterIdentityBuildStepStatus.NotStarted, steps.Single(s => s.Step == CharacterIdentityBuildStep.GarmentRemoval).Status);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task ReRunStep_LeavesEarlierArtifactsUntouched()
    {
        var (service, _, dbPath) = CreateService();
        try
        {
            var build = await service.CreateBuildAsync("char-1", null, CharacterIdentityTargetKind.Face);
            await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Front, null, "front-1");
            await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Validate, "front-1", "validated-1");

            build = await service.ReRunStepAsync(build.Id, CharacterIdentityBuildStep.Validate);
            Assert.Equal(CharacterIdentityBuildStep.Validate, build.CurrentStep);

            var steps = await service.ListStepsAsync(build.Id);
            Assert.Equal(CharacterIdentityBuildStepStatus.Complete, steps.Single(s => s.Step == CharacterIdentityBuildStep.Front).Status);
            Assert.Equal("front-1", steps.Single(s => s.Step == CharacterIdentityBuildStep.Front).OutputArtifactId);

            var validate = steps.Single(s => s.Step == CharacterIdentityBuildStep.Validate);
            Assert.Equal(CharacterIdentityBuildStepStatus.NotStarted, validate.Status);
            Assert.Null(validate.OutputArtifactId);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task ReRunStep_ClearsTheManualOverrideRecordedOnTheResetStep()
    {
        var (service, repo, dbPath) = CreateService();
        try
        {
            var build = await service.CreateBuildAsync("char-1", null, CharacterIdentityTargetKind.Face);
            await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Front, null, "front-1");
            await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Validate, "front-1", "validated-1");

            var validate = (await repo.ListStepsAsync(build.Id))
                .Single(row => row.Step == CharacterIdentityBuildStep.Validate);
            validate.ManualOverrideApplied = true;
            validate.ManualOverrideReason = "Iris offset confirmed by eye.";
            validate.ManualOverrideAuthor = "ken";
            validate.ManualOverrideUtc = DateTime.UtcNow;
            await repo.UpsertStepAsync(validate);

            // Selecting a different front re-opens Front, which withdraws the artifact Validate was measured
            // against â€” the recorded decision goes with it, so the next candidate cannot inherit it.
            await service.ReRunStepAsync(build.Id, CharacterIdentityBuildStep.Front);

            var cleared = (await repo.ListStepsAsync(build.Id))
                .Single(row => row.Step == CharacterIdentityBuildStep.Validate);
            Assert.False(cleared.ManualOverrideApplied);
            Assert.Null(cleared.ManualOverrideReason);
            Assert.Null(cleared.ManualOverrideAuthor);
            Assert.Null(cleared.ManualOverrideUtc);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task MissingInputArtifact_FailsFast()
    {
        var (service, _, dbPath) = CreateService();
        try
        {
            var build = await service.CreateBuildAsync("char-1", null, CharacterIdentityTargetKind.Face);
            await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Front, null, "front-1");

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Validate, null, "validated-1"));
            Assert.Contains("input artifact", ex.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task FailStep_BlocksAdvance_UntilCompleted()
    {
        var (service, _, dbPath) = CreateService();
        try
        {
            var build = await service.CreateBuildAsync("char-1", null, CharacterIdentityTargetKind.Face);
            await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Front, null, "front-1");

            build = await service.FailStepAsync(build.Id, CharacterIdentityBuildStep.Validate, "no face mesh");
            Assert.Equal(CharacterIdentityBuildStep.Validate, build.CurrentStep);

            var steps = await service.ListStepsAsync(build.Id);
            var validate = steps.Single(s => s.Step == CharacterIdentityBuildStep.Validate);
            Assert.Equal(CharacterIdentityBuildStepStatus.Failed, validate.Status);
            Assert.Equal("no face mesh", validate.FailureReason);

            // The failed step can be completed (e.g. after a manual override) and the build advances.
            build = await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Validate, "front-1", "validated-1");
            Assert.Equal(CharacterIdentityBuildStep.GarmentRemoval, build.CurrentStep);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task SetCanonicalFront_RecordsTheStepsTheImageWentThrough_AndMovesToAngles()
    {
        var (service, _, assets, dbPath) = CreateServiceWithAssets();
        try
        {
            var build = await StartBuildWithFrontAsync(service, assets);

            // The chain the user actually produced: front candidate â†’ de-clothe â†’ crop â†’ enhance.
            AddImage(assets, "de-clothed", "front-candidate", MediaEditOperationKind.Edit);
            AddImage(assets, "cropped", "de-clothed", MediaEditOperationKind.Crop);
            AddImage(assets, "enhanced", "cropped", MediaEditOperationKind.Enhance);

            var updated = await service.SetCanonicalFrontAsync(build.Id, "enhanced");

            // The choice is recorded on the build...
            Assert.Equal("enhanced", updated.CanonicalFrontAssetId);

            // ...and the Front step is left exactly where the pipeline put it: the user approves a canonical
            // image long after Front completed, so nothing may be un-completed or re-opened.
            var steps = await service.ListStepsAsync(build.Id);
            var front = steps.Single(s => s.Step == CharacterIdentityBuildStep.Front);
            Assert.Equal(CharacterIdentityBuildStepStatus.Complete, front.Status);
            Assert.Equal("front-candidate", front.OutputArtifactId);

            // The three steps the approved image DID go through are complete, each naming its own artifact.
            var deClothe = steps.Single(s => s.Step == CharacterIdentityBuildStep.GarmentRemoval);
            Assert.Equal(CharacterIdentityBuildStepStatus.Complete, deClothe.Status);
            Assert.Equal("front-candidate", deClothe.InputArtifactId);
            Assert.Equal("de-clothed", deClothe.OutputArtifactId);

            var crop = steps.Single(s => s.Step == CharacterIdentityBuildStep.Crop);
            Assert.Equal(CharacterIdentityBuildStepStatus.Complete, crop.Status);
            Assert.Equal("de-clothed", crop.InputArtifactId);
            Assert.Equal("cropped", crop.OutputArtifactId);

            var enhance = steps.Single(s => s.Step == CharacterIdentityBuildStep.Enhance);
            Assert.Equal(CharacterIdentityBuildStepStatus.Complete, enhance.Status);
            Assert.Equal("cropped", enhance.InputArtifactId);
            Assert.Equal("enhanced", enhance.OutputArtifactId);

            Assert.Equal(CharacterIdentityBuildStep.Angles, updated.CurrentStep);

            // The image itself now says what was done to it (B-121 note 002).
            var pipeline = ParsePipeline(assets.PipelineSteps["enhanced"]);
            Assert.Equal("front-candidate", pipeline.FrontArtifactId);
            Assert.Equal(
                new[]
                {
                    (CharacterIdentityBuildStep.GarmentRemoval, CharacterIdentityBuildStepStatus.Complete, "de-clothed"),
                    (CharacterIdentityBuildStep.Crop, CharacterIdentityBuildStepStatus.Complete, "cropped"),
                    (CharacterIdentityBuildStep.Enhance, CharacterIdentityBuildStepStatus.Complete, "enhanced"),
                },
                pipeline.Steps.Select(s => (s.Step, s.Outcome, s.ArtifactId)).ToArray());
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task SetCanonicalFront_RecordsAnOperationTheImageNeverHadAsSkipped()
    {
        var (service, _, assets, dbPath) = CreateServiceWithAssets();
        try
        {
            var build = await StartBuildWithFrontAsync(service, assets);

            // A crop straight off the front candidate: no de-clothe, no enhance.
            AddImage(assets, "cropped", "front-candidate", MediaEditOperationKind.Crop);

            var updated = await service.SetCanonicalFrontAsync(build.Id, "cropped");

            var steps = await service.ListStepsAsync(build.Id);
            var deClothe = steps.Single(s => s.Step == CharacterIdentityBuildStep.GarmentRemoval);
            Assert.Equal(CharacterIdentityBuildStepStatus.Skipped, deClothe.Status);
            Assert.Null(deClothe.OutputArtifactId);

            var crop = steps.Single(s => s.Step == CharacterIdentityBuildStep.Crop);
            Assert.Equal(CharacterIdentityBuildStepStatus.Complete, crop.Status);
            Assert.Equal("front-candidate", crop.InputArtifactId);
            Assert.Equal("cropped", crop.OutputArtifactId);

            var enhance = steps.Single(s => s.Step == CharacterIdentityBuildStep.Enhance);
            Assert.Equal(CharacterIdentityBuildStepStatus.Skipped, enhance.Status);
            Assert.Null(enhance.OutputArtifactId);
            // A skipped step still names the image it would have transformed.
            Assert.Equal("cropped", enhance.InputArtifactId);

            Assert.Equal(CharacterIdentityBuildStep.Angles, updated.CurrentStep);

            var pipeline = ParsePipeline(assets.PipelineSteps["cropped"]);
            Assert.Equal(
                new[]
                {
                    CharacterIdentityBuildStepStatus.Skipped,
                    CharacterIdentityBuildStepStatus.Complete,
                    CharacterIdentityBuildStepStatus.Skipped,
                },
                pipeline.Steps.Select(s => s.Outcome).ToArray());
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task SetCanonicalFront_WithoutAnyEdit_RecordsTheThreeStepsAsSkipped_AndMovesToAngles()
    {
        var (service, _, assets, dbPath) = CreateServiceWithAssets();
        try
        {
            var build = await StartBuildWithFrontAsync(service, assets);

            // The front candidate itself is approved: de-clothe, crop and enhance were never run on it. This is
            // the path Panel B offers for an uploaded or already-clean front.
            var updated = await service.SetCanonicalFrontAsync(build.Id, "front-candidate");

            Assert.Equal("front-candidate", updated.CanonicalFrontAssetId);
            Assert.Equal(CharacterIdentityBuildStep.Angles, updated.CurrentStep);

            var steps = await service.ListStepsAsync(build.Id);
            foreach (var step in new[]
                     {
                         CharacterIdentityBuildStep.GarmentRemoval,
                         CharacterIdentityBuildStep.Crop,
                         CharacterIdentityBuildStep.Enhance,
                     })
            {
                var row = steps.Single(s => s.Step == step);
                Assert.Equal(CharacterIdentityBuildStepStatus.Skipped, row.Status);
                Assert.Null(row.OutputArtifactId);
                Assert.Equal("front-candidate", row.InputArtifactId);
            }

            // The image carries the record, so the UI can state what was (and was not) done to it.
            var pipeline = ParsePipeline(assets.PipelineSteps["front-candidate"]);
            Assert.Equal("front-candidate", pipeline.FrontArtifactId);
            Assert.All(pipeline.Steps, step => Assert.Equal(CharacterIdentityBuildStepStatus.Skipped, step.Outcome));
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task SetCanonicalFront_TakesTheOperationNearestTheApprovedImage()
    {
        var (service, _, assets, dbPath) = CreateServiceWithAssets();
        try
        {
            var build = await StartBuildWithFrontAsync(service, assets);

            // Cropping twice: the second crop is the one in the approved image's chain.
            AddImage(assets, "crop-a", "front-candidate", MediaEditOperationKind.Crop);
            AddImage(assets, "crop-b", "crop-a", MediaEditOperationKind.Crop);

            await service.SetCanonicalFrontAsync(build.Id, "crop-b");

            var crop = (await service.ListStepsAsync(build.Id))
                .Single(s => s.Step == CharacterIdentityBuildStep.Crop);
            Assert.Equal("crop-a", crop.InputArtifactId);
            Assert.Equal("crop-b", crop.OutputArtifactId);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    /// <summary>
    /// An image whose line of descent does not reach this build's Front artifact is still the operator's to choose:
    /// refusing it made the picker a dead end for any image whose edit source had been deleted (report, 2026-11-11).
    /// Nothing is invented either â€” the three pipeline steps claim nothing and the image records WHY.
    /// </summary>
    [Fact]
    public async Task SetCanonicalFront_AcceptsAnImageWhoseDescentCannotBeVerified_AndClaimsNoStep()
    {
        var (service, _, assets, dbPath) = CreateServiceWithAssets();
        try
        {
            var build = await StartBuildWithFrontAsync(service, assets);

            // A crop of some other candidate: its chain roots somewhere other than the Front step's output.
            assets.Images.Add(new SceneAssetImage
            {
                Id = "other-candidate",
                AssetId = "front-container",
                Kind = SceneAssetKind.PromptGenerated,
                Status = SceneAssetStatus.Complete,
                Sha256 = ShaOf("other-candidate")
            });
            AddImage(assets, "orphan", "other-candidate", MediaEditOperationKind.Crop);

            var updated = await service.SetCanonicalFrontAsync(build.Id, "orphan");

            Assert.Equal("orphan", updated.CanonicalFrontAssetId);

            var steps = await service.ListStepsAsync(build.Id);
            foreach (var step in new[]
                     {
                         CharacterIdentityBuildStep.GarmentRemoval,
                         CharacterIdentityBuildStep.Crop,
                         CharacterIdentityBuildStep.Enhance
                     })
            {
                var row = steps.Single(s => s.Step == step);
                Assert.Equal(CharacterIdentityBuildStepStatus.Skipped, row.Status);
                Assert.Null(row.OutputArtifactId);
            }

            // The image says why none of the three is claimed, so the panel never reads as "the operator skipped them".
            var pipeline = ParsePipeline(assets.PipelineSteps["orphan"]);
            Assert.Contains("not at the Front step's output", pipeline.LineageNote!, StringComparison.Ordinal);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task SetCanonicalFront_AcceptsAnImageWhoseProvenanceCannotBeRead()
    {
        var (service, _, assets, dbPath) = CreateServiceWithAssets();
        try
        {
            var build = await StartBuildWithFrontAsync(service, assets);
            assets.Images.Add(new SceneAssetImage
            {
                Id = "unknown-origin",
                AssetId = "front-container",
                Kind = SceneAssetKind.Edited,
                Status = SceneAssetStatus.Complete,
                SourceImageId = "front-candidate",
                Sha256 = "sha-unknown-origin"
            });

            var updated = await service.SetCanonicalFrontAsync(build.Id, "unknown-origin");

            Assert.Equal("unknown-origin", updated.CanonicalFrontAssetId);
            var pipeline = ParsePipeline(assets.PipelineSteps["unknown-origin"]);
            Assert.Contains("provenance", pipeline.LineageNote!, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task SetCanonicalFront_AcceptsAnImageWhoseRecordedSourceIsNotInTheFrontContainer()
    {
        var (service, _, assets, dbPath) = CreateServiceWithAssets();
        try
        {
            var build = await StartBuildWithFrontAsync(service, assets);
            AddImage(assets, "from-nowhere", null, MediaEditOperationKind.Crop, sourceSha256: "sha-of-a-file-nobody-has");

            var updated = await service.SetCanonicalFrontAsync(build.Id, "from-nowhere");

            Assert.Equal("from-nowhere", updated.CanonicalFrontAssetId);
            var pipeline = ParsePipeline(assets.PipelineSteps["from-nowhere"]);
            Assert.Contains("not an image of front asset", pipeline.LineageNote!, StringComparison.Ordinal);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task SetCanonicalFront_ChangingTheFront_ResetsTheAnglesAndTheLaterSteps()
    {
        var (service, _, assets, dbPath) = CreateServiceWithAssets();
        try
        {
            var build = await StartBuildWithFrontAsync(service, assets);
            AddImage(assets, "first", "front-candidate", MediaEditOperationKind.Enhance);
            build = await service.SetCanonicalFrontAsync(build.Id, "first");

            // A face view built from that front.
            await SeedAcceptedAngleAsync(dbPath, build.Id, CharacterIdentityAngleView.ProfileLeft);

            AddImage(assets, "second", "front-candidate", MediaEditOperationKind.Crop);
            build = await service.SetCanonicalFrontAsync(build.Id, "second");

            Assert.Equal("second", build.CanonicalFrontAssetId);
            // The angle described the OLD face; it cannot survive the switch.
            Assert.Empty(await ListAnglesAsync(dbPath, build.Id));
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    [Fact]
    public async Task ClearCanonicalFront_RemovesTheChoiceTheAnglesAndTheDerivedSteps()
    {
        var (service, _, assets, dbPath) = CreateServiceWithAssets();
        try
        {
            var build = await StartBuildWithFrontAsync(service, assets);
            AddImage(assets, "enhanced", "front-candidate", MediaEditOperationKind.Enhance);
            build = await service.SetCanonicalFrontAsync(build.Id, "enhanced");
            await SeedAcceptedAngleAsync(dbPath, build.Id, CharacterIdentityAngleView.ThreeQuarterLeft);

            var cleared = await service.ClearCanonicalFrontAsync(build.Id);

            Assert.True(string.IsNullOrWhiteSpace(cleared.CanonicalFrontAssetId));
            Assert.Equal(CharacterIdentityBuildStep.GarmentRemoval, cleared.CurrentStep);
            Assert.Empty(await ListAnglesAsync(dbPath, build.Id));

            var steps = await service.ListStepsAsync(build.Id);
            foreach (var step in new[]
                     {
                         CharacterIdentityBuildStep.GarmentRemoval,
                         CharacterIdentityBuildStep.Crop,
                         CharacterIdentityBuildStep.Enhance,
                         CharacterIdentityBuildStep.Angles,
                         CharacterIdentityBuildStep.Promote
                     })
            {
                var row = steps.Single(s => s.Step == step);
                Assert.Equal(CharacterIdentityBuildStepStatus.NotStarted, row.Status);
                Assert.Null(row.InputArtifactId);
                Assert.Null(row.OutputArtifactId);
            }

            // The candidate the build started from is untouched: undo the CHOICE, not the pipeline's first steps.
            var front = steps.Single(s => s.Step == CharacterIdentityBuildStep.Front);
            Assert.Equal(CharacterIdentityBuildStepStatus.Complete, front.Status);
            Assert.Equal("front-candidate", front.OutputArtifactId);
            var validate = steps.Single(s => s.Step == CharacterIdentityBuildStep.Validate);
            Assert.Equal(CharacterIdentityBuildStepStatus.Complete, validate.Status);

            // Clearing again is the state the caller asked for, not an error.
            var again = await service.ClearCanonicalFrontAsync(build.Id);
            Assert.True(string.IsNullOrWhiteSpace(again.CanonicalFrontAssetId));
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    /// <summary>Seeds one accepted angle row the way the angles service writes it, so the reset has something to delete.</summary>
    private static async Task SeedAcceptedAngleAsync(
        string dbPath, string buildId, CharacterIdentityAngleView view)
    {
        var options = Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False" });
        var repository = new CharacterIdentityBuildRepository(options);
        await repository.UpsertAngleAsync(new CharacterIdentityAngleRecord
        {
            BuildId = buildId,
            View = view,
            Status = CharacterIdentityAngleStatus.Accepted
        });
    }

    /// <summary>The build's angle records, read straight from the repository the service uses.</summary>
    private static async Task<IReadOnlyList<CharacterIdentityAngleRecord>> ListAnglesAsync(
        string dbPath, string buildId)
    {
        var options = Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False" });
        var repository = new CharacterIdentityBuildRepository(options);
        return await repository.ListAnglesAsync(buildId);
    }

    [Fact]
    public async Task SetCanonicalFront_RejectsAnImageFromAnotherAsset()
    {
        var (service, _, assets, dbPath) = CreateServiceWithAssets();
        try
        {
            var build = await service.CreateBuildAsync("char-1", null, CharacterIdentityTargetKind.Face);
            build = await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Front, null, "front-container");
            build = await service.SetFrontContainerAsync(build.Id, "front-container");

            assets.Images.Add(new SceneAssetImage
            {
                Id = "foreign-image",
                AssetId = "some-other-asset",
                Status = SceneAssetStatus.Complete,
            });

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.SetCanonicalFrontAsync(build.Id, "foreign-image"));
            Assert.Contains("does not belong", ex.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    /// <summary>
    /// B121-011a's exit criterion: a second target kind walks its own plan with no change to this machinery.
    /// The plan below is deliberately not the face pipeline â€” four steps, a different terminal step â€” and is
    /// written for a kind the app does not ship, because since B-122 Phase 0 the Body kind has a seeded plan
    /// of its own. The order, the step set and the end of the build can only have come from the plan.
    /// </summary>
    [Fact]
    public async Task SecondTargetKind_WalksItsOwnPlan_WithNoMachineryChange()
    {
        var (service, _, dbPath) = CreateService();
        try
        {
            var unshippedKind = (CharacterIdentityTargetKind)99;
            await SeedPlanAsync(
                dbPath,
                unshippedKind,
                (1, CharacterIdentityBuildStep.Front, CharacterIdentityBuildHandlers.Front),
                (2, CharacterIdentityBuildStep.Validate, CharacterIdentityBuildHandlers.ValidateEye),
                (3, CharacterIdentityBuildStep.GarmentRemoval, CharacterIdentityBuildHandlers.GarmentRemoval),
                (4, CharacterIdentityBuildStep.Promote, CharacterIdentityBuildHandlers.PromoteFacePack));

            var build = await service.CreateBuildAsync("char-1", null, unshippedKind);
            Assert.Equal(unshippedKind, build.TargetKind);
            Assert.Equal(CharacterIdentityBuildStep.Front, build.CurrentStep);

            var steps = await service.ListStepsAsync(build.Id);
            Assert.Equal(4, steps.Count);
            Assert.DoesNotContain(steps, step => step.Step == CharacterIdentityBuildStep.Crop);

            build = await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Front, null, "body-base");
            Assert.Equal(CharacterIdentityBuildStep.Validate, build.CurrentStep);

            build = await service.CompleteStepAsync(
                build.Id, CharacterIdentityBuildStep.Validate, "body-base", "body-validated");
            build = await service.SkipStepAsync(build.Id, CharacterIdentityBuildStep.GarmentRemoval);

            // The terminal step is the plan's last, not a hardcoded one.
            Assert.Equal(CharacterIdentityBuildStep.Promote, build.CurrentStep);
            build = await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Promote, "body-base", "pack-1");
            Assert.Equal(CharacterIdentityBuildStatus.Complete, build.Status);

            // A step this kind's plan does not contain fails fast, naming the kind.
            var error = await Assert.ThrowsAsync<InvalidOperationException>(
                () => service.ReRunStepAsync(build.Id, CharacterIdentityBuildStep.Crop));
            Assert.Contains("not part of the step plan", error.Message, StringComparison.Ordinal);
            Assert.Contains("99", error.Message, StringComparison.Ordinal);
        }
        finally
        {
            Cleanup(dbPath);
        }
    }

    /// <summary>Writes a target kind's plan rows, the way the schema seed writes the Face plan.</summary>
    private static async Task SeedPlanAsync(
        string dbPath,
        CharacterIdentityTargetKind kind,
        params (int Order, CharacterIdentityBuildStep Step, string HandlerKey)[] steps)
    {
        await using var connection = new SqliteConnection($"Data Source={dbPath};Pooling=False");
        await connection.OpenAsync();
        foreach (var (order, step, handlerKey) in steps)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT INTO CharacterIdentityStepPlans (Kind, Step, OrderIndex, HandlerKey, TemplateKey)
                VALUES ($kind, $step, $orderIndex, $handlerKey, NULL);
                """;
            command.Parameters.AddWithValue("$kind", (int)kind);
            command.Parameters.AddWithValue("$step", (int)step);
            command.Parameters.AddWithValue("$orderIndex", order);
            command.Parameters.AddWithValue("$handlerKey", handlerKey);
            await command.ExecuteNonQueryAsync();
        }
    }

    /// <summary>
    /// A build whose Front step is complete and whose front container is set â€” the state the user is in
    /// when they approve a canonical front in Panel B. The container holds the candidate the Front step
    /// chose, which is where the derived chain has to end.
    /// </summary>
    private static async Task<CharacterIdentityBuild> StartBuildWithFrontAsync(
        CharacterIdentityBuildService service, StubSceneAssetService assets)
    {
        assets.Images.Add(new SceneAssetImage
        {
            Id = "front-candidate",
            AssetId = "front-container",
            Kind = SceneAssetKind.PromptGenerated,
            Status = SceneAssetStatus.Complete,
            Sha256 = ShaOf("front-candidate")
        });

        var build = await service.CreateBuildAsync("char-1", null, CharacterIdentityTargetKind.Face);
        build = await service.CompleteStepAsync(build.Id, CharacterIdentityBuildStep.Front, null, "front-candidate");
        build = await service.CompleteStepAsync(
            build.Id, CharacterIdentityBuildStep.Validate, "front-candidate", "front-candidate");
        return await service.SetFrontContainerAsync(build.Id, "front-container");
    }

    private static SceneAssetImage AddImage(
        StubSceneAssetService assets, string id, string? sourceImageId, MediaEditOperationKind kind)
        => AddImage(assets, id, sourceImageId, kind, sourceSha256: ShaOf(sourceImageId));

    private static SceneAssetImage AddImage(
        StubSceneAssetService assets, string id, string? sourceImageId, MediaEditOperationKind kind, string? sourceSha256)
        => AddImage(assets, id, sourceImageId, MediaEditProvenance.OperationValue(kind), sourceSha256);

    /// <summary>
    /// Adds an image the way the pipeline creates one: it carries its own checksum, and its provenance
    /// records the operation and the checksum of the file it was produced from.
    /// </summary>
    private static SceneAssetImage AddImage(
        StubSceneAssetService assets, string id, string? sourceImageId, string? operationValue, string? sourceSha256)
    {
        var image = new SceneAssetImage
        {
            Id = id,
            AssetId = "front-container",
            Kind = SceneAssetKind.Edited,
            Status = SceneAssetStatus.Complete,
            SourceImageId = sourceImageId,
            Sha256 = ShaOf(id),
            SourceProvenanceJson = operationValue is null || sourceSha256 is null
                ? null
                : $"{{\"operation\":\"{operationValue}\",\"{MediaEditProvenance.SourceShaKey}\":\"{sourceSha256}\"}}"
        };
        assets.Images.Add(image);
        return image;
    }

    private static string ShaOf(string? imageId) => $"sha-{imageId}";

    private static SceneAssetImagePipeline ParsePipeline(string? json)
    {
        Assert.False(string.IsNullOrWhiteSpace(json), "the approved image must carry its pipeline record");
        return JsonSerializer.Deserialize<SceneAssetImagePipeline>(
            json!,
            new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } })!;
    }

    private static (CharacterIdentityBuildService service, CharacterIdentityBuildRepository repo, string dbPath) CreateService()
    {
        var (service, repo, _, dbPath) = CreateServiceWithAssets();
        return (service, repo, dbPath);
    }

    private static (CharacterIdentityBuildService service, CharacterIdentityBuildRepository repo, StubSceneAssetService assets, string dbPath) CreateServiceWithAssets()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"identity-build-{Guid.NewGuid():N}.db");
        var options = Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath};Pooling=False" });
        var repo = new CharacterIdentityBuildRepository(options);
        repo.EnsureSchemaAsync().GetAwaiter().GetResult();
        var assets = new StubSceneAssetService();
        var service = new CharacterIdentityBuildService(
            repo,
            assets,
            new CharacterIdentityStepPlanService(repo),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<CharacterIdentityBuildService>.Instance);
        return (service, repo, assets, dbPath);
    }

    /// <summary>
    /// Minimal scene-asset surface: only the image lookup is implemented, because the canonical-front
    /// choice is the only build-service path that reads the asset library. Any other member is a bug
    /// in the test, so it throws rather than silently returning empty data.
    /// </summary>
    private sealed class StubSceneAssetService : ISceneAssetService
    {
        public List<SceneAssetImage> Images { get; } = [];

        /// <summary>The pipeline record written per image, so a test can read what the image now says.</summary>
        public Dictionary<string, string?> PipelineSteps { get; } = new(StringComparer.Ordinal);

        public Task<SceneAssetImage?> GetImageAsync(string imageId, CancellationToken cancellationToken = default)
            => Task.FromResult(Images.FirstOrDefault(i => i.Id == imageId));

        public Task<IReadOnlyList<SceneAssetImage>> ListImagesAsync(string assetId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<SceneAssetImage>>(
                Images.Where(i => string.Equals(i.AssetId, assetId, StringComparison.Ordinal)).ToList());

        public Task SetImagePipelineStepsAsync(string imageId, string? pipelineStepsJson, CancellationToken cancellationToken = default)
        {
            PipelineSteps[imageId] = pipelineStepsJson;
            return Task.CompletedTask;
        }
        public Task<SceneAsset> CreateAssetAsync(string name, SceneAssetType type, string? characterProfileId = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneAssetImage> AddGeneratedImageAsync(string assetId, string prompt, string modelId, string imageSize, CancellationToken cancellationToken = default, IReadOnlyList<ReferenceApplicationSelection>? referenceApplications = null, string? candidateBatchId = null, SceneAssetImageGenerationOptions? options = null)
            => throw new NotSupportedException();

        public Task<SceneAssetImage> AddUploadedImageAsync(string assetId, string fileName, Stream content, CancellationToken cancellationToken = default, string? candidateBatchId = null)
            => throw new NotSupportedException();

        public Task<SceneAssetImage> AddDerivedImageAsync(string assetId, string sourceImageId, MediaEditOperationKind operation, string fileName, Stream content, CancellationToken cancellationToken = default, string? candidateBatchId = null)
            => throw new NotSupportedException();

        public Task<SceneAssetImage> EnqueueImageEditAsync(string assetId, string sourceImageId, string editPrompt, string modelId, CancellationToken cancellationToken = default, string? candidateBatchId = null, IReadOnlyList<ReferenceApplicationSelection>? referenceApplications = null)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<SceneAssetImage>> ListImagesByCandidateBatchAsync(string candidateBatchId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task SetImageCandidateDecisionAsync(string imageId, SceneAssetCandidateDecision decision, string? notes, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task SetImageValidationResultAsync(string imageId, string? validationResultJson, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task DeleteImageAsync(string imageId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneAssetImage> ApproveImageForProductionAsync(string imageId, string sourceProvenanceJson, SceneAssetConsentState consentState, SceneAssetLicenseState licenseState, string licenseLabel, SceneAssetApprovedUseScope approvedUseScope, string contentPolicyKey, string compatibilityMetadataJson, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<(SceneAsset Asset, SceneAssetImage Image, Stream Stream)> OpenImageForDownloadAsync(string imageId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneAsset> CreateFromPromptAsync(string name, string prompt, SceneAssetType type, string modelId, string imageSize, string? candidateBatchId = null, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneAsset> CreateFromUploadAsync(string name, SceneAssetType type, string fileName, Stream content, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneAsset> EnqueueEditAsync(string sourceAssetId, string name, string editPrompt, string modelId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task EnqueueProfilePackAsync(SceneAssetProfilePackJobPayload payload, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<SceneAsset>> ListAssetsAsync(CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneAsset?> GetAssetAsync(string assetId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<IReadOnlyList<SceneAsset>> ListAssetsByPackAsync(string identityPackId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneAsset> ApproveForProductionAsync(string assetId, string sourceProvenanceJson, SceneAssetConsentState consentState, SceneAssetLicenseState licenseState, string licenseLabel, SceneAssetApprovedUseScope approvedUseScope, string contentPolicyKey, string compatibilityMetadataJson, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<(SceneAsset Asset, Stream Stream)> OpenForDownloadAsync(string assetId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<SceneAsset> RenameAssetAsync(string assetId, string name, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task DeleteAssetAsync(string assetId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private static void Cleanup(string dbPath)
    {
        SqliteConnection.ClearAllPools();
        foreach (var suffix in new[] { "", "-wal", "-shm" })
        {
            var path = dbPath + suffix;
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
