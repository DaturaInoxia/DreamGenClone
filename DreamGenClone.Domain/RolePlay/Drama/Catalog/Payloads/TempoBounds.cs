namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>B-170 DATA-MODEL 3.2 <c>TempoBounds.wordTarget</c>.</summary>
public sealed record WordRange(int Min, int Max);

/// <summary>
/// How a beat's prose relates to story time (ARCHITECTURE-V2 section 16, TIME-TEMPO-GRANULARITY section 3):
/// <c>Scene</c> plays the moment out, <c>Summary</c> compresses a longer stretch into a passage, <c>Ellipsis</c> skips
/// it, and <c>Pause</c> holds the clock still. This is narrative speed, not a duration.
/// </summary>
public enum TempoMode
{
    Scene,
    Summary,
    Ellipsis,
    Pause,
}

/// <summary>
/// B-170 DATA-MODEL 3.2 <c>TempoBounds</c>: how a beat is paced and how long its prose runs.
/// <para>
/// Tempo carries NO minutes. It used to, and <c>WorldAdvancer</c> drew the story clock's advance from that band on every
/// step - which is why six beats consumed a sixteen-hour night. How much story time a beat takes is the storylet's own
/// duration (see <see cref="MinuteRange"/>), because a card game and a question across a kitchen take different amounts
/// of time and no band attached to prose pacing can express that.
/// </para>
/// </summary>
public sealed record TempoBounds(TempoMode Mode, WordRange WordTarget);

/// <summary>
/// Story time in minutes. The storylet's <c>Duration</c> says how long its scene takes; a beat's <c>Gap</c> says how
/// long passed before it. Both are absolute, and scenes stay in the same range whatever span the scenario covers.
/// </summary>
public sealed record MinuteRange(int Min, int Max);
