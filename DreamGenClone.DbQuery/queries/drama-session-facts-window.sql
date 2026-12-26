-- Committed facts for steps 29-35 of session 827f0dcc ({{id}} = session GUID), oldest first.
SELECT StepIndex, FactTypeId, ArgsJson, Provenance, Channel
FROM DramaFacts
WHERE SessionId = '{{id}}'
  AND StepIndex BETWEEN 29 AND 35
ORDER BY StepIndex, FactTypeId, ArgsJson;
