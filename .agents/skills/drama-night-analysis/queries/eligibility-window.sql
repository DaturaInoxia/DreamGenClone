-- Eligibility report for a step window (16-18). {{id}} = session GUID.
SELECT StepIndex, EligibilityJson
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex IN (16, 17, 18) AND Attempt = 1
ORDER BY StepIndex;