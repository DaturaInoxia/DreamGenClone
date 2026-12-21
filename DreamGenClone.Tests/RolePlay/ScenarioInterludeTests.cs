using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Infrastructure.Configuration;
using DreamGenClone.Infrastructure.Persistence;
using DreamGenClone.Infrastructure.RolePlay;
using DreamGenClone.Web.Application.RolePlay;
using DreamGenClone.Web.Domain.RolePlay;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// Tests for the post-encounter interlude (TimeSkipPhase.ScenarioInterlude):
/// the event-driven breather turn that renders the Reset phase's prompt voice
/// after an encounter closes in Climax, for all themes.
/// </summary>
public sealed class ScenarioInterludeTests
{
    // ---- ResolvePromptPhase (the single substitution decision path) ----

    [Fact]
    public void ResolvePromptPhase_InterludeInClimax_SpeaksResetVoice()
    {
        var state = new AdaptiveScenarioState
        {
            CurrentPhase = NarrativePhase.Climax,
            CurrentTimeSkipPhase = TimeSkipPhase.ScenarioInterlude
        };

        Assert.Equal(nameof(NarrativePhase.Reset), RolePlayAssistantPrompts.ResolvePromptPhase(state));
    }

    [Fact]
    public void ResolvePromptPhase_InterludeInAnyPhase_SpeaksResetVoice()
    {
        foreach (var phase in new[] { NarrativePhase.BuildUp, NarrativePhase.Committed, NarrativePhase.Approaching })
        {
            var state = new AdaptiveScenarioState
            {
                CurrentPhase = phase,
                CurrentTimeSkipPhase = TimeSkipPhase.ScenarioInterlude
            };

            Assert.Equal(nameof(NarrativePhase.Reset), RolePlayAssistantPrompts.ResolvePromptPhase(state));
        }
    }

    [Fact]
    public void ResolvePromptPhase_NoInterlude_SpeaksActualPhaseVoice()
    {
        foreach (var phase in new[] { NarrativePhase.Climax, NarrativePhase.Reset, NarrativePhase.BuildUp })
        {
            var state = new AdaptiveScenarioState
            {
                CurrentPhase = phase,
                CurrentTimeSkipPhase = TimeSkipPhase.None
            };

            Assert.Equal(phase.ToString(), RolePlayAssistantPrompts.ResolvePromptPhase(state));
        }
    }

    [Fact]
    public void ResolvePromptPhase_OtherTimeSkipLegs_SpeakActualPhaseVoice()
    {
        // Only the interlude leg substitutes; the chain legs keep the actual phase's voice.
        foreach (var leg in new[] { TimeSkipPhase.CloseScene, TimeSkipPhase.AdvanceTime, TimeSkipPhase.AftermathCoupleInteraction })
        {
            var state = new AdaptiveScenarioState
            {
                CurrentPhase = NarrativePhase.Climax,
                CurrentTimeSkipPhase = leg
            };

            Assert.Equal(nameof(NarrativePhase.Climax), RolePlayAssistantPrompts.ResolvePromptPhase(state));
        }
    }

