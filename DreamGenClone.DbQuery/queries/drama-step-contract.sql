-- Plan contract/staging fields for a step window.
-- {{id}} = Drama session GUID.
SELECT s.StepIndex,
       json_extract(p.value, '$.contract') AS contract,
       json_extract(p.value, '$.staging') AS staging,
       json_extract(p.value, '$.agentId') AS agent
FROM DramaSteps s, json_each(json_extract(s.PlanJson, '$.positions')) p
WHERE s.SessionId = '{{id}}' AND s.Attempt = 1 AND s.StepIndex IN (6, 7)
ORDER BY s.StepIndex;