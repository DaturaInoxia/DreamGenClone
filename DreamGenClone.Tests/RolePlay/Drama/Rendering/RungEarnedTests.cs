using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.Verification;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Rendering;

/// <summary>
/// D-122 change 4's rung, split from the frame (2026-11-29, operator session
/// <c>8df71e24-d0af-4d33-a698-ed8bd1361054</c>).
/// <para>
/// The session's step 3 selected <c>act.touch.clothed</c> and staged it; its only violation was on
/// <c>agentId: "scene"</c> —
/// <c>mustIncludeMissing: "Becky leaves where this beat started and goes to The Den … show the leaving, the walk…"</c>.
/// The rung was withheld, so no <c>intimacy-step</c>, no scene, no act the reader could see. A frame clause is not a
/// statement that the act did not happen, and this pins the split.
/// </para>
/// </summary>
public sealed class RungEarnedTests
{
    private const string Scene = DeterministicVerifier.SceneAgentId;
    private const string Becky = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";

    /// <summary>A Commitment miss on the SCENE does not withhold the rung: the act was staged.</summary>
    [Fact]
    public void ASceneClauseMiss_StillEarnsTheRung()
    {
        var attempts = new[]
        {
            new VerificationRecord(
                1,
                Pass: false,
                [
                    new VerificationViolation(
                        Scene,
                        VerificationClass.Commitment,
                        "mustIncludeMissing: missed clause: Becky leaves where this beat started and goes to The Den"),
                ]),
        };

        Assert.True(RungEarned.ActStaged(attempts[^1].Violations));
        Assert.True(RungEarned.Of(proseVerified: false, attempts));
    }

    /// <summary>A Commitment miss on a POSITION's own clause withholds it: the act itself may not be on the page.</summary>
    [Fact]
    public void APositionClauseMiss_WithholdsTheRung()
    {
        var attempts = new[]
        {
            new VerificationRecord(
                1,
                Pass: false,
                [
                    new VerificationViolation(
                        Becky,
                        VerificationClass.Commitment,
                        "mustIncludeMissing: missed clause: The act: his hand on her waist."),
                ]),
        };

        Assert.False(RungEarned.ActStaged(attempts[^1].Violations));
        Assert.False(RungEarned.Of(proseVerified: false, attempts));
    }

    /// <summary>D-140: an overrun or a crossing finding is not a failure to stage the act.</summary>
    [Fact]
    public void AnOverrunOrCrossingFinding_StillEarnsTheRung()
    {
        var attempts = new[]
        {
            new VerificationRecord(
                1,
                Pass: false,
                [
                    new VerificationViolation(Becky, VerificationClass.Crossing, "ladderRungOutrun: the prose landed 2a"),
                    new VerificationViolation(Scene, VerificationClass.Tempo, "stopOverrun: the beat ran past its stop"),
                ]),
        };

        Assert.True(RungEarned.ActStaged(attempts[^1].Violations));
        Assert.True(RungEarned.Of(proseVerified: false, attempts));
    }

    /// <summary>Verified still wins, and no attempts means no rung (D-122 change 4).</summary>
    [Fact]
    public void Verified_Earns_AndNoAttempts_DoesNot()
    {
        Assert.True(RungEarned.Of(proseVerified: true, []));
        Assert.False(RungEarned.Of(proseVerified: false, []));
    }
    /// <summary>
    /// Investigation (2026-12-09, session a3290526 step 23): the recorded attempt had ONLY scene-attributed Commitment
    /// misses (the conceal frame and the standing appointment), and the act's own clause ("Hands on bare skin...") was
    /// not among them. By the rule above the rung should be earned. This pins the exact recorded inputs.
    /// </summary>
    [Fact]
    public void TheRecordedAttempt_WithSceneOnlyCommitments_EarnsTheRung()
    {
        var own = new[]
        {
            "Hands on bare skin, and the map he makes of it.",
            "She is a willing participant — this is not done to her, she is in it.",
            "This beat covers this act only: show the act, then stop at its completion. Do not write the climax or the finish here - the encounter continues, and the finish is its own beat.",
        };
        var attempts = new[]
        {
            new VerificationRecord(
                1,
                Pass: false,
                [
                    new VerificationViolation(
                        Scene,
                        VerificationClass.Commitment,
                        "mustIncludeMissing: missed clause: Nobody knows where she is: her husband is somewhere else in the house, the room she is in has a door between them, and the beat is what happens behind it. Write it from her side."),
                    new VerificationViolation(
                        Scene,
                        VerificationClass.Commitment,
                        "mustIncludeMissing: missed clause: The appointment is due now: Becky promised Dean - \"go up now and she will follow to the room\". In this beat Becky either keeps it, or breaks it and the break is on the page."),
                ]),
        };

        Assert.True(RungEarned.ActStaged(attempts[^1].Violations, own));
        Assert.True(RungEarned.Of(proseVerified: false, attempts, own));
    }

    /// <summary>
    /// D-367 (2026-12-14, session 668beaf9 steps 8-15): D-161 appends open-commitment clauses for the WRITER. The
    /// orchestrator must pass only act/frame clauses to <c>RungEarned</c>; otherwise a missed appointment converts a
    /// staged act into an <c>intimacy-attempt</c> with scene 0, so the encounter never starts and no finish can promote.
    /// The genuine act clause still vetoes the rung.
    /// </summary>
    [Fact]
    public void AnInjectedCommitmentClause_DoesNotVetoTheActRung_ButARealActClauseStillDoes()
    {
        const string actClause = "Hands on bare skin, and the map he makes of it.";
        const string commitmentClause = "The appointment is still coming: Becky promised Dean - \"go up now and she will follow to the room\".";

        var commitmentMiss = new[]
        {
            new VerificationRecord(
                1,
                Pass: false,
                [
                    new VerificationViolation(
                        Scene,
                        VerificationClass.Commitment,
                        "mustIncludeMissing: missed clause: The appointment is still coming: Becky promised Dean - \"go up now and she will follow to the room\"."),
                ]),
        };
        var actMiss = new[]
        {
            new VerificationRecord(
                1,
                Pass: false,
                [
                    new VerificationViolation(
                        Scene,
                        VerificationClass.Commitment,
                        "mustIncludeMissing: missed clause: Hands on bare skin, and the map he makes of it."),
                ]),
        };

        // The orchestrator must pass only act/frame clauses to RungEarned (a missed injected commitment must not
        // veto the rung), while a genuine act clause still does.
        var rungOwned = DramaStepOrchestrator.RungOwnedClauses(
            [actClause, "She is a willing participant.", commitmentClause],
            [commitmentClause]);
        Assert.Equal([actClause, "She is a willing participant."], rungOwned);
        Assert.True(RungEarned.Of(proseVerified: false, commitmentMiss, rungOwned));
        Assert.False(RungEarned.Of(proseVerified: false, actMiss, rungOwned));
        Assert.DoesNotContain(commitmentClause, rungOwned, StringComparer.Ordinal);
    }
}
