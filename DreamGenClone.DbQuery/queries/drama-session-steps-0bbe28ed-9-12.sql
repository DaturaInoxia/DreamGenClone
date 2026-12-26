-- Steps 9-12 of session 0bbe28ed ({{id}} = session GUID): plan, page, verification, failure.
SELECT StepIndex, Attempt, Status, PlanJson, RendersJson, VerificationJson, FailureJson
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex BETWEEN 9 AND 12
ORDER BY StepIndex, Attempt;
