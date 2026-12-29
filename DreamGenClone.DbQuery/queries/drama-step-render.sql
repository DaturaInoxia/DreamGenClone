-- RendersJson (the page) for a step window.
-- {{id}} = Drama session GUID.
SELECT StepIndex, RendersJson FROM DramaSteps
WHERE SessionId = '{{id}}' AND Attempt = 1 AND StepIndex IN (6, 7)
ORDER BY StepIndex;