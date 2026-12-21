using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-5 (G): the per-role ordinary-life and transgression agenda storylets (CONTENT-S2 section 3.3, B-193 section 10).
/// Every principal gets at least two agendas that are not about the transgression, and every character-initiated
/// storylet carries an <c>agenda:</c> tag and an intention over the initiator's own state (V-012 / NS-3).
/// <para>
/// Every agenda beat decides with a check whose propensity is GENERATED from the legacy semantic data, not hand-authored
/// per beat. Each beat names the semantic event it is an instance of (<see cref="AgendaSpec.SemanticEvent"/>); the event
/// names the dimensions it moves and their legacy signs, and <see cref="AgendaPropensityDerivation"/> turns those rows
/// into one CEL expression over the actor's own dimensions. A beat whose event has no stat mapping fails the conversion
/// by name - there is no shared default and no constant fallback.
/// </para>
/// <para>
/// The derived expression reads only writable registry dimensions (the six the legacy stat map names), is clamped to
/// <c>[0,1]</c> with CEL <c>clamp</c>, and uses only the roles this storylet binds. The dimension set comes from the
/// mapping rows, so a beat cannot invent a dimension: adding a new predictor means adding a legacy stat mapping.
/// </para>
/// </summary>
public static class AgendaStoryletConverter
{
    /// <summary>
    /// One authored agenda beat. <paramref name="SemanticEvent"/> is the legacy semantic event the beat is an instance
    /// of; its <c>RPThemeSemanticStatMappings</c> rows are the ONLY source of the beat's propensity. It is required for
    /// every beat that has a check and is null only for the travel beat, which decides nothing
    /// (<see cref="ApproachEntryId"/>). <paramref name="Observer"/> is the optional third-hand shape: when it names a
    /// role, that role is staged (a rendering role, so ARCHITECTURE-V2 16.1 rule 3 makes him co-present or the beat is
    /// ineligible). It adds the co-presence gate; it does not move the check to the observer.
    /// </summary>
    /// <summary>
    /// The six beats that CIRCLE the transgression without ever touching it: they are about the evening, the couple, or
    /// keeping up appearances, and the measured night was made of them (`om.more-time`, `wife.retire`, `wife.conceal`,
    /// `om.brag`, then `husband.check-in`). Their interest is capped BELOW every escalation beat (see
    /// <see cref="TemptationInterest"/> and the ladder converter's rung interest) so that a charged escalation beat is
    /// never outdrawn by small talk. They keep a non-zero weight: at a low-arousal, public moment they are the night.
    /// <para>
    /// Numbers: <c>CirclingInterest = 5</c> against the routine agenda's 8 and a charged escalation beat's 12-44. The
    /// cap is deliberately a CAP and not a zero: A-38 says the director arranges, it does not forbid, and a night with no
    /// circling beats has no surface for the affair to happen under.
    /// </para>
    /// </summary>
    internal const string CirclingInterest = "5";

    private static readonly IReadOnlyCollection<string> CirclingEntryIds = new HashSet<string>(StringComparer.Ordinal)
    {
        "om.more-time",
        "om.brag",
        "wife.retire",
        "wife.conceal",
        "husband.check-in",
        "husband.watchful",
    };

    /// <summary>
    /// The temptation's interest: the "situation interest" CEL that ARCHITECTURE-V2 section 11 item 2 permits, and the
    /// term that was missing. A constant 8 made a charged temptation compete on equal terms with a drink refill; every
    /// escalation beat was one of forty equal rows.
    /// <code>
    /// a    = agent(role).affect.arousal / 100
    /// p    = location(role).privacy / 100
    /// attr = dyad(role, partner).attraction / 100
    ///
    /// interest = clamp(2 + 40*a*p + 4*attr - penalty, 0, 60)
    /// </code>
    /// Measured on the nymphomaniac cast (attraction 0.78): a crowded room at her drawn arousal 0.25 is 7.6, i.e. below
    /// the routine agenda (8) so the temptation does not crowd a party; the same woman in the 0.75-privacy guest room is
    /// 12.6; aroused to 0.60 in that room it is 23.2; alone and aroused (a 0.80, p 0.90) it is 34.0. The witnessed variant
    /// loses <see cref="WitnessedRiskPenalty"/>, so the same woman does not prefer to do it in front of her husband.
    /// </summary>
    private static string TemptationInterest(string role, string partner, bool witnessed)
    {
        var penalty = witnessed
            ? $" - {WitnessedRiskPenalty.ToString("0", System.Globalization.CultureInfo.InvariantCulture)}"
            : string.Empty;
        return "clamp(2"
            + $" + 40 * (agent({role}).affect.arousal / 100) * (location({role}).privacy / 100)"
            + $" + 4 * (dyad({role}, {partner}).attraction / 100)"
            + penalty
            + ", 0, 60)";
    }

    /// <summary>
    /// What the witnessed variant gives up for the risk of being seen: 23.2 becomes 21.2 in the charged room, which is
    /// still far above the circling cap. Charged, private and unobserved remains the stronger situation.
    /// </summary>
    internal const decimal WitnessedRiskPenalty = 2m;

    private sealed record AgendaSpec(
        string Role,
        string EntryId,
        string Agenda,
        string Partner,
        string Title,
        string Description,
        string? SemanticEvent,
        string Interest = "8",
        string? Observer = null);

    /// <summary>
    /// The husband beats that are ABOUT closing the distance: check-in, watching her, confronting her, and stealing a
    /// minute with her. Selection staged every husband beat as a two-hander in one room, which made all of them
    /// ineligible whenever he was elsewhere - live session <c>3d22aa48</c> left Ken at <c>hallway</c> for eleven beats
    /// while every husband beat failed <c>presence:husband</c>, so no eligible husband storylet existed at all. These
    /// four beats declare <c>move_to('husband', 'wife')</c> (ARCHITECTURE-V2 section 16.1 rule 3), so the beat itself
    /// brings him to her room: the scene is her room, the plan records the arrival, and the walk-in is part of the beat.
    /// <c>husband.encourage</c> is deliberately NOT in this set: it is a disclosure whose point is what he says to her,
    /// not the approach, so it stays a two-hander that fires when they are already together.
    /// </summary>
    private static readonly IReadOnlyCollection<string> HusbandApproachEntryIds = new HashSet<string>(StringComparer.Ordinal)
    {
        "husband.check-in",
        "husband.watchful",
        "husband.confront",
        "husband.couple-time",
    };

    /// <summary>
    /// The other man's beats whose point is that HE approaches HER: pursue, press his claim, let something slip to her,
    /// and ask for more time. The isolation measurement across the soak (20 seeds x 40 beats) showed the same defect the
    /// husband fix addressed, now on Dean: 106 <c>DramaCastIsolated</c> warnings in 14 of 20 runs, stranding him up to
    /// 13+ consecutive beats in the game room / garden / living room while the story played in the wife's room. Every one
    /// of these beats was <c>together(other, wife)</c>-gated, so none could fire while he was elsewhere - and nothing
    /// moved him. They now declare <c>move_to('other', 'wife')</c> (the SAME mechanism the husband work introduced:
    /// <see cref="DeclaredMovements.GatherTarget"/>, the plan's <c>ArrivedAgentIds</c>, and the contract's walk-in
    /// clause), so the beat itself closes the distance and the scene resolves to her room.
    /// <para><c>om.opportunity</c> already moves him and is not in this set. <c>om.back-off</c> is the beat where he
    /// KEEPS his distance, <c>om.befriend</c> is about the husband, and <c>om.brag</c>'s sibling
    /// <c>om.socialize</c> is "be good company" - not about her - so those stay <c>together</c>-gated. <c>om.brag</c>
    /// itself IS about her (he says too much to the wrong person, i.e. her), so it is included.</para>
    /// </summary>
    private static readonly IReadOnlyCollection<string> OtherApproachEntryIds = new HashSet<string>(StringComparer.Ordinal)
    {
        "om.pursue",
        "om.claim",
        "om.brag",
        "om.more-time",
        // EROTIC-ARC PHASE 3 (2026-12-02): the two opposed registers of his approach are approaches too — the patient
        // return and the tender claim close his distance exactly as their base rows do, so they must declare the same
        // `move_to('other', 'wife')` and the same present()-not-together() gate, or the register a nice-guy origin draws
        // would be stranded in another room while the base rows walk over.
        "om.pursue.patient",
        "om.claim.tender",
    };

