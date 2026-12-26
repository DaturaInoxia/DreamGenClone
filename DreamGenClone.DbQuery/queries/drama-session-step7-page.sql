-- Step 7 page of session 827f0dcc ({{id}} = session GUID).
SELECT StepIndex, Attempt, Status, RendersJson
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex = 7
ORDER BY Attempt;
