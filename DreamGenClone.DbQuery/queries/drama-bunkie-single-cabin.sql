-- D-616: the bunkies place becomes a single cabin — name and voyeur description updated
-- (the graph and narrative description are applied by the drama-room-graph command).
UPDATE SceneAssets
SET Name = 'The Bunkie',
    VoyeurNarrativeDescription = 'From the tree line behind the cabin, the gaps in the pine board walls show thin vertical lines of interior light. Crouched at the back wall, movement inside crosses the gaps; the bed frame carries through the floor. The grass crossing is open, the footing pine needles and quiet.',
    UpdatedUtc = '2026-12-31T01:05:00Z'
WHERE Id = '0418de7f155a4544a9ac65bbbecdb14a';
SELECT changes() AS updated;