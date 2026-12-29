-- One-off: the head step's largest render request (the scene writer's prompt) for a session.
SELECT RequestJson
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
  AND StepId LIKE '%:step:' || (SELECT MAX(StepIndex) FROM DramaSteps WHERE SessionId = '{{id}}') || ':%'
  AND Purpose = 'render'
ORDER BY length(RequestJson) DESC
LIMIT 1;