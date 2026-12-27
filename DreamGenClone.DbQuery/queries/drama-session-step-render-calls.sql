-- Render calls for steps 9-10 of one session ({{id}} = session GUID): call identity, prompt and response.
SELECT StepId, Attempt, Role, Purpose, ResponseText, RequestJson
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
  AND Purpose = 'render'
  AND (StepId LIKE '%:step:9:%' OR StepId LIKE '%:step:10:%')
ORDER BY StepId, CreatedUtc;
