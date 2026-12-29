-- RendersJson for one step.
-- {{id}} = Drama session GUID.
SELECT RendersJson FROM DramaSteps
WHERE SessionId = '{{id}}' AND Attempt = 1 AND StepIndex = 8;