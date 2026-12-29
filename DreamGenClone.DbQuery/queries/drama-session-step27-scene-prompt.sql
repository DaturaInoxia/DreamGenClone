-- Scene render request/response of step 27 attempt 2 ({{id}} = session GUID).
SELECT RequestJson, ResponseText
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
  AND StepId LIKE '%:step:27:2'
  AND Purpose = 'render'
ORDER BY CreatedUtc
LIMIT 1;
