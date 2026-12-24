using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Extraction;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Web.Application.RolePlay.Drama.Prompts;
using ChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Rendering.ChannelFormat;
using SettingsChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ChannelFormat;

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
        VerifierAction continuity = VerifierAction.RejectStep,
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
            // D-313 (2026-12-10): the location drift is Continuity (RejectStep); the fixture missed the class, so a
            // location drift in a fixture beat crashed the repair loop with DRAMA-CFG-002.
            [nameof(VerificationClass.Continuity)] = continuity,
            [nameof(VerificationClass.Style)] = style,
            [nameof(VerificationClass.Tempo)] = tempo,
            [nameof(VerificationClass.Format)] = format,
            [nameof(VerificationClass.Leak)] = leak,
            [nameof(VerificationClass.Boundary)] = boundary,
            [nameof(VerificationClass.WardrobeContinuity)] = leak,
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
        int ceiling = 3,
        IReadOnlyList<ContractOutcome>? resolvedOutcomes = null,
        WordRange? privateWordTarget = null,
        WordRange? privateSentenceTarget = null)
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
            boundaryRuleIds ?? [],
            resolvedOutcomes,
            PrivateWordTarget: privateWordTarget ?? DramaFixtures.PrivateTargetPolicy().WordRange(),
            PrivateSentenceTarget: privateSentenceTarget ?? DramaFixtures.PrivateTargetPolicy().SentenceRange());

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
            DramaFixtures.LivingRoom,
            Array.Empty<string>(),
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
        FactCategory category = FactCategory.LoadBearing,
        FactObservability observability = FactObservability.Observable)
        => new(
            id,
            new FactType(
                category,
                observability,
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
        string provenance = FactProvenance.Prose,
        IReadOnlyDictionary<string, object>? args = null,
        string evidence = "her hand resting on the green felt")
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            ["a"] = "becky",
            ["b"] = "dean",
        };

        if (args is not null)
        {
            values.Clear();
            foreach (var pair in args)
            {
                values[pair.Key] = pair.Value;
            }
        }

        return new ExtractedFact(
            agentId,
            factTypeId,
            provenance,
            channel,
            plannedCheckId,
            values,
            0.8m,
            evidence);
    }

    /// <summary>A position whose contract carries the resolved branch decision (<see cref="ContractOutcome.Lands"/>).</summary>
    internal static PositionPlan PositionWithOutcome(
        string agentId,
        string checkId,
        OutcomeClass outcomeClass,
        string outcomeId,
        string? alternativeOutcomeId,
        bool lands,
        IReadOnlyList<string>? mustNot = null)
        => Position(
            agentId,
            Contract(
                agentId,
                mustNot: mustNot,
                resolvedOutcomes:
                [
                    new ContractOutcome(checkId, outcomeClass, outcomeId, alternativeOutcomeId, lands),
                ]));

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

    /// <summary>
    /// The ONE shared scene prompt a repair pass renders before its position renders (ARCHITECTURE-V2 12.1a). The
    /// repair-loop tests script position renders, so the scene is built from the same fixtures and answered by the test
    /// double without consuming a position answer.
    /// </summary>
    internal static ScenePrompt Scene()
        => DramaScenePromptBuilder.Build(new ScenePromptRequest(
            Contract("becky"),
            DramaFixtures.Setup(),
            DramaFixtures.LivingRoom,
            [new PresentAgent("becky", "Becky", "wife")],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["becky"] = "warm, guarded, dry" },
            Engine(),
            new WritingStyle(["keep the prose tactile"], "third", "past", ["purple prose"]),
            Rung(),
            null,
            DramaFixtures.Timeframe(),
            300));

    private static EngineSettings Engine()
        => new(
            1,
            10,
            3,
            0.5m,
            0.1m,
            2,
            new SectionBudgets(8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 8000, 4000),
            new SettingsChannelFormat("public", "covert", "private"),
            [new ModelSeed("DramaRender", 0.7m, 0.9m, 2048, "none")],
            new AutoPlay(10),
            new SessionDefaults(0.5m, 1m, 1, 5, GenesisMode.Review),
            Commitments: CommitmentFixtures.Settings,
            ExposureRisk: DramaFixtures.ExposureRisk(),
            AdvanceResponse: DramaFixtures.AdvanceResponsePolicy(),
            Finish: DramaFixtures.FinishPolicy(),
            Encounter: DramaFixtures.EncounterConfiguration(),
            Director: DramaFixtures.DirectorPolicy(),
            ClaimModes: DramaFixtures.ClaimModePolicy(),
            DisplayRisk: DramaFixtures.DisplayRiskPolicy(),
            Placement: DramaFixtures.PlacementPolicy(),
            PostEncounter: DramaFixtures.PostEncounterPolicy(),
            PrivateTarget: DramaFixtures.PrivateTargetPolicy());

    private static IntensityRung Rung()
        => new(
            3,
            "heated",
            new IntensityDirectives("the room narrows", "short sentences", "breathy", "urgent", "hands", "high"),
            ["stay in the moment"],
            ["melodrama"],
            "Climax");
}
