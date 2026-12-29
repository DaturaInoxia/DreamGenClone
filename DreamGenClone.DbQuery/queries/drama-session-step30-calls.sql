-- Step 30 LLM calls ({{id}} = session GUID).
SELECT StepId, Role, Purpose, ModelIdentifier, length(RequestJson) AS ReqLen, length(ResponseText) AS RespLen, CreatedUtc
FROM DramaLlmCalls WHERE SessionId = '{{id}}' AND StepId LIKE '%:step:30:%' ORDER BY CreatedUtc;
