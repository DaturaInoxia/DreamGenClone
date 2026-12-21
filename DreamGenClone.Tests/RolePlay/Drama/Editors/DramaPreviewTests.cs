using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors.Previews;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

/// <summary>
/// B-170 T-S2-48 / EDITORS-S2 section 3: each preview over one fixture snapshot. The tests pin the contract that matters
/// to the panel — a normal empty moment is a result, a misconfiguration is a named diagnostic, labels are titles, and
/// the deterministic previews repeat on the same seed.
/// </summary>
public sealed class DramaPreviewTests
{
    private static readonly CelPlainLanguage PlainLanguage = new();
    private static readonly EligibleNowPreview EligibleNow = new();
    private static readonly SelectionSimulatorPreview Simulator = new(EligibleNow);
    private static readonly PropensityPreview Propensity = new(PlainLanguage);
    private static readonly HeadlessWhatIfPreview Headless = new();
    private static readonly UsedByPreview UsedBy = new();
    private static readonly ResolvedValuePreview ResolvedValue = new(PlainLanguage);

    // ── Eligible now ────────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void EligibleNow_ListsTheStoryletsThatPass()
    {
        var snapshot = PreviewFixtures.Snapshot();

        var result = EligibleNow.Run(snapshot);

        Assert.Equal(snapshot.SelectableStorylets().Count, result.Candidates.Count);
        // D-036 (2026-11-27): a storylet that stages nobody can no longer be the whole of a beat while a beat that stages
        // someone is available, so the preview correctly reports those rows as refused, by name. The list still covers
        // exactly the selectable set; what changed is that "eligible" is no longer every row in it.
        Assert.Contains(result.Candidates, candidate => candidate.Eligible);
        Assert.All(result.Candidates, candidate => Assert.True(
            candidate.Eligible || candidate.Failed.Contains(StoryletSelector.SilentBeatFailure, StringComparer.Ordinal),
            candidate.StoryletLabel + ": " + string.Join(",", candidate.Failed)));
        Assert.True(result.AnyEligible);
        Assert.NotNull(result.DrawnStoryletId);
        Assert.Equal(snapshot.Title(result.DrawnStoryletId!), result.DrawnStoryletLabel);

        var attention = result.Candidates.Single(candidate => candidate.StoryletId == PreviewFixtures.AttentionStorylet);
        Assert.Equal("Becky seek attention", attention.StoryletLabel);
        Assert.Equal(60m, attention.IntentionStrength);
        Assert.Equal(20m, attention.Interest);
        Assert.True(attention.Salience > 0m);
        Assert.Empty(attention.Failed);
    }

    [Fact]
    public void EligibleNow_NamesThePredicateThatFailed()
    {
        var snapshot = PreviewFixtures.Snapshot(beckyAttention: 0m);

        var result = EligibleNow.Run(snapshot);

        var attention = result.Candidates.Single(candidate => candidate.StoryletId == PreviewFixtures.AttentionStorylet);
        Assert.False(attention.Eligible);
        Assert.Contains("intention", attention.Failed, StringComparer.Ordinal);
        Assert.Equal(0m, attention.Salience);
        Assert.Equal("no live intention", DramaPreviewSnapshot.FailureLabel("intention"));
        Assert.NotNull(result.DrawnStoryletId);
        Assert.NotEqual(PreviewFixtures.AttentionStorylet, result.DrawnStoryletId);
    }

    [Fact]
    public void EligibleNow_WithNothingEligible_IsAnEmptyReportNotAnError()
    {
        var snapshot = PreviewFixtures.Snapshot(beckyAttention: 0m) with
        {
            Storylets = Array.Empty<StoryletEntry>(),
        };

        var result = EligibleNow.Run(snapshot);

        Assert.Empty(result.Candidates);
        Assert.False(result.AnyEligible);
        Assert.Null(result.DrawnStoryletId);
    }

