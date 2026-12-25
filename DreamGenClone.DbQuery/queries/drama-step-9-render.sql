-- Step-9 render (scene + all positions) to trace the near-discovery fact source. {{id}} = Drama session GUID.
SELECT RendersJson
FROM DramaSteps
WHERE SessionId = '{{id}}' AND StepIndex = 9 AND Status = 'Committed'
ORDER BY Attempt DESC
LIMIT 1;
