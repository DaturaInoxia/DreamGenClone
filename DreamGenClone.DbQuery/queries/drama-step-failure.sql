-- Failure and verification JSON for one Drama step attempt ({{id}} = StepId).
SELECT StepId, StepIndex, Attempt, Status, Kind, FailureJson, VerificationJson
FROM DramaSteps
WHERE StepId = '{{id}}';