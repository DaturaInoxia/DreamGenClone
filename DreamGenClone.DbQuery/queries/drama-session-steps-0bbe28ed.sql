-- Steps 3-8 of session 0bbe28ed ({{id}} = session GUID): plan, page, verification for the arc.
SELECT StepIndex, Attempt, Status, PlanJson, RendersJson, VerificationJson
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex BETWEEN 3 AND 8
ORDER BY StepIndex, Attempt;
