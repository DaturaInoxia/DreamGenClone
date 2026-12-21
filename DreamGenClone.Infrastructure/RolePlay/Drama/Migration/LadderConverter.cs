using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using Microsoft.Data.Sqlite;

namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// CP-2 (D): the per-pair escalation ladder (CONTENT-S2 section 3.3). Each legacy <c>ClimaxBeatEntries</c> row becomes
/// one <c>ladder.&lt;code&gt;</c> storylet: its preconditions read the pair's previous <c>intimacy-step</c> fact (the
/// CAUSAL partial order - a rung needs the previous one, never a step counter, A-41), its interest reads the SITUATION
/// (arousal, privacy, attraction and the pair's history) so a charged moment outranks small talk, the crossing-check
/// beats carry a two-outcome check, the hints become the must-include, and the storylet emits the beat's own
/// <c>intimacy-step</c> fact. <c>MinTurnsBeforeAdvance</c> and <c>NextBeatCode</c> are not used.
/// </summary>
public static class LadderConverter
{
    private const string Wife = "wife";
    private const string Other = "other";

    /// <summary>
    /// How many story minutes must pass after a rung before the next one may play. The night's steps are 10-30 minutes,
    /// so ten minutes is the smallest spacing that still keeps escalation off an every-ten-minute rhythm.
    /// </summary>
    private const int RungSpacingMinutes = 10;

    /// <summary>
    /// The other man's approach effect on every rung BELOW the relocation threshold: the NEXT rung is a moment between
    /// these two, and selection must not depend on a co-presence the engine never establishes (ARCHITECTURE-V2 section
    /// 16.1 rule 3).
    /// <para>
    /// Measured defect (session <c>3f322045</c>): the prose relocates a principal and the presence stage follows it, so
    /// the pair are apart at most selections. A rung gated on <c>together(wife, other)</c> was then ineligible on 20 of 25
    /// beats, and the ladder never started. The rungs are now gated on both being ON STAGE and declare the gathering
    /// themselves: <c>move_to('other', 'wife')</c> brings him to her, the plan records the arrival, and the contract asks
    /// the writer to stage the approach instead of a silent teleport. When they are already together it is a no-op.
    /// </para>
    /// <para>
    /// From the relocation threshold (<see cref="RelocationThreshold"/>) up this effect is replaced by the beat's
    /// declared RELOCATION (<see cref="PrivateRelocation"/>), which moves BOTH of them to the scenario's most private
    /// place: it subsumes the gather (they end up in the same scene by construction) and it is what makes the deeper
    /// rungs happen somewhere private instead of where the party is. Since S4b the policy is <c>private-if-needed</c>:
    /// when the rung starts in a place that is already private enough it is SUPPRESSED, and the selector supplies the
    /// same co-presence through its suppressed-relocation gather (one <c>ToRole</c> movement per non-initiator role), so
    /// this effect is not stacked onto the relocation and there is still exactly one movement per character.
    /// </para>
    /// </summary>
    private const string GatherEffect = "move_to('other', 'wife')";

    /// <summary>
    /// The destination policy the escalation declares from <see cref="RelocationThreshold"/> on: the beat happens in the
    /// scenario's most private declared place and takes the pair there (ARCHITECTURE-V2 section 16.1 rules 2-3; the
    /// <c>Storylet.relocation</c> declaration added 2026-11-19). It is a policy, not a place id, because the ladder is
    /// <c>Global</c> content: naming <c>guest-room</c> here would be a <c>DRAMA-CFG-002</c> in any scenario that does not
    /// declare one.
    /// <para>
    /// <b>S4b (2026-11-20): the policy is <c>private-if-needed</c>, not <c>private</c>.</b> The measured S4 defect was
    /// that a rung in a place that was ALREADY private still walked the pair out to the most private place — the guest
    /// room (75) to the garden (90) — which wasted the room they had, removed them from any watcher who was in it, and
    /// was simply worse story ("they are alone in the bedroom; why are they going out to the garden?"). The rung now
    /// relocates only when the place it starts in is below the engine's private band edge
    /// (<see cref="LocationMap.PrivateEnoughPrivacy"/> = 67), which keeps a guest-room/hot-tub/garden/den beat in place
    /// and still marches a living-room/kitchen/hallway/game-room beat somewhere private. The co-presence obligation is
    /// unchanged: when the policy is suppressed, the selector gathers the other bound role to the initiator through
    /// <c>ScenePlacement.Movements</c>, so the rung is never gated on a <c>together</c> the engine did not establish.
    /// </para>
    /// </summary>
    private const string PrivateRelocation = StoryletRelocations.PrivateIfNeeded;

    /// <summary>
    /// The rung at which the escalation starts taking the pair somewhere private: <b>1b</b>, the first contact.
    /// <para>
    /// <b>Why 1b (iteration 8), and why 1a is still excluded.</b> 1a (pre-touch tension) is the one rung a wife whose line
    /// holds can still feel, and a relocation on it would move her before she has decided anything - it stays where they
    /// are. 1b is first contact through fabric: two people who have just touched have a reason to leave the party, and
    /// relocating THERE is what makes a REFUSED first kiss non-fatal. Measured defect it fixes: with the threshold at 1c, a
    /// refused 1c kept the pair in the living-room (correctly - the walk is the consequence of the escalation), so the
    /// whole night stayed at privacy 20 and could not render above rung 3; the refusal and the private place were
    /// mutually exclusive. With the threshold at 1b the pair are already in the garden when 1c is refused, the refusal
    /// keeps them there (the suppressed relocation re-resolves to where they are), and rungs 1d+ still fire in private.
    /// The crossing propensity is state-driven (see <see cref="CrossingPropensity"/>), so a first kiss that can still be
    /// refused is correct; it is no longer the literal 0.5 that made a charged wife's chance identical to a cold one.
    /// </para>
    /// <para>
    /// <b>Why it is a consequence, not a bypass.</b> The deeper rungs do not merely READ privacy, they CREATE it: the
    /// beat that crosses the threshold declares the movement, the plan records the arrivals, the committer applies them,
    /// and the contract asks the writer to stage the leaving and the walk. The heat formula is untouched - what changes is
    /// the place it is read in, which is the story's own decision to go somewhere private.
    /// </para>
    /// </summary>
    private const string RelocationThreshold = "1b";

    /// <summary>
    /// True when a rung declares the relocation: every beat at or after <see cref="RelocationThreshold"/>, i.e. the first
    /// kiss and everything deeper. Ordered by the ladder's own beat codes (<c>&lt;stage&gt;&lt;letter&gt;</c>), which are
    /// how the chain is ordered everywhere else (the previous-rung precondition, the sort, the stage names).
    /// </summary>
    private static bool Relocates(string beatCode)
        => string.CompareOrdinal(beatCode, RelocationThreshold) >= 0;

