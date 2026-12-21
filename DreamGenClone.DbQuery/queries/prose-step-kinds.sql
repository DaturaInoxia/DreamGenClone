SELECT StepIndex, Kind, Status, length(RendersJson) AS RendersLen, length(PlanJson) AS PlanLen
FROM DramaSteps
WHERE SessionId = '{{id}}'
ORDER BY StepIndex, Attempt DESC;