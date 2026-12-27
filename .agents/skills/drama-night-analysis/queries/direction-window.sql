-- Director round/direction details for a beat window (steps 3-8 and 19-23 by default).
-- {{id}} = Drama session GUID. Shows chosen agent, note, round state and the block list.
SELECT StepIndex,
       json_extract(PlanJson, '$.storyletId') AS played,
       json_extract(PlanJson, '$.agentDirection.chosenAgentId') AS chosen,
       json_extract(PlanJson, '$.agentDirection.note') AS note,
       json_extract(PlanJson, '$.agentDirection.round') AS roundName,
       json_extract(PlanJson, '$.agentDirection.roundActed') AS roundActed,
       json_extract(PlanJson, '$.agentDirection.blocked') AS blocked,
       json_extract(PlanJson, '$.agentDirection.managerAllowed') AS managerAllowed,
       json_extract(PlanJson, '$.agentDirection.managerFailedCondition') AS managerFailedCondition
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND Attempt = 1
  AND StepIndex IN (3, 4, 5, 6, 7, 8, 19, 20, 21, 22, 23)
ORDER BY StepIndex;
