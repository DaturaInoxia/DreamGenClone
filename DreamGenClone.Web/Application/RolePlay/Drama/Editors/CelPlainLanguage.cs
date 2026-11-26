using System.Globalization;
using System.Text;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Cel;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>
/// B-170 EDITORS-S2 section 2 (T-S2-47): the result of rendering one CEL expression as plain language. It is either an
/// English sentence (<see cref="IsAvailable"/> is true) or a named <b>plain language unavailable</b> value that states
/// why this shape has no rendering. There is no silent pass-through of CEL source: an expression the renderer does not
/// cover never comes back as its own text.
/// </summary>
public sealed record CelPlainLanguageResult
{
    private CelPlainLanguageResult(string text, string? reason)
    {
        Text = text;
        Reason = reason;
    }

    /// <summary>The sentence to show under the editor, or the unavailable line naming the reason.</summary>
    public string Text { get; }

    /// <summary>The reason the rendering is unavailable, or <c>null</c> when <see cref="Text"/> is a sentence.</summary>
    public string? Reason { get; }

    /// <summary>True when <see cref="Text"/> is a plain-language sentence.</summary>
    public bool IsAvailable => Reason is null;

    /// <summary>A rendered sentence, capitalised and punctuated.</summary>
    public static CelPlainLanguageResult Available(string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        return new CelPlainLanguageResult(text, null);
    }

    /// <summary>A named "plain language unavailable" value that keeps the reason visible to the operator.</summary>
    public static CelPlainLanguageResult Unavailable(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        return new CelPlainLanguageResult($"{CelPlainLanguage.UnavailablePrefix}: {reason}.", reason);
    }
}

/// <summary>
/// B-170 T-S2-47 / EDITORS-S2 section 2: renders a CEL expression into the plain language the CEL editor shows under the
/// input ("The wife's attention need is above 60"). It covers every path root of DATA-MODEL section 5.3
/// (<c>agent</c>, <c>dyad</c>, <c>couple</c>, <c>reason</c>, <c>belief</c>, <c>location</c>, <c>world</c>,
/// <c>session</c>, <c>recent</c>, <c>arc</c>, and <c>cast</c>), the comparison / boolean / arithmetic operators, and the
/// functions and effects of DATA-MODEL sections 5.4-5.5.
/// <para>
/// It is deliberately not a formatter for arbitrary CEL: a shape it has no phrase for (an unknown root, an unknown
/// function, a partially flattened chain) returns <see cref="CelPlainLanguageResult.Unavailable"/> with a reason that
/// names the shape — never the raw source and never a guessed phrase. Bindings are read as role nouns when they are
/// role words (<c>wife</c> -&gt; "the wife") and as character names otherwise (<c>becky</c> -&gt; "Becky"); <c>self</c>
/// reads as "their own". The renderer is pure: it parses, walks, and formats, and touches no state.
/// </para>
/// </summary>
public sealed class CelPlainLanguage
{
    /// <summary>The prefix every unavailable value starts with (EDITORS-S2 section 2: a named value, not a silent pass).</summary>
    public const string UnavailablePrefix = "Plain language unavailable";

    private static readonly IReadOnlySet<string> PathRoots = new HashSet<string>(StringComparer.Ordinal)
    {
        "agent", "dyad", "couple", "reason", "belief", "location", "world", "session", "recent", "arc", "cast",
    };

    /// <summary>
    /// The role nouns that take a definite article. A binding outside this set is a character name and is capitalised
    /// instead ("becky" -&gt; "Becky"). Both forms are exercised by <c>CelPlainLanguageTests</c>.
    /// </summary>
    private static readonly IReadOnlySet<string> RoleNouns = new HashSet<string>(StringComparer.Ordinal)
    {
        "wife", "husband", "other", "partner", "lover", "spouse", "friend", "host", "guest", "stranger",
        "colleague", "neighbour", "neighbor", "other-man", "other-woman", "boyfriend", "girlfriend",
    };

