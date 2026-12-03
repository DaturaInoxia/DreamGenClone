using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// One cast binding for a scenario's Drama setup. <see cref="ExpectedLegacyRole"/> is the legacy
/// <c>CharacterRoleCatalog</c> name the scenario row must carry for this member: the definition's presets and voice
/// describe that role, so a row whose role no longer matches is a named conversion failure, never a silent remap.
/// A member whose <see cref="AgentId"/> is not a character of the scenario row is only legal for a background member,
/// which carries its authored name instead.
/// </summary>
internal sealed record ScenarioCastSpec(
    string AgentId,
    string CharacterDefinitionId,
    string ExpectedLegacyRole,
    bool Principal,
    string? BackgroundDisplayName);

/// <summary>One pair whose origin the scenario leaves open (genesis proposes it).</summary>
internal sealed record ScenarioPairSpec(string A, string B);

/// <summary>One couple and the marriage presets genesis may draw, plus any stated sex-life facts.</summary>
internal sealed record ScenarioCoupleSpec(
    string A,
    string B,
    IReadOnlyList<PresetOption> Marriage,
    CoupleStated? Stated);

/// <summary>
/// One location. When <see cref="Description"/> is null the label and description are read from the scenario row's
/// <c>Locations[]</c> entry with <see cref="LegacyLocationId"/>; when it is set the spec is the authored source (The
/// Party's prose). <see cref="LegacyLocationId"/> is the legacy id the opening and the production link resolve through
/// (a GUID where the row has one, the scenario row's own location id otherwise).
/// </summary>
internal sealed record ScenarioLocationSpec(
    string Id,
    string? Label,
    string LegacyLocationId,
    decimal Privacy,
    IReadOnlyList<string> Adjacent,
    string? Description,
    IReadOnlyList<string>? Surfaces = null,
    string? UndressLimit = null,
    IReadOnlyList<string>? Facilities = null,
    string? Sound = null,
    bool? WalkIn = null,
    string? Opportunity = null,
    /// <summary>
    /// 2026-11-21: whose room the place is (<c>husband-wife</c>, <c>other</c>, <c>shared</c>, <c>none</c>). Authored on
    /// every place, because the escalation's private relocation ranks by suitability for the affair, not privacy alone.
    /// </summary>
    string? OwnerRole = null);

/// <summary>
/// S2 (SCENE-FRAMING DESIGN E.1(b)): one authored environment declaration for a scenario. <see cref="When"/> is CEL over
/// committed state; the FIRST matching declaration wins and the default (last, <c>when: true</c>) guarantees a match.
/// </summary>
internal sealed record ScenarioEnvironmentSpec(
    string Id,
    string Label,
    string Traffic,
    string Discretion,
    string Opportunity,
    string When,
    string? Description = null);

/// <summary>Where one cast member is when the session opens.</summary>
internal sealed record ScenarioPresenceSpec(string AgentId, string LocationId);

/// <summary>
/// THE PARTY AS CONCURRENT ARENAS (2026-11-23): one authored activity of the scenario's evening. <see cref="OpenMinute"/>
/// and <see cref="CloseMinute"/> are wall-clock minutes of the day (the Party starts at 19:00, so 1290 is 21:30) and a
/// window whose close is earlier than its open wraps midnight. <see cref="Draw"/> is the arena's pull (0..1).
/// </summary>
internal sealed record ScenarioActivitySpec(
    string Id,
    string Label,
    string LocationId,
    int OpenMinute,
    int CloseMinute,
    IReadOnlyList<string> ExpectedRoles,
    IReadOnlyList<string> Tags,
    decimal Draw,
    /// <summary>
    /// STEP 11 — THE CHOOSER: the ONE SENTENCE a PASS writes for this activity. Authored with the activity because a pass
    /// is prose, and templates read like templates: the activity's own line is what the operator sees instead of a scene.
    /// </summary>
    string PassProse);

/// <summary>One enabled tendency and its weight.</summary>
internal sealed record ScenarioTendencySpec(string TendencyId, decimal Weight);

/// <summary>
/// A scenario's premise as the conversion authors it (The Party, whose current setup predates the row-derived
/// premise). A null override means the converter reads plot, world and timeframe from the scenario row.
/// </summary>
internal sealed record ScenarioPremiseOverride(string Plot, string World, string TimeFrame);