    /// <summary>
    /// A rung's interest, which is A-41's situation reading expressed as a selection weight (ARCHITECTURE-V2 section
    /// 11 item 2 permits "situation interest (storylet CEL)"). It is the same heat shape the intensity executor uses for
    /// the rung itself, plus the pair's history, because a rung's competition is not only the room:
    /// <code>
    /// a    = agent(wife).affect.arousal / 100
    /// p    = location(wife).privacy / 100
    /// prior= min(count(fact('intimacy-step', {a: wife, b: other})), 3)
    /// w    = the willingness weight (see WillingnessWeight)
    ///
    /// interest = clamp((6 + 30*a*p + 8*prior) * w, 0, 80)
    /// </code>
    /// <b>Why the base is 6, measured (iteration 2).</b> The base was 2, chosen so a cool rung never crowds the pool.
    /// Measured on the 2026-11-19 sessions, that made the ladder lose every draw: <c>ladder.1a</c> was eligible on all
    /// 25 beats of the nymphomaniac run and won twice, and the analyser's own per-seed share (session 0bb92643 and the
    /// five-seed sweep) put the whole ladder family at <b>4.4% of the drawn salience</b> - about one rung per 20 beats,
    /// against the 8-10 of a routine agenda. A 25-beat night therefore reached 1b at most, and the rungs whose band can
    /// carry rung 4 (1c and up) were never drawn, so the prose could never become explicit no matter what the band said.
    /// <para>
    /// Base 6 keeps the original shape and the original intent: a COLD rung (a 0.25, p 0.25: a crowded, sober party) is
    /// 6 + 1.9 = <b>7.9</b>, still under every routine agenda (8), so a cool moment never crowds the pool; a WARM one
    /// (a 0.35, p 0.75: the guest room, the pair alone) is 6 + 7.9 = <b>13.9</b>, above it; and once a rung has landed
    /// the history term makes the next one dominate (three prior rungs add 24). The base is not a probability and reads
    /// no clock, step count or arc - it is the authored weight of "this night's spine" at zero situation.
    /// </para>
    /// <para>
    /// The pair's attraction is deliberately NOT a term here. The ladder is a causal partial order: once a rung has
    /// landed the pair's attraction has already done its work, and a <c>dyad(...)</c> read would make selection depend on
    /// a relationship record existing for the bound pair (a fixture or a genesis edge shape that must not be able to fail
    /// a step). The TEMPTATION beats, whose whole question is whether she wants him, do read it.
    /// </para>
    /// <para>
    /// The willingness weight multiplies the situation. It is what makes a hesitant wife's rung compete with small talk
    /// only once the night has charged (arousal and history), while a willing wife's rung competes from the start: the
    /// gate decides whether a rung MAY happen, the weight decides how readily it outbids the rest of the pool.
    /// </para>
    /// </summary>
    private static string RungInterest =>
        "clamp((6"
        + " + 30 * (agent(wife).affect.arousal / 100) * (location(wife).privacy / 100)"
        + $" + {HistoryWeight} * min(count(fact('intimacy-step', {{a: wife, b: other}})), 3)"
        + $" + {SceneInterestWeight} * {SceneOpenWeight})"
        + $" * {WillingnessWeight}, 0, 80)";

    /// <summary>
    /// True when a scene is OPEN (not merely "a scene has ever opened"): <c>count(scene-open) - count(scene-close)</c>,
    /// clamped to 0-1. The ladder's scene term reads this, not <c>world.scene.number</c>, because the scene number is
    /// the global count of opens and never decreases — after the first scene closes it would still read 1 and boost the
    /// ladder between scenes, which is the opposite of the between-scene gap.
    /// </summary>
    private static string SceneOpenWeight =>
        "clamp(count(fact('scene-open', {})) - count(fact('scene-close', {})), 0, 1)";

    /// <summary>
    /// How much the OPEN SCENE adds to a rung's situation interest. The operator's measured failure was one default
    /// night that did nothing: 4 ladder beats in 24, both crossings lost a 0.50 coin flip, and 20 beats of party,
    /// husband and background between them. If the night has already opened a scene, the next thing that should happen
    /// is more of that scene, not a cut back to the party. The term is an ADDITIVE interest bump (one of the five
    /// salience terms, not a sixth one) and it is capped by the existing 80 interest ceiling; it disappears the moment
    /// the scene closes, so the between-scene gap is not fighting it.
    /// </summary>
    private const int SceneInterestWeight = 24;

    /// <summary>
    /// The crossing rung's propensity, from her state (iteration 11, 2026-11-20). The old value was the literal
    /// <c>"0.5"</c>: a high-libido, high-attraction wife had exactly the same chance of a first kiss landing as an
    /// ice-cold one, and the measured default session lost both crossings (beat 17 <c>1c</c>: 0.50 vs draw 0.625;
    /// beat 19 <c>2b</c>: 0.50 vs draw 0.543) while the wife's arousal, her attraction to this man, her libido and the
    /// willingness gate never entered.
    /// <para>
    /// <b>The expression</b> (five terms, one of them the existing willingness weight):
    /// <code>
    /// propensity = clamp(0.08
    ///     + 0.32 * (affect.arousal / 100)
    ///     + 0.28 * (dyad(wife, other).attraction / 100)
    ///     + 0.16 * (sex.libido / 100)
    ///     + 0.16 * willingness_weight, 0.05, 0.95)
    /// </code>
    /// The 0.05 floor keeps a crossing possible for a wife whose state is cold but who has reached the rung (the gate
    /// still refuses her when it is exactly 0); the 0.95 ceiling keeps a highly charged crossing a real draw rather
    /// than an automatic one. The weights sum to 0.92 plus the 0.08 base, so no profile reaches 1.0 even at 100 on
    /// every dimension.
    /// </para>
    /// <para>
    /// <b>The three acceptance profiles</b> (arousal / attraction / libido / gate):
    /// <list type="bullet">
    /// <item>nymphomaniac 70 / 90 / 80 / 1.0: 0.08 + 0.224 + 0.252 + 0.128 + 0.16 = <b>0.844</b>. At the failed
    /// session's own draws 0.625 (1c) and 0.543 (2b) both would land.</item>
    /// <item>middle 45 / 50 / 45 / 0.5: 0.08 + 0.144 + 0.140 + 0.072 + 0.080 = <b>0.516</b>, a coin flip, which is the
    /// profile's intent: she can go either way.</item>
    /// <item>devoted / low-libido 30 / 40 / 15 / 0.0: 0.08 + 0.096 + 0.112 + 0.024 + 0 = <b>0.312</b> if she somehow
    /// reached the rung; but the existing <c>WillingnessGate &gt; 0</c> precondition makes every gated rung INELIGIBLE
    /// at exactly 0, so the devoted wife's refusal is structural as well as stochastic. The number is not 1 and not
    /// automatic either way.</item>
    /// </list>
    /// </para>
    /// <para>
    /// <b>No per-rung escalation.</b> A "deeper code is further along" bump was considered and rejected: the rung's
    /// own landed facts already move her arousal (+depth), the history term already reads the prior rungs, and the
    /// scene term already reads the open scene, so a third bump would double-count the same progress and push the
    /// nymphomaniac's deeper rungs toward an automatic crossing — exactly what the operator asked not to build.
    /// </para>
    /// </summary>
    internal static string CrossingPropensity =>
        "clamp(0.08"
        + " + 0.32 * (agent(wife).affect.arousal / 100)"
        + " + 0.28 * (dyad(wife, other).attraction / 100)"
        + " + 0.16 * (agent(wife).sex.libido / 100)"
        + $" + 0.16 * {WillingnessWeight}, 0.05, 0.95)";

