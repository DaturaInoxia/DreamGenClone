-- Provenance of the suspect row next to the mapping it duplicates. Every column except ThemeId must
-- match the surviving row for the row to be a duplicate rather than content.
SELECT
    'exv3-semencountercompleted' AS Row,
    Id, ThemeId, EventId, Direction, Delta, ConfidenceMin, ConfidenceMax, ReasonCode, AttributionKey,
    SortOrder, Description
FROM RPThemeSemanticEventMappings
WHERE Id IN ('exv3-semencountercompleted', 'exv2-semencountercompleted')
ORDER BY Id;
