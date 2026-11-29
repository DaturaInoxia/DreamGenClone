SELECT RendersJson
FROM DramaSteps
WHERE SessionId = '{{id}}' AND StepIndex = 1
ORDER BY Attempt DESC
LIMIT 1;