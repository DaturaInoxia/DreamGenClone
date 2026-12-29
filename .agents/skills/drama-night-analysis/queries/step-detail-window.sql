-- Full plan/direction/fact/render detail for a step window (steps 13-19 by default). {{id}} = session GUID.
SELECT StepIndex,
       json_extract(PlanJson, '$.storyletId')                     AS storylet,
       json_extract(PlanJson, '$.sceneLocationId')                AS location,
       json_extract(PlanJson, '$.rung')                           AS rung,
       json_extract(PlanJson, '$.stopPoint')                      AS stopPoint,
       json_extract(PlanJson, '$.brief.sceneNumber')              AS sceneNumber,
       json_extract(PlanJson, '$.brief.actKind')                  AS actKind,
       json_extract(PlanJson, '$.brief.actBudget')                AS actBudget,
       json_extract(PlanJson, '$.brief.sceneOpen')                AS sceneOpen,
       json_extract(PlanJson, '$.brief.wordTarget')               AS wordTarget,
       json_extract(PlanJson, '$.agentDirection.chosenAgentId')   AS chosen,
       json_extract(PlanJson, '$.agentDirection.note')            AS note,
       json_extract(PlanJson, '$.agentDirection.intent')          AS intent,
       json_extract(PlanJson, '$.agentDirection.unmet')           AS unmet,
       json_extract(PlanJson, '$.ignition.ignitedTheme')          AS ignitedTheme,
       json_extract(PlanJson, '$.ignition.reservation.theme')     AS reservedTheme,
       json_extract(PlanJson, '$.ignition.reservation.decision')  AS reservationDecision,
       json_extract(PlanJson, '$.picked')                         AS picked,
       json_extract(RendersJson, '$.summary')                     AS summary
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND Status = 'Committed'
  AND StepIndex IN (13, 14, 15, 16, 17, 18, 19)
ORDER BY StepIndex, Attempt;