-- Appointment/plan facts for session 827f0dcc ({{id}} = session GUID), oldest first.
SELECT StepIndex, FactTypeId, ArgsJson, Provenance, Channel
FROM DramaFacts
WHERE SessionId = '{{id}}'
  AND FactTypeId IN ('planned','asked','decided','secret-meeting','advance-refused','advance-answered','advance-started','concealment','whisper','facilitated','encouragement-known','accepted')
ORDER BY StepIndex, FactTypeId, ArgsJson;
