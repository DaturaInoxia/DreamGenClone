-- Step 30 finish-choice call ({{id}} = session GUID).
SELECT RequestJson, ResponseText FROM DramaLlmCalls WHERE SessionId = '{{id}}' AND StepId LIKE '%:step:30:1' AND Purpose = 'finish-choice' ORDER BY CreatedUtc LIMIT 1;