    // ── Selection simulator ─────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void SelectionSimulator_DrawsBySeed()
    {
        var snapshot = PreviewFixtures.Snapshot();

        var first = Simulator.Run(snapshot, draws: 20);
        var second = Simulator.Run(snapshot, draws: 20);

        Assert.Equal(20, first.Draws);
        Assert.True(first.AnySelected);
        Assert.Equal(first.Selections, second.Selections);
        Assert.Equal(first.Selections, first.Storylets.Sum(row => row.Count));
        Assert.True(first.Selections > 0);

        foreach (var row in first.Storylets)
        {
            var repeat = second.Storylets.Single(candidate => candidate.StoryletId == row.StoryletId);
            Assert.Equal(row.Count, repeat.Count);
            Assert.Equal(row.Salience, repeat.Salience);
        }

        Assert.Contains(first.Storylets, row => row.Count > 0);
        Assert.All(first.Storylets, row => Assert.Equal(row.Count, (int)Math.Round(row.Share * first.Draws, MidpointRounding.AwayFromZero)));
    }

    [Fact]
    public void SelectionSimulator_RejectsAnImpossibleDrawCount()
    {
        var snapshot = PreviewFixtures.Snapshot();

        var error = Assert.Throws<DramaConfigurationException>(() => Simulator.Run(snapshot, draws: 0));

        Assert.Equal("DRAMA-CFG-002", error.Code);
    }

    // ── Propensity ────────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Propensity_ShowsTheTermBreakdown()
    {
        var snapshot = PreviewFixtures.Snapshot();

        var result = Propensity.Run(snapshot, PreviewFixtures.AttentionStorylet, PreviewFixtures.AttentionCheck);

        Assert.Equal("Becky seek attention", result.StoryletLabel);
        Assert.Equal(OutcomeClass.Crossing, result.CheckClass);
        Assert.Equal("wife", result.SubjectRole);
        Assert.Equal("0.5", result.PropensitySource);
        Assert.Contains("0.5", result.PlainLanguage, StringComparison.Ordinal);
        Assert.Equal(new[] { "cross", "resist" }, result.OutcomeIds);

        var subject = Assert.Single(result.Subjects);
        Assert.Equal("becky", subject.SubjectAgentId);
        Assert.Equal("Becky", subject.SubjectLabel);
        Assert.True(subject.Bound);
        Assert.Empty(subject.UnboundRoles);
        Assert.Equal(0.5m, subject.Raw);
        Assert.Equal(1m, subject.Scale);
        Assert.Equal(0.5m, subject.Effective);
    }

    [Fact]
    public void Propensity_OnAnUnknownCheck_IsANamedDiagnostic()
    {
        var snapshot = PreviewFixtures.Snapshot();

        var error = Assert.Throws<DramaConfigurationException>(
            () => Propensity.Run(snapshot, PreviewFixtures.AttentionStorylet, "no-such-check"));

        Assert.Equal("DRAMA-CFG-001", error.Code);
    }

    // ── Headless what-if ──────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void HeadlessWhatIf_RunsNSeedsForBothSides()
    {
        var snapshot = PreviewFixtures.Snapshot();
        var saved = snapshot.RequireStorylet(PreviewFixtures.AttentionStorylet);
        var edited = new DramaPreviewEntry(
            CatalogKinds.Storylet,
            saved.Id,
            "Scenario:" + snapshot.ScenarioId,
            2,
            "Becky seeks attention (edited)",
            JsonSerializer.Serialize(saved.Payload with { Interest = "30" }, DramaJson.Options));

        var result = Headless.Run(snapshot, edited, runs: 3, maxSteps: 6);
        var again = Headless.Run(snapshot, edited, runs: 3, maxSteps: 6);

        Assert.Equal(3, result.Runs);
        Assert.Equal(6, result.MaxSteps);
        Assert.Equal("Saved version", result.Baseline.Label);
        Assert.Equal(edited.Title, result.Edited.Label);
        Assert.Equal(3, result.Baseline.Runs);
        Assert.NotEmpty(result.Baseline.Situations);
        Assert.All(result.Baseline.Situations, row => Assert.NotEqual(row.Key, row.Label));
        Assert.All(result.Edited.Situations, row => Assert.NotEqual(row.Key, row.Label));
        Assert.All(result.Baseline.Basins, row => Assert.Contains("—", row.Label, StringComparison.Ordinal));

        Assert.Equal(Signature(result), Signature(again));
    }

