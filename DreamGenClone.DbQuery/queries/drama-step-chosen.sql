-- Chosen agent and direction note for one step.
-- {{id}} = Drama session GUID.
SELECT StepIndex,
       json_extract(PlanJson, '$.storyletId') AS storylet,
       json_extract(PlanJson, '$.agentDirection.chosenAgentId') AS chosen,
       json_extract(PlanJson, '$.agentDirection.note') AS note,
       json_extract(PlanJson, '$.agentDirection.roundActed') AS roundActed
FROM DramaSteps
WHERE SessionId = '{{id}}' AND Attempt = 1 AND StepIndex IN (9, 10, 11, 12)
ORDER BY StepIndex;