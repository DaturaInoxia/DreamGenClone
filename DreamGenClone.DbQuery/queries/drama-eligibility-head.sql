-- Head of the eligibility JSON for a step window (shape inspection).
-- {{id}} = Drama session GUID.
SELECT StepIndex, substr(EligibilityJson, 1, 1200) AS head
FROM DramaSteps
WHERE SessionId = '{{id}}' AND Attempt = 1 AND StepIndex = 8;