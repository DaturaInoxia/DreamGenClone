-- Step 7 of session 827f0dcc ({{id}} = session GUID): first scene render request and the page.
SELECT c.Role, c.Purpose, c.RequestJson
FROM DramaLlmCalls c
WHERE c.SessionId = '{{id}}'
  AND c.StepId LIKE '%:step:7:1'
  AND c.Role = 'DramaRender'
  AND c.Purpose = 'render'
ORDER BY c.CreatedUtc
LIMIT 1;