    /// <summary>
    /// The interest the FIRST rungs (1a and 1b, the contactless/pre-touch ones) are authored with: her attraction to this
    /// man, squared, plus her arousal in the room - and NOT a flat base (iteration 5, 2026-11-19).
    /// <para>
    /// <b>Why the first rung needs its own expression.</b> The history term cannot start a chain: at 1a the pair hold no
    /// <c>intimacy-step</c> fact, so the term is 0 by construction, and the measured consequence was that 1a's share
    /// (10-15%) made its landing a lottery - across twelve live nymphomaniac sessions it landed at beats 3, 4, 5, 5, 5, 7,
    /// 15, 15, 17, 17, 19 and once never. A flat base raise would fix that and destroy the divergence the operator asked
    /// for: every night would open on the ladder whoever wants whom. Attraction is the signal that says WHO: the
    /// measured her-to-him attraction at genesis is <b>86.2 / 98.9 / 100.0</b> for the nymphomaniac profile and
    /// <b>27.8 / 50.9 / 53.5</b> for the loyal one, so the same formula lands the first rung early for the first and late
    /// for the second without reading a profile, a step count or an arc (I-18).
    /// </para>
    /// <para>
    /// <b>The shape: 40 x (attraction/100)^2, plus arousal x privacy, base 2.</b> Squared, because "wants him" is not
    /// linear in the meeting: at 0.28 it contributes 3.1, at 0.50 it contributes 10.0, at 0.90 it contributes 32.4. The
    /// flat base is 2 instead of 6 precisely so the cold case stays UNDER routine small talk (interest 5-9) at beat 1:
    /// 2 + 30x0.25x0.20 + 3.1 = 6.6 for the loyal draw at 28% attraction, versus 2 + 1.8 + 32.4 = 36.2 for the
    /// nymphomaniac at 90% - a 5.5x ratio out of the SAME expression. The arousal x privacy term is unchanged from the
    /// other rungs, and 1a stays ungated (a wife whose line holds may still feel a first contact; her interest is simply
    /// low), while 1b keeps the willingness weight it already had.
    /// </para>
    /// <para>
    /// <b>Which direction, and why.</b> Her direction only: <c>dyad(wife, other).attraction</c>. The reverse
    /// (<c>dyad(other, wife).attraction</c>) measures HIS attraction to her, which at genesis is 59-87 in every profile -
    /// it would add 14-30 points to the loyal wife's first rung too and collapse exactly the divergence this term exists
    /// to create. This is the same read, and the same spelling, the temptation beat <c>wife.keep-distance</c> already
    /// uses (<c>2 + 40 x a x p + 4 x (dyad(wife, other).attraction / 100)</c>).
    /// </para>
    /// </summary>
    private static string ContactRungInterest(bool gated)
    {
        var situation = "2"
            + " + 30 * (agent(wife).affect.arousal / 100) * (location(wife).privacy / 100)"
            + " + 25 * (dyad(wife, other).attraction / 100) * (dyad(wife, other).attraction / 100)"
            + $" + {SceneInterestWeight} * {SceneOpenWeight}";
        var withHistory = situation
            + $" + {HistoryWeight} * min(count(fact('intimacy-step', {{a: wife, b: other}})), 3)";
        return gated
            ? $"clamp(({withHistory}) * {WillingnessWeight}, 0, 80)"
            : $"clamp({withHistory}, 0, 80)";
    }

    /// <summary>
    /// The interest one rung is authored with. The first rung (<see cref="ContactlessRung"/>) is the contactless one:
    /// ungated, and driven by her attraction and her arousal (<see cref="ContactRungInterest"/>). The second rung
    /// (<see cref="FirstContactRung"/>) is still pre-touch in the sense that matters here - first contact through
    /// fabric - so it carries the same attraction term, but it is gated and it already has one prior rung, so it keeps
    /// the history term too. Every rung from 1c on is <see cref="RungInterest"/>.
    /// </summary>
    private static string InterestFor(string beatCode)
        => string.Equals(beatCode, ContactlessRung, StringComparison.Ordinal)
            ? ContactRungInterest(gated: false)
            : string.Equals(beatCode, FirstContactRung, StringComparison.Ordinal)
                ? ContactRungInterest(gated: true)
                : RungInterest;

    /// <summary>
    /// How much ONE landed rung adds to the next rung's interest (iteration 4, 2026-11-19). It was 8.
    /// <para>
    /// <b>The measured problem.</b> With 8, a 25-beat night reached only 1-2 rungs: over six live nymphomaniac sessions
    /// (seed 20261118) the deepest rung was 1a or 1b, and the ladder family held only <b>11.2-15.9% of the drawn
    /// salience</b> (max 18-26%) across 24 eligible steps per run. The chain's own pacing measurement said the same
    /// thing: <c>rungsPer25 = 0.80</c> and <c>massShare = 2.33%</c> over five seeds. The rung that renders at rung 4 -
    /// 1d, the first with three prior rungs AND the private place the relocation takes them to - needs FOUR wins inside
    /// the night, and four wins at ~12% each does not fit.
    /// </para>
    /// <para>
    /// <b>Why the history term and not the base.</b> A-41 makes escalation a causal partial order over the pair's own
    /// <c>intimacy-step</c> facts: once they have begun, the next step is the most interesting thing in the room. The
    /// base (6) is the authored weight of "this night's spine" at zero situation and was already raised 2 -> 6 in
    /// iteration 2; raising it again would make a COLD rung crowd routine small talk, which is the one thing the base's
    /// band was chosen to prevent. The history term is the term that encodes "they have begun", so it is the term that
    /// carries the reach: 1a (0 prior rungs) is therefore UNCHANGED at ~6-10% share, and the ladder only starts to
    /// dominate once a rung has landed - which is exactly the causal order.
    /// </para>
    /// <para>
    /// <b>The choice: 25, i.e. 3.1x.</b> 1b (1 prior rung) moves from 14 to 31 before the weight, 1c (2 prior) from 22
    /// to 56, and 1d+ (3 prior) saturates the authored cap of 80. Against the measured pool (a rung's salience is
    /// intentionStrength x interest, ~56 x interest, inside a ~8-9k pool) that is a predicted share of ~20% at 1b, ~33%
    /// at 1c and ~40% at 1d, so a geometric waiting time of ~5 beats at 1b, ~3 at 1c and ~2.5 at 1d. With 1a landing
    /// where it does today (~beat 8-12 in the pacing measurement) that puts 1c at ~16-19 and 1d/1e at ~19-25: the two
    /// rung-4 intimacy beats the acceptance needs. The exact measured effect is in the iteration-4 report; the
    /// no-monopoly measurement (20-beat variety nights) is quoted beside it, because reach and monopoly are the two ends
    /// of the same number.
    /// </para>
    /// </summary>
    private const int HistoryWeight = 25;

