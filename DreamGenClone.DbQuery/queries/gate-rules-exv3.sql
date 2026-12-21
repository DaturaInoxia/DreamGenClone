SELECT FromPhase, ToPhase, MetricKey, Comparator, Threshold, SortOrder
FROM RPThemeNarrativeGateRules
WHERE ThemeId = 'exhibitionism-v3' AND ((FromPhase = 'Climax' AND ToPhase = 'Reset') OR (FromPhase = 'Reset' AND ToPhase = 'BuildUp'))
ORDER BY FromPhase, SortOrder;