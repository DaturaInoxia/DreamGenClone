-- The model calls of the head step, with sizes. The render request is the writer's prompt.
SELECT Role, Purpose, Attempt, ModelIdentifier, DurationMs,
       length(RequestJson) AS RequestLen, length(ResponseText) AS ResponseLen, CreatedUtc
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
  AND StepId LIKE '%:step:' || (SELECT MAX(StepIndex) FROM DramaSteps WHERE SessionId = '{{id}}') || ':%'
ORDER BY CreatedUtc;
