using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// EROTIC-ARC PHASE 3 (2026-12-02, EROTIC-ARC-PLAN §8 D2 and §9.1): THE OPPOSED REGISTERS OF THE PIVOTAL ACTS.
/// <para>
/// <b>The gap.</b> Before this converter all six pivotal acts were priced the same way — the ladder's own
/// <c>interest</c> over <c>wife.affect.arousal</c> — so her character decided how likely the next rung was and nothing
/// decided <i>how she did it</i>. §8 D2 puts the <c>act.*</c> rung ladder in Phase 3's scope: each rung keeps its
/// intensity band and its mechanical effects, and offers opposed registers of the SAME act, priced on disjoint dims.
/// </para>
/// <para>
/// <b>What this emits.</b> Three registers × six acts = eighteen storylets. Each carries the SAME <c>intimacy-step</c>
/// code as its base act (so <c>ActRungs</c> reads it as the same rung, the ladder's pacing and the funnel tests keep their
/// shape), its own <c>interest</c> over the register's dims (<see cref="RegisterSpec.Interest"/>), its own
/// <c>fact('act-register', {a: wife, b: other, kind})</c> record, the base act's <c>betrayalGravity</c>/<c>betrayalWhat</c>
/// and its band, and a must-include that names the register. The base rows stay exactly as authored: this converter owns
/// VARIANTS only, not the thirty bases (§13's bounded alternative, the one D1 can honour without re-authoring the ladder).
/// </para>
/// <para>
/// <b>Why the base rows are copied into this table.</b> §13 records that the <c>act.*</c> family has no converter — the
/// thirty entries are authored pack files. A register variant cannot read an authored file at convert time (the source
/// database and <c>content/drama</c> are separate inputs), so the bases this converter varies are restated here as
/// the spec rows it emits from: the gate, the code, the mechanical effects, the mechanics, the band and the betrayal
/// weight are all copied from the published payloads, and the variant is the base plus the register's own reading. The
/// values are the base files'; a drift in the authored base will not silently change a variant, because the copy is the
/// reviewable spec.
/// </para>
/// <para>
/// <b>The whole ladder (§8 D2, final batch).</b> The six bases in this file are the pivotal acts the first batch proved
/// the mechanism on. The remaining twenty-four rungs are the same table continued in
/// <c>ActRegisterConverter.ExtendedBases.cs</c> (<see cref="RemainingBaseActs"/>), so <see cref="AllBaseActs"/> is the
/// whole thirty-act ladder and every act of it offers the three registers.
/// </para>
/// <para>
/// <b>One consequence §13 names, accepted here:</b> the same rung code in the effects means <c>LadderPolicy</c> treats a
/// second draw of that code in one scene as <c>ladder:repeat</c>, and the finish-reachability audit de-dupes by code. That
/// is the intended behaviour of an opposed register: one register of a rung per scene, and the register that fired is the
/// one the page and the downstream beats read.
/// </para>
/// </summary>
public static partial class ActRegisterConverter
{
    internal const string Wife = "wife";
    internal const string Other = "other";

    /// <summary>The fact the family writes: which register the rung took. One type, `kind` one of <see cref="RegisterKinds"/>.</summary>
    internal const string RegisterFactType = "act-register";

    /// <summary>The three shared act registers this converter emits (§9.1's family, restricted to the six pivotal acts).</summary>
    internal static readonly IReadOnlyList<string> RegisterKinds = ["hesitant", "hungry", "performative"];

    // ── the base acts the variants are built from ────────────────────────────────────────────────────────────────────

