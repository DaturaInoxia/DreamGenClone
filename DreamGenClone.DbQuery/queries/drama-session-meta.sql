-- Session identity, status/head, and the active content pack. {{id}} = Drama session GUID.
SELECT s.SessionId,
       s.ScenarioId,
       s.Status,
       s.HeadStepIndex,
       s.CreatedUtc,
       s.UpdatedUtc,
       (SELECT p.PackId || '@' || p.PackVersion FROM DramaContentPackState p LIMIT 1) AS activePack
FROM DramaSessions s
WHERE s.SessionId = '{{id}}';
