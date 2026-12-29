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
    int? RouteCompletedAtStep,
    EncounterId? EncounterId = null,
    int? MaterialChangeSeq = null,
    EncounterAxes? Axes = null,
    string? MaterialContext = null,
    EncounterFinishPolicy? FinishPolicy = null,
    bool? AllowPartialDepartureContinuation = null,
    EncounterDisposition? Disposition = null,
    string? CoverZoneId = null)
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
            CoverZoneId = string.Equals(CurrentLocationId, routeDestinationId, StringComparison.Ordinal)
                ? CoverZoneId
                : null,
        };

    /// <summary>The canonical argument names. <see cref="ToFact"/> and <see cref="FromFact"/> share them by construction.</summary>
    public static class Args
    {
        public const string Encounter = "encounter";
        public const string EncounterNumber = "encounterNumber";
        public const string Scene = "scene";
        public const string MaterialChangeSeq = "materialChangeSeq";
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
        public const string CoverZoneId = "coverZoneId";
    }

    public static Fact ToFact(
        string factId,
        EncounterFrame frame,
        decimal sceneNumber,
        string provenance,
        int clockMinute,
        int stepIndex)
    {
        ArgumentNullException.ThrowIfNull(frame);
        Validate(frame, factId);
        var args = new SortedDictionary<string, object>(StringComparer.Ordinal)
        {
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
        if (frame.EncounterId is { } encounterId)
        {
            if (frame.MaterialChangeSeq is not { } materialChangeSeq || materialChangeSeq < 0)
            {
                throw new DramaConfigurationException(
                    "DRAMA-CFG-003",
                    $"Encounter frame '{factId}' for '{encounterId.Value}' requires a non-negative "
                    + $"{Args.MaterialChangeSeq}.");
            }

            args[Args.Encounter] = encounterId.Value;
            args[Args.EncounterNumber] = (decimal)frame.EncounterNumber;
            args[Args.MaterialChangeSeq] = (decimal)materialChangeSeq;
        }
        else
        {
            args[Args.Encounter] = (decimal)frame.EncounterNumber;
        }
        if (frame.RouteDestinationId is { } destination)
        {
            args[Args.RouteDestinationId] = destination;
        }
        if (frame.RouteCompletedAtStep is { } completed)
        {
            args[Args.RouteCompletedAtStep] = (decimal)completed;
        }
        if (frame.CoverZoneId is { Length: > 0 } coverZoneId)
        {
            args[Args.CoverZoneId] = coverZoneId;
        }
        if (frame.Axes is { } axes)
        {
            args["disposition"] = frame.Disposition?.ToString()
                ?? throw Missing(factId, "disposition");
            args["setting"] = axes.Setting.ToString();
            args["exposure"] = axes.Exposure.ToString();
            args["husbandRole"] = axes.HusbandRole.ToString();
            args["time"] = axes.Time.ToString();
            args["origin"] = axes.Origin.ToString();
            args["otherManBand"] = axes.OtherManBand.ToString();
            args["materialContext"] = frame.MaterialContext
                ?? throw Missing(factId, "materialContext");
            args["finishPolicy"] = frame.FinishPolicy?.ToString()
                ?? throw Missing(factId, "finishPolicy");
            args["allowPartialDepartureContinuation"] = frame.AllowPartialDepartureContinuation is { } allowed
                ? allowed ? 1m : 0m : throw Missing(factId, "allowPartialDepartureContinuation");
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
        decimal Numeric(string key) => fact.Args.TryGetValue(key, out var raw) && raw is decimal value
            ? value
            : throw Missing(fact.FactId, key);
        int Number(string key)
        {
            var value = Numeric(key);
            if (decimal.Truncate(value) != value || value < int.MinValue || value > int.MaxValue)
                throw InvalidValue(fact.FactId, key, value.ToString(System.Globalization.CultureInfo.InvariantCulture), "an integer");
            return (int)value;
        }
        bool Flag(string key) => Numeric(key) switch
        {
            0m => false,
            1m => true,
            var value => throw InvalidValue(fact.FactId, key,
                value.ToString(System.Globalization.CultureInfo.InvariantCulture), "0 or 1"),
        };
        string? OptionalText(string key)
        {
            if (!fact.Args.ContainsKey(key))
                return null;
            return fact.Args[key] is string value && value.Length > 0
                ? value
                : throw Missing(fact.FactId, key);
        }
        int? OptionalNumber(string key)
        {
            if (!fact.Args.ContainsKey(key))
                return null;
            return Number(key);
        }
        EncounterId? encounterId = null;
        if (fact.Args.TryGetValue(Args.Encounter, out var rawEncounter))
        {
            encounterId = rawEncounter switch
            {
                string encounterText => EncounterId.Parse(encounterText),
                decimal => null,
                null => throw InvalidValue(fact.FactId, Args.Encounter,
                    "(null)", "a durable encounter id or legacy encounter number"),
                _ => throw InvalidValue(fact.FactId, Args.Encounter,
                    rawEncounter.ToString() ?? "(null)", "a durable encounter id or legacy encounter number"),
            };
        }
        var encounterNumber = encounterId is null
            ? Number(Args.Encounter)
            : Number(Args.EncounterNumber);
        int? materialChangeSeq = encounterId is null
            ? null
            : OptionalNumber(Args.MaterialChangeSeq)
                ?? throw Missing(fact.FactId, Args.MaterialChangeSeq);
        var axisFields = new[]
        {
            "disposition", "setting", "exposure", "husbandRole", "time", "origin", "otherManBand",
            "materialContext", "finishPolicy", "allowPartialDepartureContinuation",
        };
        var hasAxes = axisFields.Any(fact.Args.ContainsKey);
        var policyId = Text(Args.PolicyId);
        if (hasAxes && encounterId is null)
            throw InvalidValue(fact.FactId, Args.Encounter, "legacy", "a durable encounter id for policy axes");

        var frame = new EncounterFrame(
            encounterNumber,
            Number(Args.Scene),
            Parse<ActSituationKind>(Text(Args.Situation), fact, Args.Situation),
            Parse<DurationIntentKind>(Text(Args.DurationIntent), fact, Args.DurationIntent),
            policyId,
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
            OptionalNumber(Args.RouteCompletedAtStep),
            encounterId,
            materialChangeSeq,
            hasAxes ? new EncounterAxes(
                Parse<EncounterSetting>(Text("setting"), fact, "setting"),
                Parse<EncounterExposure>(Text("exposure"), fact, "exposure"),
                Parse<EncounterHusbandRole>(Text("husbandRole"), fact, "husbandRole"),
                Parse<EncounterTime>(Text("time"), fact, "time"),
                Parse<EncounterOrigin>(Text("origin"), fact, "origin"),
                Parse<EncounterOtherManBand>(Text("otherManBand"), fact, "otherManBand")) : null,
            hasAxes ? Text("materialContext") : null,
            hasAxes ? Parse<EncounterFinishPolicy>(Text("finishPolicy"), fact, "finishPolicy") : null,
            hasAxes ? Flag("allowPartialDepartureContinuation") : null,
            hasAxes ? Parse<EncounterDisposition>(Text("disposition"), fact, "disposition") : null,
            OptionalText(Args.CoverZoneId));
        Validate(frame, fact.FactId);
        return frame;
    }

    /// <summary>
    /// The latest revision for one durable encounter. Revision, step and append order break ties in that order; scene
    /// numbers are deliberately not used to select a frame.
    /// </summary>
    public static EncounterFrame? LatestFor(IReadOnlyList<Fact> facts, EncounterId encounterId)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(encounterId);

        EncounterFrame? latest = null;
        var latestStep = int.MinValue;
        for (var index = 0; index < facts.Count; index++)
        {
            var fact = facts[index];
            if (!string.Equals(fact.FactTypeId, FactType, StringComparison.Ordinal)
                || !fact.Args.TryGetValue(Args.Encounter, out var rawId)
                || rawId is not string id
                || !string.Equals(id, encounterId.Value, StringComparison.Ordinal))
            {
                continue;
            }

            var frame = FromFact(fact)!;
            if (frame.MaterialChangeSeq is not { } sequence)
            {
                throw Missing(fact.FactId, Args.MaterialChangeSeq);
            }

            if (latest is null
                || sequence > latest.MaterialChangeSeq
                || (sequence == latest.MaterialChangeSeq && fact.StepIndex >= latestStep))
            {
                latest = frame;
                latestStep = fact.StepIndex;
            }
        }

        return latest;
    }

    /// <summary>
    /// V1 compatibility reader only: selects a legacy frame that has no durable <see cref="EncounterId"/>. V2 callers
    /// must use <see cref="LatestFor(IReadOnlyList{Fact}, EncounterId)"/> so concurrent scenes with the same scene
    /// number cannot collide. Null when no legacy fact carries that scene.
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

            if (fact.Args.TryGetValue(Args.Encounter, out var encounter)
                && encounter is string)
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

    private static void Validate(EncounterFrame frame, string factId)
    {
        if (frame.Axes is not null && frame.EncounterId is null)
            throw InvalidValue(factId, Args.Encounter, "(absent)", "a durable encounter id for policy axes");
        if (frame.ActBudget < 0)
            throw InvalidValue(factId, Args.ActBudget, frame.ActBudget.ToString(), "a non-negative integer");
        if (frame.PrivacyFloor < 0m || frame.PrivacyFloor > 100m)
            throw InvalidValue(factId, Args.PrivacyFloor,
                frame.PrivacyFloor.ToString(System.Globalization.CultureInfo.InvariantCulture), "a value from 0 through 100");
        if ((frame.RouteDestinationId is null) != (frame.RouteCompletedAtStep is null))
            throw InvalidValue(factId, Args.RouteDestinationId, frame.RouteDestinationId ?? "(absent)",
                "a destination paired with routeCompletedAtStep");
        if (frame.RouteCompletedAtStep is < 0)
            throw InvalidValue(factId, Args.RouteCompletedAtStep, frame.RouteCompletedAtStep.Value.ToString(),
                "a non-negative integer");
        if (frame.Axes is null)
            return;
        if (frame.Disposition is null)
            throw Missing(factId, "disposition");
        if (frame.RouteRequired != (frame.LocationPolicy == EncounterLocationPolicy.RouteRequired))
            throw InvalidValue(factId, Args.RouteRequired, frame.RouteRequired.ToString(),
                "the value projected from locationPolicy");
        if (frame.MayRouteToPrivate != (frame.LocationPolicy != EncounterLocationPolicy.CurrentOnly))
            throw InvalidValue(factId, Args.MayRouteToPrivate, frame.MayRouteToPrivate.ToString(),
                "the value projected from locationPolicy");
        if (frame.Disposition == EncounterDisposition.RouteOrBlock
            && (frame.ActBudget != 0 || frame.FinishAllowed))
            throw InvalidValue(factId, "disposition", frame.Disposition.ToString(),
                "RouteOrBlock with actBudget 0 and finishAllowed false");
    }

    private static DramaConfigurationException InvalidValue(string factId, string key, string value, string expected)
        => new(
            "DRAMA-CFG-003",
            $"Fact='{FactType}' id='{factId}' arg '{key}': '{value}' must be {expected}. Encounter frames are required; "
            + "no default is substituted.");

    private static DramaConfigurationException Missing(string factId, string key)
        => new(
            "DRAMA-CFG-003",
            $"Fact='{FactType}' id='{factId}' has no '{key}' value. Encounter frames are required; no default is "
            + "substituted.");
}
