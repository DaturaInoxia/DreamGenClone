using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-379B: the authored budget-policy packets and their matrix cells, with a fail-fast one-cell resolver. The situation
/// kind reads its packet; the packet's one persisted selector names exactly one cell; that cell supplies the encounter
/// frame's budget and finish behavior.
/// <para>
/// There is no fallback of any kind: a missing packet for a kind, a duplicate packet or cell id, a selector that is not
/// one of the packet's own cells, or a cell whose situation kind disagrees with its packet fails with a named
/// diagnostic. The draft's Ordinary-row fallback is deliberately gone — a missing selection is a configuration error,
/// never a silent default.
/// </para>
/// </summary>
public sealed class ActBudgetPolicyTable
{
    private readonly SortedDictionary<string, ActBudgetPolicy> _cells;
    private readonly Dictionary<ActSituationKind, ActBudgetPolicyPacket> _packets;

    private ActBudgetPolicyTable(
        SortedDictionary<string, ActBudgetPolicy> cells,
        Dictionary<ActSituationKind, ActBudgetPolicyPacket> packets)
    {
        _cells = cells;
        _packets = packets;
    }

    /// <summary>The packet a kind's encounters are selected from (the load required it; this is the defensive tail).</summary>
    public ActBudgetPolicyPacket PacketOf(ActSituationKind kind) =>
        _packets.TryGetValue(kind, out var packet)
            ? packet
            : throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='ActBudgetPolicyPacket': no packet for situation '{kind}'. Author the packet "
                + $"'{ActBudgetPolicyPacket.EntryIdOf(kind)}'; the frame has no budget default.");

    /// <summary>
    /// Builds the table from the pinned catalog maps (entry id → payload). Every kind must carry a packet, every packet's
    /// cells must exist and agree with the packet's kind, every cell must belong to its kind's packet, and the packet's
    /// selector must be one of its own cells — so the table the load builds is total and unambiguous.
    /// </summary>
    public static ActBudgetPolicyTable From(
        IReadOnlyDictionary<string, ActBudgetPolicy> cells,
        IReadOnlyDictionary<string, ActBudgetPolicyPacket> packets)
    {
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(packets);

        var cellMap = new SortedDictionary<string, ActBudgetPolicy>(StringComparer.Ordinal);
        foreach (var pair in cells)
        {
            var policy = pair.Value;
            var expectedId = ActBudgetPolicy.EntryIdOf(policy.SituationKind, policy.Variation);
            if (!string.Equals(pair.Key, expectedId, StringComparison.Ordinal))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='ActBudgetPolicy', EntryId='{pair.Key}': the payload declares variation "
                    + $"'{policy.Variation}' of kind '{policy.SituationKind}', which is the entry '{expectedId}'. "
                    + "The id and the cell's axes cannot disagree.");
            }

            if (!cellMap.TryAdd(pair.Key, policy))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='ActBudgetPolicy', EntryId='{pair.Key}': duplicate policy cell.");
            }
        }

        var packetMap = new Dictionary<ActSituationKind, ActBudgetPolicyPacket>();
        foreach (var pair in packets)
        {
            var packet = pair.Value;
            var expectedId = ActBudgetPolicyPacket.EntryIdOf(packet.SituationKind);
            if (!string.Equals(pair.Key, expectedId, StringComparison.Ordinal))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='ActBudgetPolicyPacket', EntryId='{pair.Key}': the payload declares situation "
                    + $"'{packet.SituationKind}', which is the entry '{expectedId}'. The id and the kind cannot disagree.");
            }

            if (!packetMap.TryAdd(packet.SituationKind, packet))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='ActBudgetPolicyPacket', EntryId='{pair.Key}': duplicate packet for situation "
                    + $"'{packet.SituationKind}'.");
            }

            if (packet.PolicyIds.Count == 0)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='ActBudgetPolicyPacket', EntryId='{packet.Id}' field 'policyIds': the packet lists no "
                    + "policy cells.");
            }

            foreach (var policyId in packet.PolicyIds)
            {
                if (!cellMap.TryGetValue(policyId, out var member))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Kind='ActBudgetPolicyPacket', EntryId='{packet.Id}' field 'policyIds': no policy cell "
                        + $"'{policyId}' exists.");
                }

                if (member.SituationKind != packet.SituationKind)
                {
                    throw new DramaConfigurationException(
                        "DRAMA-CFG-002",
                        $"Kind='ActBudgetPolicyPacket', EntryId='{packet.Id}' field 'policyIds': cell '{policyId}' is "
                        + $"situation '{member.SituationKind}', which disagrees with the packet's kind "
                        + $"'{packet.SituationKind}'.");
                }
            }

            if (!packet.PolicyIds.Contains(packet.DefaultSelector, StringComparer.Ordinal))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='ActBudgetPolicyPacket', EntryId='{packet.Id}' field 'defaultSelector': the selector "
                    + $"'{packet.DefaultSelector}' is not one of the packet's own policy cells.");
            }
        }

        foreach (var cell in cellMap.Values)
        {
            if (!packetMap.TryGetValue(cell.SituationKind, out var packet)
                || !packet.PolicyIds.Contains(cell.Id, StringComparer.Ordinal))
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Kind='ActBudgetPolicy', EntryId='{cell.Id}': no packet of situation '{cell.SituationKind}' "
                    + "lists the cell. A cell no packet lists can never be selected.");
            }
        }

        return new ActBudgetPolicyTable(cellMap, packetMap);
    }

    /// <summary>
    /// Resolves the ONE cell the situation kind's packet selects. A missing packet or selector fails with a named
    /// diagnostic — never an Ordinary fallback, never a first-row default, never an inferred number.
    /// </summary>
    public BudgetPolicySelection Resolve(ActSituationKind situation)
    {
        var packet = PacketOf(situation);

        if (!_cells.TryGetValue(packet.DefaultSelector, out var cell))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='ActBudgetPolicyPacket', EntryId='{packet.Id}' field 'defaultSelector': the selector "
                + $"'{packet.DefaultSelector}' names no policy cell. Author it; no budget default is substituted.");
        }

        if (cell.SituationKind != packet.SituationKind)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='ActBudgetPolicyPacket', EntryId='{packet.Id}' field 'defaultSelector': the selected cell "
                + $"'{cell.Id}' is situation '{cell.SituationKind}', which disagrees with the packet's kind "
                + $"'{packet.SituationKind}'.");
        }

        return new BudgetPolicySelection(
            packet.Id,
            cell.Id,
            cell.SituationKind,
            cell.DurationIntent,
            cell.Variation,
            cell.ActBudget,
            cell.FinishAllowed,
            cell.StartRungMode,
            cell.MayRouteToPrivate,
            cell.RouteRequired,
            cell.PrivacyFloor,
            $"packet '{packet.Id}' selected '{cell.Id}' "
            + $"(kind={cell.SituationKind}, durationIntent={cell.DurationIntent}, variation={cell.Variation})");
    }
}
