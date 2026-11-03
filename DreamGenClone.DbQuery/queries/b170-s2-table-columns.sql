SELECT m.name AS TableName, p.name AS ColumnName, p.type AS ColumnType
FROM sqlite_master m, pragma_table_info(m.name) p
WHERE m.type = 'table'
  AND (m.name IN ('ToneProfiles', 'StyleProfiles', 'PhaseRuleOfThumb', 'ClimaxBeatEntries', 'RoleDefinitions',
                  'ThemeCatalog', 'ScenarioEngineSettings', 'Templates', 'CharacterProfiles', 'Scenarios')
       OR m.name LIKE 'RPThemeProfile%')
ORDER BY m.name, p.cid