    /// <summary>
    /// The tag every rung carries, and the scope of the rung cooldown (iteration 4, 2026-11-19).
    /// <para>
    /// <b>Why the cooldown is tag-scoped and not per storylet.</b> With the per-storylet cooldown and the raised history
    /// weight, the 20-beat variety measurement showed the chain running <b>3 consecutive ladder beats</b> on two of five
    /// seeds (seed 2: `1d|1e|1f`; seed 15: `1b|1c|1d`), which breaks the acceptance bound that no family exceeds 2
    /// consecutive beats. The ladder is ONE chain: a per-storylet cooldown only blocks the rung that just played, so the
    /// next rung is selectable on the very next beat. A cooldown scoped to the `ladder` tag blocks the whole chain for
    /// one step, which bounds any ladder run at one beat and keeps the escalation from reading as a cutscene - using the
    /// mechanism the cooldown field already declares for exactly this (a family-level suppression), not a new bar.
    /// </para>
    /// </summary>
    private const string LadderTag = "ladder";

    /// <summary>
    /// The ladder's climax prohibition (2026-11-21, defect 2(a)). The measured default night committed an
    /// <c>intimacy-step</c> on each of steps 22-37 and ZERO <c>finish</c> facts while the prose narrated him finishing
    /// repeatedly: nothing forbade a climax inside a rung and nothing recorded one. The rung is a step toward the end,
    /// not the end; the finish family owns the finish, and this clause says so in words the writer can obey. If the prose
    /// shows it anyway, the extraction keeps the finish as a counted fact and journals the violation (the page wins the
    /// record) - see DramaStepOrchestrator's ladder gate.
    /// </summary>
    internal const string NoClimaxClause =
        "This beat does not end it: do not write him finishing, do not write her coming, and do not write a climax or "
        + "its aftermath. This rung is a step toward the end, not the end; hold them back from it.";

    // CONTENT-S2 3.3: the beats whose check is a crossing.
    private static readonly HashSet<string> CrossingBeats = new(StringComparer.Ordinal)
    {
        "1c", "2b", "2d", "3a", "3b", "5a", "5b", "8b",
    };

    /// <summary>
    /// The resistance value at and below which the ladder's willingness gate is fully open, and at and above which it is
    /// fully shut. <c>resistance = ((boundaryFirmness / 100) + (conscience / 100)) / 2</c>, the same two authored
    /// dimensions and the same shape the temptation beats read
    /// (<see cref="AgendaStoryletConverter.CrossingGateLowResistance"/>).
    /// <para>
    /// <b>Why the ladder carries its own band.</b> The temptation gate multiplies a crossing propensity, so a partial gate
    /// is a partial probability and its band has to stay wide (0.55-0.90) for the middle profile to keep a real chance.
    /// The ladder's gate is an ELIGIBILITY threshold plus an interest weight on a causal chain where every landed rung
    /// moves state, so a refusal has to be a refusal: at or above the high value the rung is INELIGIBLE, not merely less
    /// likely. With the temptation band's 0.90 high, the measured LOYAL wife (resistance 0.831 in session
    /// <c>fc3ef748</c>) was still 20% inside the door and escalated to 1c - the defect this band exists to fix.
    /// </para>
    /// <para>
    /// The values are read off the three acceptance profiles, not tuned to a result:
    /// <list type="bullet">
    /// <item><b>loyal</b> (<c>wife.devoted</c> + <c>sexself.low-libido</c>): resistance 0.83-0.93, i.e. at or above
    /// 0.80 on every draw - gate 0, every rung INELIGIBLE all night. The door is not nailed shut (nothing here forbids
    /// her own state from moving); she simply cannot reach the chain while her line and her conscience say no.</item>
    /// <item><b>middle</b> (boundary 55, conscience 60): resistance 0.575 - gate 0.5625. Eligible, but her rungs carry
    /// 56% of the situation weight, so early in the night (low arousal, no history, little privacy) a rung's interest of
    /// ~3.5 becomes ~2 and every routine agenda outbids it; late, once arousal, privacy and two or three rungs of history
    /// have built, the same weight leaves her rung at 17+ and it wins. That is "opens late in the night" as a state
    /// reading, not a clock.</item>
    /// <item><b>nymphomaniac</b> (<c>wife.uninhibited</c> + <c>sexself.high-libido</c>): resistance 0.24-0.44, i.e. at or
    /// below 0.40 on the draws measured so far (0.3816 at session <c>c2f7fa00</c> step 12) - gate 1.0 down to 0.90 at the
    /// very top of that range. Unaffected: her rung keeps the full situation weight and leads the pool.</item>
    /// </list>
    /// </para>
    /// </summary>
    internal const string LadderWillingnessLowResistance = "0.40";

    /// <summary>The resistance value at and above which a ladder rung is INELIGIBLE (see the band's documentation).</summary>
    internal const string LadderWillingnessHighResistance = "0.80";

    /// <summary>
    /// <c>resistance = ((boundaryFirmness / 100) + (conscience / 100)) / 2</c>, the two authored dimensions the
    /// temptation beats also read. One expression, so the gate and the weight cannot drift apart.
    /// </summary>
    private const string Resistance =
        "((agent(wife).disposition.boundaryFirmness / 100 + agent(wife).disposition.conscience / 100) / 2)";

    /// <summary>
    /// The willingness weight in <c>[0, 0.95]</c>: the base is 1 at or below
    /// <see cref="LadderWillingnessLowResistance"/> and 0 at or above <see cref="LadderWillingnessHighResistance"/>;
    /// the effective weight adds the pair's REFUSAL-WEAR and her NEGLECT-CRACK terms and is clamped to 0.95
    /// (<see cref="ResistanceGate"/>).
    /// <para>
    /// <b>REFUSAL-WEAR (2026-11-22).</b> The measured devoted-wife night (session <c>ba0ef9a9</c>, boundary 88.96 /
    /// conscience 89.86 → resistance 0.894) sits ABOVE the 0.80 high band, so the base weight is exactly 0: every rung is
    /// ineligible and the ladder fired once in 36 beats and then stopped being selected at all. That was correct for a
    /// single refusal and wrong for a night of them — the operator's "a man being persistent wearing the woman down and
    /// finding the crack". Each refused advance adds <c>wear</c> (+6) to the wife-other dyad and the weight gains
    /// <c>min(wear / 100 * 0.5, 0.45)</c>; each beat with the oblivious husband's attention elsewhere adds to her
    /// <c>need.attentionDeficit</c> (+5) and the weight gains <c>min(deficit / 100 * 0.2, 0.20)</c>. The bonus is on the
    /// BASE, so it does not scale the refusal-friction; it reopens the door the refusals themselves closed, slowly, and
    /// the 0.95 ceiling means it never becomes an automatic crossing.
    /// </para>
    /// <para>
    /// <b>Why the weight and not a separate term.</b> The weight is already BOTH the eligibility test
    /// (<see cref="WillingnessGate"/> is <c>weight &gt; 0</c>) and the rung's interest multiplier, so one number moves the
    /// chain from "impossible" to "possible" to "worth drawing" with no third rule — and the wear decays (x0.85 per
    /// beat that refuses nothing) so a night that stops pushing closes again.
    /// </para>
    /// </summary>
    private static string WillingnessWeight =>
        ResistanceGate.Apply(
            $"clamp(1 - ({Resistance} - {LadderWillingnessLowResistance})"
            + $" / ({LadderWillingnessHighResistance} - {LadderWillingnessLowResistance}), 0, 1)",
            Wife,
            Other);

