-- Stored verification of steps 27-29 ({{id}} = session GUID).
SELECT StepIndex, Attempt, Status, VerificationJson
FROM DramaSteps WHERE SessionId = '{{id}}' AND StepIndex IN (27,28,29)
ORDER BY StepIndex, Attempt;
