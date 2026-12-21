SELECT SessionId, StepIndex, FactTypeId, ArgsJson, Provenance, Channel
FROM DramaFacts
WHERE FactTypeId IN ('group-scene', 'group-act')
ORDER BY SessionId, StepIndex, FactTypeId;
