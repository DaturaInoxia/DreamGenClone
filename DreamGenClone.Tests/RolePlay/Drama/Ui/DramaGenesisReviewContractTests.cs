using System.Text.RegularExpressions;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;

namespace DreamGenClone.Tests.RolePlay.Drama.Ui;

/// <summary>
/// T-S2-56: the genesis review page. The project has no bUnit harness, so the page's rendered contract is pinned in
/// source: it resolves from <see cref="RolePlayRoutes.DramaGenesis"/>, accepts through
/// <see cref="DreamGenClone.Application.RolePlay.Drama.IDramaSessionService"/> and routes to the Drama workspace, the
/// accept button is disabled while any blocking diagnostic remains (warnings do not block), every review section can be
/// re-rolled on its own, and no raw catalog id is rendered.
/// </summary>
public sealed class DramaGenesisReviewContractTests
{
    private static readonly string PagePath = Path.Combine(
        TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Pages", "DramaGenesisReview.razor");

    /// <summary>Element text that is a catalog id property (an allowed attribute value is not text).</summary>
    private static readonly Regex RawIdText = new(
        @">\s*@[A-Za-z_][A-Za-z0-9_]*\.(EntryId|Id|PresetId|TendencyId|FactTypeId|RecognizerId|MilestoneId|BasinId|Key|Path)\s*<",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static string ReadPage() => File.ReadAllText(PagePath);

    private static string Markup()
    {
        var source = ReadPage();
        var codeStart = source.IndexOf("@code", StringComparison.Ordinal);
        Assert.True(codeStart > 0, "DramaGenesisReview must keep its logic in an @code block (razor style reference).");
        return source[..codeStart];
    }

    [Fact]
    public void DramaGenesisReview_IsTheGenesisRoute()
    {
        var source = ReadPage();

        Assert.Contains("@page \"/drama/session/{sessionId}/genesis\"", source, StringComparison.Ordinal);
        Assert.Contains("@page \"/drama/genesis/{sessionId}\"", source, StringComparison.Ordinal);
        Assert.Contains("@rendermode InteractiveServer", source, StringComparison.Ordinal);
        Assert.Equal("/drama/session/{sessionId}/genesis", RolePlayRoutes.DramaGenesis);
        Assert.Equal("/drama/session/session-9/genesis", RolePlayRoutes.GetDramaGenesis("session-9"));
    }

    [Fact]
    public void DramaGenesisReview_AcceptsThroughTheSessionServiceAndRoutesToTheWorkspace()
    {
        var source = ReadPage();

        Assert.Contains("@inject IDramaSessionService Drama", source, StringComparison.Ordinal);
        Assert.Contains("Drama.AcceptGenesisAsync(SessionId)", source, StringComparison.Ordinal);
        Assert.Contains("Drama.AutoAcceptGenesisAsync(SessionId)", source, StringComparison.Ordinal);
        Assert.Contains("Drama.EditGenesisDraftAsync(SessionId, _seed)", source, StringComparison.Ordinal);
        Assert.Contains("Drama.PinGenesisAsync(", source, StringComparison.Ordinal);
        Assert.Contains("Navigation.NavigateTo(RolePlayRoutes.GetDramaWorkspace(SessionId))", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaGenesisReview_DisablesAcceptOnAnyBlockingDiagnostic()
    {
        var source = ReadPage();

        Assert.Contains("disabled=\"@(_busy || HasBlockingDiagnostics)\"", source, StringComparison.Ordinal);
        Assert.Contains("diagnostic.BlocksStart", source, StringComparison.Ordinal);
        Assert.Contains("Accept is blocked", source, StringComparison.Ordinal);
        Assert.Contains("alert-danger", source, StringComparison.Ordinal);
        Assert.Contains("alert-warning", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaGenesisReview_RerollsOneSectionThroughTheSectionService()
    {
        var source = ReadPage();

        Assert.Contains("Genesis.RerollSectionAsync(SessionId, section)", source, StringComparison.Ordinal);
        Assert.Contains("RerollButton(GenesisReviewSection.Agents)", source, StringComparison.Ordinal);
        Assert.Contains("RerollButton(GenesisReviewSection.Dyads)", source, StringComparison.Ordinal);
        Assert.Contains("RerollButton(GenesisReviewSection.Couples)", source, StringComparison.Ordinal);
        Assert.Contains("RerollButton(GenesisReviewSection.Backstory)", source, StringComparison.Ordinal);
        Assert.Contains("RerollButton(GenesisReviewSection.Arrangement)", source, StringComparison.Ordinal);
        Assert.Contains("RerollButton(GenesisReviewSection.Reasons)", source, StringComparison.Ordinal);
        Assert.Contains("Re-roll this section", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaGenesisReview_NumericEditorsAcceptTypedNumbersAndStepByOne()
    {
        var markup = Markup();
        var source = ReadPage();
        var inputCount = Regex.Matches(markup, "<input type=\"number\"").Count;

        // The operator types the number as well as stepping it: "any" keeps every typed value valid while the browser's
        // up/down stepper moves by 1 (Chrome/Firefox). A fixed 0.01 step forces hundredths and rejects everything else.
        Assert.True(inputCount >= 7, $"Expected at least 7 numeric editors, found {inputCount}.");
        Assert.Equal(inputCount, Regex.Matches(markup, "step=\"any\"").Count);
        Assert.DoesNotContain("step=\"0.01\"", markup, StringComparison.Ordinal);
        Assert.Equal(inputCount, Regex.Matches(markup, "inputmode=\"decimal\"").Count);

        // No forced two decimal places: every editor renders the number through the trimming formatter.
        Assert.Contains("private static string NumberText(decimal value)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("value=\"@dimension.Value.ToString(", markup, StringComparison.Ordinal);
        Assert.DoesNotContain("value=\"@couple.Frequency.ToString(", markup, StringComparison.Ordinal);
        Assert.DoesNotContain("value=\"@reason.Progress.ToString(", markup, StringComparison.Ordinal);

        // The bounds the validator enforces are the bounds the input shows and steps within.
        Assert.Contains("min=\"@BoundText(info.Min)\" max=\"@BoundText(info.Max)\"", markup, StringComparison.Ordinal);
        Assert.Contains("min=\"0\" max=\"100\"", markup, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaGenesisReview_ShowsTheDraftSectionsAndLocksTheHardLimits()
    {
        var source = ReadPage();

        Assert.Contains("_seed.Agents", source, StringComparison.Ordinal);
        Assert.Contains("_seed.Dyads", source, StringComparison.Ordinal);
        Assert.Contains("_seed.Couples", source, StringComparison.Ordinal);
        Assert.Contains("_seed.Backstory", source, StringComparison.Ordinal);
        Assert.Contains("_seed.Arrangement", source, StringComparison.Ordinal);
        Assert.Contains("_seed.Reasons", source, StringComparison.Ordinal);
        Assert.Contains("_seed.Climate", source, StringComparison.Ordinal);
        Assert.Contains("ClickMatrix()", source, StringComparison.Ordinal);
        Assert.Contains("Edited only on the character definition", source, StringComparison.Ordinal);
        Assert.Contains("GenesisReviewLabelsLoader.LoadAsync", source, StringComparison.Ordinal);

        // B-193 8.2: every value shows its provenance badge; an unrecorded source is stated, not invented.
        Assert.Contains("ProvenanceSource(", source, StringComparison.Ordinal);
        Assert.Contains("AgentDimensionSource(", source, StringComparison.Ordinal);
        Assert.Contains("DyadDimensionSource(", source, StringComparison.Ordinal);
        Assert.Contains("CoupleSource(", source, StringComparison.Ordinal);
        Assert.Contains("ReasonSource(", source, StringComparison.Ordinal);
        Assert.Contains("Not recorded", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaGenesisReview_MarkupDoesNotDisplayRawIds()
    {
        var markup = Markup();

        Assert.DoesNotMatch(RawIdText, markup);
        Assert.DoesNotContain(">@agent.AgentId<", markup, StringComparison.Ordinal);
        Assert.DoesNotContain(">@dyad.A<", markup, StringComparison.Ordinal);
        Assert.DoesNotContain(">@fact.FactTypeId<", markup, StringComparison.Ordinal);
        Assert.DoesNotContain(">@reason.ReasonId<", markup, StringComparison.Ordinal);
        Assert.DoesNotContain(">@couple.MarriagePresetRef<", markup, StringComparison.Ordinal);
    }

    [Fact]
    public void DramaGenesisReview_UsesTheLabelCatalogForEveryReference()
    {
        var source = ReadPage();

        Assert.Contains("Labels.Role(agent.Role)", source, StringComparison.Ordinal);
        Assert.Contains("Labels.CharacterDefinition(agent.CharacterDefinitionId)", source, StringComparison.Ordinal);
        Assert.Contains(
            "Labels.PresetsForLayer(PresetLayer.Personality, agent.Role, agent.PresetRefs.Personality)",
            source,
            StringComparison.Ordinal);
        Assert.Contains("Labels.OriginTypes", source, StringComparison.Ordinal);
        Assert.Contains("Labels.FactType(fact.FactTypeId)", source, StringComparison.Ordinal);
        Assert.Contains("Labels.Reason(reason.ReasonId)", source, StringComparison.Ordinal);
        Assert.Contains("Labels.Dimension(", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// A section is a disclosure only when it has more than one item to choose between: the multi-item sections pass
    /// their item count, while the arrangement (always one value) stays a plain card. The per-item blocks follow the same
    /// count, so a single couple is not wrapped in a second collapse.
    /// </summary>
    [Fact]
    public void DramaGenesisReview_CollapsesOnlySectionsWithMoreThanOneDetailItem()
    {
        var source = ReadPage();

        Assert.Contains("Expandable=\"@(_seed.Agents.Count > 1)\"", source, StringComparison.Ordinal);
        Assert.Contains("Expandable=\"@(_seed.Dyads.Count > 1)\"", source, StringComparison.Ordinal);
        Assert.Contains("Expandable=\"@(_seed.Couples.Count > 1)\"", source, StringComparison.Ordinal);
        Assert.Contains("Expandable=\"@(_seed.Backstory.Count > 1)\"", source, StringComparison.Ordinal);
        Assert.Contains("Expandable=\"@(_seed.Reasons.Count > 1)\"", source, StringComparison.Ordinal);
        Assert.Contains("Expandable=\"@(ClickMatrix().Count > 1)\"", source, StringComparison.Ordinal);

        // The arrangement always holds exactly one value, so its card must not grow a disclosure arrow.
        Assert.Contains(
            "<CollapsibleBlock CssClass=\"card mb-3\"",
            source,
            StringComparison.Ordinal);
    }

    /// <summary>Every collapsible block starts closed: neither the page nor the shared block sets the open attribute.</summary>
    [Fact]
    public void DramaGenesisReview_StartsEveryCollapsibleBlockClosed()
    {
        Assert.DoesNotContain("open=", ReadPage(), StringComparison.Ordinal);

        var componentPath = Path.Combine(
            TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Shared", "CollapsibleBlock.razor");
        var component = File.ReadAllText(componentPath);
        Assert.Contains("<details", component, StringComparison.Ordinal);
        Assert.Contains("<summary", component, StringComparison.Ordinal);
        Assert.DoesNotContain("open=", component, StringComparison.Ordinal);
    }
}
