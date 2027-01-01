using DreamGenClone.Domain.RolePlay.Drama.Catalog;

namespace DreamGenClone.Domain.RolePlay.Drama.Cel;

/// <summary>
/// B-170 DATA-MODEL 5.7: the CEL type checker. It walks a parsed expression, resolves every member chain through the
/// dimension registry, and enforces the static validator rules V-001 (unknown path/function), V-002 (type mismatch),
/// V-003 (recent.* / arc(...) outside their allowed context), V-009 (since without a named none:), and V-010 (write to
/// a read-only path). All violations throw <see cref="DramaConfigurationException"/> with code DRAMA-CEL-002 and a
/// message naming the rule. Pure and table-testable.
/// </summary>
public static class CelTypeChecker
{
    private static readonly HashSet<string> PathRoots = new(StringComparer.Ordinal)
    {
        "agent", "dyad", "couple", "reason", "belief", "location", "world", "session", "cast", "recent", "arc",
    };

    private static readonly HashSet<string> Functions = new(StringComparer.Ordinal)
    {
        "min", "max", "clamp", "abs", "exists", "count", "since", "beats_since",
        "together", "colocated", "alone", "visible_alone", "no_visible_outsiders",
        "encounter_participants_count", "in_encounter", "participant_finished",
        "display_safe_audience", "unobservable", "finish_unobservable", "sees", "present", "spouse", "married", "hidden",
        "camera_here",
        "overlap", "has",
        "set", "add", "believe", "fact", "milestone", "cooldown", "move", "move_to", "withdraw", "camera_plant",
    };

    /// <summary>Type-checks an expression, throwing <see cref="DramaConfigurationException"/> on any violation.</summary>
    public static void Check(CelExpression expression, CelContext context)
        => Infer(expression, context);

    /// <summary>Infers the <see cref="CelType"/> of an expression, throwing on any violation.</summary>
    public static CelType InferType(CelExpression expression, CelContext context)
        => Infer(expression, context);

    private static CelType Infer(CelExpression expression, CelContext context)
    {
        switch (expression)
        {
            case CelNumber:
                return CelType.Number;

            case CelString:
                return CelType.String;

            case CelBool:
                return CelType.Bool;

            case CelIdentifier identifier:
                // A bare identifier is a binding (role/arg name). Bindings are opaque values validated by the caller;
                // a context may type a binding (reason progress fact args) so a text arg compares to a string literal.
                if (context.BindingTypes is not null && !context.Bindings.Contains(identifier.Name))
                {
                    throw TypeError("V-002", $"unknown binding '{identifier.Name}'.");
                }

                return context.BindingTypes is not null
                    && context.BindingTypes.TryGetValue(identifier.Name, out var bindingType)
                        ? bindingType
                        : CelType.Object;

            case CelList list:
                foreach (var item in list.Items)
                {
                    Infer(item, context);
                }

                return CelType.List;

            case CelObject obj:
                foreach (var field in obj.Fields)
                {
                    Infer(field.Value, context);
                }

                return CelType.Object;

            case CelUnary unary:
                return InferUnary(unary, context);

            case CelBinary binary:
                return InferBinary(binary, context);

            case CelConditional conditional:
                return InferConditional(conditional, context);

            case CelCall call:
                return InferCall(call, context);

            case CelMember member:
                return ResolvePath(RequirePath(member, "member access"), context);

            default:
                throw TypeError("V-002", "unsupported expression node.");
        }
    }

    private static CelType InferUnary(CelUnary unary, CelContext context)
    {
        var operand = Infer(unary.Operand, context);
        switch (unary.Operator)
        {
            case "not":
                RequireBool(operand, "operator 'not'");
                return CelType.Bool;

            case "-":
                RequireNumber(operand, "unary '-'");
                return CelType.Number;

            default:
                throw TypeError("V-002", $"unknown unary operator '{unary.Operator}'.");
        }
    }

    private static CelType InferBinary(CelBinary binary, CelContext context)
    {
        var left = Infer(binary.Left, context);
        var right = Infer(binary.Right, context);

        switch (binary.Operator)
        {
            case "+" or "-" or "*" or "/":
                RequireNumber(left, $"operator '{binary.Operator}'");
                RequireNumber(right, $"operator '{binary.Operator}'");
                return CelType.Number;

            case "<" or "<=" or ">" or ">=":
                RequireNumber(left, $"operator '{binary.Operator}'");
                RequireNumber(right, $"operator '{binary.Operator}'");
                return CelType.Bool;

            case "and" or "or":
                RequireBool(left, $"operator '{binary.Operator}'");
                RequireBool(right, $"operator '{binary.Operator}'");
                return CelType.Bool;

            case "==" or "!=":
                RequireCompatible(left, right, binary.Operator);
                return CelType.Bool;

            case "in":
                return CelType.Bool;

            default:
                throw TypeError("V-002", $"unknown binary operator '{binary.Operator}'.");
        }
    }

