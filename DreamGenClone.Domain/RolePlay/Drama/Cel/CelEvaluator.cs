using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Cel;

/// <summary>B-170 DATA-MODEL 5.4: a fact pattern <c>fact('factType', {arg: value, ...})</c> used by exists/count/since.</summary>
public sealed record FactPattern(string FactTypeId, SortedDictionary<string, object> Args);

/// <summary>
/// The read port the evaluator and effects executor run against. It exposes story time, dimension/state reads, fact
/// queries, presence/location, and marriage — enough for every CEL function — without coupling Domain code to a
/// concrete state or storage implementation. Implementations are pure adapters over the committed state.
/// </summary>
public interface ICelState
{
    int ClockMinute { get; }

    /// <summary>
    /// The last committed step index. <c>beats_since</c> reads it (2026-11-21): a beat is one committed step, so the
    /// refractory is expressed in beats without reading the clock.
    /// </summary>
    int StepIndex { get; }

    decimal AgentDimension(string agentId, string dimension);

    decimal DyadDimension(string a, string b, string dimension);

    /// <summary>
    /// MULTIPLE OTHER MEN (2026-11-23): a NON-THROWING dyad read for the selector's binding preference. A fixture or a
    /// half-built state may not carry the dyad yet, and "the pair has no seeded reading" is a legitimate 0 in a
    /// preference score (it must not abort the beat). The throwing <see cref="DyadDimension"/> stays the CEL path, where a
    /// missing value is a configuration error.
    /// </summary>
    bool TryDyadDimension(string a, string b, string dimension, out decimal value);

    /// <summary>Couple item reads. <paramref name="item"/> is <c>type</c> (returns string), or a number item
    /// (<c>frequency</c>, <c>variety</c>, <c>initiativeBalance</c>, <c>satisfaction</c>; the latter uses <paramref name="partner"/>).</summary>
    object CoupleItem(string a, string b, string item, string? partner);

    /// <summary>Reason track reads. <paramref name="member"/> is <c>progress</c> (decimal) or <c>active</c> (bool).</summary>
    object ReasonValue(string agentId, string reasonId, string member);

    /// <summary>Belief head reads. <paramref name="member"/> is <c>confidence</c>/<c>level</c> (decimal) or <c>value</c> (bool).</summary>
    object BeliefValue(string holderId, string propositionKey, string member);

    decimal LocationPrivacy(string agentId);

    /// <summary>D-475: whether the agent's current location is water (hot tub/pool/bath); used to keep clothed acts out of the water.</summary>
    bool LocationWater(string agentId);

    decimal SessionNumber(string name);

    decimal RecentTension();

    bool HasRecentTag(string tag);

    bool ArcMilestoneAchieved(string binding, string milestoneId);

    IReadOnlyList<Fact> QueryFacts(FactPattern pattern);

    /// <summary>
    /// Every committed fact, in journal (append) order. Concealment and presence derivations read the fact list directly:
    /// a sighting or a cover is a fact, so replay yields the same answer from the same journal.
    /// </summary>
    IReadOnlyList<Fact> AllFacts();

    bool IsPresent(string agentId);

    /// <summary>
    /// Whether the state knows the agent at all, whether or not it currently has a location. An unknown id is a
    /// configuration error the CEL functions raise; an agent that exists but is off stage (no location) is a legitimate
    /// state, and <c>together</c> answers false for it.
    /// </summary>
    bool HasAgent(string agentId);

    string? LocationOf(string agentId);

    IReadOnlyList<string> PresentAt(string locationId);

    string? SpouseOf(string agentId);

    bool HasCouple(string a, string b);
}

/// <summary>
/// B-170 DATA-MODEL 5.4: evaluates a parsed CEL expression to a runtime value (<c>decimal</c>, <c>bool</c>,
/// <c>string</c>, a list, an object, or a <see cref="FactPattern"/>). Numbers stay <c>decimal</c> throughout. Division
/// by zero and <c>spouse()</c> of an unmarried agent throw <see cref="DramaConfigurationException"/> with DRAMA-CEL-003.
/// Pure over <see cref="ICelState"/> and the supplied bindings (no I/O, no clock, no randomness).
/// </summary>
public static class CelEvaluator
{
    public static object Evaluate(CelExpression expression, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(bindings);
        return EvaluateCore(expression, state, bindings);
    }

