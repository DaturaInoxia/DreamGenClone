-- The positions (bound agents) of every committed beat in a session.
-- {{id}} = Drama session GUID.
SELECT s.StepIndex,
       json_extract(s.PlanJson, '$.storyletId') AS storylet,
       (SELECT group_concat(json_extract(p.value, '$.agentId'), ', ')
        FROM json_each(json_extract(s.PlanJson, '$.positions')) p) AS positions,
       (SELECT group_concat(json_extract(p.value, '$.reviewerAgentId'), ', ')
        FROM json_each(json_extract(s.PlanJson, '$.positions')) p) AS watcherPositions
FROM DramaSteps s
WHERE s.SessionId = '{{id}}' AND s.Attempt = 1
ORDER BY s.StepIndex;
