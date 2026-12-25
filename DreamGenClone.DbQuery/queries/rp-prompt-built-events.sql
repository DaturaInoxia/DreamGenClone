-- Every PromptBuilt event for a session (metadata, not the prompt text); {{id}} = session GUID.
-- Read one full prompt with rp-prompt-built-prompt.sql and the Id shown here.
SELECT Id, CreatedUtc, InteractionId, Summary,
       json_extract(MetadataJson, '$.promptLength') AS PromptLengthField,
       length(json_extract(MetadataJson, '$.prompt')) AS PromptChars
FROM RolePlayDebugEvents
WHERE SessionId = '{{id}}' AND EventKind = 'PromptBuilt'
ORDER BY CreatedUtc, Id;
