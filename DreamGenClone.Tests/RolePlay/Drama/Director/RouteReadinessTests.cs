using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Random;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

public sealed class RouteReadinessTests
{
    [Fact]
    public void MissingRoutePolicy_FailsWithNamedConfigurationError()
    {
        var engine = EngineSettingsWithoutRoutes();

        var error = Assert.Throws<DramaConfigurationException>(() => engine.RequireRoutes());

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("EngineSettings.routes", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AuthoredRoutePolicy_IsPreservedWithoutRuntimeSubstitution()
    {
        var routes = new RouteSettings(
            PrivateRoomMinAdmittedBand: 2,
            WillingSlipMinAdmittedBand: 3,
            MinPartyBeatsBeforeWillingRoute: 7,
            CoverRouteAlignment: 0.78m,
            TalkSlipRouteAlignment: 0.72m,
            WillingSlipRouteAlignment: 0.84m,
            PrivateRoomRouteAlignment: 0.88m,
            NonFinishEndEnabled: true);

        Assert.Equal(2, routes.PrivateRoomMinAdmittedBand);
        Assert.Equal(3, routes.WillingSlipMinAdmittedBand);
        Assert.Equal(7, routes.MinPartyBeatsBeforeWillingRoute);
    }

    [Fact]
    public void UninhibitedPair_AdmitsWarmUpManualAndFinishFamilies()
    {
        var candidates = new[]
        {
            Act("act.warm", "1c"),
            Act("act.manual", "3a"),
            Act("act.grinding", "2e"),
        };
        var request = Request(candidates);

        var result = RouteReadiness.Evaluate(
            DramaFixtures.MakeStorylet("world.commit.a-private-room", initiatorRole: "wife"),
            Bindings(request),
            DramaFixtures.LivingRoom,
            request,
            1);

        Assert.True(result.Ready);
        Assert.Contains("warm-up", result.AdmittedActFamilies);
        Assert.Contains("manual", result.AdmittedActFamilies);
        Assert.True(result.FinishPermitted);
    }

    [Fact]
    public void ReservedLowWillingnessPair_IsNotReady()
    {
        var candidates = new[]
        {
            Act("act.warm", "1c", preconditions: "false"),
        };
        var request = Request(candidates);

        var result = RouteReadiness.Evaluate(
            DramaFixtures.MakeStorylet("world.commit.a-private-room", initiatorRole: "wife"),
            Bindings(request),
            DramaFixtures.LivingRoom,
            request,
            1);

        Assert.False(result.Ready);
        Assert.Equal("route:not-willing-for-encounter", result.FailureReason);
    }

    [Fact]
    public void WarmUpOnlyPair_IsReadyWithoutPermittedFinish()
    {
        var request = Request([Act("act.warm", "1c")]);

        var result = RouteReadiness.Evaluate(
            DramaFixtures.MakeStorylet("world.commit.a-private-room", initiatorRole: "wife"),
            Bindings(request),
            DramaFixtures.LivingRoom,
            request,
            1);

        Assert.True(result.Ready);
        Assert.Contains("warm-up", result.AdmittedActFamilies);
        Assert.False(result.FinishPermitted);
    }

    [Fact]
    public void HardLimitedAct_IsExcluded()
    {
        var agents = Agents();
        agents = [
            agents[0] with { Limits = [new Limit("blood", true)] },
            agents[1],
            agents[2],
        ];
        var request = Request(
            [Act("act.limit", "3a", tags: ["blood"])],
            agents);

        var result = RouteReadiness.Evaluate(
            DramaFixtures.MakeStorylet("world.commit.a-private-room", initiatorRole: "wife"),
            Bindings(request),
            DramaFixtures.LivingRoom,
            request,
            1);

        Assert.False(result.Ready);
    }

    [Fact]
    public void GroupAct_IsSkippedWithoutCrash()
    {
        var group = Act("act.group", "3a") with
        {
            Payload = Act("act.group", "3a").Payload with
            {
                GroupParticipants = ["wife", "other", "husband"],
                GroupScene = true,
            },
        };
        var request = Request([group]);

        var result = RouteReadiness.Evaluate(
            DramaFixtures.MakeStorylet("world.commit.a-private-room", initiatorRole: "wife"),
            Bindings(request),
            DramaFixtures.LivingRoom,
            request,
            1);

        Assert.False(result.Ready);
    }

    [Fact]
    public void OtherTwoBinding_AdmitsConcretePartnerFamily()
    {
        IReadOnlyList<StoryletEntry> candidates =
            [Act("act.manual", "3a", otherRole: "other2")];
        var request = Request(candidates, otherRole: "other2");

        var result = RouteReadiness.Evaluate(
            DramaFixtures.MakeStorylet("world.commit.a-private-room", initiatorRole: "wife"),
            Bindings(request),
            DramaFixtures.LivingRoom,
            request,
            1);

        Assert.True(result.Ready);
        Assert.Contains("manual", result.AdmittedActFamilies);
    }

    [Fact]
    public void MissingAdvanceResponsePolicy_FailsByName()
    {
        var request = Request([Act("act.manual", "3a")]) with
        {
            AdvanceResponsePolicy = null,
        };

        var error = Assert.Throws<DramaConfigurationException>(() =>
            RouteReadiness.Evaluate(
                DramaFixtures.MakeStorylet("world.commit.a-private-room", initiatorRole: "wife"),
                Bindings(request),
                DramaFixtures.LivingRoom,
                request,
                1));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("advanceResponse", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Session3018b7e7LowWillingnessPair_IsNotReady()
    {
        var request = Request([Act("act.manual", "3a", preconditions: "false")]);

        var result = RouteReadiness.Evaluate(
            DramaFixtures.MakeStorylet("world.commit.a-private-room", initiatorRole: "wife"),
            Bindings(request),
            DramaFixtures.LivingRoom,
            request,
            1);

        Assert.False(result.Ready);
        Assert.Equal("route:not-willing-for-encounter", result.FailureReason);
    }

    [Fact]
    public void MissingRoutePolicy_FailsByName()
    {
        var request = Request([Act("act.manual", "3a")]) with
        {
            RoutePolicy = null,
        };

        var error = Assert.Throws<DramaConfigurationException>(() =>
            RouteReadiness.Evaluate(
                DramaFixtures.MakeStorylet("world.commit.a-private-room", initiatorRole: "wife"),
                Bindings(request),
                DramaFixtures.LivingRoom,
                request,
                1));

        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("routes", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void VisibleNonParticipatingHusband_BlocksDestinationExposure()
    {
        var act = Act("act.undressed", "8a");
        act = act with
        {
            Payload = act.Payload with
            {
                ExposureTier = ExposureTier.Undressed,
                PublicContact = PublicContact.Open,
            },
        };
        var request = Request([act]) with
        {
            Setup = DramaFixtures.ExposureSetup(),
            ExposureRisk = DramaFixtures.ExposureRisk(),
        };

        var result = RouteReadiness.Evaluate(
            DramaFixtures.MakeStorylet("world.commit.a-private-room", initiatorRole: "wife"),
            Bindings(request),
            DramaFixtures.LivingRoom,
            request,
            1);

        Assert.False(result.Ready);
        Assert.NotNull(result.FailureReason);
    }

    private static IReadOnlyDictionary<string, string> Bindings(SelectionRequest request)
    {
        var wife = request.Agents.First(agent =>
            string.Equals(agent.Role, DramaRoles.Wife, StringComparison.Ordinal));
        var partner = request.Agents.First(agent =>
            DramaRoles.IsOtherMan(agent.Role));
        var bindings = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            [DramaRoles.Wife] = wife.AgentId,
            [partner.Role] = partner.AgentId,
        };
        return bindings;
    }

    private static IReadOnlyList<AgentRuntime> Agents(string otherRole = "other")
        => [
            DramaFixtures.Agent("becky", "wife", arousal: 70m),
            DramaFixtures.Agent("dean", "other", arousal: 70m),
            DramaFixtures.Agent("ken", "husband", arousal: 20m, control: AgentControl.Operator),
        ];

    private static StoryletEntry Act(
        string id,
        string code,
        string preconditions = "true",
        IReadOnlyList<string>? tags = null,
        string otherRole = "other")
        => DramaFixtures.MakeStorylet(
            id,
            initiatorRole: "wife",
            preconditions: preconditions,
            tags: tags ?? ["ladder", "act"],
            roles:
            [
                new StoryletRole("wife", "true", true, 1),
                new StoryletRole(otherRole, "true", true, 2),
            ],
            effects: [$"fact('intimacy-step', {{code:'{code}'}}, channel: 'Private')"],
            cooldown: new StoryletCooldown(null, 1, new StoryletScope()));

    private static SelectionRequest Request(
        IReadOnlyList<StoryletEntry> candidates,
        IReadOnlyList<AgentRuntime>? agents = null,
        string otherRole = "other")
    {
        var cast = agents ?? Agents(otherRole);
        if (otherRole == "other2" && cast.Count == 3)
        {
            cast = [
                cast[0],
                DramaFixtures.Agent("sam", "other2", arousal: 70m),
                cast[2],
            ];
        }
        var state = DramaFixtures.State(
            agents: cast,
            dyads: [
                DramaFixtures.Dyad("becky", otherRole == "other2" ? "sam" : "dean", attraction: 70m),
            ],
            stepIndex: 10);
        var view = DramaFixtures.View(state);
        return new SelectionRequest(
            candidates,
            cast,
            DramaFixtures.Intentions(),
            view,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            [],
            [],
            DramaFixtures.Settings(),
            1m,
            new IntensityWindow(1, 5),
            DramaFixtures.ScenarioId,
            PickedStoryletId: null,
            10,
            42UL,
            0,
            0,
            DramaFixtures.Locations(),
            AdvanceResponsePolicy: DramaFixtures.AdvanceResponsePolicy(),
            FinishPolicy: DramaFixtures.FinishPolicy(),
            FinishMoves:
            [
                new FinishMove(
                    "finish-his",
                    "On Hand",
                    ["manual"],
                    "nothing",
                    1,
                    false,
                    "his",
                    null,
                    null,
                    false,
                    "A hand finish."),
            ],
            RoutePolicy: DramaFixtures.RoutePolicy());
    }

    private static EngineSettings EngineSettingsWithoutRoutes() =>
        new(
            SnapshotEveryK: 1,
            PromptRetentionSteps: 20,
            SuggestionsTopK: 5,
            TendencyInfluenceCap: 0.5m,
            GenesisClickSpread: 20m,
            MaxRepairsGenesis: 1,
            SectionBudgets: new SectionBudgets(8000, 15000, 2000, 24000, 4000, 7000, 4000, 1500, 800, 1600, 4000),
            ChannelFormat: new ChannelFormat("public", "covert", "private"),
            ModelSeeds: [],
            AutoPlay: new AutoPlay(60),
            SessionDefaults: new SessionDefaults(0.5m, 1m, 1, 5, GenesisMode.Review),
            CloseExtraction: true,
            Routes: null);
}
