SELECT e.Id, e.MomentId, e.Revision, e.Status, e.SchemaVersion, e.FrozenStateContractJson
FROM SceneMomentEnrichments e
JOIN SceneImageProductionGroups g ON g.MomentSetId = e.MomentSetId AND g.MomentId = e.MomentId
WHERE g.Id = '38609edb-a585-4f99-8018-27f4baa0a789'
ORDER BY e.Revision DESC
LIMIT 3;