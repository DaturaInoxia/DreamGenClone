-- Render response text for one step ({{id}} = session GUID; StepId LIKE in the selected step window).
SELECT StepId, Attempt, Role, Purpose, ResponseText
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
  AND Purpose = 'render'
  AND StepId LIKE '%:step:10:%'
ORDER BY CreatedUtc;
