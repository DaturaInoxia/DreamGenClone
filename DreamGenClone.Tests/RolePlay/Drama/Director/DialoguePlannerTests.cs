using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-437: the speech planner's bands. The profile is the RANGE (authored per character); the mode is the seeded
/// per-encounter draw; the beat band is the authored climb over committed state, capped by the rung's authored
/// ceiling. The tests pin the no-fallback contract: no stage, counter or invented value anywhere. D-512: the adoration
/// allowance (the third axis) is a mode, not a climb Ã¢â‚¬â€ it activates from the authored arousal floor, as the prior
/// husband-reference allowance did.
/// </summary>
public sealed class DialoguePlannerTests
{
    private static readonly SpeechSettings Settings = new(ArousalLow: 30m, ArousalHigh: 70m, MidClimb: 1, HighClimb: 2, HesitantPull: -1, FinishClimb: 2, AdorationArousalFloor: 45m);

    private static AgentRuntime Agent(decimal arousal) => new(
        "becky",
        "wife",
        AgentControl.Engine,
        Principal: true,
        "Becky",
        "char.becky",
        "living-room",
        new SortedDictionary<string, decimal>(StringComparer.Ordinal) { ["affect.arousal"] = arousal },
        [],
        [],
        [],
        [],
        [],
        []);

    private static IntensityRung Rung(int? ceiling) => new(
        3,
        "sensual",
        new IntensityDirectives("s", "p", "v", "t", "f", "h"),
        [],
        [],
        "Approaching",
        ceiling);

    private static SpeechMode Mode(
        int vocal,
        int explicitBand,
        SpeechAdoration adoration = SpeechAdoration.None,
        int scene = 1,
        SpeechHusbandReference husbandReference = SpeechHusbandReference.None)
        => new(scene, "becky", vocal, explicitBand, adoration, husbandReference, 0.4m, 0.6m);

    [Theory]
    [InlineData(0.0, 0)]
    [InlineData(0.24, 0)]
    [InlineData(0.25, 1)]
    [InlineData(0.99, 3)]
    public void TheBaseline_DrawsInsideTheProfileRange(double draw, int expected)
    {
        // A [0,3] profile: the draw is a uniform on the named stream; Band() maps it onto the range without ever
        // stepping outside it.
        var profile = new SpeechProfile(0, 3, 0, 2, SpeechAdoration.Praise, SpeechHusbandReference.None);
        var mode = DialoguePlanner.Baseline(profile, Agent(0m), Settings, (decimal)draw, 0.0m);

        Assert.Equal(expected, mode.VocalBaseline);
        Assert.Equal(0, mode.ExplicitBaseline);
        Assert.Equal(SpeechAdoration.Praise, mode.Adoration);
        Assert.Equal((decimal)draw, mode.VocalDraw);
    }

    [Fact]
    public void TheBaseline_NeverLeavesTheProfile()
    {
        var quiet = new SpeechProfile(0, 1, 0, 1, SpeechAdoration.None, SpeechHusbandReference.None);
        var bold = new SpeechProfile(2, 5, 1, 3, SpeechAdoration.Compare, SpeechHusbandReference.None);
        foreach (var draw in new[] { 0m, 0.1m, 0.5m, 0.9m, 0.999999m })
        {
            var quietMode = DialoguePlanner.Baseline(quiet, Agent(0m), Settings, draw, draw);
            Assert.InRange(quietMode.VocalBaseline, 0, 1);
            Assert.InRange(quietMode.ExplicitBaseline, 0, 1);

            var boldMode = DialoguePlanner.Baseline(bold, Agent(0m), Settings, draw, draw);
            Assert.InRange(boldMode.VocalBaseline, 2, 5);
            Assert.InRange(boldMode.ExplicitBaseline, 1, 3);
        }
    }

