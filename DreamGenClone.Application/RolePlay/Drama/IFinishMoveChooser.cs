namespace DreamGenClone.Application.RolePlay.Drama;

/// <summary>One finish move offered to the D-465 finish-move chooser (from the permitted, heat-filtered menu).</summary>
public sealed record FinishMoveOption(
    string Key,
    string Description,
    IReadOnlyList<string> Acts,
    string Requires,
    int Tier,
    bool Submission,
    string? Facial,
    bool Intense);

/// <summary>
/// D-465 (2026-12-18, operator: "the finish move must be chosen from the permitted menu by a model/agent choice … not
/// the D-219 tier-weighted draw as the effective chooser"): the scene context the finish-move model receives before the
/// writer contract. The wife is the scene's initiator; <see cref="WifeHeat"/> is her <c>IntensityExecutor.Heat</c>, not
/// the <c>finish.him</c> storylet's other-man initiator's. The first-time directive travels in
/// <see cref="FirstTimeNote"/> so the chooser does not lose it.
/// </summary>
public sealed record FinishMoveChoiceRequest(
    string SessionId,
    string StepId,
    string StoryletId,
    string? OpenActCode,
    string OpenActFamily,
    bool FinishInAct,
    decimal WifeHeat,
    decimal WifeArousal,
    decimal WifeThrill,
    decimal WifeSelfRegard,
    decimal WifeAssertiveness,
    decimal HisAssertiveness,
    decimal HisEjaculationIntensity,
    bool DominanceOverride,
    IReadOnlyList<string> HerLimits,
    bool? FirstTimeWithThisMan,
    bool? FirstTimeCheating,
    string? FirstTimeNote,
    IReadOnlyList<FinishMoveOption> Allowed,
    string SceneContext);

/// <summary>
/// D-465: the chooser's result. A valid key is one of <see cref="FinishMoveChoiceRequest.Allowed"/>; an invalid or
/// unparseable answer is returned as <see cref="Error"/> (never silently replaced by the legacy tier draw), so the
/// orchestrator can journal the call and fail loudly.
/// </summary>
public sealed record FinishMoveChoiceResult(
    string? MoveKey,
    string? Error,
    DramaLlmCallRecord Call);

/// <summary>
/// D-465: the isolated finish-move chooser seam. The production implementation calls the existing creative model row
/// (<c>AppFunction.DramaRender</c>) with an explicit choice prompt; tests and fixtures can provide a fake. The class has
/// exactly one job: select a key from the allowed menu. It does not pick the act, the beat or the prose.
/// </summary>
public interface IFinishMoveChooser
{
    Task<FinishMoveChoiceResult> ChooseAsync(FinishMoveChoiceRequest request, CancellationToken cancellationToken = default);
}
