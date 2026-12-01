using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// THEME FOCUS ACTS (2026-11-22; retagged by the THEME-MODEL MIGRATION, 2026-11-24): the families that had no act content
/// of their own — <c>brief-disappearance</c>, <c>wife-reawakening</c>, <c>public-discovery</c>,
/// <c>public-facade-exhibition</c>. Everything else already had focus beats (<c>display.*</c> for exhibitionism,
/// <c>facilitate.*</c> for stag-vixen, <c>humiliate.*</c> for
/// threesome-exclusion, and <c>publicfacade.*</c> for public-facade), so a live theme in one of these four families could
/// ignite, take its slot, and then have nothing of its own to play: the act reservation's window opened with no act
/// eligible (journaled <c>open</c>) and the theme expired without ever acting. These are the beats that were missing.
/// <para>
/// <b>The migration changed the gates, not the beats.</b> Three of the four families are not themes in
/// <c>THEME-MODEL.md</c> §1-§2:
/// <list type="bullet">
/// <item><b>brief-disappearance</b> is a mode of <b>Under his nose</b> (2): the same act with him present and unaware,
/// briefly aside instead of concealed in plain sight. Its four acts are retagged <c>theme:public-facade</c> and gate on
/// the public-facade ignition, so the theme that owns the mode can play them.</item>
/// <item><b>public-facade-exhibition</b> is the retired combo of themes 1 and 2: the display under cover is
/// Under his nose's display mode, so its three acts are retagged <c>theme:public-facade</c> as well. The combo bundle is
/// deleted; the acts are not (they would otherwise be gated on a family that can never ignite again).</item>
/// <item><b>public-discovery</b> is not a theme at all — it is the branch where the husband finds out, and it belongs to
/// whichever theme is running (principle 4). Its four acts are BRANCH acts: they carry <c>branch:discovery</c> and no
/// <c>theme:</c> family tag, their precondition has no <c>theme-ignited</c> term, and they are eligible from their own
/// state on any night. What they gate on is the husband's knowledge: every one requires that he does NOT already know
/// (<c>not exists(fact('encouragement-known', {a: husband, b: wife}))</c>), which is the factual form of the model's
/// "discovery is for the themes where he has not been told". Their effects are the arc's own facts
/// (<c>noticed</c>, <c>evidence-found</c>, <c>near-discovery</c>, <c>asked</c>), so <c>arc.discovery</c> still recognizes
/// the suspicion, the evidence, the near miss and the confrontation from the facts themselves; no engine milestone
/// mapping is needed.</item>
/// </list>
/// </para>
/// <para>
/// <b>The family gate.</b> A theme act's precondition starts with
/// <c>exists(fact('theme-ignited', {theme: '&lt;tag family&gt;'}))</c> — the committed marker the ignition pass writes when
/// the theme takes its slot. It is the CEL-readable half of "the theme is live": the other half (a release, an <c>after</c>
/// step or the deadline) is derived by <see cref="ThemeIgnition.Read"/> and has no fact of its own, and CEL has no way to call
/// it. So an act can only fire once its family has ignited, and the selector's live-beat exemption
/// (<c>IsLiveThemeBeat</c>) plus the act reservation give it its beat. No act may fire for a family that never ignited,
/// and none can fire in another family's name.
/// </para>
/// <para>
/// <b>Facts, reusing what exists.</b> Seven new fact types carry what no existing type says:
/// <c>slipped-away</c>, <c>returned-composed</c>, <c>mark-hidden</c>, <c>attention-taken</c>, <c>admired-detail</c>,
/// <c>nearly-seen</c>, <c>facade-hidden</c>. Four existing types are reused where one already says it exactly:
/// <c>lying-to-husband</c> (the lie about where she was), <c>desire-spoken</c> (the first admission of wanting),
/// <c>noticed</c> / <c>evidence-found</c> / <c>asked</c> (someone notices, evidence appears, the question is asked) and
/// <c>near-discovery</c> (the near-catch, with <c>how: 'heard'</c> — the <c>saw</c> value closes the scene at the boundary
/// and the near-catch must not end it). <c>displayed</c> carries the facade display. The user-facing presentation of a
/// brand-new <c>nearly-seen</c> rather than <c>near-discovery(how: 'saw')</c> is exactly that boundary rule: "almost
/// seen" is a risk raised, not an interruption.
/// </para>
/// <para>
/// <b>Visual and social only.</b> The families say so. None of these acts writes a touch, a position, or an
/// <c>intimacy-step</c>; their contracts forbid physical contact and their bands stay at 1-3, so they cannot be read as
/// escalation. The wife-reawakening admission is words (she says it), the facade display is looked at (the Private-channel
/// <c>displayed</c> fact the husband present in the room does not perceive), and the brief-disappearance lie is a sentence.
/// </para>
/// </summary>
public static class ThemeFocusActConverter
{
    private const string Wife = "wife";
    private const string Other = "other";
    private const string Husband = "husband";

