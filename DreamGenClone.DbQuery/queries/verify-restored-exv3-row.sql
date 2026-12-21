-- Column-by-column comparison of the restored live row against its backup copy. Every column must
-- agree; a NULL in any comparison column flags a mismatch.
SELECT
    live.Id,
    (live.ThemeId        = bak.ThemeId)        AS ThemeIdSame,
    (live.EventId        = bak.EventId)        AS EventIdSame,
    (live.Direction      = bak.Direction)      AS DirectionSame,
    (live.Delta          = bak.Delta)          AS DeltaSame,
    (live.ConfidenceMin  = bak.ConfidenceMin)  AS ConfidenceMinSame,
    (live.ConfidenceMax  = bak.ConfidenceMax)  AS ConfidenceMaxSame,
    (live.ReasonCode     = bak.ReasonCode)     AS ReasonCodeSame,
    (live.AttributionKey = bak.AttributionKey) AS AttributionKeySame,
    (live.SortOrder      = bak.SortOrder)      AS SortOrderSame,
    (live.Description    = bak.Description)    AS DescriptionSame
FROM RPThemeSemanticEventMappings live
JOIN _RPThemeSemanticEventMappingsBackup bak ON bak.Id = live.Id
WHERE live.Id = 'exv3-semencountercompleted';
