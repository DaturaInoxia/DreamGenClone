using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

/// <summary>
/// THE CHEATING GRADIENT (2026-11-23): how much of a betrayal one intimate act is, as ONE authored scale on the content.
/// <para>
/// <b>Why the scale exists.</b> The operator's model of the affair is not binary. Touching over clothes, hand
/// stimulation, being fingered, a handjob and a blowjob are <i>not as much cheating as sex</i>, and the wife knows it -
/// that is exactly what she tells herself ("it was only a handjob, it is not like we had sex"). A pack that treats every
/// landed rung as the same "cheating" event cannot express that: the guilt, the gate, the confession and the discovery all
/// land identically over a handjob and over intercourse. This scale is the single number every one of those readers uses.
/// </para>
/// <para>
/// <b>Where the number lives.</b> It is authored on the CONTENT: every act-bearing <c>Storylet</c> declares
/// <see cref="Storylet.BetrayalGravity"/> (the weight) and <see cref="Storylet.BetrayalWhat"/> (the act in words), and no
/// reader hard-codes a rung's weight. The ladder's authoring table is <c>LadderConverter.BetrayalWeightOf</c>, the group
/// and collection family's are on each act spec, and the finish families' are on the finish metadata. A missing weight on
/// an intimate act is a conversion error, not a zero.
/// </para>
/// <para>
/// <b>What reads it.</b>
/// <list type="bullet">
/// <item>the per-act willingness ceiling: an act is INELIGIBLE at or above its own <see cref="Threshold"/>, so she may
/// allow a handjob and refuse intercourse in the same night (one gate per act, never one gate for the whole ladder);</item>
/// <item><c>BetrayalPass</c> at commit writes the journaled <c>betrayal-act</c> record (with the weight and its band) and,
/// below <see cref="SexThreshold"/>, the <c>self-justified</c> fact plus the dampened guilt;</item>
/// <item>the contract: a beat below the threshold carries <see cref="JustificationClause"/> in its must-include, so the
/// prose has to show her telling herself it is not really cheating;</item>
/// <item>the confession and the discovery: the record carries the weight, so her confession says "a blowjob", not
/// "I cheated", and the arc records consummation only at the sex band.</item>
/// </list>
/// </para>
/// <para>
/// <b>The table</b> (the operator's own numbers, and the bands the pack reads):
/// <code>
/// act                                   gravity  band
/// touch through clothes / kiss / groping     10  contact
/// undressing, bare skin                     15  contact
/// her hand on him / his hand on her         25  hands
/// touching each other                      28  hands
/// grinding naked                           30  hands
/// fingering                                35  hands
/// handjob                                  40  hands
/// two hands at once                        42  hands
/// oral (giving or receiving)            45-50  mouth
/// intercourse (penetration)                 80  sex
/// group act (any)                       85-95  sex     (always higher than the same act with one man)
/// </code>
/// </para>
/// </summary>
public static class BetrayalGravity
{
    /// <summary>
    /// The sex threshold: at and above this weight the act IS sex (intercourse), her self-justification is UNAVAILABLE
    /// and the guilt lands in full. Penetration is authored at exactly 80, so "below the threshold" is every act that is
    /// not intercourse.
    /// </summary>
    public const int SexThreshold = 80;

    /// <summary>The lowest weight the scale authors (a touch through fabric): anything lower than this is not an act.</summary>
    public const int MinimumActWeight = 5;

    /// <summary>The weight the scale authors for intercourse; the doc's "penetrative ~80".</summary>
    public const int IntercourseWeight = 80;

    /// <summary>The band boundary where "hands" starts (her hand on him / his hand on her).</summary>
    public const int HandsBand = 25;

    /// <summary>The band boundary where "mouth" starts (oral, giving or receiving).</summary>
    public const int MouthBand = 45;

    /// <summary>The resistance at which every act's weight is open (the ladder's documented low band).</summary>
    public const decimal OpenResistance = 0.40m;

    /// <summary>The resistance at which a weight-less act would shut (the ladder's documented high band).</summary>
    public const decimal ClothedResistanceCeiling = 0.80m;

    /// <summary>
    /// How far the act ceiling falls from <see cref="ClothedResistanceCeiling"/> at weight 100: 0.225. Intercourse (80)
    /// therefore shuts at 0.62, while a handjob (40) stays eligible to 0.71 and a blowjob (45) to 0.69875.
    /// </summary>
    public const decimal CeilingSpan = 0.225m;

