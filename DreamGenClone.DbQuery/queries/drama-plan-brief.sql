-- Plan brief/route/stop fields per step for a session (analysis of encounter routing).
-- {{id}} = Drama session GUID.
SELECT s.StepIndex,
       json_extract(s.PlanJson, '$.storyletId') AS storylet,
       json_extract(s.PlanJson, '$.sceneLocationId') AS location,
       json_extract(s.PlanJson, '$.rung') AS rung,
       json_extract(s.PlanJson, '$.stopPoint') AS stopPoint,
       json_extract(s.PlanJson, '$.brief.sceneNumber') AS sceneNumber,
       json_extract(s.PlanJson, '$.brief.actKind') AS actKind,
       json_extract(s.PlanJson, '$.brief.actBudget') AS actBudget,
       json_extract(s.PlanJson, '$.brief.sceneOpen') AS sceneOpen,
       json_extract(s.PlanJson, '$.brief.wordTarget') AS wordTarget,
       json_extract(s.PlanJson, '$.picked') AS picked,
       length(json_extract(s.PlanJson, '$.route')) AS routeLen,
       json_extract(s.PlanJson, '$.route') AS route
FROM DramaSteps s
WHERE s.SessionId = '{{id}}' AND s.Attempt = 1
ORDER BY s.StepIndex;