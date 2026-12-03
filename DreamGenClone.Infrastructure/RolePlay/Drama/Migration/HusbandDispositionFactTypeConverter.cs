using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// HUSBAND-DISPOSITION (2026-11-21): the three facts the husband's two new dispositions need.
/// <list type="bullet">
/// <item><c>facilitated {a, b, what, mode}</c> — the husband ACTED to make it happen. <c>a</c> is the husband, <c>b</c>
/// is who it was for (the role label <c>wife</c>), <c>what</c> one of the seven facilitator acts
/// (<c>stay-the-night</c>, <c>retire-early</c>, <c>give-the-room</c>, <c>encourage-him</c>, <c>look-away</c>,
/// <c>arrange-to-watch</c>, <c>ask-for-it</c>) and <c>mode</c> how visible it was designed to be
/// (<c>suggested</c> / <c>arranged</c> / <c>watched</c> / <c>asked</c>).</item>
/// <item><c>humiliation {a, b, kind, what}</c> — the husband was degraded. <c>a</c> is who did it (the wife, or the other
/// man), <c>b</c> the husband, <c>kind</c> the register (<c>mild</c> / <c>extreme</c>) and <c>what</c> the act
/// (<c>thank-him</c>, <c>compare</c>, <c>make-him-wait</c>, <c>watch-and-dismiss</c>, <c>tell-him</c>).</item>
/// <item><c>encouragement-known {a, b}</c> — the wife has LEARNED that he wants it. It writes her belief (Influence on
/// <c>b</c>), and it is written only by the beat that tells her; nothing else makes her know, so the asymmetry can
/// persist for a whole night.</item>
/// </list>
/// <para>
/// <b>The channel is the knowledge mechanism.</b> A Private/Backstory fact is perceived by the agents its args NAME
/// (<c>ViewBuilder.Perceives</c>/<c>StateCommitter.NamedAgents</c>), so <c>facilitated</c> deliberately does NOT carry the
/// wife's agent id: <c>b</c> is the role label <c>wife</c> as Text, not an Agent arg. If it named her, his own record of
/// arranging it would appear in her prompt and requirement 4's belief would be redundant. She perceives the ACT when the
/// prose shows it (the facilitator beats bind her but give her no position, so her prompt carries neither his contract
/// nor his private fact); what she may not have is the MOTIVE, and the motive is the <c>encouragement-known</c> belief.
/// </para>
/// <para>
/// <b>Never extracted.</b> All three are <c>Texture</c> and the hints say so: a prose-originated <c>facilitated</c> would
/// let the writer invent an arrangement the plan did not decide, and a prose-originated <c>encouragement-known</c> would
/// hand the wife the motive without the beat that reveals it. <c>humiliation</c> is authored too: its register is chosen
/// from the husband's state (<c>disposition.humiliation</c>), not guessed from prose.
/// </para>
/// </summary>
public static class HusbandDispositionFactTypeConverter
{
    internal const string FacilitatedId = "facilitated";
    internal const string HumiliationId = "humiliation";
    internal const string EncouragementKnownId = "encouragement-known";

    /// <summary>The eight facilitator acts. One entry per act, so `what` is a closed vocabulary.</summary>
    internal static readonly IReadOnlyList<string> FacilitatorActs =
    [
        "stay-the-night", "retire-early", "give-the-room", "encourage-him",
        "look-away", "arrange-to-watch", "ask-for-it",
        // CUCKOLD COMPLETE (2026-11-23): the cuckold family has its own disclosure — his confession that he wants to be
        // left out of it (humiliate.admit-it) — and it is a facilitation in exactly this sense (he makes it possible), with
        // mode `asked` because it is the one that says the motive out loud.
        "admit-it",
    ];

    /// <summary>How visible the facilitation was designed to be. `asked` is the only one that names the motive out loud.</summary>
    internal static readonly IReadOnlyList<string> FacilitationModes =
    [
        "suggested", "arranged", "watched", "asked",
    ];

    /// <summary>
    /// The two humiliation registers the design defines, keyed off the husband's numbers: `humiliation` for the band and
    /// `humiliation - compersion` for the net desire that decides whether the extreme register is his.
    /// </summary>
    internal static readonly IReadOnlyList<string> HumiliationKinds = ["mild", "extreme"];

