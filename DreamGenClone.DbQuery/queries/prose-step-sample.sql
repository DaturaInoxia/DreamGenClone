SELECT StepId, StepIndex, Attempt, Status, Kind,
       length(RendersJson) AS RendersLen,
       substr(RendersJson, 1, 1200) AS RendersHead
FROM DramaSteps
WHERE SessionId = '{{id}}' AND StepIndex = 1
ORDER BY Attempt DESC
LIMIT 1;