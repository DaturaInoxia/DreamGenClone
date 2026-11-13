using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Domain.RolePlay;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// Regression guard for session 0b960363-0d3a-4891-afbd-913bd87280d4.
/// <para>
/// That session started with seven themes and <c>SelectionMinimumTurns = 6</c>. The engine committed
/// <c>infidelity-brief-disappearance-v3</c> while the theme tracker's <c>PrimaryThemeId</c> was still
/// null, and the prompt resolver fell back to <c>ThemeScores.Keys.First()</c> â€” the first theme seeded
/// into the tracker, <c>exhibitionism-v3</c>. Interactions 9â€“23 therefore carried "Theme Contract:
/// Exhibitionism V3" (including "No physical touching or escalation to sex â€” this phase remains visual
/// only") while the Adaptive panel showed the committed theme. The prompt theme and the panel theme
/// must resolve from one identity, and a dictionary's insertion order is never a selection.
/// </para>
/// </summary>
public sealed class RolePlayThemeResolutionTests
{
    private const string CommittedThemeId = "infidelity-brief-disappearance-v3";
    private const string CommittedThemeLabel = "Infidelity with Brief Disappearance V3";
    private const string FirstSeededThemeId = "exhibitionism-v3";
    private const string FirstSeededThemeLabel = "Exhibitionism V3";
    private const string FirstSeededCommittedGuidance = "Structural Constraint: no physical touching.";
    private const string CommittedCommittedGuidance = "Required Return Beat: return to the husband.";

    [Fact]
    public async Task ResolveThemeAsync_UsesCommittedScenario_WhenPrimaryThemeIdIsNotMirrored()
    {
        // The exact broken state: scenario committed, tracker primary not yet mirrored. The first
        // seeded theme sits first in ThemeScores to prove insertion order is ignored.
        var session = BuildSession(committed: CommittedThemeId, primary: null);
        var themes = new RolePlayTestFactory.StubRpThemeService(BuildTheme(FirstSeededThemeId, FirstSeededThemeLabel, FirstSeededCommittedGuidance),
            BuildTheme(CommittedThemeId, CommittedThemeLabel, CommittedCommittedGuidance));

        var resolved = await RolePlayContinuationService.ResolveThemeAsync(
            themes, session, nameof(NarrativePhase.Committed), CancellationToken.None);

        Assert.NotNull(resolved.ActiveTheme);
        Assert.Equal(CommittedThemeId, resolved.ActiveTheme!.Id);
        Assert.Contains(CommittedCommittedGuidance, resolved.PhaseGuidanceLines);
        Assert.DoesNotContain(FirstSeededCommittedGuidance, resolved.PhaseGuidanceLines);
    }

    [Fact]
    public async Task ResolveThemeAsync_NoSelection_InjectsNoThemeInsteadOfAThemeScoresFirstKey()
    {
        // Observing window: nothing is selected. The prompt must carry no theme contract at all â€”
        // never the first key of ThemeScores.
        var session = BuildSession(committed: null, primary: null);
        session.AdaptiveState.ThemeSelectionRule = "Observing";
        var themes = new RolePlayTestFactory.StubRpThemeService(BuildTheme(FirstSeededThemeId, FirstSeededThemeLabel, FirstSeededCommittedGuidance),
            BuildTheme(CommittedThemeId, CommittedThemeLabel, CommittedCommittedGuidance));

        var resolved = await RolePlayContinuationService.ResolveThemeAsync(
            themes, session, nameof(NarrativePhase.BuildUp), CancellationToken.None);

        Assert.Null(resolved.ActiveTheme);
        Assert.Empty(resolved.PhaseGuidanceLines);
        Assert.Empty(resolved.PhaseDirectiveLines);
        Assert.Null(resolved.AvailableArcLabels);
    }

