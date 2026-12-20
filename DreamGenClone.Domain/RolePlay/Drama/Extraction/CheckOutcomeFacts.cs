using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Director;

namespace DreamGenClone.Domain.RolePlay.Drama.Extraction;

/// <summary>
/// The fact types a planned check's resolved branch writes, per check id, so the extraction request can name the exact
/// fact type(s) that confirm the check instead of leaving the model to guess from the check id.
/// <para>
/// Session <c>123e86c7</c> step 16: the <c>wife.composes</c> beat resolved its <c>composure</c> check to <c>lands</c>,
/// whose branch writes <c>alibi</c> and <c>returned-composed</c>. The extractor returned a fact whose
/// <c>factTypeId</c> was <c>composure</c> — the check id, not a pinned fact type — so the parser dropped it, the check
/// stayed unconfirmed, and the branch's effects were withheld (<c>alibi</c> lost, the repeated lie not recorded, the
/// suspicion loop with no alibi, and the unspent <c>returned-composed</c> latch let the brief-family return beat play).
/// The three earlier sessions that confirmed the same check used <c>alibi</c>.
/// </para>
/// <para>
/// The read is deterministic and comes from the storylet's own resolved branch, not from prose: the effects are CEL the
/// catalog validator already parsed and type-checked when the pack was loaded, so a malformed effect is a catalog bug
/// and must surface, not be swallowed. Only the outcome the plan actually resolved (<see cref="ResolvedCheck.OutcomeId"/>)
/// is read, so a check whose other branch writes a different fact does not advertise the wrong type.
/// </para>
/// </summary>
public static class CheckOutcomeFacts
{
    private const string FactEffect = "fact";

    /// <summary>
    /// Every planned check mapped to the fact types its resolved branch writes (effect order, distinct). A check whose
    /// branch writes no fact gets an empty list: its confirmation is the model's to find among the listed fact types.
    /// </summary>
    public static SortedDictionary<string, IReadOnlyList<string>> ForPlan(
        StoryletEntry storylet,
        IReadOnlyList<ResolvedCheck> checks)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(checks);

        var map = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var check in checks)
        {
            map[check.CheckId] = Of(storylet, check.CheckId, check.OutcomeId);
        }

        return map;
    }

    /// <summary>The fact types the named check's named outcome writes, in effect order, distinct.</summary>
    public static IReadOnlyList<string> Of(StoryletEntry storylet, string checkId, string outcomeId)
    {
        ArgumentNullException.ThrowIfNull(storylet);

        var outcome = FindOutcome(storylet, checkId, outcomeId);
        var factTypes = new List<string>();
        foreach (var effect in outcome.Effects)
        {
            if (FactTypeOf(effect) is { } factType && !factTypes.Contains(factType, StringComparer.Ordinal))
            {
                factTypes.Add(factType);
            }
        }

        return factTypes;
    }

    /// <summary>The fact type a <c>fact('x', {...})</c> effect writes, or null for anything else.</summary>
    public static string? FactTypeOf(string? effect)
    {
        if (string.IsNullOrWhiteSpace(effect)
            || CelParser.Parse(effect) is not CelCall call
            || call.Target is not CelIdentifier name
            || !string.Equals(name.Name, FactEffect, StringComparison.Ordinal)
            || call.Arguments.Count < 1
            || call.Arguments[0].Value is not CelString factType)
        {
            return null;
        }

        return factType.Value;
    }

    private static StoryletOutcome FindOutcome(StoryletEntry storylet, string checkId, string outcomeId)
    {
        foreach (var check in storylet.Payload.Checks)
        {
            if (!string.Equals(check.Id, checkId, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var outcome in check.Outcomes)
            {
                if (string.Equals(outcome.Id, outcomeId, StringComparison.Ordinal))
                {
                    return outcome;
                }
            }

            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Kind='Storylet', EntryId='{storylet.Id}' field 'checks.{checkId}.outcomes': no branch '{outcomeId}'.");
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='Storylet', EntryId='{storylet.Id}' field 'checks': no check '{checkId}'.");
    }
}