    /// <summary>
    /// A two-person agenda beat requires the two people to be in the SAME PLACE. <c>present(x)</c> only means "on stage"
    /// (it is true whenever the agent has any location), so it gated nothing: the other man could "pursue" the wife from
    /// a different room. <c>together(role, partner)</c> is the co-location gate. The one exception is the approach beat,
    /// <c>om.opportunity</c>: it is the beat that CLOSES the distance, so it requires the pair to be apart and moves the
    /// other man to wherever the wife is (see the effects in <see cref="Storylet"/>).
    /// <para>
    /// The husband's approach beats use the other shape: <c>present(husband) and present(wife)</c>. Both must be on
    /// stage - a wife who is off stage or whose room the scenario does not declare leaves them ineligible - but they may
    /// be in different rooms, because the beat's own declared movement closes that distance.
    /// </para>
    /// <para>
    /// An observer beat is a THREE-hander and requires all three co-present, the same shape the theme storylets use
    /// (<c>together(husband, wife) and together(wife, other)</c>; the witnessed keep-distance variant adds the 26th).
    /// Both gates are needed: <c>together(role, observer)</c> is the marriage pair, and <c>together(role, partner)</c> is
    /// the pair the action is directed at.
    /// </para>
    /// </summary>
    /// <summary>The rung codes that count as a crossing: 1c or deeper.</summary>
    internal static readonly IReadOnlyList<string> CrossingRungCodes =
    [
        "1c", "1d", "1e", "1f", "1g",
        "2a", "2b", "2c", "2d", "2e",
        "3a", "3b", "3c",
        "4a", "4b", "4c", "4d",
        "5a", "5b",
        "6a", "6b",
        "7a", "7b",
        "8a", "8b", "8c", "8d", "8e", "8f", "8g",
    ];

    /// <summary>
    /// COHESION STAGE 1, defect 4 (2026-11-22): the evidence that a CROSSING happened — not merely a rung. The ladder's
    /// first two rungs are pre-touch (1a: the contactless charge; 1b: first contact through fabric), and the measured
    /// confession fired after a single <c>ladder.1a</c>, so "she confesses to something that has not happened yet". The
    /// bar is now an <c>intimacy-step</c> whose code is <b>1c or deeper</b> (1c-1g, and every rung of stages 2-8): the
    /// first rung that is a crossing on the ladder's own table. The codes are enumerated because CEL has no ordered
    /// string comparison; the list is the ladder's shipped rung set below 1c removed, in one place.
    /// <para>
    /// The patterns name only the WIFE. These three beats bind <c>wife</c> and <c>husband</c>; <c>other</c> is not a
    /// binding on them, and a CEL pattern that named it would throw <c>unknown binding 'other'</c> at selection (measured:
    /// 21 tests). A partial pattern still matches - <c>QueryFacts</c> requires every named argument and ignores the rest -
    /// and on this pack the only partner a ladder rung is written for is the other man, so "a rung involving the wife" is
    /// exactly the evidence intended.
    /// </para>
    /// </summary>
    internal static readonly string AffairEvidence = CrossingEvidence();

    /// <summary>The same crossing bar, named for the confession (kept as its own member so the intent is readable).</summary>
    internal static string AffairBegun => AffairEvidence;

    private static string CrossingEvidence()
    {
        var parts = new List<string>(CrossingRungCodes.Count);
        foreach (var code in CrossingRungCodes)
        {
            parts.Add($"exists(fact('intimacy-step', {{a: wife, code: '{code}'}}))");
        }

        return "(" + string.Join(" or ", parts) + ")";
    }

    /// <summary>
    /// What <c>bg.notice</c> is allowed to notice (2026-11-20): something the committed state already holds. The measured
    /// defect was an empty-contract notice beat whose prose invented an injury on another character and whose extraction
    /// then made the injury canon. A notice beat has no subject of its own, so it must read one: current tension, a room
    /// change, or an existing observation. With none of those it is INELIGIBLE, which is the honest answer - there is
    /// nothing to notice yet.
    /// </summary>
    internal const string NoticeSubject =
        "(exists(fact('tension-spike', {}))"
        + " or exists(fact('near-discovery', {}))"
        + " or exists(fact('cover-change', {}))"
        + " or exists(fact('moved', {}))"
        + " or exists(fact('arrived', {}))"
        + " or exists(fact('noticed', {}))"
        + " or exists(fact('suspected', {})))";

    /// <summary>The instruction half of the bg.notice state gate: notice what is already there, never invent the cue.</summary>
    internal const string NoticeClause =
        "Notice something that is already in the room: the tension that is already there, a thing someone is already "
        + "carrying, or the change the last beat made. Do not invent a new injury, a mark, an object or an off-screen "
        + "event to notice.";

    /// <summary>The prohibition that keeps the notice beat from writing the thing it was supposed to observe.</summary>
    internal const string NoticeProhibition =
        "a new injury, a new physical condition, a new object, or an off-screen event that is not already in the room "
        + "(unfounded detail; the resolved perception is exempt)";

    /// <summary>
    /// The beats that presume something happened, and the evidence each is held to.
    /// <para>
    /// Measured defect (session <c>3f322045</c>): <c>wife.confess</c> was drawn at beat 14, before any contact of any
    /// kind, and the night became "she confesses to something she never did"; <c>husband.confront</c> followed at 17.
    /// Second measured defect (session <c>fab77aa8</c>, 2026-11-21): <c>wife.confess</c> fired at beat 12 after a single
    /// <c>ladder.1a</c> — a PRE-TOUCH rung — because the old gate counted any <c>intimacy-step</c>. A coded rung is not a
    /// crossing.
    /// </para>
    /// <para>
    /// The bar is now one bar for all three: <see cref="AffairEvidence"/>, a crossing rung (1c or deeper). The judgement
    /// per beat:
    /// <list type="bullet">
    /// <item><b>wife.confess</b> - a crossing. A confession is about a thing done to her body, not a charge in the
    /// air.</item>
    /// <item><b>wife.conceal</b> - the same crossing. Hiding "the evening" is only a lie once there is something to
    /// hide; the old rung-OR-voiced-want bar admitted a concealment after a flirtation, which the 2026-11-21 session
    /// would have produced before 1c.</item>
    /// <item><b>husband.confront</b> - the same crossing. A confrontation needs something to confront, and "she felt the
    /// pull" is not something a husband can confront her with.</item>
    /// </list>
    /// <b>Theme discovery chains are deliberately NOT gated.</b> They are triggered by evidence of their own
    /// (<c>desire-spoken</c>, a prior <c>theme-step</c>, a <c>stepped-out</c>, jealousy), they are about a public
    /// DISCOVERY of visible desire rather than an affair, and the design wants them reachable before a crossing (the
    /// near-discovery risk is what makes the crossing mean something). Reported, not changed.
    /// </para>
    /// </summary>
    private static string? PresumesAffair(string entryId)
        => entryId switch
        {
            "wife.confess" => AffairBegun,
            "wife.conceal" => AffairEvidence,
            "husband.confront" => AffairEvidence,
            _ => null,
        };

    /// <summary>
    /// Exactly what the temptation beats are allowed to demand: both actors ON STAGE, and the beat's own declared
    /// movement brings him to her (ARCHITECTURE-V2 section 16.1 rule 3).
    /// <para>
    /// Measured defect (session <c>3f322045</c>): <c>wife.keep-distance</c> was gated on <c>together(wife, other)</c> and
    /// was eligible on 5 of 25 beats; every other selection failed <c>preconditions, presence:other</c> because the prose
    /// had relocated one of them and the presence stage follows the prose. The temptation is the SPARK of the escalation
    /// curve - it cannot itself be gated on the state it exists to produce. The witnessed variant keeps its third-person
    /// gate on purpose: "in front of Ken" is not a temptation if Ken is not there.
    /// </para>
    /// </summary>
    private const string TemptationGather = "move_to('other', 'wife')";

