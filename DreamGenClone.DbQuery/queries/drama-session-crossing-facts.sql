-- The scenario's cheating line and any crossed state for one Drama session. {{id}} = Drama session GUID.
SELECT StepIndex, FactTypeId, ArgsJson, Provenance, Channel
FROM DramaFacts
WHERE SessionId = '{{id}}' AND FactTypeId IN ('cheating-line','crossed')
ORDER BY StepIndex, FactTypeId;
