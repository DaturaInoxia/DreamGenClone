-- Verifier calls for a single Drama step, with prompt and raw verdict.
SELECT c.Attempt,
       c.RequestJson,
       c.ResponseText
FROM DramaLlmCalls c
WHERE c.SessionId = '{{id}}'
  AND c.StepId LIKE '%:step:11:%'
  AND c.Role = 'DramaVerifier'
  AND c.Purpose = 'verifier'
ORDER BY c.CreatedUtc;