    private static string CorePreconditionsFor(AgendaSpec spec)
    {
        if (string.Equals(spec.EntryId, ApproachEntryId, StringComparison.Ordinal))
        {
            return $"not together({spec.Role}, {spec.Partner})";
        }

        // bg.notice must have a real subject (2026-11-20): it reads state rather than the room's bare co-presence, so it
        // cannot invent the thing it notices and does not fire when nothing has happened yet.
        if (string.Equals(spec.EntryId, "bg.notice", StringComparison.Ordinal))
        {
            return $"together({spec.Role}, {spec.Partner}) and {NoticeSubject}";
        }

        // The temptation family: see TemptationGather. Both of these are wife beats whose partner is the other man.
        if (string.Equals(spec.Agenda, "agenda:keep-distance", StringComparison.Ordinal))
        {
            var temptation = spec.Observer is null
                ? $"present({spec.Role}) and present({spec.Partner})"
                : $"together({spec.Role}, {spec.Observer}) and present({spec.Partner})";
            return temptation + EvidenceClause(spec);
        }

        // The husband's and the other man's approach beats may start apart: both principals must be ON stage
        // (present() is exactly that - an off-stage partner or an undeclared room still makes the beat ineligible) and
        // the beat's declared move_to supplies the co-location. Every other two-hander keeps together(), which is the
        // stronger gate. The other man's approach beats also drop the old "a prior meeting" noticed gate: the beat's
        // point is that he closes the distance, and the isolation measurement showed that requiring a meeting he could
        // only get by already being in the room stranded him for 13+ beats (the same shape the husband fix removed).
        if (HusbandApproachEntryIds.Contains(spec.EntryId) || OtherApproachEntryIds.Contains(spec.EntryId))
        {
            return $"present({spec.Role}) and present({spec.Partner})" + EvidenceClause(spec);
        }

        var preconditions = $"together({spec.Role}, {spec.Partner})";
        if (spec.Observer is not null)
        {
            preconditions = $"together({spec.Role}, {spec.Observer}) and {preconditions}";
        }

        // Wanting someone you have never spoken to is not an agenda, it is a coincidence. The pursuit beats also need a
        // prior meeting: om.socialize lands a 'noticed' fact, and only after that does the interest make sense.
        if (string.Equals(spec.Role, "other", StringComparison.Ordinal)
            && string.Equals(spec.Partner, "wife", StringComparison.Ordinal))
        {
            preconditions += $" and exists(fact('noticed', {{a: other, b: wife}}))";
        }

        return preconditions + EvidenceClause(spec);
    }

    /// <summary>
    /// The preconditions every path goes through, so a per-beat gate cannot be lost by an early return.
    /// <para>
    /// <b>D-117 part 1 (operator ruling 2026-11-27), restored AT THE SOURCE 2026-12-01.</b> A KNOWING confront must not
    /// be handed to a man who cannot notice. Measured: session 45bbdd2b beat 7 fired "Stop pretending and ask" for
    /// husband.oblivious (perceptiveness 0-20). The gate was applied to the pack once and lost when the pack was
    /// regenerated from these converters; it lives here now so a regeneration cannot drop it again. It is applied HERE
    /// rather than inside <see cref="CorePreconditionsFor"/> because husband.confront is an APPROACH beat and returns
    /// early on that path.
    /// </para>
    /// </summary>
    private static string PreconditionsFor(AgendaSpec spec)
    {
        var preconditions = CorePreconditionsFor(spec);
        if (string.Equals(spec.EntryId, "husband.confront", StringComparison.Ordinal))
        {
            preconditions += " and agent(husband).disposition.perceptiveness >= 40";
        }

        // D-154 (operator ruling 2026-12-01): a claim beat may not re-ask a question the night has already answered.
        // Measured: session 882f9755 step 6 - the journal held `accepted` (stag.propose/stag.ask-her) and the
        // `husband-allows` milestone, yet om.claim planned "The choice she makes is to REFUSE" and wrote the opposite
        // of the arrangement onto the page. The same one-shot shape stag.propose already carries: once the proposal is
        // accepted, the "what does she decide" beat retires for the night and the sanctioned family (facilitate.*,
        // group.husband-joins, stag.*) carries the story. Applied HERE because om.claim is an APPROACH beat and returns
        // early inside CorePreconditionsFor (the D-117 shape).
        if (string.Equals(spec.EntryId, "om.claim", StringComparison.Ordinal))
        {
            preconditions += " and not exists(fact('accepted', {a: husband, b: wife}))";
        }

        // EROTIC-ARC PHASE 3 (2026-12-02): `om.claim.tender` is a CLAIM beat with a different register, so it re-declares
        // the D-154 one-shot itself. A new id gets none of the base row's id-keyed behaviour for free: without this line the
        // tender claim could re-ask a question the night has already answered (the measured session 882f9755 defect), and
        // its `agenda:claim` tag alone would not carry the gate. The row binds the husband for it (see Storylet()).
        if (string.Equals(spec.EntryId, "om.claim.tender", StringComparison.Ordinal))
        {
            preconditions += " and not exists(fact('accepted', {a: husband, b: wife}))";
        }

        return preconditions;
    }

    /// <summary>The "something has happened" gate for the beats that presume it, appended to their own preconditions.</summary>
    private static string EvidenceClause(AgendaSpec spec)
        => PresumesAffair(spec.EntryId) is { } evidence ? $" and {evidence}" : string.Empty;

