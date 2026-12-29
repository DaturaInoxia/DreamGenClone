-- Committed facts for a step window of a session.
-- {{id}} = Drama session GUID.
SELECT StepIndex, FactTypeId, ArgsJson, Provenance, Channel, ClockMinute, IsMilestone
FROM DramaFacts
WHERE SessionId = '{{id}}'
  AND StepIndex IN (5, 6, 7, 8, 9, 10)
ORDER BY StepIndex, FactTypeId, ArgsJson;