    private static CelType InferConditional(CelConditional conditional, CelContext context)
    {
        RequireBool(Infer(conditional.Condition, context), "conditional condition");

        var whenTrue = Infer(conditional.WhenTrue, context);
        var whenFalse = Infer(conditional.WhenFalse, context);
        RequireCompatible(whenTrue, whenFalse, "conditional branches");
        return whenTrue;
    }

    private static CelType InferCall(CelCall call, CelContext context)
    {
        switch (call.Target)
        {
            case CelIdentifier id when PathRoots.Contains(id.Name):
                return ResolvePath(RequirePath(call, $"call '{id.Name}'"), context);

            case CelMember:
                return ResolvePath(RequirePath(call, "member call"), context);

            case CelIdentifier id when Functions.Contains(id.Name):
                return CheckFunction(id.Name, call.Arguments, context);

            case CelIdentifier id:
                throw UnknownFunction(id.Name);

            default:
                throw TypeError("V-002", "call target is not a path or function.");
        }
    }

    private static CelType CheckFunction(string name, IReadOnlyList<CelArgument> arguments, CelContext context)
    {
        switch (name)
        {
            case "min":
            case "max":
                RequireAllNumber(arguments, name, context);
                return CelType.Number;

            case "clamp":
                RequireAllNumber(arguments, name, context);
                return CelType.Number;

            case "abs":
                RequireNumber(Infer(ArgValue(arguments, 0, name), context), "abs");
                return CelType.Number;

            case "exists":
                Infer(ArgValue(arguments, 0, name), context);
                return CelType.Bool;

            case "count":
                Infer(ArgValue(arguments, 0, name), context);
                return CelType.Number;

            case "since":
                CheckSince(arguments, context);
                return CelType.Number;

            case "beats_since":
                CheckSince(arguments, context, "beats_since");
                return CelType.Number;

            case "together" or "colocated" or "alone" or "visible_alone" or "display_safe_audience" or "unobservable" or "finish_unobservable" or "sees":
                Infer(ArgValue(arguments, 0, name), context);
                Infer(ArgValue(arguments, 1, name), context);
                return CelType.Bool;

            case "no_visible_outsiders":
                RequireArity(arguments, 2, name);
                RequireAgent(ArgValue(arguments, 0, name), name, context);
                RequireAgent(ArgValue(arguments, 1, name), name, context);
                return CelType.Bool;

            case "encounter_participants_count":
                RequireArity(arguments, 1, name);
                RequireAgent(ArgValue(arguments, 0, name), name, context);
                return CelType.Number;

            case "in_encounter" or "participant_finished":
                RequireArity(arguments, 1, name);
                RequireAgent(ArgValue(arguments, 0, name), name, context);
                return CelType.Bool;

            case "present" or "married" or "hidden":
                Infer(ArgValue(arguments, 0, name), context);
                return CelType.Bool;

            case "camera_here":
                RequireArity(arguments, 1, name);
                Infer(ArgValue(arguments, 0, name), context);
                return CelType.Bool;

            case "spouse":
                Infer(ArgValue(arguments, 0, name), context);
                return CelType.Object;

            case "overlap":
                RequireList(Infer(ArgValue(arguments, 0, name), context), "overlap");
                RequireList(Infer(ArgValue(arguments, 1, name), context), "overlap");
                return CelType.Number;

            case "has":
                RequireList(Infer(ArgValue(arguments, 0, name), context), "has");
                Infer(ArgValue(arguments, 1, name), context);
                return CelType.Bool;

            case "set" or "add":
                CheckWrite(arguments, context, name);
                return CelType.Object;

            case "believe" or "fact" or "milestone" or "cooldown" or "move" or "move_to" or "withdraw" or "camera_plant":
                foreach (var argument in arguments)
                {
                    Infer(argument.Value, context);
                }

                return CelType.Object;

            default:
                throw UnknownFunction(name);
        }
    }

    private static void CheckSince(IReadOnlyList<CelArgument> arguments, CelContext context, string name = "since")
    {
        Infer(ArgValue(arguments, 0, name), context);
        foreach (var argument in arguments)
        {
            if (argument.Name == "none")
            {
                Infer(argument.Value, context);
                return;
            }
        }

        throw TypeError("V-009", $"{name}(...) requires a named 'none:' argument.");
    }

    private static void CheckWrite(IReadOnlyList<CelArgument> arguments, CelContext context, string name)
    {
        var path = RequirePath(ArgValue(arguments, 0, name), $"{name} path");

        // Resolves the path (V-001) and enforces V-003 on the root.
        ResolvePath(path, context);

        if (DimensionRegistry.IsReadOnlyRoot(path.Root))
        {
            throw TypeError("V-010", $"path '{path.Root}' is read-only and cannot be written by {name}.");
        }

        Infer(ArgValue(arguments, 1, name), context);
    }