    // ── the four legacy families ────────────────────────────────────────────────────────────────────────────────────

    internal const string BriefDisappearance = "brief-disappearance";
    internal const string WifeReawakening = "wife-reawakening";
    internal const string PublicDiscovery = "public-discovery";
    internal const string PublicFacadeExhibition = "public-facade-exhibition";

    /// <summary>The theme the two non-theme legacy families' acts are retagged to (THEME-MODEL theme 2, Under his nose).</summary>
    internal const string PublicFacade = "public-facade";

    /// <summary>
    /// THEME-MODEL MIGRATION: the tag of the discovery BRANCH. A branch act carries this instead of a
    /// <c>theme:&lt;family&gt;</c> tag, because discovery is not a theme (principle 4); the tag names the branch for the
    /// thread/selection vocabulary and the tests.
    /// </summary>
    internal const string BranchDiscovery = "branch:discovery";

    // ── the seven new fact types ─────────────────────────────────────────────────────────────────────────────────────

    internal const string SlippedAwayFactType = "slipped-away";
    internal const string ReturnedComposedFactType = "returned-composed";
    internal const string MarkHiddenFactType = "mark-hidden";
    internal const string AttentionTakenFactType = "attention-taken";
    internal const string AdmiredDetailFactType = "admired-detail";
    internal const string NearlySeenFactType = "nearly-seen";
    internal const string FacadeHiddenFactType = "facade-hidden";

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
        new(SlippedAwayFactType,
            "She slipped away from the group",
            "The wife left the room (or the party) without explaining it, and nobody followed the leaving. `a` is the "
            + "wife, `b` the other man she went to, `how` what the room did about it.",
            FactCategory.Texture, FactObservability.Observable, OutcomeClass.Presence,
            [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true), new FactArg("how", FactArgType.Text, true)],
            "Never extracted. The Under his nose focus act (the brief-disappearance mode) writes it (channel Public)."),
        new(ReturnedComposedFactType,
            "She came back composed",
            "The wife walked back into the room as if nothing had happened: her glass, her face, her answers all in place. "
            + "`a` is the wife, `b` the husband whose room she returns to, `what` the detail she arrived with.",
            FactCategory.Texture, FactObservability.Observable, OutcomeClass.Presence,
            [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true), new FactArg("what", FactArgType.Text, true)],
            "Never extracted. The Under his nose focus act (the brief-disappearance mode) writes it (channel Public)."),
        new(MarkHiddenFactType,
            "The mark she hides on return",
            "A detail of what she did is still on her - a flush, a mark at the collar, hair not quite as it was - and she "
            + "hides it from the husband who is looking at her. `a` is the wife, `b` the husband, `what` the detail.",
            FactCategory.LoadBearing, FactObservability.Interpretive, OutcomeClass.Perception,
            [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true), new FactArg("what", FactArgType.Text, true)],
            "Never extracted. The Under his nose focus act (the brief-disappearance mode) writes it (channel Private: the " +
            "wife knows what she is hiding; the husband sees only her face)."),
        new(AttentionTakenFactType,
            "Her attention lands on him",
            "The wife lets herself be looked at and feels it land: sustained attention she does not turn away from. `a` is "
            + "the wife, `b` the other man looking, `what` how the attention is held.",
            FactCategory.LoadBearing, FactObservability.Interpretive, OutcomeClass.Perception,
            [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true), new FactArg("what", FactArgType.Text, true)],
            "Never extracted. The wife-reawakening focus act writes it (channel Public)."),
        new(AdmiredDetailFactType,
            "He remembers a detail nobody else does",
            "The other man names something about her that nobody else in the room has bothered to remember, and it lands. "
            + "`a` is the other man, `b` the wife, `what` the detail.",
            FactCategory.Texture, FactObservability.Observable, OutcomeClass.Disclosure,
            [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true), new FactArg("what", FactArgType.Text, true)],
            "Never extracted. The wife-reawakening focus act writes it (channel Public)."),
        new(NearlySeenFactType,
            "Nearly seen",
            "A display was almost caught: the husband's head came round, the angle held, and the moment passed with the "
            + "display unseen. `a` is the wife, `b` the other man, `by` the person who almost saw, `what` what they "
            + "almost saw.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Perception,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("by", FactArgType.Agent, true),
                new FactArg("what", FactArgType.Text, true),
            ],
            "Never extracted. The Under his nose facade focus act writes it. It is deliberately NOT `near-discovery`: "
            + "that fact with how='saw' closes the scene at the boundary, and almost-seen must raise the risk, not end it."),
        new(FacadeHiddenFactType,
            "The display hidden again",
            "The display is put away: she rearranges herself, the cover goes back, the room is given nothing to keep. `a` "
            + "is the wife, `b` the other man who watched, `what` what was covered.",
            FactCategory.Texture, FactObservability.Observable, OutcomeClass.Presence,
            [new FactArg("a", FactArgType.Agent, true), new FactArg("b", FactArgType.Agent, true), new FactArg("what", FactArgType.Text, true)],
            "Never extracted. The Under his nose facade focus act writes it (channel Private)."),
    ];

    // ── the act specs ───────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>One focus act: everything the payload needs, so the generator and the tests read ONE table.</summary>
    internal sealed record ActSpec(
        string Act,
        string Family,
        string Title,
        string Description,
        /// <summary>The scene-thread tag the beat carries (see <see cref="SceneThread"/>).</summary>
        string ThreadTag,
        string Initiator,
        /// <summary>The roles the beat binds, in order; the initiator must be first.</summary>
        IReadOnlyList<string> Roles,
        /// <summary>The family gate plus the act's own state preconditions (no `theme` term: added by the generator).</summary>
        string StateGate,
        string Interest,
        IReadOnlyList<string> Effects,
        string MustInclude,
        IReadOnlyList<string> MustNot,
        string StopCondition,
        IntensityBand Band,
        /// <summary>How many steps the act's own cooldown blocks (0: one showing is enforced by its own fact).</summary>
        int CooldownSteps,
        /// <summary>
        /// The CEL path the beat's intention reads: the INITIATOR's own state, one of the pack's declared dimensions. The
        /// predicate is <c>&gt;= 0</c> and the strength is <c>1 + path</c>, so an act is never salience-0 for a reason the
        /// gate did not name (a dimension at 0 still leaves it drawable, exactly as the display acts are authored).
        /// </summary>
        string IntentionPath = "agent(wife).need.attention",
        /// <summary>
        /// Any further tags the beat needs. It exists for the one requirement the tag table cannot express: a
        /// character-initiated storylet must carry at least one <c>agenda:*</c> tag (IntentionCalculator's contract), and
        /// the facade acts carry <c>content:display</c> as their thread tag.
        /// </summary>
        IReadOnlyList<string>? ExtraTags = null,
        /// <summary>
        /// THEME-MODEL MIGRATION: the theme family the act is TAGGED with and gated on, when it is not the family it was
        /// authored under. <c>brief-disappearance</c> and <c>public-facade-exhibition</c> are not themes, so their acts are
        /// tagged <c>theme:public-facade</c> (theme 2 owns both modes) while their entry ids keep the legacy prefix.
        /// </summary>
        string? TagFamily = null,
        /// <summary>
        /// D-147 (2026-11-30, operator ruling "do 1"): the beat's scene destination POLICY. When set, the payload
        /// declares <c>relocation</c> and the ENGINE resolves the destination at plan time, carries the arrival and
        /// composes the contract's relocation clause - the writer never has to invent a door to move the pair out of
        /// the staging room (measured: session `5e926fee` step 4 wrote a living-room door the place does not have).
        /// Null (every other focus act): the beat plays where the bound cast already are.
        /// </summary>
        string? Relocation = null,
        /// <summary>
        /// THEME-MODEL MIGRATION: the act belongs to the DISCOVERY BRANCH, not to a theme. It carries no
        /// <c>theme:</c> tag and its precondition has no <c>theme-ignited</c> gate: it is an ordinary beat of whichever
        /// theme is running, eligible from its own state. Only the four <c>discovery.*</c> acts are branch acts.
        /// </summary>
        bool IsBranch = false);

    /// <summary>The tag that marks these as the family's focus act (never a chain entry: no <c>content:theme</c>).</summary>
    internal static string FamilyTag(string family) => ThemeArc.FamilyTagPrefix + family;

    internal static readonly IReadOnlyList<ActSpec> Acts =
    [
        // ── brief-disappearance: slip away, return composed, the lie, the mark ──────────────────────────────────────
        new("slip-away", BriefDisappearance,
            "She slips away from the group",
            "She leaves the room the party is in without saying where she is going, and the other man is the one who is "
            + "there when she stops walking. Visual and social: nobody touches anybody.",
            "agenda:conceal", Wife, [Wife, Other],
            "present(wife) and present(other)"
                + $" and not exists(fact('{SlippedAwayFactType}', {{a: wife}}))",
            "clamp(6 + 12 * (agent(wife).affect.thrill / 100) + 8 * (location(wife).privacy / 100)"
                + " + 6 * (agent(wife).need.novelty / 100), 0, 34)",
            [
                $"fact('{SlippedAwayFactType}', {{a: wife, b: other, how: 'unnoticed'}}, channel: 'Public')",
                "add(agent(wife).affect.thrill, 2)",
            ],
            "She leaves the room the party is in without explaining it; the noise of the party stays behind her and the "
            + "place she stops in is quiet and empty; the other man is there, or arrives, and neither of them says why.",
            ["physical contact between her and the other man", "undressing", "the husband noticing her go",
             "any climax or sexual act"],
            "Stop when she is away from the group and the room is behind her.", new IntensityBand(1, 2), 0,
            IntentionPath: "agent(wife).need.novelty",
            TagFamily: PublicFacade,
            // D-147 (operator ruling "do 1"): the engine carries the destination (the most private place, suppressed
            // when she is already somewhere private, with the other man gathered in), so the contract no longer needs
            // the writer to invent a door on the room she leaves.
            Relocation: StoryletRelocations.PrivateIfNeeded),

        new("return-composed", BriefDisappearance,
            "She comes back as if nothing happened",
            "She walks back into the room where her husband is and picks her evening up where she left it: the same "
            + "glass, the same ease, no explanation offered.",
            "agenda:conceal", Wife, [Wife, Husband],
            "present(wife) and present(husband)"
                + $" and exists(fact('{SlippedAwayFactType}', {{a: wife}}))"
                + $" and not exists(fact('{ReturnedComposedFactType}', {{a: wife}}))",
            "clamp(6 + 10 * (agent(wife).need.validation / 100) + 8 * (agent(wife).affect.confidence / 100)"
                + " + 6 * (agent(wife).affect.thrill / 100), 0, 30)",
            [
                $"fact('{ReturnedComposedFactType}', {{a: wife, b: husband, what: 'composed'}}, channel: 'Public')",
                "add(agent(wife).affect.confidence, 2)",
            ],
            "She comes back into the room where her husband is and takes up her evening again: a word to whoever she "
            + "left, her glass, her place. Her face gives nothing away and nobody asks her where she was.",
            ["physical contact with anyone", "the husband noticing anything wrong", "undressing",
             "any sexual act"],
            "Stop when she is back in the room and her husband has not noticed.", new IntensityBand(1, 2), 0,
            IntentionPath: "agent(wife).need.validation",
            TagFamily: PublicFacade),

        new("lie-where", BriefDisappearance,
            "The lie about where she was",
            "Her husband asks where she got to, and she answers with a place she was not: the laundry, the phone, the "
            + "garden. He believes it.",
            "agenda:conceal", Wife, [Wife, Husband],
            "present(wife) and present(husband) and together(wife, husband)"
                + $" and exists(fact('{ReturnedComposedFactType}', {{a: wife}}))",
            "clamp(6 + 12 * (agent(wife).affect.guilt / 100) + 8 * (agent(wife).affect.confidence / 100)"
                + " + 6 * (agent(husband).affect.tension / 100), 0, 32)",
            ["fact('lying-to-husband', {a: wife, b: husband}, channel: 'Public')"],
            "Her husband asks where she got to and she gives him a place she was not. The answer is short, ordinary and "
            + "said without a stumble; he takes it and the conversation moves on.",
            ["physical contact with anyone", "the husband doubting her", "undressing", "any sexual act"],
            "Stop when the lie is told and believed.", new IntensityBand(1, 2), 0,
            IntentionPath: "agent(wife).affect.guilt",
            TagFamily: PublicFacade),

        new("hide-mark", BriefDisappearance,
            "The detail she hides on return",
            "Something of what she did is still on her, and she hides it from the husband who is looking at her: a flush, "
            + "the collar, her hair. He sees nothing but her face.",
            "agenda:conceal", Wife, [Wife, Husband],
            "present(wife) and present(husband) and together(wife, husband)"
                + $" and exists(fact('{ReturnedComposedFactType}', {{a: wife}}))"
                + $" and not exists(fact('{MarkHiddenFactType}', {{a: wife}}))",
            "clamp(6 + 10 * (agent(wife).affect.tension / 100) + 10 * (agent(wife).affect.thrill / 100)"
                + " + 6 * (agent(husband).affect.tension / 100), 0, 32)",
            [
                $"fact('{MarkHiddenFactType}', {{a: wife, b: husband, what: 'a flush she blames on the wine'}}, channel: 'Private')",
                "add(agent(wife).affect.thrill, 2)",
                "add(agent(husband).affect.tension, 2)",
            ],
            "Something of what she did is still on her and her husband is looking at her. She turns the collar, fixes her "
            + "hair, blames the wine - a small correction, made while she is talking to him - and he sees only her face.",
            ["physical contact with anyone", "the husband seeing the mark", "undressing", "any sexual act"],
            "Stop when the detail is hidden and he has looked away.", new IntensityBand(1, 2), 0,
            IntentionPath: "agent(wife).need.validation",
            TagFamily: PublicFacade),

        // ── wife-reawakening: attention that lands, the remembered detail, the admission ─────────────────────────────
        new("attention-lands", WifeReawakening,
            "Attention that lands",
            "The other man gives her his whole attention and holds it: he looks at her the way nobody in the room is "
            + "looking at her, and she feels it land.",
            "agenda:attention-seeking", Wife, [Wife, Other],
            "present(wife) and present(other) and together(wife, other)"
                + $" and not exists(fact('{AttentionTakenFactType}', {{a: wife, b: other}}))",
            "clamp(6 + 14 * (agent(wife).need.attention / 100) + 10 * (agent(wife).affect.thrill / 100)"
                + " + 8 * (agent(other).need.intimacy / 100), 0, 34)",
            [
                $"fact('{AttentionTakenFactType}', {{a: wife, b: other, what: 'held through the noise of the room'}}, channel: 'Public')",
                "add(agent(wife).affect.thrill, 3)",
                "add(agent(wife).affect.arousal, 1)",
            ],
            "He gives her his whole attention and keeps it: he listens to what she actually said, he does not look past "
            + "her at the room, and she notices that he is not looking anywhere else. It lands on her and she lets it.",
            ["physical contact between them", "undressing", "any sexual act", "him saying what he wants"],
            "Stop when the attention has landed and she has felt it.", new IntensityBand(1, 2), 0,
            IntentionPath: "agent(wife).need.attention"),

        new("detail-remembered", WifeReawakening,
            "He remembers a detail nobody else does",
            "The other man brings up something small and specific about her that nobody else in the room has kept: a "
            + "thing she said once, the way she takes her coffee, the name of a place.",
            "agenda:attention-seeking", Other, [Other, Wife],
            "present(other) and present(wife) and together(other, wife)"
                + $" and exists(fact('{AttentionTakenFactType}', {{a: wife, b: other}}))"
                + $" and not exists(fact('{AdmiredDetailFactType}', {{a: other, b: wife}}))",
            "clamp(6 + 14 * (agent(other).need.intimacy / 100) + 10 * (agent(wife).affect.thrill / 100)"
                + " + 6 * (agent(wife).need.validation / 100), 0, 32)",
            [
                $"fact('{AdmiredDetailFactType}', {{a: other, b: wife, what: 'something she said once, kept'}}, channel: 'Public')",
                "add(agent(wife).affect.thrill, 2)",
                "add(agent(wife).affect.confidence, 2)",
            ],
            "He brings up something small and specific about her - a thing she said once, the way she takes her coffee, the "
            + "name of a place - and he is right about it. It is not flattery: it is proof that he was paying attention, and "
            + "she is caught by it.",
            ["physical contact between them", "undressing", "any sexual act", "a compliment about her looks alone"],
            "Stop when the detail has landed and she has answered it.", new IntensityBand(1, 2), 0,
            IntentionPath: "agent(other).need.intimacy"),

        new("first-admission", WifeReawakening,
            "The first admission of wanting",
            "She says it, or says it nearly: out loud, to him or under her breath to herself, that she wants something "
            + "here. The first time in the night it is in words.",
            "agenda:attention-seeking", Wife, [Wife, Other],
            "present(wife) and present(other) and together(wife, other)"
                + $" and exists(fact('{AdmiredDetailFactType}', {{a: other, b: wife}}))"
                + " and not exists(fact('desire-spoken', {a: wife, b: other}))",
            "clamp(6 + 14 * (agent(wife).affect.arousal / 100) + 12 * (agent(wife).affect.thrill / 100)"
                + " + 8 * (1 - agent(wife).disposition.boundaryFirmness / 100), 0, 36)",
            ["fact('desire-spoken', {a: wife, b: other}, channel: 'Public')"],
            "She admits it in words - to him, or half under her breath to herself - that she wants this, or wants him. It "
            + "is the first time it is said out loud and the room does not hear it; nothing follows it but her own "
            + "knowledge that she said it.",
            ["physical contact between them", "undressing", "any sexual act", "him answering with a demand"],
            "Stop when the admission is out and she has heard herself say it.", new IntensityBand(1, 2), 0,
            IntentionPath: "agent(wife).need.intimacy"),

        // ── public-discovery: someone notices, evidence, the near-catch, the question ────────────────────────────────
        new("someone-notices", PublicDiscovery,
            "Someone notices something",
            "Her husband notices a sign and cannot un-notice it: how she is standing, who she was talking to, the flush "
            + "that was there and is not. He says nothing yet.",
            "agenda:watchful", Husband, [Husband, Wife],
            "present(husband) and present(wife) and together(husband, wife)"
                + " and not exists(fact('noticed', {a: husband, b: wife}))"
                + " and not exists(fact('encouragement-known', {a: husband, b: wife}))",
            "clamp(6 + 14 * (agent(husband).affect.jealousy / 100)"
                + " + 10 * (agent(husband).affect.tension / 100) + 8 * (agent(husband).need.validation / 100), 0, 34)",
            ["fact('noticed', {a: husband, b: wife}, channel: 'Public')"],
            "Her husband notices a sign and cannot un-notice it: a flush, a look that crossed the room, the way she is "
            + "standing. He does not say anything yet; the beat is his attention going sharp and staying on her.",
            ["physical contact between anyone", "the other man in this beat's contact with her", "undressing",
             "any sexual act", "an accusation made out loud"],
            "Stop when he has noticed and kept it to himself.", new IntensityBand(2, 3), 0,
            IntentionPath: "agent(husband).affect.tension",
            IsBranch: true),

        new("evidence-appears", PublicDiscovery,
            "Evidence appears",
            "Something physical turns up that should not be there: a glass where none should be, a door left unlocked, a "
            + "mark on the sill, her phone face-up with a message on it.",
            "agenda:watchful", Husband, [Husband, Wife],
            "present(husband) and present(wife) and together(husband, wife)"
                // PUBLIC-FACADE-ACTS (2026-11-23): a held facade is a trace the husband can find — the glass, the mark,
                // the door — so evidence may turn up after it even before he has consciously noticed a sign. This is the
                // read that makes `facade-held` a state the discovery side consumes rather than a pretty fact: the
                // facade family writes it, the discovery family picks it up, and `evidence-found` then blocks the facade
                // (the unawareness gate). The two themes stay distinct: the facade act writes the front, the discovery act
                // writes the finding.
                + " and (exists(fact('noticed', {a: husband, b: wife}))"
                + " or exists(fact('facade-held', {a: wife})))"
                + " and not exists(fact('evidence-found', {a: husband, b: wife}))"
                + " and not exists(fact('encouragement-known', {a: husband, b: wife}))",
            "clamp(6 + 12 * (agent(husband).affect.jealousy / 100)"
                + " + 10 * (agent(husband).affect.tension / 100) + 8 * (location(wife).privacy / 100), 0, 30)",
            ["fact('evidence-found', {a: husband, b: wife}, channel: 'Public')"],
            "Something physical turns up that should not be there and her husband is the one holding it: a glass, a "
            + "door, a mark, a message. It is small enough to explain and he does not explain it away.",
            ["physical contact between anyone", "undressing", "any sexual act", "the evidence being destroyed"],
            "Stop when he has the evidence in his hands.", new IntensityBand(2, 3), 0,
            IntentionPath: "agent(husband).affect.tension",
            IsBranch: true),

        new("near-catch", PublicDiscovery,
            "The near-catch",
            "He almost walks in on them: a hand on the door, a voice in the hall, the latch moving - and the moment "
            + "passes with nothing seen.",
            "agenda:watchful", Wife, [Wife, Other, Husband],
            "present(wife) and present(other) and present(husband) and together(wife, other)"
                + " and not exists(fact('near-discovery', {a: husband, b: wife, how: 'heard'}))"
                + " and not exists(fact('encouragement-known', {a: husband, b: wife}))",
            "clamp(8 + 14 * (agent(wife).affect.thrill / 100) + 10 * (agent(wife).affect.tension / 100)"
                + " + 8 * (agent(husband).affect.tension / 100), 0, 36)",
            ["fact('near-discovery', {a: husband, b: wife, how: 'heard'}, channel: 'Public')"],
            "He almost walks in on them: a hand on the door, a voice in the hall, the latch moving. They stop, the room "
            + "holds, and the moment passes with nothing seen - and both of them know how close it was.",
            ["physical contact beyond what already happened", "undressing further", "any sexual act",
             "him actually seeing them", "the door opening"],
            "Stop when the near-catch has passed and nothing was seen.", new IntensityBand(2, 3), 0,
            IntentionPath: "agent(wife).affect.thrill",
            IsBranch: true),

        new("the-question", PublicDiscovery,
            "The question asked",
            "Her husband asks it directly: where she was, who she was with, what the message meant. It is not a "
            + "conversation any more.",
            "agenda:watchful", Husband, [Husband, Wife],
            "present(husband) and present(wife) and together(husband, wife)"
                + " and (exists(fact('noticed', {a: husband, b: wife}))"
                + " or exists(fact('evidence-found', {a: husband, b: wife})))"
                + " and not exists(fact('asked', {a: husband, b: wife}))"
                + " and not exists(fact('encouragement-known', {a: husband, b: wife}))",
            "clamp(6 + 14 * (agent(husband).affect.tension / 100) + 10 * (agent(husband).affect.jealousy / 100)"
                + " + 8 * (agent(husband).disposition.assertiveness / 100), 0, 34)",
            ["fact('asked', {a: husband, b: wife}, channel: 'Public')"],
            "He asks it directly - where she was, who she was with, what the message meant - and he waits for the answer "
            + "in a way that makes the room stop. She has to answer with words.",
            ["physical contact between anyone", "undressing", "any sexual act", "the other man speaking in this beat"],
            "Stop when the question is asked and the room is waiting.", new IntensityBand(2, 3), 0,
            IntentionPath: "agent(husband).affect.jealousy",
            IsBranch: true),

        // ── public-facade-exhibition: display under cover, almost-seen, hidden again ─────────────────────────────────
        new("facade-display", PublicFacadeExhibition,
            "A display under cover, her husband nearby",
            "The husband is in the room and not looking, and she shows the other man something he should not be shown: an "
            + "angle, a lift, a held pose - a display that depends on the husband not turning round.",
            "content:display", Wife, [Wife, Other, Husband],
            "present(wife) and present(other) and present(husband) and together(wife, other)"
                + " and together(wife, husband) and (dyad(wife, other).concealment >= 20 or location(wife).privacy >= 30)"
                + " and not exists(fact('displayed', {a: wife, b: other, what: 'facade.under-cover'}))",
            "clamp(8 + 14 * (agent(wife).affect.thrill / 100) + 10 * (agent(wife).need.attention / 100)"
                + " + 8 * (agent(wife).need.validation / 100), 0, 40)",
            [
                "fact('displayed', {a: wife, b: other, what: 'facade.under-cover', "
                + "deniability: 'deniable', aim: 'incidental'}, channel: 'Private')",
                "add(agent(wife).affect.thrill, 3)",
                "add(agent(other).affect.arousal, 2)",
            ],
            "Her husband is in the room and not looking at her, and she shows the other man something he should not be "
            + "shown: an angle, a lift, a held pose. The display is aimed at the man who can see it and depends on the "
            + "man who cannot turning round.",
            ["physical contact between her and the other man", "the husband seeing the display",
             "the display acknowledged out loud", "undressing fully", "any sexual act"],
            "Stop when the display has been seen by the other man and the husband has not turned round.",
            new IntensityBand(2, 3), 0,
            IntentionPath: "agent(wife).affect.thrill",
            ExtraTags: ["agenda:attention-seeking"],
            TagFamily: PublicFacade),

        new("almost-seen", PublicFacadeExhibition,
            "The game of almost-seen",
            "Her husband's head comes round - and the display is gone by the time his eyes arrive. The room does not "
            + "know, and she knows how close it was.",
            "content:display", Wife, [Wife, Other, Husband],
            "present(wife) and present(other) and present(husband) and together(wife, other)"
                + " and together(wife, husband)"
                + " and exists(fact('displayed', {a: wife, b: other, what: 'facade.under-cover'}))"
                + $" and not exists(fact('{NearlySeenFactType}', {{a: wife, b: other}}))",
            "clamp(8 + 16 * (agent(wife).affect.thrill / 100) + 10 * (agent(husband).affect.tension / 100)"
                + " + 8 * (agent(wife).need.validation / 100), 0, 40)",
            [
                $"fact('{NearlySeenFactType}', {{a: wife, b: other, by: husband, "
                + "what: 'her hand at the hem of her dress'}, channel: 'Public')",
                "add(agent(wife).affect.thrill, 2)",
                "add(agent(husband).affect.tension, 3)",
            ],
            "Her husband's head comes round and the display is gone by the time his eyes arrive: her hand at her hem, "
            + "her knees together, her attention on someone else. He looks, the room is ordinary, and he turns back.",
            ["physical contact between her and the other man", "the husband seeing anything",
             "the display acknowledged out loud", "undressing", "any sexual act"],
            "Stop when he has looked and seen nothing.", new IntensityBand(2, 3), 0,
            IntentionPath: "agent(wife).affect.thrill",
            ExtraTags: ["agenda:attention-seeking"],
            TagFamily: PublicFacade),

        new("hide-it-again", PublicFacadeExhibition,
            "Hiding it after",
            "The display is put away and the room is given nothing to keep: she rearranges herself, the cover goes back, "
            + "her face returns to the party.",
            "content:display", Wife, [Wife, Other, Husband],
            "present(wife) and present(other) and present(husband)"
                + $" and exists(fact('{NearlySeenFactType}', {{a: wife, b: other}}))"
                + $" and not exists(fact('{FacadeHiddenFactType}', {{a: wife, b: other}}))",
            "clamp(6 + 12 * (agent(wife).affect.confidence / 100) + 10 * (agent(wife).affect.guilt / 100)"
                + " + 8 * (agent(wife).affect.confidence / 100), 0, 30)",
            [
                $"fact('{FacadeHiddenFactType}', {{a: wife, b: other, what: 'her hem, her knees, her face'}}, channel: 'Private')",
                "add(agent(wife).affect.guilt, 2)",
            ],
            "The display is put away: she rearranges herself, the cover goes back, her face returns to the party and the "
            + "room is given nothing to keep. If the other man is still looking, she does not look back.",
            ["physical contact between her and the other man", "the husband seeing anything",
             "the display repeated", "undressing", "any sexual act"],
            "Stop when she is put back together and the room has moved on.", new IntensityBand(1, 2), 0,
            IntentionPath: "agent(wife).affect.guilt",
            ExtraTags: ["agenda:attention-seeking"],
            TagFamily: PublicFacade),
    ];

    /// <summary>Every entry this converter contributes: the seven fact types, then the fourteen acts.</summary>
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
                    $"ThemeFocusActConverter: two focus acts share the id '{entryId}'.");
            }

            entries.Add(Act(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    /// <summary>The pack entry id of an act: the family's short prefix and the act, e.g. <c>brief.slip-away</c>.</summary>
    internal static string EntryIdOf(ActSpec spec)
        => PrefixOf(spec.Family) + "." + spec.Act;

    /// <summary>The short prefix the family's acts are named by (the family, abbreviated where it is long).</summary>
    internal static string PrefixOf(string family) => family switch
    {
        BriefDisappearance => "brief",
        WifeReawakening => "reawaken",
        PublicDiscovery => "discovery",
        PublicFacadeExhibition => "facade",
        _ => throw new DramaConfigurationException(
            "DRAMA-SEED-001",
            $"ThemeFocusActConverter: family '{family}' has no entry-id prefix."),
    };

    private static ContentPackEntry FactType(FactSpec spec) =>
        new(
            CatalogKinds.FactType,
            spec.Id,
            "Global",
            spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "THEME-FOCUS-ACTS (2026-11-22)",
                "the focus fact the " + spec.Id + " act writes")),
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
        // THEME-MODEL MIGRATION: a theme act carries the tag of the theme that PLAYS it (`TagFamily` when the authored
        // family is not a theme), and a branch act carries `branch:discovery` and no family tag at all. The thread tag is
        // the SceneThread vocabulary every content beat carries.
        var tags = new List<string>();
        if (spec.IsBranch)
        {
            tags.Add(BranchDiscovery);
        }
        else
        {
            var themeFamily = spec.TagFamily;
            if (themeFamily is null)
            {
                themeFamily = spec.Family;
            }

            tags.Add(FamilyTag(themeFamily));
        }

        tags.Add(spec.ThreadTag);
        if (spec.ExtraTags is not null)
        {
            tags.AddRange(spec.ExtraTags);
        }

        tags.Sort(StringComparer.Ordinal);

        var payload = new Storylet(
            Initiator: new StoryletInitiator(spec.Initiator, null),
            Intention: new StoryletIntention(
                $"{spec.IntentionPath} >= 0",
                $"1 + {spec.IntentionPath}"),
            Roles: [.. spec.Roles.Select((role, order) => new StoryletRole(role, "true", true, order))],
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
            // D-147: the spec's destination policy, when the beat is an engine-authored move (slip-away).
            Relocation: spec.Relocation,
            IntensityBand: spec.Band,
            // The one-per-session rule is the act's own committed fact (`not exists(...)` above), so the cooldown only
            // has to prevent a re-draw inside its own beat. A step block is only used where the spec says so.
            Cooldown: new StoryletCooldown(null, spec.CooldownSteps, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            EntryIdOf(spec),
            "Global",
            spec.Title,
            spec.Description,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "THEME-FOCUS-ACTS (2026-11-22)",
                $"theme focus act {spec.Family}/{spec.Act}")),
            MigrationCommon.Serialize(payload));
    }

    /// <summary>
    /// A theme act's family gate plus the act's own state, or — for a branch act — only its own state. The gate is the ONLY
    /// place the theme is named: an act can fire once its family has ignited (see the class: liveness beyond ignition is
    /// derived, not a fact), and never for a family that never ignited. A branch act belongs to no family, so it is not
    /// gated on any theme; what it gates on is the husband's knowledge (see <see cref="PublicDiscovery"/>).
    /// </summary>
    internal static string Preconditions(ActSpec spec)
    {
        if (spec.IsBranch)
        {
            return spec.StateGate;
        }

        var themeFamily = spec.TagFamily;
        if (themeFamily is null)
        {
            themeFamily = spec.Family;
        }

        return $"exists(fact('theme-ignited', {{theme: '{themeFamily}'}})) and {spec.StateGate}";
    }
}
