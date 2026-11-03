using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Prompts;
using DreamGenClone.Web.Application.RolePlay.Prompts.Slots;
using DreamGenClone.Web.Application.RolePlay.Spatial;
using DreamGenClone.Web.Domain.RolePlay;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Spatial;

/// <summary>
/// B-169 acceptance #6 and Q16: with flag off / no vantage the slot output is byte-identical, a vantage adds exactly one
/// <c>View:</c> line, and trim pressure drops from the tail — Other locations, then View, then Hidden vantage, then
/// Scene — never the gated voyeur text before the new element.
/// </summary>
public sealed class CurrentLocationSlotViewTests
{
    private static readonly CurrentLocationSlot Slot = new(NullLogger<CurrentLocationSlot>.Instance);

    [Fact]
    public async Task NoVantage_IsByteIdenticalToThePreB169Output()
    {
        var context = CreateContext() with
        {
            LocationTexts = new LocationPromptTexts("Campground grass and pines.", "A small trailer bedroom.", null)
        };

        var text = await Slot.WriteAsync(context, CancellationToken.None);

        Assert.Equal(
            "Current Location:" + Environment.NewLine
            + "  Setting: Campground grass and pines." + Environment.NewLine
            + "  Scene: A small trailer bedroom." + Environment.NewLine
            + "  Other locations in this world:" + Environment.NewLine
            + "    - Kitchen" + Environment.NewLine
            + "      The kitchen down the hall.",
            text);
    }

    [Fact]
    public async Task AVantage_AddsExactlyOneViewLine_AfterHiddenVantage()
    {
        var withView = CreateContext() with
        {
            LocationTexts = new LocationPromptTexts("World.", "Place.", "The hidden vantage."),
            ViewTexts = new ActorViewTexts("Bay frame, curtains, the other trailer beyond.", "Second La-Z-Boy")
        };
        var withoutView = withView with { ViewTexts = null };

        var withText = await Slot.WriteAsync(withView, CancellationToken.None);
        var withoutText = await Slot.WriteAsync(withoutView, CancellationToken.None);

        Assert.Contains("  View: Bay frame, curtains, the other trailer beyond.", withText, StringComparison.Ordinal);
        Assert.DoesNotContain("  View:", withoutText, StringComparison.Ordinal);

        var hidden = withText.IndexOf("  Hidden vantage:", StringComparison.Ordinal);
        var view = withText.IndexOf("  View:", StringComparison.Ordinal);
        var other = withText.IndexOf("  Other locations", StringComparison.Ordinal);
        Assert.True(hidden < view && view < other);

        Assert.Equal(withoutText.Split('\n').Length + 1, withText.Split('\n').Length);
    }

