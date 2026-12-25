-- LLM calls in one session whose request/response/parsed JSON mentions a fact type (edit the LIKE needle).
SELECT StepId, Role, Purpose, Attempt, length(RequestJson) AS ReqLen, length(ResponseText) AS ResLen, CreatedUtc
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
  AND (ResponseText LIKE '%time-jump%' OR RequestJson LIKE '%time-jump%' OR ParsedJson LIKE '%time-jump%')
ORDER BY CreatedUtc;
