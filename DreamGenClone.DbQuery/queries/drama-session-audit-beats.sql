-- Per-step journal for a Drama session audit, oldest first. JSON fields are returned whole for local parsing.
SELECT StepIndex,
       Attempt,
       Status,
       Kind,
       ClockStart,
       ClockEnd,
       PlanJson,
       EligibilityJson,
       RendersJson,
       VerificationJson,
       DeltasJson
FROM DramaSteps
WHERE SessionId = '{{id}}'
ORDER BY StepIndex, Attempt;
