-- Full journal detail for step 18 of session 827f0dcc (plan, render, verification, eligibility, deltas). {{id}} = Drama session GUID.
SELECT StepIndex, Attempt, Status, Kind, ClockStart, ClockEnd,
       PlanJson, RendersJson, VerificationJson, EligibilityJson, FactsJson, DeltasJson
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex = 18
ORDER BY Attempt;
