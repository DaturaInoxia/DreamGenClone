-- One line per committed beat: storylet, place, plan/render positions, encounter policy/axes, and key fact types.
-- {{id}} = Drama session GUID. Use for encounter-flow diagnosis; the PlanJson/RenderJson detail is read separately.
SELECT s.StepIndex,
       json_extract(s.PlanJson, '$.storyletId') AS storylet,
       json_extract(s.PlanJson, '$.sceneLocationId') AS place,
       json_extract(s.PlanJson, '$.brief.actKind') AS actKind,
       json_extract(s.PlanJson, '$.brief.situation.kind') AS planSituation,
       json_extract(s.PlanJson, '$.brief.situation.actBudget') AS planSituationBudget,
       json_extract(s.PlanJson, '$.brief.encounterActBudget') AS planEncounterBudget,
       json_array_length(json_extract(s.PlanJson, '$.positions')) AS planPositions,
       json_array_length(json_extract(s.RendersJson, '$.positions')) AS renderPositions,
       (SELECT group_concat(json_extract(f.ArgsJson, '$.policyId') || ':' || json_extract(f.ArgsJson, '$.situation') || ':b' || json_extract(f.ArgsJson, '$.actBudget') || ':' || json_extract(f.ArgsJson, '$.axes'), ' | ')
        FROM DramaFacts f
        WHERE f.SessionId = s.SessionId AND f.StepIndex = s.StepIndex AND f.FactTypeId = 'encounter-frame') AS frames,
       (SELECT group_concat(x, ',')
        FROM (SELECT DISTINCT f2.FactTypeId AS x
              FROM DramaFacts f2
              WHERE f2.SessionId = s.SessionId AND f2.StepIndex = s.StepIndex
                AND f2.FactTypeId IN ('displayed','display-answered','advance-started','advance-answered','scene-open','scene-close','cover','cover-change','intimacy-step','concealed','watched','watcher-returned','finish','finish-resolved')
              ORDER BY f2.FactTypeId)) AS keyFacts
FROM DramaSteps s
WHERE s.SessionId = '{{id}}' AND s.Status = 'Committed'
ORDER BY s.StepIndex, s.Attempt;
