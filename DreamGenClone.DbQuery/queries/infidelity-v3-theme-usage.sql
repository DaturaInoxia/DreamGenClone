-- Live-usage census for the theme that owns the suspect mapping. Zero rows means no session has ever
-- selected it; any rows mean the legacy engine's encounter-completed guard is reachable for real sessions.
SELECT 'RolePlayV2ThemeTrackerMeta.primary' AS Usage, COUNT(*) AS Sessions
FROM RolePlayV2ThemeTrackerMeta WHERE PrimaryThemeId = 'infidelity-brief-disappearance-v3'
UNION ALL
SELECT 'RolePlayV2ThemeTrackerMeta.secondary', COUNT(*)
FROM RolePlayV2ThemeTrackerMeta WHERE SecondaryThemeId = 'infidelity-brief-disappearance-v3'
UNION ALL
SELECT 'RolePlayV2ThemeScores', COUNT(*)
FROM RolePlayV2ThemeScores WHERE ThemeId = 'infidelity-brief-disappearance-v3'
UNION ALL
SELECT 'RPThemeProfileThemeAssignments', COUNT(*)
FROM RPThemeProfileThemeAssignments WHERE ThemeId = 'infidelity-brief-disappearance-v3';
