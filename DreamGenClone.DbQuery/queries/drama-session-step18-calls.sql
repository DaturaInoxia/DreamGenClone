-- LLM calls for step 18 of session 827f0dcc: role/purpose/lengths and extraction prompt+response ({{id}} = session GUID).
SELECT StepId, Role, Purpose, length(RequestJson) AS ReqLen, length(ResponseText) AS RespLen, substr(ResponseText, 1, 6000) AS ResponseHead
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
  AND StepId LIKE '%:step:18:%'
ORDER BY CreatedUtc;
