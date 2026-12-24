using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using StoryletEntry = DreamGenClone.Domain.RolePlay.Drama.Catalog.StoryletEntry;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// D-527 Phase 5 Slice 5A (Handoff 06 §2, I-527-F): participant-identity and claim-gate tests for
/// <see cref="ExtractionClaimGate"/> as Pass 1 of <see cref="StateCommitter"/>. Covers prose engine-authored encounter
/// fact refusal (<c>DRAMA-EXT-001</c>), role-placeholder refusal (<c>DRAMA-EXT-002</c>), self-duplicate multi-agent
/// refusal (<c>DRAMA-EXT-003</c>, session <c>020dc906</c> step 19), and step survival alongside valid claims.
/// </summary>
public sealed class ExtractionClaimGateTests
{
    [Theory]
    [InlineData("scene-open")]
    [InlineData("scene-close")]
    [InlineData("encounter-frame")]
    [InlineData("encounter-joined")]
    [InlineData("encounter-left")]
    [InlineData("group-scene")]
    public void ProseExtraction_CannotMintEngineAuthoredEncounterFacts_RejectedWithExt001AndStepSurvives(string factTypeId)
    {
        var proseFact = ProseFact("f-ext-1", factTypeId, ("a", "becky"), ("b", "dean"));

        var result = Commit([proseFact]);

        var rejection = Assert.Single(result.FactRejections);
        Assert.Equal(ExtractionClaimGate.EngineAuthoredFactCode, rejection.Code);
        Assert.Equal("DRAMA-EXT-001", rejection.Code);
        Assert.Equal("f-ext-1", rejection.FactId);
        Assert.Equal(factTypeId, rejection.FactTypeId);
        Assert.DoesNotContain(result.NewFacts, fact => fact.FactId == "f-ext-1");
        Assert.DoesNotContain(result.State.Facts, fact => fact.FactId == "f-ext-1");
        Assert.Contains(result.Steps, step => step.Stage == "extract-rejected" && step.Detail == "DRAMA-EXT-001");
        // Step commits cleanly despite rejected claim.
        Assert.Equal(55m, result.State.Agents["becky"].Dims["need.attention"]);
    }

    [Fact]
    public void OperatorProvenance_CannotMintEncounterJoined_RejectedWithExt001()
    {
        var operatorFact = ProseFact("f-op-1", "encounter-joined", ("a", "becky"), ("b", "dean"))
            with { Provenance = FactProvenance.Operator };

        var result = Commit([operatorFact]);

        var rejection = Assert.Single(result.FactRejections);
        Assert.Equal("DRAMA-EXT-001", rejection.Code);
        Assert.DoesNotContain(result.NewFacts, fact => fact.FactId == "f-op-1");
    }

