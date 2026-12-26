-- Per-position private text for steps 9-11 of session 0bbe28ed ({{id}} = session GUID).
SELECT s.StepIndex,
       json_extract(p.value, '$.agentId') AS agentId,
       json_extract(p.value, '$.private') AS privateText
FROM DramaSteps s,
     json_each(s.RendersJson, '$.positions') p
WHERE s.SessionId = '{{id}}'
  AND s.StepIndex BETWEEN 9 AND 12
  AND s.Status = 'Committed'
ORDER BY s.StepIndex, agentId;
