-- Every director proposal per step, with its agent, goal, storylet, utility and urgency.
SELECT d.StepIndex,
       json_extract(p.value, '$.agentId') AS agentId,
       json_extract(p.value, '$.goal') AS goal,
       json_extract(p.value, '$.storyletId') AS storyletId,
       json_extract(p.value, '$.utility') AS utility,
       json_extract(p.value, '$.urgency') AS urgency,
       CASE WHEN json_extract(p.value, '$.agentId') = json_extract(d.PlanJson, '$.agentDirection.chosenAgentId')
             AND json_extract(p.value, '$.storyletId') = json_extract(d.PlanJson, '$.agentDirection.chosenStoryletId')
            THEN 1 ELSE 0 END AS chosen
FROM DramaSteps d,
     json_each(json_extract(d.PlanJson, '$.agentDirection.proposals')) p
WHERE d.SessionId = '{{id}}'
ORDER BY d.StepIndex, cast(json_extract(p.value, '$.utility') AS REAL) DESC;