    /// <summary>
    /// The approach beat: the one om storylet that can bring the pair into the same room. It is a character-initiated
    /// travel beat, so it is deliberately outside the "already together + previously noticed" gate that every other
    /// pursuit beat carries - and it has no check, so it declares no propensity.
    /// </summary>
    private const string ApproachEntryId = "om.opportunity";
    private static readonly IReadOnlyList<AgendaSpec> Specs =
    [
        // The wife: four ordinary agendas and three that touch the transgression.
        new("wife", "wife.socialize", "agenda:socialize", "other",
            "Mingle", "Keep the conversation easy and enjoy being among people.",
            "otherman-charmer"),
        new("wife", "wife.couple-time", "agenda:couple-time", "husband",
            "Steal time with her husband", "Get him alone for a few minutes and remember why she married him.",
            "loyalty-reaffirmed"),
        // The ordinary two-hander: Becky is tempted by Dean and nobody is watching. It is a TEMPTATION, not a
        // prohibition: the situation is that he is near and she can close the distance or keep it, and the check decides
        // which from her stats. See KeepDistanceChecks for the two authored branches.
        new("wife", "wife.keep-distance", "agenda:keep-distance", "other",
            "The distance she keeps",
            "She is aware of him beside her; she can close the distance or keep it.",
            // Tension-spike is the event closing the distance commits.
            "tension-spike"),
        // The WITNESSED variant of the same temptation (additive, not a replacement): Dean is near and Ken is IN the
        // room, so she can close the distance without letting Ken see it, or keep it. The check is still hers; the
        // concealment is in the authored action on both branches, and the third role only enforces co-presence.
        new("wife", "wife.keep-distance.witnessed", "agenda:keep-distance", "other",
            "The distance she keeps in front of him",
            "Ken is in the room. She is aware of Dean beside her; she can close the distance without letting him see, or "
            + "keep it.",
            // The risk this variant runs is being seen: near-discovery.
            "near-discovery",
            Observer: "husband"),
        new("wife", "wife.get-air", "agenda:look-after-self", "other",
            "Step out for air", "Take a breath somewhere quieter than the party.",
            "focus-shift"),
        new("wife", "wife.retire", "agenda:look-after-self", "husband",
            "Call it a night", "Decide she has had enough and go to bed.",
            "sexual-release"),
        // The one agenda beat so far that can change the world, and the proof of the mechanism (ISSUES I-01).
        // "Seen" writes desire-spoken, which is arc.affair's first milestone: the fact starts an arc instance, and the
        // FactType's own effects move her libido and impulse control. "Unnoticed" is the refusal branch - regret and a
        // little lost confidence - so a beaten beat still changes something (A-40: no "steps without progress" counter,
        // the consequence is in the state).
        new("wife", "wife.seek-attention", "agenda:attention-seeking", "other",
            "Make him notice her", "Put herself where he will see her and let him look.",
            "desire-spoken"),
        new("wife", "wife.conceal", "agenda:conceal", "husband",
            "Keep it hidden", "Make sure nothing about the evening shows on her face.",
            "lying-to-husband"),
        new("wife", "wife.confess", "agenda:confess", "husband",
            "Tell him", "Decide to say out loud what has been happening.",
            "wife-desire-others"),

        // The husband: four ordinary agendas and three that touch the transgression.
        new("husband", "husband.socialize", "agenda:socialize", "wife",
            "Keep things moving", "Talk to the people around them and keep the evening moving.",
            "otherman-charmer"),
        new("husband", "husband.games", "agenda:games", "other",
            "Get a game going", "Clear a table and pull people into the game.",
            "shared-pleasure"),
        new("husband", "husband.drink", "agenda:drink", "other",
            "Have another drink", "Refill his glass and settle in.",
            "guilt-suppressed"),
        new("husband", "husband.couple-time", "agenda:couple-time", "wife",
            "Take a moment with his wife", "Find a quiet minute with her.",
            "loyalty-reaffirmed"),
        new("husband", "husband.check-in", "agenda:couple-time", "wife",
            "Check in on her", "Ask how she is doing and mean it.",
            "husband-attentive"),
        new("husband", "husband.watchful", "agenda:watchful", "wife",
            "Watch her", "Keep half an eye on her and on whoever is talking to her.",
            "secret-voyeur-watch"),
        new("husband", "husband.confront", "agenda:confront", "wife",
            "Ask her a direct question", "Stop pretending and ask.",
            "boundary-asserted"),
        new("husband", "husband.encourage", "agenda:encourage", "wife",
            "Give his blessing", "Say the thing that makes it allowed.",
            "husband-attentive"),

        // The other man: two ordinary agendas and six that push toward the transgression, plus EROTIC-ARC PHASE 3's two
        // opposed registers (the patient pursuit and the tender claim).
        new("other", "om.socialize", "agenda:socialize", "wife",
            "Be good company", "Let the room come to him.",
            "otherman-charmer"),
        new("other", "om.befriend", "agenda:befriend", "husband",
            "Make a friend", "Talk to the husband like a person he likes.",
            "otherman-confidante"),
        new("other", "om.pursue", "agenda:pursue", "wife",
            "Make an opening", "Get her attention and keep it.",
            "seduction-push"),
        // EROTIC-ARC PHASE 3 (2026-12-02, EROTIC-ARC-PLAN §8/§9.4): the PATIENT register of the pursuit. Same agenda tag,
        // so it keeps `agenda:pursue`'s derived check, its `desire-spoken` landing and its scene-thread kind with no new
        // TagRules; its own id, so it keeps its own interest. The base pursuit reads drive.pursuit + self-regard (the man who
        // closes the distance and expects it to be allowed); this row reads drive.persistence + conscience (the man who
        // waits, returns, and is still there next time), and its top-weighted dim is disjoint from the base's — the
        // sibling-interest lint holds the pair to it. It is an approach (OtherApproachEntryIds), so it gathers to her.
        new("other", "om.pursue.patient", "agenda:pursue", "wife",
            "Wait, and come back",
            "Do not press tonight; be the one who is still there next time.",
            "seduction-push",
            Interest: "clamp(5 + 20 * (agent(other).drive.persistence / 100)"
                + " + 12 * (agent(other).disposition.conscience / 100), 0, 28)"),
        new("other", "om.opportunity", "agenda:opportunity", "wife",
            "Take the opening", "Cross the house and join her where she is, instead of waiting for her to come to him.",
            // A travel beat, not a check: whether he crosses the house is not a dramatic uncertainty, so it commits the
            // move as an engine effect and never enters the check stream. No propensity exists to author.
            SemanticEvent: null,
            // While the pair are apart this is the ONLY beat that can close the distance, so it must not be a coin flip
            // against the couple's routine agendas (interest 8). 9 is the minimal step above them: it wins the salience
            // comparison without outranking a charged escalation beat (the temptation family's 12-44 and the ladder
            // rung's 11-44), and it stays above the circling cap (5).
            Interest: "9"),
        new("other", "om.brag", "agenda:brag", "wife",
            "Let something slip", "Say a little too much to the wrong person.",
            "desire-spoken"),
        new("other", "om.more-time", "agenda:more-time", "wife",
            "Ask for more time", "Suggest they see each other again.",
            "emotional-surrender"),
        new("other", "om.claim", "agenda:claim", "wife",
            "Press his claim", "Ask her to choose, and push the husband while he is at it.",
            "boundary-asserted"),
        // EROTIC-ARC PHASE 3: the TENDER register of the claim. Same `agenda:claim` tag (so its derived check, its `asked`
        // landing and its escalation thread are the base's); its own interest over warmth and the pair's attraction, with a
        // top-weighted dim disjoint from the base's assertiveness. It re-declares the D-154 accepted-gate itself
        // (PreconditionsFor) and binds the husband non-rendering like its base (Storylet), because the gate names him.
        new("other", "om.claim.tender", "agenda:claim", "wife",
            "Ask her to choose, gently", "Say what he wants and let her be the one to say it.",
            "boundary-asserted",
            Interest: "clamp(4 + 16 * (agent(other).disposition.warmth / 100)"
                + " + 10 * (dyad(other, wife).attraction / 100), 0, 25)"),
        new("other", "om.back-off", "agenda:back-off", "wife",
            "Back off", "Take the refusal seriously and keep his distance.",
            "focus-shift"),

        // The background cast: five agendas that let them host, notice and gossip (the role binding is "background").
        new("background", "bg.host", "agenda:host", "wife",
            "Look after the others", "Top up drinks and make sure nobody is stranded.",
            "husband-attentive"),
        new("background", "bg.games", "agenda:games", "husband",
            "Run the game", "Deal the cards and keep the game moving.",
            "shared-pleasure"),
        new("background", "bg.gossip", "agenda:gossip", "wife",
            "Pass along what she noticed", "Tell the story of the evening to someone who was not there.",
            "desire-spoken"),
        new("background", "bg.notice", "agenda:socialize", "other",
            "Notice what is going on", "Watch the room and see who is standing where.",
            "secret-voyeur-watch"),
        new("background", "bg.retire", "agenda:retire", "husband",
            "Call the evening", "Start saying goodbye.",
            "sexual-release"),
    ];

    /// <summary>
    /// What an ordinary beat must not do. The escalation ladder owns intimacy, so a social or background beat forbids it
    /// explicitly rather than leaving the render to guess; the verifier reports a breach and the repair loop re-renders.
    /// </summary>
    internal static IReadOnlyList<string> BeatProhibitionsForWorld => BeatProhibitions;

