-- The state snapshot at a specific step (edit the StepIndex literal): agents, locations and the concealment facts.
-- Used to name who was visibly present when an audience-gated display was evaluated.
SELECT StateJson
FROM DramaStateSnapshots
WHERE SessionId = '{{id}}'
  AND StepIndex = 22
LIMIT 1;


