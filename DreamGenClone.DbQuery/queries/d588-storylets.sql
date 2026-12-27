-- D-588: per-step chosen storylet for a harness session
SELECT s.StepIndex,
       json_extract(s.PlanJson, '$.storyletId') AS storylet,
       json_extract(s.PlanJson, '$.brief.sceneOpen') AS sceneOpen
FROM DramaSteps s
WHERE s.SessionId = '{{id}}'
ORDER BY s.StepIndex;