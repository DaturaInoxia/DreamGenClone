using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Web.Application.RolePlay.Drama.Orchestration;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

/// <summary>
/// D-619 (the writer's relationship origin context): the shared scene writer gets the present cast's seeded dyad origins
/// in public, writer-facing words - an old friendship, a first meeting, a work acquaintance - so it cannot present old
/// friends as strangers or stage an introduction the state says never happened. Only the pinned <c>OriginType</c>'s title
/// and its authored <c>writerNote</c> are rendered; the technical description ("B-193 section 5 ...") is never shown, and
/// no fact, belief or body knowledge from the state is included.
/// </summary>
public static class RelationshipContext
{
    /// <summary>The diagnostic code a present origin pair with no writer note fails with.</summary>
    public const string MissingWriterNoteCode = "DRAMA-CFG-001";

    /// <summary>
    /// One line per unordered pair with a committed <c>OriginTypeId</c> where both agents are present:
    /// <c>- A and B — &lt;Title&gt;: &lt;WriterNote&gt;</c>. The two directed dyad rows for the same pair dedupe to one line.
    /// Null when the catalog carries no origin map (a fixture) or no present pair has an origin. A present origin pair
    /// whose origin has no pinned writer note fails loudly with <see cref="MissingWriterNoteCode"/> - there is no
    /// technical-description fallback.
    /// </summary>
    public static string? Build(
        DramaStepCatalog catalog,
        DramaState state,
        IReadOnlyList<PresentAgent> present)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(present);

        // A catalog without the origin map is a fixture that pins no origins: no section, never an invented one. An
        // EMPTY map is different: a real catalog with a present origin pair and no entry for it fails loudly below.
        if (catalog.OriginWriterNotes is not { } origins || present.Count == 0)
        {
            return null;
        }

        var order = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var names = new SortedDictionary<string, string>(StringComparer.Ordinal);
        for (var index = 0; index < present.Count; index++)
        {
            order[present[index].AgentId] = index;
            names[present[index].AgentId] = present[index].DisplayName;
        }

        var pairs = new SortedDictionary<string, (string First, string Second, string OriginId)>(StringComparer.Ordinal);
        foreach (var dyad in state.Dyads.Values)
        {
            if (dyad.OriginTypeId is not { Length: > 0 } originId
                || string.Equals(dyad.A, dyad.B, StringComparison.Ordinal)
                || !order.ContainsKey(dyad.A)
                || !order.ContainsKey(dyad.B))
            {
                continue;
            }

            var first = dyad.A;
            var second = dyad.B;
            if (order[second] < order[first])
            {
                (first, second) = (second, first);
            }

            // The same unordered pair has two directed rows in state; one relationship line is enough.
            var key = string.CompareOrdinal(first, second) <= 0
                ? first + "\u0000" + second
                : second + "\u0000" + first;
            if (!pairs.ContainsKey(key))
            {
                pairs[key] = (first, second, originId);
            }
        }

        if (pairs.Count == 0)
        {
            return null;
        }

        var lines = new List<string>(pairs.Count);
        foreach (var pair in pairs.Values
            .OrderBy(candidate => order[candidate.First])
            .ThenBy(candidate => order[candidate.Second]))
        {
            if (!origins.TryGetValue(pair.OriginId, out var origin))
            {
                throw new DramaConfigurationException(
                    MissingWriterNoteCode,
                    $"Present pair '{names[pair.First]}' and '{names[pair.Second]}' has origin "
                    + $"'{pair.OriginId}', but no pinned {CatalogKinds.OriginType} entry carries its writer note. The "
                    + "shared scene writer needs the public relationship note; there is no technical-description "
                    + "fallback (D-619).");
            }

            if (string.IsNullOrWhiteSpace(origin.Title) || string.IsNullOrWhiteSpace(origin.WriterNote))
            {
                throw new DramaConfigurationException(
                    MissingWriterNoteCode,
                    $"Present pair '{names[pair.First]}' and '{names[pair.Second]}' has origin '{pair.OriginId}', but "
                    + $"its pinned {CatalogKinds.OriginType} entry has no title or writer note. The shared scene writer "
                    + "needs the public relationship note; there is no technical-description fallback (D-619).");
            }

            lines.Add($"- {names[pair.First]} and {names[pair.Second]} \u2014 {origin.Title.Trim()}: "
                + $"{origin.WriterNote.Trim()}");
        }

        return string.Join("\n", lines);
    }
}
