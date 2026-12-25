-- One full stored prompt from RolePlayDebugEvents (MetadataJson.prompt); {{id}} = event Id from rp-prompt-built-events.sql.
SELECT Id, CreatedUtc, Summary, json_extract(MetadataJson, '$.prompt') AS Prompt
FROM RolePlayDebugEvents
WHERE Id = '{{id}}';
