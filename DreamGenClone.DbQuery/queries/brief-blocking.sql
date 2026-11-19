SELECT Id,
  instr(SemanticInputSnapshotJson, '"blocking"') AS BlockingAt,
  substr(SemanticInputSnapshotJson, instr(SemanticInputSnapshotJson, '"blocking"'), 700) AS BlockingJson
FROM CompiledMediaBriefs
WHERE Id = '9fb201aa-cbb9-4eb8-8511-4e007984104a';