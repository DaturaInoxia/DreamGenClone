SELECT substr(InputJson, 1, 1500) AS Step0InputHead
FROM DramaSteps
WHERE SessionId = '{{id}}' AND StepIndex = 0
ORDER BY Attempt DESC
LIMIT 1;