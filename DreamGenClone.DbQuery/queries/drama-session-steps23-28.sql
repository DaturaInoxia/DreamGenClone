-- Storylets of steps 23-28 ({{id}} = session GUID).
SELECT StepIndex, Attempt, Status, json_extract(PlanJson, '$.storyletId') AS storylet,
       json_extract(PlanJson, '$.brief.sceneNumber') AS scene,
       json_extract(PlanJson, '$.brief.actKind') AS actKind
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex BETWEEN 23 AND 28
ORDER BY StepIndex, Attempt;
