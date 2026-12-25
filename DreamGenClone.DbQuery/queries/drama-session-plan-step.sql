-- The full plan JSON for selected steps (edit the StepIndex IN list); used to read the scene phase/display context.
SELECT StepIndex, PlanJson
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND Attempt = 1
  AND StepIndex IN (24, 25, 26)
ORDER BY StepIndex;
