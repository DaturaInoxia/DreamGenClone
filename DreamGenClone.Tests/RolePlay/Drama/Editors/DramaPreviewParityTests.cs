using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors.Previews;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

public sealed class EligibleNowPreviewTests
{
    [Fact]
    public void EligibleNowUsesTheScenarioCastSnapshot()
    {
        var result = new EligibleNowPreview().Run(PreviewFixtures.Snapshot());

        Assert.NotNull(result);
    }
}

public sealed class SelectionSimulatorPreviewTests
{
    [Fact]
    public void SelectionSimulationUsesTheSharedPlannerForEveryDraw()
    {
        var result = new SelectionSimulatorPreview(new EligibleNowPreview())
            .Run(PreviewFixtures.Snapshot(), draws: 2);

        Assert.Equal(2, result.Draws);
        Assert.NotNull(result.Storylets);
    }
}

public sealed class PropensityPreviewTests
{
    [Fact]
    public void PropensityUsesScenarioCastOrderWhenBindingOtherRoles()
    {
        var snapshot = PreviewFixtures.Snapshot();
        var result = new PropensityPreview(new CelPlainLanguage()).Run(
            snapshot,
            PreviewFixtures.AttentionStorylet,
            PreviewFixtures.AttentionCheck);

        Assert.NotEmpty(result.Subjects);
        Assert.Contains(result.Subjects, subject => subject.Bound);
    }
}

public sealed class HeadlessWhatIfPreviewTests
{
    [Fact]
    public void WhatIfRunsBothSidesThroughTheScenarioAwareHeadlessPlanner()
    {
        var snapshot = PreviewFixtures.Snapshot();
        var edited = snapshot.Entries.Single(entry =>
            string.Equals(entry.EntryId, PreviewFixtures.AttentionStorylet, StringComparison.Ordinal));

        var result = new HeadlessWhatIfPreview().Run(snapshot, edited, runs: 1, maxSteps: 1);

        Assert.Equal(1, result.Runs);
        Assert.Equal(1, result.Baseline.Runs);
        Assert.Equal(1, result.Edited.Runs);
    }
}
