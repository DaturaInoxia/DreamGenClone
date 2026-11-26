using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// STAG COMPLETE (2026-11-23, THEME-MODEL §2 #6 and §2b): theme 6's own acts, the knowledge pair they are gated on, and
/// the mode rule that decides whether he proposes, watches or joins.
/// <para>
/// <b>What was missing.</b> The stag-vixen family already had acts (<c>facilitate.*</c> from HUSBAND-DISPOSITION), but none
/// of them says the theme's own thing: that she is with another man <b>with his blessing, and it pleases him</b>. The
/// facilitator beats are about a husband making something possible (and one of them, <c>ask-for-it</c>, makes her know);
/// they never stage him proposing the arrangement, staying to watch it, joining it, or living with it afterwards. These
/// four acts are exactly those beats, and the family's live theme reserves them like every other theme act.
/// </para>
/// <para>
/// <b>The knowledge pair is the gate, and it is the opposite of theme 2's.</b> THEME-MODEL §2b gives Stag the knowledge
/// state <b>knows, she knows he knows</b>, and the pack already has the two facts that say it:
/// <c>encouragement-known{a: husband, b: wife}</c> (the disclosure — she has learned he wants it, HUSBAND-DISPOSITION
/// 2026-11-21) and <c>accepted{a: husband, b: wife}</c> (the tolerance step, HUSBAND-KNOWLEDGE 2026-11-23). Every act that
/// follows the proposal requires BOTH; the proposal itself requires the disclosure (its own knowing is what the disclosure
/// is). Nothing here reads <c>attentiveness</c>, and nothing here is refused by a concealment gate: a stag act can never
/// fire on a night where he does not know, which is the defining difference from under-his-nose.
/// </para>
/// <para>
/// <b>The mode rule, in state.</b> Which beat the night gets is decided by three of his numbers and no phase:
/// <c>encouragement</c> (does he make it happen), <c>compersion</c> (does her pleasure please him) and <c>voyeurism</c>
/// (does he want to see it), with <c>affect.tension</c> as the price of stepping in:
/// <list type="bullet">
/// <item><b>proposes</b> — <c>encouragement &gt;= 60 and compersion &gt;= 40</c> (<c>stag.ask-her</c>);</item>
/// <item><b>watches</b> — <c>voyeurism &gt;= 55 and compersion &gt;= 45</c> and NOT his joining band
/// (<c>stag.watches</c>);</item>
/// <item><b>joins</b> — <c>compersion &gt;= 60 and tension &lt;= 35 and encouragement &gt;= 45</c> (<c>stag.joins</c>).</item>
/// </list>
/// The join band is negated in the watch gate, so the two are mutually exclusive by construction: one state can satisfy
/// only one of them, and the same night cannot watch and join for the same reason. The pack has no <c>participation</c>
/// dimension, so "participation low" is read as the absence of the joining band, which is the honest translation of the
/// model's sentence into the numbers the pack owns (see the decisions record).
/// </para>
/// <para>
/// <b>The Cuckold boundary.</b> Humiliation is what makes theme 7, so every stag act requires
/// <c>disposition.humiliation &lt; disposition.compersion</c>: a humiliation-dominant husband cannot play any of them (his
/// beats are <c>humiliate.*</c>, gated on <c>humiliation &gt;= 26</c>), and <c>ThemeIgnition</c> already lists
/// <c>threesome-exclusion|stag-vixen</c> as an incompatible pair, so the two themes can never hold the two slots together.
/// His humiliation is never read as a term of the stag spark: the spark is compersion + encouragement, unchanged.
/// </para>
/// <para>
/// <b>The START (2026-11-24).</b> The family's earlier proposal (<c>stag.ask-her</c>) started from the disclosure, and the
/// only disclosure writers were <c>facilitate.ask-for-it</c> (which needs the encounter already under way) and
/// <c>humiliate.admit-it</c> (theme 7's, humiliation-dominant). A stag husband could therefore never START; he could only
/// propose after the thing he was proposing. <c>stag.propose</c> is the missing start: husband-initiated, not
/// theme-gated, eligible before any intimacy, gated on compersion + encouragement and the cuckold boundary, and it writes
/// the knowledge pair (<c>encouragement-known</c> + <c>accepted</c>) the later acts read.
/// </para>
/// <para>
/// <b>Arenas, not places.</b> Every gate reads presence and co-location only. No act names a room, reads the clock or
/// requires a retired beat, so it is reachable in any of the Party's arenas — the private rooms, the hot tub, the guest
/// room — in any order.
/// </para>
/// <para>
/// <b>Facts: three reuses and one new type.</b> <c>accepted</c> (the proposal records the arrangement),
/// <c>no-exclusion</c> (the join: nobody is left watching) and <c>shared-pleasure</c> (the after that went well: both of
/// them got something from it) already exist and are reused where they fit; <c>watched-openly</c> is new because no
/// existing type says "he watched, in the open, by agreement" (<c>watched</c> is specifically the sighting she does not
/// know about, and reusing it would have lied in both directions). Each act's fact is consumed outside its writer: the
/// proposal's <c>accepted</c> is the gate of the three later acts and of <c>facilitate.arrange-to-watch</c>, the watch's
/// <c>watched-openly</c> and the join's <c>no-exclusion</c> are the after's gates, and the after's <c>shared-pleasure</c>
/// is <c>arc.sanctioned</c>'s <c>husband-joins</c> milestone (which is also what releases the stag theme: the theme's own
/// <c>PastMilestones</c> names it).
/// </para>
/// </summary>
public static class StagActConverter
{
    private const string Wife = "wife";
    private const string Other = "other";
    private const string Husband = "husband";

