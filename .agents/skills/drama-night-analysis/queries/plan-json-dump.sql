-- Dump the full PlanJson for steps 16-18 (the watcher follow/return window). {{id}} = session GUID.
SELECT StepIndex, PlanJson FROM DramaSteps
WHERE SessionId = '{{id}}' AND StepIndex IN (16, 17, 18) AND Attempt = 1
ORDER BY StepIndex;