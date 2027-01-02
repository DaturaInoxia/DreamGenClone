using System.Globalization;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Random;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Domain.RolePlay.Drama.World;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-621 Slice 1: the plan-time public-surface witness decision. Unlike <see cref="DisplayWitness"/>, which owns display
/// rows, this seam runs on ordinary wife–other public beats (courtship, banter, approach, cover-take, pair departure)
/// where the husband is openly present or adjacent to sound. It records what he perceived, knows and how he responded,
/// and the scene/verifier contract receives the same resolved clause. It adds no beat. It adds the husband's own render
/// position only when he is in the beat's scene room and its decided response is an inward reaction worth rendering (see
/// <see cref="RendersObserverPosition(HusbandWitnessDecision)"/>); a miss, does-not-care, a sound-adjacent witness or one
/// left at the origin of a relocation to another room stays passive and lives only in the witness record and the shared
/// observer clause (F9, HUSBAND-AGENCY-PLAN section 4.1).
/// </summary>
public sealed record HusbandWitnessDecision(
    string HusbandAgentId,
    string WifeAgentId,
    string OtherAgentId,
    string What,
    string Perception,
    string Knowledge,
    string Response,
    string MissReason,
    string SourceKind,
    /// <summary>
    /// D-621 R2-07: the witness origin — where the witnessed/missed beat occurred (the pair's origin for a relocating
    /// beat, the scene place otherwise). Written as `loc` on the `witness-response` fact for every perception.
    /// </summary>
    string? LocationId,
    decimal PerceptionPropensity,
    IReadOnlyList<string> MustInclude,
    IReadOnlyList<string> MustNot,
    IReadOnlyList<string> Effects,
    RngDraw? Draw,
    /// <summary>
    /// D-621k / F9: true when the husband is in this beat's scene room (at the witness origin and the scene location;
    /// not sound-adjacent and not left at the origin of a relocation to another room). Only an in-scene witness can be a
    /// scene position; the shared observer clause still names the adjacent one, and the witness record is always
    /// written. A legacy plan without the field reads false.
    /// </summary>
    bool InScene = false);

public static class HusbandWitness
{
    public const string DrawStream = "husband-witness";
    public const string WitnessTag = "witness:public-surface";
    public const string ObservablePublicExchangeTag = DiscoveryObservation.ObservablePublicExchangeTag;

    public const string PerceptionSees = "sees";
    public const string PerceptionHeard = "heard";
    public const string PerceptionMisses = "misses";

    public const string KnowledgeMiss = "miss";
    public const string KnowledgeExplainsAway = "explains-away";
    public const string KnowledgeKnows = "knows";

    public const string ResponseMisses = "misses";
    public const string ResponseExplainsAway = "explains-away";
    public const string ResponsePretends = "pretends";
    public const string ResponseThrills = "thrills";
    public const string ResponseDoesNotCare = "does-not-care";
    public const string ResponseConfrontLater = "confront-later";
    public const string ResponseParticipateLater = "participate-later";

    public const string MissAttentionElsewhere = "attention-elsewhere";
    public const string MissSoundNotRegistered = "sound-not-registered";
    public const string MissOutOfSight = "out-of-sight";

    private static readonly HashSet<string> CoveredActTags = new(StringComparer.Ordinal)
    {
        "ladder",
        "finish",
        "content:display",
        "display:witness",
    };

    /// <summary>
    /// Resolve one public-surface witness. Null means the beat is not witness-eligible (display rows are owned by
    /// <see cref="DisplayWitness"/>; covered acts are D-534-excluded; a concealed/absent husband is the watcher's lane;
    /// a husband-initiated beat is his own move).
    /// </summary>
    public static HusbandWitnessDecision? Resolve(
        StoryletEntry storylet,
        IReadOnlyDictionary<string, string> bindings,
        DramaState state,
        string sceneLocationId,
        LocationMap locations,
        ulong sessionSeed,
        long drawIndex,
        HusbandWitnessSettings settings,
        HusbandResponseSettings responsePolicy)
    {
        ArgumentNullException.ThrowIfNull(storylet);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(locations);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocationId);
        if (settings is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Husband witness: EngineSettings.husbandWitness is required; witness policy has no code defaults.");
        }

        if (responsePolicy is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Husband witness: EngineSettings.husbandResponse is required; response thresholds have no code defaults.");
        }

