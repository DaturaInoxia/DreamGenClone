-- Step 12 plan facts of session 0bbe28ed ({{id}} = session GUID): storylet, picked, direction, contract clauses.
SELECT StepIndex, Attempt, Status,
       json_extract(PlanJson, '$.storyletId') AS storylet,
       json_extract(PlanJson, '$.picked') AS picked,
       json_extract(PlanJson, '$.agentDirection.chosenAgentId') AS chosenAgent,
       json_extract(PlanJson, '$.agentDirection.chosenStoryletId') AS chosenStorylet,
       json_extract(PlanJson, '$.agentDirection.managerAllowed') AS managerAllowed,
       json_extract(PlanJson, '$.agentDirection.note') AS note,
       json_extract(PlanJson, '$.agentDirection.unmet') AS unmet,
       json_extract(PlanJson, '$.positions[0].contract.mustInclude') AS pos0MustInclude,
       json_extract(PlanJson, '$.positions[0].contract.mustNot') AS pos0MustNot,
       json_extract(PlanJson, '$.brief.situation.kind') AS situation,
       json_extract(PlanJson, '$.brief.actKind') AS actKind,
       json_extract(PlanJson, '$.brief.actBudget') AS planBudget
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex = 12
ORDER BY Attempt;
