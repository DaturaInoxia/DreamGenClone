using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.Random;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>The inputs of one check resolution (stage 4, ARCHITECTURE-V2 section 11 item 4).</summary>
public sealed record CheckRequest(
    StoryletEntry Storylet,
    IReadOnlyDictionary<string, string> Bindings,
    ICelState State,
    decimal CrossingPropensityScale,
    ulong SessionSeed,
    long ChecksDrawIndex,
    long NoticingDrawIndex);

/// <summary>The resolved checks and noticing checks plus every recorded draw.</summary>
public sealed record CheckResolution(
    IReadOnlyList<ResolvedCheck> Checks,
    IReadOnlyList<ResolvedNoticing> Noticing,
    IReadOnlyList<RngDraw> Draws);

/// <summary>
/// B-170 T-S2-32 / ARCHITECTURE-V2 section 11 item 4: resolves the load-bearing checks and the covert-action noticing
/// checks for one step. Every propensity is CEL over the bound state (no threshold table), crossing-class propensities
/// are scaled by the session's crossing control, and the two draw streams are separate (<c>checks</c>,
/// <c>noticing</c>). A check has exactly two outcomes at S2: the first is taken when the draw is below the propensity,
/// the second otherwise. Pure and seeded; every draw is returned so the caller journals it.
/// </summary>
public static class CheckResolver
{
    /// <summary>B-170 DATA-MODEL 6.2: the load-bearing outcome stream.</summary>
    public const string ChecksStream = "checks";

    /// <summary>B-170 DATA-MODEL 6.2: the covert-action noticing stream.</summary>
    public const string NoticingStream = "noticing";

    /// <summary>The observer value that means "everyone present at the actor's location" (DATA-MODEL 3.2).</summary>
    public const string AnyPresentObserver = "AnyPresent";

    public static CheckResolution Resolve(CheckRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Bindings);
        ArgumentNullException.ThrowIfNull(request.State);

        if (request.CrossingPropensityScale < 0m)
        {
            throw ConfigError($"session crossingPropensityScale {request.CrossingPropensityScale} is negative.");
        }

        var checks = new List<ResolvedCheck>();
        var noticing = new List<ResolvedNoticing>();
        var draws = new List<RngDraw>();

        var checksSeed = RandomStreams.StreamSeed(request.SessionSeed, ChecksStream);
        var noticingSeed = RandomStreams.StreamSeed(request.SessionSeed, NoticingStream);
        var checkIndex = request.ChecksDrawIndex;
        var noticingIndex = request.NoticingDrawIndex;

