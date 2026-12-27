-- Scene page text for a beat window (steps 5-8 and 19-22 by default). {{id}} = Drama session GUID.
SELECT StepIndex,
       json_extract(PlanJson, '$.storyletId') AS storylet,
       json_extract(RendersJson, '$.scene') AS scene
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND Status = 'Committed'
  AND StepIndex IN (5, 6, 7, 8, 19, 20, 21, 22)
ORDER BY StepIndex, Attempt;
