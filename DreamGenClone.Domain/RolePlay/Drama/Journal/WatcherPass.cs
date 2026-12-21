using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>One concealed observer who witnessed an intimacy event in this step.</summary>
/// <param name="WatcherId">The concealed agent who saw it.</param>
/// <param name="WatchedAgentId">The participant whose act he watched (the fact's <c>a</c> argument).</param>
/// <param name="EvidenceFactId">The committed <c>intimacy-step</c>/<c>finish</c> fact that proves he watched.</param>
/// <param name="EvidenceFactType">That fact's type.</param>
public sealed record WatchWitness(string WatcherId, string WatchedAgentId, string EvidenceFactId, string EvidenceFactType);

/// <summary>
/// The response one watcher takes, chosen from his own state (S4, SCENE-FRAMING DESIGN D.5/F.4).
/// <see cref="Response"/> is one of <see cref="Responses"/>; <see cref="Drive"/> names the reading that decided it and
/// <see cref="Reading"/> its value, so the Director panel can say WHY without re-deriving the choice.
/// </summary>
public sealed record WatchVerdict(
    WatchWitness Witness,
    string Response,
    string Drive,
    decimal Reading,
    IReadOnlyList<string> Effects,
    string? Pretence);

/// <summary>
/// S4 (SCENE-FRAMING DESIGN D.5, F.4; AWARENESS-PROFILES-FIT D.7): the concealed watcher's own arc. A concealed observer
/// who witnesses an encounter has a RESPONSE, and the response is chosen from the watcher's own dimensions — never from a
/// profile or archetype name.
/// <para>
/// <b>The five responses</b> (<see cref="Responses"/>):
/// </para>
/// <list type="number">
/// <item><c>oblivious</c> — <c>disposition.perceptiveness</c> below <see cref="PerceptiveFloor"/>: he was in the room and
/// registered nothing. It is a real outcome, not the absence of one: the engine records it so the Director can see that
/// the watcher was present and did not notice, and his body does not move because nothing reached him.</item>
/// <item><c>confront</c> — jealousy high AND tension high AND discretion critical (low): he cannot hold it and he does not
/// care who hears. The most decisive response, so it is tested first.</item>
/// <item><c>join</c> — compersion high AND assertiveness high AND the pair's willingness permits: he wants in, and the
/// state says the pair have not refused (no <c>boundary-asserted</c> fact naming either of them).</item>
/// <item><c>watch</c> — voyeurism high: watching is the point, and he keeps doing it.</item>
/// <item><c>pretend</c> — the default when he knows and none of the above is true: he says nothing and behaves normally,
/// and his belief carries a <see cref="WatchVerdict.Pretence"/> string. This is the response the pack's <c>Belief.Pretence</c>
/// field has always been able to carry and no content ever filled (AWARENESS-PROFILES-FIT D.8).</item>
/// </list>
/// <para>
/// <b>The watch effect.</b> Every non-oblivious response writes the watcher's own <c>affect.arousal</c> and
/// <c>affect.tension</c> (the <see cref="WatchVerdict.Effects"/> list, applied by the committer on the same effects path
/// as a storylet's). Watching raises arousal; holding still and saying nothing raises tension; joining releases it. Before
/// S4 the only state a watched encounter moved was the extracted <c>secret-voyeur-watch</c> fact's <c>libido + 4</c>,
/// which is why the watcher's later choice had nothing to read (SCENE-FRAMING DESIGN D.5).
/// </para>
/// <para>
/// <b>Why the choice is engine-side and the response is recorded in state.</b> The alternative — one storylet per
/// response, each gated on the same dimensions — makes the choice the SELECTOR's, so two responses whose bands overlap
/// would be settled by a salience draw, and the response could be re-chosen on a beat where the watcher is not even
/// staged. The engine's choice is deterministic, replayable (it is journalled as a fact), and it is visible to the
/// Director even when no prose beat follows it. The consequences that need prose are ordinary <c>watch.*</c> storylets
/// gated on the recorded response, so the arc still renders.
/// </para>
/// <para>
/// Pure: the step's facts, the locations, the concealment in force and the agents' dimensions are everything. No clock,
/// no randomness, no I/O, no name of any archetype or preset.
/// </para>
/// </summary>
public static class WatcherPass
{
    /// <summary>The fact type that records the choice. Never extracted; the engine writes it.</summary>
    public const string ResponseFactType = "watch-response";

    /// <summary>The responses, in the order the choice tests them (see the class remarks).</summary>
    public static readonly IReadOnlyList<string> Responses =
    [
        "oblivious", "confront", "join", "watch", "pretend",
    ];

