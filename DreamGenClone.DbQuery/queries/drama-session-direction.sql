-- The director's decision details at the selected steps: chosen agent, note, round, intent, veto and blocked list.
-- Edit the StepIndex IN list to inspect other beats.
SELECT StepIndex,
       json_extract(PlanJson, '$.storyletId') AS played,
       json_extract(PlanJson, '$.agentDirection.chosenAgentId') AS chosen,
       json_extract(PlanJson, '$.agentDirection.note') AS note,
       json_extract(PlanJson, '$.agentDirection.roundActed') AS roundActed,
       json_extract(PlanJson, '$.agentDirection.intent') AS intent,
       json_extract(PlanJson, '$.agentDirection.unmet') AS unmet,
       json_extract(PlanJson, '$.agentDirection.intentMatch') AS intentMatch,
       json_extract(PlanJson, '$.agentDirection.managerAllowed') AS managerAllowed,
       json_extract(PlanJson, '$.agentDirection.managerFailedCondition') AS managerFailedCondition,
       json_extract(PlanJson, '$.agentDirection.blocked') AS blocked
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND Attempt = 1
  AND StepIndex IN (3, 4, 5, 6, 21, 22, 23, 32, 33, 34)
ORDER BY StepIndex;

