-- Earlier touch-act scenes of session 9aed5daa ({{id}} = session GUID).
SELECT StepIndex, json_extract(RendersJson, '$.scene') AS scene
FROM DramaSteps
WHERE SessionId = '{{id}}' AND StepIndex IN (6, 7, 21) AND Status = 'Committed'
ORDER BY StepIndex;
