using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;

namespace DreamGenClone.Tests.RolePlay.Drama.Ui;

/// <summary>
/// D-527 Phase 6 Slice 6C (I-68): verifies <see cref="DramaWorkspaceCastAdmissionModel"/> options/capacity gating,
/// candidate-scoped 4-axis speech filtering, fail-fast required-field validation, submission error propagation, and
/// the <c>DramaWorkspace.razor</c> guided "Introduce Other Man" drawer contract.
/// </summary>
public sealed class DramaWorkspaceCastAdmissionTests
{
    private const string SessionId = "session-ui-1";
    private const string ScenarioId = "the-party";
    private const string SamGuid = "4684be8f-73d4-4599-bd9b-3369eddba7d3";
    private const string MarcusGuid = "7a1d5e21-8b42-4f93-a9a2-5d198a3c4e77";

    private static readonly string WorkspacePath = Path.Combine(
        TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Pages", "DramaWorkspace.razor");

    [Fact]
    public void Model_CapacityDisplayAndAtCapacityBlock_AreExplicitAndFailFast()
    {
        var openModel = new DramaWorkspaceCastAdmissionModel(BuildOptions(currentOtherMen: 1, maxOtherMen: 2));
        Assert.Equal("1 / 2", openModel.CapacityLabel);
        Assert.True(openModel.CanAdmit);
        Assert.False(openModel.IsAtCapacity);

        var fullModel = new DramaWorkspaceCastAdmissionModel(BuildOptions(currentOtherMen: 2, maxOtherMen: 2));
        Assert.Equal("2 / 2", fullModel.CapacityLabel);
        Assert.False(fullModel.CanAdmit);
        Assert.True(fullModel.IsAtCapacity);

        var err = Assert.Throws<DramaConfigurationException>(() => fullModel.BuildRequest());
        Assert.Equal("DRAMA-CFG-002", err.Code);
        Assert.Contains("2 / 2", err.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Model_SwitchingCandidate_FiltersFourAxisSpeechChoicesAndClearsStalePins()
    {
        var model = new DramaWorkspaceCastAdmissionModel(BuildOptions(currentOtherMen: 1, maxOtherMen: 3));

        // Before picking a candidate, speech choice lists are empty.
        Assert.Null(model.SelectedCandidateSpeechAxes);
        Assert.Empty(model.ActiveVocalChoices);

        // Select Sam (vocal 1..3, explicit 0..2, adoration Praise, husbandRef Mention).
        model.SelectCandidate(SamGuid);
        Assert.Equal(["1", "2", "3"], model.ActiveVocalChoices.Select(c => c.Key).ToList());
        Assert.Equal(["0", "1", "2"], model.ActiveExplicitChoices.Select(c => c.Key).ToList());
        Assert.Equal(["None", "Praise"], model.ActivePussyAdorationChoices.Select(c => c.Key).ToList());
        Assert.Equal(["None", "Mention"], model.ActiveHusbandReferenceChoices.Select(c => c.Key).ToList());

        model.SelectedVocal = "3";
        model.SelectedExplicit = "2";
        model.SelectedPussyAdoration = nameof(SpeechAdoration.Praise);
        model.SelectedHusbandReference = nameof(SpeechHusbandReference.Mention);

        // Switching to Marcus (vocal 0..2, explicit 0..1, adoration Adore, husbandRef Claim) clears stale pins!
        model.SelectCandidate(MarcusGuid);
        Assert.Equal(string.Empty, model.SelectedVocal);
        Assert.Equal(string.Empty, model.SelectedExplicit);
        Assert.Equal(string.Empty, model.SelectedPussyAdoration);
        Assert.Equal(string.Empty, model.SelectedHusbandReference);
        Assert.Equal(["0", "1", "2"], model.ActiveVocalChoices.Select(c => c.Key).ToList());
        Assert.Equal(["0", "1"], model.ActiveExplicitChoices.Select(c => c.Key).ToList());
        Assert.Equal(["None", "Praise", "Adore"], model.ActivePussyAdorationChoices.Select(c => c.Key).ToList());
        Assert.Equal(["None", "Mention", "Compare", "Claim"], model.ActiveHusbandReferenceChoices.Select(c => c.Key).ToList());
    }

    [Fact]
    public async Task Model_MissingRequiredFieldsFailFast_AndCompleteRequestSubmitsCleanlyForRoomAndOffStage()
    {
        var model = new DramaWorkspaceCastAdmissionModel(BuildOptions(currentOtherMen: 1, maxOtherMen: 3));

        // 1. Missing candidate
        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(() => model.BuildRequest()).Code);

        // 2. Missing personality preset
        model.SelectCandidate(SamGuid);
        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(() => model.BuildRequest()).Code);

        // 3. Missing sexual-self preset
        model.SelectedPersonalityKey = "om.charmer";
        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(() => model.BuildRequest()).Code);

        // 4. Missing arrival location
        model.SelectedSexualSelfKey = "sexself.high-libido";
        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(() => model.BuildRequest()).Code);

