using System.Globalization;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// The display's witness decision: the optional husband who is openly nearby, what he perceived, what he knows, and his
/// response. This is plan data, resolved once, so a retry and a replay read the same decision.
/// </summary>
public sealed record DisplayWitnessDecision(
    string HusbandAgentId,
    string WifeAgentId,
    string OtherAgentId,
    string DisplayId,
    string KnowledgeMode,
    decimal PerceptionPropensity,
    string Perception,
    string Knowledge,
    string Response,
    string Drive,
    decimal Reading,
    decimal Risk,
    decimal ThrillBonus,
    AgentControl Control,
    IReadOnlyList<string> MustInclude,
    IReadOnlyList<string> MustNot,
    IReadOnlyList<string> Effects,
    RngDraw? Draw);

/// <summary>
/// DISPLAY-ONLY witness/response seam (Slice 1, D-1 - D-7). The display is the wife's seduction of the OTHER MAN. The
/// husband is not a role in the sixteen optional rows; when he is openly in the display's room, this seam places him as
/// a scene witness, resolves his perception from his perceptiveness and attentiveness, records what he knows, and
/// chooses his response from his own state. It does not use the concealed watcher POV, the encounter exposure policy,
/// or an encounter route. A hidden or absent husband yields no decision and no position.
/// </summary>
public static class DisplayWitness
{
    /// <summary>The pack tag every display row that uses this seam carries.</summary>
    public const string WitnessTag = "display:witness";

    /// <summary>The three explicit knowledge-situation tags. The other sixteen rows resolve from the state.</summary>
    public const string UnawareTag = "display:knowledge-unaware";

    public const string PretendsTag = "display:knowledge-pretends";

    public const string KnowsSheDoesNotTag = "display:knowledge-knows-she-does-not";

    /// <summary>The display's own randomness stream. It is separate from the storylet checks and the watcher.</summary>
    public const string DrawStream = "display-witness";

    public const string Misses = "misses";

    public const string ExplainsAway = "explains-away";

    public const string Pretends = "pretends";

    public const string Thrills = "thrills";

    public const string DoesNotCare = "does-not-care";

    public const string ConfrontLater = "confront-later";

    public const string ParticipateLater = "participate-later";

    public const string KnowledgeMiss = "miss";

    public const string KnowledgeExplain = "explains-away";

    public const string KnowledgeKnows = "knows";

    public const string PerceptionMiss = "misses";

    public const string PerceptionSees = "sees";

    /// <summary>The awareness floor for knowing him attentive; the same authored attention axis the display uses.</summary>
    public const decimal AttentionFloor = 40m;

    // The existing WatcherPass/HusbandAcceptance thresholds are reused rather than duplicated: the response is a state
    // reading of the husband, not a new display tuning block. Numeric display tuning is R4a.
    private const decimal ConfrontJealousy = WatcherPass.ConfrontJealousy;
    private const decimal ConfrontTension = WatcherPass.ConfrontTension;
    private const decimal ConfrontDiscretion = WatcherPass.ConfrontDiscretion;
    private const decimal JoinCompersion = WatcherPass.JoinCompersion;
    private const decimal JoinAssertiveness = WatcherPass.JoinAssertiveness;
    private const decimal WatchVoyeurism = WatcherPass.WatchVoyeurism;
    private const decimal WatchRiskTolerance = WatcherPass.WatchRiskTolerance;

