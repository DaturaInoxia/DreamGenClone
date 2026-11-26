using DreamGenClone.Domain.RolePlay.Drama.Cel;
using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>
/// SECONDARY-THEMES (2026-11-23): the capability gate's second question — "could this act become eligible on a later beat
/// by a change of SCENE state alone?"
/// <para>
/// <b>The defect this answers.</b> The measured nights never ignited <c>public-facade</c> although its spark scored higher
/// than the exhibitionism spark that took the dominant slot (W 74.1 vs 66.0 at the preset midpoints). The family's entry
/// act <c>publicfacade.under-cover</c> is state-only in the sense the model cares about, but its cover clause needs the
/// evening's tableau — <c>at-table</c>, or a taken <c>cover</c>, or a high-concealment dyad — and the tableau arrives a
/// beat or two after a display act of a lower-scoring family is already playable. The gate asked "is an act eligible
/// NOW?" and refused <c>no-act-available</c>, so the higher-scoring theme could never take the slot its probability had
/// earned, and the lower-scoring one held it with a usable act. A theme must not lose to a cheaper one purely because
/// its tableau is one beat later.
/// </para>
/// <para>
/// <b>The rule.</b> An act's precondition expression is read as a boolean formula over two kinds of leaf:
/// <list type="bullet">
/// <item><b>Scene / place / tableau state</b> — presence and co-presence (<c>present</c>, <c>together</c>,
/// <c>alone</c>, <c>unobservable</c>, <c>sees</c>, <c>hidden</c>), place reads (<c>location(x).privacy</c>), fact
/// existence and counts (<c>exists</c>, <c>count</c>) and elapsed time (<c>since</c>, <c>beats_since</c>). These can
/// change with the room, the evening and the clock; a beat may bring them.</item>
/// <item><b>The cast's own state</b> — <c>agent(...).dimension</c>, <c>dyad(...).dimension</c>, <c>couple(...)</c>,
/// <c>reason(...)</c>, <c>belief(...)</c>, <c>session(...)</c>, <c>arc(...)</c>. These are the theme's <i>state
/// preconditions</i>: they are held at their current values, so a comparison over them is neither assumed true nor
/// assumed changeable.</item>
/// </list>
/// <see cref="MaySatisfy"/> is then three-valued feasibility over that formula: TRUE when the formula already holds, or
/// when it could hold after scene-only changes; FALSE when a cast-state reading blocks it. An OR is feasible when either
/// arm is; an AND only when both are; a negated scene atom is feasible (people move, rooms empty); a negated fact
/// existence is not (facts are append-only, so a satisfied "not exists" cannot be created).
/// </para>
/// <para>
/// <b>What this is not.</b> It is not a promise: the tableau may never arrive, and the theme then duds and gives the slot
/// back (<see cref="ThemeArc.DudBeats"/>). It is the honest form of "expected to become eligible" the operator asked
/// for — the alternative (re-attempting the ignition roll every beat) does not help, because the loss is caused by the
/// SLOT being taken, not by the roll being untried.
/// </para>
/// </summary>
public static class SceneTableau
{
    /// <summary>The predicates that read the room: who is on stage, who is with whom, who can see whom.</summary>
    private static readonly IReadOnlySet<string> MovementFunctions = new HashSet<string>(StringComparer.Ordinal)
    {
        "present",
        "together",
        "alone",
        "unobservable",
        "sees",
        "hidden",
    };

    /// <summary>The predicates that read the evening's facts (an append-only record, so "not exists" is not creatable).</summary>
    private static readonly IReadOnlySet<string> FactFunctions = new HashSet<string>(StringComparer.Ordinal)
    {
        "exists",
        "count",
    };

    /// <summary>The predicates that read elapsed time; the clock moves on its own, so their truth can change.</summary>
    private static readonly IReadOnlySet<string> TimeFunctions = new HashSet<string>(StringComparer.Ordinal)
    {
        "since",
        "beats_since",
    };

