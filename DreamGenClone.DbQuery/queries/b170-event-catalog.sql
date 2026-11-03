SELECT EventId,
       COUNT(*) AS Mappings,
       COUNT(DISTINCT ThemeId) AS Themes,
       max(substr(Description, 1, 120)) AS DescriptionSample
FROM RPThemeSemanticEventMappings
GROUP BY EventId
ORDER BY EventId
