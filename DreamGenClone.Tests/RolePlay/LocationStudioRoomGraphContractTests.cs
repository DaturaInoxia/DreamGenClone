using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// B-200 source-level contract for the Location Studio room-graph and encounter-risk sections: free text goes through
/// CommittedTextInput (no per-keystroke binding), the vocabulary options come from the shared RoomGraph lists (no
/// page-local copies), the page calls the new service methods, the risk hint uses the effective privacy at the
/// PrivateEnoughPrivacy edge, and the graph control is a single authored toggle with no per-part empty-list checkbox.
/// </summary>
public sealed class LocationStudioRoomGraphContractTests
{
    private static string Source()
        => File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Pages", "LocationStudio.razor"));

    [Fact]
    public void TheNewSectionsUseCommittedTextInputAndNeverBindFreeTextPerKeystroke()
    {
        var source = Source();

        // The new editor boxes are CommittedTextInput; no @bind:event="oninput" and no value+@oninput anywhere.
        Assert.Contains("Live=\"@_coverLabel\"", source, StringComparison.Ordinal);
        Assert.Contains("Live=\"@_graphVantageFacing\"", source, StringComparison.Ordinal);
        Assert.Contains("Live=\"@_sightlineReveals\"", source, StringComparison.Ordinal);
        Assert.Contains("Live=\"@_riskNote\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("@bind:event=\"oninput\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("value=\"@_coverId\" @oninput", source, StringComparison.Ordinal);
    }

    [Fact]
    public void TheVocabularySelectsComeFromTheSharedRoomGraphLists()
    {
        var source = Source();

        Assert.Contains("foreach (var value in RoomGraph.CoverHeights)", source, StringComparison.Ordinal);
        Assert.Contains("foreach (var value in RoomGraph.Opacities)", source, StringComparison.Ordinal);
        Assert.Contains("foreach (var value in RoomGraph.Fixities)", source, StringComparison.Ordinal);
        Assert.Contains("foreach (var value in RoomGraph.CoveredParts)", source, StringComparison.Ordinal);
        Assert.Contains("foreach (var value in RoomGraph.VantageHeights)", source, StringComparison.Ordinal);
        Assert.Contains("foreach (var value in RoomGraph.VantageRoles)", source, StringComparison.Ordinal);
        Assert.Contains("foreach (var value in RoomGraph.SightlineStates)", source, StringComparison.Ordinal);

        // No page-local vocabulary copies for the room graph.
        Assert.DoesNotContain("\"opaque\", \"translucent\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"seated\", \"standing\", \"kneeling\"", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ThePageCallsTheNewServiceMethods()
    {
        var source = Source();

        Assert.Contains("Assets.SetDramaRoomGraphAsync(_asset.Id, _coverZones, _graphVantages, _sightlines)", source, StringComparison.Ordinal);
        Assert.Contains("Assets.SetDramaRoomGraphAsync(_asset.Id, null, null, null)", source, StringComparison.Ordinal);
        Assert.Contains("Assets.SetEncounterRiskAsync(_asset.Id, _riskValue, _riskNote)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void TheRiskHintUsesTheEffectivePrivacyAtThePrivateEdge()
    {
        var source = Source();

        // The displayed value is the explicit column else the path-hint derivation the projection uses.
        Assert.Contains("DramaLocationsProjector.PrivacyFromPathHints(asset.PathHints)", source, StringComparison.Ordinal);
        Assert.Contains("_privacyDerived = asset.DramaPrivacy is null;", source, StringComparison.Ordinal);
        // The hint fires at the configured private edge, not a page-local number.
        Assert.Contains("_effectivePrivacy >= LocationMap.PrivateEnoughPrivacy", source, StringComparison.Ordinal);
        Assert.Contains("privacy ≥ 67", source, StringComparison.Ordinal);
    }

    [Fact]
    public void TheGraphControlIsASingleAuthoredToggleWithNoPerPartEmptyListCheckbox()
    {
        var source = Source();

        Assert.Contains("Author a room graph (cover zones, vantages, sightlines)", source, StringComparison.Ordinal);
        Assert.Contains("@bind=\"_roomGraphAuthored\"", source, StringComparison.Ordinal);
        // The removed first-draft control: a per-part "authors an empty list" checkbox would be a second source of truth.
        Assert.DoesNotContain("authors an empty list", source, StringComparison.Ordinal);
    }
}