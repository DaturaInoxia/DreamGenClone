-- Inspect active EngineSettings director JSON in DramaCatalogEntries.
SELECT EntryId, Version, Status, PackVersion, json_extract(PayloadJson, '$.director') AS directorJson
FROM DramaCatalogEntries
WHERE Kind = 'EngineSettings'
ORDER BY Version DESC
LIMIT 5;
