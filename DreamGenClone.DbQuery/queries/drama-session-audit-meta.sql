-- Metadata for a Drama session audit: identity, status, head, scenario, timestamps and pinned catalog prefix.
SELECT s.SessionId,
       s.ScenarioId,
       s.Status,
       s.HeadStepIndex,
       s.CreatedUtc,
       s.UpdatedUtc,
       (SELECT COUNT(*) FROM DramaSteps d WHERE d.SessionId = s.SessionId) AS StepCount,
       (SELECT PackVersion FROM DramaContentPackState ORDER BY AppliedUtc DESC LIMIT 1) AS LatestDevPack,
       length(s.PinnedCatalogJson) AS PinnedCatalogLen,
       substr(s.PinnedCatalogJson, 1, 500) AS PinnedCatalogHead
FROM DramaSessions s
WHERE s.SessionId = '{{id}}';
