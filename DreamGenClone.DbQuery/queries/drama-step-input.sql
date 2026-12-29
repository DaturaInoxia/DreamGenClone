-- InputJson for a step window (selection input / exposure context).
-- {{id}} = Drama session GUID.
SELECT StepIndex, InputJson FROM DramaSteps
WHERE SessionId = '{{id}}' AND Attempt = 1 AND StepIndex IN (6, 7)
ORDER BY StepIndex;