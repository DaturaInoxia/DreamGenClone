using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama;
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

    [Fact]
    public void EligibleNowEvaluatesPrivateRelocationWithSnapshotPlacementPolicy()
    {
        var baseSnapshot = PreviewFixtures.Snapshot();
        var relocating = DramaFixtures.MakeStorylet(
            "becky.slip-to-den",
            initiatorRole: "wife",
            intentionPredicate: "agent(wife).need.attention > 0",
            intentionStrength: "agent(wife).need.attention",
            interest: "25",
            tags: ["agenda:attention", "tendency:infidelity"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            relocation: StoryletRelocations.PrivateIfNeeded);
        var locations = new List<LocationDefinition>(baseSnapshot.Locations)
        {
            new(
                "den",
                "Den",
                null,
                80m,
                [DramaFixtures.LivingRoom],
                "His quiet room off the hall.",
                Surfaces: ["bed", "floor"],
                UndressLimit: "full",
                Facilities: ["lock"],
                Sound: "muffled",
                WalkIn: false,
                Opportunity: "long",
                OwnerRole: "other",
                EncounterRisk: 15m),
        };
        var snapshot = baseSnapshot with
        {
            Locations = locations,
            Setup = baseSnapshot.Setup with { Locations = locations },
            Storylets = [.. baseSnapshot.Storylets, relocating],
            Entries =
            [
                .. baseSnapshot.Entries,
                new DramaPreviewEntry(CatalogKinds.Storylet, relocating.Id, "Global", 1, "Becky slip to den", "{}"),
            ],
        };

        var result = new EligibleNowPreview().Run(snapshot);

        var candidate = Assert.Single(result.Candidates, row => row.StoryletId == relocating.Id);
        Assert.True(candidate.Eligible, string.Join(", ", candidate.Failed));
    }

    [Fact]
    public void EligibleNowRejectsMissingDirectorOrPlacementPolicy()
    {
        var snapshot = PreviewFixtures.Snapshot();

        var missingDirector = Assert.Throws<DramaConfigurationException>(
            () => new EligibleNowPreview().Run(snapshot with { DirectorPolicy = null! }));
        Assert.Equal("DRAMA-CFG-002", missingDirector.Code);
        Assert.Contains("EngineSettings.director", missingDirector.Message, StringComparison.Ordinal);

        var missingPlacement = Assert.Throws<DramaConfigurationException>(
            () => new EligibleNowPreview().Run(snapshot with { PlacementPolicy = null! }));
        Assert.Equal("DRAMA-CFG-002", missingPlacement.Code);
        Assert.Contains("EngineSettings.placement", missingPlacement.Message, StringComparison.Ordinal);

        var missingFinish = Assert.Throws<DramaConfigurationException>(
            () => new EligibleNowPreview().Run(snapshot with { FinishPolicy = null! }));
        Assert.Equal("DRAMA-CFG-002", missingFinish.Code);
        Assert.Contains("EngineSettings.finish", missingFinish.Message, StringComparison.Ordinal);

        var missingPostEncounter = Assert.Throws<DramaConfigurationException>(
            () => new EligibleNowPreview().Run(snapshot with { PostEncounterPolicy = null! }));
        Assert.Equal("DRAMA-CFG-002", missingPostEncounter.Code);
        Assert.Contains("EngineSettings.postEncounter", missingPostEncounter.Message, StringComparison.Ordinal);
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

    [Fact]
    public void SelectionSimulationRejectsMissingDirectorOrPlacementPolicy()
    {
        var snapshot = PreviewFixtures.Snapshot();
        var simulator = new SelectionSimulatorPreview(new EligibleNowPreview());

        var missingDirector = Assert.Throws<DramaConfigurationException>(
            () => simulator.Run(snapshot with { DirectorPolicy = null! }, draws: 1));
        Assert.Equal("DRAMA-CFG-002", missingDirector.Code);

        var missingPlacement = Assert.Throws<DramaConfigurationException>(
            () => simulator.Run(snapshot with { PlacementPolicy = null! }, draws: 1));
        Assert.Equal("DRAMA-CFG-002", missingPlacement.Code);

        var missingFinish = Assert.Throws<DramaConfigurationException>(
            () => simulator.Run(snapshot with { FinishPolicy = null! }, draws: 1));
        Assert.Equal("DRAMA-CFG-002", missingFinish.Code);

        var missingPostEncounter = Assert.Throws<DramaConfigurationException>(
            () => simulator.Run(snapshot with { PostEncounterPolicy = null! }, draws: 1));
        Assert.Equal("DRAMA-CFG-002", missingPostEncounter.Code);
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
    public void WhatIfRejectsMissingPinnedPolicyRatherThanSubstitutingOne()
    {
        var snapshot = PreviewFixtures.Snapshot();
        var edited = snapshot.Entries.Single(entry => entry.EntryId == PreviewFixtures.AttentionStorylet);

        var error = Assert.Throws<DramaConfigurationException>(() => new HeadlessWhatIfPreview().Run(
            snapshot with { EncounterPolicies = null! }, edited, runs: 1, maxSteps: 1));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("EncounterPolicy", error.Message);

        var missingDirector = Assert.Throws<DramaConfigurationException>(() => new HeadlessWhatIfPreview().Run(
            snapshot with { DirectorPolicy = null! }, edited, runs: 1, maxSteps: 1));
        Assert.Equal("DRAMA-CFG-002", missingDirector.Code);
        Assert.Contains("EngineSettings.director", missingDirector.Message, StringComparison.Ordinal);

        var missingPlacement = Assert.Throws<DramaConfigurationException>(() => new HeadlessWhatIfPreview().Run(
            snapshot with { PlacementPolicy = null! }, edited, runs: 1, maxSteps: 1));
        Assert.Equal("DRAMA-CFG-002", missingPlacement.Code);
        Assert.Contains("EngineSettings.placement", missingPlacement.Message, StringComparison.Ordinal);

        var missingFinish = Assert.Throws<DramaConfigurationException>(() => new HeadlessWhatIfPreview().Run(
            snapshot with { FinishPolicy = null! }, edited, runs: 1, maxSteps: 1));
        Assert.Equal("DRAMA-CFG-002", missingFinish.Code);
        Assert.Contains("EngineSettings.finish", missingFinish.Message, StringComparison.Ordinal);

        var missingPostEncounter = Assert.Throws<DramaConfigurationException>(() => new HeadlessWhatIfPreview().Run(
            snapshot with { PostEncounterPolicy = null! }, edited, runs: 1, maxSteps: 1));
        Assert.Equal("DRAMA-CFG-002", missingPostEncounter.Code);
        Assert.Contains("EngineSettings.postEncounter", missingPostEncounter.Message, StringComparison.Ordinal);

        var missingPrivateTarget = Assert.Throws<DramaConfigurationException>(() => new HeadlessWhatIfPreview().Run(
            snapshot with { PrivateTarget = null! }, edited, runs: 1, maxSteps: 1));
        Assert.Equal("DRAMA-CFG-002", missingPrivateTarget.Code);
        Assert.Contains("EngineSettings.privateTarget", missingPrivateTarget.Message, StringComparison.Ordinal);
    }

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
