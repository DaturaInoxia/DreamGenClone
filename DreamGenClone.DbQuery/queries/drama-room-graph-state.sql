-- D-239/D-263: the room graph and encounter risk currently stored on the Asset Manager location rows
-- (the data the Location Studio room-graph editor reads and writes), plus the storage shape.
SELECT Id,
       Name,
       DramaLocationId,
       DramaPrivacy,
       PathHints,
       CASE WHEN DramaCoverJson IS NULL THEN 'NULL' ELSE 'JSON' END AS Cover,
       CASE WHEN DramaVantagesJson IS NULL THEN 'NULL' ELSE 'JSON' END AS Vantages,
       CASE WHEN DramaSightlinesJson IS NULL THEN 'NULL' ELSE 'JSON' END AS Sightlines,
       DramaEncounterRisk,
       DramaRiskNote,
       substr(COALESCE(DramaCoverJson, ''), 1, 120) AS CoverHead
FROM SceneAssets
WHERE Type = 'Location'
  AND (DramaCoverJson IS NOT NULL
       OR DramaVantagesJson IS NOT NULL
       OR DramaSightlinesJson IS NOT NULL
       OR DramaEncounterRisk IS NOT NULL)
ORDER BY Name, Id;