    /// <summary>The share of its guilt an act keeps once she has justified it: one quarter. See <see cref="GuiltDue"/>.</summary>
    public const decimal JustifiedGuiltShare = 0.25m;

    /// <summary>The conscience she spends on one self-justified act: 1 point (the line moves a little, per act).</summary>
    public const decimal JustifiedConsciencePenalty = 1m;

    /// <summary>The agent dimension the commit-stage pass maintains: the highest weight of any act so far, 0-100.</summary>
    public const string AgentDimension = "betrayalGravity";

    /// <summary>The per-act record the commit stage writes (weight + band + act in words).</summary>
    public const string ActFactType = "betrayal-act";

    /// <summary>Her self-justification for an act below the sex threshold (Private, Interpretive).</summary>
    public const string JustifiedFactType = "self-justified";

    /// <summary>The band value for the "no real act yet / contact only" range.</summary>
    public const string ContactBand = "contact";

    /// <summary>The band value for hand work (hand on him, being touched, fingering, a handjob).</summary>
    public const string HandsBandValue = "hands";

    /// <summary>The band value for oral (giving or receiving).</summary>
    public const string MouthBandValue = "mouth";

    /// <summary>The band value for intercourse and every group act.</summary>
    public const string SexBandValue = "sex";

    /// <summary>
    /// The clause the prose must satisfy for any act below the sex threshold. It is the operator's own reasoning, stated
    /// as a must-include rather than a hint: the writer has to show her telling herself it is not really cheating, and
    /// the reason she gives is that they have not had sex.
    /// </summary>
    public const string JustificationClause =
        "She tells herself it is not really cheating: whatever they just did, they did not have sex, and she holds on to "
        + "that. Show the thought forming in her own words - the comparison she makes, the line she says they did not "
        + "cross - not as a narration of her excuse but as her actually thinking it.";

    /// <summary>
    /// The clause a hand or mouth finish carries: it is a COMPLETE scene, not a step that has to become intercourse.
    /// </summary>
    public const string HandOralCompleteClause =
        "This is a complete scene: a hand or mouth finish is a legitimate end to the encounter on its own terms. Do not "
        + "write it as unfinished, as a warm-up, or as a prelude that has to become intercourse; the scene may close here "
        + "and the page must not ask for more.";

    /// <summary>
    /// True when her self-justification is available for this weight: below the sex threshold. At or above it the
    /// justification is UNAVAILABLE and the guilt lands (see <see cref="BetrayalPass"/>).
    /// </summary>
    public static bool JustificationAvailable(int gravity) => gravity > 0 && gravity < SexThreshold;

