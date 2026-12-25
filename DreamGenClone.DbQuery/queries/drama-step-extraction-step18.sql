-- Primary prose extraction response for step 18 of the session audit.
SELECT c.Role,
       c.Purpose,
       c.RequestJson,
       c.ResponseText
FROM DramaLlmCalls c
WHERE c.SessionId = '{{id}}'
  AND c.StepId LIKE '%:step:18:%'
  AND c.Role = 'DramaExtraction'
  AND c.Purpose = 'extraction'
ORDER BY c.CreatedUtc;
