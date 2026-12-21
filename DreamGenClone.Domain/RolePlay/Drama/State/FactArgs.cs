using System.Globalization;
using System.Text.Json;

namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>
/// B-170 DATA-MODEL 6.3: a fact argument is a string or a decimal and nothing else. Every fact that enters state from
/// outside a live, already-typed commit passes through here, so a JSON node can never survive as an untyped
/// <see cref="JsonElement"/> and reach prompt rendering, CEL matching, or a proposition key.
/// <para>
/// True, False and Null are rejected rather than coerced. The data model has no boolean or null argument, and coercion
/// would be unsafe: a CEL pattern <c>fact('x', {flag: true})</c> compares a boolean with the fact's argument, and
/// <c>CelFunctions.PropositionKey</c> serialises the argument, so <c>true</c> and the string <c>"true"</c> are different
/// values that would silently stop matching each other. The same argument arriving from two sources would then produce
/// two proposition keys and two CEL answers for one logical fact.
/// </para>
/// </summary>
public static class FactArgs
{
    public const string DataModelSection = "DATA-MODEL 6.3";

    /// <summary>
    /// Classifies and, when it is a data-model value, normalises one argument. A normalisable value is returned as
    /// <see cref="string"/> or <see cref="decimal"/>; otherwise <paramref name="observed"/> describes what was found
    /// (for example <c>a boolean (true)</c> or <c>null</c>) so a caller can name it in a discard reason or an exception.
    /// </summary>
    public static bool TryNormalise(object? value, out object normalised, out string observed)
    {
        switch (value)
        {
            case string text:
                normalised = text;
                observed = "a string";
                return true;

            case decimal number:
                normalised = number;
                observed = "a decimal";
                return true;

            case int integer:
                normalised = (decimal)integer;
                observed = "an integer";
                return true;

            case long longValue:
                normalised = (decimal)longValue;
                observed = "an integer";
                return true;

            case JsonElement element:
                switch (element.ValueKind)
                {
                    case JsonValueKind.String:
                        normalised = element.GetString()!;
                        observed = "a string";
                        return true;

                    case JsonValueKind.Number:
                        if (decimal.TryParse(
                                element.GetRawText(),
                                NumberStyles.Float,
                                CultureInfo.InvariantCulture,
                                out var number))
                        {
                            normalised = number;
                            observed = "a number";
                            return true;
                        }

                        normalised = element;
                        observed = $"a number outside the decimal range ({element.GetRawText()})";
                        return false;

                    case JsonValueKind.True:
                        normalised = element;
                        observed = "a boolean (true)";
                        return false;

                    case JsonValueKind.False:
                        normalised = element;
                        observed = "a boolean (false)";
                        return false;

                    case JsonValueKind.Null:
                        normalised = element;
                        observed = "null";
                        return false;

                    default:
                        normalised = element;
                        observed = $"a JSON {element.ValueKind.ToString().ToLowerInvariant()} value";
                        return false;
                }

            case bool boolean:
                normalised = boolean;
                observed = boolean ? "a boolean (true)" : "a boolean (false)";
                return false;

            case null:
                normalised = string.Empty;
                observed = "null";
                return false;

            default:
                normalised = value;
                observed = $"a {value.GetType().Name}";
                return false;
        }
    }

    /// <summary>One argument's observed shape, for a message that names what was actually supplied.</summary>
    public static string Describe(object? value)
    {
        TryNormalise(value, out _, out var observed);
        return observed;
    }

    /// <summary>
    /// Returns the data-model value for one argument, or throws a <c>DRAMA-CFG-002</c> that names the fact type, the
    /// argument key, and the source it came from. This is the single message every boundary uses, so the failure never
    /// degenerates into "got a System.Text.Json.JsonElement".
    /// </summary>
    public static object Require(object? value, string factTypeId, string argKey, string source)
    {
        if (TryNormalise(value, out var normalised, out var observed))
        {
            return normalised;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"fact type '{factTypeId}' arg '{argKey}' from {source} is {observed}; {DataModelSection} allows a string "
            + "or decimal fact argument only.");
    }

    /// <summary>Every argument of one fact, normalised to string/decimal, or a named failure on the first offender.</summary>
    public static SortedDictionary<string, object> RequireAll(
        IReadOnlyDictionary<string, object> args,
        string factTypeId,
        string source)
    {
        ArgumentNullException.ThrowIfNull(args);

        var normalised = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in args)
        {
            normalised[pair.Key] = Require(pair.Value, factTypeId, pair.Key, source);
        }

        return normalised;
    }
}
