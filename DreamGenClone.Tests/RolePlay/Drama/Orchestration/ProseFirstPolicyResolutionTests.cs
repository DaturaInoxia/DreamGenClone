using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Llm;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// GROK-PROSE-FIRST (2026-12-28): the session's verification profile is resolved through ONE path — the session
/// settings' <c>verificationProfileId</c> — and never by the writer model, a substituted policy, or a silent default.
/// The effective profile and the settings revision are persisted with each step's verification record, so journal and
/// replay name the policy that accepted or rejected the beat; an in-flight beat keeps the revision captured when it
/// began.
/// </summary>
public sealed class ProseFirstPolicyResolutionTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PrimaryAndRetry_UseTheSamePinnedNarrationAuthority(bool narrationEnabled)
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0, [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText, DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty, DramaStepHarness.CloseText,
            DramaStepHarness.RenderText, DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty, DramaStepHarness.CloseText);
        var payload = narrationEnabled
            ? ProseFirstPayload.Replace("\"advisoryRecap\":true",
                "\"advisoryRecap\":true,\"narration\":{\"allowParticipantInteriority\":true}", StringComparison.Ordinal)
            : ProseFirstPayload;
        harness.Catalog.AddPayloadJson(CatalogKinds.VerifierPolicy, "verifier.prose-first", "Global", payload);
        var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        Assert.NotNull(session);
        await harness.Db.Sessions.UpsertSessionAsync(session! with
        {
            EngineSchemaVersion = 2,
            SettingsJson = JsonSerializer.Serialize(
                Deserialized(session!) with { VerificationProfileId = "verifier.prose-first" }, DramaJson.Options),
        });

        var first = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.True(first.Status != DramaStepStatus.Failed, first.FailureCode + ": " + first.FailureMessage);
        var retry = await harness.Orchestrator.RetryProseAsync(DramaStepHarness.SessionId, first.StepIndex);
        Assert.True(retry.Status != DramaStepStatus.Failed, retry.FailureCode + ": " + retry.FailureMessage);

        var writers = harness.Completion.Requests.Where(call =>
            call.System.Contains("You write one moment of a live drama as a single scene", StringComparison.Ordinal)).ToArray();
        var verifiers = harness.Completion.Requests.Where(call => call.System == VerifierPromptTemplate.SystemPrompt).ToArray();
        Assert.Equal(2, writers.Length);
        Assert.Equal(2, verifiers.Length);
        for (var i = 0; i < writers.Length; i++)
        {
            Assert.Equal(narrationEnabled, writers[i].User.Contains("## NARRATION AUTHORITY", StringComparison.Ordinal));
            var lines = verifiers[i].User.Split('\n');
            using var json = JsonDocument.Parse(lines[1]);
            var scene = json.RootElement.GetProperty("scene");
            if (narrationEnabled)
            {
                var authority = scene.GetProperty("narration");
                Assert.Contains(authority.GetRawText(), writers[i].User, StringComparison.Ordinal);
                Assert.Equal("becky", Assert.Single(authority.GetProperty("participantStates").EnumerateObject()).Name);
            }
            else
            {
                Assert.True(!scene.TryGetProperty("narration", out var authority) || authority.ValueKind == JsonValueKind.Null);
            }
        }
    }
    private const string ProseFirstPayload =
        """{"maxRepairs":1,"perClass":{"ActDefining":"RejectStep","Boundary":"RejectStep","Commitment":"AcceptWithDeviation","Continuity":"RejectStep","Crossing":"RejectStep","Disclosure":"RejectStep","Format":"RejectStep","Leak":"RejectStep","Perception":"RejectStep","Presence":"AcceptWithDeviation","Staging":"RejectStep","Style":"AcceptWithDeviation","Tempo":"AcceptWithDeviation","WardrobeContinuity":"RejectStep"},"deterministic":{"wordBandTolerancePercent":30,"absentNameCheck":false,"covertLeakCheck":true,"mustIncludeTermCheck":false,"mustNotTermCheck":true},"proseFirst":{"advisoryReplay":true,"advisoryRecap":true}}""";

    [Fact]
    public async Task TheSelectedProfile_ResolvesThroughTheOnePath()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);
        harness.Catalog.AddPayloadJson(CatalogKinds.VerifierPolicy, "verifier.prose-first", "Global", ProseFirstPayload);

        var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        Assert.NotNull(session);
        var settings = Deserialized(session!);

        var catalog = await new DramaStepCatalogBuilder(harness.Catalog)
            .LoadAsync(session!, settings with { VerificationProfileId = "verifier.prose-first", SettingsRevision = 3 });

        Assert.Equal("verifier.prose-first", catalog.PolicyProfileId);
        Assert.Equal(3, catalog.SettingsRevision);
        Assert.NotNull(catalog.Policy.ProseFirst);
        Assert.Equal(1, catalog.Policy.MaxRepairs);
        Assert.True(catalog.Policy.ProseFirst.AdvisoryReplay);
        Assert.True(catalog.Policy.ProseFirst.AdvisoryRecap);
    }

    [Fact]
    public async Task ASessionWhoseSettingsPredTheField_ResolvesToStrict()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        Assert.NotNull(session);

        // The compatibility ruling: a session whose SettingsJson predates the verification-profile field resolves to
        // the explicit Strict profile, never to a missing policy.
        var legacy = Deserialized(session!);
        var catalog = await new DramaStepCatalogBuilder(harness.Catalog).LoadAsync(session!, legacy);

        Assert.Equal("verifier.default", catalog.PolicyProfileId);
        Assert.Null(catalog.Policy.ProseFirst);
    }

    [Fact]
    public async Task AnEmptyProfileSelection_FailsLoudly()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        Assert.NotNull(session);
        var settings = Deserialized(session!);

        var error = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => new DramaStepCatalogBuilder(harness.Catalog)
                .LoadAsync(session!, settings with { VerificationProfileId = " " }));
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("verificationProfileId", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AProfileThatNamesNoCatalogEntry_FailsLoudly()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        Assert.NotNull(session);
        var settings = Deserialized(session!);

        var error = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => new DramaStepCatalogBuilder(harness.Catalog)
                .LoadAsync(session!, settings with { VerificationProfileId = "verifier.nope" }));
        Assert.Equal("DRAMA-CFG-001", error.Code);
        Assert.Contains("verifier.nope", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task APinnedSessionMustPinItsSelectedProfile()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);
        harness.Catalog.AddPayloadJson(CatalogKinds.VerifierPolicy, "verifier.prose-first", "Global", ProseFirstPayload);

        var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        Assert.NotNull(session);
        var settings = Deserialized(session!);

        // A session that pins VerifierPolicy entries but not the profile it selected fails by name: the pinned
        // version is authoritative, and the selected profile must be one of the pins.
        var pinned = session! with
        {
            PinnedCatalogJson = """{"VerifierPolicy":{"verifier.default":1}}""",
        };

        var error = await Assert.ThrowsAsync<DramaConfigurationException>(
            () => new DramaStepCatalogBuilder(harness.Catalog)
                .LoadAsync(pinned, settings with { VerificationProfileId = "verifier.prose-first" }));
        Assert.Equal("DRAMA-CFG-001", error.Code);
        Assert.Contains("verifier.prose-first", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheCommittedStep_CarriesTheEffectiveProfileAndRevision()
    {
        await using var harness = await DramaStepHarness.CreateAsync(
            maxRepairs: 0,
            [DramaStepHarness.SmallTalk()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);
        harness.Catalog.AddPayloadJson(CatalogKinds.VerifierPolicy, "verifier.prose-first", "Global", ProseFirstPayload);

        // The operator saves the profile mid-session; the next explicitly started beat runs under it at revision 4.
        var session = await harness.Db.Sessions.GetSessionAsync(DramaStepHarness.SessionId);
        Assert.NotNull(session);
        var settings = Deserialized(session!);
        var updated = session! with
        {
            SettingsJson = JsonSerializer.Serialize(
                settings with { VerificationProfileId = "verifier.prose-first", SettingsRevision = 4 },
                DramaJson.Options),
        };
        await harness.Db.Sessions.UpsertSessionAsync(updated);

        var step = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.True(step.Status != DramaStepStatus.Failed, step.FailureCode + ": " + step.FailureMessage);

        var committed = Assert.Single(
            await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId),
            candidate => candidate.StepIndex == step.StepIndex);
        Assert.NotNull(committed.VerificationJson);

        using (var document = JsonDocument.Parse(committed.VerificationJson!))
        {
            Assert.Equal("verifier.prose-first", document.RootElement.GetProperty("verificationProfile").GetString());
            Assert.Equal(4, document.RootElement.GetProperty("settingsRevision").GetInt32());
        }
    }

    private static SessionSettings Deserialized(DramaSessionRecord session)
    {
        var settings = JsonSerializer.Deserialize<SessionSettings>(session.SettingsJson, DramaJson.Options);
        Assert.NotNull(settings);
        return settings!;
    }
}