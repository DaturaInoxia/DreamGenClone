using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-6 (G): the fact types CONTENT-S2 section 3.2 lists beside the 49 legacy events — the knowledge set (Disclosure and
/// Perception), the presence set (Presence), the intimacy ladder fact, and the party texture facts. The knowledge facts
/// carry a <c>believe(...)</c> influence so a perceiver forms a belief; without one a perceived fact stays a fact.
/// </summary>
public static class KnowledgeFactTypeConverter
{
    private sealed record FactSpec(
        string FactTypeId,
        FactCategory Category,
        OutcomeClass? OutcomeClass,
        string Description,
        IReadOnlyList<FactArg> Args,
        IReadOnlyList<FactInfluence> Influence,
        IReadOnlyList<string> Effects,
        PresenceEffect? PresenceEffect = null,
        /// <summary>
        /// GENESIS-PROPOSABLE (2026-11-24): true only for a fact a genesis backstory may assert about a character's
        /// history. The two social texture facts below are the only ones in this converter; every knowledge, presence,
        /// ladder and bookkeeping type stays false.
        /// </summary>
        bool GenesisProposable = false);

    private static readonly IReadOnlyList<FactSpec> Specs =
    [
        Disclosure("told", "A character puts a hidden truth into words for another: the affair, a betrayal, or a secret "
            + "that changes what the other knows. Not ordinary conversation, a hint, or something the other already knew."),
        Disclosure("asked", "A character demands or presses for something that matters: the truth, an explanation, a "
            + "promise. Not small talk, and not a request for a small favour."),
        Disclosure("lied", "A character tells a lie about something that matters: the affair, where they were, who they "
            + "were with. Not a social fib, a joke, or a lie of omission."),
        // THE CHEATING GRADIENT (2026-11-23): the three knowledge facts a betrayal moves through carry the weight of what
        // was actually done (`gravity` 1-100, `band` contact/hands/mouth/sex, `what` in plain words). The engine stamps
        // them at commit (BetrayalPass), so her confession and his discovery read "a blowjob" (45) rather than the binary
        // "cheated", and the arc's consummation milestone can read the sex band. Optional: a discovery of something that
        // is not a betrayal carries none of them.
        Disclosure("confessed", "A character admits the affair, a betrayal, or what they did, to the person it touches. "
            + "Not an apology for a small fault, and not a partial admission that keeps the core hidden. "
            + "gravity/band/what record how much of a betrayal it was.", BetrayalArguments()),
        Disclosure("feigns-innocence", "A character who knows something acts as if they do not: denies it, plays dumb, or "
            + "asks a question whose answer they already have. Not genuinely not knowing."),
        Perception("noticed", "A character perceives a sign that something is wrong or hidden: a mark, a lie slipping, a "
            + "mood that does not fit. Not an ordinary glance, and not a conclusion drawn without a sign."),
        // S4 (SCENE-FRAMING DESIGN D.2/D.3): a suspicion records HOW it was formed, because a glimpse, a sound, hearsay and
        // an excuse that does not add up are not worth the same. The confidence is scored from it at commit
        // (EvidenceScale); a suspicion always scores BELOW a discovery, which is what lets a suspecting husband keep the
        // story going (path vii). Values: saw | heard | told | found-evidence | cover-failure | excuse.
        new("suspected", FactCategory.LoadBearing, OutcomeClass.Perception,
            "A character forms a specific suspicion about another and acts on it: a pointed question, a story checked, a "
            + "watch kept. `how` is the evidence it was formed from: `saw` (a partial sighting), `heard` (a sound), `told` "
            + "(hearsay), `found-evidence` (a photograph, a receipt), `cover-failure` (a cover was not where it should "
            + "have been), `excuse` (a story that does not add up). Not vague unease, and not a suspicion already "
            + "confirmed.",
            [Agent("a"), Agent("b"), new FactArg("how", FactArgType.Text, false)],
            [new FactInfluence("a", [Believe("suspected")])],
            []),
        Perception("discovered", "A character learns a specific hidden fact he did not know, named in `what` (the affair, "
            + "a lie, who was where) from evidence, a witness, or being caught. Not a scene he merely witnessed (the find "
            + "writes found-out/watched), not ordinary news, and not merely suspecting. gravity/band record how much of a "
            + "betrayal he learned about.",
            [
                new FactArg("gravity", FactArgType.Number, false),
                new FactArg("band", FactArgType.Text, false),
                new FactArg("what", FactArgType.Text, true),
            ]),
        // S4: `hides-knows` is the pack's pretence fact, and every shipped `believe(...)` passed `pretence: ''`, so the
        // field the prompt renders was never populated (AWARENESS-PROFILES-FIT D.8). The pretence is what this fact MEANS,
        // so it is spelled here once instead of being left to each caller.
        new("hides-knows", FactCategory.LoadBearing, OutcomeClass.Perception,
            "A character who knows a specific hidden fact acts to conceal that knowledge: hides evidence, deflects a "
            + "direct question, or lies about what they saw. Not someone who has merely not said it yet.",
            [Agent("a"), Agent("b")],
            [new FactInfluence("a", [Believe("hides-knows", "he knows and shows nothing")])],
            []),
        Perception("alibi-believed", "A character's account of where they were is accepted as true by the person who "
            + "doubted it (a is the one who believes it, b the one whose account it is). Not a story merely told, and not "
            + "one still in question."),
        Perception("alibi-doubted", "A character's account of where they were is questioned: the listener does not "
            + "believe it (a is the one who doubts it, b the one whose account it is). Not a story already accepted."),
        Perception("evidence-found", "A character finds physical or documentary evidence bearing on the affair or a lie: "
            + "a message, a receipt, a photograph, a mark. Not an object merely present in the room. "
            + "gravity/band/what record how much of a betrayal the evidence proves.", BetrayalArguments()),
        Presence("arrived", "A character enters the scene's location on the page: walks in, comes through the door, joins "
            + "the people already there. Not a room being described, a door closing, or someone who was already present."),
        Presence("left", "A character exits the scene's location on the page: walks out, drives away, is gone when the "
            + "scene returns to them. Not crossing the room, and not a step outside that comes back within the beat."),
        Presence("moved", "A character relocates from one place to another across the beat: to another room, another "
            + "building, another part of the grounds. Not a change of posture or a step across the room."),
        new("intimacy-step", FactCategory.LoadBearing, OutcomeClass.Crossing,
            "One coded step of the pair escalation ladder (codes 1a..8g) that the prose actually depicts at the code's "
            + "depth: a real kiss, a touch under clothing, a sexual act. Not a hug, a hand on the shoulder, or a chaste "
            + "touch.",
            [Agent("a"), Agent("b"), new FactArg("code", FactArgType.Text, true)],
            [],
            // W2: escalation must move state. This is the UNIFORM base every landed rung (and any extracted intimacy-step)
            // carries: arousal +2 and need.intimacy -1. A FactType cannot read the rung's depth, so LadderConverter adds
            // the depth-scaled part on the rung itself (arousal +depth, need.intimacy -ceil(depth/2)). A level-1 rung
            // therefore lands at +3 / -2 and a level-8 rung at +10 / -5. Against the drift rates (-2 arousal/hour,
            // +1 need.intimacy/hour) even a level-1 rung more than offsets an hour of drift, and a deep rung offsets
            // several hours of both.
            ["add(agent(a).affect.arousal, 2)", "add(agent(a).need.intimacy, -1)"]),
        new("intimacy-attempt", FactCategory.Texture, OutcomeClass.Crossing,
            "A coded attempt at a step of the pair escalation ladder that did not land (codes 1a..8g); the next rung may "
            + "key on it so a flat attempt still moves the chain.",
            [Agent("a"), Agent("b"), new FactArg("code", FactArgType.Text, true)],
            [],
            []),
        new("theme-step", FactCategory.Texture, OutcomeClass.Crossing,
            "Bookkeeping marker for one themed situation that has happened: theme names the legacy family and code names "
            + "the family's own situation. It moves the theme's next situation forward; it never decides an arc.",
            [
                Agent("a"),
                Agent("b"),
                new FactArg("theme", FactArgType.Text, true),
                new FactArg("code", FactArgType.Text, true),
            ],
            [],
            []),
        // W3: a failed attempt is an event, not silence. One type carries every rebuffed agenda beat and every theme
        // beat that fell flat: a is the actor whose advance failed, b the other party, and beat is the namespaced code
        // (agenda:<tag> or theme:<family>:<stage>) so the arc/inspector can still tell WHICH attempt failed. It is the
        // social counterpart of intimacy-attempt, which the ladder's resist branch already writes and which this type
        // deliberately does not duplicate.
        new("advance-refused", FactCategory.Texture, OutcomeClass.Crossing,
            "A character's advance fell flat: a is the actor whose attempt failed, b the other party, beat the coded "
            + "attempt (agenda:<tag> or theme:<family>:<stage>). A rebuff leaves a trace the arcs can read.",
            [
                Agent("a"),
                Agent("b"),
                new FactArg("beat", FactArgType.Text, true),
            ],
            [],
            []),
        // The texture beats (world/ambient/campground) have no checks and no character state to move, so they record the
        // scene they played. The code is the storylet's own entry id; the sequencing gates read the specific predecessor
        // codes instead of a step counter (A-40).
        new("scene-beat", FactCategory.Texture, OutcomeClass.Presence,
            "A texture scene played: code names the storylet (world.arrival, ambient.round, campground.world.fire...).",
            [new FactArg("code", FactArgType.Text, true)],
            [],
            []),
        Texture("drink-taken", "A character has had another drink.", "add(agent(a).affect.intoxication, 15)", proposable: true),
        Texture("game-played", "A party game was played.", "add(agent(a).need.attention, 5)"),
        Texture("danced", "A character danced.", "add(agent(a).affect.arousal, 5)", proposable: true),
        Texture("stepped-out", "A character stepped outside for air.", "add(agent(a).affect.tension, -5)"),
    ];

    /// <summary>
    /// The curated extraction hint for the legacy semantic-event FactTypes that <see cref="EventTypeConverter"/> builds.
    /// Those entries take their hint from <c>RPThemeSemanticEventMappings.Description</c>, which is a placeholder for
    /// thirteen ids ("Legacy semantic event 'degraded'.") and an under-specified phrase for the other twenty-two. The hint is
    /// the ONLY semantics the extraction prompt gives the model for a pinned type (every load-bearing type is listed on
    /// every step), so a vague hint is a live over-fire: session 99ce0d4b step 3 extracted <c>forbidden-touch</c> from a
    /// wife straightening her husband's collar because the hint was "Physical contact charged with forbidden attraction."
    /// Each text below names the observable event and, where the risk is real, the ordinary act that is NOT it. The text
    /// lives beside this converter's own hints because both converters write the same field; <see cref="EventTypeConverter"/>
    /// applies it with <see cref="DescribeLegacyEvent"/>.
    /// </summary>
    private static readonly IReadOnlyDictionary<string, string> CuratedEventDescriptions =
        new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["forbidden-touch"] = "Physical contact the situation forbids and that carries sexual intent (a is the "
                + "character for whom it is forbidden, b the person they touch): a touch between the wife and the other "
                + "man that both know crosses the line, or a spouse's touch that betrays the affair or crosses a boundary "
                + "one of them has stated. Not ordinary affection, grooming, a greeting, helping someone with their "
                + "clothing, or a long-married couple's casual touch — straightening a husband's collar, however "
                + "deliberate, is not this fact.",
            ["betrayal-committed"] = "A character commits a betrayal of the marriage or of a trust: a sexual or romantic "
                + "act with someone else, or a deliberate breach of a promise that matters. Not a small letdown, a white "
                + "lie, or a secret kept to spare someone's feelings.",
            ["boundary-asserted"] = "A character states and holds a limit in the scene: refuses an act, names what they "
                + "will not do, and the other party accepts it. Not a passing hesitation, and not a limit stated and then "
                + "overridden.",
            ["choosing-husband"] = "A character deliberately chooses the husband over the other man in a moment that could "
                + "have gone either way: declines the other's invitation, leaves with the husband, ends the affair. Not "
                + "routine marital affection.",
            ["cock-reveal"] = "A character's erect penis is exposed to another character in the scene. Not a description "
                + "of arousal that stays covered.",
            ["consensual-corruption"] = "A character knowingly takes a step into transgression they would once have "
                + "refused, and wants it: agrees to the act, asks for it, comes back for more. Not being pressured, and "
                + "not a first accidental touch.",
            ["cum-on-face"] = "Ejaculation lands on a character's face in the scene. Not a description of sex that does "
                + "not name it.",
            ["degraded"] = "One character humiliates or uses another in an intimate moment (orders them, demeans them, "
                + "treats them as an object) and the other submits. Not teasing, a joke, or a game both of them enjoy.",
            ["desire-spoken"] = "A character says out loud that they want someone or something sexual: names the desire, "
                + "asks for it, admits it in words. Not a look, a touch, or an implication.",
            ["dual-stimulation"] = "A character is stimulated in two ways at once in the scene (two partners, hands and "
                + "mouth, touch with penetration) and the prose shows both. Not a single act described at length.",
            ["emotional-surrender"] = "A character stops resisting an attraction or the affair and lets it carry them: "
                + "admits the feeling and acts on it in the scene. Not a moment of weakness they pull back from.",
            ["emotional-transference"] = "A character's feeling for one person is displaced onto another and the scene "
                + "shows it: seeking from the other man what the husband no longer gives, or answering the husband as if "
                + "he were the other man. Not ordinary tenderness.",
            ["encounter-completed"] = "A sexual encounter reaches its end in the scene: release, a clear finish, and the "
                + "pair separating. Not a scene that cuts away before it is over.",
            ["exclusion-felt"] = "The husband is visibly left out of what the others share (not addressed, not chosen, "
                + "watching from outside) and the scene shows his reaction. Not ordinary solitude.",
            ["excuse-cover"] = "A character gives a false reason for their absence, mood, or a trace: an invented errand, "
                + "a tiredness that is not real, a story that covers the affair. Not a true explanation, and not a refusal "
                + "to explain.",
            ["guilt-recommitment"] = "A character turns guilt into repair: apologizes, recommits to the marriage, and acts "
                + "on it in the scene. Not a passing pang of guilt.",
            ["husband-arousal"] = "The husband's arousal is shown in the scene: an erection, a visible physical reaction, "
                + "or him acting on it (a is the husband, b is who or what aroused him). Not him noticing the wife's body "
                + "without a physical response.",
            ["husband-attentive"] = "The husband gives the wife focused attention the scene shows: asks about her, watches "
                + "her, chooses her over the room. Not routine co-presence or a single kind line.",
            ["husband-neglect-felt"] = "The husband neglects the wife in a way the scene shows (absorbed elsewhere, "
                + "dismissive, gone from the moment) and she registers it. Not him being busy for a beat.",
            ["loyalty-reaffirmed"] = "A character reaffirms loyalty to the marriage in words or a decisive act: turns the "
                + "other man down, declares the commitment, chooses the husband publicly. Not a warm moment that merely "
                + "implies it.",
            ["lying-to-husband"] = "A character tells the husband a direct lie about the affair or her whereabouts, and he "
                + "does not see through it. Not a lie of omission, and not a lie told to someone else.",
            ["mutual-engagement"] = "Two or more characters are both actively involved in the same intimate act, and the "
                + "prose shows each one's participation. Not one character acting while the other merely allows it.",
            ["near-discovery"] = "The affair or a betrayal is nearly exposed: someone almost sees, hears, or walks in on "
                + "it and the moment passes. Not an actual discovery, and not a risk that exists only in someone's mind. "
                + "a is the person who nearly found out, b the one nearly caught. Fill `how` with the evidence: `saw` (he "
                + "glimpsed them), `heard` (a sound through a wall or a door), `told` (someone said something), or "
                + "`found-evidence` (a mark, a receipt, a photograph).",
            ["no-exclusion"] = "Everyone present in an intimate scene takes part and the prose shows it; no one is left "
                + "watching from outside. Not mere physical presence in the room.",
            ["orgasm"] = "A character reaches orgasm in the scene and the prose shows it. Not arousal without release.",
            ["resistance-breaks"] = "The wife stops refusing an act or an advance she was resisting and allows it, in the "
                + "scene. Not a first hesitation, and not a limit she states and keeps.",
            ["secret-voyeur-watch"] = "A character secretly watches a sexual or intimate act they are not part of, "
                + "without being seen. Not overhearing, and not watching openly.",
            ["seduction-push"] = "The other man makes a deliberate move to escalate: a sexual suggestion, a touch that asks "
                + "for more, an invitation he expects answered. Not charm, banter, or ordinary attentiveness.",
            ["self-reclamation"] = "A character reclaims agency or self-respect in the scene: names what they want, "
                + "refuses to be used, chooses themself, and acts on it. Not a private resolution with no act.",
            ["sexual-release"] = "A character has an orgasm or sexual release in the scene. Not arousal that does not "
                + "reach release.",
            ["shared-pleasure"] = "Two characters each experience pleasure in the same act and the prose shows both. Not "
                + "one character's pleasure described from outside.",
            ["wet-pussy"] = "A woman's arousal is made visible or described in the scene (wetness). Not a general "
                + "statement that she is turned on.",
            ["wife-desire-other"] = "The wife admits or acts on desire for the other man in the scene: says it, seeks him "
                + "out, responds to him. Not a passing appraisal of an attractive man.",
            ["wife-desire-others"] = "The wife admits or acts on desire for a man who is not her husband (including the "
                + "other man) in the scene. Not a general observation that other men are attractive.",
            ["wife-orgasm"] = "The wife reaches orgasm in the scene and the prose shows it (a is the wife). Not arousal "
                + "without release.",
        };

    /// <summary>
    /// ARCHITECTURE-V2 section 14 (amended 2026-11-10): the observability of every type this converter emits. The rule is
    /// whether prose can <b>show</b> the fact: an <c>Observable</c> type names an event a scene can depict (a telling, a
    /// touch, an arrival, a discovery), and an <c>Interpretive</c> type names a reading of a scene that a model reading
    /// prose can only infer (attentiveness, suspicion, hidden knowledge, a belief about someone's alibi).
    /// <para>
    /// Explicit and total: there is no default. <see cref="Observability"/> throws <c>DRAMA-SEED-001</c> for a type this
    /// table does not classify, so a new fact type cannot be added without deciding what kind of claim it is.
    /// </para>
    /// </summary>
    private static readonly IReadOnlyDictionary<string, FactObservability> ObservabilityById =
        new SortedDictionary<string, FactObservability>(StringComparer.Ordinal)
        {
            // Disclosure. A telling, a question, a lie, a confession are speech acts the prose shows. Pretending not to
            // know is a claim about intent (the act is ordinary; the pretence is the reading).
            ["told"] = FactObservability.Observable,
            ["asked"] = FactObservability.Observable,
            ["lied"] = FactObservability.Observable,
            ["confessed"] = FactObservability.Observable,
            ["feigns-innocence"] = FactObservability.Interpretive,

            // Perception. Noticing, discovering and finding evidence are events; a suspicion, hidden knowledge and a
            // listener's belief about an alibi are states of mind the prose can only suggest.
            ["noticed"] = FactObservability.Observable,
            ["discovered"] = FactObservability.Observable,
            ["evidence-found"] = FactObservability.Observable,
            ["suspected"] = FactObservability.Interpretive,
            ["hides-knows"] = FactObservability.Interpretive,
            ["alibi-believed"] = FactObservability.Interpretive,
            ["alibi-doubted"] = FactObservability.Interpretive,

            // Presence. A character entering, leaving or relocating is shown on the page.
            ["arrived"] = FactObservability.Observable,
            ["left"] = FactObservability.Observable,
            ["moved"] = FactObservability.Observable,

            // Crossing. One coded ladder step at the code's depth is a depicted physical act.
            ["intimacy-step"] = FactObservability.Observable,

            // Texture (async, S3). The physical texture beats are shown; the coded attempt and the coverage markers are
            // bookkeeping about an event the prose showed.
            ["intimacy-attempt"] = FactObservability.Observable,
            ["advance-refused"] = FactObservability.Observable,
            ["theme-step"] = FactObservability.Observable,
            ["scene-beat"] = FactObservability.Observable,
            ["drink-taken"] = FactObservability.Observable,
            ["game-played"] = FactObservability.Observable,
            ["danced"] = FactObservability.Observable,
            ["stepped-out"] = FactObservability.Observable,
        };

    /// <summary>
    /// The declared observability of one fact type. A type this converter emits without a classification fails the
    /// conversion by name: the catalogue may not ship a claim whose kind (event or reading) the engine has not decided.
    /// Internal for the tests that prove the failure, which cannot add a type to <see cref="Specs"/> at run time.
    /// </summary>
    internal static FactObservability RequireObservability(string factTypeId)
    {
        if (ObservabilityById.TryGetValue(factTypeId, out var observability))
        {
            return observability;
        }

        throw new DramaConfigurationException(
            "DRAMA-SEED-001",
            $"KnowledgeFactTypeConverter: FactType '{factTypeId}' has no observability classification. Declare whether it "
            + "names an event prose can show (Observable) or a reading of a scene (Interpretive) - ARCHITECTURE-V2 "
            + "section 14, amended 2026-11-10.");
    }

    /// <summary>
    /// The description and extraction hint for one legacy semantic event: the curated text when this converter has one,
    /// otherwise the legacy row's own description. <see cref="EventTypeConverter"/> owns the payload; the curated fact-type
    /// text lives here so every hand-written hint has one home.
    /// </summary>
    public static string DescribeLegacyEvent(string eventId, string legacyDescription)
        => CuratedEventDescriptions.TryGetValue(eventId, out var curated) ? curated : legacyDescription;

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);
        await Task.Yield();

        var entries = new List<ContentPackEntry>(Specs.Count);
        foreach (var spec in Specs)
        {
            entries.Add(Entry(spec));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static ContentPackEntry Entry(FactSpec spec)
    {
        var payload = new FactType(
            spec.Category,
            RequireObservability(spec.FactTypeId),
            spec.OutcomeClass,
            spec.Args,
            spec.Effects,
            spec.Influence,
            MilestoneCandidate: spec.Category == FactCategory.LoadBearing,
            ExtractionHint: spec.Description,
            PresenceEffect: spec.PresenceEffect,
            GenesisProposable: spec.GenesisProposable);

        return new ContentPackEntry(
            CatalogKinds.FactType,
            spec.FactTypeId,
            "Global",
            spec.FactTypeId,
            spec.Description,
            MigrationCommon.Source(new SourceItem("generated", "CONTENT-S2.md", "section 3.2 " + spec.FactTypeId)),
            MigrationCommon.Serialize(payload));
    }

    private static FactArg Agent(string name) => new(name, FactArgType.Agent, true);

    /// <summary>
    /// <summary>
    /// THE CHEATING GRADIENT: the optional record on the three knowledge facts a betrayal moves through. `gravity` is the
    /// authored weight of the act (1-100), `band` its reading (contact / hands / mouth / sex) and `what` the act in plain
    /// words ("a handjob", "a blowjob", "intercourse"). All three are optional: a discovery that is not about a betrayal
    /// carries none, and a fact written by a fixture keeps its two-agent shape.
    /// </summary>
    private static IReadOnlyList<FactArg> BetrayalArguments() =>
    [
        new FactArg("gravity", FactArgType.Number, false),
        new FactArg("band", FactArgType.Text, false),
        new FactArg("what", FactArgType.Text, false),
    ];

    private static FactSpec Disclosure(
        string id,
        string description,
        IReadOnlyList<FactArg>? extraArgs = null)
    {
        var args = new List<FactArg> { Agent("a"), Agent("b") };
        if (extraArgs is not null)
        {
            args.AddRange(extraArgs);
        }

        return new FactSpec(
            id,
            FactCategory.LoadBearing,
            OutcomeClass.Disclosure,
            description,
            args,
            [new FactInfluence("b", [Believe(id)])],
            []);
    }

    private static FactSpec Perception(
        string id,
        string description,
        IReadOnlyList<FactArg>? extraArgs = null)
    {
        var args = new List<FactArg> { Agent("a"), Agent("b") };
        if (extraArgs is not null)
        {
            args.AddRange(extraArgs);
        }

        return new FactSpec(
            id,
            FactCategory.LoadBearing,
            OutcomeClass.Perception,
            description,
            args,
            [new FactInfluence("a", [Believe(id)])],
            []);
    }

    /// <summary>
    /// A presence fact (ARCHITECTURE-V2 section 16.1 rule 4, amended 2026-11-10). The effect is declared per type so the
    /// committer knows what to do with the address in <c>loc</c>: <c>moved</c> relocates to it, <c>arrived</c> enters it
    /// (default: the beat's recorded place), <c>left</c> departs to it (default: off stage). Without the declaration the
    /// type's facts were recorded and applied to nothing - the defect that left session 2922374f in the guest room for
    /// twelve beats while the prose moved the cast around the house.
    /// </summary>
    private static FactSpec Presence(string id, string description) => new(
        id,
        FactCategory.LoadBearing,
        OutcomeClass.Presence,
        description,
        [Agent("a"), new FactArg("loc", FactArgType.Location, false)],
        [],
        [],
        id switch
        {
            "moved" => PresenceEffect.Move,
            "arrived" => PresenceEffect.Arrive,
            "left" => PresenceEffect.Depart,
            _ => throw new InvalidOperationException(
                $"KnowledgeFactTypeConverter: presence fact type '{id}' has no declared PresenceEffect. Declare whether "
                + "the type moves, arrives or departs its agent (ARCHITECTURE-V2 section 16.1 rule 4)."),
        });

    private static FactSpec Texture(string id, string description, string effect, bool proposable = false) => new(
        id,
        FactCategory.Texture,
        OutcomeClass.Crossing,
        description,
        [Agent("a")],
        [],
        [effect],
        GenesisProposable: proposable);

    /// <summary>
    /// The <c>believe(...)</c> influence every knowledge fact carries. The declared confidence/level is the CONTENT's
    /// fallback; the engine overrides both at commit from the perceived fact's evidence (the fact's own <c>how</c>
    /// argument when it records one, otherwise its observability: an Observable fact is believed at 0.9/level 2, an
    /// Interpretive reading at 0.6/level 1) and stamps the source fact and about-agent there, so the beliefs are not one
    /// constant proposition per holder (AWARENESS-PROFILES-FIT section 1; S4's <see cref="EvidenceScale"/>).
    /// </summary>
    private static string Believe(string factTypeId, string pretence = "")
        => $"believe(perceiver, fact('{factTypeId}', {{a: a, b: b}}), value: true, confidence: 0.7, level: 2, "
            + $"pretence: '{pretence}')";
}