    private static readonly IReadOnlyDictionary<string, string> DimensionGroups = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["need"] = " need",
        ["disposition"] = " disposition",
        ["drive"] = " drive",
        ["affect"] = " level",
        ["sex"] = string.Empty,
        ["circ"] = string.Empty,
    };

    /// <summary>Renders CEL source. Source that does not parse is an unavailable value that carries the parser message.</summary>
    public CelPlainLanguageResult Render(string source)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (string.IsNullOrWhiteSpace(source))
        {
            return CelPlainLanguageResult.Unavailable("the expression is empty");
        }

        CelExpression expression;
        try
        {
            expression = CelParser.Parse(source);
        }
        catch (Exception ex)
        {
            // Only the named CEL diagnostic is a rendering answer (the operator is mid-typing); anything else is a bug
            // and must propagate (B-176 F4: a catch that swallows is a fallback).
            if (ex is not DramaConfigurationException diagnostic)
            {
                throw;
            }

            return CelPlainLanguageResult.Unavailable($"the expression does not parse ({diagnostic.Message.TrimEnd('.')})");
        }

        return Render(expression);
    }

    /// <summary>Renders an already parsed expression.</summary>
    public CelPlainLanguageResult Render(CelExpression expression)
    {
        ArgumentNullException.ThrowIfNull(expression);

        var text = Describe(expression);
        if (text is null)
        {
            return CelPlainLanguageResult.Unavailable($"no plain-language rendering is defined for {Shape(expression)}");
        }

        return CelPlainLanguageResult.Available(Sentence(text));
    }

    // ── Expression shapes ────────────────────────────────────────────────────────────────────────────────────────────

    private static string? Describe(CelExpression? expression)
    {
        if (expression is null)
        {
            return null;
        }

        switch (expression)
        {
            case CelNumber number:
                return number.Value.ToString(CultureInfo.InvariantCulture);

            case CelString text:
                return Quote(text.Value);

            case CelBool boolean:
                return boolean.Value ? "true" : "false";

            case CelIdentifier identifier:
                return Person(identifier.Name);

            case CelList list:
                return DescribeList(list);

            case CelObject obj:
                return DescribeObject(obj);

            case CelUnary unary:
                return DescribeUnary(unary);

            case CelBinary binary:
                return DescribeBinary(binary);

            case CelConditional conditional:
                return DescribeConditional(conditional);

            case CelCall call:
                return DescribeCall(call);

            case CelMember member:
                return DescribeChain(member);

            default:
                return null;
        }
    }

    private static string? DescribeList(CelList list)
    {
        if (list.Items.Count == 0)
        {
            return "an empty list";
        }

        var parts = new List<string>(list.Items.Count);
        foreach (var item in list.Items)
        {
            var part = Describe(item);
            if (part is null)
            {
                return null;
            }

            parts.Add(part);
        }

        return "a list of " + Join(parts);
    }

    private static string? DescribeObject(CelObject obj)
    {
        if (obj.Fields.Count == 0)
        {
            return "an empty set";
        }

        var parts = new List<string>(obj.Fields.Count);
        foreach (var field in obj.Fields)
        {
            var value = Describe(field.Value);
            if (value is null)
            {
                return null;
            }

            parts.Add($"{Humanize(field.Name)}: {value}");
        }

        return "a set of " + Join(parts);
    }

    private static string? DescribeUnary(CelUnary unary)
    {
        var operand = Describe(unary.Operand);
        if (operand is null)
        {
            return null;
        }

        return unary.Operator switch
        {
            "not" => "it is not the case that " + operand,
            "-" => "minus " + operand,
            _ => null,
        };
    }

    private static string? DescribeBinary(CelBinary binary)
    {
        var left = Describe(binary.Left);
        var right = Describe(binary.Right);
        if (left is null || right is null)
        {
            return null;
        }

        return binary.Operator switch
        {
            "and" => left + ", and " + right,
            "or" => left + " or " + right,
            "==" => left + " is " + right,
            "!=" => left + " is not " + right,
            "in" => left + " is one of " + right,
            ">" => left + " is above " + right,
            ">=" => left + " is at least " + right,
            "<" => left + " is below " + right,
            "<=" => left + " is at most " + right,
            "+" => left + " plus " + right,
            "-" => left + " minus " + right,
            "*" => left + " times " + right,
            "/" => left + " divided by " + right,
            _ => null,
        };
    }

    private static string? DescribeConditional(CelConditional conditional)
    {
        var condition = Describe(conditional.Condition);
        var whenTrue = Describe(conditional.WhenTrue);
        var whenFalse = Describe(conditional.WhenFalse);
        if (condition is null || whenTrue is null || whenFalse is null)
        {
            return null;
        }

        return $"if {condition}, then {whenTrue}; otherwise {whenFalse}";
    }

    // ── Calls: paths first, then functions ──────────────────────────────────────────────────────────────────────────

    private static string? DescribeCall(CelCall call)
    {
        var chain = Flatten(call);
        if (chain is not null && PathRoots.Contains(chain.Root) && chain.Segments.Count > 0)
        {
            return DescribeChain(chain);
        }

        if (call.Target is CelIdentifier identifier)
        {
            return DescribeFunction(identifier.Name, call.Arguments);
        }

        return null;
    }

    private static string? DescribeChain(CelExpression expression)
    {
        var chain = Flatten(expression);
        if (chain is null || !PathRoots.Contains(chain.Root))
        {
            return null;
        }

        return DescribeChain(chain);
    }

    private static string? DescribeChain(Chain chain)
    {
        if (chain.Segments.Count == 0)
        {
            return null;
        }

        return chain.Root switch
        {
            "agent" => DescribeAgent(chain),
            "dyad" => DescribeDyad(chain),
            "couple" => DescribeCouple(chain),
            "reason" => DescribeReason(chain),
            "belief" => DescribeBelief(chain),
            "location" => DescribeLocation(chain),
            "world" => DescribeWorld(chain),
            "session" => DescribeSession(chain),
            "recent" => DescribeRecent(chain),
            "arc" => DescribeArc(chain),
            "cast" => DescribeCast(chain),
            _ => null,
        };
    }

    private static string? DescribeAgent(Chain chain)
    {
        if (chain.RootArgs is null || chain.RootArgs.Count != 1)
        {
            return null;
        }

        var person = Possessive(chain.RootArgs[0].Value);
        if (person is null)
        {
            return null;
        }

        var dimension = DimensionLabel(MemberPath(chain));
        return dimension is null ? null : person + " " + dimension;
    }

    private static string? DescribeDyad(Chain chain)
    {
        if (chain.RootArgs is null || chain.RootArgs.Count != 2)
        {
            return null;
        }

        var side = Possessive(chain.RootArgs[0].Value);
        var other = Noun(chain.RootArgs[1].Value);
        if (side is null || other is null || chain.Segments.Count != 1)
        {
            return null;
        }

        return $"{side} {Humanize(chain.Segments[0].Name)} toward {other}";
    }

    private static string? DescribeCouple(Chain chain)
    {
        if (chain.RootArgs is null || chain.RootArgs.Count != 2)
        {
            return null;
        }

        var first = Noun(chain.RootArgs[0].Value);
        var second = Noun(chain.RootArgs[1].Value);
        if (first is null || second is null)
        {
            return null;
        }

        var path = MemberPath(chain);
        return path switch
        {
            "intimacy.type" => $"the intimacy type of the marriage between {first} and {second}",
            "intimacy.frequency" => $"how often {first} and {second} are intimate",
            "intimacy.variety" => $"the intimacy variety of the marriage between {first} and {second}",
            "intimacy.initiativeBalance" => $"who initiates intimacy between {first} and {second}",
            "intimacy.satisfaction" => DescribeSatisfaction(chain, second),
            _ => null,
        };
    }

    private static string? DescribeSatisfaction(Chain chain, string marriageLabel)
    {
        var segment = chain.Segments[chain.Segments.Count - 1];
        if (segment.CallArgs is null || segment.CallArgs.Count != 1)
        {
            return null;
        }

        var partner = Possessive(segment.CallArgs[0].Value);
        return partner is null
            ? null
            : $"{partner} satisfaction with the marriage to {marriageLabel}";
    }

    private static string? DescribeReason(Chain chain)
    {
        if (chain.RootArgs is null || chain.RootArgs.Count != 2 || chain.Segments.Count != 1)
        {
            return null;
        }

        var person = Noun(chain.RootArgs[0].Value);
        var reason = QuotedArgument(chain.RootArgs[1].Value);
        if (person is null || reason is null)
        {
            return null;
        }

        return chain.Segments[0].Name switch
        {
            "progress" => $"{person}'s progress on the {reason} reason",
            "active" => $"whether the {reason} reason is active for {person}",
            _ => null,
        };
    }

    private static string? DescribeBelief(Chain chain)
    {
        if (chain.RootArgs is null || chain.RootArgs.Count < 2 || chain.Segments.Count != 1)
        {
            return null;
        }

        var person = Noun(chain.RootArgs[0].Value);
        var holder = Possessive(chain.RootArgs[0].Value);
        var factType = QuotedArgument(chain.RootArgs[1].Value);
        if (person is null || holder is null || factType is null)
        {
            return null;
        }

        var proposition = DescribeProposition(factType, chain.RootArgs.Count > 2 ? chain.RootArgs[2].Value : null);
        if (proposition is null)
        {
            return null;
        }

        return chain.Segments[0].Name switch
        {
            "confidence" => $"{holder} confidence in {proposition}",
            "value" => $"whether {person} believes {proposition}",
            "level" => $"{holder} belief level about {proposition}",
            _ => null,
        };
    }

    private static string? DescribeProposition(string factType, CelExpression? args)
    {
        if (args is null)
        {
            return $"the {factType} fact";
        }

        if (args is not CelObject obj)
        {
            return null;
        }

        var parts = new List<string>(obj.Fields.Count);
        foreach (var field in obj.Fields)
        {
            var value = Describe(field.Value);
            if (value is null)
            {
                return null;
            }

            parts.Add($"{Humanize(field.Name)} = {value}");
        }

        return parts.Count == 0
            ? $"the {factType} fact"
            : $"the {factType} fact ({string.Join(", ", parts)})";
    }

    private static string? DescribeLocation(Chain chain)
    {
        if (chain.RootArgs is null || chain.RootArgs.Count != 1 || MemberPath(chain) != "privacy")
        {
            return null;
        }

        var person = Possessive(chain.RootArgs[0].Value);
        return person is null ? null : $"the privacy of {person} location";
    }

    private static string? DescribeWorld(Chain chain)
        => MemberPath(chain) switch
        {
            "clock.minute" => "the clock minute",
            "clock.hour" => "the hour of the session clock",
            "clock.day" => "the session day",
            _ => null,
        };

    private static string? DescribeSession(Chain chain)
        => MemberPath(chain) switch
        {
            "crossingPropensityScale" => "the session's crossing propensity scale",
            "tendencyInfluence" => "the session's tendency influence",
            _ => null,
        };

    private static string? DescribeRecent(Chain chain)
    {
        switch (MemberPath(chain))
        {
            case "tension":
                return "the tension in the recent beats";

            case "tag":
            {
                var segment = chain.Segments[chain.Segments.Count - 1];
                if (segment.CallArgs is null || segment.CallArgs.Count != 1)
                {
                    return null;
                }

                var tag = QuotedArgument(segment.CallArgs[0].Value);
                return tag is null ? null : $"whether a recent beat carried the {tag} tag";
            }

            default:
                return null;
        }
    }

    private static string? DescribeArc(Chain chain)
    {
        if (chain.RootArgs is null || chain.RootArgs.Count != 1)
        {
            return null;
        }

        if (chain.Segments.Count != 2 || chain.Segments[0].Name != "milestone" || chain.Segments[1].Name != "achieved")
        {
            return null;
        }

        var milestone = chain.Segments[0].CallArgs;
        if (milestone is null || milestone.Count != 1)
        {
            return null;
        }

        var person = Noun(chain.RootArgs[0].Value);
        var milestoneId = QuotedArgument(milestone[0].Value);
        if (person is null || milestoneId is null)
        {
            return null;
        }

        return $"whether {person} has reached the {milestoneId} milestone";
    }

    private static string? DescribeCast(Chain chain)
    {
        if (MemberPath(chain) != "role")
        {
            return null;
        }

        var segment = chain.Segments[chain.Segments.Count - 1];
        if (segment.CallArgs is null || segment.CallArgs.Count != 1)
        {
            return null;
        }

        var role = QuotedArgument(segment.CallArgs[0].Value);
        return role is null ? null : $"the character cast in the {role} role";
    }

    // ── Functions and effects (DATA-MODEL 5.4-5.5) ──────────────────────────────────────────────────────────────────

    private static string? DescribeFunction(string name, IReadOnlyList<CelArgument> arguments)
    {
        switch (name)
        {
            case "min":
                return DescribeExtremum("the smaller of", arguments);

            case "max":
                return DescribeExtremum("the larger of", arguments);

            case "clamp":
            {
                var value = Describe(Value(arguments, 0));
                var low = Describe(Value(arguments, 1));
                var high = Describe(Value(arguments, 2));
                if (value is null || low is null || high is null)
                {
                    return null;
                }

                return $"{value} limited to between {low} and {high}";
            }

            case "abs":
            {
                var value = Describe(Value(arguments, 0));
                return value is null ? null : $"the absolute value of {value}";
            }

            case "exists":
            {
                var pattern = DescribeFactPattern(arguments, 0);
                return pattern is null ? null : $"a committed fact matches {pattern}";
            }

            case "count":
            {
                var pattern = DescribeFactPattern(arguments, 0);
                return pattern is null ? null : $"the number of committed facts matching {pattern}";
            }

            case "since":
            {
                var pattern = DescribeFactPattern(arguments, 0);
                var none = Describe(NamedValue(arguments, "none"));
                if (pattern is null || none is null)
                {
                    return null;
                }

                return $"the clock minutes since the most recent match of {pattern}, or {none} when there has been none";
            }

            case "beats_since":
            {
                var pattern = DescribeFactPattern(arguments, 0);
                var none = Describe(NamedValue(arguments, "none"));
                if (pattern is null || none is null)
                {
                    return null;
                }

                return $"the number of beats since the most recent match of {pattern}, or {none} when there has been none";
            }

            case "together":
                return DescribePair(arguments, "is in the same place as", "are in the same place as");

            case "alone":
                return DescribePair(arguments, "is alone with", "are alone together");

            case "unobservable":
                return DescribePair(arguments, "is hidden with", "are unobserved together (nobody else present can see either)");

            case "sees":
                return DescribePair(arguments, "can see", "can see each other");

            case "present":
            {
                var person = Noun(Value(arguments, 0));
                return person is null ? null : $"{person} is present";
            }

            case "hidden":
            {
                var person = Noun(Value(arguments, 0));
                return person is null ? null : $"{person} is hidden (still concealed from the room)";
            }

            case "spouse":
            {
                var person = Possessive(Value(arguments, 0));
                return person is null ? null : $"{person} spouse";
            }

            case "married":
            {
                var person = Noun(Value(arguments, 0));
                return person is null ? null : $"{person} is married";
            }

            case "overlap":
            {
                var first = Describe(Value(arguments, 0));
                var second = Describe(Value(arguments, 1));
                return first is null || second is null
                    ? null
                    : $"the number of shared tags between {first} and {second}";
            }

            case "has":
            {
                var list = Describe(Value(arguments, 0));
                var tag = Describe(Value(arguments, 1));
                return list is null || tag is null ? null : $"{list} contains {tag}";
            }

            case "set":
            {
                var path = DescribePathArgument(arguments, 0);
                var value = Describe(Value(arguments, 1));
                return path is null || value is null ? null : $"set {path} to {value}";
            }

            case "add":
            {
                var path = DescribePathArgument(arguments, 0);
                var amount = Describe(Value(arguments, 1));
                return path is null || amount is null ? null : $"add {amount} to {path}";
            }

            case "believe":
                return DescribeBelieve(arguments);

            case "fact":
                return DescribeFactEffect(arguments);

            case "milestone":
                return DescribeMilestone(arguments);

            case "cooldown":
                return DescribeCooldown(arguments);

            case "move":
            {
                var person = Noun(Value(arguments, 0));
                var location = Describe(Value(arguments, 1));
                return person is null || location is null ? null : $"move {person} to {location}";
            }

            default:
                return null;
        }
    }

    private static string? DescribeExtremum(string lead, IReadOnlyList<CelArgument> arguments)
    {
        if (arguments.Count == 0)
        {
            return null;
        }

        var parts = new List<string>(arguments.Count);
        foreach (var argument in arguments)
        {
            var value = Describe(argument.Value);
            if (value is null)
            {
                return null;
            }

            parts.Add(value);
        }

        return $"{lead} {Join(parts)}";
    }

    private static string? DescribePair(IReadOnlyList<CelArgument> arguments, string singular, string plural)
    {
        var first = Noun(Value(arguments, 0));
        var second = Noun(Value(arguments, 1));
        if (first is null || second is null)
        {
            return null;
        }

        return string.Equals(first, second, StringComparison.Ordinal)
            ? $"{first} {plural}"
            : $"{first} {singular} {second}";
    }

    private static string? DescribeBelieve(IReadOnlyList<CelArgument> arguments)
    {
        var holder = Noun(Value(arguments, 0));
        if (holder is null)
        {
            return null;
        }

        var proposition = DescribeFactPattern(arguments, 1);
        if (proposition is null)
        {
            return null;
        }

        var text = new StringBuilder($"record that {holder} believes {proposition}");

        var value = NamedValueOrNull(arguments, "value");
        if (value is not null)
        {
            var believed = Describe(value);
            if (believed is null)
            {
                return null;
            }

            text.Append(", believes it ").Append(believed);
        }

        var confidence = NamedValueOrNull(arguments, "confidence");
        if (confidence is not null)
        {
            var confidenceText = Describe(confidence);
            if (confidenceText is null)
            {
                return null;
            }

            text.Append(", confidence ").Append(confidenceText);
        }

        var level = NamedValueOrNull(arguments, "level");
        if (level is not null)
        {
            var levelText = Describe(level);
            if (levelText is null)
            {
                return null;
            }

            text.Append(", level ").Append(levelText);
        }

        var pretence = NamedValue(arguments, "pretence");
        if (pretence is not null)
        {
            var pretenceText = Describe(pretence);
            if (pretenceText is null)
            {
                return null;
            }

            if (!string.Equals(pretenceText, Quote("None"), StringComparison.Ordinal))
            {
                text.Append(", as a pretence (").Append(pretenceText).Append(')');
            }
        }

        return text.ToString();
    }

    private static string? DescribeFactEffect(IReadOnlyList<CelArgument> arguments)
    {
        var proposition = DescribeFactCall(arguments);
        if (proposition is null)
        {
            return null;
        }

        var text = new StringBuilder($"record {proposition}");
        var channel = NamedValue(arguments, "channel");
        if (channel is not null)
        {
            var channelText = Describe(channel);
            if (channelText is null)
            {
                return null;
            }

            text.Append(", channel ").Append(channelText);
        }

        return text.ToString();
    }

    private static string? DescribeMilestone(IReadOnlyList<CelArgument> arguments)
    {
        var recognizer = QuotedArgument(Value(arguments, 0));
        var milestone = QuotedArgument(Value(arguments, 1));
        return recognizer is null || milestone is null
            ? null
            : $"record the {milestone} milestone of the {recognizer} arc";
    }

    private static string? DescribeCooldown(IReadOnlyList<CelArgument> arguments)
    {
        var key = Describe(Value(arguments, 0));
        if (key is null)
        {
            return null;
        }

        var minutes = NamedValueOrNull(arguments, "minutes");
        if (minutes is not null)
        {
            var value = Describe(minutes);
            return value is null ? null : $"suppress {key} for {value} clock minutes";
        }

        var steps = NamedValueOrNull(arguments, "steps");
        if (steps is not null)
        {
            var value = Describe(steps);
            return value is null ? null : $"suppress {key} for {value} steps";
        }

        return null;
    }

    private static string? DescribePathArgument(IReadOnlyList<CelArgument> arguments, int index)
    {
        var value = Value(arguments, index);
        return Describe(value);
    }

    // ── Path text ───────────────────────────────────────────────────────────────────────────────────────────────────

    private static string? DimensionLabel(string path)
    {
        var parts = path.Split('.');
        if (parts.Length == 1)
        {
            return Humanize(parts[0]);
        }

        if (!DimensionGroups.TryGetValue(parts[0], out var suffix))
        {
            return null;
        }

        return Humanize(parts[parts.Length - 1]) + suffix;
    }

    private static string MemberPath(Chain chain)
        => string.Join('.', chain.Segments.Select(segment => segment.Name));

    private sealed record Segment(string Name, IReadOnlyList<CelArgument>? CallArgs);

    private sealed record Chain(string Root, IReadOnlyList<CelArgument>? RootArgs, List<Segment> Segments);

    /// <summary>
    /// Flattens a member/call chain into its root and its segments. This mirrors the domain's internal
    /// <c>CelPaths.Flatten</c> for display only: the renderer never evaluates, so it needs no state access.
    /// </summary>
    private static Chain? Flatten(CelExpression expression)
    {
        switch (expression)
        {
            case CelIdentifier identifier:
                return new Chain(identifier.Name, null, []);

            case CelCall call when call.Target is CelIdentifier root:
                return new Chain(root.Name, call.Arguments, []);

            case CelMember member:
            {
                var parent = Flatten(member.Target);
                if (parent is null)
                {
                    return null;
                }

                parent.Segments.Add(new Segment(member.Name, null));
                return parent;
            }

            case CelCall call when call.Target is CelMember target:
            {
                var parent = Flatten(target);
                if (parent is null || parent.Segments.Count == 0)
                {
                    return null;
                }

                var last = parent.Segments.Count - 1;
                parent.Segments[last] = parent.Segments[last] with { CallArgs = call.Arguments };
                return parent;
            }

            default:
                return null;
        }
    }

    // ── Bindings and literals ───────────────────────────────────────────────────────────────────────────────────────

    private static string? Noun(CelExpression? value)
        => value is null ? null : BindingName(value) is string name ? Person(name) : null;

    private static string? Possessive(CelExpression? value)
        => value is null ? null : BindingName(value) is string name ? Possessive(name) : null;

    private static string? BindingName(CelExpression value)
        => value switch
        {
            CelIdentifier identifier => identifier.Name,
            CelString text => text.Value,
            _ => null,
        };

    private static string? QuotedArgument(CelExpression? value)
        => value is CelString text ? Quote(text.Value) : null;

    /// <summary>The <c>fact('type', {args})</c> pattern at an argument position, as a noun phrase.</summary>
    private static string? DescribeFactPattern(IReadOnlyList<CelArgument> arguments, int index)
    {
        var value = Value(arguments, index);
        if (value is not CelCall call || call.Target is not CelIdentifier { Name: "fact" })
        {
            return null;
        }

        return DescribeFactCall(call.Arguments);
    }

    private static string? DescribeFactCall(IReadOnlyList<CelArgument> callArguments)
    {
        var factType = QuotedArgument(Value(callArguments, 0));
        if (factType is null)
        {
            return null;
        }

        return DescribeProposition(factType, callArguments.Count > 1 ? Value(callArguments, 1) : null);
    }

    private static CelExpression? Value(IReadOnlyList<CelArgument> arguments, int index)
        => index < arguments.Count ? arguments[index].Value : null;

    private static CelExpression? NamedValue(IReadOnlyList<CelArgument> arguments, string name)
        => NamedValueOrNull(arguments, name);

    private static CelExpression? NamedValueOrNull(IReadOnlyList<CelArgument> arguments, string name)
    {
        foreach (var argument in arguments)
        {
            if (string.Equals(argument.Name, name, StringComparison.Ordinal))
            {
                return argument.Value;
            }
        }

        return null;
    }

    private static string Person(string binding)
    {
        if (string.Equals(binding, "self", StringComparison.Ordinal))
        {
            return "the character themselves";
        }

        var words = Humanize(binding);
        return RoleNouns.Contains(binding) ? "the " + words : Capitalize(words);
    }

    private static string Possessive(string binding)
    {
        if (string.Equals(binding, "self", StringComparison.Ordinal))
        {
            return "their own";
        }

        return Person(binding) + "'s";
    }

    /// <summary>"impulseControl" -&gt; "impulse control", "other-man" -&gt; "other man".</summary>
    private static string Humanize(string name)
    {
        var builder = new StringBuilder(name.Length + 4);
        for (var index = 0; index < name.Length; index++)
        {
            var character = name[index];
            if (character is '.' or '-' or '_')
            {
                AppendSpace(builder);
                continue;
            }

            if (index > 0 && char.IsUpper(character) && !char.IsUpper(name[index - 1]))
            {
                AppendSpace(builder);
            }

            builder.Append(char.ToLowerInvariant(character));
        }

        return builder.ToString().Trim();
    }

    private static void AppendSpace(StringBuilder builder)
    {
        if (builder.Length > 0 && builder[^1] != ' ')
        {
            builder.Append(' ');
        }
    }

    private static string Capitalize(string text)
        => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    private static string Quote(string value) => "'" + value + "'";

    private static string Join(IReadOnlyList<string> parts)
    {
        if (parts.Count == 1)
        {
            return parts[0];
        }

        return string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[parts.Count - 1];
    }

    private static string Sentence(string text)
    {
        var trimmed = text.TrimEnd('.');
        return Capitalize(trimmed) + ".";
    }

    /// <summary>Names the shape an unavailable value is about, so the operator can see what is unsupported.</summary>
    private static string Shape(CelExpression expression)
    {
        var chain = Flatten(expression);
        if (chain is not null && PathRoots.Contains(chain.Root) && chain.Segments.Count > 0)
        {
            return $"the path '{chain.Root}.{MemberPath(chain)}'";
        }

        return expression switch
        {
            CelIdentifier identifier => $"the binding '{identifier.Name}'",
            CelCall call when call.Target is CelIdentifier identifier => $"the function '{identifier.Name}'",
            CelCall => "a function call",
            CelList => "a list",
            CelObject => "a set",
            CelUnary => "a unary expression",
            CelBinary => "a binary expression",
            CelConditional => "a conditional expression",
            CelMember => "a member path",
            _ => $"'{expression.GetType().Name}'",
        };
    }
}
