-- The stored prompt/reasoning text for one interaction across the session payloads; {{id}} = interaction GUID.
-- Find the interaction id and sizes first with rp-session-prompts.sql ({{id}} = session GUID).
SELECT s.Id AS SessionId,
       json_extract(j.value, '$.id') AS InteractionId,
       json_extract(j.value, '$.createdAt') AS CreatedAt,
       json_extract(j.value, '$.role') AS Role,
       json_extract(j.value, '$.actorName') AS ActorName,
       json_extract(j.value, '$.promptText') AS PromptText,
       json_extract(j.value, '$.reasoningContent') AS ReasoningContent
FROM Sessions s, json_each(s.PayloadJson, '$.interactions') j
WHERE json_extract(j.value, '$.id') = '{{id}}';