    [Fact]
    public void HeadlessWhatIf_RejectsAnInvalidPayload()
    {
        var snapshot = PreviewFixtures.Snapshot();
        var broken = new DramaPreviewEntry(CatalogKinds.Storylet, "broken", "Global", 1, "Broken", "{}");

        var error = Assert.Throws<DramaConfigurationException>(() => Headless.Run(snapshot, broken, runs: 2, maxSteps: 4));

        Assert.Equal("DRAMA-SEED-001", error.Code);
    }

    // ── Used by ────────────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void UsedBy_ListsReferencingEntries()
    {
        var snapshot = PreviewFixtures.Snapshot();

        var result = UsedBy.Run(snapshot, CatalogKinds.FactType, "intimacy-step");

        Assert.Equal("Intimacy step", result.TargetLabel);
        Assert.NotEmpty(result.References);
        Assert.Contains(result.References, reference =>
            reference.Kind == CatalogKinds.Storylet && reference.EntryId == PreviewFixtures.AttentionStorylet);
        Assert.Contains(result.References, reference =>
            reference.Kind == CatalogKinds.ArcRecognizer && reference.EntryId == "arc.affair");
        Assert.All(result.References, reference => Assert.NotEqual(reference.EntryId, reference.Label));
        Assert.All(result.References, reference => Assert.False(string.IsNullOrWhiteSpace(reference.Field)));
    }

    [Fact]
    public void UsedBy_OnAnEntryNobodyReferences_IsAnEmptyResult()
    {
        var snapshot = PreviewFixtures.Snapshot();

        var result = UsedBy.Run(snapshot, CatalogKinds.BoundaryRule, "boundary.global.blocked");

        Assert.Equal("Boundary global blocked", result.TargetLabel);
        Assert.Empty(result.References);
    }

    [Fact]
    public void UsedBy_OnAMissingEntry_IsANamedDiagnostic()
    {
        var snapshot = PreviewFixtures.Snapshot();

        var error = Assert.Throws<DramaConfigurationException>(
            () => UsedBy.Run(snapshot, CatalogKinds.FactType, "no-such-fact-type"));

        Assert.Equal("DRAMA-CFG-001", error.Code);
    }

    // ── Resolved value ────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void ResolvedValue_EvaluatesTheFieldsCelOverTheState()
    {
        var snapshot = PreviewFixtures.Snapshot();
        var field = new ResolvedCelField(
            DramaCelContext.Storylet,
            "agent(wife).need.attention > 50",
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "becky" });

        var result = ResolvedValue.Run(snapshot, CatalogKinds.Storylet, PreviewFixtures.AttentionStorylet, field);

        Assert.Equal("Scenario:" + snapshot.ScenarioId, result.Entry.Scope);
        Assert.Equal(1, result.Entry.Version);
        Assert.Equal("Becky seek attention", result.Entry.Label);

