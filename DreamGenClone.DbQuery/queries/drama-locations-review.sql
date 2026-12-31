-- Review every drama location row: id, label, privacy, owner, encounter risk, adjacency, opportunity, walk-in, sound.
SELECT a.DramaLocationId,
       a.Name,
       a.DramaPrivacy AS Privacy,
       a.DramaOwnerRole AS Owner,
       a.DramaEncounterRisk AS Risk,
       a.DramaAdjacentJson AS Adjacent,
       a.DramaOpportunity AS Opportunity,
       a.DramaWalkIn AS WalkIn,
       a.DramaSound AS Sound,
       a.DramaUndressLimit AS UndressLimit,
       a.ParentAssetId
FROM SceneAssets a
WHERE a.DramaLocationId IS NOT NULL
ORDER BY a.DramaLocationId;