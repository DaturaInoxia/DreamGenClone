-- Eligibility report summary of step 27 attempt 1 ({{id}} = session GUID).
SELECT StepIndex, Attempt, length(EligibilityJson) AS len, EligibilityJson
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex = 27 AND Attempt = 1;
