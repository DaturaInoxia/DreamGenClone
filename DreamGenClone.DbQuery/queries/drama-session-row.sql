-- One Drama session's lifecycle row: pinned catalog, head step, seed, scenario, timestamps.
SELECT SessionId, ScenarioId, Status, SeedValue, HeadStepIndex, ProjectionStepIndex,
       CreatedUtc, UpdatedUtc,
       json_extract(PinnedCatalogJson, '$.packId')               AS pinnedPackId,
       json_extract(PinnedCatalogJson, '$.packVersion')          AS pinnedPackVersion,
       substr(json_extract(PinnedCatalogJson, '$.packHash'), 1, 16) AS pinnedPackHash,
       length(SettingsJson)   AS settingsLen,
       length(ResolvedSetupJson) AS setupLen
FROM DramaSessions
WHERE SessionId = '{{id}}';
