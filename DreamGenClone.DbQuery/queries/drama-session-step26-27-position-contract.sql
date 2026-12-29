-- Selected position contracts for steps 26 and 27 ({{id}} = session GUID).
SELECT StepIndex, Attempt,
       json_extract(PlanJson, '$.positions[0].agentId') AS agentId,
       json_extract(PlanJson, '$.positions[0].contract') AS contract
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex IN (26, 27)
ORDER BY StepIndex, Attempt;