    /// <summary>The cuckold family's acts, in register order (CUCKOLD COMPLETE 2026-11-23 moved them to the family's own converter).</summary>
    internal static readonly IReadOnlyList<string> HumiliationActs =
    [
        "admit-it",
        "thank-him", "compare", "wait-in-the-hall",
        // EROTIC-ARC PHASE 3 (2026-12-02): the six opposed register rows. They write the same `humiliation` record with
        // their own `what`, so the register a beat took is readable downstream without a second fact type.
        "thank-him.grateful", "thank-him.resentful",
        "compare.proud", "compare.ashamed",
        "wait-in-the-hall.eager", "wait-in-the-hall.dreading",
        "listen-at-the-door", "watch-not-touch", "serve-them", "watch-and-dismiss", "tell-him", "told-blind",
    ];

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>(3)
        {
            Entry(
                FacilitatedId,
                "He made it happen",
                "The husband acted to bring the night about: `a` is the husband, `b` who it was for (the role label "
                + "`wife`), `what` one of `stay-the-night` / `retire-early` / `give-the-room` / `encourage-him` / "
                + "`look-away` / `arrange-to-watch` / `ask-for-it`, and `mode` how he did it (`suggested` / `arranged` / "
                + "`watched` / `asked`). It is HIS record: the wife does not perceive the fact, because whether she "
                + "knows he wants it is the `encouragement-known` belief.",
                [
                    new FactArg("a", FactArgType.Agent, true),
                    // Text, not Agent, on purpose: a named agent is a perceiver, and she must not perceive this.
                    new FactArg("b", FactArgType.Text, true),
                    new FactArg("what", FactArgType.Text, true),
                    new FactArg("mode", FactArgType.Text, true),
                ],
                "Never extracted. The facilitate.* beats write it (channel Private), the cuckold family's own disclosure "
                + "(humiliate.admit-it) writes it too, and the husband is the only agent it names. what is one of "
                + "stay-the-night | retire-early | give-the-room | encourage-him | look-away | arrange-to-watch | "
                + "ask-for-it | admit-it; mode is suggested | arranged | watched | asked. It is not a discovery and it is "
                + "not proof: it records what HE did, not what she knows."),
            Entry(
                HumiliationId,
                "He was degraded",
                "The husband was humiliated: `a` is who did it (the wife, or the other man), `b` the husband, `kind` the "
                + "register (`mild` = compared, made to wait, thanked-her-way or told; `extreme` = denial, dismissal, "
                + "listening, being made to serve or the deliberate telling) and `what` the act (`thank-him`, `compare`, "
                + "`wait-in-the-hall`, `listen-at-the-door`, `watch-not-touch`, `serve-them`, `watch-and-dismiss`, "
                + "`tell-him`, `told-blind`, and the six opposed register rows `compare.proud` / `compare.ashamed` / "
                + "`thank-him.grateful` / `thank-him.resentful` / `wait-in-the-hall.eager` / `wait-in-the-hall.dreading`). "
                + "The family's disclosure, `admit-it`, is a `facilitated` act and writes no "
                + "humiliation: nothing has been done to him yet.",
                [
                    new FactArg("a", FactArgType.Agent, true),
                    new FactArg("b", FactArgType.Agent, true),
                    new FactArg("kind", FactArgType.Text, true),
                    new FactArg("what", FactArgType.Text, true),
                ],
                "Never extracted. The humiliate.* beats write it (channel Private): the husband perceives it, and so does "
                + "whoever did it (a = wife, or a = other). kind is mild | extreme and is chosen from BOTH of his numbers — "
                + "the humiliation band (26 mild, 56 extreme) and the net desire (humiliation - compersion >= 30 for the "
                + "extreme register, which is also earned by a committed mild act). EROTIC-ARC PHASE 3 adds the six opposed "
                + "register rows with their own what values (compare.proud, compare.ashamed, thank-him.grateful, "
                + "thank-him.resentful, wait-in-the-hall.eager, wait-in-the-hall.dreading), so which register the act took "
                + "is readable downstream. Whether the wife knows he WANTS it is a "
                + "separate belief (encouragement-known), never this fact."),
            EncouragementKnownEntry(),
        };

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    /// <summary>
    /// The one DISCLOSURE shape: the wife knows he wants it. Its Influence writes her belief at high confidence and its
    /// absence is the asymmetry — nothing else forms the belief, so it stays unknown until a beat tells her.
    /// </summary>
    private static ContentPackEntry EncouragementKnownEntry()
        => new(
            CatalogKinds.FactType,
            EncouragementKnownId,
            "Global",
            "She knows he wants it",
            "The wife has learned that the husband wants the arrangement, not merely tolerates it: `a` is the husband, `b` "
            + "the wife. It writes HER belief, and the commit's evidence stamp scores it as an OBSERVED event (confidence "
            + "0.9, level 2) because he said it to her. Three beats write it: `stag.propose` (the stag family's START, "
            + "before anything has happened — STAG START FIX 2026-11-24), `facilitate.ask-for-it` (the stag disclosure "
            + "once it is under way) and `humiliate.admit-it` (the cuckold admission — he tells her he wants to be left out "
            + "of it). CUCKOLD COMPLETE (2026-11-23) added the second writer so theme 7's deliberate register can start from "
            + "his own confession rather than from the stag family's encouragement band. The husband perceives it too, "
            + "because he was there; without it she does not know, and the night can run its whole length that way.",
            MigrationCommon.Source(
                new SourceItem("generated", "HUSBAND-DISPOSITION", "2026-11-21 " + EncouragementKnownId)),
            MigrationCommon.Serialize(new FactType(
                FactCategory.Texture,
                FactObservability.Observable,
                OutcomeClass.Perception,
                [
                    new FactArg("a", FactArgType.Agent, true),
                    new FactArg("b", FactArgType.Agent, true),
                ],
                Effects: [],
                Influence:
                [
                    new FactInfluence(
                        "b",
                        ["believe(perceiver, fact('encouragement-known', {a: a, b: b}), value: true, "
                         + "confidence: 0.9, level: 2, pretence: '')"]),
                ],
                MilestoneCandidate: false,
                ExtractionHint:
                    "Never extracted. Three beats write it (channel Private): stag.propose (the stag START, before any "
                    + "intimacy) writes it with `accepted`; facilitate.ask-for-it (the stag disclosure) and "
                    + "humiliate.admit-it (the cuckold admission) write it on the same line as their `facilitated` fact, "
                    + "because in all three he says it out loud, so she learns it. Its influence forms her belief; without "
                    + "the fact there is no belief and she does not know. a is the husband, b the wife.")));

    private static ContentPackEntry Entry(
        string entryId,
        string title,
        string description,
        IReadOnlyList<FactArg> args,
        string extractionHint)
        => new(
            CatalogKinds.FactType,
            entryId,
            "Global",
            title,
            description,
            MigrationCommon.Source(
                new SourceItem("generated", "HUSBAND-DISPOSITION", "2026-11-21 " + entryId)),
            MigrationCommon.Serialize(new FactType(
                FactCategory.Texture,
                FactObservability.Observable,
                OutcomeClass.Disclosure,
                args,
                Effects: [],
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint: extractionHint,
                PresenceEffect: null)));
}
