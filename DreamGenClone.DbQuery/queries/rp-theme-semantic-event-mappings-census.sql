-- Before/after census of RPThemeSemanticEventMappings: total row count plus the whole table, so a
-- targeted delete can be shown to have removed exactly one row and changed no other.
SELECT Id, ThemeId, EventId, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey,
       SortOrder, Description
FROM RPThemeSemanticEventMappings
ORDER BY Id;