    [Fact]
    public void TheSameCharacter_DiffersAcrossEncounterSeeds()
    {
        // Ã‚Â§0 ruling 5: the same woman does not deliver the same vocal mode every encounter, but she never exceeds her
        // own range. Two draws of a wide range must be able to land on different bands.
        var profile = new SpeechProfile(0, 5, 0, 3, SpeechAdoration.None, SpeechHusbandReference.None);
        var low = DialoguePlanner.Baseline(profile, Agent(0m), Settings, 0.01m, 0.01m);
        var high = DialoguePlanner.Baseline(profile, Agent(0m), Settings, 0.99m, 0.99m);

        Assert.True(low.VocalBaseline < high.VocalBaseline);
        Assert.Equal(SpeechAdoration.None, low.Adoration);
        Assert.Equal(SpeechAdoration.None, high.Adoration);
    }

    [Fact]
    public void AReservedProfile_StaysQuietThroughEveryArousal()
    {
        // The doc's arc: a reserved woman goes from V0 to V2 across an evening Ã¢â‚¬â€ a [0,1] profile can never speak
        // louder than V1, however hot the night gets (the profile is the character; the climb only moves inside it).
        var profile = new SpeechProfile(0, 1, 0, 1, SpeechAdoration.None, SpeechHusbandReference.None);
        var mode = DialoguePlanner.Baseline(profile, Agent(0m), Settings, 0.99m, 0.99m);

        foreach (var arousal in new[] { 0m, 30m, 60m, 95m })
        {
            var beat = DialoguePlanner.Beat(mode, profile, Agent(arousal), null, Rung(1), Settings, isFinish: false, "rung.3");
            Assert.NotNull(beat);
            Assert.InRange(beat.Vocal, 0, 1);
            Assert.InRange(beat.Explicit, 0, 1);
        }
    }

    [Fact]
    public void ABoldProfile_ReachesTheTopOfItsRange()
    {
        var profile = new SpeechProfile(2, 5, 1, 3, SpeechAdoration.Compare, SpeechHusbandReference.None);
        var mode = DialoguePlanner.Baseline(profile, Agent(0m), Settings, 0.99m, 0.99m);

        var beat = DialoguePlanner.Beat(mode, profile, Agent(90m), "hungry", Rung(3), Settings, isFinish: false, "rung.3");

        Assert.NotNull(beat);
        Assert.Equal(5, beat.Vocal);
        Assert.Equal(3, beat.Explicit);
    }

    [Fact]
    public void TheRungCeilingCapsExplicitness_NeverVocal()
    {
        // Ã‚Â§0 ruling 1: the resolved rung caps the X band (the ruled map: mid rungs cap at X1) while volume rides free.
        var profile = new SpeechProfile(0, 5, 0, 3, SpeechAdoration.None, SpeechHusbandReference.None);
        var mode = Mode(vocal: 4, explicitBand: 3);

        var beat = DialoguePlanner.Beat(mode, profile, Agent(90m), null, Rung(1), Settings, isFinish: false, "rung.3");

        Assert.NotNull(beat);
        Assert.Equal(1, beat.Explicit);
        Assert.Equal(5, beat.Vocal);
    }

    [Fact]
    public void ANoneAdorationProfile_NeverAdores()
    {
        var profile = new SpeechProfile(0, 5, 0, 3, SpeechAdoration.None, SpeechHusbandReference.None);
        var mode = DialoguePlanner.Baseline(profile, Agent(0m), Settings, 0.99m, 0.99m);

        var beat = DialoguePlanner.Beat(mode, profile, Agent(95m), null, Rung(3), Settings, isFinish: true, "rung.3");

        Assert.NotNull(beat);
        Assert.False(beat.AdorationPermitted);
        Assert.Equal(SpeechAdoration.None, beat.AdorationAllowance);
    }

    [Fact]
    public void TheAdorationAllowance_ActivatesOnlyFromTheAuthoredFloor()
    {
        var profile = new SpeechProfile(0, 5, 0, 3, SpeechAdoration.Compare, SpeechHusbandReference.None);
        var mode = DialoguePlanner.Baseline(profile, Agent(0m), Settings, 0.99m, 0.99m);

        var below = DialoguePlanner.Beat(mode, profile, Agent(44m), null, Rung(3), Settings, isFinish: false, "rung.3");
        var at = DialoguePlanner.Beat(mode, profile, Agent(45m), null, Rung(3), Settings, isFinish: false, "rung.3");

        Assert.NotNull(below);
        Assert.NotNull(at);
        Assert.False(below.AdorationPermitted);
        Assert.True(at.AdorationPermitted);
        Assert.Equal(SpeechAdoration.Compare, at.AdorationAllowance);
    }

