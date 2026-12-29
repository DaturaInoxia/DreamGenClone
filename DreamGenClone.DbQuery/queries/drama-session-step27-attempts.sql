-- Step 27 attempts of session 9aed5daa ({{id}} = session GUID): storylet, status, plan contract summary.
SELECT StepIndex, Attempt, Status,
       json_extract(PlanJson, '$.storyletId') AS storylet,
       json_extract(PlanJson, '$.brief.actKind') AS actKind,
       json_extract(PlanJson, '$.agentDirection.chosenAgentId') AS chosen,
       json_extract(PlanJson, '$.agentDirection.proposals') AS proposals
FROM DramaSteps
WHERE SessionId = '{{id}}' AND StepIndex = 27
ORDER BY Attempt;
