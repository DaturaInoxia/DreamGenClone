using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Cel;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>One finish the current scene has already committed, as the variation rule reads it.</summary>
/// <param name="Act">The finish family's act ("grinding", "manual", ...), from the committed fact's <c>act</c> arg.</param>
/// <param name="Willingness">The willingness tier ("will" / "comply"), from the committed fact's <c>willingness</c> arg.</param>
/// <param name="Place">The landing place the fact recorded, or null for a fact that named none.</param>
public sealed record SceneFinish(string Act, string Willingness, string? Place)
{
    /// <summary>The variant identity a finish storylet and a committed finish fact share.</summary>
    public string VariantKey => Act + "|" + Willingness;
}

/// <summary>
/// The finish-variation rule (2026-11-21 night): the same finish variant — the same act at the same willingness tier —
/// may not repeat within a scene while another admitted variant is available, and when it does repeat (because it is the
/// only variant admitted) the landing place must move if the state admits another. The measured default night chose
/// <c>finish.grinding / On Thighs / Standing</c> at beats 18, 21 and 23; the refractory alone did not stop the same
/// variant from being drawn again.
/// <para>
/// <b>Where the rule lives.</b> The selector excludes a repeat variant from the draw (this class exposes the storylet's
/// identity and the place its effects will record); the committed place itself rotates per scene inside the generated
/// finish effects (<c>FinishStoryletConverter</c>), so a one-variant repeat still lands somewhere else. Both read the same
/// identity, so the exclusion and the rotation cannot disagree about what "the same variant" is.
/// </para>
/// </summary>
public static class FinishVariation
{
    /// <summary>The tag the finish family carries (the selector and this rule must agree).</summary>
    public const string FinishTag = "finish";

    /// <summary>The failure a repeated finish variant carries while a different admitted variant is available.</summary>
    public const string VariantRepeatFailure = "finish-variant-repeat";

    /// <summary>The failure a finish whose landing place already happened this scene carries while another place is available.</summary>
    public const string PlaceRepeatFailure = "finish-place-repeat";

    /// <summary>True for a storylet of the finish family.</summary>
    public static bool IsFinish(StoryletEntry entry)
        => entry.Payload.Tags.Contains(FinishTag, StringComparer.Ordinal);

    /// <summary>
    /// The finish's variant identity (<c>act|willingness</c>), read from the storylet's own planned <c>finish</c> effect,
    /// or null when the storylet plans no finish (a malformed entry is named by the catalog validator, not here).
    /// </summary>
    public static string? VariantKey(StoryletEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var fields = PlannedFinishFields(entry.Payload.Effects);
        if (fields is null
            || !fields.TryGetValue("act", out var act)
            || !fields.TryGetValue("willingness", out var willingness))
        {
            return null;
        }

        var actValue = LiteralString(act);
        var willingnessValue = LiteralString(willingness);
        return actValue is null || willingnessValue is null ? null : actValue + "|" + willingnessValue;
    }

    /// <summary>
    /// The landing place the storylet's planned <c>finish</c> effect will record under the given state and role bindings.
    /// The generated effect chooses the place from the scene's finish count, so this evaluates the same expression the
    /// commit will; it returns null when the storylet plans no place.
    /// </summary>
    public static string? PlannedPlace(
        StoryletEntry entry,
        ICelState state,
        IReadOnlyDictionary<string, object> bindings)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(bindings);

        var fields = PlannedFinishFields(entry.Payload.Effects);
        if (fields is null || !fields.TryGetValue("place", out var place))
        {
            return null;
        }

        var value = CelEvaluator.Evaluate(place, state, bindings);
        return value as string;
    }

    /// <summary>The convenience form for a role-binding map of strings (the selector's and the plan's shape).</summary>
    public static string? PlannedPlace(
        StoryletEntry entry,
        ICelState state,
        IReadOnlyDictionary<string, string> bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);

        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        foreach (var pair in bindings)
        {
            values[pair.Key] = pair.Value;
        }

        return PlannedPlace(entry, state, values);
    }

    /// <summary>The variant key a committed finish fact carries (<c>act|willingness</c>), or null when it names neither.</summary>
    public static string? VariantKey(DreamGenClone.Domain.RolePlay.Drama.State.Fact fact)
    {
        ArgumentNullException.ThrowIfNull(fact);

        if (!string.Equals(fact.FactTypeId, "finish", StringComparison.Ordinal)
            || !fact.Args.TryGetValue("act", out var act)
            || !fact.Args.TryGetValue("willingness", out var willingness))
        {
            return null;
        }

        return act is string actValue && willingness is string willingnessValue
            ? actValue + "|" + willingnessValue
            : null;
    }

    /// <summary>The landing place a committed finish fact recorded, or null.</summary>
    public static string? Place(DreamGenClone.Domain.RolePlay.Drama.State.Fact fact)
    {
        ArgumentNullException.ThrowIfNull(fact);
        return fact.Args.TryGetValue("place", out var place) && place is string value ? value : null;
    }

    /// <summary>The args of the storylet's one planned <c>finish</c> effect, or null when it has none.</summary>
    private static SortedDictionary<string, CelExpression>? PlannedFinishFields(IReadOnlyList<string> effects)
    {
        foreach (var source in effects)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                continue;
            }

            if (CelParser.Parse(source) is not CelCall call
                || call.Target is not CelIdentifier name
                || !string.Equals(name.Name, "fact", StringComparison.Ordinal)
                || call.Arguments.Count < 2
                || call.Arguments[0].Value is not CelString factType
                || !string.Equals(factType.Value, "finish", StringComparison.Ordinal)
                || call.Arguments[1].Value is not CelObject args)
            {
                continue;
            }

            var fields = new SortedDictionary<string, CelExpression>(StringComparer.Ordinal);
            foreach (var field in args.Fields)
            {
                fields[field.Name] = field.Value;
            }

            return fields;
        }

        return null;
    }

    private static string? LiteralString(CelExpression expression)
        => expression is CelString text ? text.Value : null;
}
