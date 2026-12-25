-- The finish-choice model call for a single Drama step.
SELECT c.Attempt,
       c.RequestJson,
       c.ResponseText
FROM DramaLlmCalls c
WHERE c.SessionId = '{{id}}'
  AND c.StepId LIKE '%:step:16:%'
  AND c.Role = 'DramaRender'
  AND c.Purpose = 'finish-choice'
ORDER BY c.CreatedUtc;
