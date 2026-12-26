-- Key (non-'seen') facts of a Drama session for arc/flow analysis ({{id}} = session GUID).
SELECT StepIndex, FactTypeId, ArgsJson, Provenance, Channel, ClockMinute
FROM DramaFacts
WHERE SessionId = '{{id}}'
  AND FactTypeId <> 'seen'
ORDER BY StepIndex, FactTypeId, ArgsJson;
