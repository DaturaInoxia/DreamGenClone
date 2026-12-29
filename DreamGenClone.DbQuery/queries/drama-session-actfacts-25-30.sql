-- Act facts after steps 25-30 ({{id}} = session GUID).
SELECT StepIndex, FactTypeId, Provenance, ArgsJson
FROM DramaFacts
WHERE SessionId = '{{id}}' AND FactTypeId IN ('act-in-progress','act-closed','intimacy-step') AND StepIndex BETWEEN 25 AND 30
ORDER BY StepIndex, FactTypeId;