    /// <summary>
    /// The eligibility half of the same gate: a weight of exactly 0 means the wife's state refuses the rung, so the rung
    /// is INELIGIBLE rather than merely less likely (ARCHITECTURE-V2 section 11: a refusal is not a lower weight). The
    /// ladder is a crossing chain and crossing is gated on willingness everywhere else in this pack; this is the same
    /// two authored dimensions and the same shape, not a new mechanism.
    /// </summary>
    /// <summary>
    /// The one rung that crosses nothing: <c>1a</c> is pre-touch tension (eye contact that lingers, noticing each other's
    /// breathing, bodies close without touching). A wife whose line holds can still stand in a charged room and feel it,
    /// so the rung needs no willingness to be legal - and gating it would make the ladder invisible to a devoted wife
    /// instead of merely unconsummated. Every rung from <c>1b</c> (first contact through fabric) on makes contact with
    /// another person and is gated.
    /// </summary>
    private const string ContactlessRung = "1a";

    /// <summary>
    /// The second rung, first contact through fabric. It is still a "can we feel this" moment rather than an act, so it
    /// carries the same attraction term as <see cref="ContactlessRung"/> (iteration 5); unlike 1a it is gated on
    /// willingness and has one prior rung, so it also keeps the history term.
    /// </summary>
    private const string FirstContactRung = "1b";

    private static string WillingnessGate => $"{WillingnessWeight} > 0";

    /// <summary>
    /// THE CHEATING GRADIENT (2026-11-23): the per-act eligibility ceiling. The willingness WEIGHT above still says how
    /// readily a rung outbids the pool (it is documented as exactly that, and its band is unchanged); this is a second,
    /// per-act bar on top of it: a rung is INELIGIBLE when her resistance is at or above its own act's threshold
    /// (<see cref="BetrayalGravity.Threshold"/>). One gate for the whole ladder meant she could either climb it or not -
    /// and the operator's model is that she may allow a handjob and refuse intercourse in the same night.
    /// <para>
    /// <b>Why per-band thresholds and not a gravity term inside the weight.</b> The weight's two jobs are already
    /// documented separately: it rules eligibility (<c>weight &gt; 0</c>) AND scales interest. Folding gravity into it
    /// would make a deep rung less INTERESTING for the same wife, which is not the model (she wants it; she will not
    /// do it); a threshold refuses the act while leaving the want, and it keeps every existing weight number and test
    /// intact. The numbers: <c>threshold(g) = 0.80 - 0.225·g/100</c>, so a kiss (10) is refused at resistance 0.7775,
    /// a handjob (40) at 0.71, a blowjob (45) at 0.69875 and intercourse (80) at 0.62 - her gate opens for hand/oral up
    /// to 0.71 and refuses intercourse until her resistance is below 0.62.
    /// </para>
    /// </summary>
    private static string PerActGate(int gravity)
        => $"{WillingnessGate} and {BetrayalGravity.EligibilityCeiling(gravity)}";

    /// <summary>
    /// One rung's authored betrayal weight and act words (THE CHEATING GRADIENT). The operator's scale, read off the
    /// ladder's own content: a kiss and hands over clothing are 10, undressing 15, first hand contact 25, fingering 35, a
    /// handjob 40, oral 45 (first contact) to 50 (intense), and penetration 80. <c>1a</c> is deliberately ABSENT: it is
    /// pre-touch tension, not an act on the scale, so it declares no weight and the commit pass records nothing.
    /// </summary>
    private sealed record BetrayalAuthoring(int Gravity, string What);

    private static readonly IReadOnlyDictionary<string, BetrayalAuthoring> BetrayalByCode =
        new SortedDictionary<string, BetrayalAuthoring>(StringComparer.Ordinal)
        {
            ["1b"] = new(10, "a touch through clothes"),
            ["1c"] = new(10, "a kiss"),
            ["1d"] = new(10, "kissing"),
            ["1e"] = new(10, "his hands over her clothes"),
            ["1f"] = new(10, "groping through clothes"),
            ["1g"] = new(10, "pressing together"),
            ["2a"] = new(15, "undressing"),
            ["2b"] = new(15, "her top off"),
            ["2c"] = new(15, "kissing her bare skin"),
            ["2d"] = new(15, "undressing below the waist"),
            ["2e"] = new(15, "kissing her bare body"),
            ["3a"] = new(25, "her hand on him"),
            ["3b"] = new(25, "his hand on her"),
            ["3c"] = new(28, "touching each other"),
            ["4a"] = new(40, "a handjob"),
            ["4b"] = new(35, "fingering"),
            ["4c"] = new(30, "grinding naked"),
            ["4d"] = new(42, "two hands at once"),
            ["5a"] = new(45, "his mouth on her"),
            ["5b"] = new(45, "a blowjob"),
            ["6a"] = new(48, "his mouth on her"),
            ["6b"] = new(48, "a blowjob"),
            ["7a"] = new(50, "his mouth on her"),
            ["7b"] = new(50, "a blowjob"),
            ["8a"] = new(80, "intercourse"),
            ["8b"] = new(80, "intercourse"),
            ["8c"] = new(80, "intercourse"),
            ["8d"] = new(80, "intercourse"),
            ["8e"] = new(80, "intercourse"),
            ["8f"] = new(80, "intercourse"),
            ["8g"] = new(80, "intercourse"),
        };

    /// <summary>The weight and act words for one rung, or null for the contactless rung (not an act on the scale).</summary>
    private static BetrayalAuthoring? BetrayalOf(string beatCode)
    {
        if (BetrayalByCode.TryGetValue(beatCode, out var authoring))
        {
            return authoring;
        }

        return null;
    }


    private sealed record BeatRow(string BeatCode, int StageNumber, string StageName, string SubBeatName, IReadOnlyList<string> Hints);

    /// <summary>
    /// The register instructions for each content level (iteration 7). A ladder rung's band spans two rungs above its
    /// content level, so the same rung can render at rung 2 ("suggestive") or rung 4 ("explicit"); the instruction set the
    /// writer follows has to be the one for the rung it actually renders at, or the tender clause wins over the rung-4
    /// directive (the measured failure: rung 4, zero explicit terms).
    /// <para>Level 1-2 uses the beat's own legacy hints (the tender register the migration authored).</para>
    /// </summary>
    private static readonly IReadOnlyList<string> SensualHints =
    [
        "Hands on bare skin, and the map he makes of it",
        "Breath going shallow against a throat; the sound of it close to her ear",
        "The weight of him pressing her back against something solid",
        "Buttons, straps and hooks giving way under his fingers; cloth pushed aside",
    ];

