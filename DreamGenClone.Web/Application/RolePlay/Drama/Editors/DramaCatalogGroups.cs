using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Editors;

/// <summary>
/// B-170 EDITORS-S2 section 2: the catalog's kind tabs. The groups are static data so the catalog page and its tests agree
/// on which kinds exist and in which group they are listed; every guided-editor kind appears exactly once.
/// <para>
/// <see cref="CatalogKinds.ScenarioSetup"/> is deliberately absent; a scenario's setup is edited by the scenario editor's
/// Drama card (T-S2-54), not from the catalog, so listing it here would offer a second authoring path for the same entry.
/// </para>
/// </summary>
public sealed record DramaCatalogGroup(string Id, string Title, IReadOnlyList<string> Kinds);

/// <summary>B-170 EDITORS-S2 section 2: the four catalog groups and their kinds, in reading order.</summary>
public static class DramaCatalogGroups
{
    /// <summary>The group id of the situation kinds (storylets, recognizers, reasons, tendencies).</summary>
    public const string Story = "story";

    /// <summary>The group id of the character, origin, click, and genesis kinds.</summary>
    public const string People = "people";

    /// <summary>The group id of the world, timeline, tempo, rung, and style kinds.</summary>
    public const string World = "world";

    /// <summary>The group id of the registry, rule, verifier, engine, vocabulary, and role kinds.</summary>
    public const string Rules = "rules";

    private static readonly IReadOnlyList<DramaCatalogGroup> Groups = Build();

    /// <summary>Every group, in reading order (Story, People, World, Rules).</summary>
    public static IReadOnlyList<DramaCatalogGroup> All => Groups;

    /// <summary>The kind the bare <c>/drama/catalog</c> route opens: the first kind of the first group.</summary>
    public static string FirstKind => Groups[0].Kinds[0];

    /// <summary>True when <paramref name="kind"/> is listed in exactly one group.</summary>
    public static bool ContainsKind(string kind)
    {
        foreach (var group in Groups)
        {
            if (group.Kinds.Contains(kind, StringComparer.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The group that lists <paramref name="kind"/>; a kind no group lists is a configuration error.</summary>
    public static DramaCatalogGroup ForKind(string kind)
    {
        ArgumentNullException.ThrowIfNull(kind);

        foreach (var group in Groups)
        {
            if (group.Kinds.Contains(kind, StringComparer.Ordinal))
            {
                return group;
            }
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-002",
            $"Kind='{kind}': no catalog group lists this kind; the catalog page cannot show it.");
    }

    /// <summary>Every kind the catalog lists.</summary>
    public static IReadOnlyList<string> Kinds()
    {
        var kinds = new List<string>();
        foreach (var group in Groups)
        {
            kinds.AddRange(group.Kinds);
        }

        return kinds;
    }

    private static IReadOnlyList<DramaCatalogGroup> Build() =>
    [
        new(
            Story,
            "Story",
            [
                CatalogKinds.Storylet,
                CatalogKinds.ArcRecognizer,
                CatalogKinds.ReasonDefinition,
                CatalogKinds.TendencyBundle,
            ]),
        new(
            People,
            "People",
            [
                CatalogKinds.CharacterPreset,
                CatalogKinds.CharacterDefinition,
                CatalogKinds.OriginType,
                CatalogKinds.CompatibilityRule,
                CatalogKinds.GenesisRule,
            ]),
        new(
            World,
            "World",
            [
                CatalogKinds.TimeframeProfile,
                CatalogKinds.TempoBounds,
                // S2: the pacing table sits with the other world/engine tunables (it is a Global kind with no storylet).
                CatalogKinds.PacingBudget,
                // D-142: the scene-kind table sits beside it — the other Global table the brief reads.
                CatalogKinds.ActSituation,
                // D-379B: the budget policy's matrix cells and the per-kind packets that select them.
                CatalogKinds.ActBudgetPolicy,
                CatalogKinds.ActBudgetPolicyPacket,
                CatalogKinds.IntensityRung,
                CatalogKinds.WritingStyle,
            ]),
        new(
            Rules,
            "Rules",
            [
                CatalogKinds.DimensionDefinition,
                CatalogKinds.FactType,
                CatalogKinds.DriftRule,
                CatalogKinds.BoundaryRule,
                CatalogKinds.VerifierPolicy,
                CatalogKinds.EngineSettings,
                CatalogKinds.Vocabulary,
                CatalogKinds.RoleDefinition,
            ]),
    ];
}