    /// <summary>The perception floor below which a watcher is <c>oblivious</c>: he was there and saw nothing.</summary>
    public const decimal PerceptiveFloor = 35m;

    /// <summary>The jealousy floor for a confrontation.</summary>
    public const decimal ConfrontJealousy = 60m;

    /// <summary>The tension floor for a confrontation.</summary>
    public const decimal ConfrontTension = 55m;

    /// <summary>The discretion CEILING for a confrontation: "discretion critical" is LOW discretion (he does not care who hears).</summary>
    public const decimal ConfrontDiscretion = 50m;

    /// <summary>The compersion floor for joining.</summary>
    public const decimal JoinCompersion = 60m;

    /// <summary>The assertiveness floor for joining (he has to be able to walk into it and take the invitation).</summary>
    public const decimal JoinAssertiveness = 60m;

    /// <summary>The voyeurism floor for keeping watch.</summary>
    public const decimal WatchVoyeurism = 60m;

    /// <summary>
    /// The risk floor for keeping watch. Staying in the dark to watch is a risk he takes on purpose (someone could look
    /// his way); a man whose risk tolerance is low does not take it, and falls through to the pretence instead. It is the
    /// fifth archetype dimension made load-bearing in the choice rather than only in the preset.
    /// </summary>
    public const decimal WatchRiskTolerance = 40m;

    /// <summary>The <c>pretence</c> string a "notices and pretends" belief carries: the response's own words.</summary>
    public const string PretenceText = "he knows and shows nothing";

    /// <summary>
    /// The committed fact types that prove an encounter was witnessed. <c>intimacy-step</c> is the escalation ladder's
    /// coded step and <c>finish</c> the release; both are the engine's own words for "this happened", so the watch effect
    /// does not depend on prose.
    /// </summary>
    public static readonly IReadOnlyList<string> EvidenceFactTypes =
    [
        SceneBoundary.IntimacyStepFactType, SceneBoundary.FinishFactType,
    ];

    /// <summary>
    /// Every concealed observer who witnessed an intimacy event this step: he is co-located with a participant and he can
    /// perceive that participant (<see cref="ConcealmentState.Perceives"/> — a concealed watcher sees an uncovered pair,
    /// and a pair under their own cover is not visible to him, which is the point of two concealment fact types).
    /// </summary>
    public static IReadOnlyList<WatchWitness> Witnesses(
        IReadOnlyList<Fact> stepFacts,
        IReadOnlyDictionary<string, string?> locations,
        ConcealmentState concealment)
    {
        ArgumentNullException.ThrowIfNull(stepFacts);
        ArgumentNullException.ThrowIfNull(locations);
        ArgumentNullException.ThrowIfNull(concealment);

        var witnesses = new List<WatchWitness>();
        var seenBy = new HashSet<string>(StringComparer.Ordinal);
        foreach (var fact in stepFacts)
        {
            if (!EvidenceFactTypes.Contains(fact.FactTypeId, StringComparer.Ordinal))
            {
                continue;
            }

            if (!fact.Args.TryGetValue("a", out var first) || first is not string watched)
            {
                continue;
            }

            if (!locations.TryGetValue(watched, out var place) || place is null)
            {
                continue;
            }

            foreach (var watcher in concealment.ConcealedAgents)
            {
                if (string.Equals(watcher, watched, StringComparison.Ordinal) || seenBy.Contains(watcher))
                {
                    continue;
                }

                if (fact.Args.TryGetValue("b", out var second)
                    && second is string partner
                    && string.Equals(watcher, partner, StringComparison.Ordinal))
                {
                    continue;
                }

                if (!locations.TryGetValue(watcher, out var watcherPlace)
                    || !string.Equals(watcherPlace, place, StringComparison.Ordinal))
                {
                    continue;
                }

                if (!concealment.Perceives(watcher, watched)
                    && !(fact.Args.TryGetValue("b", out var other)
                        && other is string otherId
                        && concealment.Perceives(watcher, otherId)))
                {
                    continue;
                }

                seenBy.Add(watcher);
                witnesses.Add(new WatchWitness(watcher, watched, fact.FactId, fact.FactTypeId));
            }
        }

        return witnesses;
    }

