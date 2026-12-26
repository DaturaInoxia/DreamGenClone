using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

/// <summary>
/// D-568: the facade-voice reader's three committed readings — the frame (R5: Public+Covered, the D-549 reading),
/// the binding-slot role (R8: wife, every bound other man, the husband only when Participant), and the live
/// facade-scoped cover (R6). No fallback and no default: a flagged mode without a bound wife or without a frame on
/// a continuation fails <c>DRAMA-CFG-003</c>; a null or legacy frame is simply not the facade voice.
/// </summary>
public sealed class FacadeVoiceTests
{
    private const string Wife = "becky";
    private const string Other = "dean";

    private static readonly Func<EncounterFrame> CoveredFacade = () => Frame(
        EncounterSetting.Public, EncounterExposure.Covered, EncounterHusbandRole.Participant);

    private static EncounterFrame Frame(
        EncounterSetting setting,
        EncounterExposure exposure,
        EncounterHusbandRole husbandRole)
        => new(
            EncounterNumber: 1,
            SceneNumber: 1,
            SituationKind: ActSituationKind.Facade,
            DurationIntent: DurationIntentKind.Ordinary,
            PolicyId: "policy.test",
            ActBudget: 2,
            FinishAllowed: true,
            BudgetReason: "test",
            StartRungMode: StartRungMode.Any,
            LocationPolicy: EncounterLocationPolicy.CurrentOnly,
            RouteRequired: false,
            MayRouteToPrivate: false,
            PrivacyFloor: 0m,
            OpenSceneLocationId: "living-room",
            CurrentLocationId: "living-room",
            RouteDestinationId: null,
            RouteCompletedAtStep: null,
            Axes: new EncounterAxes(setting, exposure, husbandRole, EncounterTime.Brief, EncounterOrigin.Spontaneous,
                EncounterOtherManBand.One),
            MaterialContext: "the party",
            FinishPolicy: EncounterFinishPolicy.SingleFinishEnds,
            AllowPartialDepartureContinuation: false,
            Disposition: EncounterDisposition.Active);

    private static SpeechMode Mode(bool facadeVoice = true)
        => new(1, Wife, 2, 1, SpeechAdoration.None, SpeechHusbandReference.None, 0.4m, 0.6m, null, facadeVoice);

