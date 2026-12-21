-- Every legacy semantic mapping row for the encounter-completed fact type, plus the theme-scoped
-- stat mappings that ride the same theme+event pair. A row that carries stat rows is content,
-- not a duplicate, and must not be deleted.
SELECT
    m.Id            AS MappingId,
    m.ThemeId,
    t.Label         AS ThemeLabel,
    m.EventId,
    m.Direction     AS MappingDirection,
    m.Delta         AS MappingDelta,
    m.ReasonCode    AS MappingReasonCode,
    m.AttributionKey,
    m.SortOrder     AS MappingSortOrder,
    s.Id            AS StatMappingId,
    s.TargetStat,
    s.Direction     AS StatDirection,
    s.Delta         AS StatDelta,
    s.ReasonCode    AS StatReasonCode
FROM RPThemeSemanticEventMappings m
LEFT JOIN RPThemes t ON t.Id = m.ThemeId
LEFT JOIN RPThemeSemanticStatMappings s
       ON s.ThemeId = m.ThemeId
      AND lower(s.EventId) = lower(m.EventId)
WHERE lower(m.EventId) = 'encounter-completed'
ORDER BY m.ThemeId, m.Id, s.Id;
