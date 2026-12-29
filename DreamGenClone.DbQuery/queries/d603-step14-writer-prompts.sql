-- D-603: the writer prompts attempted at step 14 of a session ({{id}} = session GUID), newest first.
SELECT CallId, StepId, Role, Purpose, Attempt, length(RequestJson) AS RequestLength,
       substr(RequestJson, 1, 1200) AS RequestHead
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
  AND StepId LIKE '%:step:14:%'
  AND Role = 'DramaRender'
ORDER BY CreatedUtc;