    [Fact]
    public void TheHusbandReferenceAllowance_IsIndependentOfAdoration_AndActivatesOnlyFromTheSharedFloor()
    {
        // D-525: the other man's husband-reference allowance is a second content mode: it shares the authored content
        // floor (D-512's adorationArousalFloor), is copied into the mode, and does not ride the adoration band.
        var profile = new SpeechProfile(0, 5, 0, 3, SpeechAdoration.None, SpeechHusbandReference.Compare);
        var mode = DialoguePlanner.Baseline(profile, Agent(0m), Settings, 0.99m, 0.99m);

        Assert.Equal(SpeechAdoration.None, mode.Adoration);
        Assert.Equal(SpeechHusbandReference.Compare, mode.HusbandReference);

        var below = DialoguePlanner.Beat(mode, profile, Agent(44m), null, Rung(3), Settings, isFinish: false, "rung.3");
        var at = DialoguePlanner.Beat(mode, profile, Agent(45m), null, Rung(3), Settings, isFinish: false, "rung.3");

        Assert.NotNull(below);
        Assert.NotNull(at);
        Assert.False(below.HusbandReferencePermitted);
        Assert.False(below.AdorationPermitted);
        Assert.True(at.HusbandReferencePermitted);
        Assert.False(at.AdorationPermitted);
        Assert.Equal(SpeechHusbandReference.Compare, at.HusbandReferenceAllowance);
    }

    [Fact]
    public void ANoneHusbandReferenceProfile_NeverReferencesTheHusband_WhileAdorationStaysIndependent()
    {
        var profile = new SpeechProfile(0, 5, 0, 3, SpeechAdoration.Adore, SpeechHusbandReference.None);
        var mode = DialoguePlanner.Baseline(profile, Agent(0m), Settings, 0.99m, 0.99m);

        var beat = DialoguePlanner.Beat(mode, profile, Agent(95m), null, Rung(3), Settings, isFinish: true, "rung.3");

        Assert.NotNull(beat);
        Assert.False(beat.HusbandReferencePermitted);
        Assert.Equal(SpeechHusbandReference.None, beat.HusbandReferenceAllowance);
        Assert.True(beat.AdorationPermitted);
    }

    [Fact]
    public void TheHesitantRegister_HoldsTheBandDown_OneStep()
    {
        var profile = new SpeechProfile(0, 5, 0, 3, SpeechAdoration.None, SpeechHusbandReference.None);
        var mode = Mode(vocal: 2, explicitBand: 1);

        var midClimb = DialoguePlanner.Beat(mode, profile, Agent(60m), null, Rung(3), Settings, isFinish: false, "rung.3");
        var hesitant = DialoguePlanner.Beat(mode, profile, Agent(60m), "hesitant", Rung(3), Settings, isFinish: false, "rung.3");

        Assert.NotNull(midClimb);
        Assert.NotNull(hesitant);
        Assert.Equal(midClimb.Vocal - 1, hesitant.Vocal);
        Assert.Equal(midClimb.Explicit - 1, hesitant.Explicit);
    }

    [Fact]
    public void AFinishBeat_ClimbsTowardTheTop()
    {
        var profile = new SpeechProfile(0, 5, 0, 3, SpeechAdoration.None, SpeechHusbandReference.None);
        var mode = Mode(vocal: 2, explicitBand: 1);

        var act = DialoguePlanner.Beat(mode, profile, Agent(60m), null, Rung(3), Settings, isFinish: false, "rung.3");
        var finish = DialoguePlanner.Beat(mode, profile, Agent(60m), null, Rung(3), Settings, isFinish: true, "rung.3");

        Assert.NotNull(act);
        Assert.NotNull(finish);
        // The vocal climb lands mid-range; the explicit climb saturates at the profile's own top band (X3) Ã¢â‚¬â€ the range
        // is the ceiling, never crossed.
        Assert.Equal(act.Vocal + 2, finish.Vocal);
        Assert.Equal(3, finish.Explicit);
        Assert.True(finish.Vocal > act.Vocal);
    }

