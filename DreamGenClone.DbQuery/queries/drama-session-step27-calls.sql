-- Model calls of step 27 for session 9aed5daa ({{id}} = session GUID): identity, sizes, purpose.
SELECT StepId, Attempt, Role, Purpose, ModelIdentifier, length(RequestJson) AS ReqLen, length(ResponseText) AS RespLen, CreatedUtc
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
  AND StepId LIKE '%:step:27:%'
ORDER BY CreatedUtc;