    /// <summary>
    /// One of the six authored <c>act.*</c> bases: everything the variants need to stay the same rung. The gate and the
    /// mechanics are the published payloads' own text; the numbers are the published <c>betrayalGravity</c> /
    /// <c>betrayalWhat</c>.
    /// </summary>
    internal sealed record BaseAct(
        string Id,
        string Title,
        /// <summary>The per-act resistance scale in the willingness gate (kiss 20 … ride 72).</summary>
        int GateBase,
        /// <summary>True when the base's gate carries the window arm (<c>cover</c> / <c>slipped-away</c> / privacy).</summary>
        bool NeedsWindow,
        string Code,
        /// <summary>The base's own <c>intimacy-step</c> effect, carrying <see cref="Code"/>; emitted first by every variant.</summary>
        string IntimacyStep,
        /// <summary>The base's mechanical deltas (arousal / thrill / tension / boundary / his arousal and tension).</summary>
        IReadOnlyList<string> Effects,
        IntensityBand Band,
        string? Relocation,
        bool ExclusivePair,
        IReadOnlyList<string> Tags,
        StoryletMechanics Mechanics,
        IReadOnlyList<string> MustInclude,
        IReadOnlyList<string> MustNot,
        string StopCondition,
        int BetrayalGravity,
        string BetrayalWhat,
        /// <summary>
        /// A state term the base's gate carries BETWEEN the presence/together clause and the arousal floor.
        /// <c>act.show.him</c> is the only one: it is legal only after she has been shown something
        /// (<c>exists(fact('displayed', {a: wife, b: other, what: 'flash.pussy'}))</c>), and a variant must be legal
        /// exactly when the act is. Null for every other act.
        /// </summary>
        string? ExtraPresenceGate = null,
        /// <summary>
        /// CIRCUMSTANCE (2026-12-03, operator: "it is not just the room on its own, it is the circumstance"): an extra
        /// disjunct inside the window arm — the state in which the act is legal even though the room is not private.
        /// The undress act uses <c>alone(wife, other)</c>: the living-room at 3am with everybody in bed is a window.
        /// </summary>
        string? ExtraWindowGate = null,
        /// <summary>
        /// The CEL path the beat's intention reads. The acts are wife-initiated, so it is her arousal — except
        /// <c>act.show.him</c>, whose pull is HIS arousal (he is the one showing himself). Copied from the base so a
        /// variant is never more or less salient than the act it varies, for a reason the register did not name.
        /// </summary>
        string IntentionPath = "agent(wife).affect.arousal",
        /// <summary>
        /// The base act's initiator role. The acts are wife-initiated, except <c>act.show.him</c>, whose pull is HIS
        /// arousal and whose initiator is therefore <c>other</c>. A variant MUST copy it: the intention is evaluated per
        /// actor, so an initiator/intention mismatch (wife initiating on <c>agent(other)</c>) throws DRAMA-CEL-003 on
        /// every step, before any beat is even selected.
        /// </summary>
        string Initiator = "wife",
        /// <summary>
        /// RULING C (2026-12-06): the finish is its own model. An act that CAN finish declares it here; the variant must
        /// copy it, or the same rung would finish in one register and never in another. Null = stop-at-act.
        /// </summary>
        string? StopPoint = null);

    /// <summary>The two clauses every act's contract carries (the authored bases' shared text).</summary>
    private const string WillingParticipant =
        "She is a willing participant — this is not done to her, she is in it.";

    private const string OneActPerBeat =
        "The beat ends on this act, not on the next one: one act per beat.";

    private static readonly IReadOnlyList<string> BaseTags = ["ladder", "content:om", "agenda:pursue"];

    private static readonly IReadOnlyList<string> BaseMustNot =
    [
        "a fade to black or a cut away before the act is on the page",
        "a new act starting in this beat",
    ];

    private const string BaseStopCondition = "the act is on the page and finished";

