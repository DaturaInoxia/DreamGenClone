using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Genesis;

namespace DreamGenClone.Tests.RolePlay.Drama.Genesis;

/// <summary>
/// GENESIS-TOLERANT (2026-11-22): a proposed backstory fact is OPTIONAL narrative seasoning. One item whose arguments fail
/// the DATA-MODEL 6.3 check is dropped with a named GEN-W03 warning and genesis continues; the rest of the proposal,
/// including a valid sibling fact, is kept. The blocking GEN-007 path stays for the draft itself: a genuinely out-of-range
/// agent dimension is still an error.
/// <para>
/// GENESIS-PROPOSABLE (2026-11-24): the proposal surface is filtered to the fact types flagged <c>genesisProposable</c>.
/// A KNOWN engine-bookkeeping type (the sweep's <c>lovers-before</c>) is dropped before argument validation with the
/// non-blocking <c>GEN-W04</c> warning, and the valid history sibling is still applied.
/// </para>
/// </summary>
public sealed class GenesisTolerantProposalTests
{
    /// <summary>A history type genesis may propose (it is flagged <c>genesisProposable</c> in the real pack).</summary>
    private const string ProposableHistory = "husband-neglect-felt";

    /// <summary>An engine-written type genesis must not propose (the operator's <c>lovers-before</c> hit).</summary>
    private const string EngineFact = "lovers-before";