    /// <summary>
    /// Resolve the witness for one selected display beat. Null means this is not a display row, or the husband is not
    /// openly in the room, so the beat has no witness part. The caller must pass the session's agent controls: a missing
    /// control is a named <c>DRAMA-CFG-002</c>, never a silent engine default.
    /// </summary>
    public static DisplayWitnessDecision? Resolve(
        StoryletEntry storylet,
        IReadOnlyDictionary<string, string> bindings,
        DramaState state,
        string sceneLocationId,
        ulong sessionSeed,
        long drawIndex,
        IReadOnlyDictionary<string, AgentControl> agentControls,
        DisplayRiskSettings displayRisk)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(agentControls);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocationId);
        if (displayRisk is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Display witness: EngineSettings.displayRisk is required; display risk and thrill policy has no code defaults.");
        }

        if (!storylet.Payload.Tags.Contains(WitnessTag, StringComparer.Ordinal))
        {
            return null;
        }

        var wifeId = RequireBinding(bindings, DramaRoles.Wife, storylet.Id);
        var otherId = RequireBinding(bindings, DramaRoles.Other, storylet.Id);
        var husband = FindHusband(state);
        if (husband is null)
        {
            return null;
        }

        // Openly nearby only: a hidden husband is the encounter watcher's territory and must not be rendered into the
        // display's scene. The wife and the other man can both see him when he is open.
        if (!string.Equals(husband.LocationId, sceneLocationId, StringComparison.Ordinal))
        {
            return null;
        }

        var concealment = ConcealmentState.InForce(state, state.StepIndex + 1);
        if (!concealment.Perceives(wifeId, husband.AgentId) || !concealment.Perceives(otherId, husband.AgentId))
        {
            return null;
        }

        if (!agentControls.TryGetValue(husband.AgentId, out var control))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Display witness: session settings agentControl has no entry for husband '{husband.AgentId}'.");
        }

        var mode = KnowledgeModeOf(storylet.Payload);
        var perceptiveness = ReadDimension(husband, "disposition.perceptiveness");
        var attentiveness = ReadDimension(husband, "disposition.attentiveness");
        var propensity = Clamp((perceptiveness / 100m + attentiveness / 100m) / 2m, 0m, 1m);

        RngDraw? draw = null;
        var sees = mode switch
        {
            UnawareTag => false,
            PretendsTag or KnowsSheDoesNotTag => true,
            _ => false,
        };

        if (mode is null)
        {
            var value = RandomStreams.Uniform(RandomStreams.Draw(
                RandomStreams.StreamSeed(sessionSeed, DrawStream),
                drawIndex));
            draw = new RngDraw(DrawStream, drawIndex, value, "display-witness");
            sees = value < propensity;
        }

        var perception = sees ? PerceptionSees : PerceptionMiss;
        var knowledge = KnowledgeOf(sees, mode, husband, displayRisk.KnownAttentiveFloor);
        var response = ResponseOf(state, sees, knowledge, mode, husband, wifeId);

        var risk = DisplayRisk.Of(state, sceneLocationId, wifeId, husband.AgentId, state.StepIndex + 1, displayRisk);
        var (drive, reading) = ResponseDrive(state, response, husband, wifeId);
        if (response == Misses)
        {
            drive = "perception";
            reading = propensity;
        }

        var clauses = ClauseOf(response, knowledge, mode);

        var effects = EffectsOf(
            storylet.Id,
            husband.AgentId,
            wifeId,
            mode,
            perception,
            knowledge,
            response,
            drive,
            reading,
            risk);

        return new DisplayWitnessDecision(
            husband.AgentId,
            wifeId,
            otherId,
            storylet.Id,
            mode ?? "auto",
            propensity,
            perception,
            knowledge,
            response,
            drive,
            reading,
            risk.Risk,
            risk.ThrillBonus,
            control,
            clauses.MustInclude,
            clauses.MustNot,
            effects,
            draw);
    }

    private static string? KnowledgeModeOf(Storylet storylet)
    {
        if (storylet.Tags.Contains(UnawareTag, StringComparer.Ordinal))
        {
            return UnawareTag;
        }

        if (storylet.Tags.Contains(PretendsTag, StringComparer.Ordinal))
        {
            return PretendsTag;
        }

        if (storylet.Tags.Contains(KnowsSheDoesNotTag, StringComparer.Ordinal))
        {
            return KnowsSheDoesNotTag;
        }

        return null;
    }

    private static string KnowledgeOf(bool sees, string? mode, AgentRuntime husband, decimal knownAttentiveFloor)
    {
        if (!sees)
        {
            return KnowledgeMiss;
        }

        if (mode == PretendsTag || mode == KnowsSheDoesNotTag)
        {
            return KnowledgeKnows;
        }

        if (ReadDimension(husband, "disposition.attentiveness") >= knownAttentiveFloor)
        {
            return KnowledgeKnows;
        }

        return KnowledgeExplain;
    }

    private static string ResponseOf(
        DramaState state,
        bool sees,
        string knowledge,
        string? mode,
        AgentRuntime husband,
        string wifeId)
    {
        if (!sees)
        {
            return Misses;
        }

        if (string.Equals(knowledge, KnowledgeExplain, StringComparison.Ordinal))
        {
            return ExplainsAway;
        }

        if (mode == PretendsTag)
        {
            return Pretends;
        }

        var jealousy = ReadDimension(husband, "disposition.jealousy");
        var tension = ReadDimension(husband, "affect.tension");
        var discretion = ReadDimension(husband, "disposition.discretion");
        var compersion = ReadDimension(husband, "disposition.compersion");
        var assertiveness = ReadDimension(husband, "disposition.assertiveness");
        var voyeurism = ReadDimension(husband, "disposition.voyeurism");
        var riskTolerance = ReadDimension(husband, "disposition.riskTolerance");
        var acceptance = ReadDimension(husband, "disposition.acceptance");

        if (HasPairFact(state, husband.AgentId, wifeId, "hides-knows"))
        {
            return Pretends;
        }

        if (jealousy >= ConfrontJealousy && tension >= ConfrontTension && discretion <= ConfrontDiscretion)
        {
            return ConfrontLater;
        }

        if (compersion >= JoinCompersion && assertiveness >= JoinAssertiveness)
        {
            return ParticipateLater;
        }

        if (voyeurism >= WatchVoyeurism && riskTolerance >= WatchRiskTolerance)
        {
            return Thrills;
        }

        if (acceptance >= HusbandAcceptance.Accepts && jealousy < HusbandAcceptance.ConcealmentJealousy)
        {
            return DoesNotCare;
        }

        return Pretends;
    }

    private static (string Drive, decimal Reading) ResponseDrive(
        DramaState state,
        string response,
        AgentRuntime husband,
        string wifeId)
    {
        switch (response)
        {
            case Misses:
                return ("perception", 0m);
            case ExplainsAway:
                return ("attentiveness", ReadDimension(husband, "disposition.attentiveness"));
            case Pretends:
                if (HasPairFact(state, husband.AgentId, wifeId, "hides-knows"))
                {
                    return ("hides-knows", 1m);
                }

                return ("discretion", ReadDimension(husband, "disposition.discretion"));
            case Thrills:
                return ("voyeurism", ReadDimension(husband, "disposition.voyeurism"));
            case DoesNotCare:
                return ("acceptance", ReadDimension(husband, "disposition.acceptance"));
            case ConfrontLater:
                return ("jealousy", ReadDimension(husband, "disposition.jealousy"));
            case ParticipateLater:
                return ("compersion", ReadDimension(husband, "disposition.compersion"));
            default:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Display witness: unknown response '{response}'.");
        }
    }

    private static (IReadOnlyList<string> MustInclude, IReadOnlyList<string> MustNot) ClauseOf(
        string response,
        string knowledge,
        string? mode)
    {
        var include = new List<string>(3);
        var mustNot = new List<string>(3);
        include.Add("The display is still the wife's offer to the other man; the husband is the risk and the audience, "
            + "never the man she is showing off for.");

        switch (response)
        {
            case Misses:
                include.Add("He is in the room but does not register the display; it stays outside his attention and he "
                    + "gives no reaction to it.");
                mustNot.Add("the husband seeing, registering or answering the display");
                break;
            case ExplainsAway:
                include.Add("He sees something but explains it away: the small story he tells himself that it was not for "
                    + "the other man and nothing is wrong. Do not write him knowing what the display was for.");
                mustNot.Add("the husband knowing the display was for the other man");
                break;
            case Pretends:
                include.Add("He sees the display and gives no sign at all: no reaction, no comment, no change in what he "
                    + "is doing. She does not notice him looking, and neither of them acknowledges it.");
                mustNot.Add("the husband giving any sign that he saw");
                mustNot.Add("the wife catching him watching");
                break;
            case Thrills:
                include.Add("He sees the display, knows what the other man is being shown, and the risk and brazenness "
                    + "give him a private thrill.");
                mustNot.Add("the husband confronting her or joining in this beat");
                break;
            case DoesNotCare:
                include.Add("He sees the display and knows what it is for, and it does not move him: he neither confronts "
                    + "her nor gives permission in this beat.");
                mustNot.Add("a confrontation or a grant of permission in this beat");
                break;
            case ConfrontLater:
                include.Add("He sees the display and knows what it is for; he decides he will deal with it later. The "
                    + "confrontation itself does not happen in this beat.");
                mustNot.Add("the confrontation happening in this beat");
                break;
            case ParticipateLater:
                include.Add("He sees the display and knows what it is for; he wants in. He does not act on it in this beat.");
                mustNot.Add("the husband joining the display or the encounter in this beat");
                break;
            default:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Display witness: unknown response '{response}'.");
        }

        if (mode == UnawareTag)
        {
            include.Add("He is present but absorbed elsewhere; the display stays hidden from him.");
        }
        else if (mode == PretendsTag)
        {
            include.Add("He has seen it and gives no sign; she does not catch him watching.");
        }
        else if (mode == KnowsSheDoesNotTag)
        {
            include.Add("He watches from inside the room and knows what she is doing; she does not learn that he knows "
                + "in this beat.");
            mustNot.Add("any line that tells her he is watching or that he knows");
            mustNot.Add("her behaving as though she knows she has an audience");
        }

        if (string.Equals(knowledge, KnowledgeMiss, StringComparison.Ordinal) && response != Misses)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                $"Display witness: knowledge '{knowledge}' cannot carry response '{response}'.");
        }

        return (include, mustNot);
    }

    /// <summary>
    /// D-592 (2026-12-27): public, observable witness outcome clauses for the shared scene contract. Both the scene
    /// writer and the verifier receive these exact clauses so the page cannot contradict the resolved witness decision
    /// (e.g., writing him missing when the plan resolved sees) without leaking private interiority into public prose.
    /// </summary>
    public static (IReadOnlyList<string> MustInclude, IReadOnlyList<string> MustNot) SceneClauses(
        DisplayWitnessDecision witness)
    {
        ArgumentNullException.ThrowIfNull(witness);

        var include = new List<string>(2);
        var mustNot = new List<string>(witness.MustNot);

        switch (witness.Response)
        {
            case Misses:
                include.Add("The husband is in the room but does not register or react to the display.");
                break;
            case ExplainsAway:
                include.Add("The husband catches a glance of the movement in the room without treating it as meant for the other man.");
                break;
            case Pretends:
                include.Add("The husband sees the display and gives no outward sign at all; she does not notice him looking.");
                break;
            case Thrills:
                include.Add("The husband sees the display from inside the room without confronting her or joining in this beat.");
                break;
            case DoesNotCare:
                include.Add("The husband sees the display without confronting her or granting permission in this beat.");
                break;
            case ConfrontLater:
                include.Add("The husband sees the display without confronting her in this beat.");
                break;
            case ParticipateLater:
                include.Add("The husband sees the display without joining in this beat.");
                break;
            default:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Display witness: unknown response '{witness.Response}'.");
        }

        return (include, mustNot);
    }

    private static IReadOnlyList<string> EffectsOf(
        string displayId,
        string husbandId,
        string wifeId,
        string? mode,
        string perception,
        string knowledge,
        string response,
        string drive,
        decimal reading,
        DisplayRiskReading risk)
    {
        var effects = new List<string>(6)
        {
            "fact('display-response', {a: '" + husbandId + "', what: '" + displayId
                + "', perception: '" + perception + "', knowledge: '" + knowledge
                + "', response: '" + response + "', drive: '" + drive + "', reading: "
                + Number(reading) + ", risk: " + Number(risk.Risk) + ", thrill: "
                + Number(risk.ThrillBonus) + "}, channel: 'Private')",
        };

        // D-592: concealment (`hides-knows`) depends on the actor's resolved response/disposition, never an
        // unconditional write whenever `knowledge == knows`. Explicit `display:knowledge-knows-she-does-not` rows
        // whose response is non-pretending preserve knowledge via `knows-she-does-not` without forcing concealment.
        if (knowledge == KnowledgeKnows)
        {
            if (string.Equals(response, Pretends, StringComparison.Ordinal))
            {
                effects.Add("fact('hides-knows', {a: '" + husbandId + "', b: '" + wifeId
                    + "'}, channel: 'Backstory')");
            }
            else if (string.Equals(mode, KnowsSheDoesNotTag, StringComparison.Ordinal))
            {
                effects.Add("fact('knows-she-does-not', {a: '" + husbandId + "', b: '" + wifeId
                    + "'}, channel: 'Backstory')");
            }
        }

        switch (response)
        {
            case ExplainsAway:
                effects.Add("add(agent('" + husbandId + "').affect.tension, 1)");
                break;
            case Pretends:
                effects.Add("add(agent('" + husbandId + "').affect.tension, 2)");
                effects.Add("add(agent('" + husbandId + "').affect.arousal, 1)");
                break;
            case Thrills:
                effects.Add("add(agent('" + husbandId + "').affect.arousal, 3)");
                effects.Add("add(agent('" + husbandId + "').affect.thrill, 2)");
                break;
            case ConfrontLater:
                effects.Add("add(agent('" + husbandId + "').affect.tension, 3)");
                effects.Add("add(agent('" + husbandId + "').affect.jealousy, 2)");
                break;
            case ParticipateLater:
                effects.Add("add(agent('" + husbandId + "').affect.arousal, 2)");
                effects.Add("add(agent('" + husbandId + "').affect.thrill, 1)");
                break;
        }

        if (risk.ThrillBonus > 0m)
        {
            effects.Add("add(agent('" + wifeId + "').affect.thrill, " + Number(risk.ThrillBonus) + ")");
        }

        return effects;
    }

    private static AgentRuntime? FindHusband(DramaState state)
    {
        AgentRuntime? husband = null;
        foreach (var agent in state.Agents.Values)
        {
            if (!string.Equals(agent.Role, DramaRoles.Husband, StringComparison.Ordinal))
            {
                continue;
            }

            if (husband is not null)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Display witness: the session has more than one husband ('{husband.AgentId}', '{agent.AgentId}').");
            }

            husband = agent;
        }

        return husband;
    }

    private static string RequireBinding(
        IReadOnlyDictionary<string, string> bindings,
        string role,
        string storyletId)
    {
        if (bindings.TryGetValue(role, out var agentId) && !string.IsNullOrWhiteSpace(agentId))
        {
            return agentId;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Display witness: storylet '{storyletId}' has no binding for role '{role}'.");
    }

    private static decimal ReadDimension(AgentRuntime agent, string dimension)
    {
        if (agent.Dims.TryGetValue(dimension, out var value))
        {
            return value;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Display witness: agent '{agent.AgentId}' has no dimension '{dimension}'.");
    }

    private static bool HasPairFact(DramaState state, string husbandId, string wifeId, string factTypeId)
    {
        // The witness reads the husband's own knowledge facts to choose his response; the wife's risk reader never does.
        foreach (var fact in state.Facts)
        {
            if (!string.Equals(fact.FactTypeId, factTypeId, StringComparison.Ordinal))
            {
                continue;
            }

            if (!fact.Args.TryGetValue("a", out var a)
                || a is not string actor
                || !string.Equals(actor, husbandId, StringComparison.Ordinal))
            {
                continue;
            }

            if (!fact.Args.TryGetValue("b", out var b)
                || b is not string target
                || !string.Equals(target, wifeId, StringComparison.Ordinal))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    private static decimal Clamp(decimal value, decimal min, decimal max)
        => value < min ? min : value > max ? max : value;

    private static string Number(decimal value) => value.ToString("0.###", CultureInfo.InvariantCulture);
}