/// <summary>
/// Everything the deterministic <c>ScenarioSetup</c> conversion knows that is not in the scenario row. The row remains
/// the source for the cast's own names and roles, the authored locations' prose, the opening, and the orientation; the
/// spec supplies the engine-facing bindings the row does not carry (engine roles, privacy, adjacency, presets,
/// tendencies, prologue aspects).
/// </summary>
internal sealed record ScenarioConversionSpec(
    string ScenarioId,
    string Title,
    string TimeframeId,
    string WritingStyleId,
    IReadOnlyList<ScenarioCastSpec> Cast,
    IReadOnlyList<ScenarioPairSpec> Pairs,
    IReadOnlyList<ScenarioCoupleSpec> Couples,
    IReadOnlyList<ScenarioLocationSpec> Locations,
    IReadOnlyList<ScenarioPresenceSpec> StartPresence,
    IReadOnlyList<string> OpeningStoryletIds,
    IReadOnlyList<ScenarioTendencySpec> Tendencies,
    IReadOnlyList<string> BoundaryRuleIds,
    ScenarioSessionDefaults SessionDefaults,
    IReadOnlyList<PrologueAspect> PrologueAspects,
    string Description,
    ScenarioPremiseOverride? Premise,
    /// <summary>S2: the authored environment declarations (at least one; the last is the always-matching default).</summary>
    IReadOnlyList<ScenarioEnvironmentSpec>? Environments = null,
    /// <summary>S2: the id of the always-matching default environment (declared last).</summary>
    string? DefaultEnvironmentId = null,
    /// <summary>
    /// THE PARTY AS CONCURRENT ARENAS (2026-11-23): the evening's concurrent activities. They are what is available at a
    /// minute, never an order the night must play; a scenario that declares none (the campground) has no arenas and the
    /// engine's arena reader is a no-op there.
    /// </summary>
    IReadOnlyList<ScenarioActivitySpec>? Activities = null,
    /// <summary>
    /// THE ARRIVAL PROLOGUE (2026-11-23): the authored text the prologue establishes, replacing the legacy row's opening
    /// when set. The Party's legacy opening puts the couple upstairs in the guest room, which is where the measured night
    /// stranded them; the prologue is now the doorstep and the first beat brings them into the party. The PLACE needs no
    /// override: the Party row's opening names none, so the prologue opens where the first principal starts (the hall),
    /// which is what the Doorstep start presence below is for.
    /// </summary>
    string? OpeningTextOverride = null);

/// <summary>
/// The registered scenario conversions. Adding a scenario is a data addition here plus its character-definition
/// specs: the setup converter reads the scenario row and fails with a named diagnostic when the row, a principal
/// character, an authored location, or the opening is missing, so the pack can never carry a setup that points at a
/// person or place the scenario does not have.
/// </summary>
internal static class ScenarioConversionSpecs
{
    internal const string PartyScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    internal const string CampgroundScenarioId = "135a9237-bcc1-45ee-afa1-ff2f14c49e50";

    internal const string WifeRole = "wife";
    internal const string HusbandRole = "husband";
    internal const string OtherRole = "other";
    internal const string BackgroundRole = "background";

    // The Party's real character ids (scenario a3f6e87d). A setup cast member must name a character of its scenario,
    // so the three main-line agents use those ids. A background agent has no scenario character and keeps a readable id.
    private const string PartyBeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string PartyDeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string PartyKenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

    // Campground Intimacy's real character ids (scenario 135a9237).
    internal const string CampgroundBeckyAgent = "f58f959a-8050-4388-a219-99d2df3446a1";
    internal const string CampgroundKenAgent = "55ed2a0a-e77e-4d5c-aed1-e5aea5d75345";
    internal const string CampgroundDeanAgent = "faee1ec0-1cf3-459e-97d2-ad59717c41ba";

