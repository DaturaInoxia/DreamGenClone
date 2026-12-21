SELECT json_extract(value, '$.id') AS Id, json_extract(value, '$.label') AS Label
FROM DramaSessions, json_each(json_extract(ResolvedSetupJson, '$.locations'))
WHERE SessionId = '{{id}}';
