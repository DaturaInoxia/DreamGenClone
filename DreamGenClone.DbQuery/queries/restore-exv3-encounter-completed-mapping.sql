-- UNDO of the targeted delete: restore the exact row from the reversible backup table.
-- Inserted from the backup copy, never re-typed, so every column round-trips byte-for-byte.
INSERT INTO RPThemeSemanticEventMappings
    (Id, ThemeId, EventId, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey,
     Description, SortOrder)
SELECT
    Id, ThemeId, EventId, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey,
    Description, SortOrder
FROM _RPThemeSemanticEventMappingsBackup
WHERE Id = 'exv3-semencountercompleted';