        // 5. Missing DQ-18 partner origins (wife, husband, existing other man)
        model.SelectedLocationKey = "living-room";
        model.SetPartnerOrigin("becky", "origin.husbands-friend");
        model.SetPartnerOrigin("ken", "origin.mutual-friend");
        var missingDeanErr = Assert.Throws<DramaConfigurationException>(() => model.BuildRequest());
        Assert.Equal("DRAMA-CFG-002", missingDeanErr.Code);
        Assert.Contains("Dean", missingDeanErr.Message, StringComparison.Ordinal);

        // 6. Complete room arrival + 4-axis speech pins -> builds and submits cleanly!
        model.SetPartnerOrigin("dean", "origin.stranger");
        model.SelectedVocal = "2";
        model.SelectedExplicit = "1";
        model.SelectedPussyAdoration = nameof(SpeechAdoration.Praise);
        model.SelectedHusbandReference = nameof(SpeechHusbandReference.Mention);

        var spy = new SpySessionService();
        var result = await model.SubmitAsync(spy);
        Assert.Equal(SamGuid, result.AgentId);
        Assert.NotNull(spy.LastRequest);
        Assert.False(spy.LastRequest!.OffStage);
        Assert.Equal("living-room", spy.LastRequest.ArrivalLocationId);
        Assert.Equal(2, spy.LastRequest.SpeechVocal);
        Assert.Equal(1, spy.LastRequest.SpeechExplicit);
        Assert.Equal(SpeechAdoration.Praise, spy.LastRequest.SpeechAdoration);
        Assert.Equal(SpeechHusbandReference.Mention, spy.LastRequest.SpeechHusbandReference);
        Assert.Equal(3, spy.LastRequest.PairOrigins.Count);

        // 7. Off-stage arrival sets OffStage = true and ArrivalLocationId = null!
        model.SelectedLocationKey = LocationVocabulary.OffStageId;
        var offStageRequest = model.BuildRequest();
        Assert.True(offStageRequest.OffStage);
        Assert.Null(offStageRequest.ArrivalLocationId);