    [Fact]
    public async Task ResolveThemeAsync_FallsBackToPrimaryThemeId_WhenNothingIsCommittedYet()
    {
        // Top1 selection before commit: the tracker's primary is the only identity available.
        var session = BuildSession(committed: null, primary: FirstSeededThemeId);
        var themes = new RolePlayTestFactory.StubRpThemeService(BuildTheme(FirstSeededThemeId, FirstSeededThemeLabel, FirstSeededCommittedGuidance),
            BuildTheme(CommittedThemeId, CommittedThemeLabel, CommittedCommittedGuidance));

        var resolved = await RolePlayContinuationService.ResolveThemeAsync(
            themes, session, nameof(NarrativePhase.BuildUp), CancellationToken.None);

        Assert.NotNull(resolved.ActiveTheme);
        Assert.Equal(FirstSeededThemeId, resolved.ActiveTheme!.Id);
    }

    [Fact]
    public async Task ResolveThemeAsync_WithNoThemeService_ReturnsEmptyContract()
    {
        var session = BuildSession(committed: CommittedThemeId, primary: null);

        var resolved = await RolePlayContinuationService.ResolveThemeAsync(
            rpThemeService: null, session, nameof(NarrativePhase.BuildUp), CancellationToken.None);

        Assert.Null(resolved.ActiveTheme);
    }

    [Fact]
    public void BindActiveScenario_MirrorsPrimaryThemeId_SoTheTrackerCannotLagBehindTheCommit()
    {
        var state = new AdaptiveScenarioState
        {
            ActiveScenarioId = null,
            PrimaryThemeId = null,
            ThemeSelectionRule = "Top1"
        };

        RolePlayEngineService.BindActiveScenario(state, CommittedThemeId);

        Assert.Equal(CommittedThemeId, state.ActiveScenarioId);
        Assert.Equal(CommittedThemeId, state.PrimaryThemeId);
        Assert.Equal("ActiveScenarioLock", state.ThemeSelectionRule);
        Assert.Equal(CommittedThemeId, state.ResolveActiveThemeId());
    }

    [Fact]
    public void BindActiveScenario_DoesNotDowngradeAManualOverrideRule()
    {
        var state = new AdaptiveScenarioState { ThemeSelectionRule = "ManualOverride" };

        RolePlayEngineService.BindActiveScenario(state, CommittedThemeId);

        Assert.Equal("ManualOverride", state.ThemeSelectionRule);
        Assert.Equal(CommittedThemeId, state.PrimaryThemeId);
    }

    [Fact]
    public void ResolveActiveThemeId_CommittedScenarioWins_AndNullMeansNoActiveTheme()
    {
        var bothSet = new AdaptiveScenarioState
        {
            ActiveScenarioId = CommittedThemeId,
            PrimaryThemeId = FirstSeededThemeId
        };
        Assert.Equal(CommittedThemeId, bothSet.ResolveActiveThemeId());

        var primaryOnly = new AdaptiveScenarioState
        {
            ActiveScenarioId = "  ",
            PrimaryThemeId = FirstSeededThemeId
        };
        Assert.Equal(FirstSeededThemeId, primaryOnly.ResolveActiveThemeId());

        var neither = new AdaptiveScenarioState { ActiveScenarioId = null, PrimaryThemeId = string.Empty };
        Assert.Null(neither.ResolveActiveThemeId());
    }

    private static RolePlaySession BuildSession(string? committed, string? primary)
    {
        var session = new RolePlaySession { Id = "theme-resolution-test" };

        // Seeding order is significant: the first theme inserted is the one the old fallback picked.
        session.AdaptiveState.ThemeScores[FirstSeededThemeId] = new ThemeScoreState
        {
            ThemeId = FirstSeededThemeId,
            ThemeName = FirstSeededThemeLabel,
            Score = 90.4
        };
        session.AdaptiveState.ThemeScores[CommittedThemeId] = new ThemeScoreState
        {
            ThemeId = CommittedThemeId,
            ThemeName = CommittedThemeLabel,
            Score = 67
        };

        session.AdaptiveState.ActiveScenarioId = committed;
        session.AdaptiveState.PrimaryThemeId = primary;
        return session;
    }

    private static RPTheme BuildTheme(string id, string label, string committedGuidance) => new()
    {
        Id = id,
        Label = label,
        PhaseGuidance =
        [
            new RPThemePhaseGuidance { Phase = NarrativePhase.Committed, GuidanceText = committedGuidance }
        ]
    };
}
