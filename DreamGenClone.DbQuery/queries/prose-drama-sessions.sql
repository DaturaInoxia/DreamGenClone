SELECT SessionId, ScenarioId, Status, HeadStepIndex, CreatedUtc, UpdatedUtc
FROM DramaSessions
ORDER BY UpdatedUtc DESC
LIMIT 15;