    private static readonly IReadOnlyList<string> ExplicitHints =
    [
        "What the act is, in plain words - his hand between her legs, the wet of her, what he does there",
        "Her fingers closed round the hard length of him, and what she does with them",
        "The act itself named plainly, no fade and no cut away; where his hands and mouth go and what it does to her",
        "The sound she makes when he does it, and the words either of them says",
    ];

    private static readonly IReadOnlyList<string> HardcoreHints =
    [
        "The act named plainly, in the plainest words: cock, cunt, and where they go",
        "Her body taking him, the rhythm and the noise of it, no fade and no cut",
        "What his mouth does and where; what her hands do and where",
        "The end of it - how it finishes, and what is said after",
    ];

    /// <summary>The content level a band's floor encodes (see <see cref="BandOf"/>).</summary>
    private static int LevelOf(IntensityBand band) => band.Min;

    /// <summary>The register instructions for a content level, with the beat's own hints as the tender register.</summary>
    private static IReadOnlyList<string> HintsFor(int level, IReadOnlyList<string> tenderHints)
        => level switch
        {
            <= 2 => tenderHints,
            3 => SensualHints,
            4 => ExplicitHints,
            _ => HardcoreHints,
        };

    /// <summary>
    /// The per-rung instruction sets a rung declares for every rung its band allows (iteration 7). Only the rungs the
    /// band can render at are declared, so the contract builder never has to clamp: a band [2,4] declares 2, 3 and 4.
    /// </summary>
    private static IReadOnlyDictionary<int, IReadOnlyList<string>> HintsByRung(
        IntensityBand band,
        IReadOnlyList<string> tenderHints)
    {
        var byRung = new SortedDictionary<int, IReadOnlyList<string>>();
        for (var rung = band.Min; rung <= band.Max; rung++)
        {
            byRung[rung] = HintsFor(rung, tenderHints);
        }

        return byRung;
    }

    public static async Task<IReadOnlyList<ContentPackEntry>> ConvertAsync(SqliteConnection connection, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connection);

        var beats = await LoadAsync(connection, ct).ConfigureAwait(false);
        if (beats.Count == 0)
        {
            return [];
        }

        var entries = new List<ContentPackEntry>(beats.Count);
        for (var index = 0; index < beats.Count; index++)
        {
            entries.Add(Storylet(beats[index], index == 0 ? null : beats[index - 1].BeatCode));
        }

