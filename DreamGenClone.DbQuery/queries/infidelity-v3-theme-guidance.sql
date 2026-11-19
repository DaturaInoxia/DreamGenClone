-- Is the owning theme still configured to require an encounter-completed mapping? The legacy engine
-- fails fast only for a theme whose phase guidance carries [ClimaxMode:multi-encounter] or
-- [Aftermath:husband-contrast] (RolePlayEngineService.VerifyEncounterCompletedMapping).
SELECT t.Id, t.Label, t.IsEnabled, g.Phase, g.GuidanceText
FROM RPThemes t
LEFT JOIN RPThemePhaseGuidance g ON g.ThemeId = t.Id
WHERE t.Id = 'infidelity-brief-disappearance-v3'
ORDER BY g.Phase;