    private static Fact FacadeScopedCover(string other = Other)
        => new(
            "f-cover",
            FacadeCover.CoverFactType,
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = Wife,
                ["b"] = other,
                ["kind"] = "sofa",
                [FacadeCover.ScopeArg] = FacadeCover.FacadeScope,
            },
            "Engine",
            FactChannels.Private,
            Truth: true,
            ClockMinute: 100,
            StepIndex: 2,
            IsMilestone: false,
            PlannedCheckId: null,
            EvidenceSpan: null);

    [Fact]
    public void DrawCondition_IsPublicCoveredAndNothingElse()
    {
        // R5 (D-549): the draw condition is the frame reading Public + Covered.
        Assert.True(FacadeVoice.DrawCondition(CoveredFacade()));
        // Private (exposure must be None when Private) is never the facade voice.
        Assert.False(FacadeVoice.DrawCondition(Frame(EncounterSetting.Private, EncounterExposure.None, EncounterHusbandRole.Participant)));
        // Public with no cover reads Exposed, not Covered — never the facade voice.
        Assert.False(FacadeVoice.DrawCondition(Frame(EncounterSetting.Public, EncounterExposure.Exposed, EncounterHusbandRole.Participant)));
        // A covered Public frame with the husband as KnownWatcher is still a facade.
        Assert.True(FacadeVoice.DrawCondition(Frame(EncounterSetting.Public, EncounterExposure.Covered, EncounterHusbandRole.KnownWatcher)));
    }

    [Fact]
    public void DrawCondition_IsFalseForANullFrameAndALegacyFrameWithoutAxes()
    {
        // A null frame (opening exemption, D-544) or a legacy frame without policy axes is not a covered facade —
        // false, never a substituted reading.
        Assert.False(FacadeVoice.DrawCondition(null));

        var legacy = CoveredFacade() with { Axes = null };
        Assert.False(FacadeVoice.DrawCondition(legacy));
    }

    [Fact]
    public void AppliesTo_CoversTheWifeEveryBoundOtherManAndTheParticipantHusband()
    {
        var frame = CoveredFacade();

        Assert.True(FacadeVoice.AppliesTo(frame, DramaRoles.Wife));
        Assert.True(FacadeVoice.AppliesTo(frame, DramaRoles.Other));
        Assert.True(FacadeVoice.AppliesTo(frame, "other2"));
        Assert.True(FacadeVoice.AppliesTo(frame, DramaRoles.Husband));
    }

    [Fact]
    public void AppliesTo_ExcludesTheOutsiderKnownWatcherAbsentHusbandAndBackgroundRoles()
    {
        Assert.False(FacadeVoice.AppliesTo(Frame(EncounterSetting.Public, EncounterExposure.Covered, EncounterHusbandRole.Outsider), DramaRoles.Husband));
        Assert.False(FacadeVoice.AppliesTo(Frame(EncounterSetting.Public, EncounterExposure.Covered, EncounterHusbandRole.KnownWatcher), DramaRoles.Husband));
        Assert.False(FacadeVoice.AppliesTo(Frame(EncounterSetting.Public, EncounterExposure.Covered, EncounterHusbandRole.Absent), DramaRoles.Husband));
        Assert.False(FacadeVoice.AppliesTo(CoveredFacade(), "host"));
        Assert.False(FacadeVoice.AppliesTo(CoveredFacade(), null));
    }

    [Fact]
    public void AppliesTo_IsFalseOnANonFacadeFrameWhateverTheRole()
    {
        var exposed = Frame(EncounterSetting.Public, EncounterExposure.Exposed, EncounterHusbandRole.Participant);

        Assert.False(FacadeVoice.AppliesTo(exposed, DramaRoles.Wife));
        Assert.False(FacadeVoice.AppliesTo(exposed, DramaRoles.Other));
        Assert.False(FacadeVoice.AppliesTo(null, DramaRoles.Wife));
    }

    [Fact]
    public void CoverHolds_ReadsTheFacadeScopedCoverAndRejectsTheOrdinaryOne()
    {
        // R6: the live cover is the facade-scoped cover, never the ordinary private-room cover (D-523's scope mark).
        Assert.True(FacadeVoice.CoverHolds([FacadeScopedCover()], Wife, [Other]));

        var ordinary = FacadeScopedCover() with
        {
            Args = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = Wife,
                ["b"] = Other,
                ["kind"] = "sofa",
            },
        };
        Assert.False(FacadeVoice.CoverHolds([ordinary], Wife, [Other]));
        Assert.False(FacadeVoice.CoverHolds([], Wife, [Other]));
    }

    [Fact]
    public void CoverHolds_WithNoBoundWife_FailsCfg003()
    {
        // A flagged mode with no bound wife is a configuration failure: no default wife is substituted.
        var error = Assert.Throws<DramaConfigurationException>(
            () => FacadeVoice.CoverHolds([FacadeScopedCover()], string.Empty, [Other]));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("wife", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true, true)]   // live facade cover holds
    [InlineData(false, false)] // released (or never taken) cover
    public void Active_OnAContinuationTheLiveCoverDecides(bool coverHolds, bool expected)
    {
        // R6 live cover: while the facade-scoped cover is in force the facade voice is active; leaving cover
        // restores the ordinary speech, and the same reading resumes it when the cover is retaken.
        Assert.Equal(expected, FacadeVoice.Active(Mode(), CoveredFacade(), DramaRoles.Wife, coverHolds, isOpeningBeat: false));
    }

    [Fact]
    public void Active_AnOrdinaryCoverIsNotFacadeCover()
    {
        // The ordinary private-room cover never reads as live facade cover: HasCoverInForce would accept it,
        // CoverHolds never does, so the beat stays ordinary.
        Assert.False(FacadeVoice.Active(Mode(), CoveredFacade(), DramaRoles.Wife, facadeCoverHolds: false, isOpeningBeat: false));
    }

    [Fact]
    public void Active_AnUnflaggedModeNeverSpeaksTheFacadeVoice()
    {
        Assert.False(FacadeVoice.Active(Mode(facadeVoice: false), CoveredFacade(), DramaRoles.Wife, true, isOpeningBeat: true));
        Assert.False(FacadeVoice.Active(Mode(facadeVoice: false), CoveredFacade(), DramaRoles.Wife, true, isOpeningBeat: false));
    }

    [Fact]
    public void Active_OnTheOpeningBeatTheFrameAndRoleDecideWithNoCoverFactYet()
    {
        // D-544: the opening act is legal through the room cover before the cover fact commits — the frame reading
        // and the eligible role are the whole test.
        Assert.True(FacadeVoice.Active(Mode(), CoveredFacade(), DramaRoles.Other, facadeCoverHolds: false, isOpeningBeat: true));
        Assert.False(FacadeVoice.Active(Mode(), Frame(EncounterSetting.Public, EncounterExposure.Exposed, EncounterHusbandRole.Participant), DramaRoles.Wife, false, isOpeningBeat: true));
        Assert.False(FacadeVoice.Active(Mode(), null, DramaRoles.Wife, false, isOpeningBeat: true));
    }

    [Fact]
    public void Active_AFlaggedContinuationWithoutAFrame_FailsCfg003()
    {
        // The frame is required on a continuation, never defaulted; the failure names the agent and the mode.
        var error = Assert.Throws<DramaConfigurationException>(
            () => FacadeVoice.Active(Mode(), null, DramaRoles.Wife, false, isOpeningBeat: false));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains(Wife, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Active_AnUnflaggedContinuationWithoutAFrame_StaysOrdinary()
    {
        // The frame is only required for a flagged mode; an unflagged mode without a frame is simply ordinary.
        Assert.False(FacadeVoice.Active(Mode(facadeVoice: false), null, DramaRoles.Wife, false, isOpeningBeat: false));
    }
}