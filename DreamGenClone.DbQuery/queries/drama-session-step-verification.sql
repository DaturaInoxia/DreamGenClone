-- The stored verification object and failure for one failed step attempt ({{id}} = session GUID; edit StepIndex/Attempt).
SELECT StepId, Attempt, VerificationJson, FailureJson
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex = 10
  AND Attempt = 2;
