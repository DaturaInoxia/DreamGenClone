-- The committed state at the head step: the dims, the locations, the dyads, the couple.
SELECT StateJson
FROM DramaStateSnapshots
WHERE SessionId = '{{id}}'
  AND StepIndex = (SELECT MAX(StepIndex) FROM DramaStateSnapshots WHERE SessionId = '{{id}}');
