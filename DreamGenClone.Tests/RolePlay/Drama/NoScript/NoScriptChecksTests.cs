using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Headless;
using DreamGenClone.Domain.RolePlay.Drama.Social;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.Architecture;
using Xunit.Sdk;
using DirectorArcRecognizer = DreamGenClone.Domain.RolePlay.Drama.Director.ArcRecognizer;

namespace DreamGenClone.Tests.RolePlay.Drama.NoScript;

/// <summary>
/// B-170 T-S2-45 / A-44 and EXECUTION-PLAN section 3.1: the no-script checks NS-1..NS-8 over the in-memory Party pack.
/// The checks are deliberately split between static/source checks (which can only fail for content or a bad engine
/// type) and the headless simulator (which proves the dynamic behavior). Every failure names the check and classifies
/// the cause as <c>engine</c> or <c>content</c> so a failing gate immediately says where to look.
/// </summary>
public sealed class NoScriptChecksTests
{
    private static readonly PartyPack Pack = PartyPack.Build();

    private const string Engine = "engine";
    private const string Content = "content";

    [Fact]
    public void NS1_TheHeadIsTheJournaledStepIndex()
    {
        var report = HeadlessSimulator.Run(Config(seed: 13UL));

        var expected = Pack.InitialState.StepIndex + report.Steps.Count;
        Require(report.FinalStepIndex == expected, "NS-1", Engine,
            $"the final step index {report.FinalStepIndex} is not the genesis index plus the {report.Steps.Count} journaled step(s).");

        var previous = Pack.InitialState.StepIndex;
        foreach (var step in report.Steps)
        {
            Require(step.StepIndex == previous + 1, "NS-1", Engine,
                $"step index {step.StepIndex} does not follow the journaled head {previous}.");
            previous = step.StepIndex;
        }
    }

    [Fact]
    public void NS1_SelectionDoesNotChangeWithTheStepIndex()
    {
        var open = OpenStorylets();
        var first = StoryletSelector.TrySelect(Request(open, new SortedDictionary<string, Cooldown>(StringComparer.Ordinal), stepIndex: 1));
        var late = StoryletSelector.TrySelect(Request(open, new SortedDictionary<string, Cooldown>(StringComparer.Ordinal), stepIndex: 500));

        Require(Serialize(first) == Serialize(late), "NS-1", Engine,
            "the selected storylet or its eligibility report changed when only the step counter changed; a counter is acting as a cause.");
    }

    [Fact]
    public void NS1_StoryletCelNeverReadsAnArcOrACounterAndRecentOnlyInInterest()
    {
        foreach (var storylet in Pack.Storylets)
        {
            foreach (var field in CelFields(storylet.Payload))
            {
                var roots = new HashSet<string>(StringComparer.Ordinal);
                CollectRoots(field.Expression, roots);

                if (roots.Contains("arc"))
                {
                    Fail("NS-1", Content,
                        $"storylet '{storylet.Id}' field '{field.Name}' reads an arc(...) path; only arc recognizers and closings may.");
                }

                if (roots.Contains("step") || roots.Contains("turn") || roots.Contains("head") || roots.Contains("cursor"))
                {
                    Fail("NS-1", Content,
                        $"storylet '{storylet.Id}' field '{field.Name}' reads a step/turn/cursor path; the registry must not expose one.");
                }

                if (roots.Contains("recent") && !string.Equals(field.Name, "interest", StringComparison.Ordinal))
                {
                    Fail("NS-1", Content,
                        $"storylet '{storylet.Id}' reads recent.* in '{field.Name}'; only interest may read the recent-beat window.");
                }
            }
        }
    }

    // ------------------------------------------------------------------ NS-2