    internal const string Family = "stag-vixen";

    /// <summary>The tag every act of this converter carries: the family whose live slot reserves it.</summary>
    internal const string FamilyTag = "theme:stag-vixen";

    // ── the one new fact type ────────────────────────────────────────────────────────────────────────────────────────

    internal const string WatchedOpenlyFactType = "watched-openly";

    /// <summary>One fact type this converter writes: id, category, observability, outcome class, args, hint.</summary>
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
        new(WatchedOpenlyFactType,
            "He watched, in the open",
            "The husband stayed and watched his wife with the other man, openly and by agreement: nobody hid, and she "
            + "knew he was there. `a` is the husband, `b` the wife. The record of the mode the night took when he did not "
            + "join — not a concealed sighting (that is `watched`) and not an exclusion (that is `humiliation`).",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Perception,
            [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true)],
            "Never extracted. The stag family's watch act (stag.watches) writes it on the Public channel: the three of "
            + "them know he stayed to watch. Not a concealed sighting, and not a humiliation."),
    ];

    // ── the mode rule, shared by the acts ──────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// The joining band, exactly as the decisions record states it. It is one constant because the WATCH gate negates it:
    /// the two modes must be mutually exclusive by construction, not by a priority order.
    /// </summary>
    internal const string JoiningBand =
        "(agent(husband).disposition.compersion >= 60"
        + " and agent(husband).affect.tension <= 35"
        + " and agent(husband).disposition.encouragement >= 45)";

    /// <summary>The disclosure half of the knowledge pair: she has been told he wants it, so she knows he knows.</summary>
    internal const string DisclosurePresent =
        "exists(fact('encouragement-known', {a: husband, b: wife}))";

    /// <summary>The full knowledge pair: the disclosure AND the tolerance step. He knows, and she knows he knows.</summary>
    internal const string KnowledgePair =
        "exists(fact('encouragement-known', {a: husband, b: wife}))"
        + " and exists(fact('accepted', {a: husband, b: wife}))";

    /// <summary>The three principals, co-present, the wife within range of both men.</summary>
    internal const string ThreeInOneRoom =
        "present(husband) and present(wife) and present(other)"
        + " and together(husband, wife) and together(wife, other)";

    /// <summary>The couple, co-present, with no requirement that the other man is in the room yet.</summary>
    internal const string CoupleTogether =
        "present(husband) and present(wife) and together(husband, wife)";

    /// <summary>The encounter is already under way with the other man: both later modes are about what happens DURING it.</summary>
    internal const string EncounterUnderWay = "exists(fact('intimacy-step', {a: wife, b: other}))";

    // ── the act specs ───────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// His humiliation is BELOW his compersion: the man who wants to be degraded by it is theme 7's, not theme 6's. This
    /// is the boundary at the ACT, so a humiliation-dominant husband is ineligible for every stag act even if the family
    /// somehow ignited for him.
    /// </summary>
    internal const string NotHumiliationDominant =
        "agent(husband).disposition.humiliation < agent(husband).disposition.compersion";

    // ── the act specs ───────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>One act: everything the payload needs, so the generator and the tests read ONE table.</summary>
    internal sealed record ActSpec(
        string Act,
        string Title,
        string Description,
        string Initiator,
        /// <summary>The roles the beat binds, in order; the initiator must be first.</summary>
        IReadOnlyList<string> Roles,
        IReadOnlyList<string> NonRendering,
        /// <summary>The act's own state gate; the family gate (or the after's documented absence of one) is added below.</summary>
        string StateGate,
        string Interest,
        string IntentionPath,
        IReadOnlyList<string> Effects,
        string MustInclude,
        IReadOnlyList<string> MustNot,
        string StopCondition,
        IntensityBand Band,
        IReadOnlyList<string> Tags,
        /// <summary>The act's check, or null. Only the after has one: it is the beat that says how the night went.</summary>
        StoryletCheck? Check = null);

    /// <summary>The five acts, in the order the night plays them. Eligibility is the committed facts, not this order.</summary>
    internal static readonly IReadOnlyList<ActSpec> Acts =
    [
        // ── he proposes it, before anything has happened ────────────────────────────────────────────────────────────
        // STAG START FIX (2026-11-24): the family's old "proposal" (ask-her) started from the disclosure, and the only
        // disclosure writers were facilitate.ask-for-it (which needs the encounter already under way) and
        // humiliate.admit-it (theme 7's, humiliation-dominant). A stag husband could therefore never START; he could only
        // propose after the thing he was proposing. This act is the missing START: husband-initiated, not theme-gated,
        // not humiliation-gated (it still excludes the humiliation-DOMINANT husband so theme 7's route is unchanged),
        // eligible before any intimacy, and it writes the knowledge pair the later acts read.
        new("propose",
            "He proposes the arrangement",
            "Before anything has happened, he says it plainly: he wants her to have another man, with his blessing, and "
            + "he wants to be part of what it is for her. This is the START of the stag night, not a reaction to it.",
            Husband, [Husband, Wife], [],
            CoupleTogether
                + " and agent(husband).disposition.compersion >= 45"
                + " and agent(husband).disposition.encouragement >= 55"
                // The cuckold boundary: a humiliation-dominant husband is theme 7's, not theme 6's.
                + " and " + NotHumiliationDominant
                + " and not exists(fact('encouragement-known', {a: husband, b: wife}))"
                + " and not exists(fact('accepted', {a: husband, b: wife}))",
            "clamp(12 + 26 * (agent(husband).disposition.compersion / 100)"
                + " + 18 * (agent(husband).disposition.encouragement / 100), 0, 48)",
            "agent(husband).disposition.compersion",
            [
                "fact('encouragement-known', {a: husband, b: wife}, channel: 'Private')",
                "fact('accepted', {a: husband, b: wife}, channel: 'Backstory')",
                "add(agent(husband).affect.tension, 2)",
                "add(agent(husband).affect.arousal, 2)",
                "add(agent(wife).affect.arousal, 2)",
            ],
            "He says it plainly to her, before anything has happened: that he wants her to have another man, that it is "
            + "his blessing and not a betrayal, and that he wants to know what it is for her. Show him getting the words "
            + "out and show her hearing them. She does not have to answer yet; the proposal is the beat.",
            [
                "a discovery of an affair",
                "a confession of an affair",
                "male-on-male contact",
                "any humiliation of the husband",
                "a secret or hidden arrangement (this is the open one)",
                "them already in an intimate act (this is before it)",
            ],
            "Stop once he has said it plainly and she has heard it.",
            new IntensityBand(1, 3),
            ["theme:stag-vixen", "content:facilitate", "agenda:encourage"]),

        // ── he proposes it ───────────────────────────────────────────────────────────────────────────────────────────
        new("ask-her",
            "He asks her for it",
            "He says it out loud: he wants her to have the other man, with his blessing, tonight. It is a proposal, not a "
            + "permission — she can say no, and he has to hear the answer.",
            Husband, [Husband, Wife, Other], [Other],
            "exists(fact('theme-ignited', {theme: 'stag-vixen'}))"
                + " and " + ThreeInOneRoom
                // The disclosure is the knowledge half this act starts from: she has already been told he wants it, so
                // she knows he knows. The proposal then records that the arrangement is ACCEPTED (the tolerance fact),
                // which is the gate of the three acts that follow.
                + " and " + DisclosurePresent
                + " and agent(husband).disposition.encouragement >= 60"
                + " and agent(husband).disposition.compersion >= 40"
                + " and " + NotHumiliationDominant
                + " and not exists(fact('facilitated', {a: husband, what: 'ask-her'}))",
            "clamp(10 + 24 * (agent(husband).disposition.encouragement / 100)"
                + " + 10 * (agent(husband).disposition.compersion / 100)"
                + " + 6 * (1 - agent(husband).disposition.jealousy / 100), 0, 46)",
            "agent(husband).disposition.encouragement",
            [
                "fact('accepted', {a: husband, b: wife}, channel: 'Backstory')",
                "add(agent(husband).affect.arousal, 3)",
                "add(agent(husband).affect.tension, 2)",
                "add(agent(wife).affect.arousal, 2)",
                // Her guilt reads differently here: the disclosure has already told her he wants it, and the proposal
                // says it is an arrangement, not a betrayal. This is the beat the concealment families charge guilt for.
                "add(agent(wife).affect.guilt, -1)",
            ],
            "He says it to her plainly: that he wants this, that he wants her to have it, and that it is the two of them "
            + "deciding rather than something she does to him. Show him getting the words out, and show her answer — she "
            + "may want it, she may hesitate, she may say no. The arrangement is only real once both of them have spoken.",
            [
                "a discovery of an affair",
                "a confession of an affair",
                "male-on-male contact",
                "any humiliation of the husband",
                "a secret or hidden arrangement (this is the open one)",
                "them already in an intimate act (this is the proposal, before it)",
            ],
            "Stop once he has asked and she has answered.",
            new IntensityBand(1, 3),
            ["theme:stag-vixen", "content:facilitate", "agenda:encourage"]),

        // ── he stays and watches ─────────────────────────────────────────────────────────────────────────────────────
        new("watches",
            "He stays and watches",
            "He stays in the room and watches them with his blessing: nothing hidden, nothing stolen, and she knows he is "
            + "there. The night takes the watching mode — he always wanted to see it.",
            Husband, [Husband, Wife, Other], [],
            "exists(fact('theme-ignited', {theme: 'stag-vixen'}))"
                + " and " + ThreeInOneRoom
                + " and " + KnowledgePair
                + " and " + EncounterUnderWay
                + " and " + NotHumiliationDominant
                // The mode rule: the watching band, with the joining band NEGATED so the two modes are exclusive by
                // construction ("participation low" is exactly "his joining terms are not met").
                + " and agent(husband).disposition.voyeurism >= 55"
                + " and agent(husband).disposition.compersion >= 45"
                + " and not " + JoiningBand
                + " and not exists(fact('" + WatchedOpenlyFactType + "', {a: husband, b: wife}))",
            "clamp(10 + 20 * (agent(husband).disposition.voyeurism / 100)"
                + " + 14 * (agent(husband).disposition.compersion / 100)"
                + " + 6 * (agent(husband).affect.tension / 100), 0, 48)",
            "agent(husband).disposition.voyeurism",
            [
                "fact('" + WatchedOpenlyFactType + "', {a: husband, b: wife}, channel: 'Public')",
                "add(agent(husband).affect.arousal, 4)",
                // Watching is not free: he pays for staying in the room, and the tension is the price of not joining.
                "add(agent(husband).affect.tension, 2)",
                "add(agent(wife).affect.thrill, 2)",
                "add(agent(wife).affect.guilt, -1)",
            ],
            "He stays where he can see them and watches: no hiding, no pretending not to be there, and neither of them "
            + "performing for him. Show what it does to him to watch her have this and be glad of it, and show that she "
            + "knows he is there and is not ashamed.",
            [
                "a concealment or a hidden vantage point",
                "a discovery of an affair",
                "any humiliation of the husband (he is not being degraded; being glad is the point)",
                "male-on-male contact",
                "him joining in (that is stag.joins, a different act)",
                "any line that makes her discomfort or guilt the register",
            ],
            "Stop while he is still watching and the two of them are still going on.",
            new IntensityBand(2, 4),
            ["theme:stag-vixen", "content:watch", "agenda:watchful"]),

        // ── he joins in ──────────────────────────────────────────────────────────────────────────────────────────────
        new("joins",
            "He joins in",
            "He stops watching and joins them: the three of them in the same act, no one excluded, and he is glad of every "
            + "part of it. This is the mode his compersion and his nerve can pay for.",
            Husband, [Husband, Wife, Other], [],
            "exists(fact('theme-ignited', {theme: 'stag-vixen'}))"
                + " and " + ThreeInOneRoom
                + " and " + KnowledgePair
                + " and " + EncounterUnderWay
                + " and " + NotHumiliationDominant
                + " and " + JoiningBand
                + " and not exists(fact('no-exclusion', {a: husband, b: wife}))",
            "clamp(10 + 22 * (agent(husband).disposition.compersion / 100)"
                + " + 10 * (agent(husband).disposition.encouragement / 100)"
                + " + 8 * (1 - agent(husband).affect.tension / 100), 0, 48)",
            "agent(husband).disposition.compersion",
            [
                "fact('no-exclusion', {a: husband, b: wife}, channel: 'Public')",
                "fact('consensual-contact', {a: husband, b: wife}, channel: 'Private')",
                "add(agent(husband).disposition.compersion, 2)",
                "add(agent(husband).affect.arousal, 5)",
                // Joining is what his tension was for; the beat is the one place it comes down.
                "add(agent(husband).affect.tension, -3)",
                "add(agent(wife).affect.thrill, 3)",
                "add(agent(wife).affect.guilt, -2)",
            ],
            "He joins them, physically and without ceremony: his hands are on her, she turns between the two of them, and "
            + "nobody is left on the outside of it. Show his gladness as part of the act rather than as an audience's "
            + "verdict, and show all three of them in it.",
            [
                "male-on-male contact between the two men",
                "the husband watching from outside (that is stag.watches)",
                "any humiliation of the husband",
                "a discovery of an affair",
                "her being left out of it",
            ],
            "Stop at the point all three of them are in the act and nobody is excluded.",
            new IntensityBand(3, 5),
            ["theme:stag-vixen", "content:facilitate", "agenda:encourage"]),

        // ── the after ────────────────────────────────────────────────────────────────────────────────────────────────
        new("after",
            "Afterwards, and what it was for him",
            "The two of them afterwards, and the honest answer to what the night was for him: glad, or not. The after is "
            + "where a stag night either settles into something the marriage keeps, or sours.",
            Husband, [Husband, Wife], [],
            // NO theme gate: the sanctioned arc's `husband-joins` milestone is one of the theme's own PastMilestones, so a
            // joined night has already RELEASED the stag theme by the time the after is playable. Gating it on the live
            // theme would make the after unreachable in the mode it is most about. Its state gate is the two modes it
            // follows and the knowledge pair, which is what makes it stag and not an ordinary couple beat.
            "present(husband) and present(wife) and together(husband, wife)"
                + " and " + KnowledgePair
                + " and (exists(fact('" + WatchedOpenlyFactType + "', {a: husband, b: wife}))"
                + " or exists(fact('no-exclusion', {a: husband, b: wife})))"
                + " and " + NotHumiliationDominant
                + " and not exists(fact('shared-pleasure', {a: husband, b: wife}))"
                + " and not exists(fact('advance-refused', {a: husband, b: wife, beat: 'stag:after'}))",
            "clamp(8 + 18 * (agent(husband).disposition.compersion / 100)"
                + " + 10 * (agent(husband).affect.confidence / 100)"
                + " + 6 * (1 - agent(husband).disposition.jealousy / 100), 0, 40)",
            "agent(husband).disposition.compersion",
            [],
            "The two of them alone afterwards: the night is over and the question is what it was. Show them telling each "
            + "other the truth about it — his gladness, her relief, the thing the other man was for — and let it land as "
            + "something the marriage now holds.",
            [
                "a discovery of an affair",
                "a confession of an affair",
                "male-on-male contact",
                "the other man still in the room",
                "a humiliation of the husband",
            ],
            "Stop once they have said what the night was to each of them.",
            new IntensityBand(1, 3),
            ["theme:stag-vixen", "agenda:couple-time"],
            Check: new StoryletCheck(
                "beat",
                OutcomeClass.Perception,
                Husband,
                "agent(husband).disposition.compersion / 100",
                [
                    new StoryletOutcome(
                        "lands",
                        [
                            // The fact the sanctioned arc's `husband-joins` milestone reads — which is also the act's
                            // consumer outside the writer, and the fact that releases the theme (PastMilestones).
                            "fact('shared-pleasure', {a: husband, b: wife}, channel: 'Private')",
                            "add(agent(husband).disposition.compersion, 2)",
                            "add(agent(husband).affect.tension, -3)",
                            "add(agent(wife).affect.guilt, -2)",
                            "add(agent(wife).affect.confidence, 2)",
                        ],
                        new OutcomeContract(
                            [
                                "It went well for him and he says so: what he is glad of is hers, and the telling is "
                                + "between the two of them. He does not perform his enjoyment and he does not ask to be "
                                + "thanked for it.",
                            ],
                            []),
                        EndsEncounter: false),
                    new StoryletOutcome(
                        "falls-flat",
                        [
                            "fact('advance-refused', {a: husband, b: wife, beat: 'stag:after'}, channel: 'Private')",
                            "add(agent(husband).affect.tension, 5)",
                            "add(agent(husband).affect.jealousy, 4)",
                            "add(agent(wife).affect.guilt, 2)",
                        ],
                        new OutcomeContract(
                            [
                                "It did not go well for him: whatever he thought he would feel, this is not it, and he "
                                + "cannot hide it from her. Show the disappointment or the jealousy arriving honestly — "
                                + "not as punishment and not as a scene, but as the thing the night actually left him "
                                + "with.",
                            ],
                            []),
                        EndsEncounter: false),
                ])),
    ];

    /// <summary>Every entry this converter contributes: the one fact type, then the five acts.</summary>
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
            var entryId = EntryIdOf(spec);
            if (!seen.Add(entryId))
            {
                throw new DramaConfigurationException(
                    "DRAMA-SEED-001",
                    $"StagActConverter: two stag acts share the id '{entryId}'.");
            }

            entries.Add(Act(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    /// <summary>The pack entry id of an act: <c>stag.&lt;act&gt;</c>.</summary>
    internal static string EntryIdOf(ActSpec spec) => "stag." + spec.Act;

    private static ContentPackEntry FactType(FactSpec spec) =>
        new(
            CatalogKinds.FactType,
            spec.Id,
            "Global",
            spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "STAG-COMPLETE (2026-11-23)",
                "the fact the stag family's watch act writes")),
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
            Preconditions: spec.StateGate,
            Interest: spec.Interest,
            Tags: tags,
            Checks: spec.Check is null ? [] : [spec.Check],
            Effects: spec.Effects,
            Contract: new StoryletContract(
                [spec.MustInclude],
                spec.MustNot,
                spec.StopCondition,
                []),
            Tempo: spec.Act == "after" ? "tempo.linger" : "tempo.steady",
            Duration: new MinuteRange(5, 20),
            Gap: new MinuteRange(0, 0),
            IntensityBand: spec.Band,
            // One showing of each act per session is enforced by the act's own committed fact (the `not exists`
            // guards above); the step cooldown only has to stop a re-draw inside the same beat.
            Cooldown: new StoryletCooldown(null, 3, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            EntryIdOf(spec),
            "Global",
            "Stag: " + spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "STAG-COMPLETE (2026-11-23)",
                "stag focus act " + spec.Act)),
            MigrationCommon.Serialize(payload));
    }
}
