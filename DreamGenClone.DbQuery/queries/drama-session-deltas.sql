-- The committed deltas (dimension changes, moves, cooldowns) at the selected steps of a Drama session.
-- Edit the StepIndex IN list to inspect other beats.
SELECT StepIndex, DeltasJson
FROM DramaSteps
WHERE SessionId = '{{id}}'
  AND Attempt = 1
  AND StepIndex IN (2, 3, 4, 5, 6, 9, 21, 22, 23)
ORDER BY StepIndex;
