using System.Text.Json.Serialization;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// D-379B: the PER-KIND policy packet — the selection unit for one situation kind. It lists the matrix cells that are
/// legal for the kind (<paramref name="PolicyIds"/>) and carries the kind's ONE visible, persisted selector
/// (<paramref name="DefaultSelector"/>): the authored id of the cell this kind uses. The selector picks exactly one
/// cell; that cell's budget and finish behavior become the encounter frame. There is no other selector source and no
/// runtime fallback — a missing packet, a selector that is not a member of <paramref name="PolicyIds"/>, or a cell
/// whose axes disagree with the packet's kind fails <c>DRAMA-CFG-002</c> naming the packet and cell.
/// <para>
/// Brief and Private carry their own packets, so the two kinds can have different matrix shapes without being
/// flattened into one shared table (a state-driven selector, when designed later, is another authored, persisted
/// packet selector that still yields exactly one cell).
/// </para>
/// </summary>
public sealed record ActBudgetPolicyPacket(
    [property: JsonRequired] string Id,
    [property: JsonRequired] ActSituationKind SituationKind,
    [property: JsonRequired] IReadOnlyList<string> PolicyIds,
    [property: JsonRequired] string DefaultSelector)
{
    public const string Kind = "ActBudgetPolicyPacket";

    /// <summary>The canonical entry id for a packet: <c>budgetpacket.&lt;kind&gt;</c>.</summary>
    public static string EntryIdOf(ActSituationKind situationKind)
        => "budgetpacket." + situationKind.ToString().ToLowerInvariant();
}
