SELECT r.ThemeId, r.FromPhase, r.ToPhase, r.MetricKey, r.Comparator, r.Threshold, r.SortOrder
FROM RPThemeNarrativeGateRules r
ORDER BY r.ThemeId, r.FromPhase, r.SortOrder;