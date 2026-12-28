-- Inspect agentDirection and encounterFrame from PlanJson for steps 3-6 and 14-17 ({{id}} = session GUID).
SELECT StepIndex,
       Attempt,
       Status,
       json_extract(PlanJson, '$.storyletId') AS storyletId,
       json_extract(PlanJson, '$.encounterFrame.durationIntent') AS durationIntent,
       json_extract(PlanJson, '$.encounterFrame.actBudget') AS actBudget,
       json_extract(PlanJson, '$.encounterFrame.policyId') AS policyId,
       json_extract(PlanJson, '$.agentDirection.proposals') AS proposals,
       json_extract(PlanJson, '$.agentDirection.blocked') AS blocked
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex IN (3, 4, 5, 6, 14, 15, 16, 17)
  AND Status = 'Committed'
ORDER BY StepIndex;
