-- Committed scene of step 26 ({{id}} = session GUID).
SELECT json_extract(RendersJson, '$.scene') AS scene
FROM DramaSteps
WHERE SessionId = '{{id}}' AND StepIndex = 26 AND Status = 'Committed';
