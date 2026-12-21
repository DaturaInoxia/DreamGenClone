namespace DreamGenClone.Domain.RolePlay.Drama.Rendering;

/// <summary>
/// D-500 (2026-12-19): one character's memory of one committed beat, as that character experienced it. It is a pure derived
/// record: nothing is persisted. The writer prompt renders it as prose (the most recent beats in full, older beats as
/// deterministic excerpts); the verifier keeps the complete structured <see cref="ActorView"/> separately.
/// <para>
/// The ownership rule is the same as ARCHITECTURE-V2 hard rule 7: this entry only ever carries the actor's own channels
/// (its own public/private/covert) and the shared scene public when the actor had a rendering position in that step. The
/// reader's omniscient summary and every other actor's private or unnoticed covert text are never copied here.
/// </para>
/// </summary>
public sealed record MemoryEntry(
    int StepIndex,
    int ClockMinute,
    /// <summary>The shared scene public, only when the actor had a normal (non-watcher-POV) rendering position in the step.</summary>
    string? SceneText,
    /// <summary>The actor's own public material (operator input, or a position's own public when the scene render produced none).</summary>
    string? OwnPublicText,
    /// <summary>Only the covert segments this actor authored in its own position (never another actor's covert).</summary>
    IReadOnlyList<string> CovertTexts,
    /// <summary>Only this actor's own private text.</summary>
    string? PrivateText,
    /// <summary>Reserved for deterministic prose highlights from perceived facts; empty in the first slice (facts are not copied raw).</summary>
    IReadOnlyList<string> PerceivedHighlights);

/// <summary>
/// D-500 (2026-12-19): the writer-facing memory of one character, newest first (a fixed, tested order). Built from the
/// committed <see cref="StepProse"/> rows and their plans; it is not a journal table and does not enter the committed
/// state hash or replay.
/// </summary>
public sealed record ActorMemory(string AgentId, IReadOnlyList<MemoryEntry> Entries)
{
    /// <summary>An empty memory is a valid input for a first rendered beat; a missing memory object is not.</summary>
    public static ActorMemory Empty(string agentId) => new(agentId, []);
}