    private static readonly IReadOnlySet<string> ComparisonOperators = new HashSet<string>(StringComparer.Ordinal)
    {
        "==",
        "!=",
        "<",
        "<=",
        ">",
        ">=",
    };

    /// <summary>
    /// True when <paramref name="expression"/> holds now, or could hold after a change of scene / place / tableau state
    /// alone — every cast-state reading held at the value <paramref name="view"/> reports. It is the capability gate's
    /// "is an act of this family expected to become eligible?" test.
    /// </summary>
    public static bool MaySatisfy(
        CelExpression expression,
        ICelState view,
        IReadOnlyDictionary<string, object> bindings)
    {
        ArgumentNullException.ThrowIfNull(expression);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(bindings);

        return MayHold(expression, view, bindings);
    }

    /// <summary>True when the formula is true now, or can be made true by scene-only changes.</summary>
    private static bool MayHold(
        CelExpression expression,
        ICelState view,
        IReadOnlyDictionary<string, object> bindings)
    {
        if (Holds(expression, view, bindings))
        {
            return true;
        }

        switch (expression)
        {
            case CelBinary binary when string.Equals(binary.Operator, "and", StringComparison.Ordinal):
                return MayHold(binary.Left, view, bindings) && MayHold(binary.Right, view, bindings);
            case CelBinary binary when string.Equals(binary.Operator, "or", StringComparison.Ordinal):
                return MayHold(binary.Left, view, bindings) || MayHold(binary.Right, view, bindings);
            case CelUnary unary when string.Equals(unary.Operator, "not", StringComparison.Ordinal):
                return MayFail(unary.Operand, view, bindings);
            case CelConditional conditional:
                return (Holds(conditional.Condition, view, bindings)
                        && MayHold(conditional.WhenTrue, view, bindings))
                    || (Fails(conditional.Condition, view, bindings)
                        && MayHold(conditional.WhenFalse, view, bindings));
            default:
                return Movable(expression, view, bindings);
        }
    }

    /// <summary>True when the formula is false now, or can be made false by scene-only changes.</summary>
    private static bool MayFail(
        CelExpression expression,
        ICelState view,
        IReadOnlyDictionary<string, object> bindings)
    {
        if (Fails(expression, view, bindings))
        {
            return true;
        }

        switch (expression)
        {
            case CelBinary binary when string.Equals(binary.Operator, "and", StringComparison.Ordinal):
                return MayFail(binary.Left, view, bindings) || MayFail(binary.Right, view, bindings);
            case CelBinary binary when string.Equals(binary.Operator, "or", StringComparison.Ordinal):
                return MayFail(binary.Left, view, bindings) && MayFail(binary.Right, view, bindings);
            case CelUnary unary when string.Equals(unary.Operator, "not", StringComparison.Ordinal):
                return MayHold(unary.Operand, view, bindings);
            default:
                return Removable(expression, view, bindings);
        }
    }

    /// <summary>
    /// A leaf that can become FALSE with scene-only changes: the room empties, the pair separates, the place is more
    /// private, a clock reaches another beat. A satisfied fact existence cannot become false (the record is append-only);
    /// a cast-state comparison is held at its current value.
    /// </summary>
    private static bool Removable(
        CelExpression expression,
        ICelState view,
        IReadOnlyDictionary<string, object> bindings)
    {
        switch (expression)
        {
            case CelCall call when IsMovement(call):
                return true;
            case CelMember member when IsPlaceRead(member):
                return true;
            case CelCall call when IsTimeRead(call):
                return true;
            case CelBinary binary when ComparisonOperators.Contains(binary.Operator):
                return Movable(binary.Left, view, bindings) || Movable(binary.Right, view, bindings);
            default:
                return false;
        }
    }

