using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-576/577/578 (2026-12-26): the contract is composed from several independent clause sources. When two of them can
/// be true for the same beat at once, the writer is asked to satisfy both and the beat fails (or commits with a
/// deviation). This is the composer's last line of defence: the known contradictory pairs fail loudly as
/// <c>DRAMA-CFG-006</c> before the contract is emitted. The primary fixes are the conditions at the clause sites
/// (route/relocation exemption, initiator-gated private, initiator-authoritative staging/act words); this guard keeps a
/// future addition from quietly reintroducing one of the classes.
/// </summary>
public static class ContractContradictionGuard
{
    public const string Code = "DRAMA-CFG-006";

    public static void Validate(
        StoryletEntry storylet,
        IReadOnlyList<string> mustInclude,
        IReadOnlyList<string> mustNot,
        IReadOnlyList<string> privateDirectives)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(mustInclude);
        ArgumentNullException.ThrowIfNull(mustNot);
        ArgumentNullException.ThrowIfNull(privateDirectives);

        var payload = storylet.Payload;

        if (string.Equals(payload.Initiator?.Role, "husband", StringComparison.Ordinal)
            && (mustInclude.Any(clause => clause.Contains("In this beat the other man", StringComparison.Ordinal))
                || mustNot.Any(clause => clause.Contains("In this beat the other man", StringComparison.Ordinal)
                    || clause.Contains("the other man is", StringComparison.Ordinal))))
        {
            throw Contradiction(
                storylet.Id,
                "a husband-initiated beat carries the other-man target clause");
        }

        if (PairPlacementIntegrity.WithdrawersOf(storylet).Count > 0
            && mustInclude.Any(clause => clause.Contains("do not move anyone out of it", StringComparison.Ordinal)))
        {
            throw Contradiction(
                storylet.Id,
                "a withdrawal beat carries a do-not-move-anyone-out-of-it stay-put clause");
        }

        // D-576: a route/relocation beat says "she leaves the room / he is there or arrives"; the D-241 facade clause
        // says the pair may not leave. Both on the same beat = the writer cannot satisfy the contract.
        if (IsRelocation(payload)
            && Contains(mustNot, ContractBuilder.FacadeSharedSpaceProhibition))
        {
            throw Contradiction(
                storylet.Id,
                "the facade shared-space prohibition is composed on a route/relocation beat "
                + "(D-241 vs D-535/D-540)");
        }

        // D-578: the D-475 wife-palm private is only for the wife-initiated clothed touch (D-524/D-573). An
        // other-initiated touch has his hands on her; asking her private to think about her palm on his trousers
        // contradicts the public act.
        if (IsOtherInitiated(payload)
            && IsClothedTouch(storylet.Id)
            && privateDirectives.Any(clause => clause.Contains(
                "Her palm is on the front of his trousers",
                StringComparison.Ordinal)))
        {
            throw Contradiction(
                storylet.Id,
                "the D-475 wife-palm private is composed on an other-initiated clothed touch (D-524/D-573)");
        }

        // D-577: the other-initiated grind is his act ("he grinds her", "he moves first"); the Cowboy position's
        // default control ("She sets the rhythm") and the base-copied betrayal words ("grinding herself") assert the
        // opposite active actor.
        if (IsOtherInitiated(payload) && IsGrind(storylet.Id))
        {
            if (Contains(mustInclude, "She sets the rhythm."))
            {
                throw Contradiction(
                    storylet.Id,
                    "the other-initiated grind is staged with 'She sets the rhythm' (the base/Cowboy control)");
            }

            if (payload.BetrayalWhat is { } words
                && (words.Contains("herself", StringComparison.OrdinalIgnoreCase)
                    || words.Contains("against him", StringComparison.OrdinalIgnoreCase)))
            {
                throw Contradiction(
                    storylet.Id,
                    "the other-initiated grind names the wife as the active actor in its betrayal words ("
                    + words + ")");
            }
        }

        // D-577 wording: "The wife takes the act" is the TARGET's acceptance, not an initiator claim. The old wording
        // was read as the wife driving an other-initiated act; the composed clause now says "accepts the act".
        if (mustInclude.Any(clause => clause.Contains("The wife takes the act", StringComparison.Ordinal)
            || clause.Contains("The other man takes the act", StringComparison.Ordinal)))
        {
            throw Contradiction(
                storylet.Id,
                "the target-acceptance clause says 'takes the act'; the contract must say 'accepts the act' so it "
                + "cannot be read as the initiator");
        }
    }

    private static bool IsRelocation(Storylet payload)
        => payload.Tags.Contains("content:route", StringComparer.Ordinal)
            || payload.Tags.Contains("content:relocation", StringComparer.Ordinal);

    private static bool IsOtherInitiated(Storylet payload)
        => string.Equals(payload.Initiator?.Role, "other", StringComparison.Ordinal);

    private static bool IsClothedTouch(string id)
        => string.Equals(id, "act.touch.clothed", StringComparison.Ordinal)
            || id.StartsWith("act.touch.clothed.", StringComparison.Ordinal);

    private static bool IsGrind(string id)
        => id.StartsWith("act.grind.", StringComparison.Ordinal);

    private static bool Contains(IReadOnlyList<string> clauses, string text)
        => clauses.Any(clause => string.Equals(clause, text, StringComparison.Ordinal));

    private static DramaConfigurationException Contradiction(string storyletId, string detail)
        => new(
            Code,
            $"ContractBuilder composed contradictory instructions for '{storyletId}': {detail}.");
}
