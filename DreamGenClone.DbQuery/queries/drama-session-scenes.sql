-- The scene page text of each committed beat, oldest first. {{id}} = Drama session GUID.
SELECT StepIndex,
       json_extract(PlanJson, '$.storyletId') AS storylet,
       json_extract(RendersJson, '$.scene') AS scene
FROM DramaSteps
WHERE SessionId = '{{id}}' AND Status = 'Committed'
ORDER BY StepIndex, Attempt;
