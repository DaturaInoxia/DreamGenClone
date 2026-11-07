using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Cel;

/// <summary>Resolves a path to its numeric contract (bounds, precision, overflow), or null when it is not a writable number.</summary>
public delegate NumericSpec? DimensionSpecResolver(string root, IReadOnlyList<string> members);

/// <summary>The step facts an effect list needs to produce exact deltas (ids are supplied by the caller, never generated here).</summary>
public sealed record EffectContext(int StepIndex, int ClockMinute, string Provenance, Func<string> NextFactId);

/// <summary>
/// B-170 DATA-MODEL 5.5: executes an effect list into an exact <see cref="StateDelta"/>. <c>set</c>/<c>add</c> round to
/// the registry precision and either clamp to bounds or reject overflow (DRAMA-CEL-003) per the resolved
/// <see cref="NumericSpec"/>. Deterministic and pure: it reads through <see cref="ICelState"/> and never mutates state.
/// </summary>
public static class CelEffects
{
    public static StateDelta Apply(
        IReadOnlyList<CelExpression> effects,
        ICelState state,
        IReadOnlyDictionary<string, object> bindings,
        EffectContext context,
        DimensionSpecResolver resolveSpec)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(resolveSpec);

        var dimensionUpdates = new List<DimensionUpdate>();
        var newFacts = new List<Fact>();
        var beliefUpdates = new List<BeliefUpdate>();
        var milestoneUpdates = new List<MilestoneUpdate>();
        var cooldownUpdates = new List<CooldownUpdate>();
        var moves = new List<MoveUpdate>();

        foreach (var effect in effects)
        {
            ApplyOne(effect, state, bindings, context, resolveSpec, dimensionUpdates, newFacts, beliefUpdates, milestoneUpdates, cooldownUpdates, moves);
        }

