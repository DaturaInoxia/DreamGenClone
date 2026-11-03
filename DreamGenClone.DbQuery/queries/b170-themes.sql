SELECT t.Id, t.Label, t.IsEnabled,
       substr(t.Description, 1, 140) AS DescriptionHead,
       (SELECT COUNT(*) FROM RPThemePhaseGuidance g WHERE g.ThemeId = t.Id) AS PhaseRows,
       (SELECT COUNT(*) FROM RPThemeAIGuidanceNotes n WHERE n.ThemeId = t.Id) AS AiNotes,
       (SELECT COUNT(*) FROM RPThemeKeywords k WHERE k.ThemeId = t.Id) AS Keywords
FROM RPThemes t
ORDER BY t.Id