    /// <summary>
    /// The resistance at and above which an act of this weight is INELIGIBLE. One expression, read by the ladder's
    /// per-act gate, the finish gate and the group/collection gate:
    /// <code>
    /// threshold(g) = 0.80 - 0.225 * g / 100        (g &lt;= 0: 0.80, i.e. the old ladder ceiling)
    /// </code>
    /// The weight is clamped to <see cref="ClothedResistanceCeiling"/> for a weight-less beat so every caller keeps the
    /// pre-gradient behaviour; 100 shuts at 0.575 (the middle profile's own resistance, so only a wife who is under it
    /// may reach the heaviest group act).
    /// </summary>
    public static decimal Threshold(int gravity)
    {
        if (gravity <= 0)
        {
            return ClothedResistanceCeiling;
        }

        if (gravity >= 100)
        {
            return decimal.Round(ClothedResistanceCeiling - CeilingSpan, 4, MidpointRounding.AwayFromZero);
        }

        var value = ClothedResistanceCeiling - (CeilingSpan * gravity / 100m);
        return decimal.Round(value, 4, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// The guilt one landed act of this weight is DUE: <c>weight / 8</c> - a handjob 5.0, a blowjob 5.625, intercourse
    /// 10.0. Below the threshold <see cref="BetrayalPass"/> lands only <see cref="JustifiedGuiltShare"/> of it (the
    /// justification absorbs three quarters); at or above the threshold all of it lands.
    /// </summary>
    public static decimal GuiltDue(int gravity)
    {
        if (gravity <= 0)
        {
            return 0m;
        }

        return decimal.Round(gravity / 8m, 4, MidpointRounding.AwayFromZero);
    }

    /// <summary>The guilt the act actually lands after the justification decision (see <see cref="GuiltDue"/>).</summary>
    public static decimal LandedGuilt(int gravity)
    {
        var due = GuiltDue(gravity);
        if (!JustificationAvailable(gravity))
        {
            return due;
        }

        return decimal.Round(due * JustifiedGuiltShare, 4, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// The band a weight falls in: <c>contact</c> (&lt;25), <c>hands</c> (25-44), <c>mouth</c> (45-79), <c>sex</c> (80+).
    /// It is the reading the confession and the arcs cite, derived from the weight so the two cannot disagree.
    /// </summary>
    public static string Band(int gravity)
    {
        if (gravity >= SexThreshold)
        {
            return SexBandValue;
        }

        if (gravity >= MouthBand)
        {
            return MouthBandValue;
        }

        if (gravity >= HandsBand)
        {
            return HandsBandValue;
        }

        return ContactBand;
    }

    /// <summary>
    /// The CEL comparison a per-act gate adds: her resistance at or above the act's threshold refuses it. It is written
    /// against the same <c>((boundaryFirmness / 100 + conscience / 100) / 2)</c> expression the weight reads, so the two
    /// halves of the gate cannot drift.
    /// </summary>
    public static string EligibilityCeiling(int gravity)
        => $"((agent(wife).disposition.boundaryFirmness / 100 + agent(wife).disposition.conscience / 100) / 2) < "
            + Format(Threshold(gravity));

    /// <summary>One decimal as CEL source, invariant and trailing-zero free (0.71, 0.62, 0.69875).</summary>
    public static string Format(decimal value)
        => value.ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>
/// The highest betrayal gravity her night has reached, and the act that took it there: what the confession and the
/// discovery beats name. It is read from committed state (the <c>agent.betrayalGravity</c> dimension and the newest
/// <c>betrayal-act</c> record), never re-derived from the ladder, so a replay reads the same numbers.
/// </summary>
public sealed record BetrayalRecord(int Gravity, string What)
{
    /// <summary>True when what she has done is below the sex threshold (her self-justification is on the table).</summary>
    public bool BelowSexThreshold => BetrayalGravity.JustificationAvailable(Gravity);

    /// <summary>The band reading of the recorded weight.</summary>
    public string Band => BetrayalGravity.Band(Gravity);
}

/// <summary>Reads the <see cref="BetrayalRecord"/> off committed state for the contract's confession/discovery clause.</summary>
public static class BetrayalHistory
{
    /// <summary>The gravity the wife's dimension records, 0 when she has done nothing (or the state predates the scale).</summary>
    public static int GravityOf(DramaState state, string wifeId)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (string.IsNullOrWhiteSpace(wifeId) || !state.Agents.TryGetValue(wifeId, out var wife))
        {
            return 0;
        }

        if (!wife.Dims.TryGetValue(BetrayalGravity.AgentDimension, out var value))
        {
            return 0;
        }

        if (value <= 0m)
        {
            return 0;
        }

        return (int)value;
    }

    /// <summary>The act in words from the newest <c>betrayal-act</c> fact naming the wife, or an empty string.</summary>
    public static string WhatOf(DramaState state, string wifeId)
    {
        ArgumentNullException.ThrowIfNull(state);
        for (var index = state.Facts.Count - 1; index >= 0; index--)
        {
            var fact = state.Facts[index];
            if (!string.Equals(fact.FactTypeId, BetrayalGravity.ActFactType, StringComparison.Ordinal))
            {
                continue;
            }

            if (!fact.Args.TryGetValue("a", out var a) || a is not string actor
                || !string.Equals(actor, wifeId, StringComparison.Ordinal))
            {
                continue;
            }

            if (fact.Args.TryGetValue("what", out var what) && what is string words)
            {
                return words;
            }
        }

        return string.Empty;
    }

    /// <summary>
    /// The record for the beat's bound wife, or null when the beat binds no wife or she has done nothing yet. A caller
    /// that does not run the scale (a fixture, a preview) leaves the contract exactly as it was before this release.
    /// </summary>
    public static BetrayalRecord? Of(DramaState state, IReadOnlyDictionary<string, string> bindings)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(bindings);
        if (!bindings.TryGetValue(DramaRoles.Wife, out var wifeId) || string.IsNullOrWhiteSpace(wifeId))
        {
            return null;
        }

        var gravity = GravityOf(state, wifeId);
        if (gravity <= 0)
        {
            return null;
        }

        return new BetrayalRecord(gravity, WhatOf(state, wifeId));
    }
}