        entries.Sort(static (a, b) => string.CompareOrdinal(a.EntryId, b.EntryId));
        return entries;
    }

    private static async Task<List<BeatRow>> LoadAsync(SqliteConnection connection, CancellationToken ct)
    {
        var rows = new List<BeatRow>();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT BeatCode, StageNumber, StageName, SubBeatName, HintsJson FROM ClimaxBeatEntries ORDER BY StageNumber, BeatCode";
        await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            var hints = ParseHints(reader.GetString(4), reader.GetString(0));
            rows.Add(new BeatRow(reader.GetString(0), reader.GetInt32(1), reader.GetString(2), reader.GetString(3), hints));
        }

        return rows;
    }

    private static IReadOnlyList<string> ParseHints(string hintsJson, string beatCode)
    {
        List<string>? hints;
        try
        {
            hints = JsonSerializer.Deserialize<List<string>>(hintsJson, DramaJson.Options);
        }
        catch (JsonException ex)
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"LadderConverter: ClimaxBeatEntries#{beatCode} has invalid HintsJson: {ex.Message}");
        }

        if (hints is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"LadderConverter: ClimaxBeatEntries#{beatCode} HintsJson must be a JSON array of strings.");
        }

        return hints;
    }

    private static ContentPackEntry Storylet(BeatRow beat, string? previousBeatCode)
    {
        var isCrossing = CrossingBeats.Contains(beat.BeatCode);
        // THE CHEATING GRADIENT: the rung's authored weight (absent for the contactless 1a, which is not an act on the
        // scale) and the prose clause that requires her self-justification below the sex threshold.
        var betrayal = BetrayalOf(beat.BeatCode);
        var gravity = betrayal is null ? 0 : betrayal.Gravity;
        var justification = BetrayalGravity.JustificationAvailable(gravity)
            ? new[] { BetrayalGravity.JustificationClause }
            : [];
        // The rung's band is computed before the checks because a refused crossing's instruction is written in the
        // register the rung would have used (iteration 9): a refused 1f must forbid what 1f would have been.
        var band = BandOf(beat.StageNumber, beat.BeatCode);
        var landed = $"fact('intimacy-step', {{a: wife, b: other, code: '{beat.BeatCode}'}}, channel: 'Private')";
        var attempted = $"fact('intimacy-attempt', {{a: wife, b: other, code: '{beat.BeatCode}'}}, channel: 'Private')";
        var checks = new List<StoryletCheck>();

        // W2: escalation must move state. The FactType carries the uniform base (arousal +2 / need.intimacy -1); this
        // is the depth-scaled part, because a FactType cannot read which rung landed. The depth is the stage number
        // (1..8, the leading digit of the beat code). With the base, a level-1 rung moves arousal +3 / need.intimacy -2
        // and a level-8 rung +10 / -5. Drift takes -2 arousal and +1 need.intimacy per story hour, so even the
        // shallowest rung more than offsets an hour of both; the need slope stays gentle because need.intimacy is the
        // ladder's own pressure signal (interest is need-keyed), so a steep decrement would starve later escalation.
        var depth = beat.StageNumber;
        var scaled = new[]
        {
            $"add(agent(wife).affect.arousal, {depth})",
            $"add(agent(wife).need.intimacy, -{(depth + 1) / 2})",
        };

        if (isCrossing)
        {
            // A crossing decides whether the rung lands. BOTH branches record something the ladder can read: the landed
            // branch writes the rung's intimacy-step, the flat branch writes intimacy-attempt, so a failed escalation is
            // still progress the next rung can gate on instead of leaving the chain with no fact at all. The state move
            // is scoped to the LANDED branch: a flat attempt advances the chain but does not satisfy the need, and the
            // FactType's base effect only fires on the landed fact either way.
            //
            // ITERATION 7: the register instructions live ONLY in the landed branch (in the storylet's per-rung sets, see
            // HintsByRung), and the refused branch carries the refusal and nothing else. Before this, the same phrases
            // were the storylet's must-include AND the refused branch's must-not, so a refused rung was unsatisfiable by
            // construction: the writer was told to write the kiss and not to write it, and after two repairs the step
            // died with DRAMA-EXT-001 (measured on the loyal seeds of iterations 4-6).
            checks.Add(new StoryletCheck(
                "crossing",
                OutcomeClass.Crossing,
                Wife,
                CrossingPropensity,
                [
                    new StoryletOutcome("cross", [landed, .. scaled], new OutcomeContract(justification, []), false),
                    new StoryletOutcome(
                        "resist",
                        [attempted],
                        // The refusal NAMES the act it forbids, in this rung's own register (iterations 9-10), from the
                        // one shared table the other converters read (BranchWording). Its must-not list stays empty: one
                        // list only, so it cannot contradict itself.
                        new OutcomeContract(
                            [BranchWording.FallsFlatMustInclude(OutcomeClass.Crossing, [], LevelOf(band))],
                            []),
                        false),
                ]));
        }

        // Both have to be in the SAME PLACE for the moment itself, but the rung BRINGS him there: the gate is "both on
        // stage" and GatherEffect closes the distance (see GatherEffect). A together-gate here is what made the whole
        // ladder ineligible on 20 of 25 measured beats. The next rung keys on the previous rung having been either LANDED
        // (intimacy-step) or ATTEMPTED (intimacy-attempt); a flat rung therefore advances the ladder instead of stalling
        // it, and the not-exists gates keep the SAME rung from firing again.
        var previous = previousBeatCode is null
            ? string.Empty
            : $" and (exists(fact('intimacy-step', {{a: wife, b: other, code: '{previousBeatCode}'}}))"
                + $" or exists(fact('intimacy-attempt', {{a: wife, b: other, code: '{previousBeatCode}'}})))";

        // Rung latency is STORY TIME, not a step cooldown: a per-storylet cooldown only blocks that exact id, so 1a, 1b,
        // 1c... each with their own cooldown would still chain every step. Requiring 30 minutes since the previous rung's
        // fact (landed or attempted) spaces the chain by the night's clock instead.
        var spacing = previousBeatCode is null
            ? string.Empty
            : $" and (since(fact('intimacy-step', {{a: wife, b: other, code: '{previousBeatCode}'}}), none: 9999) >= {RungSpacingMinutes}"
                + $" or since(fact('intimacy-attempt', {{a: wife, b: other, code: '{previousBeatCode}'}}), none: 9999) >= {RungSpacingMinutes})";

        var preconditions =
            $"present(wife) and present(other){previous}{spacing}"
            + (string.Equals(beat.BeatCode, ContactlessRung, StringComparison.Ordinal)
                ? string.Empty
                : betrayal is null
                    ? $" and {WillingnessGate}"
                    : $" and {PerActGate(gravity)}")
            + $" and not exists(fact('intimacy-step', {{a: wife, b: other, code: '{beat.BeatCode}'}}))"
            + $" and not exists(fact('intimacy-attempt', {{a: wife, b: other, code: '{beat.BeatCode}'}}))";

        // From the relocation threshold up, the beat takes the pair somewhere private instead of gathering him where she
        // already is. The relocation IS the movement (the engine's plan records the arrivals and the committer applies
        // them), so the gather effect is replaced rather than stacked: two movements of the same character in one beat
        // would journal two moves for one walk.
        var relocates = Relocates(beat.BeatCode);
        var effects = new List<string>();
        if (!relocates)
        {
            effects.Add(GatherEffect);
        }

        if (!isCrossing)
        {
            effects.Add(landed);
            effects.AddRange(scaled);
        }

        // The non-crossing rung always lands, so its self-justification clause belongs on the storylet's own contract. A
        // crossing rung carries it on the LANDED branch instead (above): a refused first kiss must not be required to
        // show her telling herself it did not count.
        var storyletMustInclude = new List<string>(HintsFor(LevelOf(band), beat.Hints));
        if (!isCrossing)
        {
            storyletMustInclude.AddRange(justification);
        }

        var payload = new Storylet(
            Initiator: new StoryletInitiator(Wife, null),
            Intention: new StoryletIntention("agent(wife).need.intimacy > 0", "agent(wife).need.intimacy"),
            Roles:
            [
                new StoryletRole(Wife, "true", true, 0),
                new StoryletRole(Other, "agent(other).disposition.receptivity >= 0", true, 1),
            ],
            Preconditions: preconditions,
            Interest: InterestFor(beat.BeatCode),
            Tags: [LadderTag, "agenda:intimacy"],
            Checks: checks,
            // A rung with no crossing check always lands; only a crossing defers its fact to the outcome branch. The
            // scaled state move rides with the fact: top-level for an always-landing rung, in the landed branch for a
            // crossing one, so a flat attempt never lowers the need. Every rung below the relocation threshold also
            // gathers (GatherEffect), which is a top-level effect whatever the check decides; from the threshold up the
            // relocation takes both of them to the same place (see PrivateRelocation).
            Effects: effects,
            // ITERATION 7: the register instructions are AUTHORED PER RUNG (see HintsByRung), because a clause written for
            // rung 2 ("barely touching lips") overrides a rung-4 directive in practice - the measured failure on seeds
            // 20261118 and 7, where the rung was 4 and the prose stayed tender. MustInclude carries the level's set as the
            // fallback for a rung the map does not name; the contract builder prefers the map.
            Contract: new StoryletContract(
                storyletMustInclude,
                // The exclusivity declaration's ABSENCE half belongs on the forbidden channel, not in must-include: a
                // must-include is verified as an event present in the prose, while "no other character takes a part" is
                // something that must NOT happen, and a public room with bystanders is legal (measured defect 2026-11-19:
                // ladder.1a in the living room failed three attempts on the old must-include wording). The clause names
                // the permission in the same sentence so a watching husband is never forbidden by it.
                [ContractBuilder.ExclusivePairProhibition, NoClimaxClause],
                "Stop when the beat is complete.",
                [],
                HintsByRung(band, beat.Hints)),
            Tempo: "tempo.steady",
            Duration: new MinuteRange(15, 40),
            Gap: new MinuteRange(0, 0),
            IntensityBand: band,
            // No cooldown inside an open scene (iteration 11, 2026-11-20). The old `{steps: 1, tag: 'ladder'}` block was
            // a family-wide one-beat block that made two consecutive ladder beats impossible by construction, so a scene
            // could never form: the measured default night played 4 rungs in 24 beats with 20 party/husband/background
            // beats between them. The scene is the unit now; the only ladder pacing is the rung's own story-time spacing
            // (RungSpacingMinutes, a causal-order term, not a selection cooldown) and the between-scene gap in the
            // selector (SceneSelectionContext.GapActive), which blocks the family for exactly one beat after a scene
            // closes and then lets it open a new one. A zero-step storylet-scoped cooldown is the payload's "no block"
            // (the field is required); it cannot suppress the next rung.
            Cooldown: new StoryletCooldown(null, 0, new StoryletScope()),
            Milestones: [],
            ClosesBasins: null,
            Relocation: relocates ? PrivateRelocation : null,
            // The intimacy of a rung is between the two roles and nobody else: the contract names the pair for the writer
            // (iteration 7), and the reconciler's pair rule refuses a fact about another pair.
            ExclusivePair: true,
            // THE CHEATING GRADIENT (2026-11-23): the rung's authored weight and act words. 1a (pre-touch tension) is not
            // an act on the scale, so it declares neither and commits no betrayal record.
            BetrayalGravity: gravity == 0 ? (int?)null : gravity,
            BetrayalWhat: betrayal is null ? null : betrayal.What);

        return new ContentPackEntry(
            CatalogKinds.Storylet,
            "ladder." + beat.BeatCode,
            "Global",
            $"{beat.StageName}: {beat.SubBeatName}",
            $"Escalation beat {beat.BeatCode} ({beat.StageName} / {beat.SubBeatName}).",
            MigrationCommon.Source(MigrationCommon.Legacy("ClimaxBeatEntries", beat.BeatCode, beat.SubBeatName)),
            MigrationCommon.Serialize(payload));
    }

    /// <summary>
    /// The intensity band a ladder beat is authored with: <c>[content level, content level + 2]</c>, capped at 5.
    /// <para>
    /// <b>Why the band is not the beat's ordinal position.</b> The old map was <c>stage -> rung</c> (stages 1-2 -> 1,
    /// 3 -> 2, 4-5 -> 3, 6-7 -> 4, 8 -> 5) with a degenerate band, so a rung's intensity was its INDEX IN THE CHAIN:
    /// rung 4 required storylet #22 of 32 (6a) and rung 5 storylet #29+ (8a), which a 20-25 beat night cannot reach -
    /// the measured session <c>c2f7fa00</c> played 22 beats and its deepest coded rung was 1e, all rendered at rung 1,
    /// so the prose was chaste by construction (rung 1's directive: "physical expressions remain chaste").
    /// </para>
    /// <para>
    /// A-41 says the rung is <c>f(band, privacy, arousal, history, affect)</c> and the BAND is authored per storylet.
    /// The band is therefore authored from WHAT THE CODE'S CONTENT IS, in rung vocabulary (the definitions in
    /// <c>content/drama/IntensityRung</c>):
    /// <code>
    /// code   content                                        level  band
    /// 1a-1b  pre-touch tension / first contact through cloth      1  [1,3]
    /// 1c-1g  first kiss -> kissing elsewhere -> groping through
    ///        clothing -> pressing: mouths and hands, no skin      2  [2,4]
    /// 2a-2e  undressing to bare skin, kissing bare skin,
    ///        lower body bare, mouth near the genitals             3  [3,5]
    /// 3a-3c  first genital touch (his shaft, her labia/clitoris)   4  [4,5]
    /// 4a-4d  sustained manual, grinding bare, double stimulation   4  [4,5]
    /// 5a-5b  first oral contact                                     5  [5,5]
    /// 6a-8g  oral building/intense, penetration, rhythm, climax      5  [5,5]
    /// </code>
    /// The level is the LEAST explicit register the code's content can honestly be written in: rung 1 is "chaste",
    /// rung 2 "brief kisses ... no explicit physical content", rung 3 "sensual ... avoid graphic anatomical detail",
    /// rung 4 "direct erotic content ... explicit language", rung 5 "hardcore ... penetration, oral sex, orgasms".
    /// A first kiss at rung 4 would be explicit but not a different act, so the levels are correct as floors.
    /// </para>
    /// <para>
    /// The ceiling is two rungs above the floor because that is the span across which the ACT does not change, only the
    /// register: sensual -> erotic -> hardcore adds vocabulary, attention to bodies, moisture, sound and arousal, and the
    /// storylet's own must-include still names the action (a kiss stays a kiss). Two rungs of headroom is what lets a
    /// charged moment at 1e or 2b - the beats a 20-25 beat night actually reaches - render at rung 4 when arousal,
    /// privacy and history support it, while a cool moment at the same beat stays low. A wider headroom would let a
    /// clothed beat describe an act it does not contain. The timeframe envelope is untouched and still caps the night
    /// (rung 4 until 50% of the span, 5 after), so the band permits and the envelope decides (A-41).
    /// </para>
    /// <para>
    /// CONSEQUENCE, stated for the reviewer: the ladder's rung is now heat-driven inside a band, so the same storylet
    /// renders at a different rung in a different situation. That is A-41 working as written; with <c>heat = 1</c> the
    /// rung is the band's top and reproduces the old "content's full explicitness" reading, and with <c>heat = 0</c> the
    /// content's floor. It is not a new mechanism and it does not read the arc, a step count or the storylet's ordinal.
    /// </para>
    /// </summary>
    private static IntensityBand BandOf(int stageNumber, string beatCode)
    {
        var level = ContentLevel(stageNumber, beatCode);
        var ceiling = level + BandHeadroom;
        if (ceiling > MaxRung)
        {
            ceiling = MaxRung;
        }

        return new IntensityBand(level, ceiling);
    }

    /// <summary>The highest rung the scale has (the <c>IntensityRung</c> catalog is 1..5).</summary>
    private const int MaxRung = 5;

    /// <summary>How many rungs above its content level a beat may be WRITTEN (see <see cref="BandOf"/>).</summary>
    private const int BandHeadroom = 2;

    /// <summary>The content level of a beat with no contact at all (1a-1b).</summary>
    private const int NoContactLevel = 1;

    /// <summary>The content level of stage 1's contact beats (1c onward: mouths and hands through clothing).</summary>
    private const int ClothedContactLevel = 2;

    /// <summary>The content level of the undressing stage (2a-2e: bare skin, no genital contact yet).</summary>
    private const int UndressingLevel = 3;

    /// <summary>The content level of the manual stages (3a-4d: first genital touch and sustained hand work).</summary>
    private const int ManualLevel = 4;

    /// <summary>The content level of the oral and penetrative stages (5a-8g).</summary>
    private const int OralLevel = 5;

    /// <summary>The sub-beat letter a beat with an empty code is treated as; the DB never produces one.</summary>
    private const char FirstSubBeat = 'a';

    /// <summary>
    /// The content level of one ladder beat (see <see cref="BandOf"/>): stage 1 is mouths and hands so only the first two
    /// sub-beats (no contact, first contact through fabric) sit at rung 1 and the rest of stage 1 at rung 2; stage 2 is
    /// undressing to bare skin (rung 3); stages 3-4 are genital touch and sustained manual (rung 4); stage 5 onward is
    /// oral and penetrative (rung 5). The sub-beat letter, not the chain position, is what distinguishes 1a from 1c.
    /// </summary>
    private static int ContentLevel(int stageNumber, string beatCode)
    {
        var subBeat = beatCode.Length == 0 ? FirstSubBeat : beatCode[^1];
        return stageNumber switch
        {
            1 => FirstStageLevel(subBeat),
            2 => UndressingLevel,
            3 or 4 => ManualLevel,
            5 or 6 or 7 or 8 => OralLevel,
            _ => throw new DramaConfigurationException(
                "DRAMA-SEED-001",
                $"LadderConverter: ClimaxBeatEntries#{beatCode} has stage number {stageNumber}, which no rung band "
                + "describes (stages are 1..8)."),
        };
    }

    /// <summary>Stage 1's split: 1a-1b cross nothing, 1c onward make contact.</summary>
    private static int FirstStageLevel(char subBeat)
        => subBeat <= 'b' ? NoContactLevel : ClothedContactLevel;
}
