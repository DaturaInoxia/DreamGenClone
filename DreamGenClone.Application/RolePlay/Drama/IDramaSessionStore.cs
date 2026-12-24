namespace DreamGenClone.Application.RolePlay.Drama;

/// <summary>B-170 DATA-MODEL section 2.3: the session header lifecycle.</summary>
public enum DramaSessionStatus
{
    Genesis,
    Ready,
    Running,
    Completed,
    Failed,
}

/// <summary>B-170 DATA-MODEL section 2.4: whether the genesis seed is still editable.</summary>
public enum GenesisSeedStatus
{
    Draft,
    Accepted,
}

/// <summary>B-170 DATA-MODEL section 2.4: how the genesis draft is produced.</summary>
public enum GenesisSeedMode
{
    Review,
    AutoAccept,
    Interview,
}

/// <summary>B-170 DATA-MODEL section 2.3: the persisted Drama session header.</summary>
/// <param name="CompletionCleared">
/// ENDINGS ARE OFFERED, NOT FORCED (2026-11-22): a resumed <c>Completed</c> session has had its completion record
/// cleared. The journal keeps the committed closing step (history); this flag tells the next step to IGNORE the head
/// state's stale <c>Completion</c> and clear it in its own delta, and it is reset once that step commits. Without it,
/// a fixture/journal whose header record is null beside a head completion could not be told apart from a resume.
/// </param>
public sealed record DramaSessionRecord(
    string SessionId,
    string ScenarioId,
    DramaSessionStatus Status,
    long SeedValue,
    string PinnedCatalogJson,
    string SettingsJson,
    int HeadStepIndex,
    string? HeadStateHash,
    int ProjectionStepIndex,
    string? CompletionJson,
    DateTime CreatedUtc,
    DateTime UpdatedUtc,
    string ResolvedSetupJson = "",
    bool CompletionCleared = false,
    int EngineSchemaVersion = 1);

/// <summary>B-170 DATA-MODEL section 2.4: the persisted genesis seed.</summary>
public sealed record DramaGenesisSeedRecord(
    string SessionId,
    GenesisSeedStatus Status,
    GenesisSeedMode Mode,
    string SeedJson,
    string DiagnosticsJson,
    string? AcceptedBy,
    DateTime? AcceptedUtc,
    string? DerivedFromSessionId,
    DateTime CreatedUtc,
    DateTime UpdatedUtc);

/// <summary>
/// B-170 DATA-MODEL sections 2.3-2.4: persistence for <c>DramaSessions</c> and <c>DramaGenesisSeeds</c>.
/// </summary>
public interface IDramaSessionStore
{
    Task<DramaSessionRecord?> GetSessionAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>Session header upsert; <c>CreatedUtc</c> is preserved on conflict.</summary>
    Task UpsertSessionAsync(DramaSessionRecord session, CancellationToken cancellationToken = default);

    Task<DramaGenesisSeedRecord?> GetSeedAsync(string sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Seed upsert. A <see cref="GenesisSeedStatus.Draft"/> may be replaced until accepted; an
    /// <see cref="GenesisSeedStatus.Accepted"/> seed is immutable and throws
    /// <see cref="InvalidOperationException"/> when any later write attempts to replace it.
    /// </summary>
    Task UpsertSeedAsync(DramaGenesisSeedRecord seed, CancellationToken cancellationToken = default);
}
