using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Verification;

namespace DreamGenClone.Tests.RolePlay.Drama.Journal;

/// <summary>
/// A4 (2026-11-26, night <c>9f025383</c>): beat 18's engine clause asks the page to say whether the display landed, the prose said
/// "and he looked", and the model failed the clause anyway. An engine clause is an instruction the engine wrote, so the engine
/// confirms it; an authored clause is a judgement, so the model keeps it.
/// </summary>
public sealed class EngineClauseCorroborationTests
{
    private const string LandedClause =
        "State whether it landed: if the person it is aimed at does not look, was turned away, or was not there to see it, the page says so plainly and does NOT say he saw it.";

    [Fact]
    public void AMissedEngineClause_OnProseThatSatisfiesIt_IsOverruled()
    {
        var plan = Plan(LandedClause);

        var corroborated = EngineClauseCorroboration.Corroborated(
            Missing(LandedClause),
            plan,
            "Dean was two feet away with his plate still in his hand, and he looked.");

        Assert.False(corroborated);
    }

    [Fact]
    public void AMissedEngineClause_OnProseThatDoesNotAddressIt_Stands()
    {
        var plan = Plan(LandedClause);

        var corroborated = EngineClauseCorroboration.Corroborated(
            Missing(LandedClause),
            plan,
            "She poured another drink and laughed at something on the deck.");

        Assert.True(corroborated);
    }

    [Fact]
    public void AMissedAuthoredClause_IsNeverOverruledByTheEngine()
    {
        // The model is the only reader that can judge an interpretive clause; its verdict stands.
        var plan = Plan("Hands on bare skin, and the map he makes of it");

        var corroborated = EngineClauseCorroboration.Corroborated(
            Missing("Hands on bare skin, and the map he makes of it"),
            plan,
            "Dean's thumb moved once against the bare skin above Becky's neckline.");

        Assert.True(corroborated);
    }

    [Fact]
    public void AnOrdinaryViolation_IsNotTouched()
    {
        var plan = Plan(LandedClause);
        var violation = new VerificationViolation(
            "becky",
            VerificationClass.Presence,
            "ladderRungOutrun: the prose landed rung 2a");

        Assert.True(EngineClauseCorroboration.Corroborated(violation, plan, "prose"));
    }

    [Fact]
    public void AnUncorroboratedEngineClause_DiagnosticNamesTheMatchedClause()
    {
        var plan = Plan(LandedClause);
        var violation = Missing(LandedClause);
        const string text = "He looked.";

        Assert.False(EngineClauseCorroboration.Corroborated(violation, plan, text));
        var evidence = EngineClauseCorroboration.UncorroboratedEvidence(violation, plan, text);

        Assert.Contains(LandedClause, evidence, StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnmatchedEngineClauseDiagnostic_FailsInsteadOfNamingAnUnrelatedClause()
    {
        var plan = Plan(LandedClause);
        var violation = Missing("Some different clause");

        var exception = Assert.Throws<DramaConfigurationException>(
            () => EngineClauseCorroboration.UncorroboratedEvidence(violation, plan, "He looked."));

        Assert.Equal("DRAMA-CFG-003", exception.Code);
        Assert.Contains(plan.StepId, exception.Message, StringComparison.Ordinal);
    }

    private static VerificationViolation Missing(string clause)
        => new("becky", VerificationClass.Style, $"mustIncludeMissing: missed clause: {clause} - the prose instead: something else");

    private static StepPlan Plan(string clause)
        => new(
            "step-1",
            1,
            240,
            300,
            "om.claim",
            1,
            DramaFixtures.LivingRoom,
            [],
            new SortedDictionary<string, string>(StringComparer.Ordinal) { ["wife"] = "becky", ["other"] = "dean" },
            [],
            [
                new PositionPlan(
                    "becky",
                    AgentControl.Engine,
                    new BeatContract(
                        "becky",
                        [clause],
                        [],
                        "nothing",
                        "tempo.steady",
                        2,
                        new WordRange(120, 240),
                        [],
                        [],
                        [],
                        [],
                        null,
                        null,
                        null)),
            ],
            2,
            "tempo.steady",
            []);
}
