SELECT StepIndex, Kind, Status, substr(FactsJson, 1, 2000) AS FactsHead
FROM DramaSteps
WHERE SessionId = '{{id}}' AND Status = 'Committed' AND FactsJson IS NOT NULL
ORDER BY StepIndex ASC
LIMIT 6;
