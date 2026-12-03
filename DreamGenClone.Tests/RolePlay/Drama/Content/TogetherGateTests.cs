using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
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
/// The co-location gate, end to end on the REAL pack: an agenda beat whose contract needs two people together is
/// ineligible while they are in different rooms, and the one approach beat that carries <c>move_to</c> actually puts them
/// in the same room in the committed state, making the together-gated beat eligible. <c>present(x)</c> could never do this
/// — it only means "on stage".
/// </summary>
public sealed class TogetherGateTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    [Fact]
    public async Task TogetherGatedBeat_IsIneligibleApart_AndTheApproachBeatMovesHimToHer()
    {
        await using var db = await DramaTestDb.CreateAsync();
        var (harness, sessionId) = await StartAsync(db);

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        Assert.Equal(DramaStepStatus.Committed, prologue.Status);

        // om.befriend needs the other man and the husband together. They start in different rooms, so the pick is
        // rejected as ineligible instead of rendering two people who are not in the same place.
        var ineligible = await Assert.ThrowsAsync<DramaConfigurationException>(() =>
            harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
                sessionId,
                new SortedDictionary<string, string>(StringComparer.Ordinal),
                PickedStoryletId: "om.befriend")));
        Assert.Equal("DRAMA-SEL-001", ineligible.Code);
        Assert.Contains("om.befriend", ineligible.Message, StringComparison.Ordinal);
        Assert.Contains("preconditions", ineligible.Message, StringComparison.Ordinal);

        // The approach beat is eligible while they are apart, and its move_to is committed to the state.
        var approach = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
            sessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            PickedStoryletId: "om.opportunity"));
        Assert.Equal(DramaStepStatus.Committed, approach.Status);

        var afterApproach = await harness.Replayer.ReplayToAsync(sessionId, approach.StepIndex);
        Assert.NotNull(afterApproach.State.Agents[DeanAgent].LocationId);
        Assert.Equal(
            afterApproach.State.Agents[BeckyAgent].LocationId,
            afterApproach.State.Agents[DeanAgent].LocationId);

        // Same room now: the together-gated beat is eligible and commits.
        var together = await harness.Orchestrator.PlayStepAsync(new DramaStepRequest(
            sessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            PickedStoryletId: "om.befriend"));
        Assert.Equal(DramaStepStatus.Committed, together.Status);
    }

    private static async Task<(FirstRunHarness Harness, string SessionId)> StartAsync(DramaTestDb db)
    {
        var packDirectory = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");

        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(packDirectory);
        // E1 (2026-12-01): this fixture shapes a ONE-suitor night; keep the topology it was written for.
        // O-CD-11 (2026-12-01): the one-suitor topology is a first-class fixture - the setup is built from the
        // pack's own object (places added, Sam removed) and handed to the session as its resolved setup.
        var oneSuitorSetupJson = await PartySetupFixture.SetupJsonAsync(db, ScenarioId, oneSuitor: true);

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
            KenAgent,
            arrangement: "none",
            GenesisMode.AutoAccept,
            autoPlay: false);

        var sessions = new SessionService(db.PersistenceOptions, NullLogger<SessionService>.Instance);
        var created = await DramaSessionCreation.CreateAsync(
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, 1313,
            resolvedSetupJson: oneSuitorSetupJson);

        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction);
        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);

        return (harness, created.SessionId);
    }
}
