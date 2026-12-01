namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// THE ACT CHAIN, STAGE BY STAGE, FOR ONE BEAT (2026-11-29, operator request: *"add logging and some data structure to know
/// which of the 4 failed"*).
/// <para>
/// An act only reaches the page if four things all succeed, and every failure looks the same from outside ("no act"):
/// </para>
/// <list type="number">
/// <item><b>select</b> — an act candidate existed, was eligible, and carried weight (salience) in the draw;</item>
/// <item><b>draw</b> — the weighted draw picked it rather than a non-act beat;</item>
/// <item><b>verify</b> — the prose satisfied the act's own contract and the rung was earned;</item>
/// <item><b>record</b> — the <c>intimacy-step</c> was written, which opens the encounter.</item>
/// </list>
/// <para>
/// This record names the FIRST stage that failed, with the evidence: the act candidates' eligibility and weight, the top
/// reasons they were refused (<c>failed</c> strings — <c>theme:reserved:…</c>, <c>thread:…</c>, <c>envelope 0</c>,
/// <c>preconditions</c>), the selected beat, the scene kind, and the rung's verdict. It is emitted as the
/// <c>DramaActChain</c> debug event on every committed beat, so "why is there no act" is a query, not a night.
/// </para>
/// </summary>
public sealed record ActChainDiagnostic(
    int StepIndex,
    string StoryletId,
    string SceneKind,
    int SceneNumber,
    int ActCandidates,
    int ActEligible,
    int ActDrawable,
    IReadOnlyList<string> ActBlockers,
    bool SelectedIsAct,
    bool RungEarned,
    string? RungWithheldReason,
    string? FinishStorylet,
    string FirstFailedStage)
{
    public const string SelectStage = "select";

    public const string DrawStage = "draw";

    public const string VerifyStage = "verify";

    public const string RecordStage = "record";

    public const string NoFailure = "none";
}
