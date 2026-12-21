-- Rows outside the mapping table that reference the stale exv3 mapping id. Non-zero means the
-- mapping is still load-bearing at runtime and must not be deleted.
SELECT 'RolePlayV2SemanticEvents' AS RefTable, COUNT(*) AS RowCount
FROM RolePlayV2SemanticEvents
WHERE MappingId = 'exv3-semencountercompleted'
UNION ALL
SELECT 'RPThemeSemanticEventMappings', COUNT(*)
FROM RPThemeSemanticEventMappings
WHERE Id = 'exv3-semencountercompleted'
UNION ALL
SELECT 'RPThemeSemanticStatMappings', COUNT(*)
FROM RPThemeSemanticStatMappings
WHERE Id = 'exv3-semencountercompleted'
UNION ALL
SELECT 'RolePlayDebugEvents', COUNT(*)
FROM RolePlayDebugEvents
WHERE MetadataJson LIKE '%exv3-semencountercompleted%';
