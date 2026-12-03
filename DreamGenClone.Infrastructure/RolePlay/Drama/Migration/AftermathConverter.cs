using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// EROTIC-ARC PHASE 2 (2026-12-02, EROTIC-ARC-PLAN.md §4 Phase 2): THE AFTERMATH HAS ITS OWN BEATS.
/// <para>
/// <b>The gap the family closes.</b> A night could end AT the act: the ladder crossed, the finish closed the encounter, and
/// nothing afterwards changed the marriage. The plan's Gap C is "the aftermath is thin — nights end at or near the act; no
/// beat family changes the marriage afterwards", and its Phase 2 asks for a post-crossing family that decides what the
/// night LEAVES: he is glad for her, he regrets it, she justifies it to herself, or the two of them say the new terms out
/// loud. Each beat writes one <c>aftermath</c> record (its <c>kind</c>) and moves the marriage — the husband/wife dyad's
/// trust and his confidence or tension — so a later beat, and the reader, can see what the night did to them.
/// </para>
/// <para>
/// <b>Why the family is the husband's POV.</b> EROTIC-ARC-PLAN §11 records where item 2 (his experience) actually lives:
/// the scene prompt forbids interiority (<c>DramaScenePromptBuilder</c>'s charter), and on a crossing <c>act.*</c> beat the
/// husband is not a rendering role at all, so his experience cannot be rendered on the crossing. It belongs here — so
/// <c>after.glad</c>, <c>after.regret</c> and <c>after.terms</c> bind him as a RENDERING role (the wife renders too; the
/// other man does not), and their contracts name his side of the beat in his own words. <c>after.justifies</c> is hers:
/// wife-only, no husband bound, because "she justifies it to herself" is her interior, not his.
/// </para>
/// <para>
/// <b>Gates: one landed crossing, one aftermath per kind, and his own numbers.</b> Every row requires a committed
/// <c>intimacy-step</c> (a crossing that actually landed — a refused beat writes none, D-122 4), requires that this
/// <c>kind</c> has not been written yet (<c>not exists(fact('aftermath', {a: wife, kind: …}))</c>, the one-shot shape the
/// family uses), and then reads state:
/// <list type="bullet">
/// <item><b>glad</b> — his compersion is at or above his humiliation and at least 55: her pleasure pleases him and it is
/// not degradation. The complement of <b>regret</b>, so exactly one of the two can ever be eligible.</item>
/// <item><b>regret</b> — his humiliation is ABOVE his compersion: what he wanted has left him with something he cannot
/// unsee.</item>
/// <item><b>justifies</b> — her own guilt is at least 40: the reason comes back and the page shows it again. EROTIC-ARC
/// PHASE 3 (2026-12-02) also lets it in at guilt 25 when the pivotal act was done in the <c>hesitant</c> register: she
/// did it and hated herself a little, so her own reason is already close to the surface. This is the plan's §8
/// downstream read — the aftermath reads <c>act-register</c>, the one fact the register variants write.</item>
/// <item><b>terms</b> — his acceptance has reached 40 (the stance ladder dimension) OR his compersion is at the glad
/// threshold: the marriage can say what it now permits.</item>
/// </list>
/// The three marriage rows bind the couple TOGETHER and keep the other man out of the beat: he is bound so the crossing
/// fact can name the pair it happened with, but he is never rendered and never a position — the aftermath is the
/// marriage's, which is the pack's own shape (<c>stag.after</c> is the couple alone). The engine's apart-role rule reads the
/// <c>not together(other, wife)</c> clause and exempts him from placement. The other man is bound but NOT rendered — no
/// position, no interiority: his presence is the fact of the night, and the beat is the marriage's.
/// </para>
/// <para>
/// <b>What the beats read and write.</b> The plan's Phase 2 asks the family to read the betrayal gradient and the stance;
/// the gradient's committed record (<c>betrayal-act</c>) is read by the crossing gate and the stance dimension
/// (<c>disposition.acceptance</c>) gates <c>after.terms</c>. The facts are the family's own: <c>aftermath{a: wife, b:
/// husband, kind}</c> (the marriage's record of the night; <c>b</c> is absent on the wife-only row) and
/// <c>marriage-terms{a: wife, b: husband, what}</c> (the permission the terms beat writes, which a later night can read).
/// </para>
/// <para>
/// <b>Generated, not authored.</b> The four rows are one spec table in this converter, the pack's own mechanism (the
/// operator's D1 ruling for the program: generated spec rows, no hand-written files). The family carries the
/// <c>aftermath</c> tag and the need it serves — <c>agenda:couple-time</c>, the couple's own time — so the scene thread
/// treats it as a social beat and the selector prices it like one. Only <c>after.glad</c> vs <c>after.regret</c> is
/// exclusive by construction; the other pairs may both be eligible, and the draw chooses the one the night gets.
/// </para>
/// </summary>
public static class AftermathConverter
{
    internal const string Wife = "wife";
    internal const string Other = "other";
    internal const string Husband = "husband";

