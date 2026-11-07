using DreamGenClone.Domain.RolePlay.Drama.Cel;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>
/// B-170 EDITORS-S2 section 3.2: the fact types an arc recognizer milestone pattern names, so the milestone card can list
/// the fact types the pattern matches (the "fact-pattern builder that lists matching fact types"). It walks the parsed
/// CEL AST, so only a real <c>fact('type', {...})</c> call contributes a type: a string that merely looks like a type name
/// does not.
/// <para>
/// The source is parsed with the same parser the recognizer uses. A pattern that does not parse throws the parser's own
/// named diagnostic (the CEL editor shows the same one live); nothing is guessed or skipped.
/// </para>
/// </summary>
public static class DramaFactPatterns
{
    /// <summary>The distinct fact type ids named by <paramref name="pattern"/>, sorted ordinally.</summary>
    public static IReadOnlyList<string> FactTypeIds(string pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        if (string.IsNullOrWhiteSpace(pattern))
        {
            return Array.Empty<string>();
        }

        var expression = CelParser.Parse(pattern);
        var ids = new SortedSet<string>(StringComparer.Ordinal);
        Collect(expression, ids);
        return ids.ToList();
    }

    private static void Collect(CelExpression expression, SortedSet<string> ids)
    {
        switch (expression)
        {
            case CelCall call:
                if (call.Target is CelIdentifier identifier
                    && string.Equals(identifier.Name, "fact", StringComparison.Ordinal)
                    && call.Arguments.Count > 0
                    && call.Arguments[0].Value is CelString factType)
                {
                    ids.Add(factType.Value);
                }

                foreach (var argument in call.Arguments)
                {
                    Collect(argument.Value, ids);
                }

                Collect(call.Target, ids);
                break;

            case CelMember member:
                Collect(member.Target, ids);
                break;

            case CelBinary binary:
                Collect(binary.Left, ids);
                Collect(binary.Right, ids);
                break;

            case CelUnary unary:
                Collect(unary.Operand, ids);
                break;

            case CelConditional conditional:
                Collect(conditional.Condition, ids);
                Collect(conditional.WhenTrue, ids);
                Collect(conditional.WhenFalse, ids);
                break;

            case CelList list:
                foreach (var item in list.Items)
                {
                    Collect(item, ids);
                }

                break;

            case CelObject obj:
                foreach (var field in obj.Fields)
                {
                    Collect(field.Value, ids);
                }

                break;

            default:
                break;
        }
    }
}
