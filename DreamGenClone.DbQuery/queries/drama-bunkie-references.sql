-- Everything that references the three duplicate bunkie sub-rooms before deletion.
SELECT 'row' AS src, a.Id AS ref, a.DramaLocationId AS detail, a.ParentAssetId AS parent
FROM SceneAssets a
WHERE a.DramaLocationId IN ('bunkie-one','bunkie-two','bunkie-three')
UNION ALL
SELECT 'adjacency', a.DramaLocationId, a.DramaAdjacentJson, NULL
FROM SceneAssets a
WHERE a.DramaAdjacentJson LIKE '%bunkie-%'
UNION ALL
SELECT 'children', c.Id, c.DramaLocationId, c.ParentAssetId
FROM SceneAssets c
WHERE c.ParentAssetId IN (SELECT Id FROM SceneAssets WHERE DramaLocationId IN ('bunkie-one','bunkie-two','bunkie-three'))
UNION ALL
SELECT 'scenario-payload', s.Id, s.Name,
       CASE WHEN s.PayloadJson LIKE '%bunkie-one%' OR s.PayloadJson LIKE '%bunkie-two%' OR s.PayloadJson LIKE '%bunkie-three%'
            THEN 'references a bunkie sub-room' ELSE 'no bunkie sub-room reference' END
FROM Scenarios s
UNION ALL
SELECT 'bunkies-graph', a.DramaLocationId,
       CASE WHEN a.DramaCoverJson IS NULL THEN 'cover: none authored' ELSE 'cover: authored' END,
       CASE WHEN a.DramaVantagesJson IS NULL THEN 'vantages: none' ELSE 'vantages: authored' END
FROM SceneAssets a
WHERE a.DramaLocationId = 'bunkies';