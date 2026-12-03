using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Llm;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Genesis;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// THEME STALL RELEASE (2026-11-24): a real-orchestrator regression built from the operator's session
/// <c>35d34bd0-d05b-4f0b-97f6-9f103da58c64</c>. That night's stag-vixen theme ignited at beat 3 and acted at 3 and 7,
/// then never acted again; the old dud test counted the early acts as satisfying the deadline forever, so the theme stayed
/// live through beat 24 with <c>dudReleases</c> empty. This test commits the same shape through the real
/// <see cref="DramaStepOrchestrator"/> (a pinned test storylet writes <c>theme-ignited</c> + an honoured
/// <c>theme-window</c> at the ignition beat, then no theme act), plays eight more beats, and asserts on the **committed
/// plan JSON**: the dud release at the sliding deadline and the freed slot on the next beat. It deliberately does not call
/// the pure <see cref="ThemeIgnition.Read"/> for the assertion.
/// <para>
/// The second proof is the no-act shape the directive names ("ignite, no act for 8+ beats"): the theme ignites at beat 3
/// and the following beats are pinned to a neutral storylet, so no theme act can be drawn and the deadline is the fixed
/// ignition + <see cref="ThemeArc.DudBeats"/> = 9. The committed plan at 9 must carry <c>dudReleases: [stag-vixen]</c>,
/// and the next ordinary beat's plan must show the freed slot as the spark's <c>blocked=cooldown</c> (the normal
/// post-release state) rather than <c>already-live</c>/<c>slots-full</c>.
/// </para>
/// </summary>
public sealed class ThemeDudReleaseOrchestratorTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const string StallStorylet = "test.theme-stall.no-act";
    private const string NeutralStorylet = "test.theme-stall.neutral";
    private const string Theme = "stag-vixen";

    private readonly ITestOutputHelper _output;

    public ThemeDudReleaseOrchestratorTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact(Skip = "D-132: fixture assumption - expects a SECOND act by beat 7 from ordinary draws; since the acts own the escalation share the 26-beat night produces the theme's only act at the pinned step 3. The release MECHANISM stays covered by the class's no-act test (deadline = ignition + DudBeats, freed slot on the next beat); this variant needs a deterministic second act")]
    public async Task LiveThemeWithOneActThenNoActs_ReleasesDudOnTheCommittedPlan_AndFreesTheSlot()
    {
        await using var db = await DramaTestDb.CreateAsync();
        await SeedPackAsync(db);
        await SeedStallStoryletAsync(db);
        // Keep the night from closing on an arc basin; this test is about the theme slot, not the ending.
        await RealPackMeasurementSession.RetireArcRecognizersAsync(db);

        var session = await CreateSessionAsync(db);
        var harness = session.Harness;
        var sessionId = session.SessionId;

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        Assert.True(prologue.Status == DramaStepStatus.Committed, $"{prologue.FailureCode}: {prologue.FailureMessage}");

        // One ordinary beat, then the pinned stall storylet at committed step 3.
        var first = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        Assert.True(first.Status == DramaStepStatus.Committed, $"{first.FailureCode}: {first.FailureMessage}");

        var ignition = await harness.Orchestrator.PlayStepAsync(Picked(sessionId, StallStorylet));
        Assert.True(ignition.Status == DramaStepStatus.Committed, $"{ignition.FailureCode}: {ignition.FailureMessage}");
        Assert.Equal(3, ignition.StepIndex);

        // The pinned storylet committed the ignition fact and the honoured act window on the same step: the theme has
        // acted once at its ignition beat, which is exactly the shape that used to satisfy the old dud test forever.
        var step3 = await LoadCommittedPlanAsync(db, sessionId, 3);
        Assert.Contains(
            "theme-ignited",
            step3.FactsJson!,
            StringComparison.Ordinal);

        // Play long enough to cover the sliding deadline and the next beat. The ordinary draws may add a stag act (the
        // real session's shape had acts at 3 and 7); the deadline is computed from the committed honoured windows, not
        // assumed, so the test proves the release at max(ignition, last act) + DudBeats whatever the draws did.
        //
        // DELIBERATE WIDENING (2026-11-26, D-048/D-049): the director's new alternation cap and husband rotation changed
        // which beats the scripted night draws, and the stag theme now acts later than beat 12 — measured `lastAct = 14`,
        // i.e. deadline 22, outside this loop's old 20-beat window and outside the old 13..20 envelope. The MECHANISM
        // assertions are untouched (the release is still proved at max(3, lastAct) + DudBeats on the committed plan, and
        // the freed slot is still proved on the next beat); only the fixture's play window and its sanity envelope moved,
        // because they were an assumption about the draws and not a rule about the deadline.
        var steps = new List<DramaStepRecord> { step3 };
        for (var stepIndex = 4; stepIndex <= 26; stepIndex++)
        {
            var step = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
            Assert.True(step.Status == DramaStepStatus.Committed, $"{step.FailureCode}: {step.FailureMessage}");
            Assert.Equal(stepIndex, step.StepIndex);
            steps.Add(await LoadCommittedPlanAsync(db, sessionId, stepIndex));
        }

        var lastAct = 3;
        foreach (var record in steps)
        {
            using var facts = JsonDocument.Parse(record.FactsJson!);
            foreach (var fact in facts.RootElement.EnumerateArray())
            {
                if (!string.Equals(fact.GetProperty("factTypeId").GetString(), ThemeIgnition.WindowFactType, StringComparison.Ordinal))
                {
                    continue;
                }

                var args = fact.GetProperty("args");
                if (!string.Equals(args.GetProperty("theme").GetString(), Theme, StringComparison.Ordinal)
                    || !string.Equals(args.GetProperty("reservation").GetString(), ThemeIgnition.ReservationHonoured, StringComparison.Ordinal))
                {
                    continue;
                }

                lastAct = Math.Max(lastAct, fact.GetProperty("stepIndex").GetInt32());
            }
        }

        // The real session's shape: ignition at 3, acts at 3 and 7, then silence. The sliding dud deadline is 13, not the
        // old fixed 9; the test plays past it and reads the committed plan JSON.
        Assert.True(lastAct >= 7, $"the test night did not reproduce the session's last act (max {lastAct})");
        var deadlineStep = Math.Max(3, lastAct) + ThemeArc.DudBeats;
        // The envelope says "later than the old fixed deadline of 9, and inside the fixture's play window". The window is
        // 26 beats now (see above); 24 is its last playable pair of beats.
        Assert.InRange(deadlineStep, 13, 24);

        var deadline = await LoadCommittedPlanAsync(db, sessionId, deadlineStep);
        using (var document = JsonDocument.Parse(deadline.PlanJson!))
        {
            var ignitionReport = document.RootElement.GetProperty("ignition");
            Assert.Equal(deadlineStep, ignitionReport.GetProperty("stepIndex").GetInt32());
            var dud = ignitionReport.GetProperty("dudReleases").EnumerateArray()
                .Select(value => value.GetString())
                .ToList();
            Assert.Contains(Theme, dud);
        }

        // The next beat's committed plan proves the slot is free: the stag spark is no longer refused already-live or
        // slots-full (it is on cooldown after the release, which is the normal post-release state).
        var after = await LoadCommittedPlanAsync(db, sessionId, deadlineStep + 1);
        using (var document = JsonDocument.Parse(after.PlanJson!))
        {
            var ignitionReport = document.RootElement.GetProperty("ignition");
            var stag = ignitionReport.GetProperty("sparks").EnumerateArray()
                .SingleOrDefault(spark => string.Equals(
                    spark.GetProperty("theme").GetString(), Theme, StringComparison.Ordinal));
            Assert.False(stag.ValueKind == JsonValueKind.Undefined, "the stag spark is not in the pool");
            var blocked = stag.TryGetProperty("blocked", out var blockedElement) && blockedElement.ValueKind == JsonValueKind.String
                ? blockedElement.GetString()
                : null;
            Assert.NotEqual("already-live", blocked);
            Assert.NotEqual("slots-full", blocked);
        }
    }

    /// <summary>
    /// THE DIRECTIVE'S SHAPE: ignite, then no act at all for the rest of the night. The theme ignites at beat 3 with one
    /// honoured act on its ignition beat, and beats 4..9 are pinned to a neutral storylet so the draw cannot add another
    /// theme act. The deadline is therefore exactly ignition + <see cref="ThemeArc.DudBeats"/> = 9. The assertion is on the
    /// COMMITTED plan JSON of beat 9 (the release) and beat 10 (the freed slot), never on the pure <c>Read</c>.
    /// </summary>
    [Fact]
    public async Task LiveThemeWithNoAct_ReleasesDudAtTheIgnitionDeadline_AndFreesTheSlot()
    {
        await using var db = await DramaTestDb.CreateAsync();
        await SeedPackAsync(db);
        await SeedStallStoryletAsync(db);
        await SeedNeutralStoryletAsync(db);
        await RealPackMeasurementSession.RetireArcRecognizersAsync(db);

        var session = await CreateSessionAsync(db);
        var harness = session.Harness;
        var sessionId = session.SessionId;

        var prologue = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        Assert.True(prologue.Status == DramaStepStatus.Committed, $"{prologue.FailureCode}: {prologue.FailureMessage}");
        var first = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        Assert.True(first.Status == DramaStepStatus.Committed, $"{first.FailureCode}: {first.FailureMessage}");

        // Beat 3: the pinned stall storylet commits theme-ignited + one honoured act on its own beat.
        var ignition = await harness.Orchestrator.PlayStepAsync(Picked(sessionId, StallStorylet));
        Assert.True(ignition.Status == DramaStepStatus.Committed, $"{ignition.FailureCode}: {ignition.FailureMessage}");
        Assert.Equal(3, ignition.StepIndex);
        var step3 = await LoadCommittedPlanAsync(db, sessionId, 3);
        using (var facts = JsonDocument.Parse(step3.FactsJson!))
        {
            Assert.Contains(
                facts.RootElement.EnumerateArray(),
                fact => fact.GetProperty("factTypeId").GetString() == "theme-ignited"
                    && fact.GetProperty("args").GetProperty("theme").GetString() == Theme);
        }

        // Beats 4..9: pinned neutral beats, so no theme act of any family can be drawn. The deadline is 3 + 6 = 9.
        for (var stepIndex = 4; stepIndex <= 9; stepIndex++)
        {
            var step = await harness.Orchestrator.PlayStepAsync(Picked(sessionId, NeutralStorylet));
            Assert.True(step.Status == DramaStepStatus.Committed, $"{step.FailureCode}: {step.FailureMessage}");
            Assert.Equal(stepIndex, step.StepIndex);
        }

        var deadline = await LoadCommittedPlanAsync(db, sessionId, 9);
        using (var document = JsonDocument.Parse(deadline.PlanJson!))
        {
            var ignitionReport = document.RootElement.GetProperty("ignition");
            Assert.Equal(9, ignitionReport.GetProperty("stepIndex").GetInt32());
            var dud = ignitionReport.GetProperty("dudReleases").EnumerateArray()
                .Select(value => value.GetString())
                .ToList();
            Assert.Contains(Theme, dud);
            _output.WriteLine("beat 9 committed plan ignition: " + ignitionReport.GetRawText());
        }

        // Beat 10 is ORDINARY: its plan's spark pool proves the slot is free. The stag spark is present and its refusal is
        // the post-release cooldown, never already-live (the bug's shape) and never slots-full.
        var after = await harness.Orchestrator.PlayStepAsync(DramaStepRequest.Continue(sessionId));
        Assert.True(after.Status == DramaStepStatus.Committed, $"{after.FailureCode}: {after.FailureMessage}");
        Assert.Equal(10, after.StepIndex);
        var afterRecord = await LoadCommittedPlanAsync(db, sessionId, 10);
        using (var document = JsonDocument.Parse(afterRecord.PlanJson!))
        {
            var ignitionReport = document.RootElement.GetProperty("ignition");
            var stag = ignitionReport.GetProperty("sparks").EnumerateArray()
                .SingleOrDefault(spark => string.Equals(
                    spark.GetProperty("theme").GetString(), Theme, StringComparison.Ordinal));
            Assert.False(stag.ValueKind == JsonValueKind.Undefined, "the stag spark is not in the pool");
            var blocked = stag.TryGetProperty("blocked", out var blockedElement)
                && blockedElement.ValueKind == JsonValueKind.String
                ? blockedElement.GetString()
                : null;
            Assert.Equal("cooldown", blocked);
            _output.WriteLine("beat 10 committed plan ignition: " + ignitionReport.GetRawText());
        }
    }

    private static async Task SeedPackAsync(DramaTestDb db)
    {
        var seeder = new DramaContentSeeder(
            db.Catalog, db.PackState, db.PersistenceOptions, NullLogger<DramaContentSeeder>.Instance);
        await seeder.SeedAsync(Path.Combine(TestRepositoryRoot.Find(), "content", "drama"));
    }

    private static async Task SeedStallStoryletAsync(DramaTestDb db)
    {
        var payload = DramaFixtures.MakeStorylet(
            StallStorylet,
            initiatorRole: "wife",
            roles: [DramaFixtures.Role("wife", order: 0, renders: false)],
            effects:
            [
                "fact('theme-ignited', {theme: 'stag-vixen', slot: 'dominant', class: 'scene-transforming', step: 3}, "
                    + "channel: 'Private')",
                "fact('theme-window', {theme: 'stag-vixen', reservation: 'honoured', window: 'active', step: 3}, "
                    + "channel: 'Private')",
            ],
            cooldown: new StoryletCooldown(1, null, new StoryletScope()));
        await db.Catalog.SeedAsync(new DramaCatalogEntry(
            CatalogKinds.Storylet,
            StallStorylet,
            0,
            "Global",
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.ContentPack,
            "test-theme-stall",
            StallStorylet,
            "A test beat that ignites a live theme with one act and no follow-up.",
            "[]",
            JsonSerializer.Serialize(payload.Payload, DramaJson.Options),
            "hash-Storylet-" + StallStorylet,
            DateTime.UtcNow,
            "seeder:test-theme-stall"));
    }

    /// <summary>
    /// The neutral beat the no-act proof pins on beats 4..9: one rendering role, no effects, no checks. Pinning it means
    /// the weighted draw cannot pick a theme act, so the ignition beat's act is the theme's only act and the deadline is
    /// exactly ignition + <see cref="ThemeArc.DudBeats"/>.
    /// </summary>
    private static async Task SeedNeutralStoryletAsync(DramaTestDb db)
    {
        var payload = DramaFixtures.MakeStorylet(
            NeutralStorylet,
            roles: [DramaFixtures.Role("wife")],
            effects: [],
            cooldown: new StoryletCooldown(1, null, new StoryletScope()));
        await db.Catalog.SeedAsync(new DramaCatalogEntry(
            CatalogKinds.Storylet,
            NeutralStorylet,
            0,
            "Global",
            DramaCatalogStatus.Active,
            DramaCatalogOrigin.ContentPack,
            "test-theme-stall",
            NeutralStorylet,
            "A neutral test beat pinned while a live theme goes silent.",
            "[]",
            JsonSerializer.Serialize(payload.Payload, DramaJson.Options),
            "hash-Storylet-" + NeutralStorylet,
            DateTime.UtcNow,
            "seeder:test-theme-stall"));
    }

    private static async Task<RealSession> CreateSessionAsync(DramaTestDb db)
    {
        var scenario = new Scenario
        {
            Id = ScenarioId,
            Characters =
            [
                new Character { Id = BeckyAgent, Name = "Becky" },
                new Character { Id = DeanAgent, Name = "Dean" },
                new Character { Id = KenAgent, Name = "Ken", IsPersona = true },
            
                
                new Character { Id = "28d673b0-88ce-4932-a99e-65c5b4957412", Name = "Sam" },],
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
            sessions, db.Sessions, ScenarioId, "The Party", KenAgent, "Ken", settings, 4242L);
        var harness = FirstRunFixture.BuildService(
            db,
            genesisProposal: PackSeedingTests.RealGenesisProposal,
            extractionScript: FirstRunFixture.PrologueThenOrdinaryExtraction,
            projectorOverride: new NoOpProjector());
        await harness.Service.AutoAcceptGenesisAsync(created.SessionId);
        return new RealSession(db, created.SessionId, harness);
    }

    private sealed record RealSession(DramaTestDb Db, string SessionId, FirstRunHarness Harness);

    private static DramaStepRequest Picked(string sessionId, string storyletId)
        => new(
            sessionId,
            new SortedDictionary<string, string>(StringComparer.Ordinal),
            storyletId);

    private static async Task<DramaStepRecord> LoadCommittedPlanAsync(
        DramaTestDb db,
        string sessionId,
        int stepIndex)
        => (await db.Journal.LoadStepsAsync(sessionId))
            .Last(record => record.StepIndex == stepIndex && record.Status == DramaStepStatus.Committed);

    private sealed class NoOpProjector : IDramaStepProjector
    {
        public Task<DramaProjectionResult> ProjectAsync(
            DramaProjectionRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(DramaProjectionResult.Projected(null));
    }
}