    /// <summary>The family tag every row carries: the aftermath family is one family, and the tag names it.</summary>
    internal const string FamilyTag = "aftermath";

    /// <summary>
    /// The need the family serves: the couple's time, the marriage as the thing the night changes. It is an
    /// <c>agenda:</c> tag because that is the pack's vocabulary for what a beat is FOR, and the scene thread maps it to
    /// the <c>social</c> kind (<c>SceneThread.KindOf</c>), which is where a couple's aftermath belongs.
    /// </summary>
    internal const string FamilyNeedTag = "agenda:couple-time";

    // ── the family's facts ──────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>The record every row writes: which aftermath the crossing left the marriage holding.</summary>
    internal const string AftermathFactType = "aftermath";

    /// <summary>The permission the terms beat writes: what the two of them may now do.</summary>
    internal const string MarriageTermsFactType = "marriage-terms";

    // ── the family's own state readings (one place, so every row and the tests agree) ───────────────────────────────

    /// <summary>
    /// A crossing LANDED this session, with the man the beat binds: a failed beat writes no <c>intimacy-step</c>
    /// (D-122 4), and the fact names the pair, so this is the one record that says the line was actually crossed.
    /// </summary>
    internal const string LandedCrossing = "exists(fact('intimacy-step', {a: wife, b: other}))";

    /// <summary>
    /// The wife-only half of the same reading. <c>after.justifies</c> binds no other man (it is her interior, not a scene
    /// with him), so it reads the crossing the way the pack's own couple-only acts do
    /// (<c>AffairFlingActConverter</c>'s duo reads: <c>exists(fact('intimacy-step', {a: wife}))</c>).
    /// </summary>
    internal const string LandedCrossingHer = "exists(fact('intimacy-step', {a: wife}))";

    /// <summary>
    /// The couple together: the marriage rows are the husband and wife in one place. The husband is a RENDERING role in
    /// them, so the beat is the place he is; the other man is deliberately kept out of it (see <see cref="OtherElsewhere"/>).
    /// This is the pack's own aftermath shape — <c>stag.after</c> is the couple alone.
    /// </summary>
    internal const string CoupleTogether =
        "present(wife) and present(husband) and together(husband, wife)";

    /// <summary>
    /// The other man is NOT in this room. The crossing fact names him — he is bound so the gate can read the pair it
    /// happened with — but he is never a position in the aftermath: no rendering, no interiority, and no requirement that
    /// he stand there while the marriage talks. The engine's own apart-role rule reads this clause and exempts him from
    /// the placement gate (the same mechanism <c>publicfacade.slip-aside</c> and the cuckold's hall use); an off-stage
    /// man (left the party) satisfies it too, because <c>together</c> is false when either side has no place.
    /// </summary>
    internal const string OtherElsewhere = "not together(other, wife)";

    /// <summary>
    /// "His compersion is high": the glad threshold, and the alternative half of the terms gate. It is ONE constant
    /// because two rows read the same band, exactly as STAG COMPLETE's joining band is one constant.
    /// </summary>
    internal const string CompersionHigh = "agent(husband).disposition.compersion >= 55";

    // ── fact types ───────────────────────────────────────────────────────────────────────────────────────────────────

    internal sealed record FactSpec(
        string Id,
        string Title,
        string Description,
        FactCategory Category,
        FactObservability Observability,
        OutcomeClass OutcomeClass,
        IReadOnlyList<FactArg> Args,
        string ExtractionHint);

