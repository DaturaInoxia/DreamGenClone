-- Engine intimacy-step facts of session 9aed5daa ({{id}} = session GUID).
SELECT StepIndex, json_extract(ArgsJson, '$.code') AS code, Provenance, Truth
FROM DramaFacts
WHERE SessionId = '{{id}}' AND FactTypeId = 'intimacy-step'
ORDER BY StepIndex;
