-- Reversible backup for the hand-repair that is being undone. Mirrors every source column so the
-- restore is a plain INSERT ... SELECT, plus the time and reason the copy was taken.
CREATE TABLE IF NOT EXISTS _RPThemeSemanticEventMappingsBackup (
    Id             TEXT    NOT NULL,
    ThemeId        TEXT    NOT NULL,
    EventId        TEXT    NOT NULL,
    Direction      TEXT    NOT NULL,
    Delta          REAL    NOT NULL,
    ConfidenceMin  REAL    NOT NULL,
    ConfidenceMax  REAL    NOT NULL,
    ReasonCode     TEXT    NOT NULL,
    AttributionKey TEXT    NOT NULL,
    SortOrder      INTEGER NOT NULL,
    Description    TEXT    NOT NULL,
    BackedUpUtc    TEXT    NOT NULL,
    BackupReason   TEXT    NOT NULL,
    PRIMARY KEY (Id)
);
