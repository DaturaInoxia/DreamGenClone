-- Scene render request of step 27 attempt 2 only ({{id}} = session GUID).
SELECT RequestJson
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
  AND StepId LIKE '%:step:27:2'
  AND Purpose = 'render'
ORDER BY CreatedUtc
LIMIT 1;
