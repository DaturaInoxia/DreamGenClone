-- Step 29 committed scene ({{id}} = session GUID).
SELECT json_extract(RendersJson, '$.scene') AS scene FROM DramaSteps WHERE SessionId = '{{id}}' AND StepIndex = 29 AND Status = 'Committed';