        var tags = storylet.Payload.Tags;
        var coveredFacadeSurface = storylet.Payload.PublicContact == PublicContact.Covered;
        if (!coveredFacadeSurface
            && (tags.Any(CoveredActTags.Contains)
                || storylet.Payload.PublicContact == PublicContact.Covered
                || ActRungs.CodeOf(storylet.Payload) is not null
                || storylet.Id.StartsWith("publicfacade.under-cover", StringComparison.Ordinal)))
        {
            return null;
        }

        if (string.Equals(storylet.Payload.Initiator?.Role, DramaRoles.Husband, StringComparison.Ordinal))
        {
            return null;
        }

        var husband = FindHusband(state);
        if (husband is null || string.IsNullOrWhiteSpace(husband.LocationId))
        {
            return null;
        }

        var concealment = ConcealmentState.InForce(state, state.StepIndex + 1);
        if (concealment.IsConcealed(husband.AgentId))
        {
            return null;
        }

        var wifeId = RoleId(bindings, state, DramaRoles.Wife);
        var otherId = OtherId(bindings, state);
        if (wifeId is null || otherId is null)
        {
            return null;
        }

        if (string.Equals(husband.AgentId, otherId, StringComparison.Ordinal))
        {
            return null;
        }

        // A public beat is eligible when it explicitly declares the witness surface or actually binds the wife and the
        // other man (approach, banter, cover, route, departure).
        var declaresSurface = tags.Contains(ObservablePublicExchangeTag, StringComparer.Ordinal)
            || tags.Contains(WitnessTag, StringComparer.Ordinal);
        if (!declaresSurface && !(bindings.ContainsKey(DramaRoles.Wife)
            && DramaRoles.OtherBindings(bindings).Count > 0))
        {
            return null;
        }

        var wife = state.Agents.TryGetValue(wifeId, out var wifeAgent) ? wifeAgent : null;
        var other = state.Agents.TryGetValue(otherId, out var otherAgent) ? otherAgent : null;
        if (wife is null || other is null
            || string.IsNullOrWhiteSpace(wife.LocationId)
            || string.IsNullOrWhiteSpace(other.LocationId)
            || !locations.Exists(wife.LocationId)
            || !locations.Exists(other.LocationId))
        {
            return null;
        }

        // D-621 IG-01: a relocating beat's sceneLocationId is the DESTINATION; the husband can only perceive the
        // departure at the pair's ORIGIN (where they and he still are in driftState). A non-relocating beat uses the
        // beat's place as before.
        var relocating = storylet.Payload.Relocation is not null
            || tags.Contains("content:relocation", StringComparer.Ordinal);
        var originLocationId = relocating ? wife.LocationId : sceneLocationId;
        var husbandLoc = husband.LocationId;
        var sameRoom = string.Equals(husbandLoc, originLocationId, StringComparison.Ordinal);
        // D-621k / F9: only a husband in this beat's own scene room can become a scene position. He must be at the
        // witness origin AND the beat's scene location: a sound-adjacent husband is not in the room, and a relocation to
        // another room leaves him at the origin while the scene is the destination. A same-room cover relocation (the
        // scene stays his room) keeps him eligible. Both excluded cases still get the witness record and the shared
        // observer clause, never a scene position.
        var inScene = relocating
            ? sameRoom
            : sameRoom && string.Equals(husbandLoc, sceneLocationId, StringComparison.Ordinal);
        var pairSamePlace = string.Equals(wife.LocationId, other.LocationId, StringComparison.Ordinal);

        var adjacent = false;
        if (!sameRoom
            && string.Equals(wife.LocationId, originLocationId, StringComparison.Ordinal)
            && locations.Exists(husbandLoc))
        {
            adjacent = locations.Adjacent(husbandLoc, "husband witness sound path")
                .Contains(originLocationId, StringComparer.Ordinal);
        }

        var originPlace = locations.Require(originLocationId, "husband witness origin");
        var sightline = !RoomGraph.IsComplete(originPlace)
            || DiscoveryObservation.HasVisualSightline(originPlace, null);
        var visible = sameRoom
            && pairSamePlace
            && sightline
            && (coveredFacadeSurface
                || (concealment.Perceives(husband.AgentId, wifeId)
                    && concealment.Perceives(husband.AgentId, otherId)));

        var audible = false;
        if (pairSamePlace && (sameRoom || adjacent))
        {
            var pairPlace = locations.Require(wife.LocationId, "husband witness sound path");
            if (FrameBands.TryParseSound(pairPlace.Sound, out var placeSound))
            {
                audible = FrameBands.Audibility(placeSound, null, 0) == SoundBand.Carries;
            }
        }