        return new StateDelta(dimensionUpdates, newFacts, beliefUpdates, milestoneUpdates, cooldownUpdates, moves);
    }

    private static void ApplyOne(
        CelExpression effect,
        ICelState state,
        IReadOnlyDictionary<string, object> bindings,
        EffectContext context,
        DimensionSpecResolver resolveSpec,
        List<DimensionUpdate> dimensionUpdates,
        List<Fact> newFacts,
        List<BeliefUpdate> beliefUpdates,
        List<MilestoneUpdate> milestoneUpdates,
        List<CooldownUpdate> cooldownUpdates,
        List<MoveUpdate> moves)
    {
        if (effect is not CelCall call || call.Target is not CelIdentifier id)
        {
            throw EffectError("an effect must be a function call.");
        }

        switch (id.Name)
        {
            case "set":
                ApplySetOrAdd(call.Arguments, add: false, state, bindings, resolveSpec, dimensionUpdates);
                break;

            case "add":
                ApplySetOrAdd(call.Arguments, add: true, state, bindings, resolveSpec, dimensionUpdates);
                break;

            case "believe":
                ApplyBelieve(call.Arguments, state, bindings, beliefUpdates);
                break;

            case "fact":
                ApplyFact(call.Arguments, state, bindings, context, newFacts);
                break;

            case "milestone":
                ApplyMilestone(call.Arguments, state, bindings, context, newFacts, milestoneUpdates);
                break;

            case "cooldown":
                ApplyCooldown(call.Arguments, state, bindings, context, cooldownUpdates);
                break;

            case "move":
                ApplyMove(call.Arguments, state, bindings, moves);
                break;

            default:
                throw EffectError($"unknown effect '{id.Name}'.");
        }
    }

    private static void ApplySetOrAdd(
        IReadOnlyList<CelArgument> arguments,
        bool add,
        ICelState state,
        IReadOnlyDictionary<string, object> bindings,
        DimensionSpecResolver resolveSpec,
        List<DimensionUpdate> dimensionUpdates)
    {
        var name = add ? "add" : "set";
        var path = CelPaths.Flatten(ArgValue(arguments, 0, name));
        if (path is null)
        {
            throw EffectError($"{name} requires a state path as its first argument.");
        }

        var target = ResolveTarget(path, state, bindings);
        var spec = resolveSpec(path.Root, path.MemberNames);
        if (spec is null)
        {
            throw EffectError($"path '{target.Path}' is not a writable numeric dimension.");
        }

        var incoming = CelEvaluator.Evaluate(ArgValue(arguments, 1, name), state, bindings);
        if (incoming is not decimal amount)
        {
            throw EffectError($"{name} requires a Number value.");
        }

        var raw = add ? target.Before + amount : amount;
        var after = RoundAndBound(raw, spec, target.Path);
        dimensionUpdates.Add(new DimensionUpdate(target.Path, target.Before, after));
    }

    private static void ApplyBelieve(
        IReadOnlyList<CelArgument> arguments,
        ICelState state,
        IReadOnlyDictionary<string, object> bindings,
        List<BeliefUpdate> beliefUpdates)
    {
        var holderId = AsString(EvalArg(arguments, 0, "believe", state, bindings), "believe");

        var patternValue = EvalArg(arguments, 1, "believe", state, bindings);
        if (patternValue is not FactPattern pattern)
        {
            throw EffectError("believe requires a fact('type', {...}) pattern as its second argument.");
        }

        var value = AsBool(RequireNamed(arguments, "value", state, bindings), "believe.value");
        var confidence = AsDecimal(RequireNamed(arguments, "confidence", state, bindings), "believe.confidence");
        var level = AsInt(RequireNamed(arguments, "level", state, bindings), "believe.level");
        var pretence = AsString(RequireNamed(arguments, "pretence", state, bindings), "believe.pretence");

        var propositionKey = CelFunctions.PropositionKey(pattern.FactTypeId, pattern.Args);
        beliefUpdates.Add(new BeliefUpdate(holderId, propositionKey, value, confidence, level, pretence));
    }

    private static void ApplyFact(
        IReadOnlyList<CelArgument> arguments,
        ICelState state,
        IReadOnlyDictionary<string, object> bindings,
        EffectContext context,
        List<Fact> newFacts)
    {
        var factTypeId = AsString(EvalArg(arguments, 0, "fact", state, bindings), "fact");
        var argsValue = EvalArg(arguments, 1, "fact", state, bindings);
        if (argsValue is not SortedDictionary<string, object> args)
        {
            throw EffectError("fact requires an object literal as its second argument.");
        }

        var channel = AsString(RequireNamed(arguments, "channel", state, bindings), "fact.channel");

        newFacts.Add(new Fact(
            context.NextFactId(),
            factTypeId,
            args,
            context.Provenance,
            channel,
            true,
            context.ClockMinute,
            context.StepIndex,
            false,
            null,
            null));
    }

    private static void ApplyMilestone(
        IReadOnlyList<CelArgument> arguments,
        ICelState state,
        IReadOnlyDictionary<string, object> bindings,
        EffectContext context,
        List<Fact> newFacts,
        List<MilestoneUpdate> milestoneUpdates)
    {
        var recognizerId = AsString(EvalArg(arguments, 0, "milestone", state, bindings), "milestone");
        var milestoneId = AsString(EvalArg(arguments, 1, "milestone", state, bindings), "milestone");
        var factId = context.NextFactId();

        milestoneUpdates.Add(new MilestoneUpdate(recognizerId, milestoneId, factId));
        newFacts.Add(new Fact(
            factId,
            "milestone",
            new SortedDictionary<string, object>(StringComparer.Ordinal),
            context.Provenance,
            "Public",
            true,
            context.ClockMinute,
            context.StepIndex,
            true,
            null,
            null));
    }

    private static void ApplyCooldown(
        IReadOnlyList<CelArgument> arguments,
        ICelState state,
        IReadOnlyDictionary<string, object> bindings,
        EffectContext context,
        List<CooldownUpdate> cooldownUpdates)
    {
        var key = AsString(EvalArg(arguments, 0, "cooldown", state, bindings), "cooldown");

        var minutes = NamedArg(arguments, "minutes", state, bindings);
        var steps = NamedArg(arguments, "steps", state, bindings);

        if (minutes is null && steps is null)
        {
            throw EffectError("cooldown requires a named 'minutes:' or 'steps:' argument.");
        }

        if (minutes is not null && steps is not null)
        {
            throw EffectError("cooldown requires exactly one of 'minutes:' or 'steps:'.");
        }

        int? untilMinute = null;
        int? untilStep = null;
        if (minutes is not null)
        {
            untilMinute = context.ClockMinute + AsInt(minutes, "cooldown.minutes");
        }
        else if (steps is not null)
        {
            untilStep = context.StepIndex + AsInt(steps, "cooldown.steps");
        }

        cooldownUpdates.Add(new CooldownUpdate(key, untilMinute, untilStep));
    }

    private static void ApplyMove(
        IReadOnlyList<CelArgument> arguments,
        ICelState state,
        IReadOnlyDictionary<string, object> bindings,
        List<MoveUpdate> moves)
    {
        var agentId = AsString(EvalArg(arguments, 0, "move", state, bindings), "move");
        var locationId = AsString(EvalArg(arguments, 1, "move", state, bindings), "move");
        moves.Add(new MoveUpdate(agentId, locationId));
    }

    private sealed record NumericTarget(string Path, decimal Before);

    private static NumericTarget ResolveTarget(CelPaths.Resolved path, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        switch (path.Root)
        {
            case "agent":
            {
                var agentId = AsString(EvalRootArg(path, 0, state, bindings), "agent");
                var dimension = path.DottedPath;
                return new NumericTarget($"agent.{agentId}.{dimension}", state.AgentDimension(agentId, dimension));
            }

            case "dyad":
            {
                var a = AsString(EvalRootArg(path, 0, state, bindings), "dyad");
                var b = AsString(EvalRootArg(path, 1, state, bindings), "dyad");
                return new NumericTarget($"dyad.{a}|{b}.{path.DottedPath}", state.DyadDimension(a, b, path.DottedPath));
            }

            case "couple":
            {
                var a = AsString(EvalRootArg(path, 0, state, bindings), "couple");
                var b = AsString(EvalRootArg(path, 1, state, bindings), "couple");
                var last = path.Members[^1];
                var partner = last.CallArgs is not null && last.CallArgs.Count > 0
                    ? AsString(CelEvaluator.Evaluate(last.CallArgs[0].Value, state, bindings), "couple item")
                    : null;

                var value = state.CoupleItem(a, b, last.Name, partner);
                if (value is not decimal number)
                {
                    throw EffectError($"couple item '{last.Name}' is not a writable number.");
                }

                var partnerSuffix = partner is null ? string.Empty : $".{partner}";
                return new NumericTarget($"couple.{a}|{b}.intimacy.{last.Name}{partnerSuffix}", number);
            }

            case "reason":
            {
                var agentId = AsString(EvalRootArg(path, 0, state, bindings), "reason");
                var reasonId = AsString(EvalRootArg(path, 1, state, bindings), "reason");
                var value = state.ReasonValue(agentId, reasonId, "progress");
                if (value is not decimal number)
                {
                    throw EffectError("reason.progress is not a writable number.");
                }

                return new NumericTarget($"reason.{agentId}|{reasonId}.progress", number);
            }

            case "location":
            {
                var agentId = AsString(EvalRootArg(path, 0, state, bindings), "location");
                return new NumericTarget($"location.{agentId}.privacy", state.LocationPrivacy(agentId));
            }

            default:
                throw EffectError($"path root '{path.Root}' is not writable.");
        }
    }

    private static decimal RoundAndBound(decimal raw, NumericSpec spec, string path)
    {
        var rounded = decimal.Round(raw, spec.Precision, MidpointRounding.AwayFromZero);
        if (rounded < spec.Min)
        {
            if (spec.Overflow == Overflow.Reject)
            {
                throw EffectError($"'{path}' overflowed its lower bound {spec.Min}.");
            }

            return spec.Min;
        }

        if (rounded > spec.Max)
        {
            if (spec.Overflow == Overflow.Reject)
            {
                throw EffectError($"'{path}' overflowed its upper bound {spec.Max}.");
            }

            return spec.Max;
        }

        return rounded;
    }

    private static CelExpression ArgValue(IReadOnlyList<CelArgument> arguments, int index, string name)
    {
        if (index >= arguments.Count)
        {
            throw EffectError($"{name} requires argument {index}.");
        }

        return arguments[index].Value;
    }

    private static object EvalArg(IReadOnlyList<CelArgument> arguments, int index, string name, ICelState state, IReadOnlyDictionary<string, object> bindings)
        => CelEvaluator.Evaluate(ArgValue(arguments, index, name), state, bindings);

    private static object EvalRootArg(CelPaths.Resolved path, int index, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        if (path.RootArgs is null || index >= path.RootArgs.Count)
        {
            throw EffectError($"{path.Root} requires argument {index}.");
        }

        return CelEvaluator.Evaluate(path.RootArgs[index].Value, state, bindings);
    }

    private static object? NamedArg(IReadOnlyList<CelArgument> arguments, string name, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        foreach (var argument in arguments)
        {
            if (argument.Name == name)
            {
                return CelEvaluator.Evaluate(argument.Value, state, bindings);
            }
        }

        return null;
    }

    private static object RequireNamed(IReadOnlyList<CelArgument> arguments, string name, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        var value = NamedArg(arguments, name, state, bindings);
        if (value is null)
        {
            throw EffectError($"'{name}' requires a named '{name}:' argument.");
        }

        return value;
    }

    private static string AsString(object value, string what)
    {
        if (value is string text)
        {
            return text;
        }

        throw EffectError($"{what} expects a String, got {value.GetType().Name}.");
    }

    private static decimal AsDecimal(object value, string what)
    {
        if (value is decimal number)
        {
            return number;
        }

        throw EffectError($"{what} expects a Number, got {value.GetType().Name}.");
    }

    private static bool AsBool(object value, string what)
    {
        if (value is bool boolean)
        {
            return boolean;
        }

        throw EffectError($"{what} expects a Bool, got {value.GetType().Name}.");
    }

    private static int AsInt(object value, string what)
    {
        if (value is decimal number)
        {
            return (int)number;
        }

        throw EffectError($"{what} expects a Number, got {value.GetType().Name}.");
    }

    private static DramaConfigurationException EffectError(string message)
        => new("DRAMA-CEL-003", message);
}
