using System.Text.RegularExpressions;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-122 (2026-11-28): AN ACT'S CEILING IS ITS OWN CODE. A storylet's <c>intensityBand</c> is wider than the act it performs - a
/// <c>2a</c> act is authored inside a [2,4] band - so resolving the beat's rung inside the band used to run a <c>2a</c> act at rung
/// 4, and the prompt then printed a rung-4 heat ceiling with rung-4 style text on it. The writer obeyed the style and landed
/// 3a/4a/5a (session 65f7ef4d beat 13).
/// <para>
/// The act's own <c>intimacy-step</c> code is the declaration of how far it goes (<c>2a</c> -> 2). That number is the ceiling for a
/// ladder act. A <c>finish</c> has no ceiling: finishing IS the top of the ladder, so it is left alone.
/// </para>
/// </summary>
public static class ActRungs
{
    /// <summary>
    /// The act's own intimacy-step code (<c>2e</c>), or null when the beat writes no rung. The register table reads its family
    /// from this; the ceiling reads its number.
    /// </summary>
    public static string? CodeOf(Storylet payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        var codes = payload.Effects
            .Concat(payload.Checks.SelectMany(check => check.Outcomes).SelectMany(outcome => outcome.Effects))
            .Where(PhysicalContact.WritesIntimacyStep)
            .Select(effect => Regex.Match(effect, "code:\\s*'(\\d[a-z])'"))
            .Where(match => match.Success)
            .Select(match => match.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (codes.Count > 1)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Act '{payload.Initiator?.Role ?? "<no-initiator>"}' writes multiple distinct intimacy-step codes: "
                + string.Join(", ", codes) + ".");
        }

        return codes.SingleOrDefault();
    }

    /// <summary>
    /// D-590 (operator, 2026-12-27): the ROUTE beat opens the encounter, never an act (amended by D-628). A beat opens
    /// when it writes an encounter-opening route fact - willing <c>slipped-away</c>, <c>private-room-committed</c>, or
    /// (pre-D-628) <c>cover</c> - or a finish. This is the one predicate the plan, the committer and the headless
    /// simulator read, so the predicted open and the committed scene-open agree.
    /// </summary>
    public static bool WritesRouteOpener(Storylet payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        return payload.Effects
            .Concat(payload.Checks.SelectMany(check => check.Outcomes).SelectMany(outcome => outcome.Effects))
            .Any(WritesRouteOpenerEffect);
    }

    private static bool WritesRouteOpenerEffect(string? effect)
        => !string.IsNullOrWhiteSpace(effect)
            && (effect.Contains("fact('private-room-committed'", StringComparison.Ordinal)
                || effect.Contains("fact(\"private-room-committed\"", StringComparison.Ordinal)
                || EffectIsWillingSlip(effect));

    private static bool EffectIsWillingSlip(string effect)
        => (effect.Contains("fact('slipped-away'", StringComparison.Ordinal)
                || effect.Contains("fact(\"slipped-away\"", StringComparison.Ordinal))
            && !effect.Contains("how: 'talk'", StringComparison.Ordinal)
            && !effect.Contains("how: \"talk\"", StringComparison.Ordinal);

    /// <summary>
    /// THE ORDERED LADDER, exactly one code per step: <c>1a</c> .. <c>8g</c>. D-122 change 5's "one rung above" is the next CODE in
    /// this list, not the next number - <c>2a</c> -> <c>2b</c> is one rung, and treating <c>2b</c>/<c>2d</c>/<c>2e</c> as the same
    /// "rung 2" would skip three of them.
    /// </summary>
    public static readonly IReadOnlyList<string> Order =
    [
        "1a", "1b", "1c", "1d", "1e", "1f", "1g",
        "2a", "2b", "2c", "2d", "2e",
        "3a", "3b", "3c",
        "5a", "5b",
        "6a", "6b",
        "7a", "7b",
        "8a", "8b", "8c", "8d", "8e", "8f", "8g",
    ];

    /// <summary>
    /// The codes no act carries, and why. 1a/1b (2026-12-18, D-443 slice 2): gaze and hand-brush were reclassified as
    /// pre-encounter `content:flirt` beats and no longer write an intimacy-step code. Band 4 (4a/4b/4c/4d) was purged
    /// whole (operator, 2026-12-30): the retired ladder's 4-band was "a handjob" (4a), "fingering" (4b), "grinding naked"
    /// (4c) and "two hands at once" (4d); the hands content moved to 3a/3b/3c and 4c (the naked grind) was the band's
    /// only act, so the band was removed and the ladder runs 3c -> 5a. <see cref="LadderPolicy"/> crosses these codes,
    /// and a pack test proves every code NOT in this list has an act, so a new accidental hole fails the suite instead of
    /// hiding.
    /// </summary>
    public static readonly IReadOnlyList<string> NoActCodes = ["1a", "1b"];

    /// <summary>The next code after <paramref name="recorded"/>, or the first code when nothing is recorded yet.</summary>
    public static string? NextAfter(string? recorded)
    {
        if (string.IsNullOrWhiteSpace(recorded))
        {
            return Order[0];
        }

        for (var i = 0; i < Order.Count; i++)
        {
            if (string.Equals(Order[i], recorded, StringComparison.Ordinal))
            {
                return i + 1 < Order.Count ? Order[i + 1] : null;
            }
        }

        return null;
    }

    /// <summary>
    /// The highest rung in the authored order. Reaching it ends the act ladder: the next beat is the finish, not another
    /// lateral position (operator, session 4f7e9d76: "the highest rung and step should trigger the finish").
    /// </summary>
    public static string TopCode => Order[^1];

    /// <summary>True when <paramref name="code"/> is the authored top rung (<c>8g</c>).</summary>
    public static bool IsTop(string? code)
        => string.Equals(code, TopCode, StringComparison.Ordinal);

    /// <summary>
    /// The explicitness BAND of a code (D-213): the leading digit is the band, so every 8x act is one lateral tier even
    /// though the rungs are distinct positions. D-361's later "only ascends" rule must therefore compare bands, not the
    /// code's position in <see cref="Order"/>: 8g -> 8f is a lateral position change, not a descent.
    /// </summary>
    public static int? BandOf(string? code)
        => code is { Length: >= 2 } && char.IsAsciiDigit(code[0])
            ? code[0] - '0'
            : null;

    /// <summary>The index of a code in <see cref="Order"/>, or -1 when it is not a ladder code.</summary>
    public static int IndexOf(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return -1;
        }

        for (var i = 0; i < Order.Count; i++)
        {
            if (string.Equals(Order[i], code, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }
    /// <summary>The rung number an act's own code names, or null when the beat is not a ladder act or is a finish.</summary>
    public static int? CeilingOf(Storylet payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        if (payload.Tags.Contains("finish", StringComparer.Ordinal))
        {
            return null;
        }

        foreach (var effect in payload.Effects)
        {
            var match = Regex.Match(effect, "code:\\s*'(\\d)[a-z]'");
            if (match.Success && int.TryParse(match.Groups[1].Value, out var rung))
            {
                return rung;
            }
        }

        return null;
    }
}