    private static object EvaluateCore(CelExpression expression, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        switch (expression)
        {
            case CelNumber number:
                return number.Value;

            case CelString text:
                return text.Value;

            case CelBool boolean:
                return boolean.Value;

            case CelIdentifier identifier:
                return ResolveBinding(identifier.Name, bindings);

            case CelList list:
                return EvaluateList(list, state, bindings);

            case CelObject obj:
                return EvaluateObject(obj, state, bindings);

            case CelUnary unary:
                return EvaluateUnary(unary, state, bindings);

            case CelBinary binary:
                return EvaluateBinary(binary, state, bindings);

            case CelConditional conditional:
                return EvaluateConditional(conditional, state, bindings);

            case CelCall call:
                return EvaluateCall(call, state, bindings);

            case CelMember member:
                return EvaluatePath(RequirePath(member), state, bindings);

            default:
                throw RuntimeError("unsupported expression node.");
        }
    }

    private static object EvaluateList(CelList list, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        var result = new List<object>(list.Items.Count);
        foreach (var item in list.Items)
        {
            result.Add(EvaluateCore(item, state, bindings));
        }

        return result;
    }

    private static object EvaluateObject(CelObject obj, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        var result = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var field in obj.Fields)
        {
            result.Add(field.Name, EvaluateCore(field.Value, state, bindings));
        }

