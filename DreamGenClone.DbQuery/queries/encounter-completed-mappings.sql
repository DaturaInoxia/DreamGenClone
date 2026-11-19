-- Inspect every RPThemeSemanticEventMappings row for the encounter-completed fact type.
-- Shows the owning theme so a duplicate mapping inside one theme is visible.
SELECT
    m.Id,
    m.ThemeId,
    t.Label       AS ThemeLabel,
    m.EventId,
    m.Direction,
    m.Delta,
    m.ConfidenceMin,
    m.ConfidenceMax,
    m.ReasonCode,
    m.AttributionKey,
    m.Description,
    m.SortOrder
FROM RPThemeSemanticEventMappings m
LEFT JOIN RPThemes t ON t.Id = m.ThemeId
WHERE lower(m.EventId) = 'encounter-completed'
ORDER BY m.ThemeId, m.Id;
