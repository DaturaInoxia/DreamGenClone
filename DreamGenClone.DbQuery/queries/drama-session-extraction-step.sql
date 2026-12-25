-- Primary extraction call for a selected step of one session (edit the StepId LIKE step number).
SELECT c.Role, c.Purpose, c.RequestJson, c.ResponseText
FROM DramaLlmCalls c
WHERE c.SessionId = '{{id}}'
  AND c.StepId LIKE '%:step:26:%'
  AND c.Role = 'DramaExtraction'
  AND c.Purpose = 'extraction'
ORDER BY c.CreatedUtc;
