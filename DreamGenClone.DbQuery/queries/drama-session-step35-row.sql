-- Step 35 scalar row of session 827f0dcc ({{id}} = session GUID).
SELECT StepId, StepIndex, Attempt, Status, Kind, ParentStepId, TurnId, CreatedUtc,
       length(InputJson) AS InLen, length(PlanJson) AS PlanLen, length(FailureJson) AS FailLen
FROM DramaSteps
WHERE SessionId = '{{id}}' AND StepIndex IN (34, 35)
ORDER BY StepIndex, Attempt;