        if (!visible && !audible)
        {
            return null;
        }

        var perceptiveness = ReadDimension(husband, "disposition.perceptiveness");
        var attentiveness = ReadDimension(husband, "disposition.attentiveness");
        var propensity = Clamp(
            ((perceptiveness * settings.PerceptivenessWeight) + (attentiveness * settings.AttentivenessWeight)) / 100m,
            0m,
            1m);

        var value = RandomStreams.Uniform(RandomStreams.Draw(
            RandomStreams.StreamSeed(sessionSeed, DrawStream),
            drawIndex));
        var draw = new RngDraw(DrawStream, drawIndex, value, "husband-witness");
        var perceives = value < propensity;

        var perception = !perceives
            ? PerceptionMisses
            : visible
                ? PerceptionSees
                : PerceptionHeard;
        var knowledge = !perceives
            ? KnowledgeMiss
            : attentiveness >= settings.AttentiveFloor
                ? KnowledgeKnows
                : KnowledgeExplainsAway;
        var response = ResponseOf(state, perception, knowledge, husband, wifeId, responsePolicy);
        var missReason = perceives
            ? string.Empty
            : visible
                ? MissAttentionElsewhere
                : MissSoundNotRegistered;

        var sourceKind = coveredFacadeSurface ? "facade-surface" : "public-surface";
        var clauses = !inScene
            ? OffSceneClauses(perception, response)
            : coveredFacadeSurface
                ? FacadeSurfaceClauses(perception, knowledge, response, missReason)
                : ClauseOf(perception, knowledge, response, missReason);
        var effects = EffectsOf(
            storylet.Id,
            husband.AgentId,
            wifeId,
            otherId,
            perception,
            knowledge,
            response,
            missReason,
            originLocationId,
            sourceKind);

