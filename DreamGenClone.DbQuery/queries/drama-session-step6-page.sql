-- Step 6 page of session 827f0dcc ({{id}} = session GUID): RendersJson and verification.
SELECT StepIndex, Attempt, Status, RendersJson, VerificationJson
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex = 6
ORDER BY Attempt;
