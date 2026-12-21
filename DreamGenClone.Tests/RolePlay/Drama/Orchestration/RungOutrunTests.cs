using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Tests.RolePlay.Drama.Orchestration;

/// <summary>
/// BIND THE WRITER (D-001, 2026-11-26). The audit's P0 evidence is a ladder beat whose own rung is <c>2b</c> (undressing)
/// and whose page staged <c>8a</c> (intercourse): <c>intimacy-step … discarded: the prose landed rung '8a' on a ladder beat
/// whose own rung is '2b'</c>. The discard has always kept the STATE honest; the plan chooses bind-the-writer, so the
/// outrun now also drives the repair loop — the scene is re-rendered with a correction that names both rungs and says
/// where to stop.
/// <para>
/// Two proofs here, and one observation that is NOT a test. The observation: with the repair wired, the scripted harness
/// step reports <c>failed verification after 2 attempt(s) … with 18 remaining violation(s)</c> where it reported one
/// attempt before the change — the re-render happens. These proofs pin the DECISION (which rungs count as an outrun) and
/// the CORRECTION's content, which is what the writer actually reads; the loop that consumes a repair instruction is
/// already proved end to end by <see cref="ProseContradictionRepairTests"/>.
/// </para>
/// </summary>
public sealed class RungOutrunTests
{
    [Theory]
    [InlineData("2b", "8a")]
    [InlineData("4a", "5a")]
    [InlineData("7b", "8b")]
    public void ADeeperRungThanTheBeatDecided_IsAnOutrun(string planned, string landed)
        => Assert.True(DramaStepOrchestrator.IsRungOutrun(planned, landed));

    [Theory]
    // Same depth, different act: 4a is a handjob and 4b is fingering — not an escalation of the beat's own rung.
    [InlineData("1a", "1b")]
    [InlineData("4a", "4b")]
    [InlineData("2b", "2c")]
    // The page stayed shallower than the beat allowed: the writer being discreet is not a violation.
    [InlineData("8a", "2b")]
    [InlineData("4a", "1c")]
    public void ASameDepthOrShallowerPage_IsNotAnOutrun(string planned, string landed)
        => Assert.False(DramaStepOrchestrator.IsRungOutrun(planned, landed));

    /// <summary>
    /// The correction the writer reads: it names the beat's rung, the act that rung is, the rung the page went on to, and
    /// the one instruction that fixes it — stop there. It must not ask for a different scene or a different act, because
    /// everything before the outrun is the scene the reader keeps.
    /// </summary>
    [Fact]
    public void TheCorrection_NamesBothRungsAndAsksForThePullBack()
    {
        var instruction = DramaStepOrchestrator.RungOutrunInstruction("2b", "8a", "her top off");

        Assert.Contains("rung '2b'", instruction, StringComparison.Ordinal);
        Assert.Contains("her top off", instruction, StringComparison.Ordinal);
        Assert.Contains("rung '8a'", instruction, StringComparison.Ordinal);
        Assert.Contains("STOPS", instruction, StringComparison.Ordinal);
        Assert.Contains("pull back", instruction, StringComparison.Ordinal);
        // The beat AFTER this one carries the next step: the correction must not invite the writer to end the night.
        Assert.Contains("do not write a climax", instruction, StringComparison.Ordinal);
    }

    /// <summary>
    /// A beat that declares no act still gets a usable correction: the rungs are named and the act falls back to "the act
    /// this beat names". A content hole must not produce an instruction with a blank in it.
    /// </summary>
    [Fact]
    public void ABeatWithNoActWords_StillGetsAUsableCorrection()
    {
        var instruction = DramaStepOrchestrator.RungOutrunInstruction("2b", "8a", act: null);

        Assert.Contains("the act this beat names", instruction, StringComparison.Ordinal);
        Assert.DoesNotContain("''", instruction, StringComparison.Ordinal);
    }
}
