-- Drama session header row for analysis notes.
-- {{id}} = Drama session GUID.
SELECT SessionId, ScenarioId, Status, HeadStepIndex, CreatedUtc, length(PinnedCatalogJson) AS PinLen
FROM DramaSessions
WHERE SessionId = '{{id}}';