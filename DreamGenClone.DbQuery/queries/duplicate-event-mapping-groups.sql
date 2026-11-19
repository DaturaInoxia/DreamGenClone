-- All event-mapping row groups that are column-identical apart from Id/ThemeId. Each group is what
-- the converter will cite on one ## Source line after the dedupe rule lands.
SELECT
    EventId,
    Direction,
    Delta,
    ConfidenceMin,
    ConfidenceMax,
    ReasonCode,
    AttributionKey,
    SortOrder,
    Description,
    COUNT(*)        AS RowCount,
    group_concat(Id, ',') AS RowIds
FROM RPThemeSemanticEventMappings
GROUP BY EventId, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey, SortOrder, Description
HAVING COUNT(*) > 1
ORDER BY EventId;
