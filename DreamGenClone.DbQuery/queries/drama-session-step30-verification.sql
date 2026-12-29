-- Stored verification of step 30 ({{id}} = session GUID).
SELECT Attempt, Status, VerificationJson
FROM DramaSteps WHERE SessionId = '{{id}}' AND StepIndex = 30
ORDER BY Attempt;
