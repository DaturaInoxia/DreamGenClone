using DreamGenClone.Domain.RolePlay.Drama.Catalog;

namespace DreamGenClone.Domain.RolePlay.Drama.State;

/// <summary>
/// One parsed <see cref="DimensionUpdate.Path"/>. The effect executor writes the canonical path strings
/// <c>agent.&lt;id&gt;.&lt;dim&gt;</c>, <c>dyad.&lt;a|b&gt;.&lt;dim&gt;</c>,
/// <c>couple.&lt;a|b&gt;.&lt;item&gt;[.&lt;partner&gt;]</c>, <c>reason.&lt;agent|reason&gt;.progress</c>, and
/// <c>location.&lt;agent&gt;.privacy</c>; the committer and the drift applier read them back through this type instead
/// of re-deriving the owner from the raw string.
/// </summary>
public sealed record DeltaPath(string Root, string Owner, string Member, string? Partner)
{
    /// <summary>The registry member names of <see cref="Member"/> (<c>need.attention</c> -&gt; <c>need</c>, <c>attention</c>).</summary>
    public IReadOnlyList<string> MemberNames => Member.Split('.');
}

/// <summary>Parsing and merging of the canonical delta paths (DATA-MODEL 5.5). Pure and deterministic.</summary>
public static class DeltaPaths
{
    private static readonly char[] Separator = ['.'];

    public static DeltaPath Parse(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var segments = path.Split(Separator);
        if (segments.Length < 3)
        {
            throw Error($"delta path '{path}' is not a canonical dimension path.");
        }

        var root = segments[0];
        var owner = segments[1];

        if (root == "couple")
        {
            if (segments.Length < 4)
            {
                throw Error($"delta path '{path}' is not a canonical couple path.");
            }

            var partner = segments.Length > 4 ? segments[4] : null;
            return new DeltaPath(root, owner, $"{segments[2]}.{segments[3]}", partner);
        }

        var member = string.Join('.', segments[2..]);
        return new DeltaPath(root, owner, member, null);
    }

    /// <summary>The registry contract of a writable delta path, or a fail-fast when the path is not writable.</summary>
    public static NumericSpec Spec(DeltaPath path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var spec = DimensionRegistry.ResolveNumericSpec(path.Root, path.MemberNames);
        if (spec is null)
        {
            throw Error($"delta path '{path.Root}.{path.Owner}.{path.Member}' is not a writable dimension.");
        }

        return spec;
    }

    /// <summary>
    /// Collapses repeated updates to the same path into one update (the effects executor reports each effect against the
    /// state before the step, so two adds to one dimension must be summed, not overwritten), rounds to the registry
    /// precision, and clamps at the registry bounds. The result keeps first-seen path order.
    /// </summary>
    public static IReadOnlyList<DimensionUpdate> Merge(IReadOnlyList<DimensionUpdate> updates)
    {
        ArgumentNullException.ThrowIfNull(updates);

        var order = new List<string>();
        var accumulated = new SortedDictionary<string, DimensionAccumulator>(StringComparer.Ordinal);

        foreach (var update in updates)
        {
            if (!accumulated.TryGetValue(update.Path, out var accumulator))
            {
                accumulator = new DimensionAccumulator(update.Before, 0m);
                order.Add(update.Path);
            }

            accumulated[update.Path] = accumulator with { Delta = accumulator.Delta + (update.After - update.Before) };
        }

        var merged = new List<DimensionUpdate>(order.Count);
        foreach (var path in order)
        {
            var accumulator = accumulated[path];
            var spec = Spec(Parse(path));
            var value = decimal.Round(accumulator.Before + accumulator.Delta, spec.Precision, MidpointRounding.AwayFromZero);
            if (value < spec.Min)
            {
                value = spec.Min;
            }

            if (value > spec.Max)
            {
                value = spec.Max;
            }

            merged.Add(new DimensionUpdate(path, accumulator.Before, value));
        }

        return merged;
    }

    private static DramaConfigurationException Error(string message) => new("DRAMA-CEL-003", message);

    private sealed record DimensionAccumulator(decimal Before, decimal Delta);
}
