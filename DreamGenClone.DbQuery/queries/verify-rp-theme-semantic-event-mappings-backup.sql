SELECT Id, ThemeId, EventId, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode,
       AttributionKey, SortOrder, Description, BackedUpUtc, BackupReason
FROM _RPThemeSemanticEventMappingsBackup
ORDER BY Id;