    /// <summary>A leaf whose truth can move with the scene / place / tableau / clock.</summary>
    private static bool Movable(
        CelExpression expression,
        ICelState view,
        IReadOnlyDictionary<string, object> bindings)
    {
        switch (expression)
        {
            case CelCall call when IsMovement(call) || IsFactRead(call) || IsTimeRead(call):
                return true;
            case CelMember member when IsPlaceRead(member):
                return true;
            case CelBinary binary when ComparisonOperators.Contains(binary.Operator):
                return Movable(binary.Left, view, bindings) || Movable(binary.Right, view, bindings);
            case CelUnary unary when string.Equals(unary.Operator, "not", StringComparison.Ordinal):
                return MayFail(unary.Operand, view, bindings);
            default:
                return false;
        }
    }

    /// <summary>
    /// TABLEAU-REACH (2026-11-23): WHICH clauses of an act's precondition expression are false right now, named so the
    /// reservation journal can say why a live theme has nothing to play. The expression is split into its top-level
    /// <c>and</c> conjuncts; every conjunct that does not hold is described by its most telling name — the fact type it
    /// reads (<c>fact:at-table</c>), the state path it reads (<c>agent(husband).disposition.attentiveness</c>,
    /// <c>location(wife).privacy</c>, <c>world.clock.minute</c>), or the predicate it calls (<c>present(husband)</c>).
    /// Order is the authored order and duplicates are dropped, so one line is enough for a sweep to name the blocker.
    /// </summary>
    public static IReadOnlyList<string> FailingClauses(
        CelExpression expression,
        ICelState view,
        IReadOnlyDictionary<string, object> bindings)
    {
        ArgumentNullException.ThrowIfNull(expression);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(bindings);

        var clauses = new List<string>(4);
        CollectFailingClauses(expression, view, bindings, clauses);
        return clauses;
    }

    private static void CollectFailingClauses(
        CelExpression expression,
        ICelState view,
        IReadOnlyDictionary<string, object> bindings,
        List<string> clauses)
    {
        if (expression is CelBinary binary && string.Equals(binary.Operator, "and", StringComparison.Ordinal))
        {
            CollectFailingClauses(binary.Left, view, bindings, clauses);
            CollectFailingClauses(binary.Right, view, bindings, clauses);
            return;
        }

        if (Holds(expression, view, bindings))
        {
            return;
        }

        // Every name the failing clause reads, in authored order: a disjunction of three routes names all three, because
        // "which clause failed" is exactly "which of these can the night still supply".
        foreach (var label in Describe(expression))
        {
            if (!clauses.Contains(label, StringComparer.Ordinal))
            {
                clauses.Add(label);
            }
        }
    }

    /// <summary>
    /// The names inside one failing clause: the fact types it reads (<c>fact:at-table</c>), the state paths it reads
    /// (<c>agent(husband).disposition.attentiveness</c>, <c>location(wife).privacy</c>, <c>world.clock.minute</c>) and, when
    /// it reads neither, the predicate it calls (<c>present(husband)</c>).
    /// </summary>
    private static IReadOnlyList<string> Describe(CelExpression expression)
    {
        var labels = new List<string>(4);
        CollectFacts(expression, labels);
        CollectPaths(expression, labels);
        if (labels.Count == 0)
        {
            // No fact and no state path: the clause is a pure predicate (`present(husband)`, `together(...)`). If it is not
            // even a call, name it structurally rather than inventing a reason.
            var call = FindCall(expression);
            if (call is null)
            {
                labels.Add("expression");
            }
            else
            {
                labels.Add(call);
            }
        }

        return labels;
    }

    private static void CollectFacts(CelExpression expression, List<string> labels)
    {
        switch (expression)
        {
            case CelCall call:
                if (IsNamed(call, "fact") && call.Arguments.Count > 0 && call.Arguments[0].Value is CelString type)
                {
                    var label = "fact:" + type.Value;
                    if (!labels.Contains(label, StringComparer.Ordinal))
                    {
                        labels.Add(label);
                    }

                    return;
                }

                foreach (var argument in call.Arguments)
                {
                    CollectFacts(argument.Value, labels);
                }

                return;
            case CelBinary binary:
                CollectFacts(binary.Left, labels);
                CollectFacts(binary.Right, labels);
                return;
            case CelUnary unary:
                CollectFacts(unary.Operand, labels);
                return;
            case CelMember member:
                CollectFacts(member.Target, labels);
                return;
            case CelConditional conditional:
                CollectFacts(conditional.Condition, labels);
                CollectFacts(conditional.WhenTrue, labels);
                CollectFacts(conditional.WhenFalse, labels);
                return;
            default:
                return;
        }
    }