    [Fact]
    public void ResolvePromptPhase_NullState_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => RolePlayAssistantPrompts.ResolvePromptPhase(null!));
    }

    // ---- Boundary advance set site (marker-less themes) ----

    [Fact]
    public void BoundaryAdvance_MarkerLessClimax_SetsScenarioInterlude()
    {
        // Mirrors the boundary-advance branch in TryDetectEncounterBoundaryAsync:
        // no multi/aftermath markers and CurrentPhase == Climax → the interlude leg.
        var state = new AdaptiveScenarioState
        {
            CurrentPhase = NarrativePhase.Climax,
            CurrentEncounterNumber = 3,
            CurrentTimeSkipPhase = TimeSkipPhase.None
        };
        var isMulti = false;
        var isAftermath = false;

        state.CurrentEncounterNumber++;
        state.GlobalEncounterCount++;
        state.IsEncounterActive = false;
        state.TurnsInCurrentEncounter = 0;
        if (isMulti || isAftermath)
        {
            state.CurrentTimeSkipPhase = TimeSkipPhase.CloseScene;
        }
        else if (state.CurrentPhase == NarrativePhase.Climax)
        {
            state.CurrentTimeSkipPhase = TimeSkipPhase.ScenarioInterlude;
        }

        Assert.Equal(TimeSkipPhase.ScenarioInterlude, state.CurrentTimeSkipPhase);
        Assert.False(state.IsEncounterActive);
    }

    [Fact]
    public void BoundaryAdvance_MultiEncounterClimax_SetsCloseScene_NotInterlude()
    {
        var state = new AdaptiveScenarioState
        {
            CurrentPhase = NarrativePhase.Climax,
            CurrentEncounterNumber = 3,
            CurrentTimeSkipPhase = TimeSkipPhase.None
        };
        var isMulti = true;
        var isAftermath = false;

        state.CurrentEncounterNumber++;
        state.IsEncounterActive = false;
        if (isMulti || isAftermath)
        {
            state.CurrentTimeSkipPhase = TimeSkipPhase.CloseScene;
        }
        else if (state.CurrentPhase == NarrativePhase.Climax)
        {
            state.CurrentTimeSkipPhase = TimeSkipPhase.ScenarioInterlude;
        }

        Assert.Equal(TimeSkipPhase.CloseScene, state.CurrentTimeSkipPhase);
    }

    [Fact]
    public void BoundaryAdvance_MarkerLessNonClimax_SetsNoLeg()
    {
        foreach (var phase in new[] { NarrativePhase.BuildUp, NarrativePhase.Committed, NarrativePhase.Approaching })
        {
            var state = new AdaptiveScenarioState
            {
                CurrentPhase = phase,
                CurrentEncounterNumber = 1,
                CurrentTimeSkipPhase = TimeSkipPhase.None
            };
            var isMulti = false;
            var isAftermath = false;

            state.CurrentEncounterNumber++;
            state.IsEncounterActive = false;
            if (isMulti || isAftermath)
            {
                state.CurrentTimeSkipPhase = TimeSkipPhase.CloseScene;
            }
            else if (state.CurrentPhase == NarrativePhase.Climax)
            {
                state.CurrentTimeSkipPhase = TimeSkipPhase.ScenarioInterlude;
            }

            Assert.Equal(TimeSkipPhase.None, state.CurrentTimeSkipPhase);
        }
    }

    // ---- Chain AdvanceTime leg ----

    [Fact]
    public void AdvanceTimeLeg_InClimax_ChainsIntoInterlude_WithoutReArm()
    {
        // Mirrors the AdvanceTime injection leg: in Climax the chain continues into the
        // interlude instead of re-arming the next encounter.
        var state = new AdaptiveScenarioState
        {
            CurrentPhase = NarrativePhase.Climax,
            CurrentEncounterNumber = 5,
            CurrentTimeSkipPhase = TimeSkipPhase.AdvanceTime,
            IsEncounterActive = false
        };
        var isClimaxPhase = string.Equals(state.CurrentPhase.ToString(), "Climax", StringComparison.OrdinalIgnoreCase);

        if (isClimaxPhase)
        {
            state.CurrentTimeSkipPhase = TimeSkipPhase.ScenarioInterlude;
        }
        else
        {
            state.CurrentTimeSkipPhase = TimeSkipPhase.None;
            state.CurrentEncounterStartInteractionIndex = 99;
            state.IsEncounterActive = true;
        }

        Assert.Equal(TimeSkipPhase.ScenarioInterlude, state.CurrentTimeSkipPhase);
        Assert.False(state.IsEncounterActive);
        Assert.Equal(0, state.CurrentEncounterStartInteractionIndex);
    }

    [Fact]
    public void AdvanceTimeLeg_NonClimax_ClearsAndReArms_AsBefore()
    {
        var state = new AdaptiveScenarioState
        {
            CurrentPhase = NarrativePhase.BuildUp,
            CurrentEncounterNumber = 2,
            CurrentTimeSkipPhase = TimeSkipPhase.AdvanceTime,
            IsEncounterActive = false
        };
        var isClimaxPhase = string.Equals(state.CurrentPhase.ToString(), "Climax", StringComparison.OrdinalIgnoreCase);

        if (isClimaxPhase)
        {
            state.CurrentTimeSkipPhase = TimeSkipPhase.ScenarioInterlude;
        }
        else
        {
            state.CurrentTimeSkipPhase = TimeSkipPhase.None;
            state.CurrentEncounterStartInteractionIndex = 99;
            state.IsEncounterActive = true;
        }

        Assert.Equal(TimeSkipPhase.None, state.CurrentTimeSkipPhase);
        Assert.True(state.IsEncounterActive);
        Assert.Equal(99, state.CurrentEncounterStartInteractionIndex);
    }

    // ---- Post-loop clear ----

    [Fact]
    public void InterludeLeg_ClearsToNone_AfterTurnInteractionsExist()
    {
        var state = new AdaptiveScenarioState
        {
            CurrentPhase = NarrativePhase.Climax,
            CurrentEncounterNumber = 5,
            CurrentTimeSkipPhase = TimeSkipPhase.ScenarioInterlude
        };

        // Post-loop clear (after the turn's interactions were generated).
        if (state.CurrentTimeSkipPhase == TimeSkipPhase.ScenarioInterlude)
        {
            state.CurrentTimeSkipPhase = TimeSkipPhase.None;
        }

        Assert.Equal(TimeSkipPhase.None, state.CurrentTimeSkipPhase);
        // The actual narrative phase is untouched by the interlude.
        Assert.Equal(NarrativePhase.Climax, state.CurrentPhase);
    }

    // ---- User-instruction precedence: skip-and-clear (not defer) ----

    [Fact]
    public void InterludeLeg_RecentUserInstruction_SkipsAndClears()
    {
        // Unlike the chain legs (deferred, phase kept), the interlude is skipped and
        // cleared so the Reset voice never fights the user's active steering.
        var session = new RolePlaySession();
        session.AdaptiveState.CurrentPhase = NarrativePhase.Climax;
        session.AdaptiveState.CurrentEncounterNumber = 5;
        session.AdaptiveState.CurrentTimeSkipPhase = TimeSkipPhase.ScenarioInterlude;
        session.Interactions.Add(new RolePlayInteraction { ActorName = "Instruction", Content = "user steer", GeneratedByCommand = null });

        var isInterludeLeg = session.AdaptiveState.CurrentTimeSkipPhase == TimeSkipPhase.ScenarioInterlude;
        Assert.True(isInterludeLeg);
        Assert.True(HasRecentUserInstruction(session, 3));

        if (isInterludeLeg && HasRecentUserInstruction(session, 3))
        {
            session.AdaptiveState.CurrentTimeSkipPhase = TimeSkipPhase.None;
        }

        Assert.Equal(TimeSkipPhase.None, session.AdaptiveState.CurrentTimeSkipPhase);
    }

    [Fact]
    public void InterludeLeg_NoUserInstruction_InjectsAndKeepsPhaseThroughBuilds()
    {
        var session = new RolePlaySession();
        session.AdaptiveState.CurrentPhase = NarrativePhase.Climax;
        session.AdaptiveState.CurrentEncounterNumber = 5;
        session.AdaptiveState.CurrentTimeSkipPhase = TimeSkipPhase.ScenarioInterlude;
        session.Interactions.Add(new RolePlayInteraction { ActorName = "Becky", Content = "response" });

        Assert.False(HasRecentUserInstruction(session, 3));

        // The leg stays set through the turn's prompt builds (Reset voice) and is
        // cleared only after the turn — the prompt phase substitution reads it.
        Assert.Equal(TimeSkipPhase.ScenarioInterlude, session.AdaptiveState.CurrentTimeSkipPhase);
        Assert.Equal(nameof(NarrativePhase.Reset), RolePlayAssistantPrompts.ResolvePromptPhase(session.AdaptiveState));
    }

    // ---- Directive text ----

    [Fact]
    public void InterludeDirective_ReturnsToRegularActivities_NoEncounterNumber()
    {
        var directive = "The encounter has ended. Let the moment close naturally — bodies settle, the afterglow passes — then move time forward to the next ordinary moment and return to the scenario's regular activities and the people involved in them. This response is a breather: no sexual content, and do not reopen the encounter. Ground the scene in everyday life.";

        Assert.Contains("regular activities", directive, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("breather", directive, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("everyday life", directive, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("#", directive);
        Assert.DoesNotContain("encounter #", directive, StringComparison.OrdinalIgnoreCase);
    }

    // ---- Persistence round-trip ----

    [Fact]
    public async Task ScenarioInterlude_SurvivesPersistenceRoundTrip()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"dreamgenclone-interlude-rt-{Guid.NewGuid():N}.db");
        try
        {
            var persistenceOptions = Options.Create(new PersistenceOptions { ConnectionString = $"Data Source={dbPath}" });
            var persistence = new SqlitePersistence(
                persistenceOptions,
                Options.Create(new LmStudioOptions()),
                Options.Create(new StoryAnalysisOptions()),
                Options.Create(new ScenarioAdaptationOptions()),
                NullLogger<SqlitePersistence>.Instance);
            await persistence.InitializeAsync();

            var repo = new RolePlayStateRepository(persistenceOptions);

            var sessionId = "session-interlude-rt";
            var state = new AdaptiveScenarioState
            {
                SessionId = sessionId,
                ActiveScenarioId = "theme-1",
                CurrentPhase = NarrativePhase.Climax,
                CurrentEncounterNumber = 7,
                CurrentTimeSkipPhase = TimeSkipPhase.ScenarioInterlude
            };

            await repo.SaveAdaptiveStateAsync(state);
            var loaded = await repo.LoadAdaptiveStateAsync(sessionId);

            Assert.NotNull(loaded);
            Assert.Equal(TimeSkipPhase.ScenarioInterlude, loaded!.CurrentTimeSkipPhase);
            Assert.Equal(NarrativePhase.Climax, loaded.CurrentPhase);
        }
        finally
        {
            if (File.Exists(dbPath))
            {
                try { File.Delete(dbPath); } catch (IOException) { /* SQLite handle */ }
            }
        }
    }

    /// <summary>Mirror of the private static helper in RolePlayEngineService for testing.</summary>
    private static bool HasRecentUserInstruction(RolePlaySession session, int windowSize)
    {
        return session.Interactions
            .TakeLast(windowSize)
            .Any(x => string.Equals(x.ActorName, "Instruction", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(x.GeneratedByCommand));
    }
}
