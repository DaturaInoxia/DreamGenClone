-- PathHints and sort order for the drama location rows whose privacy is not explicit (sub-rooms derive privacy from hints).
SELECT a.DramaLocationId, a.Name, a.DramaPrivacy, a.PathHints, a.SortOrder
FROM SceneAssets a
WHERE a.DramaLocationId IS NOT NULL
ORDER BY a.DramaLocationId;