        foreach (var check in request.Storylet.Payload.Checks)
        {
            var subject = RequireBinding(request.Bindings, check.SubjectRole, request.Storylet.Id);
            var raw = EvaluateNumber(request.State, request.Bindings, check.Propensity, request.Storylet.Id, $"checks.{check.Id}.propensity");
            if (raw < 0m || raw > 1m)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CEL-003",
                    $"Kind='Storylet', EntryId='{request.Storylet.Id}' field 'checks.{check.Id}.propensity': {raw} is outside 0..1.");
            }

            var scale = 1m;
            if (check.Class == OutcomeClass.Crossing)
            {
                scale = request.CrossingPropensityScale;
            }

            var effective = raw * scale;
            if (effective > 1m)
            {
                effective = 1m;
            }

            if (effective < 0m)
            {
                effective = 0m;
            }

            if (check.Outcomes.Count != 2)
            {
                throw ConfigError(
                    $"Kind='Storylet', EntryId='{request.Storylet.Id}' field 'checks.{check.Id}.outcomes': S2 resolves exactly two outcomes, found {check.Outcomes.Count}.");
            }

            var value = RandomStreams.Uniform(RandomStreams.Draw(checksSeed, checkIndex));
            draws.Add(new RngDraw(ChecksStream, checkIndex, value, $"check:{check.Id}"));
            checkIndex++;

            var outcome = value < effective ? check.Outcomes[0] : check.Outcomes[1];
            checks.Add(new ResolvedCheck(
                check.Id,
                check.Class,
                subject,
                new PropensityTerms(raw, scale, effective),
                value,
                outcome.Id));
        }

        foreach (var action in request.Storylet.Payload.Contract.CovertActions)
        {
            var actor = RequireBinding(request.Bindings, action.ActorRole, request.Storylet.Id);
            foreach (var rule in action.Noticing)
            {
                foreach (var observer in Observers(request.State, request.Bindings, rule, actor, request.Storylet.Id))
                {
                    var propensity = EvaluateNumber(
                        request.State,
                        request.Bindings,
                        rule.Propensity,
                        request.Storylet.Id,
                        $"contract.covertActions.{action.Id}.noticing.{rule.Observer}.propensity");

                    if (propensity < 0m || propensity > 1m)
                    {
                        throw new DramaConfigurationException(
                            "DRAMA-CEL-003",
                            $"Kind='Storylet', EntryId='{request.Storylet.Id}' field 'contract.covertActions.{action.Id}.noticing.{rule.Observer}.propensity': {propensity} is outside 0..1.");
                    }

                    var value = RandomStreams.Uniform(RandomStreams.Draw(noticingSeed, noticingIndex));
                    draws.Add(new RngDraw(NoticingStream, noticingIndex, value, $"noticing:{action.Id}:{observer}"));
                    noticingIndex++;

                    noticing.Add(new ResolvedNoticing(action.Id, observer, propensity, value, value < propensity));
                }
            }
        }

        return new CheckResolution(checks, noticing, draws);
    }

    private static IReadOnlyList<string> Observers(
        ICelState state,
        IReadOnlyDictionary<string, string> bindings,
        Noticing rule,
        string actor,
        string storyletId)
    {
        if (!string.Equals(rule.Observer, AnyPresentObserver, StringComparison.Ordinal))
        {
            return [RequireBinding(bindings, rule.Observer, storyletId)];
        }

        var location = state.LocationOf(actor);
        if (location is null)
        {
            throw new DramaConfigurationException(
                "DRAMA-CEL-003",
                $"Kind='Storylet', EntryId='{storyletId}': the covert actor '{actor}' is off stage, so 'AnyPresent' has no audience.");
        }

        var observers = new List<string>();
        foreach (var present in state.PresentAt(location))
        {
            if (!string.Equals(present, actor, StringComparison.Ordinal))
            {
                observers.Add(present);
            }
        }

        return observers;
    }

    private static decimal EvaluateNumber(
        ICelState state,
        IReadOnlyDictionary<string, string> bindings,
        string source,
        string storyletId,
        string field)
    {
        object value;
        try
        {
            value = CelEvaluator.Evaluate(CelParser.Parse(source), state, AsBindings(bindings));
        }
        catch (DramaConfigurationException ex) when (ex.Code == "DRAMA-CEL-003")
        {
            // The context is part of the diagnostic: a CEL failure in a propensity names the storylet, the field, and the
            // roles that were actually bound, so "unknown binding 'husband'" can be traced to the beat that read it.
            throw new DramaConfigurationException(
                ex.Code,
                $"Kind='Storylet', EntryId='{storyletId}' field '{field}': {ex.Message} "
                + $"(bound roles: {string.Join(", ", bindings.Keys)}).");
        }

        if (value is decimal number)
        {
            return number;
        }

        throw new DramaConfigurationException(
            "DRAMA-CEL-003",
            $"Kind='Storylet', EntryId='{storyletId}' field '{field}': expected Number, got {value.GetType().Name}.");
    }

    private static SortedDictionary<string, object> AsBindings(IReadOnlyDictionary<string, string> bindings)
    {
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in bindings)
        {
            values[pair.Key] = pair.Value;
        }

        return values;
    }

    private static string RequireBinding(IReadOnlyDictionary<string, string> bindings, string role, string storyletId)
    {
        if (!bindings.TryGetValue(role, out var agentId))
        {
            throw ConfigError($"Kind='Storylet', EntryId='{storyletId}': role '{role}' is not bound.");
        }

        return agentId;
    }

    private static DramaConfigurationException ConfigError(string reason)
        => new("DRAMA-CFG-002", reason);
}
