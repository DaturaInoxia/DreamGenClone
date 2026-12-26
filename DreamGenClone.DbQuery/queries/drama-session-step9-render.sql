-- Step 9 of session 827f0dcc ({{id}} = session GUID): first scene render request.
SELECT c.Role, c.Purpose, c.RequestJson
FROM DramaLlmCalls c
WHERE c.SessionId = '{{id}}'
  AND c.StepId LIKE '%:step:9:1'
  AND c.Role = 'DramaRender'
  AND c.Purpose = 'render'
ORDER BY c.CreatedUtc
LIMIT 1;
