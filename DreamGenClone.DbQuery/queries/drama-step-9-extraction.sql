-- Step-9 extraction/adjudication/verifier responses for session 27b5ca1e, to trace the near-discovery close.
-- {{id}} = Drama session GUID; the step is pinned to step 9.
SELECT Role, Purpose, Attempt, ResponseText
FROM DramaLlmCalls
WHERE SessionId = '{{id}}' AND StepId LIKE '%:step:9:%'
  AND Purpose IN ('extraction','extraction-adjudication','verifier')
ORDER BY CreatedUtc;
