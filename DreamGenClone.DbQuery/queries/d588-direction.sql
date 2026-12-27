-- D-588: the manager's direction for a step
SELECT s.StepIndex,
       json_extract(s.PlanJson, '$.storyletId') AS storylet,
       json_extract(s.AgentDirectionJson, '$.chosenAgentId') AS chosen,
       json_extract(s.AgentDirectionJson, '$.managerAllowed') AS allowed,
       json_extract(s.AgentDirectionJson, '$.note') AS note,
       json_extract(s.AgentDirectionJson, '$.blocked') AS blocked
FROM DramaSteps s
WHERE s.SessionId = '{{id}}' AND s.StepIndex = {{step}};