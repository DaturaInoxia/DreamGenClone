-- Latest LLM calls of session 827f0dcc ({{id}} = session GUID), newest last.
SELECT StepId, Role, Purpose, length(RequestJson) AS ReqLen, length(ResponseText) AS RespLen, CreatedUtc
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
ORDER BY CreatedUtc DESC
LIMIT 25;