    [Fact]
    public void Apply_OneInvalidProposedFact_IsDroppedWithAWarningAndTheRestIsAccepted()
    {
        var input = InputWithHistoryAndEngineFacts();
        var draft = GenesisDraftBuilder.Build(input);
        var proposal = new GenesisProposal(
            [],
            [
                // The sweep's malformation, on a PROPOSABLE history type: the model invented `hidden` as a boolean. It must
                // not fail the whole genesis.
                new GenesisProposalBackstory(
                    ProposableHistory,
                    Args(("a", GenesisTestData.Becky), ("b", GenesisTestData.Dean), ("hidden", true)),
                    "The neglect was hidden."),
                // A valid sibling: the same proposable type with the arguments the data model declares.
                new GenesisProposalBackstory(
                    ProposableHistory,
                    Args(("a", GenesisTestData.Becky), ("b", GenesisTestData.Dean)),
                    "The marriage had been neglected."),
            ],
            [],
            new GenesisProposalArrangement("none", "The couple arrives with no arrangement."),
            "A quiet evening at the party.");

        var assembled = GenesisSeedAssembler.Apply(input, draft, proposal, ["call-1"]);

        // The malformed fact is absent; the valid sibling is present. The seed is otherwise valid and accepted.
        Assert.Equal(draft.Seed.Backstory.Count + 1, assembled.Backstory.Count);
        Assert.DoesNotContain(
            assembled.Backstory,
            fact => fact.FactTypeId == ProposableHistory && fact.Args.ContainsKey("hidden"));
        var kept = Assert.Single(assembled.Backstory, fact => fact.FactTypeId == ProposableHistory);
        Assert.Equal(GenesisTestData.Becky, kept.Args["a"]);
        Assert.Equal(GenesisTestData.Dean, kept.Args["b"]);

        var warning = Assert.Single(assembled.Diagnostics, diagnostic => diagnostic.Code == "GEN-W03");
        Assert.Equal("Warning", warning.Severity);
        Assert.False(warning.BlocksStart);
        Assert.Equal("backstory", warning.Field);
        Assert.Contains(ProposableHistory, warning.Message, StringComparison.Ordinal);
        Assert.Contains("hidden", warning.Message, StringComparison.Ordinal);
        Assert.Contains("boolean (true)", warning.Message, StringComparison.Ordinal);
        Assert.Contains("dropped", warning.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(assembled.Diagnostics, diagnostic => diagnostic.BlocksStart);

        // The warning is carried on the seed, so it is what the review screen and the DramaGenesisCompleted journal
        // event report; the malformed fact is not in step 0's committed facts either.
        var facts = GenesisStateBuilder.BuildFacts(assembled);
        Assert.DoesNotContain(facts, fact => fact.FactTypeId == ProposableHistory && fact.Args.ContainsKey("hidden"));
        Assert.Contains(facts, fact => fact.FactTypeId == ProposableHistory);
    }

    [Fact]
    public void Apply_AKnownEngineType_IsDroppedWithGenW04_BeforeValidation_AndTheHistorySiblingIsKept()
    {
        // LEVEL PROOF (GENESIS-PROPOSABLE): lovers-before is a catalog type (so it is not a typo violation) but it is NOT
        // genesis-proposable. It is filtered out with a non-blocking warning; the proposal's valid history fact is applied.
        var input = InputWithHistoryAndEngineFacts();
        var draft = GenesisDraftBuilder.Build(input);
        var proposal = new GenesisProposal(
            [],
            [
                new GenesisProposalBackstory(
                    EngineFact,
                    Args(("a", GenesisTestData.Becky), ("b", GenesisTestData.Dean), ("hidden", true)),
                    "They were lovers before tonight."),
                new GenesisProposalBackstory(
                    ProposableHistory,
                    Args(("a", GenesisTestData.Becky), ("b", GenesisTestData.Dean)),
                    "The marriage had been neglected."),
            ],
            [],
            new GenesisProposalArrangement("none", "The couple arrives with no arrangement."),
            "A quiet evening at the party.");

        var assembled = GenesisSeedAssembler.Apply(input, draft, proposal, ["call-1"]);

        // The engine fact never reaches the seed or step 0's facts; the valid history sibling does.
        Assert.DoesNotContain(assembled.Backstory, fact => fact.FactTypeId == EngineFact);
        Assert.Contains(assembled.Backstory, fact => fact.FactTypeId == ProposableHistory);
        var facts = GenesisStateBuilder.BuildFacts(assembled);
        Assert.DoesNotContain(facts, fact => fact.FactTypeId == EngineFact);
        Assert.Contains(facts, fact => fact.FactTypeId == ProposableHistory);

        // GEN-W04 names the type and the reason, is non-blocking, and is NOT a GEN-W03 (the item is rejected before the
        // argument validation, so the invented `hidden` boolean is never what reports it).
        var warning = Assert.Single(assembled.Diagnostics, diagnostic => diagnostic.Code == "GEN-W04");
        Assert.Equal("Warning", warning.Severity);
        Assert.False(warning.BlocksStart);
        Assert.Equal("backstory", warning.Field);
        Assert.Contains(EngineFact, warning.Message, StringComparison.Ordinal);
        Assert.Contains("not genesis-proposable", warning.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(assembled.Diagnostics, diagnostic => diagnostic.Code == "GEN-W03");
        Assert.DoesNotContain(assembled.Diagnostics, diagnostic => diagnostic.BlocksStart);
    }

    [Fact]
    public void Apply_AGenuinelyOutOfRangeAgentDimension_StillFailsGen007()
    {
        var input = InputWithHistoryAndEngineFacts();
        var draft = GenesisDraftBuilder.Build(input);
        var proposal = new GenesisProposal(
            [],
            [],
            [],
            new GenesisProposalArrangement("none", "The couple arrives with no arrangement."),
            "A quiet evening at the party.");
        var assembled = GenesisSeedAssembler.Apply(input, draft, proposal, []);

        var agents = assembled.Agents.ToList();
        for (var i = 0; i < agents.Count; i++)
        {
            if (!string.Equals(agents[i].AgentId, GenesisTestData.Becky, StringComparison.Ordinal))
            {
                continue;
            }

            var dimensions = new SortedDictionary<string, decimal>(agents[i].Dimensions, StringComparer.Ordinal)
            {
                ["disposition.warmth"] = 150m,
            };
            agents[i] = agents[i] with { Dimensions = dimensions };
        }

        var bad = assembled with { Agents = agents };
        var exception = Assert.Throws<DramaConfigurationException>(
            () => GenesisValidator.Validate(input, bad, allowOpenPairs: false));

        Assert.Equal("GEN-007", exception.Code);
        Assert.Contains("disposition.warmth", exception.Message, StringComparison.Ordinal);
    }

    private static GenesisInput InputWithHistoryAndEngineFacts()
    {
        var factTypes = new SortedDictionary<string, FactType>(StringComparer.Ordinal)
        {
            [ProposableHistory] = new FactType(
                FactCategory.LoadBearing,
                FactObservability.Interpretive,
                OutcomeClass.Perception,
                [
                    new FactArg("a", FactArgType.Agent, true),
                    new FactArg("b", FactArgType.Agent, true),
                ],
                Effects: [],
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint: "The husband neglects the wife and she registers it.",
                GenesisProposable: true),
            [EngineFact] = new FactType(
                FactCategory.Texture,
                FactObservability.Observable,
                OutcomeClass.Crossing,
                [
                    new FactArg("a", FactArgType.Agent, true),
                    new FactArg("b", FactArgType.Agent, true),
                ],
                Effects: [],
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint: "Never extracted. The engine writes one lovers-before per dyad."),
        };

        return GenesisTestData.Input() with { FactTypes = factTypes };
    }

    private static SortedDictionary<string, object> Args(params (string Key, object Value)[] pairs)
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var (key, value) in pairs)
        {
            result[key] = value;
        }

        return result;
    }
}
