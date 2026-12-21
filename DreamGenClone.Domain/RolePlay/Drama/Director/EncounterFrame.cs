using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// D-379: the stable frame of one encounter. It is resolved once from the per-kind packet's selected cell when the
/// encounter opens, then read by every continuation beat. World beats and ordinary acts cannot change it; an explicit
/// route beat (S2) may.
/// <para>
/// Persistence is canonical (design §2A.4/§2B.5): the frame is the sibling <c>encounter-frame</c> fact (never an
/// extension of <c>scene-open</c>); every argument is a string or a decimal (<c>FactArgs</c> rejects booleans, so they
/// persist as numeric 0/1); every field has its own argument; writer and reader use exactly the same names; and
/// readers take the LATEST frame fact for the open encounter. A malformed or missing frame argument is
/// <c>DRAMA-CFG-003</c> naming the fact id and the argument — no default is ever substituted.
/// </para>
/// </summary>
public sealed record EncounterFrame(
    int EncounterNumber,
    int SceneNumber,
    ActSituationKind SituationKind,
    DurationIntentKind DurationIntent,
    string PolicyId,
    int ActBudget,
    bool FinishAllowed,
    string BudgetReason,
    StartRungMode StartRungMode,
    EncounterLocationPolicy LocationPolicy,
    bool RouteRequired,
    bool MayRouteToPrivate,
    decimal PrivacyFloor,
    string OpenSceneLocationId,
    string CurrentLocationId,
    string? RouteDestinationId,
    int? RouteCompletedAtStep)
{
    public const string FactType = "encounter-frame";

    /// <summary>
    /// D-379 S2: the successor frame a committed route beat appends. Every policy field is copied exactly from the
    /// frame it succeeds — no second policy resolution — and only the three route fields move: the destination is the
    /// place the route's own beat committed in, the current place follows it, and the completion step marks the route
    /// done so the open encounter never routes a second time. The encounter and scene numbers stay this scene's.
    /// </summary>
    public EncounterFrame Routed(string routeDestinationId, int routeCompletedAtStep)
        => this with
        {
            RouteDestinationId = routeDestinationId,
            CurrentLocationId = routeDestinationId,
            RouteCompletedAtStep = routeCompletedAtStep,
        };

    /// <summary>The canonical argument names. <see cref="ToFact"/> and <see cref="FromFact"/> share them by construction.</summary>
    public static class Args
    {
        public const string Encounter = "encounter";
        public const string Scene = "scene";
        public const string PolicyId = "policyId";
        public const string Situation = "situation";
        public const string DurationIntent = "durationIntent";
        public const string ActBudget = "actBudget";
        public const string FinishAllowed = "finishAllowed";
        public const string BudgetReason = "budgetReason";
        public const string StartRungMode = "startRungMode";
        public const string LocationPolicy = "locationPolicy";
        public const string RouteRequired = "routeRequired";
        public const string MayRouteToPrivate = "mayRouteToPrivate";
        public const string PrivacyFloor = "privacyFloor";
        public const string OpenSceneLocationId = "openSceneLocationId";
        public const string CurrentLocationId = "currentLocationId";
        public const string RouteDestinationId = "routeDestinationId";
        public const string RouteCompletedAtStep = "routeCompletedAtStep";
    }

    public static Fact ToFact(
        string factId,
        EncounterFrame frame,
        decimal sceneNumber,
        string provenance,
        int clockMinute,
        int stepIndex)
    {
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
            [Args.Encounter] = (decimal)frame.EncounterNumber,
            [Args.Scene] = sceneNumber,
            [Args.Situation] = frame.SituationKind.ToString(),
            [Args.DurationIntent] = frame.DurationIntent.ToString(),
            [Args.PolicyId] = frame.PolicyId,
            [Args.ActBudget] = (decimal)frame.ActBudget,
            [Args.FinishAllowed] = frame.FinishAllowed ? 1m : 0m,
            [Args.BudgetReason] = frame.BudgetReason,
            [Args.StartRungMode] = frame.StartRungMode.ToString(),
            [Args.LocationPolicy] = frame.LocationPolicy.ToString(),
            [Args.RouteRequired] = frame.RouteRequired ? 1m : 0m,
            [Args.MayRouteToPrivate] = frame.MayRouteToPrivate ? 1m : 0m,
            [Args.PrivacyFloor] = frame.PrivacyFloor,
            [Args.OpenSceneLocationId] = frame.OpenSceneLocationId,
            [Args.CurrentLocationId] = frame.CurrentLocationId,
        };
        if (frame.RouteDestinationId is { } destination)
        {
            args[Args.RouteDestinationId] = destination;
        }
        if (frame.RouteCompletedAtStep is { } completed)
        {
            args[Args.RouteCompletedAtStep] = (decimal)completed;
        }

        return new Fact(
            factId,
            FactType,
            args,
            provenance,
            FactChannels.Private,
            true,
            clockMinute,
            stepIndex,
            false,
            null,
            null);
    }

    public static EncounterFrame? FromFact(Fact fact)
    {
        if (fact is null || !string.Equals(fact.FactTypeId, FactType, StringComparison.Ordinal))
        {
            return null;
        }

        string Text(string key) => fact.Args.TryGetValue(key, out var raw) && raw is string value && value.Length > 0
            ? value
            : throw Missing(fact.FactId, key);
        int Number(string key) => fact.Args.TryGetValue(key, out var raw) && raw is decimal value
            ? (int)value
            : throw Missing(fact.FactId, key);
        bool Flag(string key) => Number(key) == 1m;
        string? OptionalText(string key) => fact.Args.TryGetValue(key, out var raw) && raw is string value && value.Length > 0
            ? value
            : null;
        int? OptionalNumber(string key) => fact.Args.TryGetValue(key, out var raw) && raw is decimal value
            ? (int)value
            : null;

        return new EncounterFrame(
            Number(Args.Encounter),
            Number(Args.Scene),
            Parse<ActSituationKind>(Text(Args.Situation), fact, Args.Situation),
            Parse<DurationIntentKind>(Text(Args.DurationIntent), fact, Args.DurationIntent),
            Text(Args.PolicyId),
            Number(Args.ActBudget),
            Flag(Args.FinishAllowed),
            Text(Args.BudgetReason),
            Parse<StartRungMode>(Text(Args.StartRungMode), fact, Args.StartRungMode),
            Parse<EncounterLocationPolicy>(Text(Args.LocationPolicy), fact, Args.LocationPolicy),
            Flag(Args.RouteRequired),
            Flag(Args.MayRouteToPrivate),
            fact.Args.TryGetValue(Args.PrivacyFloor, out var floor) && floor is decimal floorValue
                ? floorValue
                : throw Missing(fact.FactId, Args.PrivacyFloor),
            Text(Args.OpenSceneLocationId),
            Text(Args.CurrentLocationId),
            OptionalText(Args.RouteDestinationId),
            OptionalNumber(Args.RouteCompletedAtStep));
    }

    /// <summary>
    /// The LATEST frame fact for the open scene, read backwards through the journal (design §2B.5). Null when no frame
    /// fact carries that scene — the caller decides what a missing frame means; this reader never invents one.
    /// </summary>
    public static EncounterFrame? LatestFor(IReadOnlyList<Fact> facts, int sceneNumber)
    {
        ArgumentNullException.ThrowIfNull(facts);

        for (var index = facts.Count - 1; index >= 0; index--)
        {
            var fact = facts[index];
            if (!string.Equals(fact.FactTypeId, FactType, StringComparison.Ordinal))
            {
                continue;
            }

            if (!fact.Args.TryGetValue(Args.Scene, out var scene) || scene is not decimal sceneValue
                || (int)sceneValue != sceneNumber)
            {
                continue;
            }

            return FromFact(fact);
        }

        return null;
    }

    private static T Parse<T>(string text, Fact fact, string key) where T : struct, Enum
        => Enum.TryParse<T>(text, ignoreCase: true, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Fact='{FactType}' id='{fact.FactId}' arg '{key}': '{text}' is not a {typeof(T).Name}. "
                + "Encounter frames are required; no default is substituted.");

    private static DramaConfigurationException Missing(string factId, string key)
        => new(
            "DRAMA-CFG-003",
            $"Fact='{FactType}' id='{factId}' has no '{key}' value. Encounter frames are required; no default is "
            + "substituted.");
}
