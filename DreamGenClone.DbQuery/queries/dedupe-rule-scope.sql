-- Scope of the provenance-dedupe rule on the live data: rows, distinct contributions, duplicate groups,
-- and the events whose Source lines collapse.
WITH groups AS (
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
        COUNT(*) AS RowCount
    FROM RPThemeSemanticEventMappings
    GROUP BY EventId, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey, SortOrder, Description
)
SELECT
    (SELECT COUNT(*) FROM RPThemeSemanticEventMappings)                     AS EventMappingRows,
    (SELECT COUNT(*) FROM groups)                                           AS DistinctContributions,
    (SELECT COUNT(*) FROM groups WHERE RowCount > 1)                        AS DuplicateGroups,
    (SELECT SUM(RowCount) FROM groups WHERE RowCount > 1)                   AS RowsInsideDuplicateGroups,
    (SELECT COUNT(DISTINCT EventId) FROM groups WHERE RowCount > 1)         AS FactTypesAffected;
