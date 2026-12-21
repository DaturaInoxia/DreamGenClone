-- Copy the single stale row. Targeted by primary key, never by wildcard.
INSERT INTO _RPThemeSemanticEventMappingsBackup
    (Id, ThemeId, EventId, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey,
     SortOrder, Description, BackedUpUtc, BackupReason)
SELECT
    Id, ThemeId, EventId, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey,
    SortOrder, Description, datetime('now'),
    'stale duplicate of exv2-semencountercompleted (same event, same values, no stat rows); removed so the regenerated drama pack is faithful to the dev DB'
FROM RPThemeSemanticEventMappings
WHERE Id = 'exv3-semencountercompleted';
