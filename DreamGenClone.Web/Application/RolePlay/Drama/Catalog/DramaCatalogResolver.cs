using System.Text.Json;
using DreamGenClone.Application.Abstractions;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Web.Application.RolePlay.Drama.Events;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Catalog;

/// <summary>
/// B-170 DATA-MODEL section 2.1 (scope inheritance, A-20): resolves one <c>(kind, entryId)</c> for a scenario by
/// querying the <c>Global</c> scope and the <c>Scenario:&lt;scenarioId&gt;</c> scope. The scenario entry wins when it
/// exists; otherwise the Global entry wins. Every resolution emits <c>DramaConfigResolved</c> (DATA-MODEL section 13)
/// recording the winning entry and its source. Missing in both scopes fails fast with <c>DRAMA-CFG-001</c>.
/// </summary>
public sealed class DramaCatalogResolver : IDramaCatalogResolver
{
    private const string GlobalScope = "Global";

    private readonly IDramaCatalogStore _store;
    private readonly IRolePlayDebugEventSink _debugEvents;

    public DramaCatalogResolver(IDramaCatalogStore store, IRolePlayDebugEventSink debugEvents)
    {
        _store = store;
        _debugEvents = debugEvents;
    }

    public async Task<ResolvedDramaCatalogEntry> ResolveAsync(
        string kind,
        string entryId,
        string scenarioId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(kind))
            throw new ArgumentException("Kind is required.", nameof(kind));
        if (string.IsNullOrWhiteSpace(entryId))
            throw new ArgumentException("EntryId is required.", nameof(entryId));
        if (string.IsNullOrWhiteSpace(scenarioId))
            throw new ArgumentException("ScenarioId is required.", nameof(scenarioId));

        var scenarioScope = "Scenario:" + scenarioId;

        var globalEntries = await _store.QueryAsync(kind, GlobalScope, DramaCatalogStatus.Active, cancellationToken);
        var scenarioEntries = await _store.QueryAsync(kind, scenarioScope, DramaCatalogStatus.Active, cancellationToken);

        var globalEntry = FindEntry(globalEntries, entryId);
        var scenarioEntry = FindEntry(scenarioEntries, entryId);

        DramaCatalogEntry winning;
        DramaCatalogSource source;
        if (scenarioEntry is not null)
        {
            winning = scenarioEntry;
            source = DramaCatalogSource.Scenario;
        }
        else if (globalEntry is not null)
        {
            winning = globalEntry;
            source = DramaCatalogSource.Global;
        }
        else
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-001",
                $"Required catalog entry is missing: Kind='{kind}', EntryId='{entryId}' (looked in scope 'Global' and '{scenarioScope}').");
        }

        await _debugEvents.WriteAsync(
            DramaDebugEvents.ConfigResolvedEvent(
                scenarioId,
                winning.Kind,
                winning.EntryId,
                winning.Version,
                winning.Scope,
                source.ToString()),
            cancellationToken);

        return new ResolvedDramaCatalogEntry(winning, source);
    }

    private static DramaCatalogEntry? FindEntry(IReadOnlyList<DramaCatalogEntry> entries, string entryId)
    {
        foreach (var entry in entries)
        {
            if (string.Equals(entry.EntryId, entryId, StringComparison.Ordinal))
            {
                return entry;
            }
        }

        return null;
    }
}
