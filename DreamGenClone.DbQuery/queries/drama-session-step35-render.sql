-- Step 35 of session 827f0dcc ({{id}} = session GUID): render, verification, eligibility, facts, deltas.
SELECT StepIndex, Attempt, Status, RendersJson, VerificationJson, EligibilityJson, FactsJson, DeltasJson
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex = 35
ORDER BY Attempt;
