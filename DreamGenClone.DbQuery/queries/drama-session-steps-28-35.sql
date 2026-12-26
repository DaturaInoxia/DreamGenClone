-- Plan shape for steps 28-35 of session 827f0dcc ({{id}} = session GUID): storylet, brief, encounter, frame, advance response, route, picked.
SELECT s.StepIndex,
       s.Attempt,
       s.Status,
       json_extract(s.PlanJson, '$.storyletId') AS storylet,
       json_extract(s.PlanJson, '$.brief.actKind') AS actKind,
       json_extract(s.PlanJson, '$.brief.situation.kind') AS situation,
       json_extract(s.PlanJson, '$.brief.situation.actBudget') AS planBudget,
       json_extract(s.PlanJson, '$.brief.encounterActBudget') AS frameBudget,
       json_extract(s.PlanJson, '$.encounter') AS encounter,
       json_extract(s.PlanJson, '$.encounterFrame') AS encounterFrame,
       json_extract(s.PlanJson, '$.advanceResponse') AS advanceResponse,
       json_extract(s.PlanJson, '$.routeRelocation') AS routeRelocation,
       json_extract(s.PlanJson, '$.picked') AS picked
FROM DramaSteps s
WHERE s.SessionId = '{{id}}'
  AND s.StepIndex BETWEEN 28 AND 35
ORDER BY s.StepIndex, s.Attempt;
