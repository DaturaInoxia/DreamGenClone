-- Genesis and head state snapshots for a Drama session.
SELECT s.StepIndex,
       s.StateJson
FROM DramaStateSnapshots s
WHERE s.SessionId = '{{id}}'
  AND (s.StepIndex = 0
       OR s.StepIndex = (SELECT MAX(StepIndex) FROM DramaStateSnapshots WHERE SessionId = '{{id}}'))
ORDER BY s.StepIndex;
