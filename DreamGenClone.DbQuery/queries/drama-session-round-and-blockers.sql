-- Director round state and blocked entries per step.
SELECT d.StepIndex,
       json_extract(d.PlanJson, '$.agentDirection.chosenAgentId') AS chosenAgent,
       json_extract(d.PlanJson, '$.agentDirection.roundActed') AS roundActed,
       json_extract(d.PlanJson, '$.agentDirection.blocked') AS blocked
FROM DramaSteps d
WHERE d.SessionId = '{{id}}'
ORDER BY d.StepIndex, d.Attempt;