    /// <summary>
    /// The response the watcher's own state selects, with the effects that move his body while he watches. The order is
    /// decisive-first: a state that can no longer hold still confronts before it enjoys, and a state that wants in before
    /// it wants to keep watching. <c>oblivious</c> is tested first because it is the absence of perception, not a choice.
    /// </summary>
    public static WatchVerdict Decide(
        WatchWitness witness,
        WatcherReadings readings,
        bool willingnessPermits)
    {
        ArgumentNullException.ThrowIfNull(witness);
        ArgumentNullException.ThrowIfNull(readings);

        if (readings.Perceptiveness < PerceptiveFloor)
        {
            // He was in the room and registered nothing: no response, and nothing to move him.
            return Verdict(witness, "oblivious", "perceptiveness", readings.Perceptiveness, Effects: [], pretence: null);
        }

        if (readings.Jealousy >= ConfrontJealousy
            && readings.Tension >= ConfrontTension
            && readings.Discretion <= ConfrontDiscretion)
        {
            return Verdict(
                witness,
                "confront",
                "jealousy",
                readings.Jealousy,
                ["add(agent(watcher).affect.arousal, 2)", "add(agent(watcher).affect.tension, 5)"],
                pretence: null);
        }

        if (readings.Compersion >= JoinCompersion && readings.Assertiveness >= JoinAssertiveness && willingnessPermits)
        {
            return Verdict(
                witness,
                "join",
                "compersion",
                readings.Compersion,
                ["add(agent(watcher).affect.arousal, 4)", "add(agent(watcher).affect.tension, -3)"],
                pretence: null);
        }

        if (readings.Voyeurism >= WatchVoyeurism && readings.RiskTolerance >= WatchRiskTolerance)
        {
            return Verdict(
                witness,
                "watch",
                "voyeurism",
                readings.Voyeurism,
                ["add(agent(watcher).affect.arousal, 3)", "add(agent(watcher).affect.tension, 1)"],
                pretence: null);
        }

        // He knows, and none of the decisive readings is there. He says nothing and behaves normally: the response the
        // Pretence field exists for.
        return Verdict(
            witness,
            "pretend",
            "voyeurism",
            readings.Voyeurism,
            ["add(agent(watcher).affect.arousal, 1)", "add(agent(watcher).affect.tension, 3)"],
            PretenceText);
    }

    /// <summary>The watcher's readings the choice consults, read from his own dimensions.</summary>
    public sealed record WatcherReadings(
        decimal Perceptiveness,
        decimal Voyeurism,
        decimal Compersion,
        decimal Jealousy,
        decimal Tension,
        decimal Discretion,
        decimal Assertiveness,
        decimal RiskTolerance = 50m)
    {
        /// <summary>The readings of one agent, from his runtime dimensions (a missing one is its neutral 50).</summary>
        public static WatcherReadings Of(AgentRuntime watcher)
        {
            ArgumentNullException.ThrowIfNull(watcher);
            return new WatcherReadings(
                Dim(watcher, "disposition.perceptiveness", 50m),
                Dim(watcher, "disposition.voyeurism", 50m),
                Dim(watcher, "disposition.compersion", 50m),
                Dim(watcher, "disposition.jealousy", 50m),
                Dim(watcher, "affect.tension", 0m),
                Dim(watcher, "disposition.discretion", 50m),
                Dim(watcher, "disposition.assertiveness", 50m),
                Dim(watcher, "disposition.riskTolerance", 50m));
        }

        private static decimal Dim(AgentRuntime agent, string path, decimal missing)
            => agent.Dims.TryGetValue(path, out var value) ? value : missing;
    }

    /// <summary>
    /// Whether the pair's own willingness permits a third person to join: no <c>boundary-asserted</c> fact naming either
    /// participant has committed. It is the same state term the willingness model's <c>comply</c> tier reads (S1b's
    /// decision 23), reused rather than re-invented — the watcher may offer, but a stated limit is not overridden.
    /// </summary>
    public static bool WillingnessPermits(IReadOnlyList<Fact> facts, WatchWitness witness)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(witness);

        foreach (var fact in facts)
        {
            if (!string.Equals(fact.FactTypeId, SceneBoundary.BoundaryAssertedFactType, StringComparison.Ordinal))
            {
                continue;
            }

            if (Names(fact, witness.WatchedAgentId) || Names(fact, witness.WatcherId))
            {
                return false;
            }
        }

        return true;
    }

    private static bool Names(Fact fact, string agentId)
    {
        foreach (var pair in fact.Args)
        {
            if (pair.Value is string value && string.Equals(value, agentId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static WatchVerdict Verdict(
        WatchWitness witness,
        string response,
        string drive,
        decimal reading,
        IReadOnlyList<string> Effects,
        string? pretence)
        => new(witness, response, drive, reading, Effects, pretence);
}
