-- D-603: the stored verification and failure of every attempt at step 14 of a session ({{id}} = session GUID).
SELECT StepId, Attempt, Status, VerificationJson, FailureJson
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex = 14
ORDER BY Attempt;