        var value = Assert.IsType<ResolvedCelValue>(result.Cel);
        Assert.Equal("true", value.Value);
        Assert.Equal("boolean", value.Type);
        Assert.Contains("attention need", value.PlainLanguage, StringComparison.Ordinal);
    }

    [Fact]
    public void ResolvedValue_ReportsTheWinningScope()
    {
        var snapshot = PreviewFixtures.Snapshot();
        var entries = new List<DramaPreviewEntry>(snapshot.Entries)
        {
            PreviewFixtures.Copy(snapshot, PreviewFixtures.AttentionStorylet, "Global", "Global attention storylet", 1),
        };
        var withOverride = snapshot with { Entries = entries };

        var result = ResolvedValue.Run(withOverride, CatalogKinds.Storylet, PreviewFixtures.AttentionStorylet, cel: null);

        Assert.Equal("Scenario:" + snapshot.ScenarioId, result.Entry.Scope);
        Assert.Equal("Becky seek attention", result.Entry.Label);
        Assert.Null(result.Cel);
    }

    [Fact]
    public void ResolvedValue_OnAMissingEntry_IsANamedDiagnostic()
    {
        var snapshot = PreviewFixtures.Snapshot();

        var error = Assert.Throws<DramaConfigurationException>(
            () => ResolvedValue.Run(snapshot, CatalogKinds.Storylet, "no-such-storylet", cel: null));

        Assert.Equal("DRAMA-CFG-001", error.Code);
    }

    [Fact]
    public void ResolvedValue_WithAnInvalidCelField_ShowsTheValidatorDiagnostic()
    {
        var snapshot = PreviewFixtures.Snapshot();
        var field = new ResolvedCelField(
            DramaCelContext.Storylet,
            "agent(wife).need.unknown > 1",
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "becky" });

        var error = Assert.Throws<DramaConfigurationException>(
            () => ResolvedValue.Run(snapshot, CatalogKinds.Storylet, PreviewFixtures.AttentionStorylet, field));

        Assert.Equal("DRAMA-CEL-002", error.Code);
        Assert.Contains("V-001", error.Message, StringComparison.Ordinal);
    }

    /// <summary>A stable text signature of a what-if report, for the same-seed determinism assertion.</summary>
    private static string Signature(HeadlessWhatIfResult result)
        => string.Join(";", result.Baseline.Situations.Select(row => $"{row.Key}={row.Count}"))
            + "|"
            + string.Join(";", result.Edited.Situations.Select(row => $"{row.Key}={row.Count}"))
            + "|"
            + string.Join(";", result.Baseline.Basins.Select(row => $"{row.Key}={row.Count}"));

    // ── Panel and registration contracts ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Panel_InjectsTheSixPreviewServicesAndNamesWhatEachNeeds()
    {
        var source = File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Shared", "Drama", "DramaPreviewPanel.razor"));

        Assert.Contains("@inject EligibleNowPreview", source, StringComparison.Ordinal);
        Assert.Contains("@inject SelectionSimulatorPreview", source, StringComparison.Ordinal);
        Assert.Contains("@inject PropensityPreview", source, StringComparison.Ordinal);
        Assert.Contains("@inject HeadlessWhatIfPreview", source, StringComparison.Ordinal);
        Assert.Contains("@inject UsedByPreview", source, StringComparison.Ordinal);
        Assert.Contains("@inject ResolvedValuePreview", source, StringComparison.Ordinal);

        Assert.Contains("DramaPreviewKinds.EligibleNow", source, StringComparison.Ordinal);
        Assert.Contains("DramaPreviewKinds.SelectionSimulator", source, StringComparison.Ordinal);
        Assert.Contains("DramaPreviewKinds.Propensity", source, StringComparison.Ordinal);
        Assert.Contains("DramaPreviewKinds.HeadlessWhatIf", source, StringComparison.Ordinal);
        Assert.Contains("DramaPreviewKinds.UsedBy", source, StringComparison.Ordinal);
        Assert.Contains("DramaPreviewKinds.ResolvedValue", source, StringComparison.Ordinal);

        // Every preview names what it needs when the host has not supplied it.
        Assert.Contains("Needs a committed session snapshot", source, StringComparison.Ordinal);
        Assert.Contains("This entry has no check to preview", source, StringComparison.Ordinal);
        Assert.Contains("This preview needs the edited storylet", source, StringComparison.Ordinal);
        Assert.Contains("This preview needs one of the entry's CEL fields", source, StringComparison.Ordinal);
        Assert.DoesNotContain(">@entry.EntryId<", source, StringComparison.Ordinal);
    }

    [Fact]
    public void PreviewServices_AreRegisteredForThePanel()
    {
        var source = File.ReadAllText(Path.Combine(
            TestRepositoryRoot.Find(),
            "DreamGenClone.Web",
            "Application",
            "RolePlay",
            "Drama",
            "DramaServiceCollectionExtensions.cs"));

        Assert.Contains("AddScoped<EligibleNowPreview>()", source, StringComparison.Ordinal);
        Assert.Contains("AddScoped<SelectionSimulatorPreview>()", source, StringComparison.Ordinal);
        Assert.Contains("AddScoped<PropensityPreview>()", source, StringComparison.Ordinal);
        Assert.Contains("AddScoped<HeadlessWhatIfPreview>()", source, StringComparison.Ordinal);
        Assert.Contains("AddScoped<UsedByPreview>()", source, StringComparison.Ordinal);
        Assert.Contains("AddScoped<ResolvedValuePreview>()", source, StringComparison.Ordinal);
    }
}
