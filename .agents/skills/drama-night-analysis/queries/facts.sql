-- The committed facts of the head step (change the WHERE to a step). The beat's truth.
SELECT StepIndex, FactTypeId, ArgsJson, Provenance, Channel, ClockMinute, IsMilestone
FROM DramaFacts
WHERE SessionId = '{{id}}'
  AND StepIndex = (SELECT MAX(StepIndex) FROM DramaSteps WHERE SessionId = '{{id}}')
ORDER BY FactTypeId, ArgsJson;
