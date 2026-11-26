using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>An inclusive band of beat counts or stage counts.</summary>
public sealed record BeatRange(int Min, int Max);

/// <summary>What a pacing mode does to a beat's prose density.</summary>
public enum PacingDensity
{
    /// <summary>One compressed passage: the scene resolves in a summary.</summary>
    Summary,

    /// <summary>The moment is played out at the story's own scale.</summary>
    Scene,
}

/// <summary>
/// B-170 SCENE-FRAMING DESIGN E.1(c): the <c>PacingBudget</c> content kind — the pacing table, as pack data. Three
/// entries, one per <see cref="DramaGranularity"/> role (<c>pacing.collapse</c>, <c>pacing.normal</c>,
/// <c>pacing.playout</c>), so the budget a brief prints is authored once and every scenario compresses identically.
/// <para>
/// <b>What this is not.</b> It is not a gate and not a duration. <see cref="TargetBeats"/>.Max is the number the brief
/// prints after "of up to"; nothing stops a scene at it (SCENE-FRAMING D.13, FSD decision 25.3 withdrawn), and no field
/// here is minutes. The precedent for a Global engine-level tunable with no storylet is <see cref="TempoBounds"/>.
/// </para>
/// <para>
/// <b>The composition rule.</b> The budget is the INTERSECTION of the pacing range and the place/window ceiling
/// (<see cref="Director.FrameBands.BeatCeiling"/>): <c>max = min(targetBeats.max, ceiling(band))</c> and
/// <c>min = min(targetBeats.min, max)</c>. That is why a hallway at Normal still reads 1-2 beats while a guest room at
/// Normal reads 4-8, and why PlayOut can still say 32 in a room the night has given them (SCENE-FRAMING §C.2, §0.1).
/// </para>
/// </summary>
public sealed record PacingBudget(
    DramaGranularity Mode,
    BeatRange TargetBeats,
    BeatRange StagesPerBeat,
    PacingDensity Density,
    decimal WordScale);
