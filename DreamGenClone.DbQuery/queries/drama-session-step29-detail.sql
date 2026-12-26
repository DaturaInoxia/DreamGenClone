-- Step 29 of session 827f0dcc ({{id}} = session GUID): full plan/render/verification/eligibility/facts detail.
SELECT StepIndex, Attempt, Status, Kind, PlanJson, RendersJson, VerificationJson, EligibilityJson, FactsJson, DeltasJson
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex = 29
ORDER BY Attempt;
