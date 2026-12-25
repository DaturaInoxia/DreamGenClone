-- Model calls for one Drama session, oldest first. {{id}} = Drama session GUID.
SELECT StepId, Role, Purpose, Attempt, ModelIdentifier, length(ResponseText) AS ResponseLen, CreatedUtc
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
ORDER BY CreatedUtc;
