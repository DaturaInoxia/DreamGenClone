-- Per-interaction prompt/reasoning sizes from Sessions.PayloadJson.interactions; {{id}} = session GUID.
SELECT j.key AS InteractionIndex,
       json_extract(j.value, '$.id') AS InteractionId,
       json_extract(j.value, '$.createdAt') AS CreatedAt,
       json_extract(j.value, '$.role') AS Role,
       json_extract(j.value, '$.actorName') AS ActorName,
       length(COALESCE(json_extract(j.value, '$.content'), '')) AS ContentChars,
       length(COALESCE(json_extract(j.value, '$.promptText'), '')) AS PromptChars,
       length(COALESCE(json_extract(j.value, '$.reasoningContent'), '')) AS ReasoningChars
FROM Sessions s, json_each(s.PayloadJson, '$.interactions') j
WHERE s.Id = '{{id}}'
ORDER BY CAST(j.key AS INTEGER);
