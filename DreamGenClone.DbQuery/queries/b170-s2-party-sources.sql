SELECT 'theme-preference-columns' AS Kind, p.name AS Id, p.type AS Name, '' AS Detail
FROM pragma_table_info('ThemePreferences') p
UNION ALL
SELECT 'event', e.EventId, COUNT(*) || ' mappings / ' || COUNT(DISTINCT e.ThemeId) || ' themes',
       max(CASE WHEN e.ThemeId IN ('infidelity-brief-disappearance', 'infidelity-brief-disappearance-v2', 'infidelity-brief-disappearance-v3',
                                    'infidelity-public-facade-v3', 'infidelity-public-facade-v4', 'infidelity-public-facade-exhibition',
                                    'infidelity-public-discovery', 'ntr-open-world') THEN 'party' ELSE '' END)
FROM RPThemeSemanticEventMappings e
GROUP BY e.EventId
UNION ALL
SELECT 'party-theme-notes', n.ThemeId, n.Section, COUNT(*)
FROM RPThemeAIGuidanceNotes n
WHERE n.ThemeId IN ('infidelity-brief-disappearance', 'infidelity-brief-disappearance-v2', 'infidelity-brief-disappearance-v3',
                    'infidelity-public-facade-v3', 'infidelity-public-facade-v4', 'infidelity-public-facade-exhibition',
                    'infidelity-public-discovery', 'ntr-open-world')
GROUP BY n.ThemeId, n.Section
UNION ALL
SELECT 'party-theme-guidance', g.ThemeId, g.Phase, COUNT(*)
FROM RPThemePhaseGuidance g
WHERE g.ThemeId IN ('infidelity-brief-disappearance', 'infidelity-brief-disappearance-v2', 'infidelity-brief-disappearance-v3',
                    'infidelity-public-facade-v3', 'infidelity-public-facade-v4', 'infidelity-public-facade-exhibition',
                    'infidelity-public-discovery', 'ntr-open-world')
GROUP BY g.ThemeId, g.Phase