        return new HusbandWitnessDecision(
            husband.AgentId,
            wifeId,
            otherId,
            storylet.Id,
            perception,
            knowledge,
            response,
            missReason,
            sourceKind,
            originLocationId,
            propensity,
            clauses.MustInclude,
            clauses.MustNot,
            effects,
            draw,
            inScene);
    }

    /// <summary>
    /// An in-scene resolved witness gets private prose even when missing the concealed meaning. An off-room witness
    /// remains outside the shared scene.
    /// </summary>
    public static bool RendersObserverPosition(HusbandWitnessDecision witness)
    {
        ArgumentNullException.ThrowIfNull(witness);
        _ = ReactionWorthRendering(witness);
        return witness.InScene;
    }

    public static bool IsPassiveObservation(StoryletEntry storylet)
        => storylet.Payload.Initiator.Role == DramaRoles.Husband
            && storylet.Payload.Tags.Contains("agenda:watchful", StringComparer.Ordinal)
            && !storylet.Payload.Tags.Contains("content:facilitate", StringComparer.Ordinal)
            && !storylet.Payload.Tags.Contains("content:interrupt", StringComparer.Ordinal)
            && !storylet.Payload.Tags.Contains("agenda:confront", StringComparer.Ordinal)
            && !storylet.Id.StartsWith("conceal.watcher.", StringComparison.Ordinal);

    /// <summary>
    /// Classifies and validates the resolved response independently of the observer position's physical presence.
    /// </summary>
    public static bool ReactionWorthRendering(HusbandWitnessDecision witness)
    {
        ArgumentNullException.ThrowIfNull(witness);
        return ReactionWorthRendering(witness.Response);
    }

    /// <summary>D-621 / F9: the response half of <see cref="ReactionWorthRendering(HusbandWitnessDecision)"/>.</summary>
    public static bool ReactionWorthRendering(string response) => response switch
    {
        ResponseMisses or ResponseDoesNotCare => false,
        ResponseExplainsAway or ResponsePretends or ResponseThrills or ResponseConfrontLater or ResponseParticipateLater
            => true,
        _ => throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Husband witness: unknown response '{response}'.")
    };

    /// <summary>The shared public clause pair for writer and verifier; one resolved decision, no writer-invented noticing.</summary>
    public static (IReadOnlyList<string> MustInclude, IReadOnlyList<string> MustNot) SceneClauses(
        HusbandWitnessDecision witness)
    {
        ArgumentNullException.ThrowIfNull(witness);
        if (!witness.InScene)
        {
            return OffSceneClauses(witness.Perception, witness.Response);
        }

        if (string.Equals(witness.SourceKind, "facade-surface", StringComparison.Ordinal))
        {
            return (witness.MustInclude, witness.MustNot);
        }

        return ClauseOf(witness.Perception, witness.Knowledge, witness.Response, witness.MissReason);
    }

    /// <summary>
    /// D-637 (session c477a2ba step 7): when the husband is in an adjacent room (<c>InScene == false</c>, no position on
    /// this page), the engine still commits <c>witness-response</c> and <c>observed-interaction</c>, but the shared
    /// scene contract must NOT order the writer to stage him hearing from another room (which violates both
    /// <c>knowledgeOutsideView</c> for characters who believe him elsewhere and same-room <c>Continuity</c>).
    /// </summary>
    private static (IReadOnlyList<string> MustInclude, IReadOnlyList<string> MustNot) OffSceneClauses(
        string perception,
        string response)
    {
        var mustNot = new List<string>();
        if (perception == PerceptionMisses)
        {
            mustNot.Add("the husband seeing, hearing or answering this interaction");
        }
        else if (response == ResponseConfrontLater)
        {
            mustNot.Add("the husband entering this room or confronting her in this beat");
        }
        else if (response == ResponseParticipateLater)
        {
            mustNot.Add("the husband entering this room or joining the encounter in this beat");
        }
        else if (response == ResponseThrills)
        {
            mustNot.Add("the husband entering this room, confronting her, or joining in this beat");
        }

        return ([], mustNot);
    }

    private static (IReadOnlyList<string> MustInclude, IReadOnlyList<string> MustNot) FacadeSurfaceClauses(
        string perception, string knowledge, string response, string missReason)
    {
        var reaction = ClauseOf(perception, knowledge, response, missReason);
        return (
            [.. reaction.MustInclude,
                "The husband's private reaction stays bounded to the audible and above-cover public surface, "
                    + "and to the resolved perception; nothing behind the cover becomes knowledge of the hidden act."],
            [.. reaction.MustNot,
                "the husband seeing behind or below the cover, seeing the hidden hands or covered contact, or catching the act"]);
    }

    private static (IReadOnlyList<string> MustInclude, IReadOnlyList<string> MustNot) ClauseOf(
        string perception,
        string knowledge,
        string response,
        string missReason)
    {
        var include = new List<string>(2);
        var mustNot = new List<string>();
        switch (perception)
        {
            case PerceptionMisses:
                include.Add("The husband is present but does not register the interaction; keep what he sees and does "
                    + "elsewhere and give him no reaction to it.");
                mustNot.Add("the husband seeing, hearing or answering this interaction");
                break;
            case PerceptionSees:
                include.Add(response == ResponsePretends
                    ? "The husband sees the interaction and gives no outward sign of what he saw; the others do not catch him watching."
                    : "The husband is present and sees the interaction between her and the other man.");
                break;
            case PerceptionHeard:
                include.Add("The husband hears the interaction from where he is and can place what he heard without seeing it.");
                break;
            default:
                throw new DramaConfigurationException(
                    "DRAMA-CFG-002",
                    $"Husband witness: unknown perception '{perception}'.");
        }

        if (perception != PerceptionMisses
            && string.Equals(knowledge, KnowledgeExplainsAway, StringComparison.Ordinal))
        {
            include.Add("He sees or hears something but explains it away as nothing meant for the other man.");
            mustNot.Add("the husband knowing what the interaction was for");
        }

        if (perception != PerceptionMisses && response == ResponseConfrontLater)
        {
            mustNot.Add("the husband confronting her in this beat");
        }
        else if (perception != PerceptionMisses && response == ResponseParticipateLater)
        {
            mustNot.Add("the husband joining the encounter in this beat");
        }
        else if (perception != PerceptionMisses && response == ResponseThrills)
        {
            mustNot.Add("the husband confronting her or joining in this beat");
        }

        if (perception == PerceptionMisses && string.IsNullOrWhiteSpace(missReason))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-002",
                "Husband witness: a miss must carry its resolved miss reason.");
        }

        return (include, mustNot);
    }

    private static string ResponseOf(
        DramaState state,
        string perception,
        string knowledge,
        AgentRuntime husband,
        string wifeId,
        HusbandResponseSettings responsePolicy)
    {
        if (perception == PerceptionMisses)
        {
            return ResponseMisses;
        }

        if (string.Equals(knowledge, KnowledgeExplainsAway, StringComparison.Ordinal))
        {
            return ResponseExplainsAway;
        }

        if (HasPairFact(state, husband.AgentId, wifeId, "hides-knows"))
        {
            return ResponsePretends;
        }

        var jealousy = ReadDimension(husband, "disposition.jealousy");
        var tension = ReadDimension(husband, "affect.tension");
        var discretion = ReadDimension(husband, "disposition.discretion");
        var compersion = ReadDimension(husband, "disposition.compersion");
        var assertiveness = ReadDimension(husband, "disposition.assertiveness");
        var voyeurism = ReadDimension(husband, "disposition.voyeurism");
        var riskTolerance = ReadDimension(husband, "disposition.riskTolerance");
        var acceptance = ReadDimension(husband, "disposition.acceptance");

        if (jealousy >= responsePolicy.ConfrontJealousy
            && tension >= responsePolicy.ConfrontTension
            && discretion <= responsePolicy.ConfrontDiscretion)
        {
            return ResponseConfrontLater;
        }

        if (compersion >= responsePolicy.GiveSpaceCompersionFloor
            && voyeurism < responsePolicy.GiveSpaceVoyeurismCeiling)
        {
            return ResponseDoesNotCare;
        }

        if (compersion >= responsePolicy.JoinCompersion && assertiveness >= responsePolicy.JoinAssertiveness)
        {
            return ResponseParticipateLater;
        }

        if (voyeurism >= responsePolicy.WatchVoyeurism && riskTolerance >= responsePolicy.WatchRiskTolerance)
        {
            return ResponseThrills;
        }

        if (acceptance >= HusbandAcceptance.Accepts && jealousy < HusbandAcceptance.ConcealmentJealousy)
        {
            return ResponseDoesNotCare;
        }

        return ResponsePretends;
    }

    private static IReadOnlyList<string> EffectsOf(
        string what,
        string husbandId,
        string wifeId,
        string otherId,
        string perception,
        string knowledge,
        string response,
        string missReason,
        string locationId,
        string sourceKind)
    {
        var args = "a: '" + husbandId + "', b: '" + wifeId + "', c: '" + otherId + "', what: '" + what
            + "', perception: '" + perception + "', knowledge: '" + knowledge + "', response: '" + response
            + "', missReason: '" + missReason + "', sourceKind: '" + sourceKind + "', loc: '" + locationId + "'";

        return ["fact('witness-response', {" + args + "}, channel: 'Private')"];
    }

    private static string? RoleId(
        IReadOnlyDictionary<string, string> bindings,
        DramaState state,
        string role)
    {
        if (bindings.TryGetValue(role, out var bound) && state.Agents.ContainsKey(bound))
        {
            return bound;
        }

        foreach (var agent in state.Agents.Values)
        {
            if (string.Equals(agent.Role, role, StringComparison.Ordinal))
            {
                return agent.AgentId;
            }
        }

        return null;
    }

    private static string? OtherId(IReadOnlyDictionary<string, string> bindings, DramaState state)
    {
        foreach (var binding in DramaRoles.OtherBindings(bindings))
        {
            if (state.Agents.ContainsKey(binding.Value))
            {
                return binding.Value;
            }
        }

        foreach (var agent in state.Agents.Values)
        {
            if (string.Equals(agent.Role, DramaRoles.Other, StringComparison.Ordinal))
            {
                return agent.AgentId;
            }
        }

        return null;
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
                    $"Husband witness: the session has more than one husband ('{husband.AgentId}', '{agent.AgentId}').");
            }

            husband = agent;
        }

        return husband;
    }

    private static decimal ReadDimension(AgentRuntime agent, string dimension)
    {
        if (agent.Dims.TryGetValue(dimension, out var value))
        {
            return value;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Husband witness: agent '{agent.AgentId}' has no dimension '{dimension}'.");
    }

    private static bool HasPairFact(DramaState state, string husbandId, string wifeId, string factTypeId)
    {
        foreach (var fact in state.Facts)
        {
            if (!string.Equals(fact.FactTypeId, factTypeId, StringComparison.Ordinal))
            {
                continue;
            }

            if (fact.Args.TryGetValue("a", out var a)
                && a is string actor
                && string.Equals(actor, husbandId, StringComparison.Ordinal)
                && fact.Args.TryGetValue("b", out var b)
                && b is string target
                && string.Equals(target, wifeId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static decimal Clamp(decimal value, decimal min, decimal max)
        => value < min ? min : value > max ? max : value;
}
