-- Top-level keys of a Drama session's settings and resolved setup JSON.
SELECT 'settings' AS source,
       j.key,
       substr(CAST(j.value AS TEXT), 1, 200) AS value_head
FROM DramaSessions s,
     json_each(s.SettingsJson) j
WHERE s.SessionId = '{{id}}'
UNION ALL
SELECT 'resolved',
       j.key,
       substr(CAST(j.value AS TEXT), 1, 200) AS value_head
FROM DramaSessions s,
     json_each(s.ResolvedSetupJson) j
WHERE s.SessionId = '{{id}}'
ORDER BY source, key;
