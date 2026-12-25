using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>Where a frame attaches: to the act itself, or to the telling after it.</summary>
public enum FramePhase
{
    During,
    After,
}

/// <summary>
/// The derived scene stance (ruling 3C, first pass): what the husband is doing about the encounter. It is DERIVED from
/// state that already exists rather than stored — his knowledge state, whether he is co-located with the scene, and
/// whether the beat binds him into the act itself. A transition beat (sent out, told) will move it later; until then the
/// derivation is the whole answer.
/// </summary>
public enum SceneStance
{
    /// <summary>He does not know (or no situation): no frame.</summary>
    Unaware,

    /// <summary>He knows and is in the room: the watch frame.</summary>
    Watches,

    /// <summary>He knows and is kept out: the excluded frame.</summary>
    Excluded,

    /// <summary>He is in the act himself (a group beat binds him): no frame.</summary>
    Participates,

    /// <summary>
    /// He is in the room and knows, but the pair's cover hides them from him: he is in the room, not watching. The
    /// hidden frame states that the cover hides them, that he does not watch, and that he writes nothing of his eyes on
    /// them. Distinct from <see cref="Excluded"/> (he is not in the scene) and <see cref="Unaware"/> (he does not know).
    /// </summary>
    Hidden,
}

public static class SituationStance
{
    /// <summary>
    /// The stance for this beat, from the facts that already exist. A husband who knows and is in the room but cannot
    /// perceive the pair (the pair are under a cover he is not part of) is <see cref="SceneStance.Hidden"/>: he is in
    /// the room, not watching. <paramref name="husbandCanSeePair"/> is required: no caller may default it.
    /// </summary>
    public static SceneStance Of(
        KnowledgeState knowledge,
        bool husbandInScene,
        bool husbandInTheAct,
        bool husbandCanSeePair)
    {
        if (husbandInTheAct)
        {
            return SceneStance.Participates;
        }

        if (knowledge == KnowledgeState.Unaware)
        {
            return SceneStance.Unaware;
        }

        if (!husbandInScene)
        {
            return SceneStance.Excluded;
        }

        return husbandCanSeePair ? SceneStance.Watches : SceneStance.Hidden;
    }
}

/// <summary>
/// RULING 2A (operator, 2026-12-03): a frame is COMPOSED onto the act that was drawn — one row serves every act. Frames
/// apply to EVERY rung (1a–8g), not only the finish families: whether a kiss or a blowjob can be seen is the same
/// question, so the gate is "this beat has a rung", never the act's family. The act supplies the contact, the frame
/// supplies the meaning, the POV and the state.
/// </summary>
public sealed record ActFrame(
    string Id,
    string Clause,
    string Pov,
    IReadOnlyList<KnowledgeState> Knowledge,
    IReadOnlyList<SceneStance> Stances,
    FramePhase Phase,
    string? WritesFactType);

public static class ActFrames
{
    public static readonly IReadOnlyList<ActFrame> All =
    [
        new(
            "watch",
            "He is in the room and excluded from it: he watches, his hands do not touch her, and he is not spoken to. "
            + "Write what he sees she is doing, not what she feels.",
            "him",
            [KnowledgeState.Open, KnowledgeState.Secret],
            [SceneStance.Watches],
            FramePhase.During,
            "watched"),
        new(
            "hidden",
            "He is in the room but the cover hides them from him: he cannot see what they are doing, he does not watch, "
            + "and whatever he knows is from before this beat. Write the beat from the pair's side; do not write his eyes "
            + "on them.",
            "her",
            [KnowledgeState.Open, KnowledgeState.Secret],
            [SceneStance.Hidden],
            FramePhase.During,
            null),
        new(
            "excluded",
            "He is outside it and kept there: he waits, what happens carries to him as sound rather than sight, and "
            + "nobody comes to fetch him.",
            "him",
            [KnowledgeState.Open, KnowledgeState.Secret],
            [SceneStance.Excluded],
            FramePhase.During,
            null),
        new(
            "conceal",
            "Nobody knows where she is: her husband is somewhere else, out of sight, with a wall or a door between them, "
            + "and the beat is what happens away from him. Write it from her side.",
            "her",
            [KnowledgeState.Unaware, KnowledgeState.Secret],
            [],
            FramePhase.During,
            null),
        new(
            "tell",
            "She is telling him what happened, from memory — the act, where it happened and how it ended. Her account "
            + "must match the record.",
            "him",
            [KnowledgeState.Open, KnowledgeState.Secret, KnowledgeState.Mutual],
            [],
            FramePhase.After,
            null),
    ];

    /// <summary>
    /// The frame with this id. D-316 W4b: while a concealed watcher is on the beat, the pair's frame is the
    /// <c>conceal</c> frame REGARDLESS of the husband's derived knowledge — his knowing something is not her learning it,
    /// and a "he watches" frame would make their scene depend on him.
    /// </summary>
    public static ActFrame? ById(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        foreach (var frame in All)
        {
            if (string.Equals(frame.Id, id, StringComparison.Ordinal))
            {
                return frame;
            }
        }

        return null;
    }

    /// <summary>
    /// The frame for this beat, or null when none applies: no rung (a finish or a non-physical beat), a stance the
    /// frame does not take, or a knowledge state it does not cover.
    /// </summary>
    public static ActFrame? Select(
        KnowledgeState knowledge,
        SceneStance? stance,
        string? actCode,
        FramePhase phase)
    {
        if (actCode is null)
        {
            return null;
        }

        foreach (var frame in All)
        {
            if (frame.Phase != phase || !frame.Knowledge.Contains(knowledge))
            {
                continue;
            }

            if (frame.Stances.Count > 0
                && (stance is null || !frame.Stances.Contains(stance.Value)))
            {
                continue;
            }

            return frame;
        }

        return null;
    }
}
