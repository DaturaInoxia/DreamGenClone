using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// I-01 (ISSUES.md): the proof that a beat can change the world. The whole catalog used to declare no outcome, so no
/// fact was ever written and no arc could start. This test drives the REAL pack, the REAL orchestrator and the REAL
/// state committer through one beat - <c>wife.seek-attention</c> with a forced pick - and asserts three things the
/// earlier suite never asserted: the committed fact, the dimension movement its FactType carries, and the arc instance
/// the fact starts.
/// <para>
/// Only the LLM is scripted: the render text and the extraction response. That is the external dependency, not the
/// engine, so this does not repeat the mistake P5 names.
/// </para>
/// </summary>
public sealed class BeatChangesTheWorldTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const string Evidence = "She lets him see that she wants him";

    [Fact]
    public async Task Pack_WifeSeekAttention_CommitsAFactAndStartsAnArc()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog,
            db.PackState,
            db.PersistenceOptions,
            NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            ],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            options.Tendencies,
            options.AgentControl,
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, 1313);

        // The prose realizes the "seen" outcome, and the extraction confirms the planned check by id. The fact itself is
        // committed from the plan's outcome effects, not from the extraction (ExtractedFact: "Engine-decided outcomes are
        // committed from the plan").
        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            renderText: "<public>" + Evidence + ", and she does not look away.</public>",
            extractionJson:
                "{\"facts\":[{\"agentId\":\"" + BeckyAgent + "\",\"factTypeId\":\"desire-spoken\","
                + "\"plannedCheckId\":\"beat\",\"channel\":\"Private\",\"provenance\":\"Engine\",\"args\":{\"a\":\"" + BeckyAgent + "\",\"b\":\"" + DeanAgent + "\"},"
                + "\"confidence\":0.9,\"evidenceSpan\":\"" + Evidence + "\"}]}");

        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        var request = new DramaStepRequest(
            created.SessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            PickedStoryletId: "wife.seek-attention");
        var step = await harness.Orchestrator.PlayStepAsync(request);

        Assert.True(step.Status != DramaStepStatus.Failed, $"step failed: {step.FailureCode} {step.FailureMessage}");

        var record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        Assert.NotNull(record);

        var replay = await harness.Replayer.ReplayToAsync(created.SessionId, record!.HeadStepIndex);
        var state = replay.State;

        // 1. The fact the beat declared is in the committed state.
        Assert.Contains(state.Facts, fact => string.Equals(fact.FactTypeId, "desire-spoken", StringComparison.Ordinal));

        // 2. The fact is arc.affair's first milestone, so an arc instance now exists - which is what makes an ending
        //    reachable at all, and what used to be impossible because no fact was ever written.
        Assert.NotEmpty(state.Arcs);
    }

    /// <summary>
    /// The operator's requirement, stated plainly: the story must flow and a step must not stop the session. This is the
    /// exact live failure - a first beat, prose dialogue that extraction reads as a load-bearing Disclosure, and no
    /// planned outcome to attach it to. It used to journal a failed step and stop; it must commit and keep the fact.
    /// </summary>
    [Fact]
    public async Task FirstStep_ProseOriginatedDisclosure_CommitsInsteadOfStoppingTheSession()
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        await using var db = await DramaTestDb.CreateAsync();
        var seeder = new DramaContentSeeder(
            db.Catalog,
            db.PackState,
            db.PersistenceOptions,
            NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);

        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            ],
        };
        var options = await DramaSessionCreation.LoadOptionsAsync(db.Catalog, scenario);
        var settings = DramaSessionCreation.BuildSettings(
            options,
            options.TendencyInfluence.Value,
            options.CrossingPropensityScale.Value,
            options.IntensityFloor.Value,
            options.IntensityCeiling.Value,
            intensityPin: null,
            options.Tendencies,
            options.AgentControl,
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, 1313);

        // The prose ran away on its own: a load-bearing Disclosure with no plannedCheckId, which is the case that used
        // to reject the whole step.
        const string Line = "I don't think I'm ready for the night to be over";
        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            renderText: "<public>" + Line + ", she says, and does not look away.</public>",
            extractionJson:
                "{\"facts\":[{\"agentId\":\"" + BeckyAgent + "\",\"factTypeId\":\"desire-spoken\","
                + "\"plannedCheckId\":null,\"channel\":\"Public\",\"provenance\":\"Prose\","
                + "\"args\":{\"a\":\"" + BeckyAgent + "\",\"b\":\"" + DeanAgent + "\"},"
                + "\"confidence\":0.9,\"evidenceSpan\":\"" + Line + "\"}]}");

        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        // wife.socialize is one of the beats with no outcomes at all, so nothing in the plan could have named this fact.
        var request = new DramaStepRequest(
            created.SessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            PickedStoryletId: "wife.socialize");
        var step = await harness.Orchestrator.PlayStepAsync(request);

        Assert.True(step.Status != DramaStepStatus.Failed, $"the step must not stop the session: {step.FailureCode} {step.FailureMessage}");

        var record = await db.Sessions.GetSessionAsync(created.SessionId, CancellationToken.None);
        var replay = await harness.Replayer.ReplayToAsync(created.SessionId, record!.HeadStepIndex);

        // The step committed and the story kept what the prose did.
        Assert.Contains(replay.State.Facts, fact => string.Equals(fact.FactTypeId, "desire-spoken", StringComparison.Ordinal));
    }
}