    internal static readonly ScenarioConversionSpec Party = new(
        PartyScenarioId,
        "The Party",
        "timeframe.the-party",
        "style.sultry",
        Cast:
        [
            new(PartyBeckyAgent, "char.becky", "Wife", Principal: true, BackgroundDisplayName: null),
            new(PartyDeanAgent, "char.dean", "OtherMan", Principal: true, BackgroundDisplayName: null),
            new(PartyKenAgent, "char.party-husband", "Husband", Principal: true, BackgroundDisplayName: null),
            new("host", "char.host", "Background Characters", Principal: false, BackgroundDisplayName: "Graham"),
            new("guest-1", "char.guest-1", "Background Characters", Principal: false, BackgroundDisplayName: "Priya"),
            // E1 (2026-12-01, O-CD-7): THE SECOND OTHER MAN. Sam is a PROPER Party character (28d673b0-...,
            // role OtherMan), so he is a principal with his own definition, presets and origins — not a background guest.
            new("28d673b0-88ce-4932-a99e-65c5b4957412", "char.sam", "OtherMan", Principal: true, BackgroundDisplayName: null),
            new("guest-2", "char.guest-2", "Background Characters", Principal: false, BackgroundDisplayName: "Marcus"),
            new("guest-3", "char.guest-3", "Background Characters", Principal: false, BackgroundDisplayName: "Dana"),
        ],
        Pairs:
        [
            new(PartyBeckyAgent, PartyDeanAgent),
            new(PartyKenAgent, PartyDeanAgent),
            // E1 (2026-12-01): the second man gets the same two open-origin pairs, drawn independently.
            new(PartyBeckyAgent, "28d673b0-88ce-4932-a99e-65c5b4957412"),
            new(PartyKenAgent, "28d673b0-88ce-4932-a99e-65c5b4957412"),
        ],
        Couples:
        [
            new(
                PartyBeckyAgent,
                PartyKenAgent,
                [
                    new PresetOption("marriage.warm", 1m),
                    new PresetOption("marriage.routine", 1m),
                    new PresetOption("marriage.neglected", 1m),
                    new PresetOption("marriage.cold-war", 1m),
                    new PresetOption("marriage.status", 1m),
                    new PresetOption("marriage.recovering", 1m),
                ],
                Stated: null),
        ],
        // OPERATOR RULING B (2026-11-30): the Asset Manager location node is the single author of a Drama place. The
        // nine linked places' prose and affordances moved onto the asset rows (the bridge already carried the prose; a
        // one-time data migration carried the affordances from the last pack that authored them); the pack's locations[]
        // keeps only drama-only places from now on, and The Party authors none, so this list is empty. The schedule
        // below still names Drama places by id - DramaLocationsProjector validates them against the projected asset
        // set at session creation and fails by name.
        Locations:
        [],
        Environments:
        [
            // S2 (SCENE-FRAMING DESIGN E.1(b)). The FIRST match in declaration order wins; the last entry is the default
            // (when: true), so no beat can find itself in no environment. The party's clock windows are minutes SINCE
            // SESSION START (the party begins ~19:00): 300 = about midnight, 480 = about 03:00.
            // D-053 (2026-11-26): the REALITY slot. Breakfast is 07:00-09:00 and the Party declared no morning environment, so
            // a real night's closing beat at 07:16 was still framed as "the house is asleep" - the opposite of the page. The
            // morning declaration comes first because "everyone is up" wins over "everyone is asleep" once the clock passes 720.
            new("morning", "The morning after", "low", "relaxed", "brief",
                "world.clock.minute >= 720",
                "Everyone is up, the party is over, and the house is being put back together in daylight."),
            new("house-asleep", "The house is asleep", "none", "critical", "open",
                "world.clock.minute >= 480",
                "The last guest has gone and the house has settled; the dead hours, when nobody is coming down the hall."),
            new("party-winding-down", "The party is thinning out", "low", "critical", "long",
                "world.clock.minute >= 300",
                "Half the guests have gone, the music is lower, and the rooms the party is not using are dark and empty."),
            new("party", "The party", "high", "critical", "long",
                "true",
                "The party at its height: guests in every room, every door on the ground floor a way through."),
        ],
        DefaultEnvironmentId: "party",
        // THE ARRIVAL PROLOGUE (2026-11-23): the couple opens on the DOORSTEP, not upstairs in the guest room. The
        // measured default night (pack 1.6.11, emerge-A7) stranded them there while the other man was in the game room, so
        // no spark could ever be eligible; the prologue is now the arrival in the hall and `world.join-the-party` brings
        // the three together in the living room on the first ordinary beat. The other man starts where the party is.
        StartPresence:
        [
            new(PartyBeckyAgent, "hallway"),
            new(PartyKenAgent, "hallway"),
            new(PartyDeanAgent, "living-room"),
            // E1 (2026-12-01): the second other man starts in the party too, with Dean.
            new("28d673b0-88ce-4932-a99e-65c5b4957412", "living-room"),
            new("host", "living-room"),
            new("guest-1", "living-room"),
            new("guest-2", "game-room"),
            new("guest-3", "living-room"),
        ],
        // THE PARTY AS CONCURRENT ARENAS (2026-11-23): the evening's timetable. Several are live at the same minute —
        // 21:30-01:00 has drinks, the terrace and the cards at once — and none of them is an order: a night can skip the
        // buffet, stay on the terrace, or never open the tub. The private rooms (guest-room, den, bunkies) are
        // deliberately NOT here: a room with no activity is available at every minute, which is what makes entering one
        // a decision. Minutes are wall-clock (the party starts at 19:00 = 1140); a close earlier than its open wraps
        // midnight.
        Activities:
        [
            // 19:00-01:30. The party's centre: the room the couple joins, the room the gather-back returns them to.
            new("drinks", "Drinks in the living room", "living-room", 1140, 90,
                ["wife", "husband", "other", "guests"], ["social", "drinks", "conversation"], 0.9m,
                "The drinks ran on in the living room, glasses filling and emptying while the talk moved from one "
                + "cluster of people to the next."),
            // 20:00-01:00. The terrace and garden: air, a quieter conversation, the way out to the tub and the bunkies.
            new("terrace", "The terrace and the garden", "garden", 1200, 60,
                ["wife", "other", "guests"], ["social", "air", "quiet"], 0.7m,
                "People came out to the terrace in twos and went back in, and the garden stayed cold and quiet with the "
                + "party going on behind the glass."),
            // 20:30-21:30. The buffet line in the kitchen — the one activity with a hard end, and the one a night may
            // skip entirely.
            new("buffet", "The buffet in the kitchen", "kitchen", 1230, 1290,
                ["guests", "wife"], ["social", "food", "standing"], 0.6m,
                "The buffet was a queue and a plate and a fork eaten standing up, and then the kitchen was empty again "
                + "with the dishes still on the counter."),
            // 21:30-00:30. Cards in the game room: the husband's distraction, the other man's excuse to be elsewhere.
            new("cards", "Cards in the game room", "game-room", 1290, 30,
                ["husband", "other", "guests"], ["social", "cards", "distraction"], 0.8m,
                "The cards went on in the game room into the small hours, the click of the balls carrying down the hall "
                + "while the party thinned around it."),
            // 22:30-02:00. The tub. Not tagged social: the pair are out of the party's sight, which is the point.
            new("hot-tub", "The hot tub", "hot-tub", 1350, 120,
                ["wife", "other"], ["water", "privacy", "undress"], 0.8m,
                "The tub steamed on under the dark, the water going still and then moving again as people got in and out "
                + "of it."),
            // 23:00-03:00. Turning in: the room the couple are staying in, once the night has got late enough for bed to
            // be a destination. Not social either — and it is the activity that lets the husband leave the party, which is
            // what makes `both-absent` reachable at all.
            new("turn-in", "Turning in for the night", "guest-room", 1380, 180,
                ["husband", "wife"], ["private", "night", "sleep"], 0.4m,
                "The house went to bed a door at a time, and the last of the party light went out under the guest-room "
                + "door."),
            // 02:00-06:00 (TIME-AND-OCCASIONS-DESIGN 4.1b, D-053): the DEAD HOURS, when the last guest has gone and
            // nobody is coming down the hall. This is the one arena that admits an unhurried scene rather than a stolen
            // one, and it is where the full ladder legitimately runs long. It is an occasion, never a prescription: what
            // happens in it comes from the characters.
            new("late-night", "The dead hours", "guest-room", 120, 360,
                ["wife", "other", "husband"], ["private", "night", "unhurried", "full-ladder"], 0.9m,
                "The house stayed asleep around them, and the night went on in the quiet rooms with nobody coming down "
                + "the hall."),
            // 07:00-09:00 (TIME-AND-OCCASIONS-DESIGN 4.1b, D-053): BREAKFAST, the reality slot. The party is over, the
            // house is being cleaned, and what happened is now a thing in daylight: where the premise's own stake pays
            // out. The timeframe's 840-minute span ends when this arena closes, so breakfast is also the night's horizon.
            new("breakfast", "Breakfast", "kitchen", 420, 540,
                ["wife", "husband", "other", "guests"], ["morning", "reality", "consequence", "closing"], 0.6m,
                "Morning came into the kitchen in flat grey light, the party reduced to bottles and a bin bag, and "
                + "everyone spoke a little more quietly than they had the night before."),
        ],
        OpeningTextOverride:
            "The husband and wife have just arrived at the party house. They are in the hall with their bags, coats still "
            + "on, and the party is already going on in the living room beyond the open door: music, talk, the noise of a "
            + "dozen conversations. They are staying the night and looking forward to a good evening. It is still early, "
            + "and they are about to go in and join it.",
        OpeningStoryletIds: ["world.arrival"],
        // THEME-MODEL MIGRATION (2026-11-24): the Party declares NO tendencies. The model's principle 2 is that the engine
        // picks the theme emergently from the cast — every theme's spark is tested every beat against the live state, and
        // the scenario does not get a keyhole at session start. A declared list is only an optional scenario nudge, never
        // a selector, so the Party's honest payload is the empty one. (It previously carried a four-family lean:
        // exhibitionism 2, public-facade 2, public-discovery 1, public-facade-exhibition 1; the last two are not themes any
        // more and the lean itself was the keyhole this migration removes.)
        Tendencies: [],
        BoundaryRuleIds: [],
        SessionDefaults: new ScenarioSessionDefaults(IntensityFloor: 1, IntensityCeiling: 5),
        PrologueAspects:
        [
            // B7 (2026-11-28): the Party declares only the two aspects that carry the MARRIAGE. The 'arrival' and
            // 'situation' clauses were removed because four arrival clauses out-competed the one state-derived clause and
            // the opening stayed a template about bags and coats. The removal had lived only in the pack; it is at the
            // source now (2026-12-01) so a regeneration cannot bring the two clauses back.
            new(
                "relationship",
                "The state of the marriage as it currently is: a settled, long-established couple with a sex life that "
                + "matches their stats, comfortable with each other rather than reconnecting."),
            new(
                "wants",
                "What each of them wants from the night: the husband's and the wife's own desires for the evening, grounded "
                + "in their profiles and their current state."),
        ],
        Description:
            "The Party's Drama setup: eight cast members (the wife, the husband, TWO other men — Dean and Sam — and four "
            + "background guests), four open-origin pairs (each other man to her and to the husband), one marriage on the six "
            + "presets, the party locations and start presence, NO declared tendencies (the nine themes emerge from the cast; "
            + "the create screen shows nothing to choose), the "
            + "authored 'Arrival' opening, its two declared prologue aspects, and the plot goals and conflicts as "
            + "orientation (never as outcomes). Every session opens with the prologue derived from this setup and that "
            + "opening.",
        Premise: new ScenarioPremiseOverride(
            Plot: "Wife and Husband are at a small party of friends and co-workers. They are staying the night in one of "
                + "the guest rooms.",
            World: "The story takes place at a house party, with areas in the house and on the property providing "
                + "distinct places for the characters to move between.",
            TimeFrame: "Over a single day: early evening, night, overnight, and into the next morning."));

