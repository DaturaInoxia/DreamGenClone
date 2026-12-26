-- Step 35 LLM calls of session 827f0dcc ({{id}} = session GUID): role, purpose, response heads.
SELECT StepId, Role, Purpose, length(RequestJson) AS ReqLen, length(ResponseText) AS RespLen, substr(ResponseText, 1, 2500) AS ResponseHead
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
  AND StepId LIKE '%:step:35:%'
ORDER BY CreatedUtc;
