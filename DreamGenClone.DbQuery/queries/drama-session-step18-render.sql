-- First scene render request for step 18 of session 827f0dcc ({{id}} = session GUID).
SELECT RequestJson
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
  AND StepId LIKE '%:step:18:%'
  AND Role = 'DramaRender'
  AND Purpose = 'render'
ORDER BY CreatedUtc
LIMIT 1;
