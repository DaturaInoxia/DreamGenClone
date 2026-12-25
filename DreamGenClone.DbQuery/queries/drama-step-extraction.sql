-- The primary extraction call (not adjudication) for a single Drama step, with its prompt and response.
SELECT c.Role,
       c.Purpose,
       c.Attempt,
       c.ModelIdentifier,
       c.RequestJson,
       c.ResponseText
FROM DramaLlmCalls c
WHERE c.SessionId = '{{id}}'
  AND c.StepId LIKE '%:step:9:%'
  AND c.Role = 'DramaExtraction'
  AND c.Purpose = 'extraction'
ORDER BY c.CreatedUtc;
