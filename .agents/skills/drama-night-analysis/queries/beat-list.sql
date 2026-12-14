-- One line per beat: the storylet, where it played, its rung, the chosen agent, and whether it moved the ladder.
-- Change MAX(StepIndex) to a step number to look at an older beat.
SELECT StepIndex,
       json_extract(PlanJson, '$.storyletId')                    AS storylet,
       json_extract(PlanJson, '$.sceneLocationId')               AS location,
       json_extract(PlanJson, '$.rung')                          AS rung,
       json_extract(PlanJson, '$.agentDirection.chosenAgentId')  AS chosenAgent,
       json_extract(PlanJson, '$.agentDirection.note')           AS note
FROM DramaSteps
WHERE SessionId = '{{id}}'
ORDER BY StepIndex, Attempt;
