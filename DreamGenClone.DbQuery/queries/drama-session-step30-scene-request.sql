-- Step 30 scene render request (first large render) ({{id}} = session GUID).
SELECT RequestJson FROM DramaLlmCalls
WHERE SessionId = '{{id}}' AND StepId LIKE '%:step:30:1' AND Purpose = 'render' AND length(RequestJson) > 50000
ORDER BY CreatedUtc LIMIT 1;
