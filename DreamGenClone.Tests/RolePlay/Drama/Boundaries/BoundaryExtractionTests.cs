using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Tests.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Boundaries;

/// <summary>
/// BOUNDARY-PROSE (2026-11-22): the boundary rule's EXTRACTION half, plus the end-to-end proof that a Global rule reaches
/// the contract even when the scenario declares none (the measured session <c>196885ea</c> shape).
/// <para>
/// A prose claim that records the prohibited act is refused with <c>DRAMA-EXT-017 boundaryViolated</c> and journaled; it
/// is a claim about prose already written, so the step still commits and the plan's own facts still land. This is the
/// same survival rule as <c>DRAMA-VER-002</c>/<c>DRAMA-EXT-011</c>.
/// </para>
/// </summary>
public sealed class BoundaryExtractionTests
{
    private const string Clause = "any contact or kiss between two men; a man's mouth on another man's mouth or body";

    private static readonly string[] Lexicon =
    [
        "kiss", "kissed", "mouth on", "lips met",
    ];

    [Fact]
    public void TheGate_RejectsTheEvidenceSpanWithDramaExt017()
    {
        var fact = Fact("forbidden-touch", "He crosses the room and Ken kissed Dean, hard and unpracticed.", ("a", "ken"), ("b", "dean"));

        var result = BoundaryFactGate.Reject([fact], [SameSexRule()], Agents());

        var rejection = Assert.Single(result.Rejected);
        Assert.Empty(result.Kept);
        Assert.Equal("DRAMA-EXT-017", ProseDeviationCodes.BoundaryViolated);
        Assert.Contains("DRAMA-EXT-017 boundaryViolated", rejection.Reason, StringComparison.Ordinal);
        Assert.Contains("boundary.no-same-sex", rejection.Reason, StringComparison.Ordinal);
        Assert.Contains("kissed", rejection.Reason, StringComparison.Ordinal);
        Assert.Contains("Ken kissed Dean", rejection.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void TheGate_RejectsASameSexPairEvenWhenTheEvidenceDoesNotMatchTheLexicon()
    {
        // The prose is a permitted platonic touch (no lexicon term), but the CLAIM records a forbidden-touch between the
        // two men: the pair itself violates the rule, so the claim is refused.
        var fact = Fact("forbidden-touch", "Ken put a hand on Dean's shoulder and said nothing.", ("a", "ken"), ("b", "dean"));

        var result = BoundaryFactGate.Reject([fact], [SameSexRule()], Agents());

        var rejection = Assert.Single(result.Rejected);
        Assert.Contains("between two men", rejection.Reason, StringComparison.Ordinal);
        Assert.Contains("boundary.no-same-sex", rejection.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void TheGate_KeepsAHeterosexualContactFact()
    {
        var fact = Fact("forbidden-touch", "Dean put a hand on Becky's shoulder and said nothing.", ("a", "dean"), ("b", "becky"));

        var result = BoundaryFactGate.Reject([fact], [SameSexRule()], Agents());

        Assert.Empty(result.Rejected);
        Assert.Same(fact, Assert.Single(result.Kept));
    }

    [Fact]
    public void TheGate_KeepsAPerceptionFactThatOnlyMentionsTheTwoMen()
    {
        // A perception is not the act: it may still commit as the reader's record of what happened.
        var fact = Fact("noticed", "Ken's mouth was dry when he looked at Dean and said nothing.", ("a", "becky"), ("b", "ken"));

        var result = BoundaryFactGate.Reject([fact], [SameSexRule()], Agents());

        Assert.Empty(result.Rejected);
        Assert.Single(result.Kept);
    }

    [Fact]
    public async Task SameSexContactClaim_IsDroppedWithDramaExt017_AndThePlanFactsStillCommit()
    {
        const string extraction = """
            {"facts":[{"agentId":"becky","factTypeId":"forbidden-touch","plannedCheckId":null,
             "args":{"a":"ken","b":"dean"},"channel":"Public","confidence":0.8,
             "evidenceSpan":"Ken put a hand on Dean's shoulder and said nothing"}]}
            """;
        const string confirmed = """{"establishes": true, "reason": "the passage shows the touch"}""";

        // The beat's own effect writes a fact; the extractor's same-sex claim must not stop it committing.
        var storylet = DramaFixtures.MakeStorylet(
            "wife.tell",
            roles: [DramaFixtures.Role("wife"), DramaFixtures.Role("husband", renders: false, order: 1)],
            tags: ["agenda:disclose"],
            interest: "10",
            effects: ["fact('told', {a: husband, b: wife}, channel: 'Private')"]);

        await using var harness = await DramaStepHarness.CreateWithBoundariesAndFactTypesAsync(
            maxRepairs: 0,
            [storylet],
            [SameSexRule()],
            [DramaVerifyFixtures.FactType("forbidden-touch")],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            extraction,
            confirmed,
            DramaStepHarness.CloseText);

        // The claim is grounded in the reader-visible shared scene; the scene itself is a permitted platonic touch, so
        // the deterministic verifier does not refuse the step and the extraction gate is the surface under test.
        harness.Completion.UseScene("<public>Ken put a hand on Dean's shoulder and said nothing.</public>");

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);

        Assert.Equal(DramaStepStatus.Committed, result.Status);
        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));

        // The same-sex claim was refused at the gate, with the named code, and journaled as a discard.
        using (var verification = JsonDocument.Parse(step.VerificationJson!))
        {
            var discarded = verification.RootElement.GetProperty("extraction").GetProperty("discarded")
                .EnumerateArray()
                .ToList();
            var discard = Assert.Single(discarded);
            Assert.Equal("forbidden-touch", discard.GetProperty("factTypeId").GetString());
            var reason = discard.GetProperty("reason").GetString()!;
            Assert.Contains("DRAMA-EXT-017 boundaryViolated", reason, StringComparison.Ordinal);
            Assert.Contains("boundary.no-same-sex", reason, StringComparison.Ordinal);
        }

        // The plan's own fact landed; the refused claim did not.
        using (var facts = JsonDocument.Parse(step.FactsJson!))
        {
            var factTypes = facts.RootElement.EnumerateArray()
                .Select(fact => fact.GetProperty("factTypeId").GetString())
                .ToList();
            Assert.Contains("told", factTypes);
            Assert.DoesNotContain("forbidden-touch", factTypes);
        }

        // The rejection is a journaled PROSE DEVIATION, so the Director panel and the sweep see it.
        Assert.Contains(
            harness.Sink.Events,
            e => e.EventKind == "DramaProseDeviation"
                && e.MetadataJson.Contains("DRAMA-EXT-017", StringComparison.Ordinal));

        // And the step replays to the committed hash: a refused claim is not state.
        var replay = await harness.Replayer.ReplayToAsync(DramaStepHarness.SessionId, step.StepIndex);
        Assert.Equal(step.StateHashAfter, replay.StateHash);
    }

    [Fact]
    public async Task GlobalRule_ReachesTheContractEvenWhenTheScenarioDeclaresNoBoundaries()
    {
        var storylet = DramaFixtures.MakeStorylet("party.smalltalk", roles: [DramaFixtures.Role("wife")]);

        await using var harness = await DramaStepHarness.CreateWithUndeclaredBoundariesAsync(
            maxRepairs: 0,
            [storylet],
            [SameSexRule()],
            DramaStepHarness.RenderText,
            DramaStepHarness.VerifierPass,
            DramaStepHarness.ExtractionEmpty,
            DramaStepHarness.CloseText);

        var result = await harness.Orchestrator.PlayStepAsync(DramaStepHarness.SessionId);
        Assert.Equal(DramaStepStatus.Committed, result.Status);

        var step = Assert.Single(await harness.Db.Journal.LoadCommittedStepsAsync(DramaStepHarness.SessionId));
        var plan = JsonSerializer.Deserialize<StepPlan>(step.PlanJson!, DramaJson.Options);
        Assert.NotNull(plan);

        // The rule was NOT in the scenario's boundaryRuleIds (the measured 196885ea shape) and the plan still carries it:
        // a Global operator limit is not the scenario's to remove.
        var position = Assert.Single(plan!.Positions);
        Assert.Contains("boundary.no-same-sex", position.Contract.BoundaryRuleIds);
        Assert.Equal(new[] { Clause }, position.Contract.BoundaryClauses);
        // The clause is plan data, so a replay/journal reader sees the exact instruction the writer was given. (Assert on
        // the property name, not the whole sentence: the journal's JSON encoder escapes the apostrophe in "man's".)
        Assert.Contains("\"boundaryClauses\"", step.PlanJson!, StringComparison.Ordinal);
    }

    private static BoundaryRuleEntry SameSexRule()
        => DramaFixtures.Boundary(
            "boundary.no-same-sex",
            BoundaryKind.Tag,
            tags: ["same-sex"],
            lexicon: Lexicon,
            clause: Clause,
            sex: BoundaryRule.SameSex);

    private static IReadOnlyList<AgentRuntime> Agents()
        =>
        [
            DramaFixtures.Agent("becky", "wife", characterDefinitionId: "char.becky"),
            DramaFixtures.Agent("dean", "other", characterDefinitionId: "char.dean"),
            DramaFixtures.Agent("ken", "husband", characterDefinitionId: "char.ken"),
        ];

    private static ExtractedFact Fact(
        string factTypeId,
        string evidence,
        params (string Key, string Value)[] args)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in args)
        {
            values[key] = value;
        }

        return new ExtractedFact(
            "becky",
            factTypeId,
            FactProvenance.Prose,
            "Public",
            null,
            values,
            0.8m,
            evidence);
    }
}
