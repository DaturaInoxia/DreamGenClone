-- Clauses naming the initiator/rhythm in the plan contracts of session 0bbe28ed steps 6-12 ({{id}} = session GUID).
SELECT s.StepIndex, s.Attempt,
       json_extract(s.PlanJson, '$.storyletId') AS storylet,
       json_extract(s.PlanJson, '$.agentDirection.chosenAgentId') AS chosenAgent,
       json_extract(m.value) AS clause
FROM DramaSteps s, json_each(json_extract(s.PlanJson, '$.positions[0].contract.mustInclude')) m
WHERE s.SessionId = '{{id}}'
  AND s.StepIndex BETWEEN 6 AND 12
  AND (json_extract(m.value) LIKE '%takes the act%' OR json_extract(m.value) LIKE '%sets the rhythm%')
ORDER BY s.StepIndex, s.Attempt, clause;
