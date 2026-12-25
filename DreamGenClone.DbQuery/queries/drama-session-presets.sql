-- The preset overrides pinned on a Drama session.
SELECT json_extract(SettingsJson, '$.presetOverrides') AS presetOverrides
FROM DramaSessions
WHERE SessionId = '{{id}}';