    [Fact]
    public async Task TheViewLineRendersEvenWhenLocationTextsIsNull()
    {
        var context = CreateContext() with
        {
            LocationTexts = null,
            ViewTexts = new ActorViewTexts("The bay view only.", "Bay chair")
        };

        var text = await Slot.WriteAsync(context, CancellationToken.None);

        Assert.Contains("  View: The bay view only.", text, StringComparison.Ordinal);
        Assert.DoesNotContain("  Setting:", text, StringComparison.Ordinal);
        Assert.DoesNotContain("  Scene:", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TrimDropsOtherLocationsFirst_ThenView_ThenHiddenVantage_ThenScene()
    {
        var context = CreateContext() with
        {
            LocationTexts = new LocationPromptTexts("World ambient text.", "Room place text.", "Hidden vantage text."),
            ViewTexts = new ActorViewTexts("Authored view text.", "Vantage A")
        };
        var full = await Slot.WriteAsync(context, CancellationToken.None);

        var otherStart = full.IndexOf("  Other locations", StringComparison.Ordinal);
        var viewStart = full.IndexOf("  View:", StringComparison.Ordinal);
        var hiddenStart = full.IndexOf("  Hidden vantage:", StringComparison.Ordinal);

        var droppedOther = Slot.Trim(full, otherStart);
        Assert.DoesNotContain("Other locations", droppedOther, StringComparison.Ordinal);
        Assert.Contains("  View:", droppedOther, StringComparison.Ordinal);
        Assert.Contains("  Hidden vantage:", droppedOther, StringComparison.Ordinal);

        var droppedView = Slot.Trim(full, viewStart);
        Assert.DoesNotContain("  View:", droppedView, StringComparison.Ordinal);
        Assert.Contains("  Hidden vantage:", droppedView, StringComparison.Ordinal);
        Assert.Contains("  Scene:", droppedView, StringComparison.Ordinal);

        var droppedHidden = Slot.Trim(full, hiddenStart - 1);
        Assert.DoesNotContain("  Hidden vantage:", droppedHidden, StringComparison.Ordinal);
        Assert.DoesNotContain("  View:", droppedHidden, StringComparison.Ordinal);
        Assert.Contains("  Scene:", droppedHidden, StringComparison.Ordinal);
        Assert.Contains("  Setting:", droppedHidden, StringComparison.Ordinal);

        var tiny = Slot.Trim(full, 12);
        Assert.True(tiny.Length <= 12);
        Assert.StartsWith("Current Lo", tiny, StringComparison.Ordinal);
    }

    private static PromptBuildContext CreateContext()
    {
        var session = new RolePlaySession
        {
            Id = Guid.NewGuid().ToString(),
            ScenarioId = "scenario",
            PersonaName = "You",
            PersonaDescription = "A visitor.",
            PersonaRole = "Hero",
            MaxPromptChars = 35000,
            AdaptiveState = new AdaptiveScenarioState
            {
                CurrentPhase = NarrativePhase.BuildUp,
                CurrentSceneLocation = "Bedroom",
                ObservedTurnCount = 1
            }
        };

        return new PromptBuildContext
        {
            Session = session,
            ActorProfile = new ActorProfile
            {
                Kind = ActorProfileKind.Player,
                ActorName = "TestActor",
                ActorRole = "protagonist",
                PerspectiveMode = CharacterPerspectiveMode.FirstPersonInternalMonologue,
                PresentCharacterIds = [],
                AllCharacterIds = []
            },
            Variant = PromptVariant.Character,
            Phase = "BuildUp",
            TurnIndex = 1,
            PositionInTurn = 1,
            TurnActorCount = 1,
            PromptText = "Continue.",
            MaxPromptChars = 35000,
            WorldState = null,
            Scenario = new ResolvedScenarioData
            {
                ScenarioId = "scenario",
                Name = "Scenario",
                Description = "Description",
                PlotDescription = "Plot",
                WorldDescription = "World",
                TimeFrame = null,
                Goals = [],
                Conflicts = [],
                WorldRules = [],
                EnvironmentalDetails = [],
                NarrativeGuidelines = [],
                Characters = [],
                Locations = [new ResolvedLocationData("Kitchen", "The kitchen down the hall.")],
                DefaultSteeringProfileId = null,
                DefaultIntensityProfileId = null,
                DefaultStartingLocationName = null,
                OpeningGuidanceText = null
            },
            Theme = new ResolvedThemeData(),
            Intensity = new ResolvedIntensityData
            {
                ProseStyleDirective = "Prose.",
                VoiceDirective = "Voice.",
                ToneDirective = "Tone.",
                FocusDirective = "Focus.",
                HeatLevelDirective = "Heat."
            },
            WritingStyle = new ResolvedWritingStyleData
            {
                Example = "Example",
                PhaseRuleOfThumb = "Rule",
                StyleHint = "Hint",
                ImmersionDirective = "Immerse.",
                ActionDirective = "Act.",
                WordTargetMin = 100,
                WordTargetMax = 200,
                NarrativeWordTargetMin = 100,
                NarrativeWordTargetMax = 200
            },
            NarrativeTone = new ResolvedNarrativeToneData(),
            EncounterSummaries = [],
            RecentInteractions = [],
            PinnedInteractions = [],
            StagedInteractions = []
        };
    }
}