    internal static readonly IReadOnlyList<FactSpec> Facts =
    [
        // EROTIC-ARC PHASE 2: the aftermath record itself. THE operator's Phase 2 asks for four kinds, so `kind` is a
        // required Text argument and `b` (the husband) is OPTIONAL: the three marriage rows name him, and the wife-only
        // `after.justifies` row writes the record without him (her own reason, told to nobody).
        new(AftermathFactType,
            "The aftermath of a crossing",
            "What a night that crossed the line leaves the marriage holding. `a` is the wife, `b` the husband (absent when "
            + "the record is hers alone, as it is on the beat where she justifies it to herself), and `kind` is which "
            + "aftermath it was: `glad` (her pleasure pleased him), `regret` (what he wanted has left him with something "
            + "he cannot unsee), `justified` (her own reason for it, shown again) or `terms` (the two of them saying what "
            + "the marriage now permits). The record the family's one-shot guards read and the fact the marriage's later "
            + "beats stand on. It is not an act: nothing in these beats is sexual.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Perception,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, false),
                new FactArg("kind", FactArgType.Text, true),
            ],
            "Never extracted. The aftermath family writes it on the Private channel from the beat's own effects: the "
            + "marriage's reading of the night is decided by the beat, never guessed from prose."),
        new(MarriageTermsFactType,
            "The new terms of the marriage",
            "What the two of them may now do, said out loud after the crossing: the permission the marriage is left "
            + "holding — who she may have, what he may watch, what they will not do again. `a` is the wife, `b` the "
            + "husband, `what` the terms in their own words. The permission fact the terms beat writes and a later night "
            + "may read; not a promise about the future, and not a rule the engine enforces.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Commitment,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("what", FactArgType.Text, true),
            ],
            "Never extracted. The aftermath's terms beat writes it on the Private channel from the beat's own effects: "
            + "the couple's own words are the record."),
    ];

    // ── the act specs ───────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>One row of the family: everything the payload needs, so the generator and the tests read ONE table.</summary>
    internal sealed record ActSpec(
        string Act,
        /// <summary>The <c>aftermath.kind</c> this row writes; also the one-shot guard's value.</summary>
        string Kind,
        string Title,
        string Description,
        string Initiator,
        /// <summary>The roles the beat binds, in order; the initiator must be first.</summary>
        IReadOnlyList<string> Roles,
        /// <summary>The roles the beat binds but does NOT render (no position, no interiority).</summary>
        IReadOnlyList<string> NonRendering,
        /// <summary>The row's own state gate; the crossing and the one-shot guard are added below.</summary>
        string StateGate,
        string Interest,
        string IntentionPath,
        IReadOnlyList<string> Effects,
        string MustInclude,
        IReadOnlyList<string> MustNot,
        string StopCondition,
        IReadOnlyList<string> Tags);

    /// <summary>
    /// The four rows. Only glad/regret are exclusive by construction (his compersion against his humiliation); the rest
    /// may co-exist and the draw decides which aftermath the night gets.
    /// </summary>
    internal static readonly IReadOnlyList<ActSpec> Acts =
    [
        // ── he is glad for her ──────────────────────────────────────────────────────────────────────────────────────
        new("glad",
            "glad",
            "He is glad for her",
            "The husband's side of the aftermath: her night with the other man pleased him, and he tells her so. Compersion "
            + "is at or above his humiliation and at the glad threshold, so this is the marriage that can hold what the "
            + "night was for her without turning it into a degradation. It raises the couple's trust and his confidence, "
            + "and it is the exact complement of regret: when one of them is eligible, the other is not.",
            Husband, [Husband, Wife, Other], [Other],
            "agent(husband).disposition.compersion >= agent(husband).disposition.humiliation"
                + " and " + CompersionHigh,
            "clamp(10 + 24 * (agent(husband).disposition.compersion / 100)"
                + " + 10 * (dyad(husband, wife).trust / 100), 0, 44)",
            "agent(husband).disposition.compersion",
            [
                "fact('" + AftermathFactType + "', {a: wife, b: husband, kind: 'glad'}, channel: 'Private')",
                "add(dyad(husband, wife).trust, 2)",
                "add(agent(husband).affect.confidence, 2)",
            ],
            "He is glad for her, and the page shows it as HIS: the night is over, the husband and wife are together again, "
            + "and he tells her — in his own words, not as a verdict she has to earn — that what she had was a thing he "
            + "wanted for her.",
            [
                "a new sexual act beginning (this is the aftermath)",
                "the other man in this room (the beat is the couple's)",
                "any humiliation of the husband (he is glad, not degraded)",
                "a discovery or a confession of an affair",
                "male-on-male contact",
            ],
            "Stop once he has said what her night was to him and she has heard it.",
            [FamilyTag, FamilyNeedTag]),

        // ── he regrets it ───────────────────────────────────────────────────────────────────────────────────────────
        new("regret",
            "regret",
            "He regrets it",
            "The husband's side of the aftermath, the other way: his humiliation is above his compersion, and what he "
            + "thought he wanted has left him with something he cannot unsee. It raises his tension and lowers the "
            + "couple's trust — the marriage is worse off for the night — and it is the exact complement of glad: the two "
            + "can never both be eligible on one state.",
            Husband, [Husband, Wife, Other], [Other],
            "agent(husband).disposition.humiliation > agent(husband).disposition.compersion",
            "clamp(10 + 24 * (agent(husband).disposition.humiliation / 100)"
                + " + 10 * (agent(husband).affect.tension / 100), 0, 44)",
            "agent(husband).affect.tension",
            [
                "fact('" + AftermathFactType + "', {a: wife, b: husband, kind: 'regret'}, channel: 'Private')",
                "add(agent(husband).affect.tension, 3)",
                "add(dyad(husband, wife).trust, -2)",
            ],
            "He regrets it, and the page shows him knowing it: the night is over, the husband and wife are together again, "
            + "and what he thought he wanted has left him with something he cannot unsee. The regret arrives in his body "
            + "before he says a word about it to her.",
            [
                "a new sexual act beginning (this is the aftermath)",
                "the other man in this room (the beat is the couple's)",
                "an accusation she has to answer (this is his regret, not a scene)",
                "a discovery or a confession of an affair",
                "male-on-male contact",
            ],
            "Stop once the regret has landed and she has seen it in him.",
            [FamilyTag, FamilyNeedTag]),

        // ── she justifies it to herself ─────────────────────────────────────────────────────────────────────────────
        new("justifies",
            "justified",
            "She justifies it to herself",
            "The wife's side of the aftermath: her guilt is at least 40, and the reason she had comes back to her — the "
            + "page shows it again, in her own voice, told to nobody. EROTIC-ARC PHASE 3 (2026-12-02) adds the plan's own "
            + "downstream read: when the pivotal act was done in the HESITANT register (she did it and hated herself a "
            + "little), the reason is already close to the surface, so the beat also opens at guilt 25. Wife-only: no "
            + "husband, no other man in the beat, because this is her interior and not a scene between the three of them. It "
            + "eases her guilt slightly and writes the one aftermath record that names no husband.",
            Wife, [Wife], [],
            // The plan's §8 downstream read: the aftermath reads WHICH register the act took. A hesitant act leaves her
            // own reason nearer the surface, so the justification needs less guilt to come back; every other register
            // keeps the family's original 40 bar. The fact is Partial (`a` and `kind` only), the pack's own partial-match
            // shape on a wife-only beat.
            "agent(wife).affect.guilt >= 40"
                + " or (exists(fact('act-register', {a: wife, kind: 'hesitant'})) and agent(wife).affect.guilt >= 25)",
            "clamp(8 + 24 * (agent(wife).affect.guilt / 100)"
                + " + 8 * ((100 - agent(wife).disposition.conscience) / 100), 0, 40)",
            "agent(wife).affect.guilt",
            [
                "fact('" + AftermathFactType + "', {a: wife, kind: 'justified'}, channel: 'Private')",
                "add(agent(wife).affect.guilt, -2)",
            ],
            "She justifies it to herself, and the page shows the reason again: why she did it, in her own voice, as her "
            + "thought and not as a speech — not an excuse and not a denial that she wanted it.",
            [
                "an excuse spoken to the husband",
                "a confession",
                "the other man in this beat",
                "a denial that she wanted it",
                "any new sexual act",
            ],
            "Stop once her reason has been shown and she has not had to defend it to anyone.",
            [FamilyTag, FamilyNeedTag]),

        // ── the new terms of the marriage ───────────────────────────────────────────────────────────────────────────
        new("terms",
            "terms",
            "The new terms of the marriage",
            "What the night permits, said out loud: his acceptance has reached the stance ladder's terms band (40) or his "
            + "compersion is at the glad threshold, so the two of them can name what the marriage now allows — who she may "
            + "have, what he may watch, what they will not do again. It writes the permission fact a later night can read, "
            + "and it is the beat that leaves the marriage CHANGED rather than merely survived.",
            Husband, [Husband, Wife, Other], [Other],
            "agent(husband).disposition.acceptance >= 40 or " + CompersionHigh,
            "clamp(10 + 20 * (agent(husband).disposition.acceptance / 100)"
                + " + 16 * (agent(husband).disposition.compersion / 100), 0, 44)",
            "agent(husband).disposition.acceptance",
            [
                "fact('" + AftermathFactType + "', {a: wife, b: husband, kind: 'terms'}, channel: 'Private')",
                "fact('" + MarriageTermsFactType + "', {a: wife, b: husband, what: 'the new terms'}, channel: 'Private')",
            ],
            "The new terms of the marriage are said out loud between them: what they may now do, and what they are to each "
            + "other now that the night has happened — his conditions and hers, an agreement the page can hold them to.",
            [
                "a new sexual act beginning (this is the aftermath)",
                "the other man in this room (the beat is the couple's)",
                "a renegotiation that ends the marriage (this is terms, not divorce)",
                "a discovery or a confession of an affair",
                "male-on-male contact",
            ],
            "Stop once the terms have been said out loud by both of them.",
            [FamilyTag, FamilyNeedTag]),
    ];

    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>(Facts.Count + Acts.Count);
        foreach (var fact in Facts)
        {
            entries.Add(FactType(fact));
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var spec in Acts)
        {
            if (!seen.Add(spec.Act))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"AftermathConverter: two acts share the id '{spec.Act}'.");
            }

            entries.Add(Act(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    /// <summary>The pack entry id of a row: <c>after.&lt;act&gt;</c>.</summary>
    internal static string EntryIdOf(ActSpec spec) => "after." + spec.Act;

    /// <summary>
    /// The whole precondition of a row: the crossing that landed, the row's own place and state, and the one-shot guard.
    /// The crossing is written for the row's own binding shape — the marriage rows need the pair (the husband and the man
    /// it happened with), the wife-only row reads her half — because a gate may not name a role the beat does not bind
    /// (DRAMA-CEL-003, D-152's static rule).
    /// </summary>
    internal static string Preconditions(ActSpec spec)
    {
        var parts = new List<string>();
        if (spec.Roles.Contains(Other, StringComparer.Ordinal))
        {
            parts.Add(LandedCrossing);
        }
        else
        {
            parts.Add(LandedCrossingHer);
        }

        if (spec.Roles.Contains(Husband, StringComparer.Ordinal) && spec.Roles.Contains(Other, StringComparer.Ordinal))
        {
            parts.Add(CoupleTogether);
            parts.Add(OtherElsewhere);
        }
        else
        {
            parts.Add("present(wife)");
        }

        if (!string.IsNullOrEmpty(spec.StateGate))
        {
            // PARENTHESISED: the row's gate may itself contain an `or` (the terms band), and CEL binds `and` tighter than
            // `or` — without the parentheses the whole crossing/presence requirement would be swallowed into the gate's
            // first branch and a high-compersion husband would make the terms beat eligible with no crossing at all.
            parts.Add("(" + spec.StateGate + ")");
        }

        parts.Add("not exists(fact('" + AftermathFactType + "', {a: wife, kind: '" + spec.Kind + "'}))");
        return string.Join(" and ", parts);
    }

    private static ContentPackEntry FactType(FactSpec spec) =>
        new(
            CatalogKinds.FactType,
            spec.Id,
            "Global",
            spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "EROTIC-ARC PHASE 2 (2026-12-02)",
                "the fact the aftermath family writes and the marriage's later beats read")),
            MigrationCommon.Serialize(new FactType(
                spec.Category,
                spec.Observability,
                spec.OutcomeClass,
                spec.Args,
                Effects: [],
                Influence: [],
                MilestoneCandidate: false,
                ExtractionHint: spec.ExtractionHint,
                PresenceEffect: null)));

    private static ContentPackEntry Act(ActSpec spec)
    {
        var tags = new List<string>(spec.Tags);
        tags.Sort(StringComparer.Ordinal);

        var roles = new List<StoryletRole>(spec.Roles.Count);
        for (var order = 0; order < spec.Roles.Count; order++)
        {
            var role = spec.Roles[order];
            roles.Add(new StoryletRole(role, "true", !spec.NonRendering.Contains(role, StringComparer.Ordinal), order));
        }

        var payload = new Storylet(
            Initiator: new StoryletInitiator(spec.Initiator, null),
            Intention: new StoryletIntention(
                $"{spec.IntentionPath} >= 0",
                $"1 + {spec.IntentionPath}"),
            Roles: roles,
            Preconditions: Preconditions(spec),
            Interest: spec.Interest,
            Tags: tags,
            Checks: [],
            Effects: spec.Effects,
            Contract: new StoryletContract(
                [spec.MustInclude],
                spec.MustNot,
                spec.StopCondition,
                []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(5, 15),
            Gap: new MinuteRange(0, 0),
            IntensityBand: new IntensityBand(1, 3),
            // One showing of each aftermath per session is the rule, and the `not exists(fact('aftermath', …))` guard in
            // the precondition is what enforces it; the step cooldown only has to stop a re-draw inside the same beat.
            Cooldown: new StoryletCooldown(null, 3, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            EntryIdOf(spec),
            "Global",
            "Aftermath: " + spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "EROTIC-ARC PHASE 2 (2026-12-02)",
                "the aftermath family's " + spec.Act + " beat")),
            MigrationCommon.Serialize(payload));
    }
}