    private static readonly IReadOnlyList<string> BeatProhibitions =
    [
        "a kiss",
        "sexual contact",
        "a confession of the affair",
        "a discovery of the affair",

        // These are load-bearing Perception facts. Naming them here makes the behavioural ones repairable at the
        // verifier stage instead of terminal at the reconciler, which is where "I noticed" and "she hid it from him"
        // were killing otherwise good beats. They forbid only UNFOUNDED versions: a resolved Perception branch requires
        // exactly the noticing (or concealment) named here, so an unconditional prohibition made that contract
        // unsatisfiable and the extractor could never confirm it (DRAMA-EXT-001 outcomeUnconfirmed).
        "a character noticing something the beat did not establish (unfounded noticing; the resolved perception is exempt)",
        "a character hiding what they know that the beat did not establish (unfounded concealment; the resolved perception is exempt)",
        "a discovery of the affair that the beat did not establish (unfounded discovery; the resolved perception is exempt)",
        "a confession of the affair that the beat did not establish (unfounded confession; the resolved disclosure is exempt)",
    ];
    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);

        var derived = await AgendaPropensityDerivation.LoadAsync(connection, ct).ConfigureAwait(false);

        var entries = new List<ContentPackEntry>(Specs.Count);
        foreach (var spec in Specs)
        {
            entries.Add(Storylet(spec, RequirePropensity(spec, derived)));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    /// <summary>
    /// The generated CEL for one beat, read from the stat mappings of the semantic event it enacts. A beat with no
    /// semantic event (the travel beat) has no check and therefore no propensity; a beat whose event has no stat mapping
    /// fails by name instead of falling back to a constant.
    /// <para>
    /// <b>F-003 route 1 (operator ruling 2026-11-29; AWARENESS-PROFILES-FIT S3.4/S4.2).</b> A HUSBAND perception beat is a
    /// noticing decision, and the legacy mapping gives its event a DESIRE predictor (<c>sex.libido</c>) that is not the
    /// gate the awareness model names. The perceiver's ABILITY to notice — <c>disposition.perceptiveness</c> AND
    /// <c>disposition.attentiveness</c> ("both gate the draw"; a single-dimension read just moves the blind spot) —
    /// replaces that one term; the event's OTHER legacy predictors are kept. Scope is what the measurement found: a
    /// husband-initiated Perception-class beat whose derived propensity reads <c>sex.libido</c> (<c>husband.watchful</c>,
    /// <c>husband.games</c>). Nothing else changes, and a beat whose event does not map libido keeps its derivation
    /// untouched.
    /// </para>
    /// </summary>
    private static string? RequirePropensity(
        AgendaSpec spec,
        IReadOnlyDictionary<string, AgendaPropensityDerivation.EventPropensity> derived)
    {
        if (spec.SemanticEvent is null)
        {
            return null;
        }

        if (!derived.TryGetValue(spec.SemanticEvent, out var propensity))
        {
            throw new DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Agenda beat '{spec.EntryId}' names semantic event '{spec.SemanticEvent}', which is not a legacy "
                + "semantic event and has no RPThemeSemanticStatMappings row. A beat's propensity is derived from the "
                + "event it enacts; there is no constant fallback.");
        }

        if (string.Equals(spec.Role, "husband", StringComparison.Ordinal)
            && IsPerceptionBeat(spec)
            && propensity.Terms.Any(term => string.Equals(term.Dimension, "sex.libido", StringComparison.Ordinal)))
        {
            propensity = propensity.Replacing(
                "sex.libido",
                new AgendaPropensityDerivation.Term("disposition.perceptiveness", 1),
                new AgendaPropensityDerivation.Term("disposition.attentiveness", 1));
        }

        // C5 (2026-12-01): THE BRAG IS THE LEAK OF HIS DISCRETION. B4 measured that no storylet read the other man's
        // discretion, so a guarded man and a careless one let things slip at the same rate. One appended term under the
        // derivation's own mean rule: a low-discretion man is likelier to say too much.
        if (string.Equals(spec.EntryId, "om.brag", StringComparison.Ordinal))
        {
            propensity = propensity.WithTerm(new AgendaPropensityDerivation.Term("disposition.discretion", -1));
        }

        return propensity.CelFor(spec.Role);
    }

    /// <summary>True when the beat's agenda tag declares a Perception decision (the noticing family).</summary>
    private static bool IsPerceptionBeat(AgendaSpec spec)
        => AgendaOutcomes.TryGetValue(spec.Agenda, out var outcome) && outcome.Class == OutcomeClass.Perception;

    /// <summary>
    /// F-003 route 2 (operator ruling 2026-11-29): a HUSBAND's non-landing perception renders the preset's explain-away,
    /// never the flat null. Scoped to the husband (his awareness model is the one F-003 measured); a concealment keeps the
    /// concealment-holds sentence, which <see cref="BranchWording"/> decides.
    /// </summary>
    private static bool ExplainAwayMiss(AgendaSpec spec, OutcomeClass outcomeClass)
        => outcomeClass == OutcomeClass.Perception
            && string.Equals(spec.Role, "husband", StringComparison.Ordinal);

    /// <summary>
    /// The outcome every agenda beat declares, keyed by its agenda tag rather than authored beat by beat, so the taxonomy is
    /// one reviewable table. The two beats whose decision is not the generic "does the agenda event happen" shape author
    /// their checks directly: <c>agenda:keep-distance</c> is a temptation with two authored decisions
    /// (<see cref="KeepDistanceChecks"/>), and the approach beat has no check at all.
    /// <para>
    /// I-01: without an outcome a beat has nothing to decide. The director plans no check, the state cannot change, and the
    /// story can only describe atmosphere however well it does it. Each beat gets one check with two branches: the fact it
    /// can produce, and the consequence of it not landing - §11.6's "resisted is the refuse outcome, its consequences are
    /// committed and the story continues from them".
    /// </para>
    /// </summary>
    private static readonly IReadOnlyDictionary<string, (string FactTypeId, OutcomeClass Class)> AgendaOutcomes =
        new Dictionary<string, (string, OutcomeClass)>(StringComparer.Ordinal)
        {
            ["agenda:attention-seeking"] = ("desire-spoken", OutcomeClass.Disclosure),
            ["agenda:pursue"] = ("desire-spoken", OutcomeClass.Disclosure),
            ["agenda:brag"] = ("desire-spoken", OutcomeClass.Disclosure),
            ["agenda:more-time"] = ("asked", OutcomeClass.Disclosure),
            ["agenda:claim"] = ("asked", OutcomeClass.Disclosure),
            ["agenda:confront"] = ("asked", OutcomeClass.Disclosure),
            ["agenda:confess"] = ("told", OutcomeClass.Disclosure),
            ["agenda:couple-time"] = ("told", OutcomeClass.Disclosure),
            ["agenda:encourage"] = ("told", OutcomeClass.Disclosure),
            ["agenda:gossip"] = ("told", OutcomeClass.Disclosure),
            ["agenda:opportunity"] = ("stepped-out", OutcomeClass.Presence),
            ["agenda:conceal"] = ("hides-knows", OutcomeClass.Perception),
            ["agenda:watchful"] = ("noticed", OutcomeClass.Perception),
            ["agenda:socialize"] = ("noticed", OutcomeClass.Perception),
            ["agenda:games"] = ("noticed", OutcomeClass.Perception),
            ["agenda:befriend"] = ("noticed", OutcomeClass.Perception),
            ["agenda:drink"] = ("noticed", OutcomeClass.Perception),
            ["agenda:host"] = ("noticed", OutcomeClass.Perception),
            ["agenda:retire"] = ("noticed", OutcomeClass.Perception),
            ["agenda:look-after-self"] = ("noticed", OutcomeClass.Perception),
            ["agenda:back-off"] = ("noticed", OutcomeClass.Perception),
        };

    private static IReadOnlyList<StoryletCheck> OutcomesFor(AgendaSpec spec, string? propensity)
    {
        // The approach beat is a TRAVEL beat: whether the other man crosses the house is not a dramatic uncertainty, so
        // it decides nothing and simply commits the move (and the presence fact) as an engine effect. This also keeps it
        // out of the check stream, so it cannot consume the draw of the beat it makes eligible.
        if (string.Equals(spec.EntryId, ApproachEntryId, StringComparison.Ordinal))
        {
            return [];
        }

        if (propensity is null)
        {
            throw new DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Agenda beat '{spec.EntryId}' has a check but no generated CEL propensity. Every agenda beat decides "
                + "whether its own intention lands, so no beat may fall back to another beat's question (no shared "
                + "need.attention default).");
        }

        // The keep-distance family is a TEMPTATION, and both variants author the same two decisions: she closes the
        // distance (lands) or she keeps it (falls-flat). It is not the generic "the agenda event happens" check, so the
        // tag table does not describe it.
        if (string.Equals(spec.Agenda, "agenda:keep-distance", StringComparison.Ordinal))
        {
            return KeepDistanceChecks(spec, propensity);
        }

        if (!AgendaOutcomes.TryGetValue(spec.Agenda, out var outcome))
        {
            throw new DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Agenda beat '{spec.EntryId}' has agenda tag '{spec.Agenda}' with no declared outcome; every agenda beat "
                + "must be able to decide something (I-01).");
        }

        var facts = LandsFacts(spec, outcome.FactTypeId);

        // A principal's refusals are read by their arc milestone; a background agenda's cannot be, because the arcs bind
        // only the principals. The refusal fact is still committed for every agenda beat, so the background attempts are
        // readable in the same stream even though no arc owns them.
        return
        [
            new StoryletCheck(
                "beat",
                outcome.Class,
                spec.Role,
                propensity,
                [
                    new StoryletOutcome(
                        "lands",
                        [.. facts, $"add(agent({spec.Role}).affect.tension, 2)"],
                        new OutcomeContract([spec.Description], []),
                        false),
                    new StoryletOutcome(
                        "falls-flat",
                        [
                            // W3: the rebuff is an event with the same shape on every agenda beat. One type
                            // (advance-refused) names the actor, the counterpart and the agenda tag, so the failure is
                            // readable by the arc that owns the actor and by the background beats that react to it.
                            // Privacy matches the lands fact: an agenda attempt is private to the pair.
                            $"fact('advance-refused', {{a: {spec.Role}, b: {spec.Partner}, "
                            + $"beat: '{spec.Agenda}'}}, channel: 'Private')",
                            $"add(agent({spec.Role}).affect.tension, 4)",
                            $"add(agent({spec.Role}).affect.confidence, -2)",
                        ],
                        // The branch must state the decision the dice made, in wording that agrees with the class clause
                        // the contract builder writes. Only an attempt class says "the attempt is made and it goes
                        // nowhere" (live DRAMA-VER-001: "the attempt lands on nobody" was satisfied by writing no
                        // attempt at all). A Perception branch is not an attempt - a non-landing perception means the
                        // perceiver does not notice and the concealment holds - and a Presence branch means the
                        // character is not present. See BranchWording for the one table both sides read.
                        // F-003 route 2: a HUSBAND's missed perception renders the explain-away, not a flat null.
                        new OutcomeContract(
                            [BranchWording.FallsFlatMustInclude(outcome.Class, facts, 1, ExplainAwayMiss(spec, outcome.Class))],
                            []),
                        false),
                ]),
        ];
    }

    /// <summary>
    /// <c>wife.keep-distance</c> and its witnessed variant: the TEMPTATION. Dean is near and she can close the distance
    /// or keep it; the check decides which from her stats, and the branches are her decision, not an instruction she
    /// obeys.
    /// <para>
    /// <c>lands</c> is the crossing: she closes the distance. <c>falls-flat</c> is not a failed attempt by someone else -
    /// it is her choosing to keep away, and the authored clause says so. The witnessed variant carries the same decision
    /// with the concealment in the action and in both branches (Ken is in the room and must not see it); its third role
    /// makes the engine require all three co-present, which is the whole difference between the two storylets.
    /// </para>
    /// <para>
    /// The landed fact is <c>tension-spike</c> (Crossing, "a sudden spike of romantic or sexual tension"): closing the
    /// distance is the moment the pull between them stops being theoretical. The refusal branch keeps the agenda
    /// family's canonical <c>advance-refused</c>, so the rebuff is still readable by arc.affair's refused milestone and
    /// by the beats that react to a refusal.
    /// </para>
    /// </summary>
    private static IReadOnlyList<StoryletCheck> KeepDistanceChecks(AgendaSpec spec, string propensity)
    {
        var witnessed = spec.Observer is not null;
        // The check is "does she cross / does she allow it", so its propensity must read WILLINGNESS as well as
        // appetite. The derived part (the semantic event's own dimensions) describes effects, and an effect cannot be
        // its own cause: it never names the line she has drawn or what crossing it costs her. The curated resistance
        // term is added here, on top of the generator's derived appetite term, as a documented mean - see
        // WillingnessAwareCrossingPropensity.
        var crossingPropensity = WillingnessAwareCrossingPropensity(propensity, spec.Role, spec.Partner);
        var landsClause = witnessed
            ? "She chooses to close the distance without letting Ken see it: she wants him, the reasons she keeps away "
              + "have gone quiet, and nothing shows."
            : "She chooses to close the distance: she wants him, and the reasons she keeps away have gone quiet.";
        var fallsFlatClause = witnessed
            ? "She feels the pull and chooses to keep her distance; she does not close it, so there is nothing for Ken "
              + "to see, and the moment passes unremarked."
            : "She feels the pull and chooses to keep her distance: her reasons hold and she stays where she is.";

        return
        [
            new StoryletCheck(
                "beat",
                OutcomeClass.Crossing,
                spec.Role,
                crossingPropensity,
                [
                    new StoryletOutcome(
                        "lands",
                        [
                            "fact('tension-spike', {a: wife, b: other}, channel: 'Private')",
                            "add(agent(wife).affect.arousal, 2)",
                        ],
                        new OutcomeContract([landsClause], []),
                        false),
                    new StoryletOutcome(
                        "falls-flat",
                        [
                            "fact('advance-refused', {a: wife, b: other, beat: 'agenda:keep-distance'}, "
                            + "channel: 'Private')",
                            // REFUSAL-WEAR (2026-11-22): the +4 tension a refusal costs is no longer written here.
                            // The refusal's affect cost (+4 tension / +3 thrill / +2 arousal), its decay back to her
                            // pre-refusal baseline and the pair's wear are ONE engine rule (BeatBookkeeping), so every
                            // refused crossing — this beat, a ladder rung, a theme spark — raises her the same way and
                            // is journaled by the same delta. Writing it here too would double the tension on this one
                            // family and leave the others at zero.
                            "add(agent(wife).affect.confidence, -2)",
                        ],
                        // A non-landing ATTEMPT branch's contract carries the qualified attempt, not the situation
                        // sentence (ContractBuilder replaces the success action there), so the branch states the
                        // situation itself and then her choice. Without it the writer would know only that the line
                        // held, not what she was standing in.
                        new OutcomeContract([spec.Description, fallsFlatClause], []),
                        false),
                ]),
        ];
    }

    /// <summary>
    /// The resistance value below which the appetite gate is fully open, and the value above which it is fully shut.
    /// <para>
    /// <c>resistance = ((boundaryFirmness / 100) + (conscience / 100)) / 2</c>, i.e. the average of the line she has
    /// drawn and her conscience - 0 is a wife with neither and 1 is a wife whose line and conscience are absolute.
    /// The gate is a THRESHOLD, not a weight: at and below <see cref="CrossingGateLowResistance"/> the derived appetite
    /// is passed through untouched; at and above <see cref="CrossingGateHighResistance"/> it is shut to zero.
    /// </para>
    /// <para>
    /// The values are chosen from the three acceptance profiles (the nymphomaniac is a genesis draw from her two
    /// presets; the middle and the loyal wife are pinned to the dimensions the measurement's brief names):
    /// <list type="bullet">
    /// <item><b>loyal</b> (<c>wife.devoted</c> + <c>sexself.low-libido</c>, boundary 90, conscience 95) averages 0.925.
    /// Above the 0.90 high band, so the gate is shut at the start of the night; the shipped drift (-1 boundary and
    /// -0.5 conscience per story hour) lowers the average only to about 0.86 across 30 beats, so the gate stays at or
    /// below 0.12 and the propensity never approaches the 0.5 crossing threshold. The door is not removed - it is
    /// closed and only begins to crack near the end of the night.</item>
    /// <item><b>middle</b> (boundary 55, conscience 60) averages 0.575: just above the 0.55 low band, so the gate is
    /// ~0.93 at the start and opens fully as the drift takes the average below 0.55 (about eleven 18-minute beats).
    /// Combined with the appetite that rises as tension accumulates, that is where the crossover tips inside the
    /// 6-12 beat window instead of being averaged away.</item>
    /// <item><b>nymphomaniac</b> (<c>sexself.high-libido</c> + <c>wife.uninhibited</c>, boundary at most 15 when drawn
    /// from the preset, conscience drawn from 10-85) averages at most 0.50: at or below the low band, so the gate is
    /// fully open and her appetite is unblocked.</item>
    /// </list>
    /// The band is 0.35 of resistance, which is the average moving by 35 points (70 points of boundary+conscience)
    /// while it is being judged. That is the same width as the old mean's judgement only in range; the response is
    /// multiplicative and therefore several times steeper around the tipping point, and it is a shut gate rather than
    /// a shifted average at either end.
    /// </para>
    /// </summary>
    internal const string CrossingGateLowResistance = "0.55";

    /// <summary>The resistance value at and above which the appetite gate is fully shut (no appetite passes).</summary>
    internal const string CrossingGateHighResistance = "0.90";

    /// <summary>
    /// The crossing-family propensity for the temptation beats: a CURATED extension of the generated one.
    /// <para>
    /// The generator derives an agenda check's propensity from the semantic event's stat mappings. That derivation says
    /// which dimensions the EVENT MOVES, i.e. its effects; it cannot name the event's CAUSES. For an ordinary agenda the
    /// event is the goal and the effect dimensions are a reasonable proxy. For "does she close the distance / allow it"
    /// the causes include two dimensions the mapping never touches: the line she has drawn
    /// (<c>disposition.boundaryFirmness</c>) and what crossing it costs her (<c>disposition.conscience</c>). A wife who
    /// never crosses therefore used to keep both at their baseline while the check read only appetite - the state could
    /// not move toward willingness (session 3d22aa48: conscience 96.6 -> 96.6, boundaryFirmness 90.0 -> 90.0 across
    /// twelve beats).
    /// </para>
    /// <para>
    /// The combination is a GATE on the appetite, stated exactly:
    /// <code>
    /// appetite   = the derived expression (unchanged, already clamped)
    /// resistance = ((agent(role).disposition.boundaryFirmness / 100)
    ///             + (agent(role).disposition.conscience / 100)) / 2
    /// gate(r)    = clamp(1 - (r - low) / (high - low), 0, 1)
    /// propensity = clamp(appetite * gate(resistance), 0, 1)
    /// </code>
    /// Full appetite below <c>low</c>, no appetite above <c>high</c>; the band is documented on
    /// <see cref="CrossingGateLowResistance"/>. The clamp is kept at both ends because <c>CheckResolver</c> requires
    /// the field in [0,1]. A loyal wife (boundary 90, conscience 95) is above the high band, so her gate starts shut;
    /// as exposure erodes both dimensions the resistance crosses the band and the same appetite the beat has always
    /// had is allowed through. That is the operator's "small crossover": a threshold that opens the door because her
    /// state moved, not a mean that shifts both profiles toward the middle and caps the result below the threshold.
    /// </para>
    /// <para>
    /// Scope: the family whose check IS the crossing decision - <c>wife.keep-distance</c> and
    /// <c>wife.keep-distance.witnessed</c>. The witnessed variant's derived appetite already carries one
    /// <c>(1 - conscience)</c> term (its semantic event, near-discovery, maps Loyalty decrease), so conscience carries
    /// extra weight there by construction; the curated gate is kept identical so both variants answer the same question.
    /// The escalation ladder's crossing rungs belong to the same family and read the same two dimensions with the same
    /// shape, but they carry their OWN band, authored for a different job: their gate is an eligibility threshold plus a
    /// weight on the rung's interest (a rung is a step in a causal chain, so a refusal must be ineligibility), so the band
    /// is 0.40-0.80 - below the devoted wife's 0.83-0.93 draw and above the middle profile's 0.575. See
    /// <c>LadderConverter.LadderWillingnessHighResistance</c> for the derivation. This converter's band is unchanged.
    /// </para>
    /// <para>
    /// <b>REFUSAL-WEAR &amp; NEGLECT-CRACK (2026-11-22): the gate is no longer only the resistance band.</b> The effective
    /// gate is <see cref="ResistanceGate.Apply"/>: the band above PLUS <c>min(dyad(wife, other).refusalWear / 100 x 0.5,
    /// 0.45)</c> and <c>min(agent(wife).need.attentionDeficit / 100 x 0.2, 0.20)</c>, clamped to 0.95. The measured devoted
    /// wife (resistance 0.894) had a base gate of 0.03, which is why every temptation refused; the wear she accrues by
    /// refusing and the deficit the oblivious husband builds are what can open it across a night (up to 0.65 with both
    /// caps, 0.95 only when the base band is open as well). The appetite is still the multiplier and is unchanged, so
    /// nothing about her character moved - only what the night has done to the pair.
    /// </para>
    /// </summary>
    private static string WillingnessAwareCrossingPropensity(string appetite, string role, string partner)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appetite);
        ArgumentException.ThrowIfNullOrWhiteSpace(role);
        ArgumentException.ThrowIfNullOrWhiteSpace(partner);

        // D-064 Task 2 (2026-11-26): RESISTANCE MUST BE REACHABLE. The gate compared the raw line against a fixed band, so a
        // devoted wife (boundary 90, conscience 95) sat at resistance exactly 0 and her ceiling was appetite x 0.65 - she could
        // not cross however the night went. The line is now read through her CURRENT state: arousal and intoxication erode it,
        // transiently, so she starts the next night at her seeded line. Both terms are 0-100, so the degradation is a few points
        // for a sober early beat and most of the line for a late, aroused one.
        var degrade = $"(0.35 * agent({role}).affect.arousal + 0.25 * agent({role}).affect.intoxication)";
        var boundary = $"max(0, agent({role}).disposition.boundaryFirmness - {degrade}) / 100";
        var conscience = $"max(0, agent({role}).disposition.conscience - {degrade}) / 100";
        var resistance = $"(({boundary} + {conscience}) / 2)";
        var gate = $"clamp(1 - ({resistance} - {CrossingGateLowResistance}) "
            + $"/ ({CrossingGateHighResistance} - {CrossingGateLowResistance}), 0, 1)";
        // REFUSAL-WEAR & NEGLECT-CRACK (2026-11-22): the effective gate adds the pair's wear (cap +0.45) and her
        // attention deficit (cap +0.20) to the base band and clamps the sum to 0.95 — one shared expression, see
        // ResistanceGate. The appetite is still multiplied by it, so a devoted wife whose base gate is shut by her own
        // line can be worn down across a night of refusals and an inattentive husband, but never to a certainty.
        return $"clamp(({appetite}) * {ResistanceGate.Apply(gate, role, partner)}, 0, 1)";
    }

    /// <summary>
    /// The fact an agenda beat commits when it lands. Most are the pair as written (actor, partner), but three events are
    /// named by WHAT happened rather than by who moved, and one is the canonical dyad:
    /// <list type="bullet">
    /// <item><c>wife.couple-time</c> is the wife's recommitment, so it writes <c>loyalty-reaffirmed</c> (arc.affair's
    /// recommitment milestone) instead of an ordinary disclosure.</item>
    /// <item><c>wife.conceal</c> is a lie told to the husband, so it writes <c>lied</c> beside the concealment fact
    /// (arc.affair's lie milestone had no storylet source).</item>
    /// <item><c>wife.confess</c> writes <c>confessed</c> as well as <c>told</c>: the disclosure and the confession are the
    /// same beat, and the arc milestone reads the narrower fact.</item>
    /// <item><c>desire-spoken</c> is keyed by the dyad in (wife, other) order whichever of the two voiced it - the same
    /// convention the arc and every theme.public-discovery gate already read.</item>
    /// </list>
    /// </summary>
    private static IReadOnlyList<string> LandsFacts(AgendaSpec spec, string factTypeId)
    {
        if (spec.EntryId == "wife.couple-time")
        {
            return ["fact('loyalty-reaffirmed', {a: wife, b: husband}, channel: 'Private')"];
        }

        if (spec.EntryId == "wife.conceal")
        {
            return
            [
                "fact('hides-knows', {a: wife, b: husband}, channel: 'Private')",
                "fact('lied', {a: wife, b: husband}, channel: 'Private')",
            ];
        }

        if (spec.EntryId == "wife.confess")
        {
            return
            [
                "fact('told', {a: wife, b: husband}, channel: 'Private')",
                // THE CHEATING GRADIENT (2026-11-23): her confession carries HOW MUCH of a betrayal the night was, so a
                // confession about a blowjob records the blowjob's weight (45) instead of the binary "cheated". The
                // commit-stage BetrayalPass adds the band and the act in words; the dimension is the monotonic highest
                // weight she has committed (0 when nothing happened, in which case the beat is not eligible anyway).
                "fact('confessed', {a: wife, b: husband, gravity: agent(wife).betrayalGravity}, channel: 'Private')",
            ];
        }

        if (spec.EntryId == "husband.confront")
        {
            // D-124 / D-090 (C3, 2026-12-01): the confrontation IS the stance change, so the beat that shows it records
            // it. The 2026-11-28 landing wrote this fact into the pack only (never the converter), so the pack
            // regeneration of 2026-11-30 dropped it and the night's stance record lost its one non-unaware writer — D-149.
            return
            [
                "fact('asked', {a: husband, b: wife}, channel: 'Private')",
                "fact('husband-stance', {a: husband, b: wife, stance: 'confronts', source: 'prose', "
                + "knownToWife: 'true'}, channel: 'Private')",
            ];
        }

        if (string.Equals(factTypeId, "desire-spoken", StringComparison.Ordinal))
        {
            return ["fact('desire-spoken', {a: wife, b: other}, channel: 'Private')"];
        }

        return [$"fact('{factTypeId}', {{a: {spec.Role}, b: {spec.Partner}}}, channel: 'Private')"];
    }

    /// <summary>
    /// The effects that make an approach beat an approach: the beat's own declared movement. The other man's
    /// <c>om.opportunity</c> also commits the presence fact the beat is (it has no check to decide one); the husband's
    /// four approach beats keep their checks, so they declare only the movement. <c>move_to</c> is a no-op when the two
    /// are already in the same room, and the director reads it as the declaration that makes an otherwise
    /// <c>presence:&lt;role&gt;</c>-ineligible beat playable (ARCHITECTURE-V2 section 16.1 rule 3).
    /// </summary>
    private static IReadOnlyList<string> ApproachEffects(AgendaSpec spec)
    {
        if (string.Equals(spec.EntryId, ApproachEntryId, StringComparison.Ordinal))
        {
            return ["move_to('other', 'wife')", "fact('stepped-out', {a: other}, channel: 'Public')"];
        }

        // The temptation family gathers through its own declared movement (see TemptationGather): the spark cannot be
        // gated on the co-presence it exists to create. The witnessed variant keeps the same gather; its third role is
        // still required to be in the room.
        if (string.Equals(spec.Agenda, "agenda:keep-distance", StringComparison.Ordinal))
        {
            return [TemptationGather];
        }

        if (HusbandApproachEntryIds.Contains(spec.EntryId))
        {
            return ["move_to('husband', 'wife')"];
        }

        // The other man's approach beats use the SAME declared movement (and therefore the same gather target, arrival
        // recording, and walk-in contract clause) as the husband's; only the role differs. They also commit the same
        // `stepped-out {a: other}` trace om.opportunity commits: the approach IS a step out to her, and the
        // brief-disappearance theme chain reads that fact as its trigger. Without it the four new movers pre-empt
        // om.opportunity (which is `not together`-gated) and the theme becomes unreachable - the measured regression on
        // b1bbb61c: own-theme eligible in 1/5 seeds, the other 4 failing `preconditions` because no stepped-out exists.
        if (OtherApproachEntryIds.Contains(spec.EntryId))
        {
            return
            [
                "move_to('other', 'wife')",
                "fact('stepped-out', {a: other}, channel: 'Public')",
            ];
        }

        return [];
    }

    /// <summary>
    /// The beat's situation interest: the temptation family reads arousal, privacy and attraction; the circling family is
    /// capped; everything else keeps its authored constant (8, or the approach beat's 9).
    /// </summary>
    private static string InterestFor(AgendaSpec spec)
    {
        if (string.Equals(spec.Agenda, "agenda:keep-distance", StringComparison.Ordinal))
        {
            return TemptationInterest(spec.Role, spec.Partner, witnessed: spec.Observer is not null);
        }

        if (CirclingEntryIds.Contains(spec.EntryId))
        {
            return CirclingInterest;
        }

        // C5 (2026-12-01): THE OTHER MAN'S OWN CHARACTER REACHES HIS OWN AGENDA (B4 measured his om.* interests as flat
        // constants, and B3's red showed a nice-guy and a dominant man offered the same night). Each formula reads the
        // dims the act is about, and where the act concerns the pair or the husband it also reads the ORIGIN-SEEDED dyad
        // (familiarity/access/stakes on the wife dyad, trust on the husband dyad) — the one channel that makes "how they
        // know each other" change the night (F-003's origin route, the program's C5). Floors stay above the routine
        // agenda's 8 where the beat must compete with it and below the charged escalation family's 12-44.
        switch (spec.EntryId)
        {
            case "om.opportunity":
                // The travel beat must still win the apart comparison (its own note: above the routine 8, below 12-44).
                return "clamp(9 + 8 * (agent(other).drive.pursuit / 100)"
                    + " + 5 * (agent(other).disposition.assertiveness / 100)"
                    + " + 5 * (dyad(other, wife).familiarity / 100), 0, 30)";
            case "om.flirt":
                return "clamp(4 + 14 * (agent(other).disposition.assertiveness / 100)"
                    + " + 7 * (agent(other).drive.pursuit / 100)"
                    + " + 5 * (dyad(other, wife).access / 100), 0, 31)";
            case "om.pursue":
                return "clamp(4 + 15 * (agent(other).drive.pursuit / 100)"
                    + " + 8 * (agent(other).disposition.selfRegard / 100), 0, 28)";
            case "om.claim":
                return "clamp(3 + 13 * (agent(other).disposition.assertiveness / 100)"
                    + " + 8 * (agent(other).disposition.selfRegard / 100), 0, 25)";
            case "om.proposition":
                return "clamp(4 + 12 * (agent(other).drive.pursuit / 100)"
                    + " + 6 * (dyad(other, wife).stakes / 100), 0, 22)";
            case "om.befriend":
                // The husband-facing beat: the origin's trust in the husband is exactly what decides whether he can.
                // The husband-facing beat binds other+husband, so the only dyad its CEL may read is that pair: the
                // origin's trust in the husband is exactly what decides whether he can talk to him like a person.
                return "clamp(3 + 10 * (agent(other).disposition.warmth / 100)"
                    + " + 12 * (dyad(other, husband).trust / 100), 0, 25)";
            case "om.back-off":
                return "clamp(3 + 12 * (1 - agent(other).disposition.assertiveness / 100)"
                    + " + 8 * (1 - agent(other).drive.pursuit / 100), 0, 23)";
            default:
                return spec.Interest;
        }
    }

    private static ContentPackEntry Storylet(AgendaSpec spec, string? propensity)
    {
        var roles = new List<StoryletRole>
        {
            new(spec.Role, "true", true, 0),
            new(spec.Partner, "true", true, 1),
        };

        // The observer is a rendering role, not a read-only reference: staging him is what makes the engine apply
        // ARCHITECTURE-V2 16.1 rule 3 (every bound role co-present) and what puts him in the scene the writer renders.
        if (spec.Observer is not null)
        {
            roles.Add(new StoryletRole(spec.Observer, "true", true, 2));
        }

        // D-154 (2026-12-01): om.claim asks her in front of her husband and pushes him ("Ask her to choose, and push
        // the husband while he is at it"), so the beat binds him: the D-154 accepted-gate names him, and the placement
        // gate requires him in the beat's room. He is NOT a rendering position - the beat's positions stay the other man
        // and the wife, and the scene render stages him because he is in the room (the step-6 shape the writer already
        // produced: "Ask me," Ken said).
        if (string.Equals(spec.EntryId, "om.claim", StringComparison.Ordinal))
        {
            roles.Add(new StoryletRole("husband", "true", false, 2));
        }

        // EROTIC-ARC PHASE 3 (2026-12-02): the tender claim re-declares the base's accepted-gate, and that gate names the
        // husband, so this row must bind him too (a gate that names an unbound role is DRAMA-CEL-003 at selection). He is
        // NOT a rendering position: the beat's positions stay the other man and the wife, and the scene stages him because
        // he is in the room — the same shape as om.claim.
        if (string.Equals(spec.EntryId, "om.claim.tender", StringComparison.Ordinal))
        {
            roles.Add(new StoryletRole("husband", "true", false, 2));
        }

        var payload = new Storylet(
            Initiator: new StoryletInitiator(spec.Role, null),
            // The intention is the initiator's (V-004/NS-2). Its strength is the salience term selection reads; the
            // generated per-beat CEL propensity is what decides the branch.
            Intention: new StoryletIntention(
                $"agent({spec.Role}).need.attention >= 0",
                $"agent({spec.Role}).need.attention"),
            Roles: roles,
            Preconditions: PreconditionsFor(spec),
            Interest: InterestFor(spec),
            Tags: [spec.Agenda],
            Checks: OutcomesFor(spec, propensity),
            // The other man's approach beat is the one om storylet that can close the distance: it moves him to wherever
            // the wife currently is, so the together-gated beats can become eligible. It has no check (see OutcomesFor),
            // so the fact it would otherwise decide with a draw is committed directly. The husband's approach beats
            // declare the same move in the other direction (ApproachEffects), so they can fire from another room and
            // commit the walk-in instead of teleporting him or leaving him stranded (session 3d22aa48).
            Effects: ApproachEffects(spec),
            Contract: new StoryletContract(
                string.Equals(spec.EntryId, "bg.notice", StringComparison.Ordinal)
                    ? [spec.Description, NoticeClause]
                    : [spec.Description],
                string.Equals(spec.EntryId, "bg.notice", StringComparison.Ordinal)
                    ? [.. BeatProhibitions, NoticeProhibition]
                    : BeatProhibitions,
                "Stop when the moment has passed.",
                []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(10, 25),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 3),
            Cooldown: new StoryletCooldown(null, 1, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            spec.EntryId,
            "Global",
            spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "CONTENT-S2.md",
                $"section 3.3 {spec.EntryId}; semantic-event {spec.SemanticEvent ?? "(none: travel beat)"}")),
            MigrationCommon.Serialize(payload));
    }
}
