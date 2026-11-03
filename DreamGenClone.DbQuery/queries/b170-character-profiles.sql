SELECT TargetRole, Name,
       substr(Description, 1, 120) AS DescriptionHead,
       substr(CharacterStatsJson, 1, 120) AS StatsHead,
       length(EncounterStatsJson) AS EncounterStatsChars
FROM CharacterProfiles
ORDER BY TargetRole, Name
