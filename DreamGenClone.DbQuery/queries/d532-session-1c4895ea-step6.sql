-- D-532: the step-6 failure and verification for session 1c4895ea ({{id}} = session GUID).
SELECT
    s.StepIndex,
    s.Attempt,
    s.Status,
    s.FailureJson,
    s.VerificationJson
FROM DramaSteps s
WHERE s.SessionId = '{{id}}' AND s.StepIndex = 6
ORDER BY s.Attempt;