        return result;
    }

    private static object EvaluateUnary(CelUnary unary, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        switch (unary.Operator)
        {
            case "not":
                return !AsBool(EvaluateCore(unary.Operand, state, bindings), "operator 'not'");

            case "-":
                return -AsDecimal(EvaluateCore(unary.Operand, state, bindings), "unary '-'");

            default:
                throw RuntimeError($"unknown unary operator '{unary.Operator}'.");
        }
    }

    private static object EvaluateBinary(CelBinary binary, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        switch (binary.Operator)
        {
            case "and":
            {
                var left = AsBool(EvaluateCore(binary.Left, state, bindings), "operator 'and'");
                if (!left)
                {
                    return false;
                }

                return AsBool(EvaluateCore(binary.Right, state, bindings), "operator 'and'");
            }

            case "or":
            {
                var left = AsBool(EvaluateCore(binary.Left, state, bindings), "operator 'or'");
                if (left)
                {
                    return true;
                }

                return AsBool(EvaluateCore(binary.Right, state, bindings), "operator 'or'");
            }

            case "==":
                return ValuesEqual(EvaluateCore(binary.Left, state, bindings), EvaluateCore(binary.Right, state, bindings));

            case "!=":
                return !ValuesEqual(EvaluateCore(binary.Left, state, bindings), EvaluateCore(binary.Right, state, bindings));

            case "in":
                return EvaluateIn(EvaluateCore(binary.Left, state, bindings), EvaluateCore(binary.Right, state, bindings));

            case "<" or "<=" or ">" or ">=":
            {
                var left = AsDecimal(EvaluateCore(binary.Left, state, bindings), $"operator '{binary.Operator}'");
                var right = AsDecimal(EvaluateCore(binary.Right, state, bindings), $"operator '{binary.Operator}'");
                return binary.Operator switch
                {
                    "<" => left < right,
                    "<=" => left <= right,
                    ">" => left > right,
                    ">=" => left >= right,
                    _ => throw RuntimeError($"unknown comparison '{binary.Operator}'."),
                };
            }

            case "+" or "-" or "*" or "/":
            {
                var left = AsDecimal(EvaluateCore(binary.Left, state, bindings), $"operator '{binary.Operator}'");
                var right = AsDecimal(EvaluateCore(binary.Right, state, bindings), $"operator '{binary.Operator}'");
                switch (binary.Operator)
                {
                    case "+":
                        return left + right;
                    case "-":
                        return left - right;
                    case "*":
                        return left * right;
                    case "/":
                        if (right == 0m)
                        {
                            throw RuntimeError("division by zero.");
                        }

                        return left / right;
                    default:
                        throw RuntimeError($"unknown arithmetic '{binary.Operator}'.");
                }
            }

            default:
                throw RuntimeError($"unknown binary operator '{binary.Operator}'.");
        }
    }

    private static object EvaluateConditional(CelConditional conditional, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        var condition = AsBool(EvaluateCore(conditional.Condition, state, bindings), "conditional condition");
        return condition
            ? EvaluateCore(conditional.WhenTrue, state, bindings)
            : EvaluateCore(conditional.WhenFalse, state, bindings);
    }

    private static object EvaluateCall(CelCall call, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        switch (call.Target)
        {
            case CelIdentifier id:
                return EvaluateFunction(id.Name, call.Arguments, state, bindings);

            case CelMember:
                return EvaluatePath(RequirePath(call), state, bindings);

            default:
                throw RuntimeError("call target is not a function or path.");
        }
    }

    private static object EvaluateFunction(string name, IReadOnlyList<CelArgument> arguments, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        switch (name)
        {
            case "min":
                return CelFunctions.Min(ArgumentsAsDecimal(arguments, state, bindings, name));

            case "max":
                return CelFunctions.Max(ArgumentsAsDecimal(arguments, state, bindings, name));

            case "clamp":
            {
                var values = ArgumentsAsDecimal(arguments, state, bindings, name);
                if (values.Count != 3)
                {
                    throw RuntimeError("clamp requires 3 arguments.");
                }

                return CelFunctions.Clamp(values[0], values[1], values[2]);
            }

            case "abs":
            {
                var values = ArgumentsAsDecimal(arguments, state, bindings, name);
                if (values.Count != 1)
                {
                    throw RuntimeError("abs requires 1 argument.");
                }

                return CelFunctions.Abs(values[0]);
            }

            case "exists":
                return CelFunctions.Exists(state, AsPattern(EvalArg(arguments, 0, name, state, bindings)));

            case "count":
                return CelFunctions.Count(state, AsPattern(EvalArg(arguments, 0, name, state, bindings)));

            case "since":
            {
                var pattern = AsPattern(EvalArg(arguments, 0, name, state, bindings));
                var none = NamedArg(arguments, "none", state, bindings);
                if (none is null)
                {
                    throw RuntimeError("since(...) requires a named 'none:' argument.");
                }

                return CelFunctions.Since(state, pattern, AsDecimal(none, "since.none"));
            }

            case "beats_since":
            {
                var pattern = AsPattern(EvalArg(arguments, 0, name, state, bindings));
                var none = NamedArg(arguments, "none", state, bindings);
                if (none is null)
                {
                    throw RuntimeError("beats_since(...) requires a named 'none:' argument.");
                }

                return CelFunctions.BeatsSince(state, pattern, AsDecimal(none, "beats_since.none"));
            }

            // D-349 (2026-12-13, session ce96016a steps 11-17): a PLACE predicate that ignores perception. `together` now
            // requires mutual perception (D-340), so a concealed husband co-located with the wife reads as NOT together -
            // and the follow's `not together(husband, wife)` gate stayed true after he had caught up, firing the follow
            // every beat (11-17). The follow's gate is about the place, not about being seen.
            case "colocated":
                return CelFunctions.CoLocated(
                    state,
                    AsString(EvalArg(arguments, 0, name, state, bindings), name),
                    AsString(EvalArg(arguments, 1, name, state, bindings), name));

            case "together":
                return CelFunctions.Together(
                    state,
                    AsString(EvalArg(arguments, 0, name, state, bindings), name),
                    AsString(EvalArg(arguments, 1, name, state, bindings), name));

            case "alone":
                return CelFunctions.Alone(
                    state,
                    AsString(EvalArg(arguments, 0, name, state, bindings), name),
                    AsString(EvalArg(arguments, 1, name, state, bindings), name));

            case "visible_alone":
                return CelFunctions.VisibleAlone(
                    state,
                    AsString(EvalArg(arguments, 0, name, state, bindings), name),
                    AsString(EvalArg(arguments, 1, name, state, bindings), name));

            case "no_visible_outsiders":
                if (arguments.Count != 2)
                {
                    throw RuntimeError("no_visible_outsiders requires 2 arguments.");
                }

                return CelFunctions.NoVisibleOutsiders(
                    state,
                    AsString(EvalArg(arguments, 0, name, state, bindings), name),
                    AsString(EvalArg(arguments, 1, name, state, bindings), name));

            case "encounter_participants_count":
                if (arguments.Count != 1)
                {
                    throw RuntimeError("encounter_participants_count requires 1 argument.");
                }

                return CelFunctions.EncounterParticipantsCount(
                    state,
                    AsString(EvalArg(arguments, 0, name, state, bindings), name));

            case "in_encounter":
                if (arguments.Count != 1)
                {
                    throw RuntimeError("in_encounter requires 1 argument.");
                }

                return CelFunctions.InEncounter(
                    state,
                    AsString(EvalArg(arguments, 0, name, state, bindings), name));

            case "participant_finished":
                if (arguments.Count != 1)
                {
                    throw RuntimeError("participant_finished requires 1 argument.");
                }

                return CelFunctions.ParticipantFinished(
                    state,
                    AsString(EvalArg(arguments, 0, name, state, bindings), name));

            case "display_safe_audience":
                return CelFunctions.DisplaySafeAudience(
                    state,
                    AsString(EvalArg(arguments, 0, name, state, bindings), name),
                    AsString(EvalArg(arguments, 1, name, state, bindings), name));

            case "unobservable":
                return CelFunctions.Unobservable(
                    state,
                    AsString(EvalArg(arguments, 0, name, state, bindings), name),
                    AsString(EvalArg(arguments, 1, name, state, bindings), name));

            case "finish_unobservable":
                return CelFunctions.FinishUnobservable(
                    state,
                    AsString(EvalArg(arguments, 0, name, state, bindings), name),
                    AsString(EvalArg(arguments, 1, name, state, bindings), name));

            case "sees":
                return CelFunctions.Sees(
                    state,
                    AsString(EvalArg(arguments, 0, name, state, bindings), name),
                    AsString(EvalArg(arguments, 1, name, state, bindings), name));

            case "hidden":
                return CelFunctions.Hidden(
                    state,
                    AsString(EvalArg(arguments, 0, name, state, bindings), name));

            case "present":
                return CelFunctions.Present(state, AsString(EvalArg(arguments, 0, name, state, bindings), name));

            case "camera_here":
                return CelFunctions.CameraHere(state, AsString(EvalArg(arguments, 0, name, state, bindings), name));

            case "spouse":
                return CelFunctions.Spouse(state, AsString(EvalArg(arguments, 0, name, state, bindings), name));

            case "married":
                return CelFunctions.Married(state, AsString(EvalArg(arguments, 0, name, state, bindings), name));

            case "overlap":
                return CelFunctions.Overlap(
                    AsList(EvalArg(arguments, 0, name, state, bindings), name),
                    AsList(EvalArg(arguments, 1, name, state, bindings), name));

            case "has":
                return CelFunctions.Has(
                    AsList(EvalArg(arguments, 0, name, state, bindings), name),
                    AsString(EvalArg(arguments, 1, name, state, bindings), name));

            case "fact":
            {
                var factTypeId = AsString(EvalArg(arguments, 0, name, state, bindings), name);
                var argsValue = EvalArg(arguments, 1, name, state, bindings);
                if (argsValue is not SortedDictionary<string, object> args)
                {
                    throw RuntimeError("fact(...) pattern arguments must be an object literal.");
                }

                return new FactPattern(factTypeId, args);
            }

            default:
                throw RuntimeError($"unknown function '{name}'.");
        }
    }

    private static object EvaluatePath(CelPaths.Resolved path, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        switch (path.Root)
        {
            case "agent":
                return state.AgentDimension(
                    AsString(EvalRootArg(path, 0, state, bindings), "agent"),
                    path.DottedPath);

            case "dyad":
                return state.DyadDimension(
                    AsString(EvalRootArg(path, 0, state, bindings), "dyad"),
                    AsString(EvalRootArg(path, 1, state, bindings), "dyad"),
                    path.DottedPath);

            case "couple":
                return EvaluateCouple(path, state, bindings);

            case "reason":
                return state.ReasonValue(
                    AsString(EvalRootArg(path, 0, state, bindings), "reason"),
                    AsString(EvalRootArg(path, 1, state, bindings), "reason"),
                    LastMemberName(path));

            case "belief":
                return EvaluateBelief(path, state, bindings);

            case "location":
            {
                var locationAgent = AsString(EvalRootArg(path, 0, state, bindings), "location");
                return string.Equals(LastMemberName(path), "water", StringComparison.Ordinal)
                    ? state.LocationWater(locationAgent)
                    : state.LocationPrivacy(locationAgent);
            }

            case "world":
                return EvaluateWorld(path, state);

            case "session":
                return state.SessionNumber(path.DottedPath);

            case "recent":
                return EvaluateRecent(path, state, bindings);

            case "arc":
                return state.ArcMilestoneAchieved(
                    AsString(EvalRootArg(path, 0, state, bindings), "arc"),
                    AsString(EvalMemberArg(path, "milestone", 0, state, bindings), "arc.milestone"));

            default:
                throw RuntimeError($"unknown path root '{path.Root}'.");
        }
    }

    private static object EvaluateCouple(CelPaths.Resolved path, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        var a = AsString(EvalRootArg(path, 0, state, bindings), "couple");
        var b = AsString(EvalRootArg(path, 1, state, bindings), "couple");

        var last = path.Members[^1];
        var partner = last.CallArgs is not null && last.CallArgs.Count > 0
            ? AsString(EvaluateCore(last.CallArgs[0].Value, state, bindings), "couple item")
            : null;

        return state.CoupleItem(a, b, last.Name, partner);
    }

    private static object EvaluateBelief(CelPaths.Resolved path, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        var holderId = AsString(EvalRootArg(path, 0, state, bindings), "belief");
        var factTypeId = AsString(EvalRootArg(path, 1, state, bindings), "belief");
        var argsValue = EvalRootArg(path, 2, state, bindings);
        if (argsValue is not SortedDictionary<string, object> args)
        {
            throw RuntimeError("belief(...) arguments must be an object literal.");
        }

        var propositionKey = CelFunctions.PropositionKey(factTypeId, args);
        return state.BeliefValue(holderId, propositionKey, LastMemberName(path));
    }

    private static object EvaluateWorld(CelPaths.Resolved path, ICelState state)
    {
        return path.DottedPath switch
        {
            "clock.minute" => (decimal)state.ClockMinute,
            "clock.hour" => (decimal)(state.ClockMinute / 60),
            "clock.day" => (decimal)(state.ClockMinute / 1440),
            // FINISH-SYSTEM-DESIGN B.1.1 (decision 10): the scene identity is derived, not stored. A scene's number IS how
            // many scenes have opened, so the fact store is the accumulator and there is no counter to reset, no
            // DramaState field and no replay question. Per-scene counting is count(fact('finish', {scene: n})).
            "scene.number" => CelFunctions.Count(
                state,
                new FactPattern("scene-open", new SortedDictionary<string, object>(StringComparer.Ordinal))),
            _ => throw RuntimeError($"unknown world path '{path.DottedPath}'."),
        };
    }

    private static object EvaluateRecent(CelPaths.Resolved path, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        if (path.DottedPath == "tension")
        {
            return state.RecentTension();
        }

        if (path.DottedPath == "tag")
        {
            var last = path.Members[^1];
            if (last.CallArgs is null || last.CallArgs.Count == 0)
            {
                throw RuntimeError("recent.tag requires a tag argument.");
            }

            return state.HasRecentTag(AsString(EvaluateCore(last.CallArgs[0].Value, state, bindings), "recent.tag"));
        }

        throw RuntimeError($"unknown recent path '{path.DottedPath}'.");
    }

    private static object EvalRootArg(CelPaths.Resolved path, int index, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        if (path.RootArgs is null || index >= path.RootArgs.Count)
        {
            throw RuntimeError($"{path.Root} requires argument {index}.");
        }

        return EvaluateCore(path.RootArgs[index].Value, state, bindings);
    }

    private static object EvalMemberArg(CelPaths.Resolved path, string memberName, int index, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        foreach (var segment in path.Members)
        {
            if (segment.Name == memberName)
            {
                if (segment.CallArgs is null || index >= segment.CallArgs.Count)
                {
                    throw RuntimeError($"{memberName} requires argument {index}.");
                }

                return EvaluateCore(segment.CallArgs[index].Value, state, bindings);
            }
        }

        throw RuntimeError($"member '{memberName}' not found in path.");
    }

    private static string LastMemberName(CelPaths.Resolved path)
        => path.Members[^1].Name;

    private static CelPaths.Resolved RequirePath(CelExpression expression)
    {
        var path = CelPaths.Flatten(expression);
        if (path is null)
        {
            throw RuntimeError("expression is not a state path.");
        }

        return path;
    }

    private static object EvalArg(IReadOnlyList<CelArgument> arguments, int index, string name, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        if (index >= arguments.Count)
        {
            throw RuntimeError($"{name} requires argument {index}.");
        }

        return EvaluateCore(arguments[index].Value, state, bindings);
    }

    private static object? NamedArg(IReadOnlyList<CelArgument> arguments, string name, ICelState state, IReadOnlyDictionary<string, object> bindings)
    {
        foreach (var argument in arguments)
        {
            if (argument.Name == name)
            {
                return EvaluateCore(argument.Value, state, bindings);
            }
        }

        return null;
    }

    private static List<decimal> ArgumentsAsDecimal(IReadOnlyList<CelArgument> arguments, ICelState state, IReadOnlyDictionary<string, object> bindings, string name)
    {
        var result = new List<decimal>(arguments.Count);
        foreach (var argument in arguments)
        {
            result.Add(AsDecimal(EvaluateCore(argument.Value, state, bindings), name));
        }

        return result;
    }

    private static object ResolveBinding(string name, IReadOnlyDictionary<string, object> bindings)
    {
        if (!bindings.TryGetValue(name, out var value))
        {
            throw RuntimeError($"unknown binding '{name}'.");
        }

        return value;
    }

    private static FactPattern AsPattern(object value)
    {
        if (value is FactPattern pattern)
        {
            return pattern;
        }

        throw RuntimeError("exists/count/since expects a fact('type', {...}) pattern.");
    }

    private static decimal AsDecimal(object value, string what)
    {
        if (value is decimal number)
        {
            return number;
        }

        throw RuntimeError($"{what} expects a Number, got {Describe(value)}.");
    }

    private static bool AsBool(object value, string what)
    {
        if (value is bool boolean)
        {
            return boolean;
        }

        throw RuntimeError($"{what} expects a Bool, got {Describe(value)}.");
    }

    private static string AsString(object value, string what)
    {
        if (value is string text)
        {
            return text;
        }

        throw RuntimeError($"{what} expects a String, got {Describe(value)}.");
    }

    private static IReadOnlyList<object> AsList(object value, string what)
    {
        if (value is IReadOnlyList<object> list)
        {
            return list;
        }

        throw RuntimeError($"{what} expects a list, got {Describe(value)}.");
    }

    private static bool EvaluateIn(object element, object container)
    {
        if (container is IReadOnlyList<object> list)
        {
            foreach (var item in list)
            {
                if (ValuesEqual(element, item))
                {
                    return true;
                }
            }

            return false;
        }

        if (container is string text && element is string search)
        {
            return text.Contains(search, StringComparison.Ordinal);
        }

        throw RuntimeError("'in' expects a list on the right-hand side.");
    }

    private static bool ValuesEqual(object left, object right)
    {
        switch (left)
        {
            case decimal d1 when right is decimal d2:
                return d1 == d2;
            case bool b1 when right is bool b2:
                return b1 == b2;
            case string s1 when right is string s2:
                return string.Equals(s1, s2, StringComparison.Ordinal);
            case IReadOnlyList<object> l1 when right is IReadOnlyList<object> l2:
                return ListEquals(l1, l2);
            case FactPattern p1 when right is FactPattern p2:
                return p1.Equals(p2);
            case IReadOnlyDictionary<string, object> m1 when right is IReadOnlyDictionary<string, object> m2:
                return DictionaryEquals(m1, m2);
            default:
                return Equals(left, right);
        }
    }

    private static bool ListEquals(IReadOnlyList<object> a, IReadOnlyList<object> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (!ValuesEqual(a[i], b[i]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool DictionaryEquals(IReadOnlyDictionary<string, object> a, IReadOnlyDictionary<string, object> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        foreach (var pair in a)
        {
            if (!b.TryGetValue(pair.Key, out var other) || !ValuesEqual(pair.Value, other))
            {
                return false;
            }
        }

        return true;
    }

    private static string Describe(object value) => value.GetType().Name;

    private static DramaConfigurationException RuntimeError(string message)
        => new("DRAMA-CEL-003", message);
}
