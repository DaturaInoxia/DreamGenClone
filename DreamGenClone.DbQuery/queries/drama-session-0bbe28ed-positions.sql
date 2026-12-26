-- Plan/render positions, encounter frame and speech-mode facts for steps 9-12 of session 0bbe28ed ({{id}} = session GUID).
SELECT StepIndex, Attempt, Status,
       json_extract(PlanJson, '$.storyletId') AS storylet,
       json_extract(PlanJson, '$.brief.situation.kind') AS situation,
       json_extract(PlanJson, '$.brief.actKind') AS actKind,
       json_extract(PlanJson, '$.brief.actBudget') AS planBudget,
       json_extract(PlanJson, '$.encounterFrame.policyId') AS policyId,
       json_extract(PlanJson, '$.encounterFrame.axes.husbandRole') AS husbandRole,
       (SELECT group_concat(json_extract(p.value, '$.agentId') || ':' || json_extract(p.value, '$.control'), ',')
          FROM json_each(PlanJson, '$.positions') p) AS planPositions,
       (SELECT group_concat(json_extract(p.value, '$.agentId'), ',')
          FROM json_each(RendersJson, '$.positions') p) AS renderPositions
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex BETWEEN 9 AND 12
ORDER BY StepIndex, Attempt;
