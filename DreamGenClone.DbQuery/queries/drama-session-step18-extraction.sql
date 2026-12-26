-- Full extraction request and response for step 18 of session 827f0dcc ({{id}} = session GUID).
SELECT RequestJson, ResponseText
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
  AND StepId LIKE '%:step:18:%'
  AND Role = 'DramaExtraction'
  AND Purpose = 'extraction'
ORDER BY CreatedUtc;
