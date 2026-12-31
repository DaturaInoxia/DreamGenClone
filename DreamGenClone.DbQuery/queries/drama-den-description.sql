-- The den and guest rooms' narrative and voyeur descriptions (ownership wording check).
SELECT a.DramaLocationId, a.NarrativeDescription, a.VoyeurNarrativeDescription
FROM SceneAssets a
WHERE a.DramaLocationId IN ('den','guest-room','guest-room-two');