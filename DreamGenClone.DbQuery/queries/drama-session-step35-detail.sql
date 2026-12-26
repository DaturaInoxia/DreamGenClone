-- Step 35 of session 827f0dcc ({{id}} = session GUID): failed attempt detail (plan, failure, facts).
SELECT StepIndex, Attempt, Status, Kind, PlanJson, FailureJson, FactsJson
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex = 35
ORDER BY Attempt;