        // 8. Service error propagates verbatim without swallowing!
        var failing = new SpySessionService(
            new DramaConfigurationException("DRAMA-CFG-001", "Retired CharacterDefinition."));
        var propagated = await Assert.ThrowsAsync<DramaConfigurationException>(() => model.SubmitAsync(failing));
        Assert.Equal("DRAMA-CFG-001", propagated.Code);
    }

    [Fact]
    public void DramaWorkspaceRazor_RendersGuidedIntroduceOtherManDrawerWithoutRawIdsOrForbiddenOnInput()
    {
        var source = File.ReadAllText(WorkspacePath);
        var codeStart = source.IndexOf("@code", StringComparison.Ordinal);
        Assert.True(codeStart > 0);
        var markup = source[..codeStart];
        var identifierStart = markup.IndexOf("IDENTIFIER SURFACE", StringComparison.Ordinal);
        Assert.True(identifierStart > 0);
        var mainMarkup = markup[..identifierStart];

        // Guided drawer controls & capacity badge.
        Assert.Contains("Introduce Other Man", mainMarkup, StringComparison.Ordinal);
        Assert.Contains("@_admissionModel.CapacityLabel", mainMarkup, StringComparison.Ordinal);
        Assert.Contains("id=\"drama-admit-candidate\"", mainMarkup, StringComparison.Ordinal);
        Assert.Contains("id=\"drama-admit-personality\"", mainMarkup, StringComparison.Ordinal);
        Assert.Contains("id=\"drama-admit-sexual-self\"", mainMarkup, StringComparison.Ordinal);
        Assert.Contains("id=\"drama-admit-location\"", mainMarkup, StringComparison.Ordinal);
        Assert.Contains("id=\"drama-admit-speech-vocal\"", mainMarkup, StringComparison.Ordinal);
        Assert.Contains("id=\"drama-admit-speech-explicit\"", mainMarkup, StringComparison.Ordinal);
        Assert.Contains("id=\"drama-admit-speech-adoration\"", mainMarkup, StringComparison.Ordinal);
        Assert.Contains("id=\"drama-admit-speech-husband-ref\"", mainMarkup, StringComparison.Ordinal);
        Assert.Contains("Required relationship origins", mainMarkup, StringComparison.Ordinal);
        Assert.Contains("Introduce to Session", mainMarkup, StringComparison.Ordinal);
        Assert.Contains("_admissionErrorCode", mainMarkup, StringComparison.Ordinal);

        // Calls IDramaSessionService & refreshes workspace via LoadAsync() on success, and closes drawer on LoadAsync().
        Assert.Contains("Drama.LoadCastAdmissionOptionsAsync(sessionId)", source, StringComparison.Ordinal);
        Assert.Contains("_admissionModel.SubmitAsync(Drama)", source, StringComparison.Ordinal);
        Assert.Contains("CatalogBuilder.LoadAsync(_record, settings, committedSteps)", source, StringComparison.Ordinal);

        var loadAsyncStart = source.IndexOf("private async Task LoadAsync()", StringComparison.Ordinal);
        var loadCoreStart = source.IndexOf("private async Task LoadCoreAsync()", StringComparison.Ordinal);
        Assert.True(loadAsyncStart > 0 && loadCoreStart > loadAsyncStart);
        var loadAsyncBody = source[loadAsyncStart..loadCoreStart];
        Assert.Contains("CloseAdmissionDrawer();", loadAsyncBody, StringComparison.Ordinal);

        // Main page invariant: zero raw ID tokens before IDENTIFIER SURFACE.
        Assert.DoesNotContain("SessionId", mainMarkup, StringComparison.Ordinal);
        Assert.DoesNotContain("ScenarioId", mainMarkup, StringComparison.Ordinal);
        Assert.DoesNotContain("AgentId", mainMarkup, StringComparison.Ordinal);
        Assert.DoesNotContain("EntryId", mainMarkup, StringComparison.Ordinal);
        Assert.DoesNotContain("StepId", mainMarkup, StringComparison.Ordinal);
        Assert.DoesNotContain(".Id", mainMarkup, StringComparison.Ordinal);

        // Hard rule: no per-keystroke @oninput bindings.
        Assert.DoesNotContain("@oninput", source, StringComparison.Ordinal);
        Assert.DoesNotContain("@bind:event=\"oninput\"", source, StringComparison.Ordinal);
    }

    private static DramaCastAdmissionOptions BuildOptions(int currentOtherMen, int maxOtherMen)
        => new(
            SessionId,
            ScenarioId,
            currentOtherMen,
            maxOtherMen,
            CanAdmit: currentOtherMen < maxOtherMen,
            Candidates:
            [
                new DramaCastAdmissionCandidateOption(
                    SamGuid,
                    "Sam",
                    "char.sam",
                    "Character library",
                    new SpeechProfile(1, 3, 0, 2, SpeechAdoration.Praise, SpeechHusbandReference.Mention)),
                new DramaCastAdmissionCandidateOption(
                    MarcusGuid,
                    "Marcus",
                    "char.marcus",
                    "Scenario character",
                    new SpeechProfile(0, 2, 0, 1, SpeechAdoration.Adore, SpeechHusbandReference.Claim)),
            ],
            PersonalityPresets:
            [
                new DramaCastAdmissionPresetOption("om.nice-guy", "Nice Guy"),
                new DramaCastAdmissionPresetOption("om.charmer", "Charmer"),
            ],
            SexualSelfPresets:
            [
                new DramaCastAdmissionPresetOption("sexself.high-libido", "High Libido"),
            ],
            OriginTypes:
            [
                new DramaCastAdmissionOriginOption("origin.husbands-friend", "Husband's Friend"),
                new DramaCastAdmissionOriginOption("origin.mutual-friend", "Mutual Friend"),
                new DramaCastAdmissionOriginOption("origin.stranger", "Stranger"),
            ],
            RequiredPartners:
            [
                new DramaCastAdmissionPartnerOption("becky", "Becky", DramaRoles.Wife),
                new DramaCastAdmissionPartnerOption("ken", "Ken", DramaRoles.Husband),
                new DramaCastAdmissionPartnerOption("dean", "Dean", DramaRoles.Other),
            ],
            Locations:
            [
                new DramaCastAdmissionLocationOption("living-room", "Living Room", IsOffStage: false),
                new DramaCastAdmissionLocationOption("garden", "Garden", IsOffStage: false),
                new DramaCastAdmissionLocationOption(LocationVocabulary.OffStageId, "Off-stage (not yet in a room)", IsOffStage: true),
            ],
            VocalChoices:
            [
                new DramaCastAdmissionSpeechChoice("0", "V0 — silent"),
                new DramaCastAdmissionSpeechChoice("1", "V1 — quiet"),
                new DramaCastAdmissionSpeechChoice("2", "V2 — murmuring"),
                new DramaCastAdmissionSpeechChoice("3", "V3 — speaking"),
            ],
            ExplicitChoices:
            [
                new DramaCastAdmissionSpeechChoice("0", "X0 — none"),
                new DramaCastAdmissionSpeechChoice("1", "X1 — suggestive"),
                new DramaCastAdmissionSpeechChoice("2", "X2 — explicit"),
            ],
            PussyAdorationChoices:
            [
                new DramaCastAdmissionSpeechChoice("None", "none"),
                new DramaCastAdmissionSpeechChoice("Praise", "praise"),
                new DramaCastAdmissionSpeechChoice("Adore", "adore"),
            ],
            HusbandReferenceChoices:
            [
                new DramaCastAdmissionSpeechChoice("None", "none"),
                new DramaCastAdmissionSpeechChoice("Mention", "mention"),
                new DramaCastAdmissionSpeechChoice("Compare", "compare"),
                new DramaCastAdmissionSpeechChoice("Claim", "claim"),
            ]);

    private sealed class SpySessionService : IDramaSessionService
    {
        private readonly Exception? _failure;

        public SpySessionService(Exception? failure = null) => _failure = failure;

        public DramaCastAdmissionRequest? LastRequest { get; private set; }

        public Task<DramaCastAdmissionResult> AdmitOtherManAsync(
            DramaCastAdmissionRequest request,
            CancellationToken cancellationToken = default)
        {
            LastRequest = request;
            if (_failure is not null)
            {
                throw _failure;
            }

            return Task.FromResult(new DramaCastAdmissionResult(
                "step-2",
                2,
                request.AgentId,
                request.DisplayName ?? request.AgentId,
                request.ArrivalLocationId,
                "hash-before",
                "hash-after",
                2,
                3));
        }

        public Task<GenesisSeed> RepinAsync(string sessionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<GenesisSeed> CreateGenesisDraftAsync(string sessionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<GenesisSeed?> GetGenesisDraftAsync(string sessionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<GenesisSeed> EditGenesisDraftAsync(string sessionId, GenesisSeed seed, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<GenesisSeed> AcceptGenesisAsync(string sessionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<GenesisSeed> AutoAcceptGenesisAsync(string sessionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<GenesisSeed> PinGenesisAsync(string sourceSessionId, string newSessionId, long seedValue, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<DramaStepResult> PlayStepAsync(string sessionId, DramaGranularity? granularity = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<DramaAutoPlayResult> PlayToEndAsync(string sessionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<DramaStepResult> EndSessionAsync(string sessionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<DramaSessionRecord> ResumeAsync(string sessionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<DramaStepResult> RetryProseAsync(string sessionId, int stepIndex, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<DramaStepResult> RetryStepAsync(string sessionId, int stepIndex, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
