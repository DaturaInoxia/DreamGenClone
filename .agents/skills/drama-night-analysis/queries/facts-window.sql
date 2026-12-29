-- Committed facts for a step window (13-18). {{id}} = session GUID.
SELECT StepIndex, FactTypeId, ArgsJson, Provenance, Channel, ClockMinute, IsMilestone
FROM DramaFacts
WHERE SessionId = '{{id}}'
  AND StepIndex IN (13, 14, 15, 16, 17, 18)
ORDER BY StepIndex, FactTypeId, ArgsJson;