    private static CelType ResolvePath(CelPaths.Resolved path, CelContext context)
    {
        // Infer the argument value types so nested expressions are checked.
        if (path.RootArgs is not null)
        {
            foreach (var argument in path.RootArgs)
            {
                Infer(argument.Value, context);
            }
        }

        foreach (var segment in path.Members)
        {
            if (segment.CallArgs is not null)
            {
                foreach (var argument in segment.CallArgs)
                {
                    Infer(argument.Value, context);
                }
            }
        }

        if (path.Root == "recent" && !AllowsRecent(context))
        {
            throw TypeError("V-003", "'recent.*' is only allowed inside storylet interest.");
        }

        if (path.Root == "arc" && !AllowsArc(context))
        {
            throw TypeError("V-003", "'arc(...)' is only allowed inside arc recognizers and closing storylets.");
        }

        if (path.Root == "cast" && context.Kind != CelContextKind.GenesisRule)
        {
            throw TypeError("V-003", "'cast.role(...)' is only allowed inside genesis contradiction and requirement rules.");
        }

        var type = DimensionRegistry.Resolve(path.Root, path.MemberNames);
        if (type is null)
        {
            throw UnknownPath(path);
        }

        return type.Value;
    }

    private static bool AllowsRecent(CelContext context)
        => context.Kind is CelContextKind.Storylet or CelContextKind.FactTypeEffects;

    private static bool AllowsArc(CelContext context)
        => context.Kind is CelContextKind.ArcRecognizer;

    private static CelPaths.Resolved RequirePath(CelExpression expression, string what)
    {
        var path = CelPaths.Flatten(expression);
        if (path is null)
        {
            throw TypeError("V-001", $"{what} is not a state path.");
        }

        return path;
    }

    private static CelArgument ArgAt(IReadOnlyList<CelArgument> arguments, int index, string name)
    {
        if (index >= arguments.Count)
        {
            throw TypeError("V-002", $"{name} requires argument {index}.");
        }

        return arguments[index];
    }

    private static CelExpression ArgValue(IReadOnlyList<CelArgument> arguments, int index, string name)
        => ArgAt(arguments, index, name).Value;

    private static void RequireAllNumber(IReadOnlyList<CelArgument> arguments, string name, CelContext context)
    {
        if (arguments.Count == 0)
        {
            throw TypeError("V-002", $"{name} requires at least one argument.");
        }

        foreach (var argument in arguments)
        {
            RequireNumber(Infer(argument.Value, context), name);
        }
    }

    private static void RequireNumber(CelType type, string what)
    {
        if (type != CelType.Number)
        {
            throw TypeError("V-002", $"{what} requires Number operands, found {type}.");
        }
    }

    private static void RequireBool(CelType type, string what)
    {
        if (type != CelType.Bool)
        {
            throw TypeError("V-002", $"{what} requires Bool operands, found {type}.");
        }
    }

    private static void RequireList(CelType type, string what)
    {
        if (type != CelType.List)
        {
            throw TypeError("V-002", $"{what} requires a list argument, found {type}.");
        }
    }

    private static void RequireArity(IReadOnlyList<CelArgument> arguments, int expected, string name)
    {
        if (arguments.Count != expected)
        {
            throw TypeError("V-002", $"{name} requires exactly {expected} argument(s), found {arguments.Count}.");
        }
    }

    private static void RequireAgent(CelExpression expression, string what, CelContext context)
    {
        var type = Infer(expression, context);
        if (expression is CelObject || (type != CelType.Object && type != CelType.String))
        {
            throw TypeError("V-002", $"{what} requires an agent binding or string id, found {type}.");
        }
    }

    private static void RequireCompatible(CelType left, CelType right, string what)
    {
        if (!TypesCompatible(left, right))
        {
            throw TypeError("V-002", $"{what} requires matching types, found {left} and {right}.");
        }
    }

    private static bool TypesCompatible(CelType left, CelType right)
        => left == right || (left == CelType.Enum && right == CelType.String) || (left == CelType.String && right == CelType.Enum);

    private static DramaConfigurationException TypeError(string rule, string message)
        => new("DRAMA-CEL-002", $"{rule}: {message}");

    private static DramaConfigurationException UnknownFunction(string name)
        => TypeError("V-001", $"unknown function '{name}'.");

    private static DramaConfigurationException UnknownPath(CelPaths.Resolved path)
    {
        var full = path.Members.Count == 0 ? path.Root : $"{path.Root}.{path.DottedPath}";
        return TypeError("V-001", $"unknown path '{full}'.");
    }
}