    [Fact]
    public void NS2_CooldownOnlySuppressesRepetition()
    {
        var open = OpenStorylets();
        var aim = Find(open, "becky.seek-attention");
        var other = Find(open, "dean.pursue");
        var candidates = new List<StoryletEntry> { aim, other };

        var without = StoryletSelector.TrySelect(Request(
            candidates,
            new SortedDictionary<string, Cooldown>(StringComparer.Ordinal),
            stepIndex: 2));

        var cooldowns = new SortedDictionary<string, Cooldown>(StringComparer.Ordinal)
        {
            [CooldownKeys.Storylet("becky.seek-attention")] = new Cooldown(null, 3),
        };
        var with = StoryletSelector.TrySelect(Request(candidates, cooldowns, stepIndex: 2));

        var aimWithout = Candidate(without, "becky.seek-attention");
        var aimWith = Candidate(with, "becky.seek-attention");
        var otherWithout = Candidate(without, "dean.pursue");
        var otherWith = Candidate(with, "dean.pursue");

        Require(aimWithout.Eligible, "NS-2", Engine, "the aim storylet was not eligible before the counter was set.");
        Require(!aimWith.Eligible, "NS-2", Engine, "an active cooldown did not suppress the storylet.");
        Require(aimWith.Failed.Contains("cooldown:" + CooldownKeys.Storylet("becky.seek-attention")), "NS-2", Engine,
            $"the cooldown failure was not reported; failed=[{string.Join(", ", aimWith.Failed)}].");

        Require(otherWithout.Eligible && otherWith.Eligible, "NS-2", Engine,
            "the counter changed another storylet's eligibility.");
        Require(otherWithout.Salience == otherWith.Salience
            && otherWithout.Interest == otherWith.Interest
            && otherWithout.IntentionStrength == otherWith.IntentionStrength
            && otherWithout.EnvelopeFit == otherWith.EnvelopeFit
            && otherWithout.TendencyBias == otherWith.TendencyBias, "NS-2", Engine,
            "the counter changed the salience terms of a storylet that was not on cooldown.");
        var chosen = with.Result;
        Require(chosen is not null && chosen.Storylet.Id == "dean.pursue", "NS-2", Engine,
            "with the only other candidate eligible, the selector did not choose it.");
    }

    [Fact]
    public void NS2_EveryStoryletHasAnInitiatorAndEveryNonWorldStoryletHasAnIntention()
    {
        foreach (var entry in Pack.Storylets)
        {
            var storylet = entry.Payload;
            var hasRole = storylet.Initiator.Role is not null;
            var isWorld = storylet.Initiator.World == true;
            Require(hasRole != isWorld, "NS-2", Content,
                $"storylet '{entry.Id}' must have exactly one initiator (a role or world: true).");

            if (isWorld)
            {
                continue;
            }

            Require(storylet.Intention is not null, "NS-2", Content,
                $"character-initiated storylet '{entry.Id}' has no intention.");
        }
    }

    // ------------------------------------------------------------------ NS-3