    private static void CollectPaths(CelExpression expression, List<string> labels)
    {
        switch (expression)
        {
            case CelMember member:
                var label = RenderPath(member);
                if (!labels.Contains(label, StringComparer.Ordinal))
                {
                    labels.Add(label);
                }

                return;
            case CelBinary binary:
                CollectPaths(binary.Left, labels);
                CollectPaths(binary.Right, labels);
                return;
            case CelUnary unary:
                CollectPaths(unary.Operand, labels);
                return;
            case CelCall call:
                foreach (var argument in call.Arguments)
                {
                    CollectPaths(argument.Value, labels);
                }

                return;
            case CelConditional conditional:
                CollectPaths(conditional.Condition, labels);
                CollectPaths(conditional.WhenTrue, labels);
                CollectPaths(conditional.WhenFalse, labels);
                return;
            default:
                return;
        }
    }

    private static string? FindCall(CelExpression expression)
    {
        switch (expression)
        {
            case CelCall call when call.Target is CelIdentifier identifier:
                return RenderCall(identifier.Name, call);
            case CelBinary binary:
                var left = FindCall(binary.Left);
                if (left is not null)
                {
                    return left;
                }

                return FindCall(binary.Right);
            case CelUnary unary:
                return FindCall(unary.Operand);
            case CelMember member:
                return FindCall(member.Target);
            default:
                return null;
        }
    }

    /// <summary><c>agent(wife).disposition.attentiveness</c>, <c>location(wife).privacy</c>, <c>world.clock.minute</c>.</summary>
    private static string RenderPath(CelMember member)
    {
        var target = member.Target switch
        {
            CelCall call when call.Target is CelIdentifier identifier => RenderCall(identifier.Name, call),
            CelMember inner => RenderPath(inner),
            _ => "expression",
        };
        return target + "." + member.Name;
    }

    private static string RenderCall(string name, CelCall call)
    {
        var arguments = new List<string>(call.Arguments.Count);
        foreach (var argument in call.Arguments)
        {
            arguments.Add(argument.Value switch
            {
                CelIdentifier identifier => identifier.Name,
                CelString text => "'" + text.Value + "'",
                CelNumber number => number.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
                _ => "…",
            });
        }

        return name + "(" + string.Join(", ", arguments) + ")";
    }

    private static bool IsNamed(CelCall call, string name)
        => call.Target is CelIdentifier identifier && string.Equals(identifier.Name, name, StringComparison.Ordinal);

    private static bool Holds(
        CelExpression expression,
        ICelState view,
        IReadOnlyDictionary<string, object> bindings)
        => CelEvaluator.Evaluate(expression, view, bindings) is bool value && value;

    private static bool Fails(
        CelExpression expression,
        ICelState view,
        IReadOnlyDictionary<string, object> bindings)
        => CelEvaluator.Evaluate(expression, view, bindings) is bool value && !value;

    private static bool IsMovement(CelCall call)
        => call.Target is CelIdentifier identifier && MovementFunctions.Contains(identifier.Name);

    private static bool IsFactRead(CelCall call)
        => call.Target is CelIdentifier identifier && FactFunctions.Contains(identifier.Name);

    private static bool IsTimeRead(CelCall call)
        => call.Target is CelIdentifier identifier && TimeFunctions.Contains(identifier.Name);

    /// <summary><c>location(agent).privacy</c> — the place the beat would happen in, not the cast.</summary>
    private static bool IsPlaceRead(CelMember member)
        => member.Target is CelCall call
            && call.Target is CelIdentifier identifier
            && string.Equals(identifier.Name, "location", StringComparison.Ordinal)
            && string.Equals(member.Name, "privacy", StringComparison.Ordinal);
}
