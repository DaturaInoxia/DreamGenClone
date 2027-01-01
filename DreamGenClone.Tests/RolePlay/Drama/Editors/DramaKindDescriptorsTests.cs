using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

/// <summary>
/// D-308 (2026-12-11): the VerifierPolicy editor must offer a policy field for EVERY verification class. The payload
/// validator requires a value for every class, so a policy saved through an editor that offered only eleven keys could
/// never be valid; the editor's field set is the class set.
/// </summary>
public sealed class DramaKindDescriptorsTests
{
    [Fact]
    public void TheVerifierPolicyFields_CoverEveryClass()
    {
        var descriptor = DramaKindDescriptors.Get(CatalogKinds.VerifierPolicy);

        var declared = descriptor.Sections
            .SelectMany(section => section.Fields)
            .Select(field => field.JsonPath)
            .Where(path => path.StartsWith("perClass.", StringComparison.Ordinal))
            .Select(path => path["perClass.".Length..])
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        var expected = Enum.GetValues<VerificationClass>()
            .Select(VerificationClasses.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        Assert.Equal(expected, declared);
    }

    [Fact]
    public void TheVerifierPolicyEditor_OffersTheProseFirstAdvisoryFlags()
    {
        // GROK-PROSE-FIRST (2026-12-28): the profile's behavior settings are persisted catalog data editable through
        // the guided editor, so the descriptor must expose both advisory flags with valid boolean examples.
        var descriptor = DramaKindDescriptors.Get(CatalogKinds.VerifierPolicy);
        var fields = descriptor.Sections
            .SelectMany(section => section.Fields)
            .ToDictionary(field => field.JsonPath, StringComparer.Ordinal);

        var replay = Assert.Contains("proseFirst.advisoryReplay", fields);
        Assert.Equal(DramaFieldEditor.Bool, replay.Editor);
        Assert.True(bool.TryParse(replay.Example, out _));

        var recap = Assert.Contains("proseFirst.advisoryRecap", fields);
        Assert.Equal(DramaFieldEditor.Bool, recap.Editor);
        Assert.True(bool.TryParse(recap.Example, out _));

        var narration = Assert.Contains("proseFirst.narration.allowParticipantInteriority", fields);
        Assert.Equal(DramaFieldEditor.Bool, narration.Editor);
        Assert.True(bool.TryParse(narration.Example, out _));
    }

    [Fact]
    public void EngineSettingsDescriptor_ExposesPhase3PolicyJsonFields_WithValidExamples()
    {
        var descriptor = DramaKindDescriptors.Get(CatalogKinds.EngineSettings);
        var fields = descriptor.Sections.SelectMany(section => section.Fields).ToDictionary(f => f.JsonPath, StringComparer.Ordinal);

        var advanceResponse = Assert.Contains("advanceResponse", fields);
        Assert.Equal(DramaFieldEditor.Json, advanceResponse.Editor);
        Assert.True(advanceResponse.Required);
        Assert.Contains("nonActBand", advanceResponse.Help, StringComparison.Ordinal);
        var advanceExample = JsonSerializer.Deserialize<AdvanceResponseSettings>(advanceResponse.Example, DramaJson.Options);
        Assert.NotNull(advanceExample);
        Assert.Equal(1, advanceExample!.RequireNonActBand());

        var director = Assert.Contains("director", fields);
        Assert.Equal(DramaFieldEditor.Json, director.Editor);
        Assert.True(director.Required);
        Assert.Contains("maxOpenActContinuationBeats", director.Help, StringComparison.Ordinal);
        Assert.Contains("recentActFamilyWindow", director.Help, StringComparison.Ordinal);
        Assert.Contains("actBandFitSpread", director.Help, StringComparison.Ordinal);
        var directorExample = JsonSerializer.Deserialize<DirectorPolicySettings>(director.Example, DramaJson.Options);
        Assert.NotNull(directorExample);
        Assert.Equal(0, directorExample!.RequireMaxOpenActContinuationBeats());
        Assert.Equal(8, directorExample.RequireRecentActFamilyWindow());
        Assert.Equal(0.75m, directorExample.RequireRecentActFamilyPenalty());
        Assert.Equal(0.40m, directorExample.RequireRecentActFamilyPenaltyFloor());
        Assert.Equal(0.03m, directorExample.RequireActBandFitSpread());
        Assert.Equal(0.79m, directorExample.RequireActBandFitFloor());
        Assert.Equal(0.50m, directorExample.RequireRecentRouteOpenerDamping());
        Assert.Equal(70m, directorExample.RequireHesitantMaxWifeArousal());
        Assert.Equal(0.30m, directorExample.HusbandWatchingScale);
        Assert.Equal(0.25m, directorExample.HusbandFacilitateOpenScale);
        Assert.Equal(0.30m, directorExample.HusbandFacilitateCovertScale);
        Assert.Equal(0.25m, directorExample.HusbandParticipatingScale);
        Assert.Equal(0.20m, directorExample.HusbandCoupleScale);
        Assert.Equal(0.20m, directorExample.HusbandConfrontScale);
        Assert.Equal(1.0m, directorExample.HusbandMaxUtility);
        Assert.Contains("husbandWatchingScale", director.Help, StringComparison.Ordinal);

        var claimModes = Assert.Contains("claimModes", fields);
        Assert.Equal(DramaFieldEditor.Json, claimModes.Editor);
        Assert.True(claimModes.Required);
        Assert.NotNull(JsonSerializer.Deserialize<ClaimModeSettings>(claimModes.Example, DramaJson.Options));

        var displayRisk = Assert.Contains("displayRisk", fields);
        Assert.Equal(DramaFieldEditor.Json, displayRisk.Editor);
        Assert.True(displayRisk.Required);
        Assert.NotNull(JsonSerializer.Deserialize<DisplayRiskSettings>(displayRisk.Example, DramaJson.Options));

        var placement = Assert.Contains("placement", fields);
        Assert.Equal(DramaFieldEditor.Json, placement.Editor);
        Assert.True(placement.Required);
        Assert.NotNull(JsonSerializer.Deserialize<PlacementSettings>(placement.Example, DramaJson.Options));

        var privateTarget = Assert.Contains("privateTarget", fields);
        Assert.Equal(DramaFieldEditor.Json, privateTarget.Editor);
        Assert.True(privateTarget.Required);
        var privateTargetExample = JsonSerializer.Deserialize<PrivateTargetSettings>(privateTarget.Example, DramaJson.Options);
        Assert.NotNull(privateTargetExample);
        Assert.Equal(20, privateTargetExample!.MinWords);
        Assert.Equal(80, privateTargetExample.MaxWords);
        Assert.Equal(2, privateTargetExample.MaxSentences);

        foreach (var path in new[]
        {
            "finish.intenseWifeHeatThreshold",
            "finish.refractoryBase",
            "finish.refractoryRecoverySlope",
            "finish.refractoryMinBeats",
            "finish.refractoryMaxBeats",
            "postEncounter.maxBeats",
            "postEncounter.worldBeatsBeforeRealization",
        })
        {
            var field = Assert.Contains(path, fields);
            Assert.Equal(DramaFieldEditor.Number, field.Editor);
            Assert.True(field.Required);
        }
    }

    [Fact]
    public void EngineSettingsDescriptor_ExposesTheSharedHusbandResponsePolicy()
    {
        var descriptor = DramaKindDescriptors.Get(CatalogKinds.EngineSettings);
        var fields = descriptor.Sections
            .SelectMany(section => section.Fields)
            .ToDictionary(field => field.JsonPath, StringComparer.Ordinal);

        foreach (var path in new[]
        {
            "husbandResponse.confrontJealousy",
            "husbandResponse.confrontTension",
            "husbandResponse.confrontDiscretion",
            "husbandResponse.giveSpaceCompersionFloor",
            "husbandResponse.giveSpaceVoyeurismCeiling",
            "husbandResponse.joinCompersion",
            "husbandResponse.joinAssertiveness",
            "husbandResponse.watchVoyeurism",
            "husbandResponse.watchRiskTolerance",
        })
        {
            var field = Assert.Contains(path, fields);
            Assert.Equal(DramaFieldEditor.Number, field.Editor);
            Assert.True(field.Required);
            Assert.True(decimal.TryParse(field.Example, out _));
        }
    }
}