    [Fact]
    public void NS3_EveryCharacterStoryletHasAnAgendaAndEveryPrincipalHasTwo()
    {
        foreach (var entry in Pack.Storylets)
        {
            if (entry.Payload.Initiator.Role is null)
            {
                continue;
            }

            var agendas = AgendaTags(entry);
            Require(agendas.Count >= 1, "NS-3", Content,
                $"character-initiated storylet '{entry.Id}' has no 'agenda:*' tag.");
        }

        foreach (var role in Pack.Roles)
        {
            var agendas = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var entry in Pack.Storylets)
            {
                if (!string.Equals(entry.Payload.Initiator.Role, role.RoleId, StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (var agenda in AgendaTags(entry))
                {
                    if (!role.AgendaTags.Contains(agenda, StringComparer.Ordinal))
                    {
                        Fail("NS-3", Content,
                            $"storylet '{entry.Id}' uses agenda '{agenda}', which RoleDefinition '{role.RoleId}' does not declare.");
                    }

                    agendas.Add(agenda);
                }
            }

            Require(agendas.Count >= 2, "NS-3", Content,
                $"principal role '{role.RoleId}' can initiate only {agendas.Count} agenda(s); at least two are required.");

            var nonTransgression = 0;
            foreach (var agenda in agendas)
            {
                if (!role.TransgressionAgendaTags.Contains(agenda, StringComparer.Ordinal))
                {
                    nonTransgression++;
                }
            }

            Require(nonTransgression >= 1, "NS-3", Content,
                $"principal role '{role.RoleId}' has no agenda outside transgressionAgendaTags.");
        }
    }

    // ------------------------------------------------------------------ NS-4

    [Fact]
    public void NS4_ArcRecognitionIsStateOnlyAndNeverReadsAStepCounter()
    {
        var method = typeof(DirectorArcRecognizer).GetMethod("Recognize", BindingFlags.Public | BindingFlags.Static);
        Require(method is not null, "NS-4", Engine, "the arc recognizer has no public Recognize method.");
        var recognize = method!;
        foreach (var parameter in recognize.GetParameters())
        {
            var name = parameter.Name ?? string.Empty;
            Require(!name.Contains("step", StringComparison.OrdinalIgnoreCase)
                && !name.Contains("turn", StringComparison.OrdinalIgnoreCase)
                && !name.Contains("cursor", StringComparison.OrdinalIgnoreCase)
                && !name.Contains("index", StringComparison.OrdinalIgnoreCase), "NS-4", Engine,
                $"arc recognition receives a counter parameter '{name}'.");
        }

        var arc = new ArcInstance(
            "arc.affair:other=dean|wife=becky",
            "arc.affair",
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "becky", ["other"] = "dean" },
            1,
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["engaged"] = "fact-0", ["crossing"] = "fact-1" },
            "crossed");

        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = "becky",
            ["b"] = "dean",
            ["code"] = "2b",
        };
        var fact = new Fact("fact-1", "intimacy-step", args, "Engine", "Public", true, 0, 1, false, null, null);

        var arcs = new[] { arc };
        var early = Pack.InitialState with { StepIndex = 1, Facts = [fact] };
        var late = Pack.InitialState with { StepIndex = 500, Facts = [fact] };
        var explicitMilestones = new MilestoneUpdate[] { new("arc.affair", "engaged", "fact-0") };

        var earlyResult = DirectorArcRecognizer.Recognize(
            arcs,
            Pack.Recognizers,
            new List<AgentRuntime>(early.Agents.Values),
            early.Facts,
            View(early),
            explicitMilestones,
            timelineEnded: false);

        var lateResult = DirectorArcRecognizer.Recognize(
            arcs,
            Pack.Recognizers,
            new List<AgentRuntime>(late.Agents.Values),
            late.Facts,
            View(late),
            explicitMilestones,
            timelineEnded: false);

        Require(Serialize(earlyResult) == Serialize(lateResult), "NS-4", Engine,
            "arc recognition changed when only the step counter changed; recognition must be derived from facts and state alone.");
    }

    [Fact]
    public void NS4_EveryRecognizerHasTwoBasinsAndNoContractUsesArcDirection()
    {
        foreach (var entry in Pack.Recognizers)
        {
            Require(entry.Payload.Basins.Count >= 2, "NS-4", Content,
                $"recognizer '{entry.Id}' declares {entry.Payload.Basins.Count} basin(s); at least two are required.");
            Require(entry.Payload.UnnamedBasin is not null, "NS-4", Content,
                $"recognizer '{entry.Id}' has no unnamedBasin.");
        }

        string[] lexicon = ["build toward", "build towards", "escalate to", "by the end of the night", "next beat", "next stage"];
        foreach (var entry in Pack.Storylets)
        {
            var contract = entry.Payload.Contract;
            var clauses = new List<string>(contract.MustInclude);
            clauses.AddRange(contract.MustNot);
            clauses.Add(contract.StopCondition);
            foreach (var action in contract.CovertActions)
            {
                clauses.Add(action.Description);
            }

            foreach (var check in entry.Payload.Checks)
            {
                foreach (var outcome in check.Outcomes)
                {
                    clauses.AddRange(outcome.Contract.MustInclude);
                    clauses.AddRange(outcome.Contract.MustNot);
                }
            }

            foreach (var clause in clauses)
            {
                foreach (var term in lexicon)
                {
                    if (clause.Contains(term, StringComparison.OrdinalIgnoreCase))
                    {
                        Fail("NS-4", Content,
                            $"storylet '{entry.Id}' contract clause '{clause}' uses arc-direction language '{term}'.");
                    }
                }
            }
        }
    }

    // ------------------------------------------------------------------ NS-8

    [Fact]
    public void NS8_AStepNeverFabricatesAnAgent()
    {
        var report = HeadlessSimulator.Run(Config(seed: 99UL));
        var initial = new List<string>(Pack.InitialState.Agents.Keys);

        Require(report.AgentIds.SequenceEqual(initial, StringComparer.Ordinal), "NS-8", Engine,
            $"the run changed the cast from [{string.Join(", ", initial)}] to [{string.Join(", ", report.AgentIds)}].");

        Require(report.Steps.Count > 0 && report.Steps[0].StepIndex == Pack.InitialState.StepIndex + 1, "NS-8", Engine,
            "the first simulated step did not follow the genesis step 0.");
    }

    [Fact]
    public void NS8_ARunWithoutAGenesisCastFailsInsteadOfInventingOne()
    {
        var empty = Pack.InitialState with
        {
            Agents = new SortedDictionary<string, AgentRuntime>(StringComparer.Ordinal),
        };

        var ex = Assert.Throws<DramaConfigurationException>(
            () => HeadlessSimulator.Run(Config(seed: 1UL) with { InitialState = empty }));

        Assert.Equal("DRAMA-CFG-002", ex.Code);
        Assert.Contains("genesis", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ------------------------------------------------------------------ helpers

    internal static HeadlessRunConfig Config(ulong seed)
        => new(
            PartyPack.SessionId,
            PartyPack.ScenarioId,
            seed,
            12,
            Pack.InitialState,
            Pack.Storylets,
            Pack.Recognizers,
            Pack.FactTypes,
            Pack.BoundaryRules,
            Pack.Tendencies,
            Pack.Rungs,
            [],
            Pack.Timeframe,
            new SortedDictionary<string, TempoBounds>(StringComparer.Ordinal)
            {
                [PartyPack.TempoId] = Pack.Tempo,
            },
            PartyPack.TempoId,
            Pack.Settings,
            Pack.LocationPrivacy,
            PartyPack.LocationDefinitions(),
            Pack.Setup,
            PartyPack.TendencyInfluenceCap,
            Pack.AdvanceResponsePolicy,
            DreamGenClone.Tests.RolePlay.Drama.Director.EncounterPolicyResolverTests.Resolver(),
            ActSituations: ActSituationTable.From(DramaFixtures.ActSituations()
                .ToDictionary(row => row.Id, row => row.Payload, StringComparer.Ordinal)),
            DirectorPolicy: DramaFixtures.DirectorPolicy(),
            PlacementPolicy: DramaFixtures.PlacementPolicy(),
            FinishPolicy: DramaFixtures.FinishPolicy(),
            PostEncounterPolicy: DramaFixtures.PostEncounterPolicy(),
            PrivateTarget: DramaFixtures.PrivateTargetPolicy(),
            AwarenessPolicy: DramaFixtures.AwarenessPolicy(),
            HusbandResponsePolicy: DramaFixtures.HusbandResponsePolicy(),
            HusbandInterruptPolicy: DramaFixtures.HusbandInterruptPolicy());

    private static List<StoryletEntry> OpenStorylets()
        => Pack.Storylets.Where(entry => entry.Payload.ClosesBasins is null).ToList();

    private static StoryletEntry Find(IReadOnlyList<StoryletEntry> storylets, string id)
    {
        foreach (var entry in storylets)
        {
            if (string.Equals(entry.Id, id, StringComparison.Ordinal))
            {
                return entry;
            }
        }

        throw new XunitException($"Party pack has no storylet '{id}'.");
    }

    private static SelectionRequest Request(
        IReadOnlyList<StoryletEntry> candidates,
        IReadOnlyDictionary<string, Cooldown> cooldowns,
        int stepIndex)
    {
        var state = Pack.InitialState;
        var view = View(state);
        var agents = new List<AgentRuntime>(state.Agents.Values);
        var intentions = IntentionCalculator.Compute(agents, Pack.Storylets, view);
        var window = IntensityExecutor.PermittedWindow(Pack.Timeframe, state.Clock.Minute, Pack.Settings.Intensity);

        return new SelectionRequest(
            candidates,
            agents,
            intentions,
            view,
            cooldowns,
            Pack.BoundaryRules,
            Pack.Tendencies,
            Pack.Settings,
            PartyPack.TendencyInfluenceCap,
            window,
            PartyPack.ScenarioId,
            null,
            stepIndex,
            SessionSeed: 0xA11CEUL,
            SelectDrawIndex: 0,
            TiebreakDrawIndex: 0,
            Locations: PartyPack.LocationDefinitions(),
            AdvanceResponsePolicy: Pack.AdvanceResponsePolicy,
            RoutePolicy: Pack.RoutePolicy);
    }

    private static StateCelView View(DramaState state)
        => new(
            state,
            Pack.Settings,
            Pack.LocationPrivacy,
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)));

    private static EligibilityCandidate Candidate(SelectionOutcome outcome, string storyletId)
    {
        foreach (var candidate in outcome.Report.Candidates)
        {
            if (string.Equals(candidate.StoryletId, storyletId, StringComparison.Ordinal))
            {
                return candidate;
            }
        }

        throw new XunitException($"The eligibility report has no candidate '{storyletId}'.");
    }

    private static IReadOnlyList<string> AgendaTags(StoryletEntry entry)
    {
        var tags = new List<string>();
        foreach (var tag in entry.Payload.Tags)
        {
            if (tag.StartsWith("agenda:", StringComparison.Ordinal))
            {
                tags.Add(tag);
            }
        }

        tags.Sort(StringComparer.Ordinal);
        return tags;
    }

    private static List<(string Name, CelExpression Expression)> CelFields(Storylet storylet)
    {
        var fields = new List<(string Name, CelExpression Expression)>
        {
            ("preconditions", CelParser.Parse(storylet.Preconditions)),
            ("interest", CelParser.Parse(storylet.Interest)),
        };

        if (storylet.Intention is not null)
        {
            fields.Add(("intention.predicate", CelParser.Parse(storylet.Intention.Predicate)));
            fields.Add(("intention.strength", CelParser.Parse(storylet.Intention.Strength)));
        }

        foreach (var check in storylet.Checks)
        {
            fields.Add(($"checks.{check.Id}.propensity", CelParser.Parse(check.Propensity)));
            foreach (var outcome in check.Outcomes)
            {
                foreach (var effect in outcome.Effects)
                {
                    fields.Add(($"checks.{check.Id}.outcomes.{outcome.Id}.effects", CelParser.Parse(effect)));
                }
            }
        }

        foreach (var effect in storylet.Effects)
        {
            fields.Add(("effects", CelParser.Parse(effect)));
        }

        return fields;
    }

    private static void CollectRoots(CelExpression expression, HashSet<string> roots)
    {
        switch (expression)
        {
            case CelIdentifier identifier:
                roots.Add(identifier.Name);
                break;

            case CelCall call:
                CollectRoots(call.Target, roots);
                foreach (var argument in call.Arguments)
                {
                    CollectRoots(argument.Value, roots);
                }

                break;

            case CelMember member:
                CollectRoots(member.Target, roots);
                break;

            case CelUnary unary:
                CollectRoots(unary.Operand, roots);
                break;

            case CelBinary binary:
                CollectRoots(binary.Left, roots);
                CollectRoots(binary.Right, roots);
                break;

            case CelConditional conditional:
                CollectRoots(conditional.Condition, roots);
                CollectRoots(conditional.WhenTrue, roots);
                CollectRoots(conditional.WhenFalse, roots);
                break;

            case CelList list:
                foreach (var item in list.Items)
                {
                    CollectRoots(item, roots);
                }

                break;

            case CelObject obj:
                foreach (var field in obj.Fields)
                {
                    CollectRoots(field.Value, roots);
                }

                break;
        }
    }

    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value, DramaJson.Options);

    private static void Require(bool condition, string check, string classification, string cause)
    {
        if (!condition)
        {
            Fail(check, classification, cause);
        }
    }

    private static void Fail(string check, string classification, string cause)
        => throw new XunitException($"{check} FAILED [{classification}]: {cause}");
}
