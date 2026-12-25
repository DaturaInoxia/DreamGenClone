using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay.Drama.Director;

public sealed class EncounterPolicyResolverTests
{
    internal static IReadOnlyList<EncounterPolicy> Policies() =>
        Directory.GetFiles(Path.Combine(TestRepositoryRoot.Find(), "content", "drama", "EncounterPolicy"), "*.md")
            .Order(StringComparer.Ordinal).Select(path =>
            {
                var entry = ContentPackFormat.ReadEntry(File.ReadAllText(path));
                return (EncounterPolicy)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
            }).ToList();

    internal static EngineSettings Engine()
    {
        var entry = ContentPackFormat.ReadEntry(File.ReadAllText(Path.Combine(TestRepositoryRoot.Find(),
            "content", "drama", "EngineSettings", "engine.md")));
        return (EngineSettings)PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson);
    }

    internal static EncounterPolicyResolver Resolver() => new(Policies(), Engine().Encounter!);

    [Fact]
    public void AuthoredTenRows_ResolveEveryReachableCell_WithExactBudgetFinishRouteAndFloor()
    {
        var resolver = Resolver();
        Assert.Equal(132, resolver.ValidateCoverage());
        var expected = new Dictionary<string, (int Cells, int Budget, EncounterFinishPolicy Finish,
            EncounterLocationPolicy Route, decimal Floor)>
        {
            ["policy.private.brief.one"] = (6, 2, EncounterFinishPolicy.SingleFinishEnds, EncounterLocationPolicy.RouteIfNeeded, 50m),
            ["policy.private.some.one"] = (6, 3, EncounterFinishPolicy.SingleFinishEnds, EncounterLocationPolicy.RouteIfNeeded, 67m),
            ["policy.private.long.one"] = (6, 5, EncounterFinishPolicy.SingleFinishEnds, EncounterLocationPolicy.RouteRequired, 67m),
            ["policy.private.brief.shared"] = (6, 3, EncounterFinishPolicy.AllActiveMenMustFinish, EncounterLocationPolicy.RouteIfNeeded, 50m),
            ["policy.private.some.shared"] = (6, 4, EncounterFinishPolicy.AllActiveMenMustFinish, EncounterLocationPolicy.RouteIfNeeded, 67m),
            ["policy.private.long.shared"] = (6, 6, EncounterFinishPolicy.AllActiveMenMustFinish, EncounterLocationPolicy.RouteRequired, 67m),
            ["policy.public.covered.brief"] = (12, 2, EncounterFinishPolicy.AllActiveMenMustFinish, EncounterLocationPolicy.RouteIfNeeded, 0m),
            ["policy.public.covered.extended"] = (24, 3, EncounterFinishPolicy.AllActiveMenMustFinish, EncounterLocationPolicy.RouteIfNeeded, 0m),
            ["policy.public.covered.husband-joins"] = (12, 2, EncounterFinishPolicy.AllActiveMenMustFinish, EncounterLocationPolicy.RouteIfNeeded, 0m),
            ["policy.public.exposed.exhibition"] = (48, 2, EncounterFinishPolicy.AllActiveMenMustFinish, EncounterLocationPolicy.CurrentOnly, 0m),
        };
        var groups = EncounterAxes.Reachable().Select(resolver.Resolve).GroupBy(row => row.Id).ToList();
        Assert.Equal(10, groups.Count);
        foreach (var group in groups)
        {
            var values = expected[group.Key];
            Assert.Equal(values.Cells, group.Count());
            foreach (var row in group)
            {
                Assert.Equal(values.Budget, row.ActBudget);
                Assert.Equal(values.Finish, row.FinishPolicy);
                Assert.Equal(values.Route, row.LocationPolicy);
                Assert.Equal(values.Floor, row.PrivacyFloor);
                Assert.Equal(EncounterDisposition.Active, row.Disposition);
                Assert.True(row.FinishAllowed);
            }
        }
    }

    [Fact]
    public void MissingPolicy_AndHighestPriorityTie_FailWithTupleAndIds()
    {
        var axes = EncounterAxes.Reachable().First();
        var rows = Policies();
        var selected = Resolver().Resolve(axes);
        var missing = new EncounterPolicyResolver(rows.Where(row => row.Id != selected.Id).ToList(), Engine().Encounter!);
        var error = Assert.Throws<DramaConfigurationException>(() => missing.Resolve(axes));
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains(axes.ToString(), error.Message);
        Assert.Contains("V-015", Assert.Throws<DramaConfigurationException>(() => missing.ValidateCoverage()).Message);
        var tied = new EncounterPolicyResolver([.. rows, selected with { Id = "policy.tie" }], Engine().Encounter!);
        error = Assert.Throws<DramaConfigurationException>(() => tied.Resolve(axes));
        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains(selected.Id, error.Message);
        Assert.Contains("policy.tie", error.Message);
        var overrideRow = selected with { Id = "policy.override", Priority = selected.Priority + 1, ActBudget = 7 };
        Assert.Equal(overrideRow, new EncounterPolicyResolver([.. rows, overrideRow], Engine().Encounter!).Resolve(axes));
    }

    [Fact]
    public void V015_CatalogValidationRejectsMissingCoverageAndTies()
    {
        var rows = Policies();
        var entries = rows.Select(row => new CatalogEntryPayload(CatalogKinds.EncounterPolicy, row.Id, "[]", row)).ToList();
        entries.Add(new CatalogEntryPayload(CatalogKinds.EngineSettings, "engine", "[]", Engine()));
        entries.RemoveAt(0);
        Assert.Contains("V-015", Assert.Throws<DramaConfigurationException>(() => CatalogValidator.Validate(entries)).Message);
        entries = rows.Select(row => new CatalogEntryPayload(CatalogKinds.EncounterPolicy, row.Id, "[]", row)).ToList();
        entries.Add(new CatalogEntryPayload(CatalogKinds.EngineSettings, "engine", "[]", Engine()));
        entries.Add(new CatalogEntryPayload(CatalogKinds.EncounterPolicy, "policy.tie", "[]", rows[0] with { Id = "policy.tie" }));
        Assert.Equal("DRAMA-CFG-003", Assert.Throws<DramaConfigurationException>(() => CatalogValidator.Validate(entries)).Code);
    }

    [Fact]
    public void V015_AcceptsTheAuthoredPolicyCatalogAndProvenance()
    {
        var root = Path.Combine(TestRepositoryRoot.Find(), "content", "drama");
        var paths = Directory.GetFiles(Path.Combine(root, "EncounterPolicy"), "*.md")
            .Append(Path.Combine(root, "EngineSettings", "engine.md"));
        var entries = paths.Select(path => ContentPackFormat.ReadEntry(File.ReadAllText(path)))
            .Select(entry => new CatalogEntryPayload(entry.Kind, entry.EntryId, entry.SourceJson,
                PayloadSchemaValidator.Validate(entry.Kind, entry.EntryId, entry.PayloadJson))).ToList();
        CatalogValidator.Validate(entries);
    }

    [Fact]
    public void FrameResolver_PreservesTheAuthoredRouteOrBlockDisposition()
    {
        var source = Policies()[0];
        var axes = EncounterAxes.Reachable().First(source.Match.Matches);
        var routeOrBlock = source with
        {
            Disposition = EncounterDisposition.RouteOrBlock,
            ActBudget = 0,
            FinishAllowed = false,
        };
        var resolver = new EncounterPolicyResolver([routeOrBlock], Engine().Encounter!);
        var frame = EncounterFrameResolver.Resolve(resolver,
            new EncounterAxesReading(axes, "room|wife;dean"), 1, 1, "room", "room") with
        {
            EncounterId = EncounterId.ForOpening(2, 1),
            MaterialChangeSeq = 0,
        };

        Assert.Equal(EncounterDisposition.RouteOrBlock, frame.Disposition);
        Assert.Equal(0, frame.ActBudget);
        Assert.False(frame.FinishAllowed);
        Assert.Equal(frame, EncounterFrame.FromFact(EncounterFrame.ToFact("route-block-frame", frame,
            1m, "Engine", 120, 2)));
    }

    [Fact]
    public void MissingBudgetAndImpossibleAuthoredMatch_FailExplicitly()
    {
        Assert.Throws<DramaConfigurationException>(() => PayloadSchemaValidator.Validate(CatalogKinds.EncounterPolicy,
            "policy.incomplete", """{"id":"policy.incomplete"}"""));
        var row = Policies()[0];
        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(() => new EncounterPolicyResolver(
            [row with { ActBudget = 9 }], Engine().Encounter!)).Code);
        Assert.Equal("DRAMA-CFG-002", Assert.Throws<DramaConfigurationException>(() => new EncounterPolicyResolver(
            [row with { Match = row.Match with { Setting = EncounterSetting.Private, Exposure = EncounterExposure.Covered } }],
            Engine().Encounter!)).Code);
    }

    [Fact]
    public void LiveOpportunityUsesNarrowerPlaceEnvironment_AndOpenFoldsIntoLong()
    {
        var state = DramaFixtures.State(agents:
        [
            DramaFixtures.Agent("becky", DramaRoles.Wife, location: "living-room"),
            DramaFixtures.Agent("dean", DramaRoles.Other, location: "living-room"),
        ]);
        var participants = new EncounterParticipantSet("becky", ["dean"], [], EncounterHusbandRole.Absent, null, [], 2);
        var place = DramaFixtures.Setup().Locations.Single(row => row.Id == "living-room");
        var environment = new ScenarioEnvironment("test", "Test", "none", "normal", "open", "true");
        foreach (var (band, time) in new[] { ("brief", EncounterTime.Brief), ("some", EncounterTime.Some),
            ("long", EncounterTime.Long), ("open", EncounterTime.Long) })
        {
            var reading = EncounterAxesDerivation.Derive(participants, state, place with { Opportunity = band },
                environment, EncounterOrigin.Spontaneous);
            Assert.Equal(time, reading.Axes.Time);
            reading = EncounterAxesDerivation.Derive(participants, state, place with { Opportunity = "open" },
                environment with { Opportunity = band }, EncounterOrigin.Spontaneous);
            Assert.Equal(time, reading.Axes.Time);
        }
        Assert.Equal(EncounterSetting.Private, EncounterAxesDerivation.Derive(participants, state,
            place with { Privacy = 0m }, environment, EncounterOrigin.Spontaneous).Axes.Setting);
    }

    [Fact]
    public void OpeningPolicyUsesBoundThirdParticipantsAndRecognizesAuthoredRouteOrigin()
    {
        var setup = DramaFixtures.Setup() with { MaxOtherMen = 2 };
        var state = DramaFixtures.State(agents:
        [
            DramaFixtures.Agent("becky", DramaRoles.Wife, location: "living-room"),
            DramaFixtures.Agent("dean", DramaRoles.Other, location: "living-room"),
            DramaFixtures.Agent("guest", "guest", location: "living-room"),
        ]);
        var context = new EncounterPolicyContext(Resolver(), setup, state, DramaFixtures.Settings(),
            setup.Locations.ToDictionary(row => row.Id, row => row.Privacy),
            new RecentBeatWindow(0m, new HashSet<string>()));
        var boundGuest = context.Open(
            new Dictionary<string, string> { ["wife"] = "becky", ["other"] = "dean", ["guest"] = "guest" },
            1, "living-room", false);
        var unboundGuest = context.Open(
            new Dictionary<string, string> { ["wife"] = "becky", ["other"] = "dean" },
            1, "living-room", false);
        Assert.Equal(EncounterSetting.Private, boundGuest.Axes!.Setting);
        Assert.Equal(EncounterSetting.Public, unboundGuest.Axes!.Setting);

        var route = new Fact("route", "scene-beat",
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = "becky",
                ["code"] = "brief.slip-away",
            },
            "Engine", FactChannels.Private, true, 300, 4, false, null, null);
        var planned = (context with { State = state with { Facts = [route] } }).Open(
            new Dictionary<string, string> { ["wife"] = "becky", ["other"] = "dean" },
            1, "living-room", false);
        Assert.Equal(EncounterOrigin.Planned, planned.Axes!.Origin);
        Assert.Equal(EncounterDisposition.Active, planned.Disposition);
    }

    [Fact]
    public void BoundaryJoinAndAudienceChange_AppendPolicySuccessorsWithoutResettingIdentityOrActs()
    {
        var setup = DramaFixtures.Setup() with { MaxOtherMen = 2 };
        var state = DramaFixtures.State(agents:
        [
            DramaFixtures.Agent("becky", DramaRoles.Wife, location: "living-room"),
            DramaFixtures.Agent("dean", DramaRoles.Other, location: "living-room"),
            DramaFixtures.Agent("sam", DramaRoles.Other, location: "kitchen"),
            DramaFixtures.Agent("guest", "guest", location: "kitchen"),
        ]);
        var context = new EncounterPolicyContext(Resolver(), setup, state, DramaFixtures.Settings(),
            setup.Locations.ToDictionary(row => row.Id, row => row.Privacy), new RecentBeatWindow(0m, new HashSet<string>()));
        var id = EncounterId.ForOpening(1, 1);
        var frame = context.Open(new Dictionary<string, string> { ["wife"] = "becky", ["other"] = "dean" },
            1, "living-room", false) with { EncounterId = id, MaterialChangeSeq = 0 };
        Assert.Equal("policy.private.some.one", frame.PolicyId);
        var facts = new List<Fact>
        {
            Fact("open", "scene-open", 1, id, ("a", "becky"), ("b", "dean"), ("loc", "living-room")),
            EncounterFrame.ToFact("frame", frame, 1m, "Engine", 300, 1),
            Fact("act", "intimacy-step", 1, id, ("a", "becky"), ("b", "dean"), ("code", "1c")),
        };
        var join = Fact("join", "encounter-joined", 2, id,
            ("agent", "sam"), ("by", "becky"), ("path", "invitation"));
        var joinedState = state with { Agents = new SortedDictionary<string, AgentRuntime>(state.Agents, StringComparer.Ordinal),
            Facts = facts };
        joinedState.Agents["sam"] = joinedState.Agents["sam"] with { LocationId = "living-room" };
        var index = 0;
        var result = SceneBoundary.Apply(new SceneBoundaryRequest(facts, [join],
            joinedState.Agents.ToDictionary(pair => pair.Key, pair => pair.Value.LocationId), [],
            new Dictionary<string, string> { ["wife"] = "becky", ["other"] = "dean", ["other2"] = "sam" },
            null, null, false, 2, 310, () => $"new-{++index}", "living-room",
            EncounterId: id, AgentRuntimes: joinedState.Agents, MaxOtherMen: 2,
            PolicyContext: context with { State = joinedState }));
        var successor = EncounterFrame.FromFact(Assert.Single(result.NewFacts, fact => fact.FactTypeId == "encounter-frame"))!;
        Assert.Equal("policy.private.some.shared", successor.PolicyId);
        Assert.Equal(4, successor.ActBudget);
        Assert.Equal(1, successor.MaterialChangeSeq);
        Assert.Equal(id, successor.EncounterId);
        Assert.DoesNotContain(result.NewFacts, fact => fact.FactTypeId == "scene-open" || fact.FactTypeId == "scene-close");
        facts.AddRange(result.StepFacts);
        facts.AddRange(result.NewFacts);
        var registry = ActiveEncounterRegistry.Build(facts, joinedState.Agents, 2, 2,
            new Dictionary<string, EncounterHusbandRole> { [id.Value] = EncounterHusbandRole.Absent });
        Assert.Equal(1, Assert.Single(registry).ActsLanded);
        var joinedMemberFinish = Boundary(context with { State = joinedState }, facts,
            [Fact("joined-sam-finishes", "finish", 3, id, ("a", "sam"), ("b", "becky"))], id, 3);
        Assert.DoesNotContain(joinedMemberFinish.NewFacts,
            fact => fact.FactTypeId is "scene-open" or "scene-close");
        var budgetFacts = facts.Concat(joinedMemberFinish.NewFacts).Concat(joinedMemberFinish.StepFacts).Concat(
            Enumerable.Range(3, 3).Select(step => Fact($"budget-act-{step}", SceneBoundary.IntimacyStepFactType,
                step, id, ("a", "becky"), ("b", "dean"), ("code", "1c")))).ToList();
        var budgetState = joinedState with { Facts = budgetFacts, StepIndex = 5 };
        var budget = DramaStepPlanner.SceneBudget(
            SceneSelectionContext.For(budgetFacts, budgetState.Agents.Values.ToList(), 6, DramaFixtures.PostEncounterPolicy()),
            budgetState, setup, ActSituationTable.From(DramaFixtures.ActSituations()
                .ToDictionary(row => row.Id, row => row.Payload, StringComparer.Ordinal)));
        Assert.NotNull(budget);
        Assert.Equal(4, budget!.ActsLanded);
        Assert.Equal(EncounterFinishPolicy.AllActiveMenMustFinish, budget.Frame!.FinishPolicy);
        Assert.True(budget.FinishPending);

        joinedState.Agents["guest"] = joinedState.Agents["guest"] with { LocationId = "living-room" };
        var audienceResult = Boundary(context with { State = joinedState }, facts, [], id, 3);
        var changed = EncounterFrame.FromFact(Assert.Single(audienceResult.NewFacts,
            fact => fact.FactTypeId == EncounterFrame.FactType))!;
        Assert.Equal("policy.public.exposed.exhibition", changed.PolicyId);
        Assert.Equal(2, changed.ActBudget);
        Assert.Equal(id, changed.EncounterId);
        Assert.Equal(EncounterFinishPolicy.AllActiveMenMustFinish, changed.FinishPolicy);
        Assert.Equal(2, changed.MaterialChangeSeq);
        Assert.Same(successor, (context with { State = joinedState with { Agents = state.Agents } })
            .Successor(successor, facts, false));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public void SameStepJoinAndIndependentClose_IncludeTheCommittedParticipantOnReplay(bool alreadyShared, bool declared)
    {
        var (context, facts, id, bindings, joining) = JoinFixture(alreadyShared);
        var join = Fact("join", ActiveEncounterRegistry.JoinedFactType, 2, id,
            ("agent", joining), ("by", "becky"), ("path", "invitation"));
        var step = new List<Fact>
        {
            join,
            Fact("joined-act", SceneBoundary.IntimacyStepFactType, 2, id,
                ("a", "becky"), ("b", joining), ("code", "1c")),
            Fact("joined-progress", ActContinuity.InProgressFactType, 2, id,
                ("a", "becky"), ("b", joining), ("code", "kiss"), ("what", "a kiss"), ("started", 2m)),
        };
        if (!declared)
            step.Add(Fact("discovery", SceneBoundary.DiscoveredFactType, 2, id, ("a", "becky"), ("b", joining)));
        var next = 0;
        var request = new SceneBoundaryRequest(facts, step,
            context.State.Agents.ToDictionary(pair => pair.Key, pair => pair.Value.LocationId), [],
            bindings, null, null, declared, 2, 310, () => $"close-{++next}", "living-room",
            EncounterId: id, AgentRuntimes: context.State.Agents, MaxOtherMen: 3, PolicyContext: context);
        var result = SceneBoundary.Apply(request);
        var close = Assert.Single(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal(declared ? SceneBoundary.DeclaredReason : SceneBoundary.InterruptionReason, close.Args["reason"]);
        var expected = alreadyShared ? new[] { "becky", "dean", "sam", joining } : new[] { "becky", "dean", joining };
        Assert.True(expected.ToHashSet(StringComparer.Ordinal).SetEquals(ActiveEncounterRegistry.ParticipantIds(close)));
        Assert.Equal(id.Value, close.Args[EncounterFrame.Args.Encounter]);
        Assert.All(result.StepFacts.Skip(1).Take(2), fact =>
        {
            Assert.Equal(1m, fact.Args["scene"]);
            Assert.Equal(id.Value, fact.Args[EncounterFrame.Args.Encounter]);
        });
        Assert.Contains(result.NewFacts, fact => fact.FactTypeId == ActContinuity.ClosedFactType
            && Equals(fact.Args["b"], joining));
        var history = facts.Concat(result.StepFacts).Concat(result.NewFacts).ToList();
        Assert.False(SceneBoundary.PairState(history, "becky", joining, 2).IsOpen);
        Assert.Empty(ActiveEncounterRegistry.ValidateCommittedState(history, context.State.Agents, 2, 3, id));
        var replay = SceneBoundary.Apply(request with
        {
            StateFacts = history,
            StepFacts = [],
            EndsEncounter = true,
            StepIndex = 3,
        });
        Assert.DoesNotContain(replay.NewFacts, fact => fact.FactTypeId is SceneBoundary.OpenFactType or SceneBoundary.CloseFactType);
    }

    [Theory]
    [InlineData(false, FactChannels.Covert)]
    [InlineData(false, FactChannels.Private)]
    [InlineData(false, FactChannels.Public)]
    [InlineData(true, FactChannels.Covert)]
    [InlineData(true, FactChannels.Private)]
    [InlineData(true, FactChannels.Public)]
    public void PolicyNearDiscovery_ClosesOnlyWhenTheSharedPageShowsTheSighting(bool shared, string channel)
    {
        var (context, facts, id, _, _) = JoinFixture(shared);
        var near = Fact("near", SceneBoundary.NearDiscoveryFactType, 2, id,
            ("a", "becky"), ("b", "dean"), ("how", "saw")) with { Channel = channel };

        var result = Boundary(context, facts, [near], id, 2);

        if (string.Equals(channel, FactChannels.Public, StringComparison.Ordinal))
        {
            var close = Assert.Single(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
            Assert.Equal(SceneBoundary.InterruptionReason, close.Args["reason"]);
        }
        else
        {
            Assert.DoesNotContain(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
            Assert.Contains(result.StepFacts, fact => fact.FactTypeId == SceneBoundary.NearDiscoveryFactType);
        }
    }

    [Fact]
    public void SameStepJoinAndOneFinish_UsesTheResolvedSharedPolicy()
    {
        var (context, facts, id, bindings, joining) = JoinFixture(false);
        var join = Fact("join", ActiveEncounterRegistry.JoinedFactType, 2, id,
            ("agent", joining), ("by", "becky"), ("path", "invitation"));
        var finish = Fact("finish-dean", SceneBoundary.FinishFactType, 2, id, ("a", "dean"), ("b", "becky"));
        var next = 0;
        var result = SceneBoundary.Apply(new SceneBoundaryRequest(facts, [join, finish],
            context.State.Agents.ToDictionary(pair => pair.Key, pair => pair.Value.LocationId), [],
            bindings, null, null, true, 2, 310, () => $"finish-{++next}", "living-room",
            EncounterId: id, AgentRuntimes: context.State.Agents, MaxOtherMen: 3, PolicyContext: context));
        Assert.DoesNotContain(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        var history = facts.Concat(result.StepFacts).Concat(result.NewFacts).ToList();
        var active = Assert.Single(ActiveEncounterRegistry.ValidateCommittedState(history, context.State.Agents, 2, 3, id));
        Assert.Equal(EncounterFinishPolicy.AllActiveMenMustFinish, active.Frame.FinishPolicy);
        Assert.True(active.Participants.ActiveOtherManIds.SetEquals([joining]));
        Assert.True(active.FinishedOtherManIds.SetEquals(["dean"]));
        var lastFinish = Boundary(context, history,
            [Fact("finish-joining", SceneBoundary.FinishFactType, 3, id, ("a", joining), ("b", "becky"))], id, 3);
        var close = Assert.Single(lastFinish.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.True(new[] { "becky", "dean", joining }.ToHashSet(StringComparer.Ordinal)
            .SetEquals(ActiveEncounterRegistry.ParticipantIds(close)));
        Assert.Empty(ActiveEncounterRegistry.ValidateCommittedState(
            history.Concat(lastFinish.StepFacts).Concat(lastFinish.NewFacts).ToList(), context.State.Agents, 3, 3, id));
    }

    [Fact]
    public void SameStepJoinAndDeparture_CloseEveryHistoricalParticipantWithoutLosingDepartureIdentity()
    {
        var (context, facts, id, bindings, joining) = JoinFixture(true);
        var join = Fact("join", ActiveEncounterRegistry.JoinedFactType, 2, id,
            ("agent", joining), ("by", "becky"), ("path", "invitation"));
        var leave = Fact("leave", ActiveEncounterRegistry.LeftFactType, 2, id,
            ("a", "becky"), ("b", "dean"), ("agent", "dean"), ("reason", "departed"));
        var next = 0;
        var request = new SceneBoundaryRequest(facts, [join, leave],
            context.State.Agents.ToDictionary(pair => pair.Key, pair => pair.Value.LocationId), [],
            bindings, null, null, true, 2, 310, () => $"leave-{++next}", "living-room",
            EncounterId: id, AgentRuntimes: context.State.Agents, MaxOtherMen: 3, PolicyContext: context);
        var result = SceneBoundary.Apply(request);
        var stampedLeave = Assert.Single(result.StepFacts, fact => fact.FactTypeId == ActiveEncounterRegistry.LeftFactType);
        Assert.Equal(id.Value, stampedLeave.Args[EncounterFrame.Args.Encounter]);
        Assert.Equal(1m, stampedLeave.Args["scene"]);
        var close = Assert.Single(result.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal("becky", close.Args["a"]);
        Assert.Equal("sam", close.Args["b"]);
        var history = facts.Concat(result.StepFacts).Concat(result.NewFacts).ToList();
        foreach (var man in new[] { "dean", "sam", joining })
            Assert.False(SceneBoundary.PairState(history, "becky", man, 2).IsOpen);
        Assert.True(new[] { "becky", "dean", "sam", joining }.ToHashSet(StringComparer.Ordinal)
            .SetEquals(ActiveEncounterRegistry.ParticipantIds(close)));
        Assert.Empty(ActiveEncounterRegistry.ValidateCommittedState(history, context.State.Agents, 2, 3, id));
        var replay = SceneBoundary.Apply(request with { StateFacts = history, StepFacts = [], StepIndex = 3 });
        Assert.DoesNotContain(replay.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);

        var incompleteArgs = new SortedDictionary<string, object>(close.Args, StringComparer.Ordinal)
        {
            ["participants"] = $"becky;sam;{joining}",
        };
        var incompleteHistory = history.Select(fact => fact.FactId == close.FactId
            ? fact with { Args = incompleteArgs } : fact).ToList();
        var error = Assert.Throws<DramaConfigurationException>(() => SceneBoundary.Apply(request with
        {
            StateFacts = incompleteHistory,
            StepFacts = [],
            StepIndex = 3,
        }));
        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("every participant", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EarlierJoinAndDeparture_CloseHistoricalParticipantsAndReplayByEncounterIdentity()
    {
        var (context, facts, id, bindings, joining) = JoinFixture(true);
        context.State.Agents["liam"] = DramaFixtures.Agent("liam", DramaRoles.Other, location: "kitchen");
        var next = 0;
        var join = Fact("join", ActiveEncounterRegistry.JoinedFactType, 2, id,
            ("agent", joining), ("by", "becky"), ("path", "invitation"));
        var request = new SceneBoundaryRequest(facts, [join],
            context.State.Agents.ToDictionary(pair => pair.Key, pair => pair.Value.LocationId), [],
            bindings, null, null, false, 2, 310, () => $"history-{++next}", "living-room",
            EncounterId: id, AgentRuntimes: context.State.Agents, MaxOtherMen: 3, PolicyContext: context);
        var joined = SceneBoundary.Apply(request);
        Assert.DoesNotContain(joined.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        var afterJoin = facts.Concat(joined.StepFacts).Concat(joined.NewFacts).ToList();
        context.State.Agents["dean"] = context.State.Agents["dean"] with { LocationId = "kitchen" };
        var leave = Fact("leave", ActiveEncounterRegistry.LeftFactType, 3, id,
            ("a", "becky"), ("b", "dean"), ("agent", "dean"), ("reason", "departed"));
        var departed = SceneBoundary.Apply(request with
        {
            StateFacts = afterJoin,
            StepFacts = [leave],
            Locations = context.State.Agents.ToDictionary(pair => pair.Key, pair => pair.Value.LocationId),
            StepIndex = 3,
        });
        Assert.DoesNotContain(departed.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        var afterDeparture = afterJoin.Concat(departed.StepFacts).Concat(departed.NewFacts).ToList();
        var closed = SceneBoundary.Apply(request with
        {
            StateFacts = afterDeparture,
            StepFacts = [],
            Locations = context.State.Agents.ToDictionary(pair => pair.Key, pair => pair.Value.LocationId),
            EndsEncounter = true,
            StepIndex = 4,
        });
        var close = Assert.Single(closed.NewFacts, fact => fact.FactTypeId == SceneBoundary.CloseFactType);
        Assert.Equal(id.Value, close.Args[EncounterFrame.Args.Encounter]);
        Assert.Equal("becky", close.Args["a"]);
        Assert.Equal("sam", close.Args["b"]);
        var members = ActiveEncounterRegistry.ParticipantIds(close).ToHashSet(StringComparer.Ordinal);
        Assert.True(members.SetEquals(["becky", "dean", "sam", joining]));
        Assert.DoesNotContain("liam", members);
        var history = afterDeparture.Concat(closed.StepFacts).Concat(closed.NewFacts).ToList();
        foreach (var man in new[] { "dean", "sam", joining })
            Assert.False(SceneBoundary.PairState(history, "becky", man, 4).IsOpen);
        Assert.Empty(ActiveEncounterRegistry.ValidateCommittedState(history, context.State.Agents, 4, 3, id));
        var replay = SceneBoundary.Apply(request with
        {
            StateFacts = history,
            StepFacts = [],
            Locations = context.State.Agents.ToDictionary(pair => pair.Key, pair => pair.Value.LocationId),
            EndsEncounter = true,
            StepIndex = 5,
        });
        Assert.DoesNotContain(replay.NewFacts, fact => fact.FactTypeId is SceneBoundary.OpenFactType or SceneBoundary.CloseFactType);
    }

    [Fact]
    public void JoinedPair_DepartureAndCloseDoNotCancelALaterEncounter()
    {
        var (context, facts, id, bindings, joining) = JoinFixture(false);
        var next = 0;
        var request = new SceneBoundaryRequest(facts,
            [Fact("join", ActiveEncounterRegistry.JoinedFactType, 2, id,
                ("agent", joining), ("by", "becky"), ("path", "invitation"))],
            context.State.Agents.ToDictionary(pair => pair.Key, pair => pair.Value.LocationId), [],
            bindings, null, null, false, 2, 310, () => $"pair-state-{++next}", "living-room",
            EncounterId: id, AgentRuntimes: context.State.Agents, MaxOtherMen: 3, PolicyContext: context);
        var joined = SceneBoundary.Apply(request);
        var history = facts.Concat(joined.StepFacts).Concat(joined.NewFacts).ToList();
        var joinedPair = SceneBoundary.PairState(history, "becky", joining, 2);
        Assert.True(joinedPair.IsOpen);
        Assert.Equal(id, joinedPair.EncounterId);
        Assert.Equal(1, joinedPair.OpenedAtStepIndex);
        var departed = SceneBoundary.Apply(request with
        {
            StateFacts = history,
            StepFacts = [Fact("leave", ActiveEncounterRegistry.LeftFactType, 3, id,
                ("agent", joining), ("reason", "departed"))],
            StepIndex = 3,
        });
        history.AddRange(departed.StepFacts);
        history.AddRange(departed.NewFacts);
        Assert.False(SceneBoundary.PairState(history, "becky", joining, 3).IsOpen);
        Assert.True(SceneBoundary.PairState(history, "becky", "dean", 3).IsOpen);
        var closed = SceneBoundary.Apply(request with
        {
            StateFacts = history, StepFacts = [], StepIndex = 4, EndsEncounter = true,
        });
        history.AddRange(closed.StepFacts);
        history.AddRange(closed.NewFacts);
        Assert.False(SceneBoundary.PairState(history, "becky", joining, 4).IsOpen);
        var secondId = EncounterId.ForOpening(5, 2);
        var secondBindings = new Dictionary<string, string> { ["wife"] = "becky", ["other"] = joining };
        var secondFrame = context.Open(secondBindings, 2, "living-room", false) with
        {
            EncounterId = secondId, MaterialChangeSeq = 0,
        };
        var reopened = SceneBoundary.Apply(request with
        {
            StateFacts = history,
            StepFacts = [Fact("later-act", SceneBoundary.IntimacyStepFactType, 5, secondId,
                ("a", "becky"), ("b", joining), ("code", "1c"))],
            RoleBindings = secondBindings, StepIndex = 5, EncounterId = secondId, PendingFrame = secondFrame,
        });
        history.AddRange(reopened.StepFacts);
        history.AddRange(reopened.NewFacts);
        var latest = SceneBoundary.PairState(history, "becky", joining, 5);
        Assert.True(latest.IsOpen);
        Assert.Equal(secondId, latest.EncounterId);
        Assert.Equal(2, latest.SceneNumber);
        Assert.Equal(5, latest.OpenedAtStepIndex);
        Assert.Equal(1, latest.ActBeatsInScene);
        Assert.False(SceneBoundary.PairState(history, "becky", joining, 4).IsOpen);
    }

    [Fact]
    public void PairState_ExplicitLifecycleCompatibilityRejectsMixedOrMissingV2Identity()
    {
        var (_, facts, id, _, _) = JoinFixture(false);
        var legacyArgs = new SortedDictionary<string, object>(facts[0].Args, StringComparer.Ordinal);
        legacyArgs.Remove(EncounterFrame.Args.Encounter);
        var legacy = facts[0] with { Args = legacyArgs };
        var historical = SceneBoundary.LegacyPairState([legacy], "becky", "dean", 1);
        Assert.True(historical.IsOpen);
        Assert.Null(historical.EncounterId);
        Assert.Equal(1, historical.SceneNumber);
        Assert.False(SceneBoundary.PairState([], "becky", "dean", 0).IsOpen);
        Assert.Equal("DRAMA-CFG-003", Assert.Throws<DramaConfigurationException>(() =>
            SceneBoundary.PairState([legacy], "becky", "dean", 1)).Code);
        var close = Fact("close", SceneBoundary.CloseFactType, 2, id, ("a", "becky"), ("b", "dean"));
        Assert.Equal("DRAMA-CFG-003", Assert.Throws<DramaConfigurationException>(() =>
            SceneBoundary.PairState([legacy, close], "becky", "dean", 2)).Code);
        var missing = new SortedDictionary<string, object>(facts[0].Args, StringComparer.Ordinal)
        {
            [EncounterFrame.Args.Encounter] = null!,
        };
        Assert.Equal("DRAMA-CFG-003", Assert.Throws<DramaConfigurationException>(() =>
            SceneBoundary.PairState([facts[0] with { Args = missing }], "becky", "dean", 1)).Code);
        Assert.False(SceneBoundary.PairState(facts, "becky", "uninvolved", 1).IsOpen);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SameStepJoinAndClose_StillRejectsInvalidJoinAuthorityOrPath(bool invalidAuthority)
    {
        var (context, facts, id, bindings, joining) = JoinFixture(false);
        var args = invalidAuthority
            ? new[] { ("agent", (object)joining), ("by", (object)"dean"), ("path", (object)"invitation") }
            : new[] { ("agent", (object)joining), ("by", (object)"becky") };
        var join = Fact("join", ActiveEncounterRegistry.JoinedFactType, 2, id, args);
        var error = Assert.Throws<DramaConfigurationException>(() => SceneBoundary.Apply(new SceneBoundaryRequest(
            facts, [join], context.State.Agents.ToDictionary(pair => pair.Key, pair => pair.Value.LocationId), [],
            bindings, null, null, true, 2, 310, () => "invalid", "living-room",
            EncounterId: id, AgentRuntimes: context.State.Agents, MaxOtherMen: 3, PolicyContext: context)));
        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains(invalidAuthority ? "wife" : "path", error.Message, StringComparison.Ordinal);
    }

    private static (EncounterPolicyContext Context, List<Fact> Facts, EncounterId Id,
        Dictionary<string, string> Bindings, string Joining) JoinFixture(bool alreadyShared)
    {
        var setup = DramaFixtures.Setup() with { MaxOtherMen = 3 };
        var state = DramaFixtures.State(agents:
        [
            DramaFixtures.Agent("becky", DramaRoles.Wife, location: "living-room"),
            DramaFixtures.Agent("dean", DramaRoles.Other, location: "living-room"),
            DramaFixtures.Agent("sam", DramaRoles.Other, location: alreadyShared ? "living-room" : "kitchen"),
            DramaFixtures.Agent("alex", DramaRoles.Other, location: alreadyShared ? "kitchen" : "elsewhere"),
        ]);
        var context = new EncounterPolicyContext(Resolver(), setup, state, DramaFixtures.Settings(),
            setup.Locations.ToDictionary(row => row.Id, row => row.Privacy), new RecentBeatWindow(0m, new HashSet<string>()));
        var id = EncounterId.ForOpening(1, 1);
        var initialBindings = new Dictionary<string, string> { ["wife"] = "becky", ["other"] = "dean" };
        if (alreadyShared)
            initialBindings["other2"] = "sam";
        var frame = context.Open(initialBindings, 1, "living-room", false) with { EncounterId = id, MaterialChangeSeq = 0 };
        var participants = alreadyShared ? "becky;dean;sam" : "becky;dean";
        var facts = new List<Fact>
        {
            Fact("open", SceneBoundary.OpenFactType, 1, id,
                ("a", "becky"), ("b", "dean"), ("participants", participants), ("loc", "living-room")),
            EncounterFrame.ToFact("frame", frame, 1m, "Engine", 300, 1),
            Fact("act", SceneBoundary.IntimacyStepFactType, 1, id, ("a", "becky"), ("b", "dean"), ("code", "1c")),
        };
        var joining = alreadyShared ? "alex" : "sam";
        state.Agents[joining] = state.Agents[joining] with { LocationId = "living-room" };
        var bindings = new Dictionary<string, string>(initialBindings) { [alreadyShared ? "other3" : "other2"] = joining };
        return (context, facts, id, bindings, joining);
    }

    [Fact]
    public void SharedFinishWaitsForEveryMan_AndPartialDepartureReResolvesTheRemainingBudget()
    {
        var setup = DramaFixtures.Setup() with { MaxOtherMen = 2 };
        var state = DramaFixtures.State(agents:
        [
            DramaFixtures.Agent("becky", DramaRoles.Wife, location: "living-room"),
            DramaFixtures.Agent("dean", DramaRoles.Other, location: "living-room"),
            DramaFixtures.Agent("sam", DramaRoles.Other, location: "living-room"),
        ]);
        var context = new EncounterPolicyContext(Resolver(), setup, state, DramaFixtures.Settings(),
            setup.Locations.ToDictionary(row => row.Id, row => row.Privacy), new RecentBeatWindow(0m, new HashSet<string>()));
        var id = EncounterId.ForOpening(1, 1);
        var frame = context.Open(new Dictionary<string, string> { ["wife"] = "becky", ["other"] = "dean", ["other2"] = "sam" },
            1, "living-room", false) with { EncounterId = id, MaterialChangeSeq = 0 };
        var facts = new List<Fact>
        {
            Fact("open", "scene-open", 1, id, ("a", "becky"), ("b", "dean"), ("participants", "becky;dean;sam"), ("loc", "living-room")),
            EncounterFrame.ToFact("frame", frame, 1m, "Engine", 300, 1),
            Fact("act", "intimacy-step", 1, id, ("a", "becky"), ("b", "dean"), ("code", "1c")),
        };
        var first = Boundary(context, facts, [Fact("finish-sam", "finish", 2, id, ("a", "sam"), ("b", "becky"))], id, 2);
        Assert.DoesNotContain(first.NewFacts, fact => fact.FactTypeId == "scene-close");
        var withFirstFinish = facts.Concat(first.StepFacts).Concat(first.NewFacts).ToList();
        var registry = ActiveEncounterRegistry.Build(withFirstFinish, state.Agents, 2, 2,
            new Dictionary<string, EncounterHusbandRole> { [id.Value] = EncounterHusbandRole.Absent });
        Assert.Equal(new[] { "sam" }, Assert.Single(registry).FinishedOtherManIds);
        var second = Boundary(context, withFirstFinish,
            [Fact("finish-dean", "finish", 3, id, ("a", "dean"), ("b", "becky"))], id, 3);
        Assert.Single(second.NewFacts, fact => fact.FactTypeId == "scene-close");

        var departedState = state with { Agents = new SortedDictionary<string, AgentRuntime>(state.Agents, StringComparer.Ordinal) };
        departedState.Agents["sam"] = departedState.Agents["sam"] with { LocationId = "kitchen" };
        var left = Boundary(context with { State = departedState }, facts,
            [Fact("leave-sam", "encounter-left", 2, id, ("agent", "sam"), ("reason", "departed"))], id, 2);
        Assert.DoesNotContain(left.NewFacts, fact => fact.FactTypeId == "scene-close");
        var successor = EncounterFrame.FromFact(Assert.Single(left.NewFacts, fact => fact.FactTypeId == "encounter-frame"))!;
        Assert.Equal(id, successor.EncounterId);
        Assert.Equal("policy.private.some.one", successor.PolicyId);
        Assert.Equal(3, successor.ActBudget);
        Assert.Equal(1, successor.MaterialChangeSeq);
        Assert.Equal(1, Assert.Single(ActiveEncounterRegistry.Build(facts.Concat(left.StepFacts).Concat(left.NewFacts).ToList(),
            departedState.Agents, 2, 2, new Dictionary<string, EncounterHusbandRole> { [id.Value] = EncounterHusbandRole.Absent })).ActsLanded);
    }

    [Fact]
    public void CommittedRoute_ReResolvesPolicyAndPreservesOpeningPlaceAndActCount()
    {
        var setup = DramaFixtures.Setup() with { MaxOtherMen = 2 };
        var state = DramaFixtures.State(agents:
        [
            DramaFixtures.Agent("becky", DramaRoles.Wife, location: "living-room"),
            DramaFixtures.Agent("dean", DramaRoles.Other, location: "living-room"),
            DramaFixtures.Agent("guest", "guest", location: "living-room"),
        ]);
        var context = new EncounterPolicyContext(Resolver(), setup, state, DramaFixtures.Settings(),
            setup.Locations.ToDictionary(row => row.Id, row => row.Privacy), new RecentBeatWindow(0m, new HashSet<string>()));
        var id = EncounterId.ForOpening(1, 1);
        var frame = context.Open(new Dictionary<string, string> { ["wife"] = "becky", ["other"] = "dean" },
            1, "living-room", false) with { EncounterId = id, MaterialChangeSeq = 0 };
        Assert.Equal("policy.public.exposed.exhibition", frame.PolicyId);
        var serialized = EncounterFrame.ToFact("frame", frame, 1m, "Engine", 300, 1);
        var malformed = new SortedDictionary<string, object>(serialized.Args, StringComparer.Ordinal);
        malformed.Remove("setting");
        Assert.Equal("DRAMA-CFG-003", Assert.Throws<DramaConfigurationException>(
            () => EncounterFrame.FromFact(serialized with { Args = malformed })).Code);
        var facts = new List<Fact>
        {
            Fact("open", "scene-open", 1, id, ("a", "becky"), ("b", "dean"), ("loc", "living-room")),
            serialized,
            Fact("act", "intimacy-step", 1, id, ("a", "becky"), ("b", "dean"), ("code", "1c")),
        };
        state.Agents["becky"] = state.Agents["becky"] with { LocationId = "kitchen" };
        state.Agents["dean"] = state.Agents["dean"] with { LocationId = "kitchen" };
        var next = 0;
        var result = SceneBoundary.Apply(new SceneBoundaryRequest(facts, [],
            state.Agents.ToDictionary(pair => pair.Key, pair => pair.Value.LocationId), [],
            new Dictionary<string, string> { ["wife"] = "becky", ["other"] = "dean" }, null, null,
            false, 2, 310, () => $"route-{++next}", "kitchen",
            RouteRelocation: StoryletRelocations.PrivateIfNeeded, RouteApplied: true,
            EncounterId: id, AgentRuntimes: state.Agents, MaxOtherMen: 2, PolicyContext: context));
        var successor = EncounterFrame.FromFact(Assert.Single(result.NewFacts,
            fact => fact.FactTypeId == EncounterFrame.FactType))!;
        Assert.StartsWith("policy.private.", successor.PolicyId);
        Assert.Equal("living-room", successor.OpenSceneLocationId);
        Assert.Equal("kitchen", successor.CurrentLocationId);
        Assert.Equal(2, successor.RouteCompletedAtStep);
        Assert.Equal(1, successor.MaterialChangeSeq);
        Assert.Equal(1, Assert.Single(ActiveEncounterRegistry.Build(
            facts.Concat(result.NewFacts).ToList(), state.Agents, 2, 2,
            new Dictionary<string, EncounterHusbandRole> { [id.Value] = EncounterHusbandRole.Absent })).ActsLanded);
    }

    [Fact]
    public void PolicyBackedRoute_RejectsAnUnconfiguredRelocation()
    {
        var setup = DramaFixtures.Setup() with { MaxOtherMen = 2 };
        var state = DramaFixtures.State(agents:
        [
            DramaFixtures.Agent("becky", DramaRoles.Wife, location: "living-room"),
            DramaFixtures.Agent("dean", DramaRoles.Other, location: "living-room"),
        ]);
        var context = new EncounterPolicyContext(Resolver(), setup, state, DramaFixtures.Settings(),
            setup.Locations.ToDictionary(row => row.Id, row => row.Privacy),
            new RecentBeatWindow(0m, new HashSet<string>()));
        var id = EncounterId.ForOpening(1, 1);
        var frame = context.Open(new Dictionary<string, string> { ["wife"] = "becky", ["other"] = "dean" },
            1, "living-room", false) with { EncounterId = id, MaterialChangeSeq = 0 };
        var facts = new List<Fact>
        {
            Fact("open", "scene-open", 1, id, ("a", "becky"), ("b", "dean"), ("loc", "living-room")),
            EncounterFrame.ToFact("frame", frame, 1m, "Engine", 300, 1),
        };
        var error = Assert.Throws<DramaConfigurationException>(() => SceneBoundary.Apply(new SceneBoundaryRequest(
            facts, [],
            state.Agents.ToDictionary(pair => pair.Key, pair => pair.Value.LocationId), [],
            new Dictionary<string, string> { ["wife"] = "becky", ["other"] = "dean" },
            null, null, false, 2, 310, () => "route", "living-room",
            RouteRelocation: StoryletRelocations.BelievedPlace, RouteApplied: true,
            EncounterId: id, AgentRuntimes: state.Agents, MaxOtherMen: 2, PolicyContext: context)));
        Assert.Equal("DRAMA-CFG-002", error.Code);
        Assert.Contains("not a private policy", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void PolicyBackedRoute_WithoutDurableEncounterId_FailsExplicitly()
    {
        var setup = DramaFixtures.Setup() with { MaxOtherMen = 2 };
        var state = DramaFixtures.State(agents:
        [
            DramaFixtures.Agent("becky", DramaRoles.Wife, location: "living-room"),
            DramaFixtures.Agent("dean", DramaRoles.Other, location: "living-room"),
        ]);
        var context = new EncounterPolicyContext(Resolver(), setup, state, DramaFixtures.Settings(),
            setup.Locations.ToDictionary(row => row.Id, row => row.Privacy),
            new RecentBeatWindow(0m, new HashSet<string>()));
        var open = new Fact("open", "scene-open",
            new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["a"] = "becky",
                ["b"] = "dean",
                ["scene"] = 1m,
                ["loc"] = "living-room",
            },
            "Engine", FactChannels.Private, true, 300, 1, false, null, null);

        var error = Assert.Throws<DramaConfigurationException>(() => SceneBoundary.Apply(new SceneBoundaryRequest(
            [open], [],
            state.Agents.ToDictionary(pair => pair.Key, pair => pair.Value.LocationId), [],
            new Dictionary<string, string> { ["wife"] = "becky", ["other"] = "dean" },
            null, null, false, 2, 310, () => "route", "kitchen",
            RouteRelocation: StoryletRelocations.PrivateIfNeeded, RouteApplied: true,
            AgentRuntimes: state.Agents, MaxOtherMen: 2, PolicyContext: context)));

        Assert.Equal("DRAMA-CFG-003", error.Code);
        Assert.Contains("without a durable encounter id", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void OpeningRoute_IsRecordedOnTheInitialFrameAndCannotBeRepeated()
    {
        var setup = DramaFixtures.Setup() with { MaxOtherMen = 2 };
        var state = DramaFixtures.State(agents:
        [
            DramaFixtures.Agent("becky", DramaRoles.Wife, location: "living-room"),
            DramaFixtures.Agent("dean", DramaRoles.Other, location: "living-room"),
        ]);
        var context = new EncounterPolicyContext(Resolver(), setup, state, DramaFixtures.Settings(),
            setup.Locations.ToDictionary(row => row.Id, row => row.Privacy),
            new RecentBeatWindow(0m, new HashSet<string>()));
        var id = EncounterId.ForOpening(2, 1);
        var frame = context.Open(new Dictionary<string, string> { ["wife"] = "becky", ["other"] = "dean" },
            1, "living-room", false) with { EncounterId = id, MaterialChangeSeq = 0 };
        var step = Fact("opening-act", "intimacy-step", 2, id,
            ("a", "becky"), ("b", "dean"), ("code", "1c"));
        var request = new SceneBoundaryRequest([], [step],
            state.Agents.ToDictionary(pair => pair.Key, pair => pair.Value.LocationId), [],
            new Dictionary<string, string> { ["wife"] = "becky", ["other"] = "dean" },
            null, null, false, 2, 310, () => "opening-route", "living-room",
            RouteRelocation: StoryletRelocations.PrivateIfNeeded,
            RouteApplied: true,
            PendingFrame: frame,
            EncounterId: id,
            AgentRuntimes: state.Agents,
            MaxOtherMen: 2,
            PolicyContext: context);

        var result = SceneBoundary.Apply(request);
        var persisted = EncounterFrame.FromFact(Assert.Single(result.NewFacts,
            fact => fact.FactTypeId == EncounterFrame.FactType))!;
        Assert.Equal("living-room", persisted.RouteDestinationId);
        Assert.Equal(2, persisted.RouteCompletedAtStep);
        Assert.Equal(0, persisted.MaterialChangeSeq);

        var repeatedRoute = request with
        {
            StateFacts = result.NewFacts.Concat(result.StepFacts).ToList(),
            StepFacts = [Fact("repeated-route", "intimacy-step", 3, id,
                ("a", "becky"), ("b", "dean"), ("code", "1c"))],
            StepIndex = 3,
        };
        var error = Assert.Throws<DramaConfigurationException>(() => SceneBoundary.Apply(repeatedRoute));
        Assert.Contains("already completed its configured route", error.Message, StringComparison.Ordinal);
    }

    private static SceneBoundaryResult Boundary(EncounterPolicyContext context, IReadOnlyList<Fact> prior,
        IReadOnlyList<Fact> stepFacts, EncounterId id, int step)
    {
        var index = 0;
        return SceneBoundary.Apply(new SceneBoundaryRequest(prior, stepFacts,
            context.State.Agents.ToDictionary(pair => pair.Key, pair => pair.Value.LocationId), [],
            new Dictionary<string, string> { ["wife"] = "becky", ["other"] = "dean", ["other2"] = "sam" },
            null, null, false, step, 300, () => $"boundary-{step}-{++index}", "living-room",
            EncounterId: id, AgentRuntimes: context.State.Agents, MaxOtherMen: 2, PolicyContext: context));
    }

    private static Fact Fact(string name, string type, int step, EncounterId id, params (string Key, object Value)[] values)
        => new(name, type, new SortedDictionary<string, object>(values.ToDictionary(value => value.Key, value => value.Value),
            StringComparer.Ordinal) { ["encounter"] = id.Value, ["scene"] = 1m }, "Engine",
            FactChannels.Private, true, 300, step, false, null, null);
}
