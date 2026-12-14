-- The stored verification of the head step AND the raw verifier responses, so a discarded verdict is visible.
SELECT 'stored' AS source, StepIndex, Attempt, VerificationJson AS text
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND StepIndex = (SELECT MAX(StepIndex) FROM DramaSteps WHERE SessionId = '{{id}}')
UNION ALL
SELECT 'raw', 0, 0, ResponseText
FROM DramaLlmCalls
WHERE SessionId = '{{id}}'
  AND Purpose = 'verifier'
  AND StepId LIKE '%:step:' || (SELECT MAX(StepIndex) FROM DramaSteps WHERE SessionId = '{{id}}') || ':%'
ORDER BY source DESC;