    [Fact]
    public void AnAgentWithNoArousal_GetsNoBand_NeverADefault()
    {
        var profile = new SpeechProfile(0, 5, 0, 3, SpeechAdoration.None, SpeechHusbandReference.None);
        var agent = new AgentRuntime(
            "guest",
            "guest",
            AgentControl.Engine,
            Principal: false,
            "Guest",
            "char.guest-1",
            "living-room",
            [],
            [],
            [],
            [],
            [],
            [],
            []);

        var beat = DialoguePlanner.Beat(Mode(2, 1), profile, agent, null, Rung(3), Settings, isFinish: false, "rung.3");

        Assert.Null(beat);
    }

    [Fact]
    public void ARungWithoutAnAuthoredCeiling_FailsByName()
    {
        var profile = new SpeechProfile(0, 5, 0, 3, SpeechAdoration.None, SpeechHusbandReference.None);

        var error = Assert.Throws<DramaConfigurationException>(
            () => DialoguePlanner.Beat(Mode(2, 1), profile, Agent(60m), null, Rung(null), Settings, isFinish: false, "rung.9"));

        Assert.Contains("speechExplicitnessCeiling", error.Message, StringComparison.Ordinal);
        Assert.Contains("DRAMA-CFG-002", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnInconsistentProgressionPolicy_FailsByName()
    {
        var broken = new SpeechSettings(ArousalLow: 70m, ArousalHigh: 30m, MidClimb: 1, HighClimb: 2, HesitantPull: -1, FinishClimb: 2, AdorationArousalFloor: 45m);

        var error = Assert.Throws<DramaConfigurationException>(
            () => DialoguePlanner.Baseline(new SpeechProfile(0, 3, 0, 2, SpeechAdoration.None, SpeechHusbandReference.None), Agent(0m), broken, 0.5m, 0.5m));

        Assert.Contains("arousalLow", error.Message, StringComparison.Ordinal);
        Assert.Contains("DRAMA-CFG-002", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheResolution_RequiresTheSeedPin_WhenOptionsAreAuthored()
    {
        // Ã‚Â§0 ruling 11: a character with authored speechOptions runs on the genesis seed's pinned profile; a session
        // created before the options were authored fails by name (re-genesis per I-19), never on a default.
        var definition = Definition(new SpeechProfile(0, 3, 0, 2, SpeechAdoration.Praise, SpeechHusbandReference.None), options: true);
        var pinned = new SpeechProfile(1, 4, 1, 2, SpeechAdoration.Praise, SpeechHusbandReference.None);

        Assert.Equal(pinned, DialoguePlanner.Resolve(definition, "becky", pinned));

        var error = Assert.Throws<DramaConfigurationException>(() => DialoguePlanner.Resolve(definition, "becky", null));
        Assert.Contains("speechOptions", error.Message, StringComparison.Ordinal);
        Assert.Contains("re-genesis'd", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheResolution_UsesTheStandingProfile_WhenNoOptionsAreAuthored()
    {
        var standing = new SpeechProfile(0, 3, 0, 2, SpeechAdoration.Praise, SpeechHusbandReference.None);
        var definition = Definition(standing, options: false);

        Assert.Equal(standing, DialoguePlanner.Resolve(definition, "becky", null));
        Assert.Equal(standing, DialoguePlanner.Resolve(definition, "becky", standing));
    }

    private static CharacterDefinition Definition(SpeechProfile profile, bool options)
        => new(
            new CharacterIdentity(CharacterIdentitySource.ScenarioCharacter, null),
            new CharacterPresets(new PresetOptions([]), new PresetOptions([]), null),
            null,
            [],
            [],
            "voice",
            null,
            null,
            null,
            profile,
            options
                ? [new SpeechProfileOption(new SpeechProfile(1, 4, 1, 2, SpeechAdoration.Praise, SpeechHusbandReference.None), 1m)]
                : null);
}
