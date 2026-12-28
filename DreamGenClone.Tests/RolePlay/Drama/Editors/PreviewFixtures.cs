using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Tests.RolePlay.Drama.NoScript;
using DreamGenClone.Web.Application.RolePlay.Drama.Editors.Previews;

namespace DreamGenClone.Tests.RolePlay.Drama.Editors;

/// <summary>
/// T-S2-48 fixture: one snapshot of the in-memory Party pack (T-S2-45's fixture) with a catalog-entry projection, so the
/// previews can be exercised over real storylets, recognizers, fact types, and state without a database or a model.
/// </summary>
internal static class PreviewFixtures
{
    internal const ulong Seed = 0xA11CEUL;

    internal const string AttentionStorylet = "becky.seek-attention";
    internal const string AttentionCheck = "crossing";

    /// <summary>
    /// The Party pack as a preview snapshot. <paramref name="beckyAttention"/> changes one dimension so a test can make a
    /// live intention go away without inventing a second fixture.
    /// </summary>
    internal static DramaPreviewSnapshot Snapshot(decimal beckyAttention = 60m)
    {
        var pack = PartyPack.Build();
        var state = WithAttention(pack.InitialState, "becky", beckyAttention);

        return new DramaPreviewSnapshot(
            PartyPack.ScenarioId,
            Seed,
            state,
            pack.Settings,
            pack.LocationPrivacy,
            pack.Setup.Locations,
            pack.Setup,
            new RecentBeatWindow(0m, new HashSet<string>(StringComparer.Ordinal)),
            pack.Timeframe,
            Entries(pack),
            pack.Storylets,
            pack.Recognizers,
            pack.FactTypes,
            pack.BoundaryRules,
            pack.Tendencies,
            pack.Rungs,
            new SortedDictionary<string, TempoBounds>(StringComparer.Ordinal)
            {
                [PartyPack.TempoId] = pack.Tempo,
            },
            Array.Empty<DriftRuleEntry>(),
            PartyPack.TempoId,
            PartyPack.TendencyInfluenceCap,
            pack.AdvanceResponsePolicy,
            DreamGenClone.Tests.RolePlay.Drama.Director.EncounterPolicyResolverTests.Resolver(),
            DramaFixtures.DirectorPolicy(),
            DramaFixtures.PlacementPolicy(),
            DramaFixtures.FinishPolicy(),
            DramaFixtures.PostEncounterPolicy(),
            DramaFixtures.PrivateTargetPolicy(),
            ActSituations: DreamGenClone.Domain.RolePlay.Drama.Director.ActSituationTable.From(
                DramaFixtures.ActSituations().ToDictionary(row => row.Id, row => row.Payload, StringComparer.Ordinal)),
            AwarenessPolicy: DramaFixtures.AwarenessPolicy());
    }

    /// <summary>The pack's seeded entries projected as preview entries, with a title other than the id.</summary>
    internal static IReadOnlyList<DramaPreviewEntry> Entries(PartyPack pack)
    {
        var entries = new List<DramaPreviewEntry>(pack.SeedEntries.Count);
        foreach (var seed in pack.SeedEntries)
        {
            entries.Add(new DramaPreviewEntry(
                seed.Kind,
                seed.EntryId,
                seed.Scope,
                1,
                Title(seed.EntryId),
                JsonSerializer.Serialize(seed.Payload, DramaJson.Options)));
        }

        return entries;
    }

    /// <summary>A display title derived from an id, so a preview that leaks the id into a label is visible in the tests.</summary>
    internal static string Title(string entryId)
    {
        var words = entryId.Replace('.', ' ').Replace('-', ' ');
        return char.ToUpperInvariant(words[0]) + words[1..];
    }

    /// <summary>One more catalog entry in the snapshot (a scenario override or a global copy for the scope tests).</summary>
    internal static DramaPreviewEntry Copy(DramaPreviewSnapshot snapshot, string entryId, string scope, string label, int version)
    {
        foreach (var entry in snapshot.Entries)
        {
            if (string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
            {
                return entry with { Scope = scope, Title = label, Version = version };
            }
        }

        throw new InvalidOperationException($"The snapshot has no entry '{entryId}'.");
    }

    private static DramaState WithAttention(DramaState state, string agentId, decimal attention)
    {
        var agents = new SortedDictionary<string, AgentRuntime>(StringComparer.Ordinal);
        foreach (var pair in state.Agents)
        {
            if (!string.Equals(pair.Key, agentId, StringComparison.Ordinal))
            {
                agents[pair.Key] = pair.Value;
                continue;
            }

            var dims = new SortedDictionary<string, decimal>(pair.Value.Dims, StringComparer.Ordinal)
            {
                ["need.attention"] = attention,
            };

            agents[pair.Key] = pair.Value with { Dims = dims };
        }

        return state with { Agents = agents };
    }
}
