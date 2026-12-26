-- Step 34 of session 827f0dcc ({{id}} = session GUID): renders, verification, facts.
SELECT StepIndex, Attempt, Status, RendersJson, VerificationJson, FactsJson
FROM DramaSteps
WHERE SessionId = '{{id}}' AND StepIndex = 34
ORDER BY Attempt;