    internal static readonly ScenarioConversionSpec Campground = new(
        CampgroundScenarioId,
        "Campground Intimacy",
        "timeframe.campground",
        "style.sultry",
        Cast:
        [
            new(CampgroundBeckyAgent, "char.campground-becky", "Wife", Principal: true, BackgroundDisplayName: null),
            new(CampgroundKenAgent, "char.campground-ken", "Husband", Principal: true, BackgroundDisplayName: null),
            new(CampgroundDeanAgent, "char.campground-dean", "OtherMan", Principal: true, BackgroundDisplayName: null),
            new("park-host", "char.campground-host", "Background Characters", Principal: false, BackgroundDisplayName: "Marnie"),
            new("park-neighbor", "char.campground-neighbor", "Background Characters", Principal: false, BackgroundDisplayName: "Ron"),
        ],
        Pairs:
        [
            new(CampgroundBeckyAgent, CampgroundDeanAgent),
            new(CampgroundKenAgent, CampgroundDeanAgent),
        ],
        Couples:
        [
            new(
                CampgroundBeckyAgent,
                CampgroundKenAgent,
                [
                    // The scenario states a dead bedroom: only the presets that permit that sex life may be drawn.
                    new PresetOption("marriage.neglected", 3m),
                    new PresetOption("marriage.cold-war", 1m),
                ],
                // "Sex only a few times a year" and "never truly been satisfied" are the scenario's stated facts; they
                // override the drawn preset's frequency and sex-life type (GEN-007).
                new CoupleStated("deadBedroom", 12m)),
        ],
        // OPERATOR RULING B (2026-11-30): the Asset Manager location node is the single author of a Drama place. The
        // nine linked places' affordances moved onto the asset rows (a one-time data migration reading the last pack
        // that carried them); the pack's locations[] keeps only drama-only places from now on, and the Campground
        // authors none, so this list is empty. Start presence below still names Drama places by id -
        // DramaLocationsProjector validates them against the projected asset set at session creation and fails by name.
        Locations:
        [],
        StartPresence:
        [
            new(CampgroundBeckyAgent, "trailer-home"),
            new(CampgroundKenAgent, "trailer-home"),
            new(CampgroundDeanAgent, "trailer-other"),
            new("park-host", "fire-pit"),
            new("park-neighbor", "activity-area"),
        ],
        OpeningStoryletIds: ["world.arrival"],
        // THEME-MODEL MIGRATION (2026-11-24): the Campground declares the NINE themes at equal weight. This is an optional
        // starting nudge and nothing else — the engine still chooses which theme runs, and every family is tested with or
        // without it. A many-day span is the one scenario where all nine are plausible (THEME-MODEL §3: the campground can
        // produce an affair, an awakening, a collection and a competition that a single night cannot), so the equal weight
        // states that without promoting any one of them. The three deleted legacy bundles are not replaced by anything:
        // brief-disappearance is a mode of Under his nose, discovery is the branch, and the combo is gone.
        Tendencies:
        [
            new("tendency.exhibitionism", 1m),
            new("tendency.public-facade", 1m),
            new("tendency.affair", 1m),
            new("tendency.fling", 1m),
            new("tendency.wife-reawakening", 1m),
            new("tendency.stag-vixen", 1m),
            new("tendency.threesome-exclusion", 1m),
            new("tendency.competition", 1m),
            new("tendency.collection", 1m),
        ],
        BoundaryRuleIds: [],
        SessionDefaults: new ScenarioSessionDefaults(IntensityFloor: 1, IntensityCeiling: 5),
        PrologueAspects:
        [
            new(
                "stay",
                "They are several days into a stay of at least two weeks at the trailer, with at least another week "
                + "stretching ahead of them."),
            new(
                "heat",
                "The midsummer heat is the weather of the place: thick, still air, the trailer's window unit rattling, "
                + "the pines holding the warmth after dark."),
            new(
                "relationship",
                "The state of the marriage as it is now: a settled, long-established couple whose physical life is routine "
                + "and rare, Ken content and complacent, Becky quietly unsatisfied and second-guessing herself."),
            new(
                "days",
                "The lazy rhythm of their days: late mornings with coffee, afternoons out of the sun, long warm evenings "
                + "and nights that do not cool down."),
        ],
        Description:
            "Campground Intimacy's Drama setup: five cast members (the wife, the husband, the other man, and two park "
            + "neighbours), two open-origin pairs, one marriage on the two presets that permit the scenario's stated dead "
            + "bedroom, the nine authored campground locations (their prose carried from the scenario) with privacy and "
            + "adjacency, the start presence, all nine themes at equal weight as an optional starting nudge, the authored "
            + "midsummer opening and its "
            + "four declared prologue aspects, and the plot goals and conflicts as orientation (never as outcomes).",
        Premise: null,
        Environments:
        [
            // S2 (SCENE-FRAMING DESIGN E.1(b)). The campground's clock is minutes SINCE SESSION START and CEL has no
            // modulo, so its environments are PROGRESS states of the stay rather than a daily cycle: the park quiets once
            // the first night's world beat has fired, and settles once the stay is underway (12 elapsed hours in).
            new("campground-quiet", "The park has gone quiet", "none", "critical", "open",
                "exists(fact('scene-beat', {code: 'campground.world.night'}))",
                "The trailers are dark, the park is asleep, and the night sits close and warm over the grass."),
            new("campground-settled", "The stay has settled", "low", "normal", "long",
                "world.clock.hour >= 12",
                "The stay has its own rhythm: late mornings, afternoons out of the sun, long evenings."),
            new("campground-arrival", "The park in the daytime", "high", "normal", "some",
                "true",
                "The park's communal day: neighbours about, the shared places busy, everyone knowing everyone."),
        ],
        DefaultEnvironmentId: "campground-arrival");

    internal static IReadOnlyList<ScenarioConversionSpec> All => [Party, Campground];

    internal static ScenarioConversionSpec Require(string scenarioId)
    {
        foreach (var spec in All)
        {
            if (string.Equals(spec.ScenarioId, scenarioId, StringComparison.Ordinal))
            {
                return spec;
            }
        }

        throw new DreamGenClone.Domain.RolePlay.Drama.DramaConfigurationException(
            "DRAMA-CFG-002",
            $"ScenarioSetup: no scenario conversion is registered for scenario '{scenarioId}'.");
    }
}
