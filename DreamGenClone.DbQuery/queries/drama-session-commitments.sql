-- Planned / settled commitment facts for session 827f0dcc ({{id}} = session GUID), full JSON.
SELECT StepIndex, FactTypeId, ArgsJson, Provenance, Channel, ClockMinute
FROM DramaFacts
WHERE SessionId = '{{id}}'
  AND FactTypeId IN ('planned','commitment-settled')
ORDER BY StepIndex, FactId;
