-- Step 29 of session 827f0dcc ({{id}} = session GUID): render responses, for the D-573 clause check.
SELECT StepId, Role, Purpose, ResponseText
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
  AND StepId LIKE '%:step:29:%'
  AND Purpose = 'render'
ORDER BY StepId, CreatedUtc;
