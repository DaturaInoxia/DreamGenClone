-- The legacy engine's precondition, expressed as the predicate it runs: a theme-scoped
-- encounter-completed mapping must exist for the theme that carries the multi-encounter markers.
SELECT
    m.ThemeId,
    COUNT(*) AS EncounterCompletedMappings,
    CASE WHEN COUNT(*) > 0 THEN 'PASS: legacy precondition holds' ELSE 'FAIL: legacy guard would throw' END AS LegacyGuard
FROM RPThemeSemanticEventMappings m
WHERE m.ThemeId = 'infidelity-brief-disappearance-v3'
  AND lower(m.EventId) = 'encounter-completed'
GROUP BY m.ThemeId;
