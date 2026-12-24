using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// THE WINDOW ARM IS ABOUT THE ROOM THE BEAT HAPPENS IN (2026-12-02, the b27823f8 read).
/// <para>
/// An act that declares <c>relocation: private-if-needed</c> carries a window clause in its precondition —
/// <c>cover</c> or <c>slipped-away</c> or <c>location(wife).privacy &gt;= 50</c> — and the selector evaluated that clause
/// against the room the pair were STANDING in. The relocation, meanwhile, is what takes them somewhere private. So the act
/// was refused in exactly the state its own move exists for, and the move could only fire where it was already a no-op:
/// the engine had a door and locked it with the key.
/// </para>
/// <para>
/// When the relocation fires into a place that is private enough, that place IS the beat's room, and the window clause is
/// satisfied by it. This type removes the arm for that evaluation only; every other clause (presence, the willingness
/// floor, the boundary guard) is still judged in the state as it stands, and the act's placement still writes the walk.
/// </para>
/// </summary>
public static class PreconditionWindow
{
    /// <summary>The generated arm's opening: every converter-built and authored window clause starts this way.</summary>
    private const string ArmStart = " and (exists(fact('cover'";

    /// <summary>True when the precondition carries the window arm.</summary>
    public static bool HasArm(string preconditions)
        => preconditions.Contains(ArmStart, StringComparison.Ordinal);

    /// <summary>
    /// The precondition without its window arm, for judging a private act against the place it is about to move the pair
    /// to. Without the arm the text is unchanged.
    /// </summary>
    public static string WithoutArm(string preconditions)
    {
        var index = preconditions.IndexOf(ArmStart, StringComparison.Ordinal);
        return index < 0 ? preconditions : preconditions[..index].TrimEnd();
    }

    /// <summary>
    /// Whether a candidate's window clause is satisfied by the place its own relocation would take the pair to: a private
    /// policy, a relocation that actually fires, and a destination at or above the private-enough line. A public
    /// destination, a missing destination or a non-relocating act all answer false — the arm then stands as written.
    /// </summary>
    public static bool SatisfiedByRelocation(
        Storylet storylet,
        IReadOnlyDictionary<string, string> bindings,
        IReadOnlyCollection<AgentRuntime> agents,
        LocationMap places,
        string storyletId,
        AffairContext? affair = null)
    {
        if (!StoryletRelocations.IsPrivatePolicy(storylet.Relocation))
        {
            return false;
        }

        var destination = ScenePlacement.TryResolve(storylet, bindings, agents, places, storyletId, affair: affair);
        if (destination is null)
        {
            return false;
        }

        return ScenePlacement.RelocationApplied(storylet, bindings, agents, places, destination, affair: affair)
            && places.IsPrivateEnough(destination);
    }
}
