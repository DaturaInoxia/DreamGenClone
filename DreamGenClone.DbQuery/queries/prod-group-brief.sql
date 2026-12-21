SELECT Id, Status, substr(SemanticInputSnapshotJson, 1, 1200) AS SnapshotHead
FROM CompiledMediaBriefs
WHERE MomentSetId = (SELECT MomentSetId FROM SceneImageProductionGroups WHERE Id = '38609edb-a585-4f99-8018-27f4baa0a789')
  AND MomentId = (SELECT MomentId FROM SceneImageProductionGroups WHERE Id = '38609edb-a585-4f99-8018-27f4baa0a789')
ORDER BY CreatedUtc DESC
LIMIT 2;