    /// <summary>
    /// The six pivotal bases (§13's bounded alternative names exactly these): the kiss, the two grinds and the three
    /// penetrative forms. Their <c>mechanics</c> are the authored payloads' six strings.
    /// </summary>
    internal static readonly IReadOnlyList<BaseAct> BaseActs =
    [
        new("act.kiss",
            "act.kiss",
            GateBase: 20,
            NeedsWindow: false,
            Code: "1c",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '1c', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 8)",
                "add(agent(wife).affect.thrill, 4)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 4)",
                "add(agent(other).affect.tension, 4)",
            ],
            Band: new IntensityBand(1, 2),
            Relocation: null,
            ExclusivePair: false,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "her hand at the back of his neck, his at her waist, holding her in",
                Body: "her body turned fully into his, her chin lifting",
                Sound: "the wet of it, a small sound from her throat",
                Response: "he deepens it, she lets him",
                Pacing: "from light to deep and hold it there",
                StopHint: "before hands go anywhere else"),
            MustInclude:
            [
                "Her mouth on his — the kiss as the act itself: where it starts, how it deepens, what her hands do while "
                + "it happens.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 10,
            BetrayalWhat: "a kiss"),

        new("act.grind.through-cloth",
            "act.grind.through-cloth",
            GateBase: 38,
            NeedsWindow: false,
            Code: "1g",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '1g', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 10)",
                "add(agent(wife).affect.thrill, 6)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 5)",
                "add(agent(other).affect.tension, 4)",
            ],
            Band: new IntensityBand(1, 3),
            Relocation: null,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "his hands on her hips, holding her in to him; hers fisted in his shirt",
                Body: "her hips pushed into his, his cock pressed hard along her, the cloth between them the only "
                    + "thing left in the way",
                Sound: "the drag of denim, her breath going out at his throat",
                Response: "she pushes her hips into his and stops pretending it is an accident",
                Pacing: "slow pressure building to a rhythm",
                StopHint: "while they are still dressed"),
            MustInclude:
            [
                "Hips pushed together and grinding — his cock pressed hard along her, the cloth at the point of "
                + "contact between them, and no cloth removed.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 12,
            BetrayalWhat: "grinding against him clothed"),

        new("act.grind.bare",
            "act.grind.bare",
            GateBase: 48,
            // 2026-12-02 (D-160/the b27823f8 read): bare at the contact needs somewhere the pair can be bare. The
            // window arm is what makes the rung legal only where there is cover, a slip-away, or real privacy — the
            // living-room night wrote it in a public party room, because a bare-rung act had no privacy requirement.
            NeedsWindow: true,
            Code: "2e",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '2e', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 12)",
                "add(agent(wife).affect.thrill, 6)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 6)",
                "add(agent(other).affect.tension, 3)",
            ],
            Band: new IntensityBand(2, 4),
            // The window arm above and the relocation belong together (ActRelocationTests' invariant): an act that
            // needs privacy for its contact MOVES the pair somewhere private when the room cannot give it.
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "his hands on her hips or her arse, hers braced on his shoulders",
                Body: "her pussy sliding up and down the length of his cock, wet along him, her hips rolling into "
                    + "the drag",
                Sound: "skin on skin, the wet drag of her along him, her breath in his mouth",
                Response: "she gets wetter against him and does not stop",
                Pacing: "slow drag then quick",
                StopHint: "before either of them comes"),
            MustInclude:
            [
                "Her wet pussy sliding up and down the length of his cock, the whole length of him between her "
                + "folds, nothing between them at the point of contact and neither of them inside the other.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 30,
            BetrayalWhat: "grinding naked against him"),

        new("act.penetrative.ride",
            "act.penetrative.ride",
            GateBase: 72,
            NeedsWindow: true,
            Code: "8d",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '8d', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 16)",
                "add(agent(wife).affect.thrill, 8)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 8)",
                "add(agent(other).affect.tension, 1)",
            ],
            Band: new IntensityBand(5, 5),
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "her hands on his chest or braced behind her, his hands on her hips",
                Body: "her on top, astride him, setting the angle and the pace",
                Sound: "her breathing and the wet of it, his voice saying her name",
                Response: "she takes what she wants and watches him while she does it",
                Pacing: "her pace, slow and then not",
                StopHint: "before he finishes"),
            MustInclude:
            [
                "Her on top, setting the pace, taking what she wants.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 80,
            BetrayalWhat: "him inside her"),

        new("act.penetrative.missionary",
            "act.penetrative.missionary",
            GateBase: 62,
            NeedsWindow: true,
            Code: "6b",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '6b', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 15)",
                "add(agent(wife).affect.thrill, 7)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 8)",
                "add(agent(other).affect.tension, 2)",
            ],
            Band: new IntensityBand(5, 5),
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "his hands braced either side of her, hers on his back and then his hips",
                Body: "her on her back, her legs round him, him over her and inside her",
                Sound: "the wet of it, the bed moving, her voice at his ear",
                Response: "she lifts her hips to meet him and holds him there",
                Pacing: "slow to deep, then a rhythm she sets with her heels",
                StopHint: "before he finishes"),
            MustInclude:
            [
                "Her on her back and him over her: the act named plainly, the rhythm and the noise of it, no fade and no "
                + "cut away.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 80,
            BetrayalWhat: "him inside her"),

        new("act.penetrative.behind",
            "act.penetrative.behind",
            GateBase: 68,
            NeedsWindow: true,
            Code: "7a",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '7a', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 16)",
                "add(agent(wife).affect.thrill, 8)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 8)",
                "add(agent(other).affect.tension, 1)",
            ],
            Band: new IntensityBand(5, 5),
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "his hands on her hips pulling her back onto him; her palms flat on the bed or the floor",
                Body: "on her hands and knees with him behind her, her back arched",
                Sound: "the slap of it, her voice pitched forward",
                Response: "she pushes back to meet him and does not slow down",
                Pacing: "hard from the start, then harder",
                StopHint: "before he finishes"),
            MustInclude:
            [
                "On her hands and knees with him behind her (doggy style): her palms flat and knees taking her weight, his "
                + "hands on her hips, the act named plainly and the noise of it.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 80,
            BetrayalWhat: "him inside her"),
    ];

    // ── the registers ────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// One register: how the same rung is done. <paramref name="Interest"/> is its own reading of her state (the top
    /// weighted dimension is what the sibling-interest lint compares); <paramref name="ResponseSuffix"/> adjusts the base
    /// act's mechanics; <paramref name="MustInclude"/> names the register in the contract.
    /// </summary>
    internal sealed record RegisterSpec(
        string Kind,
        string Interest,
        string ResponseSuffix,
        string MustInclude);

    /// <summary>
    /// The three registers of §9.1 this phase emits. The dims are disjoint at the top by construction: conscience for the
    /// hesitant register, appetite for the hungry one, exhibitionism for the performative one — and the base rung's own top
    /// is arousal, so all four storylets at a rung are distinguished by character, not by a reworded neighbour.
    /// </summary>
    internal static readonly IReadOnlyList<RegisterSpec> RegisterSpecs =
    [
        new("hesitant",
            "clamp(6 + 30 * (agent(wife).disposition.conscience / 100)"
                + " + 18 * (agent(wife).affect.guilt / 100), 0, 100)",
            "and she hates herself a little for it, and does not stop",
            "The register is hesitant: she does it and hates it a little — the page shows the moment she almost stops, "
                + "and then she goes on."),

        new("hungry",
            "clamp(6 + 30 * (agent(wife).need.sexual / 100)"
                + " + 18 * (agent(wife).affect.arousal / 100), 0, 100)",
            "and she takes it before the thought finishes",
            "The register is hungry: she takes it before the thought finishes — her appetite is the reason, and the page "
                + "shows her moving first."),

        new("performative",
            "clamp(6 + 30 * (agent(wife).disposition.exhibitionism / 100)"
                + " + 18 * (agent(wife).affect.thrill / 100), 0, 100)",
            "and she does it for the room, for being seen",
            "The register is performative: she does it for the room, for being seen — the page shows her awareness of who "
                + "is watching and her pleasure in it."),
    ];

    // ── the fact type ────────────────────────────────────────────────────────────────────────────────────────────────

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
        new(RegisterFactType,
            "Which register the act took",
            "The register an encounter's pivotal act was done in: `a` is the wife (the one who acted), `b` the other man, "
            + "`kind` one of `hesitant` (she does it and hates it a little, and then goes on), `hungry` "
            + "(she takes it before the thought finishes) or `performative` (she does it for the room, for being seen). "
            + "It is the record the aftermath, the husband's stance and the betrayal gradient can read, so 'she "
            + "surrendered' and 'she dared' need not lead to the same next night. Not an event on its own: the act is the "
            + "`intimacy-step` beside it, and this fact says only HOW it was done.",
            FactCategory.LoadBearing, FactObservability.Observable, OutcomeClass.Perception,
            [
                new FactArg("a", FactArgType.Agent, true),
                new FactArg("b", FactArgType.Agent, true),
                new FactArg("kind", FactArgType.Text, true),
            ],
            "Never extracted. The act-register variants write it on the Private channel from their own effects: the register "
            + "is chosen by the selector from her state, never guessed from prose. kind is hesitant | hungry | performative."),
    ];

    // ── the emitter ──────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Every base act the variants are emitted from: the six pivotal acts of this file, then the remaining twenty-four
    /// rungs of the ladder (the extended bases file, §8 D2's full scope).
    /// </summary>
    internal static IReadOnlyList<BaseAct> AllBaseActs => [.. BaseActs, .. RemainingBaseActs];

    /// <summary>Every entry this converter contributes: the one fact type, then the three registers of all thirty acts.</summary>
    public static IReadOnlyList<ContentPackEntry> Convert()
    {
        var entries = new List<ContentPackEntry>(Facts.Count + (AllBaseActs.Count * RegisterSpecs.Count));
        foreach (var fact in Facts)
        {
            entries.Add(FactType(fact));
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var act in AllBaseActs)
        {
            foreach (var register in RegisterSpecs)
            {
                var entryId = EntryIdOf(act, register);
                if (!seen.Add(entryId))
                {
                    throw new DramaConfigurationException(
                        "DRAMA-SEED-001",
                        $"ActRegisterConverter: two register acts share the id '{entryId}'.");
                }

                entries.Add(Act(act, register));
            }
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    /// <summary>The pack entry id of a variant: the base act's id plus the register (<c>act.kiss.hungry</c>).</summary>
    internal static string EntryIdOf(BaseAct act, RegisterSpec register) => act.Id + "." + register.Kind;

    /// <summary>
    /// The base act's own gate, restated once: both principals present and co-located, the per-act arousal floor scaled by
    /// the line she has drawn, the scene's boundary guard, and — for the 3x+ acts — the window arm that makes a private act
    /// legal. It is the published precondition of the base file.
    /// </summary>
    internal static string Preconditions(BaseAct act)
    {
        var gate = "present(wife) and present(other) and together(wife, other)";
        // The one base whose gate carries a state term between the presence clause and the floor (see BaseAct).
        if (act.ExtraPresenceGate is not null)
        {
            gate += " and " + act.ExtraPresenceGate;
        }

        gate += " and agent(wife).affect.arousal >= min(" + act.GateBase
            + " * (0.5 + ((agent(wife).disposition.boundaryFirmness / 100"
            + " + agent(wife).disposition.conscience / 100) / 2)), 92)"
            + " and (count(fact('scene-open', {a: wife, b: other}))"
            + " <= count(fact('scene-close', {a: wife, b: other}))"
            + " or not exists(fact('boundary-asserted', {a: wife, b: other, scene: world.scene.number})))";

        if (act.NeedsWindow)
        {
            gate += " and (exists(fact('cover', {a: wife, b: other}))"
                + " or exists(fact('slipped-away', {a: wife}))"
                + " or location(wife).privacy >= 50";
            if (!string.IsNullOrWhiteSpace(act.ExtraWindowGate))
            {
                gate += " or " + act.ExtraWindowGate;
            }

            gate += ")";
        }

        return gate;
    }

    /// <summary>
    /// The mechanical effects of the rung: the base act's own <c>intimacy-step</c> (same code, so ActRungs reads the same
    /// rung), the register's record immediately after it, then the base act's own deltas. The physical act does not change;
    /// only the record of HOW it happened is added.
    /// </summary>
    internal static IReadOnlyList<string> Effects(BaseAct act, RegisterSpec register)
    {
        var effects = new List<string>(act.Effects.Count + 2)
        {
            act.IntimacyStep,
            "fact('" + RegisterFactType + "', {a: wife, b: other, kind: '" + register.Kind + "'}, "
                + "channel: 'Private')",
        };
        effects.AddRange(act.Effects);
        return effects;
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
                "EROTIC-ARC PHASE 3 (2026-12-02)",
                "the register record the act.* variants write and the night's later beats read")),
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

    private static ContentPackEntry Act(BaseAct act, RegisterSpec register)
    {
        var tags = new List<string>(act.Tags);
        tags.Sort(StringComparer.Ordinal);

        var payload = new Storylet(
            Initiator: new StoryletInitiator(act.Initiator, null),
            Intention: new StoryletIntention(
                act.IntentionPath + " >= 10",
                act.IntentionPath),
            Roles:
            [
                new StoryletRole(Wife, "true", true, 0),
                new StoryletRole(Other, "true", true, 1),
            ],
            Preconditions: Preconditions(act),
            Interest: register.Interest,
            Tags: tags,
            Checks: [],
            Effects: Effects(act, register),
            Contract: new StoryletContract(
                [.. act.MustInclude, register.MustInclude],
                act.MustNot,
                act.StopCondition,
                []),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(5, 20),
            Gap: new MinuteRange(0, 0),
            IntensityBand: act.Band,
            Cooldown: new StoryletCooldown(null, 1, new StoryletScope()),
            Milestones: [],
            ClosesBasins: [],
            // The same destination policy as the base: a warm-up stays in the room (the 1x/2x acts carry no relocation),
            // and a private act that needs the window still declares `private-if-needed`.
            Relocation: act.Relocation,
            ExclusivePair: act.ExclusivePair ? true : null,
            StopPoint: act.StopPoint,
            BetrayalGravity: act.BetrayalGravity,
            BetrayalWhat: act.BetrayalWhat,
            // The base act's own mechanics, adjusted for the register's response. The hands, body, sound, pacing and stop
            // line are the physical act; only HOW she answers changes.
            Mechanics: act.Mechanics with
            {
                Response = act.Mechanics.Response + " " + register.ResponseSuffix,
            });

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            EntryIdOf(act, register),
            "Global",
            "Act register: " + act.Title + " (" + register.Kind + ")",
            "The " + register.Kind + " register of " + act.Id + ": the same act at the same rung code " + act.Code
                + ", done for the register's reason. " + register.MustInclude,
            MigrationCommon.Source(new SourceItem(
                "generated",
                "EROTIC-ARC PHASE 3 (2026-12-02)",
                "register variant of " + act.Id + "; rung code " + act.Code + "; register " + register.Kind)),
            MigrationCommon.Serialize(payload));
    }
}
