using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using ChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Rendering.ChannelFormat;

namespace DreamGenClone.Tests.RolePlay.Drama;

/// <summary>
/// Shared fixtures for the T-S2-37/38 verification, repair-loop, and extraction tests: one "Party"-shaped step with
/// explicit contracts, so every violation class can be produced by changing exactly one input.
/// </summary>
internal static class DramaVerifyFixtures
{
    internal static readonly ChannelFormat Format = new("public", "covert", "private");

    internal const string PublicText =
        "She leans in and holds his gaze across the table while the game goes on around them and nobody notices her "
        + "hand resting on the green felt.";

    internal const string CovertTouch = "her fingertips find his knee beneath the table";

    internal const string PrivateThought = "her pulse is loud in her ears";

    /// <summary>A render that satisfies the default contract of the verification fixtures.</summary>
    internal const string ValidRender =
        "<public>" + PublicText + "</public>\n"
        + "<covert id=\"touch\">" + CovertTouch + "</covert>\n"
        + "<private>" + PrivateThought + "</private>";

    internal static VerifierPolicy Policy(
        int maxRepairs = 2,
        VerifierAction format = VerifierAction.RejectStep,
        VerifierAction boundary = VerifierAction.RejectStep,
        VerifierAction leak = VerifierAction.RejectStep,
        VerifierAction perception = VerifierAction.RejectStep,
        VerifierAction commitment = VerifierAction.RejectStep,
        VerifierAction style = VerifierAction.AcceptWithDeviation,
        VerifierAction tempo = VerifierAction.AcceptWithDeviation,
        VerifierAction crossing = VerifierAction.RejectStep,
        VerifierAction disclosure = VerifierAction.RejectStep,
        VerifierAction presence = VerifierAction.RejectStep,
        int wordBandTolerancePercent = 0,
        bool absentNameCheck = true,
        bool covertLeakCheck = true)
    {
        var perClass = new SortedDictionary<string, VerifierAction>(StringComparer.Ordinal)
        {
            [nameof(VerificationClass.Crossing)] = crossing,
            [nameof(VerificationClass.Disclosure)] = disclosure,
            [nameof(VerificationClass.Perception)] = perception,
            [nameof(VerificationClass.Commitment)] = commitment,
            [nameof(VerificationClass.Presence)] = presence,
            [nameof(VerificationClass.Style)] = style,
            [nameof(VerificationClass.Tempo)] = tempo,
            [nameof(VerificationClass.Format)] = format,
            [nameof(VerificationClass.Leak)] = leak,
            [nameof(VerificationClass.Boundary)] = boundary,
        };

        return new VerifierPolicy(
            maxRepairs,
            perClass,
            new DeterministicVerifierSettings(wordBandTolerancePercent, absentNameCheck, covertLeakCheck));
    }

    internal static BeatContract Contract(
        string agentId,
        IReadOnlyList<string>? mustInclude = null,
        IReadOnlyList<string>? mustNot = null,
        string stopCondition = "end the moment once her hand rests on the felt",
        IReadOnlyList<string>? covertActionIds = null,
        IReadOnlyList<string>? noticedActionIds = null,
        IReadOnlyList<string>? boundaryRuleIds = null,
        int wordMin = 10,
        int wordMax = 80,
        string tempoId = "tempo.steady",
        int ceiling = 3)
        => new(
            agentId,
            mustInclude ?? [],
            mustNot ?? [],
            stopCondition,
            tempoId,
            ceiling,
            new WordRange(wordMin, wordMax),
            covertActionIds ?? [],
            noticedActionIds ?? [],
            boundaryRuleIds ?? []);

    internal static PositionPlan Position(
        string agentId,
        BeatContract contract,
        AgentControl control = AgentControl.Engine)
        => new(agentId, control, contract);

    internal static ResolvedCheck Check(
        string checkId = "kiss",
        OutcomeClass outcomeClass = OutcomeClass.Crossing,
        string subjectAgentId = "becky",
        string outcomeId = "cross")
        => new(checkId, outcomeClass, subjectAgentId, new PropensityTerms(0.5m, 1m, 0.5m), 0.25m, outcomeId);

    internal static StepPlan Plan(
        IReadOnlyList<PositionPlan>? positions = null,
        IReadOnlyList<ResolvedCheck>? checks = null,
        string stepId = "step-1",
        int stepIndex = 1,
        string storyletId = "storylet.kiss-1c")
        => new(
            stepId,
            stepIndex,
            300,
            315,
            storyletId,
            1,
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["wife"] = "becky",
                ["other"] = "dean",
                ["husband"] = "ken",
            },
            checks ?? [],
            positions ?? [],
            2,
            "tempo.steady",
            Array.Empty<RngDraw>());

    internal static IReadOnlyList<AgentPresence> Presence()
        =>
        [
            new AgentPresence("becky", "Becky", true),
            new AgentPresence("dean", "Dean", true),
            new AgentPresence("ken", "Ken", false),
        ];

    internal static BoundaryRuleEntry LexiconBoundary(string id, params string[] terms)
        => new(id, new BoundaryRule(new GlobalBoundaryScope(), BoundaryKind.Lexicon, null, null, terms));

    internal static FactTypeEntry FactType(
        string id,
        OutcomeClass? outcomeClass = OutcomeClass.Perception,
        FactCategory category = FactCategory.LoadBearing)
        => new(
            id,
            new FactType(
                category,
                outcomeClass,
                [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true)],
                [],
                [],
                false,
                "test extraction hint"));

    internal static ExtractedFact Fact(
        string agentId,
        string factTypeId,
        string? plannedCheckId = null,
        string channel = "Public",
        string provenance = FactProvenance.Prose)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = "becky",
            ["b"] = "dean",
        };

        return new ExtractedFact(
            agentId,
            factTypeId,
            provenance,
            channel,
            plannedCheckId,
            args,
            0.8m,
            "her hand resting on the green felt");
    }

    internal static VerificationViolation Violation(
        string agentId,
        VerificationClass verificationClass,
        string kind,
        string detail)
        => new(agentId, verificationClass, VerificationKinds.Evidence(kind, detail));

    internal static VerificationRecord Verified(params VerificationViolation[] violations)
        => VerificationRecord.From(1, violations);

    internal static string Words(int count)
        => string.Join(' ', Enumerable.Repeat("word", count));
}