    [Theory]
    [InlineData("wife")]
    [InlineData("husband")]
    [InlineData("other")]
    [InlineData("other2")]
    [InlineData("other3")]
    [InlineData("background")]
    [InlineData("guest")]
    [InlineData("WIFE")]
    [InlineData("Other2")]
    public void ProseExtraction_RolePlaceholderAgentArg_RejectedWithExt002AndStepSurvives(string placeholder)
    {
        // Reproduces session 4f1b1890 step 17 shape: prose group-act with role placeholder "other2".
        var fact = ProseFact(
            "f-placeholder",
            "group-act",
            ("a", "becky"),
            ("b", "dean"),
            ("c", placeholder),
            ("what", "between both men"));

        var result = Commit([fact]);

        var rejection = Assert.Single(result.FactRejections);
        Assert.Equal(ExtractionClaimGate.RolePlaceholderCode, rejection.Code);
        Assert.Equal("DRAMA-EXT-002", rejection.Code);
        Assert.Equal("c", rejection.Argument);
        Assert.Equal(placeholder, rejection.Value);
        Assert.Contains("role placeholder", rejection.Reason, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(result.NewFacts, candidate => candidate.FactId == "f-placeholder");
        Assert.Contains(result.Steps, step => step.Stage == "extract-rejected" && step.Detail == "DRAMA-EXT-002");
        Assert.Equal(55m, result.State.Agents["becky"].Dims["need.attention"]);
    }

    [Fact]
    public void ProseExtraction_ExplicitCastAgentNamedOther2_IsNotRejectedAsPlaceholder()
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", DramaRoles.Wife),
                DramaFixtures.Agent("dean", DramaRoles.Other),
                DramaFixtures.Agent("other2", "other2"),
                DramaFixtures.Agent("ken", DramaRoles.Husband, control: AgentControl.Operator),
            ]);
        var fact = ProseFact(
            "f-legacy-cast",
            "group-act",
            ("a", "becky"),
            ("b", "dean"),
            ("c", "other2"),
            ("what", "between both men"));

        var result = Commit([fact], state: state);

        Assert.Empty(result.FactRejections);
        Assert.Contains(result.NewFacts, candidate => candidate.FactId == "f-legacy-cast");
    }

    [Fact]
    public void Session020dc906Step19_SelfDuplicatedGroupAct_RejectedWithExt003AndStepSurvives()
    {
        // Live journal defect (session 020dc906 step 19): group-act {a: becky, b: dean, c: becky}.
        var duplicate = ProseFact(
            "f-dup-group",
            "group-act",
            ("a", "becky"),
            ("b", "dean"),
            ("c", "becky"),
            ("what", "both men at once"));

        var result = Commit([duplicate]);

        var rejection = Assert.Single(result.FactRejections);
        Assert.Equal(ExtractionClaimGate.DuplicateParticipantCode, rejection.Code);
        Assert.Equal("DRAMA-EXT-003", rejection.Code);
        Assert.Equal("f-dup-group", rejection.FactId);
        Assert.Equal("group-act", rejection.FactTypeId);
        Assert.Equal("c", rejection.Argument);
        Assert.Equal("becky", rejection.Value);
        Assert.DoesNotContain(result.NewFacts, candidate => candidate.FactId == "f-dup-group");
        Assert.DoesNotContain(result.State.Facts, candidate => candidate.FactId == "f-dup-group");
        Assert.Contains(result.Steps, step => step.Stage == "extract-rejected" && step.Detail == "DRAMA-EXT-003");
        Assert.Equal(55m, result.State.Agents["becky"].Dims["need.attention"]);
    }

    [Theory]
    [InlineData("group-act")]
    [InlineData("intimacy-step")]
    [InlineData("finish")]
    [InlineData("crossed")]
    [InlineData("kissed")]
    [InlineData("desire-spoken")]
    [InlineData("asked")]
    public void ProseExtraction_MultiAgentFactsWithDuplicateAgent_RejectedWithExt003(string factTypeId)
    {
        var fact = string.Equals(factTypeId, "group-act", StringComparison.Ordinal)
            ? ProseFact("f-dup", factTypeId, ("a", "becky"), ("b", "dean"), ("c", "dean"), ("what", "shared"))
            : ProseFact("f-dup", factTypeId, ("a", "becky"), ("b", "becky"));

        var result = Commit([fact]);

        var rejection = Assert.Single(result.FactRejections);
        Assert.Equal("DRAMA-EXT-003", rejection.Code);
        Assert.Equal(factTypeId, rejection.FactTypeId);
        Assert.DoesNotContain(result.NewFacts, candidate => candidate.FactId == "f-dup");
    }

    [Fact]
    public void ValidDistinctConcreteAgents_PassAndMixedStepCommitsValidClaimWhileRejectingBadClaim()
    {
        var state = DramaFixtures.State(
            agents:
            [
                DramaFixtures.Agent("becky", DramaRoles.Wife),
                DramaFixtures.Agent("dean", DramaRoles.Other),
                DramaFixtures.Agent("sam", "other2"),
                DramaFixtures.Agent("ken", DramaRoles.Husband, control: AgentControl.Operator),
            ]);
        var validGroup = ProseFact(
            "f-valid-group",
            "group-act",
            ("a", "becky"),
            ("b", "dean"),
            ("c", "sam"),
            ("what", "between Dean and Sam"));
        var badDuplicate = ProseFact(
            "f-bad-dup",
            "asked",
            ("a", "ken"),
            ("b", "ken"));
        var badLifecycle = ProseFact(
            "f-bad-open",
            "scene-open",
            ("a", "becky"),
            ("b", "dean"));

        var result = Commit([validGroup, badDuplicate, badLifecycle], state: state);

        Assert.Equal(2, result.FactRejections.Count);
        Assert.Contains(result.FactRejections, r => r.FactId == "f-bad-dup" && r.Code == "DRAMA-EXT-003");
        Assert.Contains(result.FactRejections, r => r.FactId == "f-bad-open" && r.Code == "DRAMA-EXT-001");
        Assert.Contains(result.NewFacts, f => f.FactId == "f-valid-group");
        Assert.DoesNotContain(result.NewFacts, f => f.FactId is "f-bad-dup" or "f-bad-open");
        Assert.Equal(55m, result.State.Agents["becky"].Dims["need.attention"]);
    }

    private static CommitResult Commit(IReadOnlyList<Fact> proseFacts, DramaState? state = null)
    {
        var storylet = DramaFixtures.MakeStorylet(
            "social.chat",
            tags: ["content:social"],
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("other", order: 1)],
            effects: ["add(agent(wife).need.attention, 5)"],
            checks: []);

        return StateCommitter.Commit(
            new CommitInput(
                state ?? DramaFixtures.State(),
                DramaFixtures.Plan("social.chat", checks: []),
                storylet,
                AllFactTypes(),
                [],
                [storylet],
                [],
                DramaFixtures.Timeframe(),
                DramaFixtures.Settings(),
                new SortedDictionary<string, decimal>(StringComparer.Ordinal)
                {
                    [DramaFixtures.LivingRoom] = 30m,
                    [DramaFixtures.Garden] = 80m,
                },
                DramaFixtures.LocationMap(),
                new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
                DramaFixtures.LivingRoom,
                DramaFixtures.FactIds()),
            proseFacts);
    }

    private static Fact ProseFact(string factId, string factTypeId, params (string Key, object Value)[] args)
        => DramaFixtures.MakeFact(factId, factTypeId, 1200, args) with { Provenance = FactProvenance.Prose };

    private static IReadOnlyList<FactTypeEntry> AllFactTypes()
        =>
        [
            new FactTypeEntry(
                "group-act",
                new FactType(
                    FactCategory.LoadBearing,
                    FactObservability.Observable,
                    OutcomeClass.Crossing,
                    [
                        new FactArg("a", FactArgType.Agent, true),
                        new FactArg("b", FactArgType.Agent, true),
                        new FactArg("c", FactArgType.Agent, true),
                        new FactArg("what", FactArgType.Text, true),
                    ],
                    [],
                    [],
                    false,
                    "group act")),
            DramaFixtures.MakeFactType("intimacy-step"),
            DramaFixtures.MakeFactType("finish"),
            DramaFixtures.MakeFactType("crossed"),
            DramaFixtures.MakeFactType("kissed"),
            DramaFixtures.MakeFactType("desire-spoken"),
            DramaFixtures.MakeFactType("asked"),
        ];
}
