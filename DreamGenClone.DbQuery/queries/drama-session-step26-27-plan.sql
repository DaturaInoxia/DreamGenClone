-- Storylet / plan brief / positions of steps 26 and 27 ({{id}} = session GUID).
SELECT StepIndex,
       json_extract(PlanJson, '$.storyletId') AS storylet,
       json_extract(PlanJson, '$.brief.actKind') AS actKind,
       json_extract(PlanJson, '$.brief.actBudget') AS actBudget,
       json_extract(PlanJson, '$.brief.sceneNumber') AS sceneNumber,
       json_extract(PlanJson, '$.brief.sceneOpen') AS sceneOpen,
       json_extract(PlanJson, '$.continuation') AS continuation,
       json_extract(PlanJson, '$.brief.wordTarget') AS wordTarget
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex IN (26, 27)
ORDER BY StepIndex, Attempt;
