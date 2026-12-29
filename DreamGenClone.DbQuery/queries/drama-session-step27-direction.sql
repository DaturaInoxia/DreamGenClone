-- Agent direction of step 27 attempt 1 ({{id}} = session GUID).
SELECT StepIndex, Attempt,
       json_extract(PlanJson, '$.agentDirection.chosenAgentId') AS chosen,
       json_extract(PlanJson, '$.agentDirection.note') AS note,
       json_extract(PlanJson, '$.agentDirection.blocked') AS blocked,
       json_extract(PlanJson, '$.agentDirection.proposals') AS proposals
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex = 27 AND Attempt = 1;
